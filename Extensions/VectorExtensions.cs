using UnityEngine;

namespace GtagPizzaSim
{
    public static class VectorExtensions
    {
        // without its height: a direction along the floor
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
