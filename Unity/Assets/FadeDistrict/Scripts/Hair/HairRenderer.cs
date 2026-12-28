using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>Draws the hair from a HairField: GPU strands, plus the data the scalp shader reads.</summary>
    public class HairRenderer : System.IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Strand
        {
            public Vector3 root; public float rand;
            public Vector3 normal; public float lockSeed;
            public Vector3 flow; public float u;
            public Vector3 clump; public float v;
        }

        struct Chunk { public int start, count; public Vector3 normal; public MaterialPropertyBlock block; }

        public const int Segments = 4;

        readonly HairField _field;
        readonly Material _material;
        readonly HairData _length;
#if UNITY_WEBGL
        readonly Texture2D _strands;               // four texels to a strand
#else
        readonly GraphicsBuffer _strands;
#endif
        readonly Texture2D _density;
        readonly List<Chunk> _chunks = new();

        public int StrandCount { get; }
        public int DrawnStrands { get; private set; }

        public HairRenderer(HairField field, HeadData head, Material material, int strandCount)
        {
            _field = field;
            _material = material;
            StrandCount = strandCount;

            _length = new HairData();
            _density = new Texture2D(HairField.Size, HairField.Size, TextureFormat.R8, true, true) { wrapMode = TextureWrapMode.Clamp };
            var bytes = new byte[HairField.Size * HairField.Size];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)Mathf.RoundToInt(field.Density[i] * 255f);
            _density.SetPixelData(bytes, 0);
            _density.Apply(true, true);

            _length.BindGlobal("_FDLength");
            Shader.SetGlobalTexture("_FDDensity", _density);
            Shader.SetGlobalInt("_FDSize", HairField.Size);

            var strands = Generate(head, strandCount);
