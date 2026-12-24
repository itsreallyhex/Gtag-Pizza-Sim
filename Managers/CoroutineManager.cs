using System.Collections;
using UnityEngine;

namespace GtagPizzaSim
{
    // Lets plain classes run coroutines on the plugin's own object.
    public static class CoroutineManager
    {
        public static Coroutine Run(IEnumerator routine) => Plugin.Instance.StartCoroutine(routine);
    }
}
