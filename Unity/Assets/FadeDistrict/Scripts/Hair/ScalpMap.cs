using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// Maps the head to a flat square by looking down from the crown (azimuthal equidistant projection).
    /// The whole hair area is one piece, so there is no seam anywhere a clipper can go.
    /// The shader twin of Uv() is in Shaders/FDCommon.hlsl.
    /// </summary>
    public static class ScalpMap
    {
        public const float ThetaMax = 150f * Mathf.Deg2Rad;

        /// <summary>Whether a point falls inside the mapped cap (not too close to straight below the centre).</summary>
        public static bool Contains(Vector3 p) => p.y > p.magnitude * Mathf.Cos(ThetaMax - 0.1f);

        public static Vector2 Uv(Vector3 p)
        {
            float theta = Mathf.Acos(Mathf.Clamp(p.y / Mathf.Max(p.magnitude, 1e-5f), -1f, 1f));
            float phi = Mathf.Atan2(p.x, -p.z);   // 0 = face, 180 = back
            float r = theta / ThetaMax * 0.5f;
            return new Vector2(0.5f + r * Mathf.Sin(phi), 0.5f + r * Mathf.Cos(phi));
        }

        // Natural male hairline: (degrees from the face, metres above eye level). Mirrored left/right.
        static readonly Vector2[] Hairline =
        {
            new(0, 0.067f), new(20, 0.069f), new(36, 0.073f), new(48, 0.064f), new(58, 0.042f),
            new(66, -0.010f), new(72, -0.018f), new(79, -0.015f), new(84, 0.022f), new(94, 0.029f),
            new(106, 0.026f), new(116, 0.012f), new(126, -0.018f), new(140, -0.043f), new(160, -0.052f), new(180, -0.056f)
        };

        public static float HairlineHeight(float degreesFromFace)
        {
            float a = Mathf.Abs(degreesFromFace);
            for (int i = 1; i < Hairline.Length; i++)
                if (a <= Hairline[i].x)
                    return Mathf.Lerp(Hairline[i - 1].y, Hairline[i].y, Mathf.InverseLerp(Hairline[i - 1].x, Hairline[i].x, a));
            return Hairline[Hairline.Length - 1].y;
        }

        /// <summary>0 = bare skin, 1 = full natural density.</summary>
        public static float Density(Vector3 p, float eyeY)
        {
            float phi = Mathf.Atan2(p.x, -p.z) * Mathf.Rad2Deg;
            // Irregular, soft edge so the natural hairline is not a ruled line.
            float wobble = (Mathf.PerlinNoise(p.x * 260f + 11f, p.z * 260f + p.y * 190f) - 0.5f) * 0.0045f
                         + (Mathf.PerlinNoise(p.x * 900f + 3f, p.y * 900f + p.z * 700f) - 0.5f) * 0.002f;
            float above = p.y - eyeY - HairlineHeight(phi) + wobble;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.0025f, 0.0045f, above));
        }
    }
}
