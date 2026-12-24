using UnityEngine;

namespace GtagPizzaSim
{
    // Hold to confirm, for anything a stray press must not do: a bar fills the target from its left while the trigger is
    // held, and the controller buzzes harder toward the end. at and size are the full bar's, in the parent's units.
    public sealed class HoldBar
    {
        const float BuzzLeast = 0.05f;
        const float BuzzMost = 0.9f;

        readonly float holdFor;
        readonly Transform bar;
        readonly float left;
        readonly float width;
        bool holding;
        float held;

        public HoldBar(Transform parent, Material material, Vector3 at, Vector2 size, float holdFor)
        {
            this.holdFor = holdFor;
            bar = MaterialUtilities.Quad(parent, material, at, size);
            left = at.x - size.x / 2f;
            width = size.x;
            MaterialUtilities.FillFromLeft(bar, 0f, left, width);
        }

        // pressed: the trigger went down on the target this frame, so a held trigger swept onto it does nothing.
        // stillOn: the trigger is held and still on it. True once, the frame the bar is full.
        public bool Tick(bool pressed, bool stillOn)
        {
            if (pressed) holding = true;
            if (!stillOn) holding = false;
            held = holding ? held + Time.deltaTime : 0f;
            float done = Mathf.Clamp01(held / holdFor);
            MaterialUtilities.FillFromLeft(bar, done, left, width);
            if (!holding) return false;
            ControllerUtilities.Buzz(Mathf.Lerp(BuzzLeast, BuzzMost, done * done));
            if (done < 1f) return false;
            holding = false;
            held = 0f;
            return true;
        }

        public void Cancel() => holding = false;
    }
}
