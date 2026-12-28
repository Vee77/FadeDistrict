using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// The clipper, its comb guards and the T-blade trimmer: original unbranded designs built in code.
    /// Local axes: x across the blade, y towards the teeth, z away from the scalp. The origin is the cutting edge.
    /// </summary>
    public class ToolModels
    {
        static readonly Color Gunmetal = new(0.050f, 0.047f, 0.045f), Copper = new(0.62f, 0.34f, 0.19f),
                              Chrome = new(0.72f, 0.72f, 0.74f), Rubber = new(0.018f, 0.017f, 0.016f);

        readonly Material _material;
        readonly Transform _root, _clipper, _trimmer, _lever, _guardMount, _brush;
        readonly Dictionary<int, GameObject> _guards = new();

        public ToolModels(Material material)
        {
            _material = material;
            var clipper = Gear.Using(Gear.Kind.Clipper);
            var edger = Gear.Using(Gear.Kind.Trimmer);
            _root = new GameObject("tools").transform;
            _clipper = Group("clipper", _root);
            _trimmer = Group("trimmer", _root);
            _guardMount = Group("guard", _clipper);

            // ---- clipper: flat chrome blade, waisted body tipped away from the head, lever on the side
            Prism(_clipper, "blade", Chrome, 0.75f, 0.9f, -0.020f, 0.020f, V(-0.010f, 0.0004f), V(0.0016f, 0.0004f), V(0.0016f, 0.0022f), V(-0.010f, 0.0038f));
            Teeth(_clipper, 25, 0.0200f, 0.0016f, 0.0046f, 0.0004f, 0.0017f);
            Prism(_clipper, "cutter", Chrome, 0.6f, 0.8f, -0.016f, 0.016f, V(-0.009f, 0.0038f), V(-0.001f, 0.0026f), V(-0.001f, 0.0040f), V(-0.009f, 0.0052f));
            foreach (float x in new[] { -0.009f, 0.009f }) Disc(_clipper, Gunmetal, new Vector3(x, -0.0065f, 0.0050f), 0.0022f, 0.0012f);

            var body = Group("body", _clipper);
            body.localPosition = new Vector3(0, -0.008f, 0.001f);
            body.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            Loft(body, "shell", clipper.body, 0.35f, 0.55f, (0.000f, 0.042f, 0.008f, 0.004f), (-0.012f, 0.046f, 0.019f, 0.009f),
                 (-0.030f, 0.040f, 0.026f, 0.012f), (-0.052f, 0.035f, 0.027f, 0.012f), (-0.076f, 0.040f, 0.028f, 0.012f),
                 (-0.092f, 0.036f, 0.023f, 0.011f), (-0.098f, 0.020f, 0.012f, 0.010f));
            Loft(body, "faceplate", clipper.accent, 0.85f, 1f, (-0.006f, 0.024f, 0.002f, 0.0152f), (-0.013f, 0.031f, 0.003f, 0.0188f),
                 (-0.030f, 0.026f, 0.003f, 0.0252f), (-0.044f, 0.018f, 0.002f, 0.0256f));
            for (int i = 0; i < 6; i++)
                Loft(body, "rib", Rubber, 0.15f, 0f, (-0.056f - i * 0.0055f, 0.024f, 0.002f, 0.0256f), (-0.0588f - i * 0.0055f, 0.024f, 0.002f, 0.0257f));
            Loft(body, "tail band", clipper.accent, 0.8f, 1f, (-0.0915f, 0.0375f, 0.0245f, 0.011f), (-0.0945f, 0.0335f, 0.0215f, 0.011f));
            _lever = Group("lever", body);
            _lever.localPosition = new Vector3(0.0215f, -0.030f, 0.012f);
            Prism(_lever, "paddle", Chrome, 0.7f, 0.95f, -0.001f, 0.0035f, V(0.016f, -0.002f), V(0.018f, 0.002f), V(-0.014f, 0.004f), V(-0.016f, -0.004f));
            Disc(_lever, Gunmetal, new Vector3(0.0040f, -0.010f, 0f), 0.0035f, 0.0012f, Vector3.right);

            // ---- trimmer: wide thin T-blade on a narrow neck, slim knurled body
            Prism(_trimmer, "t blade", Chrome, 0.75f, 0.9f, -0.0120f, 0.0120f, V(-0.0040f, 0.0002f), V(0.0008f, 0.0002f), V(0.0008f, 0.0012f), V(-0.0040f, 0.0024f));
            Teeth(_trimmer, 27, 0.0120f, 0.0008f, 0.0020f, 0.0002f, 0.0009f);
            var slim = Group("body", _trimmer);
            slim.localPosition = new Vector3(0, -0.003f, 0.001f);
            slim.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            Loft(slim, "neck", Chrome, 0.7f, 0.95f, (0.000f, 0.012f, 0.003f, 0.002f), (-0.016f, 0.011f, 0.008f, 0.005f));
            Loft(slim, "head", edger.body, 0.5f, 0.7f, (-0.014f, 0.016f, 0.010f, 0.006f), (-0.028f, 0.027f, 0.022f, 0.010f));
            Loft(slim, "grip", edger.accent, 0.7f, 1f, (-0.028f, 0.027f, 0.022f, 0.010f), (-0.040f, 0.022f, 0.020f, 0.010f),
                 (-0.078f, 0.024f, 0.022f, 0.010f), (-0.098f, 0.022f, 0.020f, 0.010f));
            for (int i = 0; i < 11; i++)
                Loft(slim, "knurl", Gunmetal, 0.4f, 0.5f, (-0.044f - i * 0.0031f, 0.0246f, 0.0226f, 0.010f), (-0.0452f - i * 0.0031f, 0.0246f, 0.0226f, 0.010f));
            Loft(slim, "cap", Gunmetal, 0.5f, 0.6f, (-0.098f, 0.022f, 0.020f, 0.010f), (-0.104f, 0.016f, 0.014f, 0.010f));

            // ---- neck brush: a turned wooden handle, a copper collar and a soft head of bristles
            _brush = Group("neck brush", new GameObject("brush mount").transform);
            var wood = new Color(0.16f, 0.085f, 0.040f);
            var hairs = new Color(0.52f, 0.44f, 0.33f);
            for (int i = 0; i < 90; i++)
            {
                // a sunflower spread fills the round head evenly
                float r = Mathf.Sqrt((i + 0.5f) / 90f), a = i * 2.39996f;
                var root = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float x = root.x * 0.011f, y = root.y * 0.007f, fan = 1f + 0.55f * r * r;
                Loft2(_brush, "bristle", hairs, x * fan, y * fan, 0.001f + r * r * 0.004f, x, y, 0.024f, 0.00045f);
            }
            var grip = Group("grip", _brush);
            grip.localRotation = Quaternion.Euler(90f, 0f, 0f);      // the shapes run along y; stand them out from the scalp
            Loft(grip, "collar", Copper, 0.8f, 1f, (0.023f, 0.021f, 0.015f, 0f), (0.033f, 0.021f, 0.015f, 0f));
            Loft(grip, "handle", wood, 0.55f, 0f, (0.033f, 0.016f, 0.012f, 0f), (0.046f, 0.010f, 0.009f, 0f),
                 (0.074f, 0.015f, 0.013f, 0f), (0.084f, 0.006f, 0.005f, 0f));
            _brush.parent.gameObject.SetActive(false);

            _root.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            Object.Destroy(_root.gameObject);
            Object.Destroy(_brush.parent.gameObject);
        }

        /// <summary>One tapering bristle from the collar (x1, y1, z1) out to its tip (x0, y0, z0).</summary>
        void Loft2(Transform parent, string name, Color color, float x0, float y0, float z0, float x1, float y1, float z1, float thick)
        {
            var mesh = new MeshBuilder();
            var top = new Vector3(x1, y1, z1);
            var tip = new Vector3(x0, y0, z0);
            var middle = (top + tip) * 0.5f;
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.0944f, b = (k + 1) * 2.0944f;
                mesh.Face(middle, top + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * thick, top + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * thick, tip);
            }
            Part(parent, name, mesh.Build(), color, 0.2f, 0f);
        }

        /// <summary>Stands the brush with its bristle tips on the surface, handle towards the barber.</summary>
        public void PoseBrush(Vector3 point, Vector3 normal)
        {
            _root.gameObject.SetActive(false);
            var mount = _brush.parent;
            mount.gameObject.SetActive(true);
            var up = Mathf.Abs(normal.y) > 0.95f ? Vector3.forward : Vector3.up;
            mount.SetPositionAndRotation(point, Quaternion.LookRotation(normal, up));
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
            _brush.parent.gameObject.SetActive(false);
        }

        /// <summary>Stands the tool on the scalp: the comb fills the gap between blade and skin.</summary>
        public void Pose(ClipperSettings s, Vector3 point, Vector3 normal, Vector3 along, float rise, bool running)
        {
            _brush.parent.gameObject.SetActive(false);
            _root.gameObject.SetActive(true);
            _clipper.gameObject.SetActive(!s.trimmer);
            _trimmer.gameObject.SetActive(s.trimmer);

            float gap = s.LengthMm * 0.001f + 0.0003f;
            var position = point + normal * gap;
            if (running)    // the motor shakes the tool a fraction of a millimetre
                position += Vector3.Cross(normal, along) * (Mathf.Sin(Time.time * 377f) * 0.00012f);
            // blending rocks the blade off the head as it travels up
            var rock = Quaternion.AngleAxis(-Mathf.Clamp(rise * 600f, 0f, 24f), Vector3.right);
            _root.SetPositionAndRotation(position, Quaternion.LookRotation(normal, along) * rock);
            _root.localScale = new Vector3(s.precision ? (s.trimmer ? 0.3f : 0.45f) : 1f, 1f, 1f);
            _lever.localRotation = Quaternion.Euler((int)s.lever * -16f, 0f, 0f);

            int fitted = s.trimmer || s.guard == 0 ? -1 : s.guard;
            if (fitted >= 0 && !_guards.ContainsKey(fitted)) _guards[fitted] = Comb(fitted);
            foreach (var pair in _guards) pair.Value.SetActive(pair.Key == fitted);
        }

        GameObject Comb(int guard)
        {
            var group = Group("comb " + guard, _guardMount);
            var settings = new ClipperSettings { guard = guard };
            float depth = settings.LengthMm * 0.001f;
            for (int i = 0; i < 11; i++)
            {
                float x = -0.0205f + i * 0.0041f, w = i == 0 || i == 10 ? 0.0016f : 0.0010f;
                Prism(group, "tooth", Rubber, 0.45f, 0f, x - w * 0.5f, x + w * 0.5f,
                      V(-0.013f, 0.0012f), V(0.0046f, 0.0004f), V(0.0090f, -depth * 0.2f), V(0.0036f, -depth), V(-0.012f, -depth));
            }
            Prism(group, "back", Rubber, 0.45f, 0f, -0.0213f, 0.0213f, V(-0.015f, 0.0040f), V(-0.0095f, 0.0040f), V(-0.0095f, -depth), V(-0.013f, -depth));
            return group.gameObject;
        }

        // ---- shapes ----

        static Vector2 V(float y, float z) => new(y, z);

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        void Teeth(Transform parent, int count, float half, float root, float tip, float z0, float z1)
        {
            float pitch = half * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float x = -half + (i + 0.5f) * pitch;
                Prism(parent, "tooth", Chrome, 0.75f, 0.9f, x - pitch * 0.28f, x + pitch * 0.28f,
                      V(root - 0.0004f, z0), V(tip, z0), V(tip - 0.0006f, z0 + (z1 - z0) * 0.45f), V(root - 0.0004f, z1));
            }
        }

        /// <summary>A convex outline in the y-z plane, given thickness along x.</summary>
        void Prism(Transform parent, string name, Color color, float gloss, float metal, float x0, float x1, params Vector2[] outline)
        {
            var mesh = new MeshBuilder();
            var centre = Vector2.zero;
            foreach (var p in outline) centre += p / outline.Length;
            var middle = new Vector3((x0 + x1) * 0.5f, centre.x, centre.y);
            Vector3 At(float x, int i) => new(x, outline[i].x, outline[i].y);
            for (int i = 0; i < outline.Length; i++)
            {
                int j = (i + 1) % outline.Length;
                mesh.Face(middle, At(x0, i), At(x1, i), At(x1, j), At(x0, j));
                if (i > 0 && i < outline.Length - 1)
                {
                    mesh.Face(middle, At(x0, 0), At(x0, i), At(x0, i + 1));
                    mesh.Face(middle, At(x1, 0), At(x1, i), At(x1, i + 1));
                }
            }
            Part(parent, name, mesh.Build(), color, gloss, metal);
        }

        void Disc(Transform parent, Color color, Vector3 centre, float radius, float height, Vector3? axis = null)
        {
            var mesh = new MeshBuilder();
            var up = axis ?? Vector3.forward;
            var side = Vector3.Cross(up, Vector3.up).normalized;
            var other = Vector3.Cross(up, side);
            for (int i = 0; i < 16; i++)
            {
                Vector3 a = centre + (side * Mathf.Cos(i * Mathf.PI / 8) + other * Mathf.Sin(i * Mathf.PI / 8)) * radius;
                Vector3 b = centre + (side * Mathf.Cos((i + 1) * Mathf.PI / 8) + other * Mathf.Sin((i + 1) * Mathf.PI / 8)) * radius;
                mesh.Face(centre, a, b, b + up * height, a + up * height);
                mesh.Face(centre, centre + up * height, a + up * height, b + up * height);
            }
            Part(parent, "screw", mesh.Build(), color, 0.6f, 0.7f);
        }

        /// <summary>A smooth body through rounded-rectangle cross sections: (y, width, thickness, centre z).</summary>
        void Loft(Transform parent, string name, Color color, float gloss, float metal, params (float y, float w, float h, float z)[] rings)
        {
            const int N = 28;
            var mesh = new MeshBuilder();
            var index = new int[rings.Length, N];
            for (int r = 0; r < rings.Length; r++)
                for (int k = 0; k < N; k++)
                {
                    float a = k * Mathf.PI * 2f / N, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    var p = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.55f) * rings[r].w * 0.5f, rings[r].y,
                                        rings[r].z + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.55f) * rings[r].h * 0.5f);
                    index[r, k] = mesh.Add(p);
                }
            for (int r = 1; r < rings.Length; r++)
                for (int k = 0; k < N; k++)
                {
                    int k2 = (k + 1) % N;
                    var axis = new Vector3(0, (rings[r - 1].y + rings[r].y) * 0.5f, (rings[r - 1].z + rings[r].z) * 0.5f);
                    mesh.Triangle(axis, index[r - 1, k], index[r - 1, k2], index[r, k2]);
                    mesh.Triangle(axis, index[r - 1, k], index[r, k2], index[r, k]);
                }
            foreach (int r in new[] { 0, rings.Length - 1 })
            {
                var centre = new Vector3(0, rings[r].y, rings[r].z);
                var inside = new Vector3(0, rings[r == 0 ? 1 : r - 1].y, rings[r].z);
                for (int k = 0; k < N; k++)
                    mesh.Face(inside, centre, mesh.At(index[r, k]), mesh.At(index[r, (k + 1) % N]));
            }
            Part(parent, name, mesh.Build(), color, gloss, metal);
        }

        void Part(Transform parent, string name, Mesh mesh, Color color, float gloss, float metal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            block.SetFloat("_Gloss", gloss);
            block.SetFloat("_Metal", metal);
            r.SetPropertyBlock(block);
        }

        /// <summary>Collects triangles, turning each one to face away from the inside of its shape.</summary>
        class MeshBuilder
        {
            readonly List<Vector3> _v = new();
            readonly List<int> _t = new();

            public int Add(Vector3 p) { _v.Add(p); return _v.Count - 1; }
            public Vector3 At(int i) => _v[i];

            public void Triangle(Vector3 inside, int a, int b, int c)
            {
                var normal = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
                if (Vector3.Dot(normal, (_v[a] + _v[b] + _v[c]) / 3f - inside) < 0f) (b, c) = (c, b);
                _t.Add(a); _t.Add(b); _t.Add(c);
            }

            /// <summary>A flat face with its own vertices, so its edges stay sharp.</summary>
            public void Face(Vector3 inside, params Vector3[] p)
            {
                int first = _v.Count;
                _v.AddRange(p);
                for (int i = 2; i < p.Length; i++) Triangle(inside, first, first + i - 1, first + i);
            }

            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_v);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
