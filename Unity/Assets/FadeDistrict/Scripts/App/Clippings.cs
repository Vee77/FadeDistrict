using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// Cut hair: it drops from the blade, settles on the cape, shoulders and face, and stays until brushed off.
    /// Each piece is one thin quad in a single mesh, and needs only one ray to know where it will land.
    /// </summary>
    public class Clippings : MonoBehaviour
    {
        const int Capacity = 3500;
        const float Gravity = 1.1f, TopSpeed = 0.42f, Width = 0.00042f, Floor = -0.6f;

        enum State : byte { Gone, Falling, Lying }

        struct Piece
        {
            public State state;
            public Vector3 from, to, at, side, along;    // where it started, where it will lie, where it is now
            public Vector3 lieSide, lieAlong;
            public float speed, drop;
            public bool lands;
        }

        readonly Piece[] _pieces = new Piece[Capacity];
        readonly Vector3[] _verts = new Vector3[Capacity * 4];
        MeshCollider _head, _cape;
        Mesh _mesh;
        float _eyeY;
        int _next, _falling;
        bool _dirty;

        public int Lying { get; private set; }

        public void Init(Material material, MeshCollider head, MeshCollider cape, float eyeY)
        {
            _head = head;
            _cape = cape;
            _eyeY = eyeY;
            var go = new GameObject("clippings");
            var tris = new int[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            _mesh = new Mesh { name = "clippings", vertices = _verts, triangles = tris };
            _mesh.MarkDynamic();
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Lets 'count' pieces of roughly this length go from the blade.</summary>
        public void Drop(Vector3 where, Vector3 normal, int count, float length)
        {
            for (int n = 0; n < count; n++)
            {
                var start = where + Random.insideUnitSphere * 0.009f + normal * 0.006f;
                var p = new Piece { state = State.Falling, from = start, at = start, speed = Random.Range(0f, 0.05f) };
                p.lands = Land(start, normal, out var point, out var up);
                p.to = p.lands ? point + up * Random.Range(0.0008f, 0.0022f) : new Vector3(start.x + normal.x * 0.05f, Floor, start.z + normal.z * 0.05f);
                p.drop = Mathf.Max(start.y - p.to.y, 0.001f);
                float l = length * Random.Range(0.6f, 1.3f) * 0.5f;
                p.along = Random.onUnitSphere * l;
                p.side = Vector3.Cross(p.along, Random.onUnitSphere).normalized * (Width * 0.5f);
                var flat = Vector3.ProjectOnPlane(Random.onUnitSphere, p.lands ? up : Vector3.up).normalized;
                p.lieAlong = flat * l;
                p.lieSide = Vector3.Cross(p.lands ? up : Vector3.up, flat).normalized * (Width * 0.5f);
                Put(p);
            }
        }

        /// <summary>Where a piece let go here comes to rest: the face if it is in the way, otherwise the cape.</summary>
        bool Land(Vector3 start, Vector3 normal, out Vector3 point, out Vector3 up)
        {
            var origin = start;
            if (_head.Raycast(new Ray(start, Vector3.down), out var skin, 0.5f))
            {
                bool face = skin.point.z < -0.045f && skin.point.y < _eyeY + 0.045f || skin.point.y < _eyeY - 0.05f;
                if (face && skin.normal.y > 0.2f) { point = skin.point; up = skin.normal; return true; }
                // hair on the head would hide it: let it slide off and fall past
                var out_ = new Vector3(start.x + normal.x * 0.02f, 0f, start.z + normal.z * 0.02f).normalized;
                origin = new Vector3(out_.x * Random.Range(0.10f, 0.19f), start.y, out_.z * Random.Range(0.09f, 0.16f));
            }
            if (_cape.Raycast(new Ray(origin, Vector3.down), out var cloth, 0.8f)) { point = cloth.point; up = cloth.normal; return true; }
            point = default;
            up = Vector3.up;
            return false;
        }

        void Put(in Piece p)
        {
            var old = _pieces[_next].state;          // when full, the oldest makes way
            if (old == State.Lying) Lying--;
            else if (old == State.Falling) _falling--;
            _pieces[_next] = p;
            _falling++;
            Shape(_next);
            _next = (_next + 1) % Capacity;
        }

        /// <summary>Sweeps away what lies within 'radius' of a point. Returns how many pieces went.</summary>
        public int Brush(Vector3 centre, Vector3 sweep, float radius)
        {
            int gone = 0;
            var push = sweep.sqrMagnitude > 1e-8f ? sweep.normalized : Vector3.down;
            for (int i = 0; i < Capacity; i++)
            {
                if (_pieces[i].state != State.Lying || (_pieces[i].at - centre).sqrMagnitude > radius * radius) continue;
                var p = _pieces[i];
                p.state = State.Falling;
                p.lands = false;
                p.from = p.at;
                p.to = p.at + push * Random.Range(0.05f, 0.14f) + Random.insideUnitSphere * 0.03f;
                p.to.y = Floor;
                p.drop = Mathf.Max(p.from.y - Floor, 0.001f);
                p.speed = 0.15f;
                _pieces[i] = p;
                Lying--;
                _falling++;
                gone++;
            }
            return gone;
        }

        public void Clear()
        {
            System.Array.Clear(_pieces, 0, Capacity);
            System.Array.Clear(_verts, 0, _verts.Length);
            Lying = _falling = _next = 0;
            _dirty = true;
        }

        void Shape(int i)
        {
            int v = i * 4;
            ref var p = ref _pieces[i];
            if (p.state == State.Gone) _verts[v] = _verts[v + 1] = _verts[v + 2] = _verts[v + 3] = Vector3.zero;
            else
            {
                _verts[v] = p.at - p.along - p.side;
                _verts[v + 1] = p.at - p.along + p.side;
                _verts[v + 2] = p.at + p.along + p.side;
                _verts[v + 3] = p.at + p.along - p.side;
            }
            _dirty = true;
        }

        /// <summary>One step of falling.</summary>
        public void Step(float dt)
        {
            if (_falling > 0)
                for (int i = 0; i < Capacity; i++)
                {
                    ref var p = ref _pieces[i];
                    if (p.state != State.Falling) continue;
                    p.speed = Mathf.Min(TopSpeed, p.speed + Gravity * dt);
                    float y = p.at.y - p.speed * dt;
                    float t = Mathf.Clamp01((p.from.y - y) / p.drop);
                    // drifts out sideways early, then drops straight
                    var flat = Vector3.Lerp(p.from, p.to, 1f - (1f - t) * (1f - t));
                    p.at = new Vector3(flat.x, y, flat.z);
                    if (t >= 1f)
                    {
                        _falling--;
                        if (p.lands)
                        {
                            p.state = State.Lying;
                            p.at = p.to;
                            p.along = p.lieAlong;
                            p.side = p.lieSide;
                            Lying++;
                        }
                        else p.state = State.Gone;
                    }
                    Shape(i);
                }
            if (!_dirty) return;
            _mesh.vertices = _verts;
            _dirty = false;
        }

        void Update() => Step(Time.deltaTime);
    }
}
