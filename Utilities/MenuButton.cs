using System;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // A button on a panel aimed at with the Pointer, in FNAF 6's computer look, or one over a picture of a button, which only
    // shows a line round it when aimed at. The panel's units must be metres; it faces the panel's -Z.
    public sealed class MenuButton
    {
        public const float Outline = 0.0018f;

        readonly Material face;
        readonly GameObject aimed;   // the second kind's line
        readonly Vector2 half;
        readonly Action onPress;
        public readonly Transform Root;
        public readonly TextMeshPro Label;
        public bool Selected;
        public bool Hovered { get; private set; }

        // onPress: null for one that is held, not clicked
        public MenuButton(Transform panel, Material outline, Vector2 at, Vector2 size, string text, float textSize, Action onPress)
        {
            this.onPress = onPress;
            half = size / 2f;
            face = MaterialUtilities.Unlit(Crt.Glass);
            Root = panel.Child("Button", new Vector3(at.x, at.y, -0.001f));
            MaterialUtilities.Quad(Root, face, Vector3.zero, size);
            MaterialUtilities.Frame(Root, outline, new Vector3(0f, 0f, -0.001f), size, Outline);
            Label = TextUtilities.Label(Root, text, textSize, size, new Vector3(0f, 0f, -0.0015f), FontStyles.Bold, color: Crt.Ink);
        }

        public MenuButton(Transform panel, Vector2 at, Vector2 size, Action onPress)
        {
            this.onPress = onPress;
            half = size / 2f;
            face = MaterialUtilities.Unlit(Color.white);
            Root = panel.Child("Button", new Vector3(at.x, at.y, -0.001f));
            aimed = MaterialUtilities.Frame(Root, face, new Vector3(0f, 0f, -0.0005f), size, Outline).gameObject;
        }

        // on: the pointer hits the panel, at hit
        public void Tick(bool on, Vector3 hit, Transform panel)
        {
            Hovered = on && Root.gameObject.activeInHierarchy && Pointer.Over(hit, Root.position, half, panel.right, panel.up);
            if (aimed != null)
            {
                aimed.SetActive(Hovered);
                return;
            }
            face.color = Selected ? Crt.Line : Hovered ? Crt.Fill : Crt.Glass;
            Label.color = Selected ? Crt.Glass : Crt.Ink;
        }

        public bool Pressable => onPress != null;

        public void Press() => onPress?.Invoke();

        public void Dispose() => UnityEngine.Object.Destroy(face);
    }
}
