using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // What FNAF 6 pretends to be when it opens: Freddy throws pizzas at hungry children, until the fourth round breaks. Here the
    // player is Freddy: pizzas pile up on the left hand, either hand takes one by its grip and throws it.
    public sealed class PizzaGame : SceneMinigame
    {
        // FNAF 6's room in its pixels: x is ahead, y to the right
        const float Scale = 1f / 200f;
        const float Drawn = 1f / 160f;                    // the pictures a bit bigger: they are far for a thrower this small
        const float Long = 1820f, Wide = 980f;
        const float StripFrom = 990f, StripTo = 1118f;   // the player stays on this side of it
        const float FreddyAt = 1240f;
        static readonly Vector2 From = new Vector2(420f, 490f);
        static readonly Vector2[] Three = { new Vector2(1400f, 294f), new Vector2(1412f, 900f), new Vector2(1652f, 576f) };
        static readonly Vector2[] Five = { new Vector2(1596f, 294f), new Vector2(1402f, 434f), new Vector2(1594f, 574f), new Vector2(1408f, 744f), new Vector2(1612f, 906f) };

        const int Hungry = 3;           // pizzas a child eats
        const int Most = 11;            // on the hand
        const float BackAfter = 3.3f;   // seconds until a taken one is back on the rack
        const float FreddySpeed = 200f;
        const float Stun = 1f, StunMost = 4f;
        const int Points = 100;
        const float Between = 2f, BannerFor = 2f, EatFor = 0.6f, ScoreFor = 1f;

        // the fourth round, seconds from its start
        const float KidEvery = 2f, CopyEvery = 0.12f, BlipEvery = 0.05f;
        const float RackBreaks = 3f, HandBreaks = 7f, KidsBreak = 8f, Freezes = 15f;
        const float FrozenFor = 2f, DarkFor = 2f;
        const int CopiesMost = 60;
        static readonly string[] Shadows = { "shadow0", "shadow1", "shadow2" };

        const float High = 2.4f;
        const float TakeReach = 0.3f;
        const float Slowest = 1.2f;     // under this a hand let it go, it did not throw it
        const float SpeedLeast = 6f, SpeedMost = 14f, Falls = 4f;
        const float AimHelp = 12f;      // degrees: a pizza thrown this near a child goes to it
        const float HitWithin = 0.5f, HitAt = 0.7f, HitHigh = 1.6f;
        const float SkipFor = 1.5f;
        static readonly Color Blue = new Color32(0, 180, 255, 255);

        sealed class Kid
        {
            public Sprite Sprite;
            public Vector3 Stands;
            public int Eaten;
            public float EatOver, Hop;
        }

        sealed class Flying
        {
            public Transform At;
            public Vector3 Speed;
        }

        readonly System.Action done;
        readonly AudioSource blip;
        readonly Press trigger = new Press(), grips = new Press();
        readonly List<Kid> kids = new List<Kid>();
        readonly List<Flying> flying = new List<Flying>();
        readonly (Sprite At, float Back)[] rack = new (Sprite, float)[6];
        readonly Transform[] pile = new Transform[Most], held = new Transform[2];
        readonly bool[] gripped = new bool[2];
        readonly List<Sprite> copies = new List<Sprite>();
        readonly List<(Sprite At, float Over)> scores = new List<(Sprite, float)>();
        Transform room, title, bannerAt, pileAt;
        Mesh flat;
        Material pizza, banner;
        TextMeshPro ask, how, pointText;
        HoldBar skipBar;
        Sprite freddy;
        int stack, points, round;
        float stunned, nextKid, nextCopy, nextBlip;
        bool frozen;

        public override string Status => "Freddy Fazbear's Pizzeria Simulator\n" + (round == 0 ? "pull the trigger" : "round " + round);

        public PizzaGame(Vector3 corner, System.Action done) : base("PizzaGame", "Pizza", corner)
        {
            this.done = done;
            music.volume = 0.2f;
            blip = Voices.Source(root.gameObject);
            blip.volume = 0.35f;
        }

        public override IEnumerator Load()
        {
            foreach (string sound in new[] { "A slice and a scoop", "round", "bb", "eat2", "throw2", "pickup", "block", "score", "start" }) Voices.Clip("Pizza", sound);
            yield return pictures.Load(new[] { "title", "strip", "kid0", "kid1", "eat0", "eat1", "pizza", "score", "round1", "round2", "round3", "round4" }.Concat(Shadows));
            pictures.Repeat("strip");
            BuildTitle();
            BuildRoom();
            Start = root.position + In(From) + Vector3.up;
            Begin(All());
        }

        static Vector3 In(Vector2 p) => new Vector3(p.y, 0f, p.x) * Scale;

        IEnumerator All()
        {
            yield return Title();
            if (!skip)
            {
                Enter();
                for (int i = 1; i < 4 && !skip; i++) yield return Round(i);
                if (!skip) yield return Broken();
            }
            skip = false;
            music.Stop();
            blip.Stop();
            black.Show(1f);
            LogManager.Info("pizza game: over, " + points + " points");
            foreach (float _ in Over(DarkFor)) yield return null;
            done();
        }

        IEnumerator Title()
        {
            TeleportUtilities.Hold();
            ControllerInputPoller poller = ControllerInputPoller.instance;
            trigger.Down(Held);   // what is held since before the title does nothing
            grips.Down(poller.leftGrab && poller.rightGrab);
            while (!skip)
            {
                bool both = poller.leftGrab && poller.rightGrab;
                if (skipBar.Tick(grips.Down(both), both)) skip = true;
                else if (trigger.Down(Held)) break;
                ask.alpha = Time.time % 1f < 0.6f ? 1f : 0f;
                yield return null;
            }
            if (skip) yield break;
            Voices.Play("Pizza", "start");
            foreach (float t in Over(1f, false))
            {
                black.Show(t);
                yield return null;
            }
        }

        static bool Held => Pointer.Held(ControllerInputPoller.instance);

        void Enter()
        {
            title.gameObject.SetActive(false);
            room.gameObject.SetActive(true);
            Physics.SyncTransforms();
            black.Show(0f);
            TeleportUtilities.Release();
            music.clip = Voices.Clip("Pizza", "A slice and a scoop");
            music.Play();
            LogManager.Info("pizza game: started");
        }

        IEnumerator Round(int number)
        {
            foreach (float _ in Over(Between)) yield return null;
            Next(number);
            foreach (Vector2 at in number == 1 ? Three : Five) AddKid(at);
            if (number == 3) freddy = Add(room, In(new Vector2(FreddyAt, Wide / 2f)), Drawn, Shadows);
            foreach (float _ in Over(BannerFor)) yield return null;
            bannerAt.gameObject.SetActive(false);
            while (kids.Count > 0 && !skip) yield return null;
        }

        void Next(int number)
        {
            round = number;
            Voices.Play("Pizza", "round");
            Texture2D picture = pictures["round" + number];
            if (picture == null) return;
            banner.mainTexture = picture;
            bannerAt.localScale = new Vector3(picture.width, picture.height, 1f) * 0.004f;
            bannerAt.gameObject.SetActive(true);
        }

        // It does not end: more and more of everything turns into the grey one, then all of it stops.
        IEnumerator Broken()
        {
            foreach (float _ in Over(Between)) yield return null;
            Next(4);
            nextKid = 0f;
            foreach (float t in Over(Freezes))
            {
                if (t > BannerFor) bannerAt.gameObject.SetActive(false);
                if (t > 1f && TimeUtilities.Due(ref nextBlip, BlipEvery)) Voices.PlayOn(blip, "Pizza", "bb");
                if (kids.Count < 24 && TimeUtilities.Due(ref nextKid, KidEvery)) AddKid(Five.Pick() + Random.insideUnitCircle * 60f);
                if (TimeUtilities.Due(ref nextCopy, CopyEvery)) Copy();
                foreach ((Sprite s, float _) in rack) Break(s, t > RackBreaks, "pizza");
                foreach (Kid kid in kids) Break(kid.Sprite, t > KidsBreak, "kid0", "kid1");
                pizza.mainTexture = pictures[t > HandBreaks && Random.value < 0.5f ? Shadows.Pick() : "pizza"];
                yield return null;
            }
            frozen = true;
            music.Stop();
            blip.Stop();
            foreach (Sprite s in sprites) s.Looks = new[] { s.Shown.sharedMaterial };
            LogManager.Info("pizza game: frozen, " + copies.Count + " copies");
            foreach (float _ in Over(FrozenFor)) yield return null;
        }

        // flickers into the grey one
        void Break(Sprite s, bool on, params string[] own)
        {
            if (on && Random.value < 0.2f) s.Shown.sharedMaterial = Look(Random.value < 0.6f ? Shadows.Pick() : own.Pick());
        }

        // The grey one leaves itself behind wherever it was, and here and there where it was not.
        void Copy()
        {
            Vector3 at = Random.value < 0.6f && freddy != null ? freddy.At.localPosition : In(new Vector2(Random.Range(StripTo, Long), Random.Range(0f, Wide)));
            if (copies.Count == CopiesMost)
            {
                Remove(copies[0]);
                copies.RemoveAt(0);
            }
            copies.Add(Add(room, at + Vector3.forward * Random.Range(-0.02f, 0.02f), Drawn, Shadows.Pick()));
        }

        void AddKid(Vector2 at)
        {
            Sprite s = Add(room, In(at), Drawn, "kid0", "kid1");
            s.Every = Random.Range(0.2f, 0.32f);
            kids.Add(new Kid { Sprite = s, Stands = s.At.localPosition, Hop = Random.value * 3f });
        }

        // ---- every frame

        protected override void Step(Vector3 head)
        {
            if (!room.gameObject.activeSelf || frozen) return;
            Take();
            Throw(0, ControllerInputPoller.instance.leftGrab, leftHand);
            Throw(1, ControllerInputPoller.instance.rightGrab, rightHand);
            Fly();
            pileAt.position = leftHand + Vector3.up * 0.09f;
            for (int i = 0; i < Most; i++) if (pile[i].gameObject.activeSelf != i < stack) pile[i].gameObject.SetActive(i < stack);
            foreach (Kid kid in kids)
            {
                bool eating = Time.time < kid.EatOver;
                Material first = Look(eating ? "eat0" : "kid0");
                if (round < 4 && kid.Sprite.Looks[0] != first) kid.Sprite.Looks = new[] { first, Look(eating ? "eat1" : "kid1") };
                kid.Sprite.At.localPosition = kid.Stands + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 5f + kid.Hop)) * 0.12f;
            }
            for (int i = scores.Count - 1; i >= 0; i--)
            {
                (Sprite s, float over) = scores[i];
                s.At.localPosition += Vector3.up * 0.4f * Time.deltaTime;
                if (Time.time < over) continue;
                Remove(s);
                scores.RemoveAt(i);
            }
            if (freddy == null || Time.time < stunned) return;
            Vector3 at = freddy.At.localPosition;
            at.x = Mathf.MoveTowards(at.x, room.InverseTransformPoint(head).x, FreddySpeed * Scale * Time.deltaTime);
            freddy.At.localPosition = at;
        }

        void Take()
        {
            for (int i = 0; i < rack.Length; i++)
            {
                (Sprite s, float back) = rack[i];
                bool there = Time.time >= back;
                if (s.At.gameObject.activeSelf != there) s.At.gameObject.SetActive(there);
                Vector3 middle = s.At.position + Vector3.up * 0.2f;
                bool left = Vector3.Distance(leftHand, middle) < TakeReach;
                if (!there || stack == Most || !left && Vector3.Distance(rightHand, middle) > TakeReach) continue;
                stack++;
                rack[i].Back = Time.time + BackAfter;
                Voices.Play("Pizza", "pickup");
                ControllerUtilities.Tap(left);
            }
        }

        // The grip takes the top one off the pile; letting go throws it.
        void Throw(int hand, bool grip, Vector3 at)
        {
            Transform mine = held[hand];
            if (grip && !mine.gameObject.activeSelf && !gripped[hand] && stack > 0)
            {
                stack--;
                mine.gameObject.SetActive(true);
            }
            gripped[hand] = grip;
            if (!mine.gameObject.activeSelf) return;
            mine.position = at + Vector3.up * 0.05f;
            if (grip) return;
            mine.gameObject.SetActive(false);
            Vector3 speed = GTPlayer.Instance.GetHandVelocityTracker(hand == 0).GetAverageVelocity(true, 0.1f);
            if (speed.magnitude < Slowest)
            {
                stack = Mathf.Min(Most, stack + 1);
                return;
            }
            Launch(room.InverseTransformPoint(mine.position), speed);
        }

        void Launch(Vector3 from, Vector3 speed)
        {
            speed = speed.normalized * Mathf.Clamp(speed.magnitude, SpeedLeast, SpeedMost);
            float nearest = AimHelp;
            Vector3 aimed = speed;
            foreach (Kid kid in kids)
            {
                Vector3 to = (kid.Stands - from).Flat();
                float off = Vector3.Angle(speed.Flat(), to);
                if (off >= nearest) continue;
                nearest = off;
                float along = Mathf.Max(SpeedLeast, speed.Flat().magnitude), takes = to.magnitude / along;
                aimed = to.normalized * along + Vector3.up * ((HitAt - from.y) / takes + Falls * takes / 2f);
            }
            how.gameObject.SetActive(false);
            Transform t = Slice(room);
            t.localPosition = from;
            t.localRotation = Quaternion.Euler(-35f, 0f, 0f);   // its top to the thrower, or it is a line
            flying.Add(new Flying { At = t, Speed = aimed });
            Voices.Play("Pizza", "throw2");
        }

        void Fly()
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                Flying f = flying[i];
                f.Speed += Vector3.down * Falls * Time.deltaTime;
                Vector3 at = f.At.localPosition += f.Speed * Time.deltaTime;
                f.At.Rotate(Vector3.up, 600f * Time.deltaTime);
                if (at.y > 0f && at.z < Long * Scale && at.z > 0f && !Lands(at)) continue;
                Object.Destroy(f.At.gameObject);
                flying.RemoveAt(i);
            }
        }

        bool Lands(Vector3 at)
        {
            if (at.y > HitHigh) return false;
            if (freddy != null && (freddy.At.localPosition - at).Flat().magnitude < HitWithin)
            {
                Voices.Play("Pizza", "block");
                stunned = Mathf.Min(Time.time + StunMost, Mathf.Max(stunned, Time.time) + Stun);
                return true;
            }
            Kid kid = kids.Find(k => (k.Stands - at).Flat().magnitude < HitWithin);
            if (kid == null) return false;
            Voices.Play("Pizza", "eat2");
            kid.EatOver = Time.time + EatFor;
            if (++kid.Eaten < Hungry || round == 4) return true;
            Voices.Play("Pizza", "score");
            points += Points;
            pointText.Show(points.ToString());
            scores.Add((Add(room, kid.Stands + Vector3.up, Scale, "score"), Time.time + ScoreFor));
            Remove(kid.Sprite);
            kids.Remove(kid);
            return true;
        }

        // ---- making it

        void BuildTitle()
        {
            title = root.Child("Title", In(From) + Vector3.up);
            Vector2 size = new Vector2(4.8f, 2.7f);
            MaterialUtilities.Quad(title, Full("title"), Vector3.forward * 3.6f, size);
            ask = Label(title, "PULL THE TRIGGER", 1.6f, new Vector2(4f, 0.3f), new Vector3(0f, -1.62f, 3.5f), Color.white);
            Label(title, "HOLD BOTH GRIPS TO SKIP", 1.2f, new Vector2(4f, 0.2f), new Vector3(0f, -1.9f, 3.5f), new Color(0.6f, 0.6f, 0.6f));
            skipBar = new HoldBar(title, Paint(Color.white), new Vector3(0f, -2.05f, 3.5f), new Vector2(1.6f, 0.05f), SkipFor);
        }

        void BuildRoom()
        {
            room = root.Child("Room");
            float wide = Wide * Scale, far = Long * Scale, edge = StripFrom * Scale;
            var palette = new Blocks.Palette();
            Keep(palette.Picture);
            Material paint = Paint(Color.white);
            paint.mainTexture = palette.Picture;
            var on = new Blocks(palette);
            on.Floor(Vector3.zero, wide, far, new Color32(8, 8, 16, 255));
            Vector3[] corners = { Vector3.zero, Vector3.forward * far, new Vector3(wide, 0f, far), Vector3.right * wide };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                on.Beam(a, b, 0.1f, Blue);
                on.Beam(a + Vector3.up * High, b + Vector3.up * High, 0.1f, Blue);
                on.Beam(a, a + Vector3.up * High, 0.1f, Blue);
                Solid(room.gameObject, (a + b) / 2f + Vector3.up * 2f, new Vector3(Mathf.Abs(a.x - b.x) + 0.1f, 4f, Mathf.Abs(a.z - b.z) + 0.1f));
            }
            Solid(room.gameObject, new Vector3(wide / 2f, -0.5f, far / 2f), new Vector3(wide + 2f, 1f, far + 2f));
            Solid(room.gameObject, new Vector3(wide / 2f, 2f, edge + 0.05f), new Vector3(wide, 4f, 0.1f));
            Solid(room.gameObject, new Vector3(wide / 2f, High + 0.8f, far / 2f), new Vector3(wide, 0.1f, far));   // nobody climbs out
            const float rackFrom = 0.5f;
            on.Box(new Vector3(0.05f, 0.95f, rackFrom + 0.75f), new Vector3(0.06f, 1.3f, 1.9f), new Color32(88, 88, 96, 255));
            Show("Room", Quads(on.At, on.Uv), paint, room);

            float often = wide / Scale / 200f;
            Vector3 strip = new Vector3(0f, 0.01f, edge);
            Vector3 over = Vector3.forward * (StripTo - StripFrom) * Scale;
            Show("Strip", Quads(new[] { strip, strip + over, strip + over + Vector3.right * wide, strip + Vector3.right * wide },
                new[] { Vector2.zero, Vector2.right, new Vector2(1f, often), Vector2.up * often }), Full("strip"), room);

            for (int i = 0; i < rack.Length; i++) rack[i] = (Add(room, new Vector3(0.18f, 0.42f + i / 3 * 0.6f, rackFrom + 0.15f + i % 3 * 0.6f), 0.0031f, "pizza"), 0f);

            pizza = Full("pizza", true);
            pizza.SetFloat("_Cull", 0f);
            flat = Quads(new[] { new Vector3(-0.2f, 0f, -0.2f), new Vector3(-0.2f, 0f, 0.2f), new Vector3(0.2f, 0f, 0.2f), new Vector3(0.2f, 0f, -0.2f) }, Whole);
            pileAt = root.Child("Pile");
            for (int i = 0; i < Most; i++)
            {
                pile[i] = Slice(pileAt);
                pile[i].localPosition = Vector3.up * 0.03f * i;
                pile[i].localRotation = Quaternion.Euler(0f, 37f * i, 0f);
                pile[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < 2; i++)
            {
                held[i] = Slice(root);
                held[i].gameObject.SetActive(false);
            }

            pointText = Label(room, "0", 3f, new Vector2(3f, 0.5f), new Vector3(wide / 2f, 2.05f, far - 0.1f), Color.white);
            how = Label(room, "TOUCH THE PIZZAS ON THE LEFT WALL\nGRIP ONE AND THROW IT", 1.3f, new Vector2(4f, 0.4f), new Vector3(wide / 2f, 1.35f, edge), Color.white);
            banner = Paint(Color.white, true);
            bannerAt = MaterialUtilities.Quad(room, banner, new Vector3(wide / 2f, 2f, 6f), Vector2.one);
            bannerAt.gameObject.SetActive(false);
            room.gameObject.SetActive(false);
        }

        // one lying flat
        Transform Slice(Transform on) => Show("Pizza", flat, pizza, on).transform;
    }
}
