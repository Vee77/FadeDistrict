using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>One press of the blade against the head. All vectors are in head space, metres.</summary>
    public struct CutStamp
    {
        public Vector3 centre, normal, across, along;
        public float halfWidth, halfDepth, length;
        public bool crisp;            // a bare blade: no rounded guard edge
        public bool blend;            // soften the lines under the blade instead of cutting to a length
        public bool limited;          // line lock: nothing above 'ceiling' is cut
        public float ceiling, above;  // head-space height, and the longer length the cut blends into there
    }

    /// <summary>
    /// The haircut itself: hair length for every cell of the scalp map. This is the only source of truth.
    /// It has no knowledge of rendering or input.
    /// </summary>
    public class HairField
    {
        public const int Size = 1024;
        const int Tile = 32, Tiles = Size / Tile;
        const float EdgeSoft = 0.0028f;   // the rounded sides of a guard
        const float EdgeLift = 0.0016f;   // extra length left at the very side of the blade
        const int UndoLimit = 40;
        const float Feather = 0.004f;
        const float BlendReach = 0.009f;  // how far either side of a line the blend tool evens it out

        public readonly float[] Length = new float[Size * Size];
        public readonly float[] Density = new float[Size * Size];
        readonly float[] _initial = new float[Size * Size];
        readonly Vector3[] _pos = new Vector3[Size * Size];
        readonly Vector3[] _nrm = new Vector3[Size * Size];
        readonly Vector3[] _tileCentre = new Vector3[Tiles * Tiles];
        readonly float[] _tileRadius = new float[Tiles * Tiles];

        readonly struct Change
        {
            public readonly int index; public readonly float before;
            public Change(int i, float b) { index = i; before = b; }
        }

        readonly List<List<Change>> _undo = new();
        List<Change> _stroke;
        float[] _source;                  // the hair as it was when this blending stroke began
        int _sourceStroke = -1;
        readonly int[] _strokeMark = new int[Size * Size];
        int _strokeId;

        /// <summary>Rows changed since the renderer last uploaded (min > max means none).</summary>
        public int DirtyMin = Size, DirtyMax = -1;
        public int UndoDepth => _undo.Count;
        public Vector3 Position(int cell) => _pos[cell];
        public float Initial(int cell) => _initial[cell];

        readonly float _sideLength, _topLength;

        public HairField(HeadData head, float sideLength = 0.030f, float topLength = 0.042f)
        {
            _sideLength = sideLength;
            _topLength = topLength;
            Rasterise(head);
            for (int i = 0; i < Length.Length; i++)
            {
                if (Density[i] <= 0f) continue;
                _initial[i] = InitialLength(_pos[i]);
                Length[i] = _initial[i];
            }
            BuildTiles();
            MarkAll();

        }

        /// <summary>A grown-out cut: a little shorter at the sides, longer on top.</summary>
        float InitialLength(Vector3 p)
        {
            float up = Mathf.InverseLerp(0.02f, 0.085f, p.y);
            return Mathf.Lerp(_sideLength, _topLength, Mathf.SmoothStep(0f, 1f, up));
        }

        void Rasterise(HeadData head)
        {
            var skin = head.Skin;
            var radius = new float[Size * Size];
            for (int i = 0; i < radius.Length; i++) radius[i] = float.MaxValue;

            var t = skin.triangles;
            for (int f = 0; f < t.Length; f += 3)
            {
                Vector3 a = skin.positions[t[f]], b = skin.positions[t[f + 1]], c = skin.positions[t[f + 2]];
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < head.eyeY - 0.075f) continue;
                // Under the chin is nearly straight below the centre, where the projection blows up
                // into huge triangles that would paint over the crown.
                if (!ScalpMap.Contains(a) || !ScalpMap.Contains(b) || !ScalpMap.Contains(c)) continue;
                Vector3 na = skin.normals[t[f]], nb = skin.normals[t[f + 1]], nc = skin.normals[t[f + 2]];
                if (Vector3.Dot(na + nb + nc, a + b + c) <= 0f) continue;   // inside surfaces (mouth, ear canal)

                Vector2 ua = ScalpMap.Uv(a) * Size, ub = ScalpMap.Uv(b) * Size, uc = ScalpMap.Uv(c) * Size;
                float area = (ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y);
                if (Mathf.Abs(area) < 1e-6f) continue;

                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.x, Mathf.Min(ub.x, uc.x)) - 1));
                int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ua.x, Mathf.Max(ub.x, uc.x)) + 1));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.y, Mathf.Min(ub.y, uc.y)) - 1));
                int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ua.y, Mathf.Max(ub.y, uc.y)) + 1));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float wa = ((ub.x - px) * (uc.y - py) - (uc.x - px) * (ub.y - py)) / area;
                    float wb = ((uc.x - px) * (ua.y - py) - (ua.x - px) * (uc.y - py)) / area;
                    float wc = 1f - wa - wb;
                    const float slack = -0.02f;   // overlap neighbours so no cell is missed
                    if (wa < slack || wb < slack || wc < slack) continue;
                    Vector3 p = a * wa + b * wb + c * wc;
                    float r = p.magnitude;
                    int i = y * Size + x;
                    if (r >= radius[i]) continue;   // keep the skull, not the ear in front of it
                    radius[i] = r;
                    _pos[i] = p;
                    _nrm[i] = (na * wa + nb * wb + nc * wc).normalized;
                    Density[i] = ScalpMap.Density(p, head.eyeY);
                }
            }
        }

        void BuildTiles()
        {
            for (int ty = 0; ty < Tiles; ty++)
            for (int tx = 0; tx < Tiles; tx++)
            {
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                for (int y = ty * Tile; y < (ty + 1) * Tile; y++)
                for (int x = tx * Tile; x < (tx + 1) * Tile; x++)
                {
                    int i = y * Size + x;
                    if (Density[i] <= 0f) continue;
                    min = Vector3.Min(min, _pos[i]);
                    max = Vector3.Max(max, _pos[i]);
                }
                int t = ty * Tiles + tx;
                if (min.x > max.x) { _tileRadius[t] = -1f; continue; }
                _tileCentre[t] = (min + max) * 0.5f;
                _tileRadius[t] = (max - min).magnitude * 0.5f;
            }
        }

        public void BeginStroke()
        {
            EndStroke();
            _stroke = new List<Change>(4096);
            _strokeId++;
        }

        public void EndStroke()
        {
            if (_stroke == null) return;
            if (_stroke.Count > 0)
            {
                _undo.Add(_stroke);
                if (_undo.Count > UndoLimit) _undo.RemoveAt(0);
            }
            _stroke = null;
        }

        /// <summary>Throws away the stroke in progress (used when a touch turns out to be a camera gesture).</summary>
        public void CancelStroke()
        {
            if (_stroke == null) return;
            Restore(_stroke);
            _stroke = null;
        }

        public bool Undo()
        {
            EndStroke();
            if (_undo.Count == 0) return false;
            Restore(_undo[_undo.Count - 1]);
            _undo.RemoveAt(_undo.Count - 1);
            return true;
        }

        /// <summary>Puts a saved haircut back. Saved hair can only be shorter than what he walked in with.</summary>
        public void Restore(float[] saved)
        {
            for (int i = 0; i < Length.Length; i++)
                if (Density[i] > 0f) Length[i] = Mathf.Min(saved[i], _initial[i]);
            _undo.Clear();
            _stroke = null;
            MarkAll();
        }

        /// <summary>Test hook: puts exact lengths on the head (only ever shortening).</summary>
        public void ShortenTo(float[] wanted, System.Func<Vector3, bool> where)
        {
            for (int i = 0; i < Length.Length; i++)
                if (Density[i] > 0f && wanted[i] < Length[i] && where(_pos[i])) Length[i] = wanted[i];
            MarkAll();
        }

        public void ResetHaircut()
        {
            BeginStroke();          // so Reset itself can be undone
            for (int i = 0; i < Length.Length; i++)
            {
                if (Length[i] == _initial[i]) continue;
                _stroke.Add(new Change(i, Length[i]));
                Length[i] = _initial[i];
            }
            EndStroke();
            MarkAll();
        }

        /// <summary>What one tile of the map reports back after a stamp. Tiles share no cells, so they can run side by side.</summary>
        class TileWork
        {
            public int tile, count, minY, maxY;
            public float removed;
            public Vector3 where;
            public readonly List<Change> changes = new(Tile * Tile);
        }

        readonly List<TileWork> _work = new();
        CutStamp _stamp;
        float _round;
        System.Action<int> _cutTile;

        /// <summary>
        /// Shortens hair under the blade. Never lengthens anything.
        /// Returns how many cells were shortened; 'where' is one of them (for falling hair).
        /// </summary>
        public int Apply(in CutStamp s, out Vector3 where, out float removed)
        {
            where = s.centre;
            removed = 0f;
            float reach = Mathf.Sqrt(s.halfWidth * s.halfWidth + s.halfDepth * s.halfDepth) + 0.004f;
            _stamp = s;
            if (s.blend && (_source == null || _sourceStroke != _strokeId))
            {
                // judged against the start of the stroke, so holding still cannot eat further and further in
                _source ??= new float[Length.Length];
                System.Array.Copy(Length, _source, Length.Length);
                _sourceStroke = _strokeId;
            }
            _round = s.crisp ? 0.0004f : Mathf.Min(0.004f, Mathf.Min(s.halfWidth, s.halfDepth));

            int tiles = 0;
            for (int t = 0; t < _tileRadius.Length; t++)
            {
                if (_tileRadius[t] < 0f) continue;
                float max = reach + _tileRadius[t];
                if ((_tileCentre[t] - s.centre).sqrMagnitude > max * max) continue;
                if (tiles == _work.Count) _work.Add(new TileWork());
                _work[tiles++].tile = t;
            }

            _cutTile ??= CutTile;
#if UNITY_WEBGL
            for (int i = 0; i < tiles; i++) _cutTile(i);                                 // the browser has one thread
#else
            if (tiles > 3) System.Threading.Tasks.Parallel.For(0, tiles, _cutTile);      // spread over the phone's cores
            else for (int i = 0; i < tiles; i++) _cutTile(i);
#endif

            int count = 0;
            for (int i = 0; i < tiles; i++)
            {
                var w = _work[i];
                if (w.count == 0) continue;
                count += w.count;
                removed += w.removed;
                where = w.where;
                _stroke?.AddRange(w.changes);
                if (w.minY < DirtyMin) DirtyMin = w.minY;
                if (w.maxY > DirtyMax) DirtyMax = w.maxY;
            }
            return count;
        }

        void CutTile(int slot)
        {
            var work = _work[slot];
            var s = _stamp;
            float round = _round;
            work.count = 0;
            work.removed = 0f;
            work.minY = Size;
            work.maxY = -1;
            work.changes.Clear();

            int tx = work.tile % Tiles, ty = work.tile / Tiles;
            for (int y = ty * Tile; y < (ty + 1) * Tile; y++)
            for (int x = tx * Tile; x < (tx + 1) * Tile; x++)
            {
                int i = y * Size + x;
                if (Density[i] <= 0f || !s.blend && Length[i] <= s.length) continue;
                Vector3 d = _pos[i] - s.centre;
                float height = Vector3.Dot(d, s.normal);
                if (height > 0.018f || height < -0.018f) continue;           // the blade is flat: it cannot reach round the head
                if (Vector3.Dot(_nrm[i], s.normal) < 0.4f) continue;

                float qx = Mathf.Max(Mathf.Abs(Vector3.Dot(d, s.across)) - (s.halfWidth - round), 0f);
                float qy = Mathf.Max(Mathf.Abs(Vector3.Dot(d, s.along)) - (s.halfDepth - round), 0f);
                float sd = Mathf.Sqrt(qx * qx + qy * qy) - round;
                if (sd > 0f) continue;

                float edge = Mathf.Clamp01(1f + sd / EdgeSoft);
                float target = s.length + (s.crisp ? 0f : edge * edge * EdgeLift);
                if (s.blend)
                {
                    if (s.limited && _pos[i].y > s.ceiling + Feather) continue;
                    target = Mathf.Lerp(Length[i], Softened(x, y), Mathf.Clamp01(-sd / 0.003f));   // fades out at the blade's sides
                    if (Length[i] - target < 0.00005f) continue;
                }
                else if (s.limited)
                {
                    // a soft step across the line, so neighbouring guards blend
                    float over = Mathf.Clamp01((_pos[i].y - s.ceiling + Feather) / (2f * Feather));
                    if (over >= 1f) continue;
                    target = Mathf.Max(target, Mathf.Lerp(s.length, s.above, Mathf.SmoothStep(0f, 1f, over)));
                }
                float old = Length[i];
                if (old <= target) continue;

                if (_stroke != null && _strokeMark[i] != _strokeId)
                {
                    _strokeMark[i] = _strokeId;
                    work.changes.Add(new Change(i, old));
                }
                Length[i] = target;
                work.removed += (old - target) * Density[i];
                if (work.count++ % 97 == 0) work.where = _pos[i];
                if (y < work.minY) work.minY = y;
                if (y > work.maxY) work.maxY = y;
            }
        }

        /// <summary>
        /// The length a cell should have for the lines around it to read as a smooth ramp: the longer side of a
        /// step comes down to meet the shorter one. Never below the shortest hair nearby, never longer than now.
        /// </summary>
        float Softened(int x, int y)
        {
            int i = y * Size + x;
            int j = x + 4 < Size && Density[i + 4] > 0f ? i + 4 : x >= 4 ? i - 4 : i;
            float texel = Mathf.Clamp((_pos[j] - _pos[i]).magnitude / 4f, 0.0002f, 0.002f);
            float reach = BlendReach / texel;

            float src = _source[i], sum = src, low = src;
            for (int ring = 1; ring <= 3; ring++)
            for (int k = 0; k < 8; k++)
            {
                float r = reach * ring / 3f, a = (k + ring * 0.33f) * Mathf.PI / 4f;
                int nx = x + Mathf.RoundToInt(Mathf.Cos(a) * r), ny = y + Mathf.RoundToInt(Mathf.Sin(a) * r);
                float v = src;                                      // off the hair counts as no line at all
                if (nx >= 0 && nx < Size && ny >= 0 && ny < Size && Density[ny * Size + nx] > 0f) v = _source[ny * Size + nx];
                sum += v;
                if (v < low) low = v;
            }
            return Mathf.Min(Length[i], Mathf.Max(low, 2f * sum / 25f - src));
        }

        void Restore(List<Change> changes)
        {
            foreach (var c in changes)
            {
                Length[c.index] = c.before;
                int y = c.index / Size;
                if (y < DirtyMin) DirtyMin = y;
                if (y > DirtyMax) DirtyMax = y;
            }
        }

        void MarkAll() { DirtyMin = 0; DirtyMax = Size - 1; }
        public void ClearDirty() { DirtyMin = Size; DirtyMax = -1; }
    }
}
