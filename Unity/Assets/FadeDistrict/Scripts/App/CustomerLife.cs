using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// The customer's eyes. They blink, make small eye movements, glance at the tool when it comes into view and
    /// close while it works near them. The head itself stays still, as a good customer's does.
    /// </summary>
    public class CustomerLife : MonoBehaviour
    {
        struct LidVertex { public int index; public Vector3 centre; public float angle; }

        class Lids
        {
            public Mesh mesh;
            public Vector3[] rest, live;
            public readonly List<LidVertex> vertices = new();
        }

        FadeApp _app;
        readonly List<Lids> _lids = new();
        Mesh _eyes;
        Vector3[] _eyeRest, _eyeNormals, _eyeLive, _eyeLiveNormals;
        readonly Vector3[] _centre = new Vector3[2];
        float _radius;

        float _closed, _shown = -1f, _blinkAt = 2f, _blinkTime = -1f, _lookAt;
        Vector2 _gaze, _gazeTarget, _gazeShown = new(99f, 99f);

        /// <summary>Tests hold the lids at a fixed amount; below zero means behave normally.</summary>
        public float ForceClosed = -1f;

        public void Init(FadeApp app, Mesh skin, Mesh eyes, Mesh lashes)
        {
            _app = app;
            _eyes = eyes;
            _eyes.MarkDynamic();
            _eyeRest = eyes.vertices;
            _eyeNormals = eyes.normals;
            _eyeLive = (Vector3[])_eyeRest.Clone();
            _eyeLiveNormals = (Vector3[])_eyeNormals.Clone();

            var count = new int[2];
            foreach (var p in _eyeRest) { int s = Side(p); _centre[s] += p; count[s]++; }
            for (int s = 0; s < 2; s++) _centre[s] /= Mathf.Max(count[s], 1);
            foreach (var p in _eyeRest) _radius += Vector3.Distance(p, _centre[Side(p)]) / _eyeRest.Length;

            var (upper, lower) = Margins(lashes.vertices);
            _lids.Add(Lid(skin, false, upper, lower));
            _lids.Add(Lid(lashes, true, upper, lower));
        }

        static int Side(Vector3 p) => p.x < 0f ? 0 : 1;

        /// <summary>Angle of a point above the eye's forward direction (the face looks along -z).</summary>
        static float Elevation(Vector3 d) => Mathf.Atan2(d.y, -d.z);

        const int Bins = 8;
        float Across(Vector3 d) => d.x / (_radius * 1.35f);
        static int Bin(float across) => Mathf.Clamp((int)((across + 1f) * 0.5f * Bins), 0, Bins - 1);

        /// <summary>Where the lids meet the eye, read from the roots of the lashes.</summary>
        (float[,] upper, float[,] lower) Margins(Vector3[] lashes)
        {
            var near = new float[2, Bins, 2];
            var upper = new float[2, Bins];
            var lower = new float[2, Bins];
            for (int s = 0; s < 2; s++)
            for (int b = 0; b < Bins; b++)
            {
                near[s, b, 0] = near[s, b, 1] = float.MaxValue;
                float x = (b + 0.5f) / Bins * 2f - 1f, open = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                upper[s, b] = 0.34f * open;
                lower[s, b] = -0.30f * open;
            }
            foreach (var p in lashes)
            {
                int s = Side(p);
                Vector3 d = p - _centre[s];
                int b = Bin(Across(d)), half = d.y > 0f ? 0 : 1;
                float r = d.magnitude;
                if (r >= near[s, b, half]) continue;          // the root is the lash vertex closest to the eye
                near[s, b, half] = r;
                if (half == 0) upper[s, b] = Elevation(d); else lower[s, b] = Elevation(d);
            }
            // keep within what a human eye opening measures
            for (int s = 0; s < 2; s++)
            for (int b = 0; b < Bins; b++)
            {
                float x = (b + 0.5f) / Bins * 2f - 1f, open = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                upper[s, b] = Mathf.Clamp(upper[s, b], 0.12f * open, 0.46f * open);
                lower[s, b] = Mathf.Clamp(lower[s, b], -0.46f * open, -0.10f * open);
            }
            return (upper, lower);
        }

        Lids Lid(Mesh mesh, bool isLash, float[,] upper, float[,] lower)
        {
            mesh.MarkDynamic();
            var lids = new Lids { mesh = mesh, rest = mesh.vertices };
            lids.live = (Vector3[])lids.rest.Clone();
            for (int i = 0; i < lids.rest.Length; i++)
            {
                Vector3 p = lids.rest[i];
                int s = Side(p);
                Vector3 d = p - _centre[s];
                float across = Across(d), r = new Vector2(d.y, d.z).magnitude;
                if (Mathf.Abs(across) >= 1f || -d.z < _radius * 0.3f || r > _radius * (isLash ? 2.4f : 1.55f)) continue;
                // interpolate the margins between bins so the lid edge stays smooth
                float f = Mathf.Clamp((across + 1f) * 0.5f * Bins - 0.5f, 0f, Bins - 1.001f);
                int b = (int)f;
                float up = Mathf.Lerp(upper[s, b], upper[s, b + 1], f - b), down = Mathf.Lerp(lower[s, b], lower[s, b + 1], f - b);
                float angle = Elevation(d);
                if (angle < (isLash ? (up + down) * 0.5f : up - 0.05f)) continue;
                float weight = isLash ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (angle - up) / 0.55f);
                if (!isLash) weight *= 1f - Mathf.SmoothStep(0f, 1f, (r / _radius - 1.22f) / 0.22f);
                weight *= 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(across) - 0.75f) / 0.25f);
                if (weight <= 0.001f) continue;
                lids.vertices.Add(new LidVertex { index = i, centre = _centre[s], angle = weight * Mathf.Max(0f, up - down + (isLash ? 0.10f : 0.15f)) });
            }
            return lids;
        }

        void Update()
        {
            float time = Time.time;
            var tool = _app.Clipper;
            Vector3 p = tool.Position;
            // working on the forehead or temples: a customer shuts their eyes against the clippings
            bool nearEyes = tool.IsDown && p.z < -0.045f && p.y > _app.Head.eyeY - 0.03f && p.y < _app.Head.eyeY + 0.085f;

            if (time >= _blinkAt)
            {
                _blinkTime = 0f;
                _blinkAt = time + Random.Range(2.2f, 6f);
            }
            float blink = 0f;
            if (_blinkTime >= 0f)
            {
                _blinkTime += Time.deltaTime;
                // shut quickly, open a little slower
                blink = _blinkTime < 0.07f ? _blinkTime / 0.07f : 1f - (_blinkTime - 0.07f) / 0.13f;
                if (_blinkTime >= 0.2f) { _blinkTime = -1f; blink = 0f; }
            }
            _closed = Mathf.MoveTowards(_closed, nearEyes ? 0.92f : 0f, Time.deltaTime * 4f);
            float amount = ForceClosed >= 0f ? ForceClosed : Mathf.Max(_closed, Mathf.Clamp01(blink));
            if (Mathf.Abs(amount - _shown) > 0.004f) Close(amount);

            // eyes: mostly ahead, with small shifts; a glance when the tool is at the side but still in sight
            bool inSight = tool.IsDown && p.z < 0.02f && Mathf.Abs(p.x) > 0.035f;
            if (inSight) _gazeTarget = new Vector2(Mathf.Sign(p.x) * 13f, Mathf.Clamp((p.y - _app.Head.eyeY) * 120f, -5f, 7f));
            else if (time >= _lookAt)
            {
                _lookAt = time + Random.Range(0.9f, 3.2f);
                _gazeTarget = Random.value < 0.6f ? Vector2.zero : new Vector2(Random.Range(-5f, 5f), Random.Range(-2.5f, 2f));
            }
            if (ForceClosed >= 0f) _gazeTarget = Vector2.zero;
            _gaze = Vector2.Lerp(_gaze, _gazeTarget, 1f - Mathf.Exp(-Time.deltaTime * 22f));   // eyes jump, they do not drift
            if ((_gaze - _gazeShown).sqrMagnitude > 0.01f) Look(_gaze);
        }

        void Close(float amount)
        {
            _shown = amount;
            foreach (var lids in _lids)
            {
                foreach (var v in lids.vertices)
                {
                    Vector3 d = lids.rest[v.index] - v.centre;
                    float a = v.angle * amount, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float y = d.y, forward = -d.z;
                    d.y = y * c - forward * s;
                    d.z = -(y * s + forward * c);
                    lids.live[v.index] = v.centre + d;
                }
                lids.mesh.vertices = lids.live;
            }
        }

        void Look(Vector2 gaze)
        {
            _gazeShown = gaze;
            // positive x looks towards +x, positive y looks up
            var turn = Quaternion.Euler(gaze.y, -gaze.x, 0f);
            for (int i = 0; i < _eyeRest.Length; i++)
            {
                Vector3 centre = _centre[Side(_eyeRest[i])];
                _eyeLive[i] = centre + turn * (_eyeRest[i] - centre);
                _eyeLiveNormals[i] = turn * _eyeNormals[i];
            }
            _eyes.vertices = _eyeLive;
            _eyes.normals = _eyeLiveNormals;
        }
    }
}
