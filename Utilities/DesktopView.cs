using UnityEngine;
using UnityEngine.Rendering;

namespace GtagPizzaSim
{
    // The desktop's picture, which recordings and streams show: third person, but for an attack it is the player's own view.
    public static class DesktopView
    {
        static Camera camera;
        static Vector3 watched;
        static Vector3 position;
        static Quaternion rotation;
        static int mask;

        public static Camera Camera => camera != null ? camera : camera = GorillaTagger.Instance.thirdPersonCamera.GetComponentInChildren<Camera>();

        // from the head, level, facing `what`, until Back
        public static void Watch(Vector3 what)
        {
            Back();
            watched = what;
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
        }

        public static void Back()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            RenderPipelineManager.endCameraRendering -= After;
        }

        // Only while it draws: the game and camera mods move it every frame, and nothing is left to undo.
        static void Before(ScriptableRenderContext context, Camera drawn)
        {
            if (drawn != Camera) return;
            Transform t = drawn.transform;
            position = t.position;
            rotation = t.rotation;
            mask = drawn.cullingMask;
            Vector3 head = PlayerUtilities.Head.position;
            t.SetPositionAndRotation(head, Quaternion.LookRotation((watched - head).Flat()));
            // without the player's own face, and without the red over the headset's camera
            drawn.cullingMask = GorillaTagger.Instance.mainCamera.GetComponent<Camera>().cullingMask & ~(1 << (int)UnityLayer.FirstPersonOnly);
        }

        static void After(ScriptableRenderContext context, Camera drawn)
        {
            if (drawn != Camera) return;
            drawn.transform.SetPositionAndRotation(position, rotation);
            drawn.cullingMask = mask;
        }
    }
}
