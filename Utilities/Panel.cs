using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace GtagPizzaSim
{
    // A flat menu held on the left hand and used with the right hand's pointer, or shown on the desktop view and clicked
    // with the mouse; each side sees only its own. Units under Root are metres, and it is read from Root's -Z.
    // Set up what it shows first, then Tick it once a frame while it is open.
    public sealed class Panel
    {
        static readonly Quaternion InHand = Quaternion.LookRotation(Vector3.left, Vector3.forward);   // facing the hand's +X, top along +Z
        static readonly Vector3 DesktopAt = new Vector3(0f, 0f, 0.5f);   // in front of the desktop camera, about half its height
        static Vector2 zoom;   // the desktop camera's as last drawn: another mod may set its own in between, and clicks would miss

        readonly Vector2 size;
        readonly Vector3 handOffset;   // metres
        readonly List<MenuButton> buttons = new List<MenuButton>();
        readonly List<Material> materials = new List<Material>();

        public Panel(string name, Vector2 size, Vector3 handOffset)
        {
            this.size = size;
            this.handOffset = handOffset;
            Root = new GameObject(name).transform;
            RenderPipelineManager.beginCameraRendering += Drawn;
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
            RenderPipelineManager.beginCameraRendering -= Drawn;
            if (Root != null) Object.Destroy(Root.gameObject);
            foreach (MenuButton b in buttons) b.Dispose();
            MaterialUtilities.Destroy(materials.ToArray());
        }

        void Follow()
        {
            Transform owner = Desktop ? DesktopView.Camera.transform : GorillaTagger.Instance.leftHandTransform;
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

        static void Drawn(ScriptableRenderContext context, Camera camera)
        {
            if (camera == DesktopView.Camera) zoom = new Vector2(camera.projectionMatrix.m00, camera.projectionMatrix.m11);
        }

        bool MouseAim(out Vector3 hit)
        {
            hit = default;
            Mouse mouse = Mouse.current;
            Clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Held = mouse != null && mouse.leftButton.isPressed;
            if (mouse == null || zoom == Vector2.zero) return false;
            Vector2 at = DesktopView.Camera.ScreenToViewportPoint(mouse.position.ReadValue()) * 2f - Vector3.one;   // -1 to 1
            hit = Root.position + (Root.right * at.x / zoom.x + Root.up * at.y / zoom.y) * DesktopAt.z;
            return Pointer.Over(hit, Root.position, size / 2f, Root.right, Root.up);
        }
    }
}
