using UnityEngine;

namespace GtagPizzaSim
{
    // The red ray from the right hand that the clipboard, the held menus and blueprint mode are used with, by one of them each frame.
    public sealed class Pointer
    {
        const float Reach = 1.5f;
        const float BeamWidth = 0.004f;
        const float DotSize = 0.012f;
        static readonly Color Red = new Color(1f, 0.12f, 0.08f);

        readonly Press trigger = new Press();
        Material material;
        Transform beam;
        Transform dot;
        int drawnFrame = -1;

        // Draws the ray up to a flat panel, or at full reach when it misses (showMiss off: not at all). True with the hit point when it lands on the
        // panel: from its front, within reach and inside `half` around `centre` (along `right` and `up`).
        public bool Aim(Vector3 onPanel, Vector3 front, Vector3 centre, Vector2 half, Vector3 right, Vector3 up, out Vector3 hit, bool showMiss = true)
        {
            Vector3 origin = Ray.origin, dir = Ray.direction;
            float length = Reach;
            bool on = false;
            float facing = Vector3.Dot(dir, front);
            if (facing < -0.01f)
            {
                float t = Vector3.Dot(onPanel - origin, front) / facing;
                if (t > 0f && t < Reach && Over(origin + dir * t, centre, half, right, up))
                {
                    length = t;
                    on = true;
                }
            }
            hit = origin + dir * length;
            if (on || showMiss) Point(length, on);   // else HideIfIdle puts it away
            return on;
        }

        public static Ray Ray
        {
            get
            {
                Transform controller = GorillaTagger.Instance.rightHandTransform;
                return new Ray(controller.position, controller.forward);
            }
        }

        // Draws the ray this long, with the dot at its end when it is on something.
        public void Point(float length, bool on)
        {
            if (beam == null) Make();
            Ray ray = Ray;
            beam.gameObject.SetActive(true);
            beam.SetPositionAndRotation(ray.GetPoint(length / 2f), Quaternion.LookRotation(ray.direction));
            beam.localScale = new Vector3(BeamWidth, BeamWidth, length);
            dot.gameObject.SetActive(on);
            dot.position = ray.GetPoint(length);
            drawnFrame = Time.frameCount;
        }

        // Call once a frame by whichever uses the pointer, aimed or not, so a held trigger never counts twice.
        public bool Clicked(ControllerInputPoller poller) => trigger.Down(Held(poller));

        public static bool Held(ControllerInputPoller poller) => poller.rightControllerIndexFloat > 0.5f;

        public void HideIfIdle()
        {
            if (beam == null || drawnFrame == Time.frameCount) return;
            beam.gameObject.SetActive(false);
            dot.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (beam != null) Object.Destroy(beam.gameObject);
            if (dot != null) Object.Destroy(dot.gameObject);
            MaterialUtilities.Destroy(material);
        }

        public static bool Over(Vector3 point, Vector3 centre, Vector2 half, Vector3 right, Vector3 up)
        {
            Vector3 d = point - centre;
            return Mathf.Abs(Vector3.Dot(d, right)) < half.x && Mathf.Abs(Vector3.Dot(d, up)) < half.y;
        }

        void Make()
        {
            material = MaterialUtilities.Unlit(Red);
            beam = MaterialUtilities.Primitive(PrimitiveType.Cube, material);
            dot = MaterialUtilities.Primitive(PrimitiveType.Sphere, material);
            dot.localScale = Vector3.one * DotSize;
        }
    }
}
