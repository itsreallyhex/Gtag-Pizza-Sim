using UnityEngine;

namespace GtagPizzaSim
{
    public static class MaterialUtilities
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static MaterialPropertyBlock block;

        // Lights never touch it, so it reads the same in the dark pizzeria and the bright forest. Null if no shader is found.
        public static Material Unlit(Color color, bool transparent = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null)
            {
                LogManager.Error("no unlit shader");
                return null;
            }
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (transparent)
            {
                // URP's transparent setup
                void Set(string property, float value)
                {
                    if (material.HasProperty(property)) material.SetFloat(property, value);
                }
                Set("_Surface", 1f);
                Set("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                Set("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                Set("_ZWrite", 0f);
                Set("_Cull", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;   // or the walls draw over it
            }
            return material;
        }

        // a glow on this part only, leaving the shared material alone
        public static void Glow(Renderer part, Color color)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor(EmissionId, color);
            part.SetPropertyBlock(block);
        }

        // Materials, textures and objects made here: Unity frees none of them with the room.
        public static void Destroy(params Object[] made)
        {
            foreach (Object o in made) if (o != null) Object.Destroy(o);
        }

        public static Transform Primitive(PrimitiveType type, Material material, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (parent != null) go.transform.SetParent(parent, false);
            else Object.DontDestroyOnLoad(go);
            return go.transform;
        }

        // at and size in the parent's units; it faces the parent's -Z
        public static Transform Quad(Transform parent, Material material, Vector3 at, Vector2 size)
        {
            Transform q = Primitive(PrimitiveType.Quad, material, parent);
            q.localPosition = at;
            q.localScale = new Vector3(size.x, size.y, 1f);
            return q;
        }

        // a bar filled from its left end: amount 0..1, left and width in the parent's units
        public static void FillFromLeft(Transform bar, float amount, float left, float width)
        {
            bar.gameObject.SetActive(amount > 0f);
            Vector3 p = bar.localPosition;
            bar.localPosition = new Vector3(left + width * amount / 2f, p.y, p.z);
            bar.localScale = new Vector3(width * amount, bar.localScale.y, 1f);
        }

        // A box outline of four thin quads under one object, facing the parent's -Z. at and size (outer, line included) in
        // the parent's units.
        public static Transform Frame(Transform parent, Material material, Vector3 at, Vector2 size, float width)
        {
            Transform frame = parent.Child("Frame", at);
            Vector2 across = new Vector2(size.x, width), down = new Vector2(width, size.y);
            Quad(frame, material, new Vector3(0f, (size.y - width) / 2f, 0f), across);
            Quad(frame, material, new Vector3(0f, -(size.y - width) / 2f, 0f), across);
            Quad(frame, material, new Vector3((size.x - width) / 2f, 0f, 0f), down);
            Quad(frame, material, new Vector3(-(size.x - width) / 2f, 0f, 0f), down);
            return frame;
        }
    }
}
