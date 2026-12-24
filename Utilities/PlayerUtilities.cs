using UnityEngine;

namespace GtagPizzaSim
{
    public static class PlayerUtilities
    {
        // the headset camera: where the player looks from
        public static Transform Head => GorillaTagger.Instance.mainCamera.transform;

        public static bool HeadWithin(float metres, Vector3 of) => Vector3.Distance(Head.position, of) <= metres;
    }
}
