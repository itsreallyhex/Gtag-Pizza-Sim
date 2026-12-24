using UnityEngine;

namespace GtagPizzaSim
{
    public static class TransformExtensions
    {
        public static Transform FindDeep(this Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        // An empty object under this one, at `at` in its units.
        public static Transform Child(this Transform parent, string name, Vector3 at = default)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        // An empty object under this one, placed in the world, its units metres whatever the parent's scale.
        public static Transform ChildInMetres(this Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            Transform child = parent.Child(name);
            child.SetPositionAndRotation(position, rotation);
            child.localScale = parent.LocalMetres(Vector3.one);
            return child;
        }

        // this object and everything under it
        public static void SetLayerDeep(this Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) child.SetLayerDeep(layer);
        }

        // A child's local position for one `metres` from its parent in world units, whatever the parent's scale.
        public static Vector3 LocalMetres(this Transform parent, Vector3 metres) =>
            new Vector3(metres.x / parent.lossyScale.x, metres.y / parent.lossyScale.y, metres.z / parent.lossyScale.z);
    }
}
