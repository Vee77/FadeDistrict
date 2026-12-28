using System.Collections.Generic;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>A haircut a customer asks for. Heights are metres above eye level.</summary>
    public class FadeStyle
    {
        public string name, request;
        public float skinLine, weightLine;       // where bare skin ends, and where the fade reaches the sides length
        public float buzzMm;                     // over zero: one length all over, no fade
        public const float SkinMm = 0.5f, SideMm = 8f, TopMm = 16f;
        public const int Buzz = 3;               // where the buzz cut sits in All

        public static readonly FadeStyle[] All =
        {
            new() { name = "Low fade",  request = "Low skin fade, keep it full. Guard 5 on top.",  skinLine = -0.030f, weightLine = 0.024f },
            new() { name = "Mid fade",  request = "Mid skin fade, clean blend. Guard 5 on top.",   skinLine =  0.000f, weightLine = 0.050f },
            new() { name = "High fade", request = "High skin fade, nice and tight. Guard 5 on top.", skinLine = 0.026f, weightLine = 0.072f },
            new() { name = "Buzz cut",  request = "Buzz cut, nice and easy. Guard 2 all over.", buzzMm = 6f }
        };

        /// <summary>Hair length in metres wanted at a height above eye level.</summary>
        public float LengthAt(float height)
        {
            if (buzzMm > 0f) return buzzMm * 0.001f;
            float t = Mathf.Clamp01((height - skinLine) / (weightLine - skinLine));
            // equal visual steps: length grows by a ratio, not by a fixed amount
            float mm = SkinMm * Mathf.Pow(SideMm / SkinMm, Mathf.Pow(t, 0.75f));
            float above = Mathf.Clamp01((height - weightLine) / 0.032f);
            return Mathf.Lerp(mm, TopMm, Mathf.SmoothStep(0f, 1f, above)) * 0.001f;
        }
    }

    public class ScoreReport
    {
        public int overall, accuracy, blend, symmetry;
        public float longShare, shortShare, seconds;
        public string tip;
        public int pay, tip2, rep;                // what a career job earned: commission, tip, reputation
        public int brush;                         // the part of the tip that came from brushing him off
        public int Stars => overall >= 90 ? 5 : overall >= 78 ? 4 : overall >= 62 ? 3 : overall >= 45 ? 2 : 1;
    }

    /// <summary>
    /// The target as maps over the same scalp cells as the haircut, and the judging of one against the other.
    /// Only the result is judged, never the technique, and a fade a few millimetres high or low is allowed.
    /// </summary>
    public class TargetHaircut
    {
        const float Leeway = 0.005f;          // metres of allowed fade placement
        const float Columns = 6f;             // degrees between the columns checked for blending

        public readonly FadeStyle Style;
        public readonly float[] Exact = new float[HairField.Size * HairField.Size];
        public readonly float[] Low = new float[HairField.Size * HairField.Size];
        public readonly float[] High = new float[HairField.Size * HairField.Size];

        readonly HairField _field;
        readonly float _eyeY;

        public TargetHaircut(FadeStyle style, HairField field, float eyeY)
        {
            Style = style;
            _field = field;
            _eyeY = eyeY;
            for (int i = 0; i < Exact.Length; i++)
            {
                if (field.Density[i] <= 0f) continue;
                float h = field.Position(i).y - eyeY, initial = field.Initial(i);
                Exact[i] = Mathf.Min(initial, style.LengthAt(h));
                Low[i] = Mathf.Min(initial, style.LengthAt(h - Leeway));
                High[i] = Mathf.Min(initial, style.LengthAt(h + Leeway));
            }
        }

        /// <summary>Surface points in columns up the sides and back, for judging blend and symmetry.</summary>
        public static List<int[]> SampleColumns(MeshCollider head, float eyeY)
        {
            var columns = new List<int[]>();
            for (float angle = 66f; angle <= 294f + 0.1f; angle += Columns)
            {
                var dir = Quaternion.Euler(0f, -angle, 0f) * Vector3.back;
                var cells = new List<int>();
                for (float h = -0.040f; h <= 0.085f; h += 0.002f)
                {
                    var target = new Vector3(0f, eyeY + h, 0f);
                    int cell = -1;
                    if (head.Raycast(new Ray(target + dir * 0.4f, -dir), out var hit, 1f))
                    {
                        var uv = ScalpMap.Uv(hit.point) * HairField.Size;
                        cell = Mathf.Clamp((int)uv.y, 0, HairField.Size - 1) * HairField.Size + Mathf.Clamp((int)uv.x, 0, HairField.Size - 1);
                    }
                    cells.Add(cell);
                }
                columns.Add(cells.ToArray());
            }
            return columns;
        }

        public ScoreReport Judge(List<int[]> columns, float seconds, int stride = 1)
        {
            var length = _field.Length;
            float total = 0f, good = 0f, tooLong = 0f, tooShort = 0f;
            var longAt = new float[4];
            var shortAt = new float[4];
            for (int i = 0; i < length.Length; i += stride)
            {
                if (_field.Density[i] < 0.5f) continue;
                Vector3 p = _field.Position(i);
                // the flat map squeezes area towards the edges: weigh each cell by the skin it covers
                float theta = Mathf.Acos(Mathf.Clamp(p.y / p.magnitude, -1f, 1f));
                float w = theta < 0.01f ? 1f : Mathf.Sin(theta) / theta;
                total += w;
                float l = length[i];
                int region = Region(p);
                if (l > High[i] * 1.2f + 0.0006f) { tooLong += w; longAt[region] += w; }
                else if (l < Low[i] * 0.8f - 0.0006f) { tooShort += w; shortAt[region] += w; }
                else good += w;
            }

            int pairs = 0, lines = 0;
            foreach (var column in columns)
                for (int k = 1; k < column.Length; k++)
                {
                    int a = column[k - 1], b = column[k];
                    if (a < 0 || b < 0 || _field.Density[a] < 0.5f || _field.Density[b] < 0.5f) continue;
                    pairs++;
                    float jump = Mathf.Abs(Step(length[b]) - Step(length[a]));
                    float wanted = Mathf.Abs(Step(Exact[b]) - Step(Exact[a]));
                    if (jump - wanted > 0.22f) lines++;
                }

            int mirrored = 0, uneven = 0;
            for (int c = 0; c < columns.Count / 2; c++)
            {
                int[] left = columns[c], right = columns[columns.Count - 1 - c];
                for (int k = 0; k < left.Length; k++)
                {
                    int a = left[k], b = right[k];
                    if (a < 0 || b < 0 || _field.Density[a] < 0.5f || _field.Density[b] < 0.5f) continue;
                    mirrored++;
                    if (Mathf.Abs(Step(length[a]) - Step(length[b])) > 0.30f) uneven++;
                }
            }

            var r = new ScoreReport { seconds = seconds };
            r.longShare = tooLong / total;
            r.shortShare = tooShort / total;
            r.accuracy = Percent(good / total);
            // a single hard line all the way round is about 3% of the pairs, and costs about half
            r.blend = Percent(1f - (float)lines / Mathf.Max(pairs, 1) * 16f);
            r.symmetry = Percent(1f - (float)uneven / Mathf.Max(mirrored, 1) * 2.5f);
            // a smooth, even head of uncut hair is not a fade: blend and symmetry only count as far as the lengths are right
            float earned = Mathf.Clamp01((r.accuracy - 30f) / 45f);
            r.blend = Mathf.RoundToInt(r.blend * earned);
            r.symmetry = Mathf.RoundToInt(r.symmetry * earned);
            r.overall = Mathf.RoundToInt(r.accuracy * 0.55f + r.blend * 0.28f + r.symmetry * 0.17f);
            // hair cannot be put back: a little overcutting is forgiven, a shaved head is not a haircut
            r.overall = Mathf.RoundToInt(r.overall * (1f - Mathf.Clamp01((r.shortShare - 0.12f) * 1.1f)));
            r.tip = Tip(r, longAt, shortAt, total);
            return r;
        }

        static float Step(float metres) => Mathf.Log(metres * 1000f + 0.7f);
        static int Percent(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f);

        static int Region(Vector3 p)
        {
            if (p.y > 0.07f) return 0;                                 // top
            float a = Mathf.Atan2(p.x, -p.z) * Mathf.Rad2Deg;          // 0 face, +90 the customer's left
            if (Mathf.Abs(a) > 135f) return 1;                         // back
            return a > 0f ? 2 : 3;
        }

        static string Tip(ScoreReport r, float[] longAt, float[] shortAt, float total)
        {
            string[] names = { "on top", "at the back", "on the left side", "on the right side" };
            int l = 0, s = 0;
            for (int i = 1; i < 4; i++) { if (longAt[i] > longAt[l]) l = i; if (shortAt[i] > shortAt[s]) s = i; }
            if (shortAt[s] / total > 0.04f && shortAt[s] >= longAt[l]) return $"Taken too short {names[s]}.";
            if (longAt[l] / total > 0.04f) return $"Still long {names[l]}.";
            if (r.blend < 75) return "There are hard lines to blend out.";
            if (r.symmetry < 80) return "The two sides do not match.";
            return "Clean work.";
        }
    }
}
