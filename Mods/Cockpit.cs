using UnityEngine;

namespace GtagPizzaSim
{
    // The inside of a car, around the player's eyes. It never moves, the world outside does: something still to look at is what
    // keeps a drive in VR from making people sick. A hand that grips the wheel keeps it until it lets go, however far it drifts.
    public sealed class Cockpit
    {
        const float Rim = 0.17f;
        const float Reach = 0.16f;          // of a hand from the rim, to take it
        const float Middle = 0.04f;         // closer in, a hand's place around it means nothing
        const float FullLock = 80f;         // degrees
        const float SpringsBack = 200f;     // degrees a second
        const int Parts = 14;
        static readonly Vector3 WheelAt = new Vector3(0f, -0.36f, 0.4f);
        static readonly Quaternion WheelTilt = Quaternion.Euler(25f, 0f, 0f);

        public readonly Transform Root;
        readonly Transform column, wheel;   // the column stays, the wheel turns on it
        float turned;                       // degrees, right is more
        readonly float?[] last = new float?[2];   // where around the wheel each hand is; null for one that is off it
        readonly bool[] stale = new bool[2];      // gripping since before LetGo, which was another wheel

        // -1 is all the way to the left, 1 to the right
        public float Steer => turned / FullLock;
        public bool Held => last[0].HasValue || last[1].HasValue;

        // eyes: where the player's are
        public Cockpit(Transform parent, Vector3 eyes, Blocks body, Blocks rim, Color32 paint, Color32 trim, Color32 seat)
        {
            Root = parent.Child("Cockpit", eyes);
            column = Root.Child("Column", WheelAt);
            column.localRotation = WheelTilt;
            wheel = column.Child("Wheel");

            body.Box(new Vector3(0f, -0.52f, 0.78f), new Vector3(1.5f, 0.32f, 0.4f), trim);          // the dash
            body.Box(new Vector3(0f, -0.52f, 1.75f), new Vector3(1.42f, 0.16f, 1.5f), paint);        // the hood
            body.Box(new Vector3(0f, -0.93f, 0f), new Vector3(1.56f, 0.06f, 1.9f), seat);
            body.Box(new Vector3(0f, -0.35f, -0.85f), new Vector3(1.56f, 1.1f, 0.08f), seat);
            body.Box(new Vector3(0f, 0.42f, -0.2f), new Vector3(1.3f, 0.06f, 1.3f), trim);           // the roof
            body.Beam(new Vector3(0f, -0.4f, 0.62f), WheelAt, 0.05f, seat);
            foreach (float side in new[] { -1f, 1f })
            {
                body.Box(new Vector3(side * 0.76f, -0.62f, 0f), new Vector3(0.07f, 0.56f, 1.8f), paint);
                body.Beam(new Vector3(side * 0.76f, -0.36f, 0.95f), new Vector3(side * 0.62f, 0.42f, 0.42f), 0.06f, trim);
                body.Beam(new Vector3(side * 0.76f, -0.36f, -0.8f), new Vector3(side * 0.62f, 0.42f, -0.75f), 0.08f, trim);
            }

            Vector3 On(int i) => Quaternion.Euler(0f, 0f, 360f / Parts * i) * Vector3.up * Rim;
            for (int i = 0; i < Parts; i++) rim.Beam(On(i), On(i + 1), 0.028f, i == 0 || i == Parts - 1 ? paint : trim);   // its top shows how far it is turned
            rim.Box(Vector3.zero, new Vector3(Rim * 2f, 0.03f, 0.02f), trim);
        }

        public Transform Wheel => wheel;

        public void Tick(Vector3 leftHand, Vector3 rightHand)
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            float moved = 0f;   // the hand that moved most: one that only rests on it holds nothing back
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Vector3 at = column.InverseTransformPoint(left ? leftHand : rightHand);
                Vector2 across = at;
                bool grips = left ? poller.leftGrab : poller.rightGrab;
                if (!grips) stale[i] = false;
                bool near = Mathf.Abs(across.magnitude - Rim) < Reach && Mathf.Abs(at.z) < Reach;
                if (!grips || stale[i] || !last[i].HasValue && !near)
                {
                    last[i] = null;
                    continue;
                }
                if (across.magnitude < Middle) continue;
                float around = Mathf.Atan2(across.x, across.y) * Mathf.Rad2Deg;
                if (last[i].HasValue)
                {
                    float by = Mathf.DeltaAngle(last[i].Value, around);
                    if (Mathf.Abs(by) > Mathf.Abs(moved)) moved = by;
                }
                else ControllerUtilities.Tap(left);
                last[i] = around;
            }
            turned = Held ? Mathf.Clamp(turned + moved, -FullLock, FullLock) : Mathf.MoveTowards(turned, 0f, SpringsBack * Time.deltaTime);
            wheel.localRotation = Quaternion.Euler(0f, 0f, -turned);
        }

        // both hands off, straight ahead
        public void LetGo()
        {
            turned = 0f;
            last[0] = last[1] = null;
            stale[0] = stale[1] = true;
        }
    }
}
