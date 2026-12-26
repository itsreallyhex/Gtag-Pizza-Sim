using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // FNAF 6's Security Puppet from inside its present box: a party where no child may leave but the wrong ones only pass by.
    // After a few plays the box is held shut while the right child stands locked out in the rain, and the Puppet goes after her.
    public sealed class SecurityPuppet : SceneMinigame
    {
        // FNAF 6 plays the party three times first; ours comes a play sooner
        public const int Plays = 2;

        // FNAF 6's numbers
        const float FadeFor = 4.25f;
        const float TextFor = 2f;
        const float PartyFor = 30f;
        const float PeekEvery = 2f;
        const float KidEvery = 2f;
        const int KidsMost = 2;
        const float CountedAfter = 5f;
        const float EndFor = 3f;
        const float PauseEvery = 0.5f, PauseChance = 1f / 3f;
        const float KidStep = 0.17f;    // seconds a picture
        const float BlackFor = 4f;
        const float BumpEvery = 0.5f, BumpChance = 1f / 3f, BumpFor = 0.12f;
        const float GirlIn = 2.1f, GirlOut = 4.25f;
        const float KidsStay = 4f;
        const float LidStays = 3f;      // after the last of them is gone
        const float GirlStays = 1f;     // after the lid
        const float Blink = 0.34f;      // seconds with her eyes open, and shut
        const float JumpFor = 0.38f;
        const float SparkEvery = 0.1f, SparkChance = 0.2f;
        const int SparksAtOnce = 6;
        const float LieFor = 4f;
        const float RainOutFor = 10f;
        static readonly float[] BreaksAt = { 1364f / 5760f, 2378f / 5760f, 4090f / 5760f };   // of the alley
        const float SheLiesAt = 5159f / 5760f;
        static readonly float[] BinsAt = { 416, 696, 586, 1540, 2272, 2932, 2802, 4166, 4428, 3742, 5510, 5280, 5460 };
        static readonly float[] BagsAt = { 1300, 1456, 3048, 2106, 2278, 3872, 4338, 4198, 4636 };
        static readonly float[] PostersAt = { 1036, 1244, 2206, 3380, 4228, 5052, 4958 };

        const float Pixel = 1f / 330f;  // metres: a child is as tall as a gorilla sits up
        const float GirlBigger = 1.7f;  // or she is lost in the window
        const float KidSpeed = 1f;      // metres a second
        const float Reach = 0.55f, HandReach = 0.4f;

        // the room, in metres from the corner of its floor by the player's left hand; the door and the window are in the far wall
        const float Wide = 8f, Long = 5.5f, High = 2.8f;
        const float DoorFrom = 3.7f, DoorTo = 5.1f, DoorHigh = 1.6f;
        const float WindowFrom = 5.6f, WindowTo = 7.7f, WindowLow = 0.45f, WindowHigh = 2.15f;
        const float WayFrom = 3.1f, WayTo = 4.5f, WayHigh = 1.7f;   // where the children come in, on the left
        const float Outside = 3f;       // of floor past the door
        static readonly Vector3 Box = new Vector3(4.6f, 0f, 1.6f);
        const float BoxHalf = 0.65f;
        const float Base = 0.5f;        // the box; its lid is as deep as a hatbox's, so the gap is where a gorilla looks out
        const float LidDeep = 0.45f;
        const float Gap = 0.35f;
        const float Peek = 5f;          // metres a second the lid goes up and down
        const float PushFrom = 0.14f;   // a hand this close under the lid
        const float LidGravity = 9f;
        static readonly Vector3 LidThrown = new Vector3(2.2f, 4.2f, -0.3f), LidSpin = new Vector3(60f, 40f, -190f);
        const float HeadStart = 0.62f;  // over the floor

        // the alley, far enough off that nobody sees it from the room
        const float AlleyAway = 75f;
        const float AlleyWide = 3f, AlleyLong = 45f, AlleyHigh = 2.9f;
        // The game can only make a push stronger, so what the Puppet has left is a top speed, by how often it broke.
        static readonly float[] SpeedLeft = { 100f, 2.8f, 2.8f, 1.7f };
        const float JumpLeft = 1.6f;    // crawling
        const float SheIsNear = 1.3f;

        const float RainDeep = 6f;      // of one block of rain
        const float RainHigh = 4f;
        const float RainFalls = 6f;
        static readonly Vector3 RainWay = new Vector3(-0.5f, -1f, 0f);
        const float Drop = 0.02f;
        const int Streaks = 350;        // in a block

        static readonly Color32 Wall = new Color32(138, 138, 138, 255), SideWall = new Color32(116, 116, 116, 255), Trim = new Color32(40, 40, 40, 255),
            Door = new Color32(74, 74, 74, 255), Ceiling = new Color32(6, 3, 10, 255), InBox = new Color32(16, 10, 22, 255),
            Brick = new Color32(40, 40, 40, 255), BrickRight = new Color32(32, 32, 32, 255);
        static readonly string[] Bracelets = { "blue", "pink", "orange" };   // never green
        static readonly string[] Seen = { "floor", "gift", "bow", "present", "girl0", "girl1", "bin", "bag", "poster", "lying", "hug" };

        sealed class Kid
        {
            public Sprite Sprite;
            public bool Leaving;
            public bool Still;
            public float NextPause;
            public float Speed = KidSpeed;
        }

        readonly bool secret;
        readonly System.Action count, done;
        readonly Transform room, alley;
        readonly List<Kid> kids = new List<Kid>();
        readonly List<Collider> shutIn = new List<Collider>();     // the box's lid, solid until it is off
        readonly List<(Transform At, Vector3 Speed, float Over)> sparks = new List<(Transform, Vector3, float)>();
        Transform[] roomRain = { }, alleyRain = { };   // in blocks, two high
        Material spark;
        Transform lid, girlAt;
        GameObject door;
        TextMeshPro told, toldGreen, clock, words;
        Sprite she, lying;        // at the window, and in the alley

        float left = PartyFor;
        float nextKid;
        float nextPeek, nextBump, bumpOver, nextSpark;
        float lifted, lift;       // the lid, and where it is going
        bool boxed = true;        // the lid is still on
        bool held;                // by what is on it
        Vector3 lidSpeed;
        float jumping;            // since when; 0 while she stands
        int broken;
        bool inAlley;

        public override string Status => "Security Puppet" + (secret ? "" : "\n" + Mathf.CeilToInt(left) + " seconds left");

        // count is called once a play of the party has lasted; done once what comes after them was seen to its end
        public SecurityPuppet(Vector3 corner, bool secret, System.Action count, System.Action done) : base("SecurityPuppet", "Puppet", corner)
        {
            this.secret = secret;
            this.count = count;
            this.done = done;
            room = root.Child("Room");
            alley = root.Child("Alley", Vector3.forward * AlleyAway);
            if (secret) music.volume = 1f;
        }

        public override IEnumerator Load()
        {
            foreach (string sound in secret ? new[] { "rain3", "rain2", "bump", "bump2" } : new[] { "Alchemists Fantasy", "failed", "bump2" }) Voices.Clip("Puppet", sound);
            if (!secret) Voices.Clip("Maze", "win");
            yield return pictures.Load(Seen.Concat(Bracelets.SelectMany(b => new[] { b + "0", b + "1" })));
            pictures.Repeat("floor");
            BuildRoom();
            yield return null;
            if (secret) BuildAlley();
            Start = root.position + Box + new Vector3(0f, HeadStart, -0.15f);
            Facing = Quaternion.LookRotation(new Vector3((DoorTo + WindowFrom) / 2f, 0f, Long) - Box);
            Begin(secret ? ShutIn() : Party());
            music.clip = Voices.Clip("Puppet", secret ? "rain3" : "Alchemists Fantasy");
            black.Show(1f);
        }

        protected override void Step(Vector3 head)
        {
            MoveLid();
            if (jumping > 0f && !inAlley) girlAt.localPosition = Vector3.up * she.At.localScale.y / 4f * Mathf.PingPong((Time.time - jumping) / JumpFor * 2f, 1f);
            Fall(head);
            Fly();
        }

        // ---- the party

        IEnumerator Party()
        {
            music.Play();
            foreach (float t in Over(FadeFor))
            {
                black.Show(1f - t / FadeFor);
                yield return null;
            }
            black.Show(0f);
            foreach (float _ in Over(TextFor)) yield return null;
            toldGreen.gameObject.SetActive(false);
            told.text = "Push the lid up to stop child.";
            float played = FadeFor + TextFor;
            bool counted = false;
            Kid touched = null;
            nextPeek = Time.time + PeekEvery;
            nextKid = Time.time + KidEvery;
            while (left > 0f && touched == null)
            {
                left = skip ? 0f : left - Time.deltaTime;
                played += Time.deltaTime;
                if (!counted && played >= CountedAfter)
                {
                    counted = true;
                    count();
                }
                clock.Show(Mathf.CeilToInt(Mathf.Max(left, 0f)).ToString());
                Come();
                if (boxed)
                {
                    PeekOut();
                    if (Pushing()) Open();
                }
                else touched = Touched();
                if (touched == null) Walk();
                yield return null;
            }
            LogManager.Info("security puppet: " + (touched != null ? "the wrong child" : "the time is up") + ", " + left.ToString("F1") + " s left");
            if (touched != null)
            {
                Voices.Play("Puppet", "failed");
                Say("This was not\nyour assigned child.");
            }
            else Voices.Play("Maze", "win");
            foreach (float t in Over(EndFor, false))
            {
                if (touched == null)
                {
                    Walk();
                    clock.alpha = (int)(t / 0.1f) % 2;
                }
                yield return null;
            }
        }

        // null for nobody
        Kid Touched()
        {
            foreach (Kid kid in kids)
                if (Touching(PlayerUtilities.Head.position, kid.Sprite.At.position + Vector3.up * kid.Sprite.At.localScale.y / 2f, Reach, HandReach)) return kid;
            return null;
        }

        void Come()
        {
            if (kids.Count >= KidsMost || !TimeUtilities.Due(ref nextKid, KidEvery)) return;
            kids.Add(Child(new Vector3(-0.6f, 0f, Random.Range(WayFrom + 0.4f, WayTo - 0.4f))));
        }

        Kid Child(Vector3 at)
        {
            string bracelet = Bracelets.Pick();
            Sprite s = Add(room, at, Pixel, bracelet + "0", bracelet + "1");
            s.Every = KidStep;
            return new Kid { Sprite = s };
        }

        // To the door, and back once they are at it.
        void Walk()
        {
            for (int i = kids.Count - 1; i >= 0; i--)
            {
                Kid kid = kids[i];
                if (TimeUtilities.Due(ref kid.NextPause, PauseEvery)) kid.Still = !secret && Random.value < PauseChance;
                if (kid.Still) continue;
                Vector3 at = kid.Sprite.At.localPosition;
                Vector3 to = kid.Leaving ? new Vector3(-0.7f, 0f, (WayFrom + WayTo) / 2f) : new Vector3((DoorFrom + DoorTo) / 2f, 0f, Long - 0.55f);
                Vector3 way = to - at;
                kid.Sprite.Flip = Vector3.Dot(way, PlayerUtilities.Head.right) < 0f;
                kid.Sprite.At.localPosition = Vector3.MoveTowards(at, to, kid.Speed * Time.deltaTime);
                Face(kid.Sprite);
                if (way.magnitude > 0.05f) continue;
                if (!kid.Leaving)
                {
                    kid.Leaving = true;
                    continue;
                }
                Remove(kid.Sprite);
                kids.RemoveAt(i);
            }
        }

        static void Face(Sprite s)
        {
            Vector3 size = s.At.localScale;
            s.At.localScale = new Vector3(Mathf.Abs(size.x) * (s.Flip ? -1f : 1f), size.y, 1f);
        }

        // in front of the player, inside the room
        void Say(string text)
        {
            Transform head = PlayerUtilities.Head;
            Vector3 at = head.position - root.position + head.forward.Flat().normalized * 1.3f + Vector3.up * 0.2f;
            words.transform.localPosition = new Vector3(Mathf.Clamp(at.x, 0.4f, Wide - 0.4f), at.y, Mathf.Clamp(at.z, 0.4f, Long - 0.2f));
            words.transform.rotation = Quaternion.LookRotation((words.transform.position - head.position).Flat());
            words.text = text;
        }

        // ---- the lid

        void PeekOut()
        {
            if (TimeUtilities.Due(ref nextPeek, PeekEvery)) lift = Random.value < 0.5f ? Gap : 0f;
        }

        // a hand up against it
        bool Pushing()
        {
            float under = root.position.y + Base + LidDeep;   // where it is solid
            bool Up(Vector3 hand) => hand.y > under - PushFrom && (hand - root.position - Box).Flat().magnitude < BoxHalf;
            return Up(leftHand) || Up(rightHand);
        }

        void Open()
        {
            boxed = false;
            lidSpeed = LidThrown;
            foreach (Collider c in shutIn) c.enabled = false;
            told.gameObject.SetActive(false);
            Voices.Play("Puppet", "bump2");
            LogManager.Info("security puppet: out of the box");
        }

        void MoveLid()
        {
            if (boxed)
            {
                float up = lift + (held && Time.time < bumpOver ? 0.05f : 0f);
                lifted = Mathf.MoveTowards(lifted, up, Peek * Time.deltaTime);
                lid.localPosition = Box + Vector3.up * (Base + lifted);
                return;
            }
            if (lidSpeed == Vector3.zero) return;
            lidSpeed += Vector3.down * LidGravity * Time.deltaTime;
            lid.localPosition += lidSpeed * Time.deltaTime;
            lid.Rotate(LidSpin * Time.deltaTime);
            if (lid.localPosition.y > LidDeep || lidSpeed.y > 0f) return;
            lidSpeed = Vector3.zero;   // on the floor, upside down
            lid.localPosition = new Vector3(lid.localPosition.x, LidDeep, lid.localPosition.z);
            lid.localRotation = Quaternion.Euler(180f, lid.localEulerAngles.y, 0f);
        }

        // ---- shut in

        IEnumerator ShutIn()
        {
            music.Play();
            held = true;
            lift = lifted = Gap;
            Glimpse(0f);
            foreach (Vector3 at in new[] { new Vector3(3.2f, 0f, 4.4f), new Vector3(3.95f, 0f, 3.9f), new Vector3(4.7f, 0f, 4.5f) })
            {
                Kid kid = Child(at);
                kid.Leaving = true;
                kid.Speed = Random.Range(0.8f, 1.2f);
                kids.Add(kid);
            }
            foreach (float _ in Over(BlackFor))
            {
                Bump();
                yield return null;
            }
            foreach (float t in Over(FadeFor))
            {
                black.Show(1f - t / FadeFor);
                Bump();
                yield return null;
            }
            black.Show(0f);
            for (float t = 0f; kids.Count > 0 && !skip; t += Time.deltaTime)
            {
                Glimpse(t / GirlIn);
                Bump();
                if (t > KidsStay) Walk();
                yield return null;
            }
            jumping = Time.time;
            foreach (float _ in Over(LidStays))
            {
                Bump();
                yield return null;
            }
            held = false;
            Open();
            foreach (float t in Over(GirlStays + GirlOut))
            {
                Glimpse(1f - (t - GirlStays) / GirlOut);
                yield return null;
            }
            girlAt.gameObject.SetActive(false);
            door.SetActive(false);
            LogManager.Info("security puppet: the exit is open");
            while (PlayerUtilities.Head.position.z - root.position.z < Long + 0.3f && !skip) yield return null;
            skip = false;
            yield return Alley();
        }

        void Glimpse(float light)
        {
            foreach (Material look in she.Looks) look.color = new Color(1f, 1f, 1f, Mathf.Clamp01(light));
        }

        // The lid against what holds it down, by itself or by the player's hands.
        void Bump()
        {
            if (!TimeUtilities.Due(ref nextBump, BumpEvery) || !Pushing() && Random.value >= BumpChance) return;
            bumpOver = Time.time + BumpFor;
            Voices.Play("Puppet", "bump");
        }

        // ---- the alley

        IEnumerator Alley()
        {
            black.Show(1f);
            inAlley = true;
            music.clip = Voices.Clip("Puppet", "rain2");
            music.Play();
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
            Vector3 from = alley.position + new Vector3(AlleyWide / 2f, HeadStart, 1f);
            TeleportUtilities.PutHead(from, Quaternion.identity);
            TeleportUtilities.Face(from + Vector3.forward);
            room.gameObject.SetActive(false);
            LogManager.Info("security puppet: in the alley");
            Vector3 lies = alley.position + new Vector3(AlleyWide / 2f, 0f, AlleyLong * SheLiesAt);
            for (float along = 0f; (PlayerUtilities.Head.position - lies).Flat().magnitude > SheIsNear && !skip; along = PlayerUtilities.Head.position.z - alley.position.z)
            {
                if (black.Alpha > 0f) black.Show(Mathf.Max(0f, black.Alpha - Time.deltaTime / FadeFor));
                if (broken < BreaksAt.Length && along > BreaksAt[broken] * AlleyLong) Break();
                SlowDown();
                if (TimeUtilities.Due(ref nextSpark, SparkEvery) && Random.value < SparkChance) Spark(SparksAtOnce);
                yield return null;
            }
            black.Show(0f);
            lying.Looks = new[] { Look("hug") };
            Resize(lying, Pixel);
            LogManager.Info("security puppet: found her");
            done();
            foreach (float _ in Over(LieFor, false))
            {
                SlowDown();
                yield return null;
            }
            float loud = music.volume;
            foreach (float t in Over(RainOutFor, false))
            {
                black.Show(Mathf.Clamp01(t / FadeFor));
                music.volume = loud * (1f - t / RainOutFor);
                SlowDown();
                yield return null;
            }
        }

        void Break()
        {
            broken++;
            Spark(SparksAtOnce * 3);
            GorillaTagger tagger = GorillaTagger.Instance;
            foreach (bool hand in new[] { true, false }) tagger.StartVibration(hand, tagger.tagHapticStrength, tagger.tagHapticDuration * 2f);
            LogManager.Info("security puppet: broken " + broken);
        }

        // Only what a push gives; the hands themselves are never slowed, that would feel sick.
        void SlowDown()
        {
            Rigidbody body = GorillaTagger.Instance.rigidbody;
            Vector3 now = body.linearVelocity, slow = Vector3.ClampMagnitude(now.Flat(), SpeedLeft[broken]);
            slow.y = broken == BreaksAt.Length ? Mathf.Min(now.y, JumpLeft) : now.y;
            if (slow != now) body.linearVelocity = slow;
        }

        void Spark(int many)
        {
            Transform head = PlayerUtilities.Head;
            Vector3 from = head.position + head.forward.Flat().normalized * 0.3f + Vector3.down * 0.2f;
            for (int i = 0; i < many; i++)
            {
                Transform t = MaterialUtilities.Primitive(PrimitiveType.Cube, spark, alley);
                t.position = from;
                t.localScale = Vector3.one * Random.Range(0.008f, 0.016f);
                sparks.Add((t, Random.insideUnitSphere * 1.4f + Vector3.up * 0.8f, Time.time + Random.Range(0.4f, 0.8f)));
            }
        }

        void Fly()
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                (Transform at, Vector3 speed, float over) = sparks[i];
                if (Time.time > over)
                {
                    Object.Destroy(at.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                speed += Vector3.down * 7f * Time.deltaTime;
                at.position += speed * Time.deltaTime;
                sparks[i] = (at, speed, over);
            }
        }

        // Every block falls its own height and starts over, just as the one above it gets there. In the alley they go with the player.
        void Fall(Vector3 head)
        {
            Transform[] blocks = inAlley ? alleyRain : roomRain;
            Vector3 fallen = RainWay * (Time.time * RainFalls % RainHigh);
            int first = Mathf.FloorToInt((head.z - alley.position.z) / RainDeep) - 1;
            for (int i = 0; i < blocks.Length; i++)
            {
                Vector3 up = -RainWay * RainHigh * (i % 2);
                blocks[i].localPosition = fallen + up + (inAlley ? new Vector3(0f, 0f, (first + i / 2) * RainDeep) : new Vector3(1f + 5f * (i / 2), 0f, Long + 0.1f));
            }
        }

        // ---- making it

        void BuildRoom()
        {
            Material wall = Paint(Wall), side = Paint(SideWall), trim = Paint(Trim), nothing = Paint(Ceiling), panel = Paint(Door);
            Vector3 At(float x, float z) => new Vector3(x, 0f, z);
            void Panel(Transform on, Material m, Vector3 a, Vector3 b, float low, float high) =>
                Show("Panel", Quads(Upright(a + Vector3.up * low, b + Vector3.up * low, high - low), Whole), m, on);

            Ground(room, Wide, Long + Outside, Full("floor"), 2f);
            Show("Ceiling", Quads(new[] { At(0f, 0f), At(Wide, 0f), At(Wide, Long), At(0f, Long) }.Select(p => p + Vector3.up * High).ToArray(), Whole), nothing, room);
            foreach ((float from, float to, float low, float high) in new[] { (0f, DoorFrom, 0f, High), (DoorFrom, DoorTo, DoorHigh, High), (DoorTo, WindowFrom, 0f, High),
                (WindowFrom, WindowTo, 0f, WindowLow), (WindowFrom, WindowTo, WindowHigh, High), (WindowTo, Wide, 0f, High) }) Panel(room, wall, At(from, Long), At(to, Long), low, high);
            foreach ((float from, float to) in new[] { (0f, DoorFrom), (DoorTo, Wide) }) Panel(room, trim, At(from, Long - 0.01f), At(to, Long - 0.01f), 0f, 0.1f);
            Panel(room, side, At(0f, 0f), At(0f, WayFrom), 0f, High);
            Panel(room, side, At(0f, WayFrom), At(0f, WayTo), WayHigh, High);
            Panel(room, side, At(0f, WayTo), At(0f, Long), 0f, High);
            Panel(room, side, At(Wide, Long), At(Wide, 0f), 0f, High);
            Panel(room, side, At(Wide, 0f), At(0f, 0f), 0f, High);

            door = room.Child("Door").gameObject;
            Panel(door.transform, panel, At(DoorFrom, Long + 0.02f), At(DoorTo, Long + 0.02f), 0f, DoorHigh);
            float middle = (DoorFrom + DoorTo) / 2f;
            Panel(door.transform, trim, At(middle - 0.03f, Long + 0.01f), At(middle + 0.03f, Long + 0.01f), 0f, DoorHigh);
            Solid(door, new Vector3(middle, High / 2f, Long + 0.25f), new Vector3(DoorTo - DoorFrom, High, 0.5f));
            Label(room, "EXIT", 3.4f, new Vector3(middle, DoorHigh + 0.24f, Long - 0.02f), new Color32(190, 0, 0, 255));
            clock = Label(room, secret ? "" : PartyFor.ToString(), 4f, new Vector3((WindowFrom + WindowTo) / 2f, (WindowHigh + High) / 2f, Long - 0.02f), Color.white);
            words = Label(room, "", 1.1f, Vector3.zero, Color.white);
            OnTop(words);   // or the child just touched, or a wall this close, hides them

            // solid all round, the open way too: only the children use it
            GameObject solid = room.gameObject;
            Solid(solid, new Vector3(-0.5f, High / 2f, Long / 2f), new Vector3(1f, High, Long + 2f));
            Solid(solid, new Vector3(Wide + 0.5f, High / 2f, Long / 2f), new Vector3(1f, High, Long + 2f));
            Solid(solid, new Vector3(Wide / 2f, High / 2f, -0.5f), new Vector3(Wide, High, 1f));
            Solid(solid, new Vector3(DoorFrom / 2f, High / 2f, Long + 0.25f), new Vector3(DoorFrom, High, 0.5f));
            Solid(solid, new Vector3((DoorTo + Wide) / 2f, High / 2f, Long + 0.25f), new Vector3(Wide - DoorTo, High, 0.5f));
            Solid(solid, new Vector3(Wide / 2f, High + 0.5f, Long / 2f), new Vector3(Wide + 2f, 1f, Long + 4f));

            BuildBox();
            if (!secret) return;
            girlAt = room.Child("Girl");
            she = Add(girlAt, new Vector3((WindowFrom + WindowTo) / 2f, WindowLow - 0.05f, Long + 0.3f), GirlBigger * Pixel, "girl0", "girl1");
            she.Every = Blink;
            roomRain = Pour(room, 2);
        }

        // Two halves with the present's picture going on from one to the other, dark inside.
        void BuildBox()
        {
            Material gift = Full("gift"), inside = Paint(InBox);
            Transform below = room.Child("Box", Box);
            lid = room.Child("Lid", Box + Vector3.up * Base);
            Vector3[] around = { new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, -1f) };   // clockwise from above
            float cut = Base / (Base + LidDeep);
            foreach ((Transform on, float high, float from, float to, float over) in new[] { (below, Base, 0f, cut, 0f), (lid, LidDeep, cut, 1f, 0.015f) })
            {
                Vector2[] uv = { new Vector2(0f, from), new Vector2(0f, to), new Vector2(1f, to), new Vector2(1f, from) };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = around[i] * (BoxHalf + over), b = around[(i + 1) % 4] * (BoxHalf + over);
                    Show("Outside", Quads(Upright(b, a, high), uv), gift, on);
                    Vector3 lap = Vector3.down * over * 2f;   // no light between the two halves
                    Show("Inside", Quads(Upright(a * 0.99f + lap, b * 0.99f + lap, high), Whole), inside, on);
                }
            }
            Vector3[] top = around.Select(p => p * (BoxHalf + 0.015f) + Vector3.up * LidDeep).ToArray();
            Show("Top", Quads(top, Whole), gift, lid);
            Show("Under", Quads(top.Reverse().Select(p => p + Vector3.down * 0.01f).ToArray(), Whole), inside, lid);
            Add(lid, Vector3.up * LidDeep, Pixel, secret ? "present" : "bow");

            const float thick = 0.06f;
            foreach ((float low, float high, bool shut) in new[] { (0f, Base, false), (Base, Base + LidDeep, true) })
                foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 across = new Vector3(Mathf.Abs(way.z), 0f, Mathf.Abs(way.x));
                    BoxCollider c = Solid(room.gameObject, Box + way * BoxHalf + Vector3.up * (low + high) / 2f, across * BoxHalf * 2f + (Vector3.one - across) * thick + Vector3.up * (high - low - thick));
                    if (shut) shutIn.Add(c);
                }
            shutIn.Add(Solid(room.gameObject, Box + Vector3.up * (Base + LidDeep + 0.25f), new Vector3(BoxHalf * 2f, 0.5f, BoxHalf * 2f)));

            // on the lid's inside, in front of the player
            Vector3 ahead = Vector3.forward * (BoxHalf - 0.03f);
            told = Label(lid, secret ? "" : "Do not let your assigned\nchild reach the exit.\n\nYour color code is:", 0.5f, ahead + Vector3.up * 0.26f, Color.white);
            toldGreen = Label(lid, secret ? "" : "GREEN", 0.8f, ahead + Vector3.up * 0.06f, new Color32(0, 255, 0, 255));
        }

        void BuildAlley()
        {
            Material brick = Paint(Brick), right = Paint(BrickRight), end = Paint(Ceiling);
            spark = Paint(new Color32(255, 235, 40, 255));
            Ground(alley, AlleyWide, AlleyLong, Full("floor"), 2f);
            Vector3 a = Vector3.zero, b = Vector3.forward * AlleyLong, over = Vector3.right * AlleyWide;
            Show("Left", Quads(Upright(a, b, AlleyHigh), Whole), brick, alley);
            Show("Right", Quads(Upright(b + over, a + over, AlleyHigh), Whole), right, alley);
            Show("End", Quads(Upright(b, b + over, AlleyHigh), Whole), end, alley);
            Show("Start", Quads(Upright(a + over, a, AlleyHigh), Whole), end, alley);
            GameObject solid = alley.gameObject;
            Vector3 middle = new Vector3(AlleyWide, AlleyHigh, AlleyLong) / 2f;
            foreach (float x in new[] { -0.5f, AlleyWide + 0.5f }) Solid(solid, new Vector3(x, middle.y, middle.z), new Vector3(1f, AlleyHigh, AlleyLong + 2f));
            foreach (float z in new[] { -0.5f, AlleyLong + 0.5f }) Solid(solid, new Vector3(middle.x, middle.y, z), new Vector3(AlleyWide, AlleyHigh, 1f));
            Solid(solid, new Vector3(middle.x, AlleyHigh + 0.5f, middle.z), new Vector3(AlleyWide + 2f, 1f, AlleyLong + 2f));

            // FNAF 6 shows one wall; the other has some of the same, half a step on
            float Along(float x) => x / 5760f * AlleyLong;
            void Row(float[] all, string look, float off, float size)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    Add(alley, new Vector3(off, 0f, Along(all[i])), size * Pixel, look);
                    if (i % 2 == 0 && all[i] < 4900f) Add(alley, new Vector3(AlleyWide - off, 0f, Along(all[i]) + 3.1f), size * Pixel, look);
                }
            }
            Row(BinsAt, "bin", 0.4f, 1.1f);
            Row(BagsAt, "bag", 0.45f, 0.95f);
            Material poster = Full("poster");
            Vector2 size2 = new Vector2(pictures["poster"].width, pictures["poster"].height) * Pixel * 1.2f;
            var at = new List<Vector3>();
            foreach (float x in PostersAt)
            {
                Vector3 low = new Vector3(0.01f, 1f + x % 100f / 300f, Along(x)), wide = Vector3.forward * size2.x;
                at.AddRange(Upright(low, low + wide, size2.y));
                low += new Vector3(AlleyWide - 0.02f, 0f, 2.2f);
                at.AddRange(Upright(low + wide, low, size2.y));
            }
            Show("Posters", Quads(at, Enumerable.Repeat(Whole, at.Count / 4).SelectMany(q => q).ToArray()), poster, alley);
            lying = Add(alley, new Vector3(AlleyWide / 2f, 0f, AlleyLong * SheLiesAt), Pixel, "lying");
            alleyRain = Pour(alley, 4);
        }

        Transform[] Pour(Transform on, int across)
        {
            // wider than the alley, as it falls slanted
            Mesh mesh = Drops(Streaks, new Vector3(-2f, 0f, 0f), new Vector3(AlleyWide + 2f, RainHigh, RainDeep), Drop);
            Material rain = RainPaint();
            return Enumerable.Range(0, across * 2).Select(_ => Show("Rain", mesh, rain, on).transform).ToArray();
        }

        TextMeshPro Label(Transform on, string text, float size, Vector3 at, Color color) => Label(on, text, size, new Vector2(4f, 1f), at, color);
    }
}
