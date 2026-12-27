using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FadeDistrict
{
    /// <summary>
    /// The reference card: the finished haircut shown on the same head, drawn by the same shaders from the
    /// target's length map. Three still pictures, plus one large view that can be spun.
    /// </summary>
    public class TargetPreview : MonoBehaviour
    {
        public const int Layer = 8;
        static readonly float[] CardYaw = { 35f, 90f, 180f };

        public readonly RenderTexture[] Cards = new RenderTexture[3];
        public RenderTexture Large { get; private set; }
        public float LargeYaw = 90f;
        public bool ShowLarge;

        FadeApp _app;
        Material _hair;
        GraphicsBuffer _length;
        readonly List<Material> _materials = new();
        readonly Camera[] _cameras = new Camera[4];
        int _cardFrames;

        public void Init(FadeApp app, List<(Mesh mesh, Material material)> parts)
        {
            _app = app;
            _length = new GraphicsBuffer(GraphicsBuffer.Target.Structured, HairField.Size * HairField.Size, sizeof(float));
            _hair = Copy(app.hairMaterial);

            foreach (var (mesh, material) in parts)
            {
                var go = new GameObject("preview " + mesh.name) { layer = Layer };
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Copy(material);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            for (int i = 0; i < _cameras.Length; i++)
            {
                var texture = new RenderTexture(i < 3 ? 256 : 640, i < 3 ? 220 : 560, 24) { antiAliasing = 4 };
                if (i < 3) Cards[i] = texture; else Large = texture;
                var cam = new GameObject("preview camera " + i).AddComponent<Camera>();
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.14f, 0.125f);
                cam.fieldOfView = 28f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 3f;
                cam.targetTexture = texture;
                cam.depth = -10 + i;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cam.enabled = false;
                _cameras[i] = cam;
                if (i < 3) Aim(cam, CardYaw[i], i == 2 ? 8f : 4f);
            }
        }

        Material Copy(Material source)
        {
            var m = new Material(source);
            m.SetBuffer("_FDLength", _length);      // this copy draws the target, not the haircut
            m.SetFloat("_FDShowMap", 0f);
            m.SetVector("_FDBrushPos", Vector4.zero);
            m.SetVector("_FDGuide", Vector4.zero);
            _materials.Add(m);
            return m;
        }

        static void Aim(Camera cam, float yaw, float pitch)
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 0.002f, 0f) - rotation * Vector3.forward * 0.56f, rotation);
        }

        /// <summary>Before and after: side then back, as he walked in and as he is now.</summary>
        public readonly RenderTexture[] Then = new RenderTexture[2], Now = new RenderTexture[2];
        public bool Comparing => _jobs.Count > 0;

        readonly Queue<(float[] lengths, RenderTexture into, float yaw)> _jobs = new();
        int _jobFrame;
        float[] _cardLengths;

        public void Compare(float[] before, float[] after)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!Then[i]) Then[i] = new RenderTexture(440, 380, 24) { antiAliasing = 4 };
                if (!Now[i]) Now[i] = new RenderTexture(440, 380, 24) { antiAliasing = 4 };
            }
            _jobs.Clear();
            _jobFrame = 0;
            _jobs.Enqueue((before, Then[0], 100f));
            _jobs.Enqueue((before, Then[1], 180f));
            _jobs.Enqueue(((float[])after.Clone(), Now[0], 100f));
            _jobs.Enqueue(((float[])after.Clone(), Now[1], 180f));
        }

        /// <summary>One comparison picture at a time, borrowing the large view's camera.</summary>
        void Develop()
        {
            var job = _jobs.Peek();
            var cam = _cameras[3];
            if (_jobFrame == 0) _length.SetData(job.lengths);
            cam.targetTexture = job.into;
            cam.enabled = true;
            Aim(cam, job.yaw, 6f);
            _app.Hair.Draw(cam, _hair, Layer);
            for (int i = 0; i < 3; i++) _cameras[i].enabled = false;
            if (++_jobFrame < 3) return;
            _jobFrame = 0;
            _jobs.Dequeue();
            if (_jobs.Count > 0) return;
            cam.targetTexture = Large;
            cam.enabled = false;
            if (_cardLengths != null) { _length.SetData(_cardLengths); _cardFrames = 4; }
        }

        public void Show(TargetHaircut target)
        {
            _cardLengths = target.Exact;
            _length.SetData(target.Exact);
            _cardFrames = 4;                         // the pictures only need drawing when the target changes
        }

        public void Tick()
        {
            if (_jobs.Count > 0) { Develop(); return; }
            bool cards = _cardFrames > 0;
            if (cards) _cardFrames--;
            for (int i = 0; i < _cameras.Length; i++)
            {
                bool on = i < 3 ? cards : ShowLarge;
                _cameras[i].enabled = on;
                if (!on) continue;
                if (i == 3) Aim(_cameras[i], LargeYaw, 6f);
                _app.Hair.Draw(_cameras[i], _hair, Layer);
            }
        }

        void OnDestroy()
        {
            _length?.Release();
            foreach (var m in _materials) Destroy(m);
            foreach (var t in Cards) if (t) t.Release();
            if (Large) Large.Release();
            foreach (var t in Then) if (t) t.Release();
            foreach (var t in Now) if (t) t.Release();
        }
    }
}
