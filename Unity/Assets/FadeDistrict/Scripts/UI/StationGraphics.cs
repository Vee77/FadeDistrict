using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FadeDistrict
{
    // The Station look is drawn from lines and flat polygons, so it stays sharp at any screen size.

    /// <summary>A line icon, drawn on a 24 x 24 grid with y pointing down.</summary>
    public class FilledStar : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float radius = Mathf.Min(r.width, r.height) * 0.5f;
            Vector2 c = r.center;
            vh.AddVert(c, color, Vector2.zero);
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, d = i % 2 == 0 ? radius : radius * 0.45f;
                vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, color, Vector2.zero);
            }
            for (int i = 0; i < 10; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % 10);
        }
    }

    /// <summary>The crown over the shop's name.</summary>
    public class Crown : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            Vector2 At(float x, float y) => new(r.xMin + r.width * x, r.yMin + r.height * y);
            void Point(float left, float right, float tipX, float tipY)
            {
                int n = vh.currentVertCount;
                vh.AddVert(At(left, 0.22f), color, Vector2.zero);
                vh.AddVert(At(tipX, tipY), color, Vector2.zero);
                vh.AddVert(At(right, 0.22f), color, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
            }
            Point(0.10f, 0.50f, 0.00f, 0.82f);
            Point(0.26f, 0.74f, 0.50f, 1.00f);
            Point(0.50f, 0.90f, 1.00f, 0.82f);
            Strokes.Quad(vh, color, At(0.10f, 0f), At(0.10f, 0.16f), At(0.90f, 0.16f), At(0.90f, 0f));
        }
    }

    public class Strokes : MaskableGraphic
    {
        /// <summary>A neck brush: handle, collar and a fan of bristles.</summary>
        public static readonly Vector2[][] Brush =
        {
            new Vector2[] { new(10.5f, 2f), new(13.5f, 2f), new(13f, 10f), new(11f, 10f), new(10.5f, 2f) },
            new Vector2[] { new(8.5f, 10f), new(15.5f, 10f), new(15.5f, 13f), new(8.5f, 13f), new(8.5f, 10f) },
            new Vector2[] { new(9f, 13f), new(5f, 22f) }, new Vector2[] { new(10.5f, 13f), new(8.5f, 22f) },
            new Vector2[] { new(12f, 13f), new(12f, 22f) }, new Vector2[] { new(13.5f, 13f), new(15.5f, 22f) },
            new Vector2[] { new(15f, 13f), new(19f, 22f) }
        };

        public Vector2[][] paths;
        public float weight = 1.6f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (paths == null) return;
            var r = rectTransform.rect;
            float k = Mathf.Min(r.width, r.height) / 24f;
            Vector2 At(Vector2 p) => r.center + new Vector2(p.x - 12f, 12f - p.y) * k;
            foreach (var path in paths)
                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 a = At(path[i - 1]), b = At(path[i]);
                    Vector2 along = (b - a).normalized * weight * k * 0.5f, side = new(-along.y, along.x);
                    Quad(vh, color, a - along - side, a - along + side, b + along + side, b + along - side);
                }
        }

        public static void Quad(VertexHelper vh, Color32 c, Vector2 a, Vector2 b, Vector2 d, Vector2 e)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, c, Vector2.zero);
            vh.AddVert(b, c, Vector2.zero);
            vh.AddVert(d, c, Vector2.zero);
            vh.AddVert(e, c, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        static Vector2[] P(params float[] v)
        {
            var points = new Vector2[v.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return points;
        }

        public static readonly Vector2[][] Clipper =
        {
            P(7, 8, 17, 8, 16, 21, 8, 21, 7, 8), P(6, 8, 6, 5, 18, 5, 18, 8),
            P(8, 5, 8, 3), P(11, 5, 11, 3), P(14, 5, 14, 3), P(17, 5, 17, 3), P(11, 13, 13, 13)
        };
        public static readonly Vector2[][] Trimmer =
        {
            P(4, 3, 20, 3, 20, 6, 4, 6, 4, 3), P(9, 6, 15, 6, 15, 10, 16, 21, 8, 21, 9, 10, 9, 6),
            P(6, 3, 6, 1), P(9, 3, 9, 1), P(12, 3, 12, 1), P(15, 3, 15, 1), P(18, 3, 18, 1)
        };
        public static readonly Vector2[][] Scoop =
        {
            P(5, 21, 9, 20.4f, 13, 18.6f, 15.6f, 15.6f, 17.3f, 11, 18, 5), P(13, 9, 18, 4, 21, 10)
        };
        public static readonly Vector2[][] Precise =
        {
            P(12, 3, 12, 9), P(12, 15, 12, 21), P(3, 12, 9, 12), P(15, 12, 21, 12), P(11, 12, 13, 12)
        };
    }

    /// <summary>The teeth of a guard comb.</summary>
    public class CombTeeth : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            const int count = 5;
            float pitch = r.width / (count - 0.4f), body = r.yMin + r.height * 0.45f;
            for (int i = 0; i < count; i++)
            {
                float x = r.xMin + i * pitch;
                Strokes.Quad(vh, color, new Vector2(x, body), new Vector2(x, r.yMax), new Vector2(x + pitch * 0.6f, r.yMax), new Vector2(x + pitch * 0.6f, body));
            }
            Strokes.Quad(vh, color, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, body), new Vector2(r.xMax, body), new Vector2(r.xMax - 0f, r.yMin));
        }
    }

    /// <summary>A metal plate with its two inner corners clipped and a copper edge on that side.</summary>
    public class ClippedPlate : MaskableGraphic
    {
        public Color edge;
        bool _mirrored;
        public bool Mirrored { set { _mirrored = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            const float cut = 12f;
            float inner = _mirrored ? r.xMax : r.xMin, outer = _mirrored ? r.xMin : r.xMax, d = _mirrored ? -1f : 1f;
            var shape = new[]
            {
                new Vector2(inner + d * cut, r.yMax), new Vector2(outer, r.yMax), new Vector2(outer, r.yMin),
                new Vector2(inner + d * cut, r.yMin), new Vector2(inner, r.yMin + cut), new Vector2(inner, r.yMax - cut)
            };
            foreach (var p in shape) vh.AddVert(p, color, Vector2.zero);
            for (int i = 2; i < shape.Length; i++) vh.AddTriangle(0, i - 1, i);
            var side = new Vector2(d * 2f, 0f);
            for (int i = 3; i < shape.Length; i++)          // the three segments of the inner side
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Length];
                Strokes.Quad(vh, edge, a, a + side, b + side, b);
            }
        }
    }

    /// <summary>Letter spacing for one line of text.</summary>
    public class Tracking : BaseMeshEffect
    {
        public float spacing = 2f;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var verts = new List<UIVertex>();
            vh.GetUIVertexStream(verts);
            int glyphs = verts.Count / 6;
            if (glyphs < 2) return;
            var anchor = GetComponent<Text>().alignment;
            float align = ((int)anchor % 3) * 0.5f;          // left, centre, right
            float total = (glyphs - 1) * spacing;
            for (int i = 0; i < glyphs * 6; i++)
            {
                var v = verts[i];
                v.position.x += (i / 6) * spacing - total * align;
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
