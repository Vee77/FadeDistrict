using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FadeDistrict
{
    /// <summary>
    /// The shop's look, from docs/FADE_DISTRICT_ART_DIRECTION.md: matte black, antique gold, chrome and deep red.
    /// Every screen takes its colours from here.
    /// </summary>
    public static class Theme
    {
        public static readonly Color Black = Hex(0x100E0D), Charcoal = Hex(0x1D1917), Seam = Hex(0x3A3128);
        public static readonly Color Gold = Hex(0xD2A44C), GoldLight = Hex(0xF4D488), GoldDark = Hex(0x8A6425);
        public static readonly Color Red = Hex(0xB02A2C), Good = Hex(0x6FCB5A), Cream = Hex(0xF1E9D8), Soft = Hex(0xBFB4A0), Chrome = Hex(0x8C8A88);

        static Color Hex(int v) => new(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
    }

    /// <summary>
    /// A plate with clipped corners, a bevelled gold rim and a softly lit face. Drawn from polygons, so it is sharp
    /// at any size and needs no pictures. Lit, the whole face turns gold.
    /// </summary>
    public class MetalFrame : MaskableGraphic
    {
        bool _lit;
        public bool Lit { get => _lit; set { if (_lit != value) { _lit = value; SetVerticesDirty(); } } }
        public float rim = 1.6f, cut = 9f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float c = Mathf.Min(cut, r.height * 0.3f);
            // gold rim, a dark seam, then the face
            Plate(vh, r, c, Theme.GoldLight, Theme.GoldDark);
            var seam = Inset(r, rim);
            Plate(vh, seam, c - rim * 0.6f, Theme.Black, Theme.Black);
            var face = Inset(seam, 1f);
            if (_lit) { Plate(vh, face, c - rim * 0.6f - 0.6f, Theme.GoldLight, Theme.Gold * new Color(0.85f, 0.82f, 0.75f, 1f)); return; }
            Plate(vh, face, c - rim * 0.6f - 0.6f, Theme.Charcoal, Theme.Black);
            // the light that catches the top edge
            var gloss = new Rect(face.xMin + c, face.yMax - 1f, face.width - 2f * c, 1f);
            Strokes.Quad(vh, Theme.Seam, new Vector2(gloss.xMin, gloss.yMin), new Vector2(gloss.xMin, gloss.yMax),
                         new Vector2(gloss.xMax, gloss.yMax), new Vector2(gloss.xMax, gloss.yMin));
        }

        static Rect Inset(Rect r, float by) => new(r.xMin + by, r.yMin + by, r.width - 2f * by, r.height - 2f * by);

        void Plate(VertexHelper vh, Rect r, float c, Color top, Color bottom)
        {
            c = Mathf.Max(0f, c);
            var shape = new[]
            {
                new Vector2(r.xMin + c, r.yMax), new Vector2(r.xMax - c, r.yMax), new Vector2(r.xMax, r.yMax - c),
                new Vector2(r.xMax, r.yMin + c), new Vector2(r.xMax - c, r.yMin), new Vector2(r.xMin + c, r.yMin),
                new Vector2(r.xMin, r.yMin + c), new Vector2(r.xMin, r.yMax - c)
            };
            int n = vh.currentVertCount;
            foreach (var p in shape)
                vh.AddVert(p, Color.Lerp(bottom, top, Mathf.InverseLerp(r.yMin, r.yMax, p.y)) * color, Vector2.zero);
            for (int i = 2; i < shape.Length; i++) vh.AddTriangle(n, n + i - 1, n + i);
        }
    }

    /// <summary>A dial that fills clockwise from the top.</summary>
    public class Ring : MaskableGraphic
    {
        float _value;
        public float Value { set { if (!Mathf.Approximately(value, _value)) { _value = value; SetVerticesDirty(); } } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float outer = Mathf.Min(r.width, r.height) * 0.5f, inner = outer - 6f;
            const int steps = 60;
            Vector2 At(int i, float radius)
            {
                float a = Mathf.PI / 2f - i * Mathf.PI * 2f / steps;
                return r.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            for (int i = 0; i < steps; i++)
                Strokes.Quad(vh, i < _value * steps ? color : Theme.Seam, At(i, inner), At(i, outer), At(i + 1, outer), At(i + 1, inner));
        }
    }

    /// <summary>A button gives a little under the finger.</summary>
    public class Press : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        float _target = 1f;
        public void OnPointerDown(PointerEventData e) => _target = 0.95f;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        void OnDisable() { _target = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            float now = transform.localScale.x;
            if (Mathf.Approximately(now, _target)) return;
            transform.localScale = Vector3.one * Mathf.MoveTowards(now, _target, Time.unscaledDeltaTime * 0.8f);
        }
    }
}
