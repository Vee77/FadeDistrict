using UnityEngine;

namespace FadeDistrict
{
    /// <summary>A plain unbranded clipper built from simple shapes. Placeholder until there is a modelled one.</summary>
    public static class ClipperModel
    {
        public static Transform Build(Material metal)
        {
            var root = new GameObject("clipper").transform;
            var black = new Color(0.035f, 0.033f, 0.032f);
            var steel = new Color(0.55f, 0.55f, 0.57f);
            var brass = new Color(0.50f, 0.36f, 0.17f);

            // local axes: x across the blade, y towards the teeth, z away from the head
            Add(root, PrimitiveType.Cube, metal, steel, new Vector3(0, 0.000f, 0.002f), new Vector3(0.040f, 0.007f, 0.003f));
            for (int i = 0; i < 15; i++)
                Add(root, PrimitiveType.Cube, metal, steel, new Vector3(-0.0182f + i * 0.0026f, 0.0052f, 0.0012f), new Vector3(0.0012f, 0.0040f, 0.0016f));
            Add(root, PrimitiveType.Cube, metal, black, new Vector3(0, -0.010f, 0.006f), new Vector3(0.042f, 0.016f, 0.008f));
            var body = Add(root, PrimitiveType.Capsule, metal, black, new Vector3(0, -0.038f, 0.014f), new Vector3(0.028f, 0.027f, 0.019f));
            body.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            var band = Add(root, PrimitiveType.Cylinder, metal, brass, new Vector3(0, -0.026f, 0.011f), new Vector3(0.0288f, 0.0018f, 0.0198f));
            band.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            root.gameObject.SetActive(false);
            return root;
        }

        static Transform Add(Transform parent, PrimitiveType type, Material material, Color color, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
            return go.transform;
        }
    }
}
