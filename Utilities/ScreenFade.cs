using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // Black over the view while the player is moved, so the loading and the jump never show: a quad just past the near clip
    // of the headset's camera and the desktop's, drawn last. Another colour, driven by Show, tints the view (a death's red).
    public sealed class ScreenFade
    {
        const float FadeTime = 0.4f;
        const float AfterLanding = 0.25f;   // black a moment longer, so the first frames in the new room do not show
        const float Distance = 0.01f;       // past the near clip
        const int Last = 4000;              // after everything else, transparent included

        readonly Dictionary<Camera, GameObject> quads = new Dictionary<Camera, GameObject>();
        readonly Color color;
        readonly int queue;
        Material material;
        float alpha;
        float darkUntil;

        public ScreenFade() : this(Color.black, Last) { }

        // a lower queue than another fade's draws under it
        public ScreenFade(Color color, int queue)
        {
            this.color = color;
            this.queue = queue;
        }

        public bool Black => alpha >= 1f;
        public float Alpha => alpha;

        public void Tick(bool moving)
        {
            if (moving) darkUntil = Time.unscaledTime + AfterLanding;
            float target = Time.unscaledTime < darkUntil ? 1f : 0f;
            if (alpha == target && (target == 1f || quads.Count == 0)) return;
            Show(Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime / FadeTime));
        }

        public void Show(float value)
        {
            alpha = value;
            if (alpha <= 0f)
            {
                Clear();
                return;
            }
            if (material == null)
            {
                material = MaterialUtilities.Unlit(color, true);
                if (material == null) return;
                material.renderQueue = queue;
            }
            material.color = new Color(color.r, color.g, color.b, alpha);
            if (quads.Count == 0)   // temporary: a recording showed blue where this should be black, so name every camera there is
                foreach (Camera cam in Camera.allCameras) LogManager.Info("fade over " + cam.name + ", depth " + cam.depth + ", texture " + (cam.targetTexture != null) + ", eye " + cam.stereoTargetEye);
            foreach (Camera cam in Camera.allCameras)
                if (cam.targetTexture == null && (!quads.TryGetValue(cam, out GameObject q) || q == null))
                    quads[cam] = Cover(cam);
        }

        public void Dispose()
        {
            Clear();
            MaterialUtilities.Destroy(material);
            material = null;
            alpha = 0f;
        }

        void Clear()
        {
            MaterialUtilities.Destroy(quads.Values.ToArray());
            quads.Clear();
        }

        GameObject Cover(Camera cam)
        {
            Transform t = MaterialUtilities.Primitive(PrimitiveType.Quad, material, cam.transform);
            t.name = "GtagPizzaSimFade";
            // the headset's on a layer only it draws, so the desktop does not see both when it looks from the head
            t.gameObject.layer = cam.transform == PlayerUtilities.Head ? (int)UnityLayer.FirstPersonOnly : FirstLayer(cam.cullingMask);
            float scale = Mathf.Max(cam.transform.lossyScale.z, 1e-4f);
            t.localPosition = new Vector3(0f, 0f, (cam.nearClipPlane + Distance) / scale);
            t.localScale = Vector3.one * (2f / scale);   // metres wide at a centimetre: both eyes and any field of view
            return t.gameObject;
        }

        static int FirstLayer(int mask)
        {
            for (int i = 0; i < 32; i++)
                if ((mask & (1 << i)) != 0) return i;
            return 0;
        }
    }
}
