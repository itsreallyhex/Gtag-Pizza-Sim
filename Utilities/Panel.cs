using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GtagPizzaSim
{
    // A flat menu held on the left hand and used with the right hand's pointer, or shown on the desktop view and clicked
    // with the mouse; each side sees only its own. Units under Root are metres, and it is read from Root's -Z.
    // Set up what it shows first, then Tick it once a frame while it is open.
    public sealed class Panel
    {
        static readonly Quaternion InHand = Quaternion.LookRotation(Vector3.left, Vector3.forward);   // facing the hand's +X, top along +Z
        static readonly Vector3 DesktopAt = new Vector3(0f, 0f, 0.5f);   // in front of the desktop camera, about half its height
        static Camera desktopCamera;

        readonly Vector2 size;
        readonly Vector3 handOffset;   // metres
        readonly List<MenuButton> buttons = new List<MenuButton>();
        readonly List<Material> materials = new List<Material>();

        public Panel(string name, Vector2 size, Vector3 handOffset)
        {
            this.size = size;
            this.handOffset = handOffset;
            Root = new GameObject(name).transform;
        }

        public Transform Root { get; }

        public bool Desktop { get; set; }

        // this frame's trigger or mouse button, wherever it points
        public bool Clicked { get; private set; }
        public bool Held { get; private set; }

        // the pointer or the mouse is on it
        public bool Aimed { get; private set; }

        // showMiss off: for a panel that stays open, the ray is drawn only while it is on it
        public void Tick(ControllerInputPoller poller, Pointer pointer, bool showMiss = true)
        {
            Follow();
            bool on;
            Vector3 hit;
            if (Desktop) on = MouseAim(out hit);
            else
            {
                on = pointer.Aim(Root.position, -Root.forward, Root.position, size / 2f, Root.right, Root.up, out hit, showMiss);
                Clicked = pointer.Clicked(poller);
                Held = Pointer.Held(poller);
            }
            Aimed = on;
            foreach (MenuButton b in buttons) b.Tick(on, hit, Root);
            MenuButton pressed = Clicked ? buttons.Find(b => b.Hovered && b.Pressable) : null;
            if (pressed == null) return;
            Feel();
            pressed.Press();
        }

        // the click in the hand; the desktop has none
        public void Feel()
        {
            if (!Desktop) ControllerUtilities.Click();
        }

        public MenuButton Add(MenuButton b)
        {
            buttons.Add(b);
            return b;
        }

        // an unlit material, destroyed with the panel
        public Material Paint(Color color)
        {
            Material m = MaterialUtilities.Unlit(color);
            materials.Add(m);
            return m;
        }

        public void Dispose()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            foreach (MenuButton b in buttons) b.Dispose();
            MaterialUtilities.Destroy(materials.ToArray());
        }

        void Follow()
        {
            Transform owner = Desktop ? DesktopCamera.transform : GorillaTagger.Instance.leftHandTransform;
            if (Root.parent != owner)
            {
                Root.SetParent(owner, false);
                Root.localRotation = Desktop ? Quaternion.identity : InHand;
                // GT's layers drawn by one camera only
                Root.SetLayerDeep((int)(Desktop ? UnityLayer.MirrorOnly : UnityLayer.FirstPersonOnly));
            }
            Root.localPosition = owner.LocalMetres(Desktop ? DesktopAt : handOffset);
            Root.localScale = owner.LocalMetres(Vector3.one);
        }

        static Camera DesktopCamera => desktopCamera != null ? desktopCamera : desktopCamera = GorillaTagger.Instance.thirdPersonCamera.GetComponentInChildren<Camera>();

        bool MouseAim(out Vector3 hit)
        {
            hit = default;
            Mouse mouse = Mouse.current;
            Clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Held = mouse != null && mouse.leftButton.isPressed;
            if (mouse == null) return false;
            Ray ray = DesktopCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (!new Plane(-Root.forward, Root.position).Raycast(ray, out float distance)) return false;
            hit = ray.GetPoint(distance);
            return Pointer.Over(hit, Root.position, size / 2f, Root.right, Root.up);
        }
    }
}
