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
