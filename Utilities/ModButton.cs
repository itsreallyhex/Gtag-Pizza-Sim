using System;
using UnityEngine;

namespace GtagPizzaSim
{
    // A button pressed with a hand like any button in GT: the game's own button code gives it the tap sound, the haptics
    // and the debounce, and it calls back on a press.
    public sealed class ModButton : GorillaPressableButton
    {
        const float Above = 0.03f;   // by default a part's press zone rises this far over it (metres)

        Action pressed;

        // Makes a part of a room, such as the shock button or the tape player, pressable by hand. It goes with the room.
        // atLeast: the zone's smallest side in metres, so a hand can find a small part such as a desk switch.
        // outward: how far (world metres) the zone reaches past the part toward the hand, since GT's hand stops a few
        // centimetres short of a solid surface; up by default, for parts pressed from above.
        public static ModButton Attach(Transform part, Action onPress, float atLeast = 0f, Vector3 outward = default)
        {
            var renderer = part.GetComponent<MeshRenderer>();
            Bounds local = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 reach = part.InverseTransformVector(outward == Vector3.zero ? Vector3.up * Above : outward);
            Vector3 scale = part.lossyScale;
            var zone = part.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = local.center + reach / 2f;
            zone.size = Vector3.Max(local.size + new Vector3(Mathf.Abs(reach.x), Mathf.Abs(reach.y), Mathf.Abs(reach.z)),
                new Vector3(atLeast / Mathf.Abs(scale.x), atLeast / Mathf.Abs(scale.y), atLeast / Mathf.Abs(scale.z)));
            part.gameObject.layer = LayerMask.NameToLayer("GorillaInteractable");   // the layer GT's hand triggers press buttons on
            return Add(part.gameObject, renderer, renderer.sharedMaterial, renderer.sharedMaterial, onPress);
        }

        public static ModButton Add(GameObject on, MeshRenderer look, Material unpressed, Material pressedLook, Action onPress)
        {
            ModButton button = on.AddComponent<ModButton>();
            button.buttonRenderer = look;
            button.unpressedMaterial = unpressed;
            button.pressedMaterial = pressedLook;
            button.pressed = onPress;
            return button;
        }

        public override void ButtonActivationWithHand(bool isLeftHand) => pressed?.Invoke();
    }
}
