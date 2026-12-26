using UnityEngine;

namespace GtagPizzaSim
{
    public static class TimeUtilities
    {
        // True once every so many seconds. next is the caller's own: when that is again.
        public static bool Due(ref float next, float every)
        {
            if (Time.time < next) return false;
            next = Time.time + every;
            return true;
        }
    }
}
