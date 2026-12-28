using UnityEngine;

namespace FadeDistrict
{
    /// <summary>One number per cell of the head, readable by the shaders. A GPU buffer on phones and PCs; a
    /// texture in the browser, where WebGL has no buffers.</summary>
    public class HairData
    {
#if UNITY_WEBGL
        readonly Texture2D _all = new(HairField.Size, HairField.Size, TextureFormat.RFloat, false, true)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        public void Set(float[] data)
        {
            _all.SetPixelData(data, 0);
            _all.Apply(false, false);
        }

        // copying just a band between textures does not arrive in WebGL, so the changed rows go in and it is sent whole
        public void Set(float[] data, int firstRow, int rows)
        {
            Unity.Collections.NativeArray<float>.Copy(data, firstRow * HairField.Size, _all.GetPixelData<float>(0),
                                                      firstRow * HairField.Size, rows * HairField.Size);
            _all.Apply(false, false);
        }

        public void Bind(Material material, string name) => material.SetTexture(name, _all);
        public void BindGlobal(string name) => Shader.SetGlobalTexture(name, _all);
        public void Release() => Object.Destroy(_all);
#else
        readonly GraphicsBuffer _buffer = new(GraphicsBuffer.Target.Structured, HairField.Size * HairField.Size, sizeof(float));

        public void Set(float[] data) => _buffer.SetData(data);
        public void Set(float[] data, int firstRow, int rows) =>
            _buffer.SetData(data, firstRow * HairField.Size, firstRow * HairField.Size, rows * HairField.Size);
        public void Bind(Material material, string name) => material.SetBuffer(name, _buffer);
        public void BindGlobal(string name) => Shader.SetGlobalBuffer(name, _buffer);
        public void Release() => _buffer.Release();
#endif
    }
}
