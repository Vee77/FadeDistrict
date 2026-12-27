using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace FadeDistrict
{
    /// <summary>
    /// The man in the chair, written to disk when the app is put away, so a phone call or a closed app
    /// does not undo a haircut. Undo history is not kept.
    /// </summary>
    public static class ChairSave
    {
        const int Version = 1;
        static string DefaultPath => Path.Combine(Application.persistentDataPath, "chair.bin");

        public static void Forget()
        {
            if (File.Exists(DefaultPath)) File.Delete(DefaultPath);
        }

        public static void Write(int customer, int style, float[] lengths, string path = null)
        {
            path ??= DefaultPath;
            var bytes = new byte[lengths.Length * sizeof(float)];
            System.Buffer.BlockCopy(lengths, 0, bytes, 0, bytes.Length);
            try
            {
                // write beside it first: being killed half way must not leave a broken save
                using (var file = File.Create(path + ".tmp"))
                using (var zip = new DeflateStream(file, System.IO.Compression.CompressionLevel.Fastest))
                {
                    var head = new[] { (byte)Version, (byte)customer, (byte)(style + 1) };
                    zip.Write(head, 0, head.Length);
                    zip.Write(bytes, 0, bytes.Length);
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(path + ".tmp", path);
            }
            catch (IOException e) { Debug.LogWarning("FDSAVE " + e.Message); }
        }

        public static bool Read(out int customer, out int style, float[] lengths, string path = null)
        {
            path ??= DefaultPath;
            customer = 0;
            style = -1;
            if (!File.Exists(path)) return false;
            try
            {
                using var zip = new DeflateStream(File.OpenRead(path), CompressionMode.Decompress);
                using var all = new MemoryStream();
                zip.CopyTo(all);
                var data = all.ToArray();
                if (data.Length != 3 + lengths.Length * sizeof(float) || data[0] != Version) return false;
                customer = data[1];
                style = data[2] - 1;
                System.Buffer.BlockCopy(data, 3, lengths, 0, lengths.Length * sizeof(float));
                return customer < Customer.All.Length && style < FadeStyle.All.Length;
            }
            catch (System.Exception e) when (e is IOException || e is InvalidDataException) { return false; }
        }
    }
}