#if UNITY_WEBGL
            const int wide = 1024;
            _strands = new Texture2D(wide, Mathf.CeilToInt(strands.Length * 4f / wide), TextureFormat.RGBAFloat, false, true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var texels = new Color[_strands.width * _strands.height];
            for (int i = 0; i < strands.Length; i++)
            {
                var s = strands[i];
                texels[i * 4] = new Color(s.root.x, s.root.y, s.root.z, s.rand);
                texels[i * 4 + 1] = new Color(s.normal.x, s.normal.y, s.normal.z, s.lockSeed);
                texels[i * 4 + 2] = new Color(s.flow.x, s.flow.y, s.flow.z, s.u);
                texels[i * 4 + 3] = new Color(s.clump.x, s.clump.y, s.clump.z, s.v);
            }
            _strands.SetPixels(texels);
            _strands.Apply(false, true);
#else
            _strands = new GraphicsBuffer(GraphicsBuffer.Target.Structured, strands.Length, Marshal.SizeOf<Strand>());
            _strands.SetData(strands);
#endif
        }

        /// <summary>Scatters roots evenly over the hair area and groups them into patches for culling.</summary>
        Strand[] Generate(HeadData head, int wanted)
        {
            var skin = head.Skin;
            var t = skin.triangles;
            var cumulative = new List<float>();
            var faces = new List<int>();
            float total = 0f;
            for (int f = 0; f < t.Length; f += 3)
            {
                Vector3 a = skin.positions[t[f]], b = skin.positions[t[f + 1]], c = skin.positions[t[f + 2]];
                Vector3 m = (a + b + c) / 3f;
                float d = Mathf.Max(ScalpMap.Density(m, head.eyeY),
                          Mathf.Max(ScalpMap.Density(a, head.eyeY), Mathf.Max(ScalpMap.Density(b, head.eyeY), ScalpMap.Density(c, head.eyeY))));
                if (d <= 0f) continue;
                if (Vector3.Dot(skin.normals[t[f]], m) <= 0f) continue;
                total += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                cumulative.Add(total);
                faces.Add(f);
            }

            var rng = new System.Random(1234);
            float R() => (float)rng.NextDouble();
            var whorl = new Vector3(0.012f, 0.085f, 0.045f);     // crown swirl, slightly off centre
            var buckets = new SortedDictionary<int, List<Strand>>();
            int made = 0, guard = 0;
            while (made < wanted && guard++ < wanted * 4)
            {
                int k = cumulative.BinarySearch(R() * total);
                if (k < 0) k = ~k;
                int f = faces[Mathf.Min(k, faces.Count - 1)];
                float r1 = Mathf.Sqrt(R()), r2 = R();
                float wa = 1f - r1, wb = r1 * (1f - r2), wc = r1 * r2;
                Vector3 p = skin.positions[t[f]] * wa + skin.positions[t[f + 1]] * wb + skin.positions[t[f + 2]] * wc;
                Vector3 n = (skin.normals[t[f]] * wa + skin.normals[t[f + 1]] * wb + skin.normals[t[f + 2]] * wc).normalized;
                float density = ScalpMap.Density(p, head.eyeY);
                if (R() >= density) continue;

                // Growth direction: away from the crown, then downwards on the sides; forward on top.
                Vector3 away = Vector3.ProjectOnPlane(p - whorl, n).normalized;
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, n);
                Vector3 front = Vector3.ProjectOnPlane(new Vector3(-0.35f, 0f, -1f), n).normalized;
                float top = Mathf.InverseLerp(0.05f, 0.085f, p.y);
                Vector3 flow = Vector3.ProjectOnPlane(away + down * 0.9f + front * (top * 1.1f), n).normalized;

                // Neighbouring strands lean towards a shared point, which makes longer hair form locks.
                const float cell = 0.008f;
                // nearest of the scattered lock centres, so locks have irregular outlines rather than square ones
                var home = new Vector3(Mathf.Round(p.x / cell), Mathf.Round(p.y / cell), Mathf.Round(p.z / cell));
                Vector3 key = home, centre = home * cell;
                float best = float.MaxValue;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var k3 = home + new Vector3(dx, dy, dz);
                    var at = (k3 + (new Vector3(Hash(k3, 1), Hash(k3, 2), Hash(k3, 3)) - Vector3.one * 0.5f) * 0.9f) * cell;
                    float d2 = (at - p).sqrMagnitude;
                    if (d2 < best) { best = d2; key = k3; centre = at; }
                }
                Vector3 clump = Vector3.ProjectOnPlane(centre - p, n);

                Vector2 uv = ScalpMap.Uv(p);
                var s = new Strand { root = p, rand = R(), normal = n, lockSeed = Hash(key, 4), flow = flow, clump = clump, u = uv.x, v = uv.y };

                float phi = Mathf.Atan2(p.x, -p.z) + Mathf.PI;
                int patch = Mathf.Clamp((int)(phi / (2f * Mathf.PI) * 8f), 0, 7) * 4 + Mathf.Clamp((int)((p.y + 0.06f) / 0.045f), 0, 3);
                if (!buckets.TryGetValue(patch, out var list)) buckets[patch] = list = new List<Strand>();
                list.Add(s);
                made++;
            }

            var all = new List<Strand>(made);
            foreach (var bucket in buckets.Values)
            {
                Vector3 n = Vector3.zero;
                foreach (var s in bucket) n += s.normal;
                var block = new MaterialPropertyBlock();
                block.SetInteger("_Offset", all.Count);
                _chunks.Add(new Chunk { start = all.Count, count = bucket.Count, normal = n.normalized, block = block });
                all.AddRange(bucket);
            }
            return all.ToArray();
        }

        static float Hash(Vector3 v, int salt)
        {
            float x = Mathf.Sin(v.x * 12.9898f + v.y * 78.233f + v.z * 37.719f + salt * 4.1414f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        public void Upload()
        {
            if (_field.DirtyMin > _field.DirtyMax) return;
            _length.Set(_field.Length, _field.DirtyMin, _field.DirtyMax - _field.DirtyMin + 1);
            _field.ClearDirty();
        }

        public void Draw(Camera camera) => DrawnStrands = Draw(camera, _material, 0);

        public int Draw(Camera camera, Material material, int layer)
        {
            int drawn = 0;
            #if UNITY_WEBGL
            material.SetTexture("_StrandMap", _strands);
#else
            material.SetBuffer("_Strands", _strands);
#endif
            Vector3 toCamera = camera.transform.position.normalized;
            foreach (var chunk in _chunks)
            {
                if (Vector3.Dot(chunk.normal, toCamera) < -0.55f) continue;   // far side of the head
                var rp = new RenderParams(material)
                {
                    layer = layer,
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * 0.5f),
                    matProps = chunk.block,
                    camera = camera,
                    receiveShadows = true
                };
                Graphics.RenderPrimitives(rp, MeshTopology.Triangles, Segments * 6, chunk.count);
                drawn += chunk.count;
            }
            return drawn;
        }

        public void Dispose()
        {
            _length?.Release();
#if UNITY_WEBGL
            Object.Destroy(_strands);
#else
            _strands?.Release();
#endif
            Object.Destroy(_density);
        }
    }
}
