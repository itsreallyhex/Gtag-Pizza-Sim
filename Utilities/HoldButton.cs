using UnityEngine;

namespace GtagPizzaSim
{
    // A panel's button that is held, not clicked: a red bar fills it from the left.
    public sealed class HoldButton
    {
        static readonly Color Red = new Color32(150, 40, 35, 255);

        readonly Panel panel;
        readonly MenuButton button;
        readonly HoldBar bar;

        public HoldButton(Panel panel, Transform page, Vector2 at, Vector2 size, string text, float textSize, float holdFor)
        {
            this.panel = panel;
            button = panel.Add(new MenuButton(page, panel.Paint(Crt.Line), at, size, text, textSize, null));
            bar = new HoldBar(button.Root, panel.Paint(Red), new Vector3(0f, 0f, -0.0005f), size - Vector2.one * MenuButton.Outline * 2f, holdFor);
        }

        public Transform Root => button.Root;

        // Call after the panel's Tick. True once, the frame the bar is full.
        public bool Tick()
        {
            if (!bar.Tick(panel.Clicked && button.Hovered, button.Hovered && panel.Held)) return false;
            panel.Feel();
            return true;
        }

        public void Cancel() => bar.Cancel();
    }
}
