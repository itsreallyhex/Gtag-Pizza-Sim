using UnityEngine;

namespace GtagPizzaSim
{
    public static class ControllerUtilities
    {
        const int TapSound = 67;   // the game's own buttons' sound and volume
        const float TapVolume = 0.05f;

        // a hand on a button, felt and heard as on the game's own
        public static void Tap(bool left)
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            tagger.offlineVRRig.PlayHandTapLocal(TapSound, left, TapVolume);
            tagger.StartVibration(left, tagger.tapHapticStrength / 2f, tagger.tapHapticDuration);
        }

        // on the right hand, the one that points; Buzz too
        public static void Click()
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            tagger.StartVibration(false, tagger.tagHapticStrength / 2f, tagger.tagHapticDuration / 2f);
        }

        // Call each frame for a steady buzz: StartVibration would start a new coroutine on every call.
        public static void Buzz(float amplitude)
        {
            ControllerInputPoller.instance.rightControllerDevice.SendHapticImpulse(0u, amplitude, 0.1f);
        }
    }

    // The poller only holds the current state, so a press needs the last one remembered.
    public sealed class Press
    {
        bool last;

        public bool Down(bool now)
        {
            bool down = now && !last;
            last = now;
            return down;
        }
    }
}
