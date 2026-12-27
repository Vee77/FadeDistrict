using System.IO;
using System.Text;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>The head exported by ArtSource/make_head.py. Positions are relative to the skull centre.</summary>
    public class HeadData
    {
        public struct Part
        {
            public string name;
            public Vector3[] positions, normals;
            public Vector2[] uvs;
            public int[] triangles;

            /// <summary>The eye asset has a clear outer shell mapped to one patch of its texture; drawn solid it greys the eye.</summary>
            public void DropCornea()
            {
                var keep = new System.Collections.Generic.List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector2 uv = (uvs[triangles[i]] + uvs[triangles[i + 1]] + uvs[triangles[i + 2]]) / 3f;
                    if (uv.x > 0.86f && uv.y < 0.14f) continue;
                    keep.Add(triangles[i]); keep.Add(triangles[i + 1]); keep.Add(triangles[i + 2]);
                }
                triangles = keep.ToArray();
            }

            /// <summary>Drops what the cape hides: everything outside its collar, so shoulders cannot poke through.</summary>
            public void TrimUnderCape(float neckY)
            {
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                foreach (var p in positions)
                    if (Mathf.Abs(p.y - neckY) < 0.006f && Mathf.Abs(p.x) < 0.09f) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                Vector3 c = (min + max) * 0.5f;
                float rx = (max.x - min.x) * 0.5f + 0.004f, rz = (max.z - min.z) * 0.5f + 0.004f;

                bool Hidden(Vector3 p)
                {
                    float dx = (p.x - c.x) / rx, dz = (p.z - c.z) / rz;
                    return p.y < neckY - 0.015f || (p.y < neckY + 0.022f && dx * dx + dz * dz > 1.1f);
                }
                var keep = new System.Collections.Generic.List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    if (Hidden(positions[triangles[i]]) && Hidden(positions[triangles[i + 1]]) && Hidden(positions[triangles[i + 2]])) continue;
                    keep.Add(triangles[i]); keep.Add(triangles[i + 1]); keep.Add(triangles[i + 2]);
                }
                triangles = keep.ToArray();
            }

            public void Shift(Vector3 by)
            {
                for (int i = 0; i < positions.Length; i++) positions[i] += by;
            }

            public Mesh ToMesh()
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.vertices = positions;
                m.normals = normals;
                m.uv = uvs;
                m.triangles = triangles;
                m.RecalculateBounds();
                return m;
            }
        }

        public float eyeY, topY, earTopY, earBottomY, earZ, earX;
        public Part[] parts;

        public Part Skin => parts[0];

        public static HeadData Load(byte[] bytes)
        {
            using var r = new BinaryReader(new MemoryStream(bytes));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "FDH1") throw new InvalidDataException("Not a Fade District head file");
            var h = new HeadData
            {
                eyeY = r.ReadSingle(), topY = r.ReadSingle(), earTopY = r.ReadSingle(),
                earBottomY = r.ReadSingle(), earZ = r.ReadSingle(), earX = r.ReadSingle()
            };
            h.parts = new Part[r.ReadInt32()];
            for (int p = 0; p < h.parts.Length; p++)
            {
                var part = new Part { name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32())) };
                int n = r.ReadInt32();
                part.positions = new Vector3[n];
                part.normals = new Vector3[n];
                part.uvs = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    part.positions[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    part.normals[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    part.uvs[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                part.triangles = new int[r.ReadInt32() * 3];
                for (int i = 0; i < part.triangles.Length; i++) part.triangles[i] = r.ReadInt32();
                h.parts[p] = part;
            }
            return h;
        }
    }
}
