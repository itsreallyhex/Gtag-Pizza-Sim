using System.Collections.Generic;
using UnityEngine;

namespace GtagPizzaSim
{
    public static class ListExtensions
    {
        // one of them at random
        public static T Pick<T>(this IReadOnlyList<T> all) => all[Random.Range(0, all.Count)];
    }
}
