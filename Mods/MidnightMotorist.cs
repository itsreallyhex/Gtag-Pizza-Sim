using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // FNAF 6's Midnight Motorist from inside the car: four laps of a night road full of others. On the last one there is a way off
    // it, to a drive home in the rain, and a father at his son's door.
    public sealed class MidnightMotorist : SceneMinigame
    {
        // FNAF 6's numbers: its pixels, 60 frames a second, a speed of 8 is a pixel a frame
        const float SpeedUnit = 60f / 8f;
        const float Ring = 17700f;            // once around
        const float From = 315f, SideFrom = 505f, FinishAt = 17982f;
        const float SideLeast = 60f, SideMost = 1020f;
        const int Laps = 4;
        const float Fast = 150f, Fastest = 200f;
        const float Quicker = 20f, QuickerFast = 5f;   // speed a second
        const float AfterCrash = 5f, SpinFor = 0.9f;
        const float PointsASecond = 60f;      // over Fast
        const float TurnFrom = 13829f, TurnTo = 14289f;
        const float GoalFor = 3f, FadeFor = 0.85f, LapFor = 0.83f;
        static readonly string[] Count = { "three", "two", "one", "go" };
        static readonly int[,] SameWay =
        {
            { 2220, 88 }, { 2584, 460 }, { 3668, 184 }, { 3576, 348 }, { 5088, 192 }, { 5520, 344 }, { 1188, 76 }, { 124, 196 }, { 6316, 456 }, { 7012, 456 }, { 7480, 336 },
            { 6608, 200 }, { 8084, 84 }, { 8852, 196 }, { 8604, 344 }, { 10380, 452 }, { 11192, 452 }, { 10840, 92 }, { 12304, 448 }, { 11600, 92 }, { 13600, 332 },
            { 14644, 336 }, { -952, 180 }, { -2044, 472 }, { 15952, 188 }, { -2476, 340 },
        };
        static readonly int[,] Oncoming =
        {
            { 2420, 598 }, { 3460, 724 }, { 4396, 596 }, { 4044, 988 }, { 6296, 720 }, { 7928, 600 }, { 7580, 988 }, { 8772, 856 }, { 10136, 592 }, { 10860, 1000 },
            { 11152, 864 }, { 11772, 716 }, { 15056, 728 }, { 16544, 976 }, { 17672, 592 }, { 18872, 980 }, { 19696, 592 }, { 20752, 724 }, { 21308, 988 }, { 22168, 608 },
            { 5908, 984 }, { 9596, 712 }, { 13036, 984 }, { 13548, 596 }, { 16020, 600 }, { 15500, 856 }, { 17908, 856 }, { 22020, 876 }, { 23404, 744 },
        };

        // metres
        const float Scale = 1f / 40f;         // of a road pixel
        const float YardScale = 1f / 190f;    // the yard is drawn closer up
        const float RoadBehind = 20f, RoadAhead = 260f;
        const float RaceFar = 260f, NightFar = 130f;
        const float SideSpeed = 9f;           // a second, the wheel all the way round
        const float HitSide = 1.75f, HitLong = 2.7f;
        static readonly Vector3 Eyes = new Vector3(0f, 1.15f, 0f);
        const float Standing = 0.7f;

        // the drive
        const float DriveSpeed = 500f;        // FNAF 6's, in its pixels a second
        const float DriveQuicker = 350f, DriveBrake = 600f;
        const float CarHalf = 55f;
        const float NarrowsBy = 150f;
        const float PastNarrow = 320f;
        const float Glancing = 0.35f;         // of its speed left along a wall, or it stops
        const float TurnSpeed = 110f;         // degrees a second, the wheel all the way round
        const float SlowerInTurn = 0.55f;
        const float Loose = 0.12f;            // the wheel this near its middle: the car lines up with the road
        const float Straightens = 60f;        // degrees a second
        const float TurnsIn = 0.3f;           // the wheel this far, and it goes for the road on that side
        const float OpenFor = 480f;           // one goes on at least this far
        const float LookAround = 320f, PulledIn = 300f;   // how far off it may be, and how fast the car is brought to it
        const float BlinkFor = 0.3f;
        const float BackIn = 1.9f, LeftFor = 3.5f;   // metres from the car
        static readonly Vector2[] Ways = { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };   // north, east, south, west
        const int East = 1, South = 2, West = 3;

        const float WallHigh = 4f, HouseHigh = 2.5f;
        const float AtDoor = 1.1f, HandAtDoor = 0.4f;
        const float NotYet = 9f;              // seconds before he goes on by himself, so nobody waits for nothing
        const float LineLeast = 4f, LineLetter = 0.07f;
        const float LineAway = 1.5f;

        const float RainCell = 6f, RainHigh = 5f, RainFalls = 7f, RainDrop = 0.025f;
        const int Streaks = 110;
        static readonly Vector2 CarDry = new Vector2(0.95f, 2.6f);

        static readonly Color32 White = new Color32(248, 252, 248, 255), Pink = new Color32(200, 0, 200, 255), Seat = new Color32(26, 10, 34, 255),
            RoadGrey = new Color32(40, 40, 40, 255), Dark = new Color32(8, 12, 8, 255), Night = new Color32(0, 0, 8, 255),
            Pine = new Color32(0, 28, 0, 255), PineLight = new Color32(8, 40, 0, 255), Trunk = new Color32(64, 64, 64, 255),
            CarPaint = new Color32(112, 80, 100, 255), CarTrim = new Color32(84, 58, 78, 255), Glass = new Color32(96, 96, 168, 255), Lamp = new Color32(232, 224, 0, 255),
            WallOut = new Color32(24, 52, 96, 255), WallIn = new Color32(46, 92, 176, 255), Roof = new Color32(56, 0, 0, 255), Wood = new Color32(72, 32, 0, 255), Knob = new Color32(112, 68, 0, 255),
            Yellow = new Color32(192, 192, 0, 255), Green = new Color32(0, 192, 0, 255), Grey = new Color32(180, 180, 180, 255);

        sealed class Car
        {
            public Transform At;
            public float X, Side, Speed;   // its pixels; back the other way when it is less than 0
            public bool Hit;
        }

        readonly System.Action done;
        readonly Blocks.Palette palette = new Blocks.Palette();
        readonly Material paint;
        readonly AudioSource motor, rain;
        readonly List<Car> cars = new List<Car>();
        Transform race, track, map, foot, outside, yard;
        Transform[] drops = { };
        Mesh wet, wetCar;
        Cockpit car;
        Material road, banner;
        Transform bannerAt, finish, gap;
        TextMeshPro lapText, speedText, pointText, told, line;
        Transform lineAt;
        BoxCollider shut;
        Renderer glow;
        Material glowLit, glowDark;

        string at = "race";
        float along = From, side = SideFrom, speed, points, spinOver;
        int lap = 1;
        bool turnedOff;
        Vector2 now = NightMap.Start;   // on the map
        float facing = South * 90f;     // degrees, north is 0
        float going;
        bool walking;
        float lineOver;
        readonly HashSet<Vector2> faded = new HashSet<Vector2>();   // of the map's

        public override string Status => "Midnight Motorist\n" + (at == "race" ? "lap " + lap + " of " + Laps : at == "drive" ? "later that night" : "home");

        int Way => Mathf.RoundToInt(facing / 90f) % 4;   // the nearest of Ways

        // done is called once he has found his son gone
        public MidnightMotorist(Vector3 corner, System.Action done) : base("MidnightMotorist", "Motorist", corner)
        {
            this.done = done;
            Keep(palette.Picture);
            paint = Paint(Color.white);
            paint.mainTexture = palette.Picture;
            motor = Voices.Loop(root.gameObject, "Motorist", "drive2", 0.12f, 0f);
            rain = Voices.Loop(root.gameObject, "Puppet", "rain2", 0f, 0f);
        }

        public override IEnumerator Load()
        {
            foreach (string sound in new[] { "240 Bits Per Mile draft 2", "Smashing Windshields v2", "countdown", "GO3", "crash", "lap", "knock1", "knock3" }) Voices.Clip("Motorist", sound);
            Voices.Clip("Puppet", "rain3");
            yield return pictures.Load(Count.Concat(new[] { "road", "finish", "lap", "goal", "other" }));
            pictures.Repeat("road");
            pictures.Repeat("finish");
            if (pictures["road"] != null) pictures["road"].anisoLevel = 9;   // or the lines shimmer far off
            BuildRace();
            Camera.main.farClipPlane = RaceFar;
            Start = root.position + Eyes;
            Begin(All());
        }

        IEnumerator All()
        {
            yield return Race();
            if (!turnedOff) yield break;
            yield return Drive();
            yield return Home();
        }

        // ---- the race

        IEnumerator Race()
        {
            TeleportUtilities.Hold();   // in the seat
            Camera.main.farClipPlane = RaceFar;
            foreach (string look in Count)
            {
                if (skip) break;
                Voices.Play("Motorist", look == "go" ? "GO3" : "countdown");
                Banner(look);
                if (look == "go") motor.Play();
                foreach (float _ in Over(1f))
                {
                    if (look == "go") Go();
                    else
                    {
                        Hands();
                        Around(0f);
                    }
                    yield return null;
                }
            }
            Banner(null);
            music.clip = Voices.Clip("Motorist", "240 Bits Per Mile draft 2");
            music.Play();
            float lapOver = 0f;
            while (!skip && !turnedOff)
            {
                int was = lap;
                bool goal = Go();
                if (goal) break;
                if (lap != was)
                {
                    Voices.Play("Motorist", "lap");
                    Banner("lap");
                    lapOver = Time.time + LapFor;
                }
                else if (lapOver > 0f && Time.time > lapOver)
                {
                    lapOver = 0f;
                    Banner(null);
                }
                turnedOff = lap == Laps && along > TurnFrom && along < TurnTo && side >= SideMost - 25f && car.Steer > 0.25f;
                yield return null;
            }
            LogManager.Info("midnight motorist: " + (skip ? "skipped" : turnedOff ? "off the road" : "the goal") + ", " + Mathf.RoundToInt(points) + " points");
            motor.Stop();
            if (skip || turnedOff)
            {
                skip = false;
                turnedOff = true;
                music.Stop();
                yield break;
            }
            Voices.Play("Motorist", "lap");
            Banner("goal");
            foreach (float t in Over(GoalFor + FadeFor, false))
            {
                Go();
                pointText.alpha = (int)(t / 0.1f) % 2;
                black.Show(Mathf.Clamp01((t - GoalFor) / FadeFor));
                music.volume = 0.5f * (1f - black.Alpha);
                yield return null;
            }
        }

        // A frame further; true at the end of the last lap.
        bool Go()
        {
            Hands();
            float dt = Time.deltaTime;
            if (speed < Fastest) speed = Mathf.Min(Fastest, speed + (speed < Fast ? Quicker : QuickerFast) * dt);
            if (speed > Fast) points += PointsASecond * dt;
            along += speed * SpeedUnit * dt;
            if (Time.time > spinOver) side = Mathf.Clamp(side + car.Steer * SideSpeed / Scale * dt, SideLeast, SideMost);
            bool over = along >= FinishAt;
            if (over)
            {
                along -= Ring;
                if (lap < Laps)
                {
                    lap++;
                    over = false;
                }
            }
            Around(dt);
            lapText.Show("LAP " + Mathf.Min(lap, Laps));
            speedText.Show(Mathf.RoundToInt(speed) + " MPH");
            pointText.Show(Mathf.RoundToInt(points).ToString());
            return over;
        }

        // the road and the others, from where the player is
        void Around(float dt)
        {
            Traffic(dt);
            track.localPosition = Vector3.left * (side - 540f) * Scale;
            if (road != null) road.mainTextureOffset = new Vector2(along / 1920f % 1f, 0f);
            finish.localPosition = Vector3.forward * Ahead(FinishAt) * Scale;
            gap.gameObject.SetActive(lap == Laps);
            gap.localPosition = Vector3.forward * Ahead(TurnFrom) * Scale;
        }

        // The road goes round: how far off a place on it is, from a little behind the player on.
        float Ahead(float x) => Mathf.Repeat(x - along + RoadBehind / Scale, Ring) - RoadBehind / Scale;

        void Traffic(float dt)
        {
            foreach (Car c in cars)
            {
                c.X += c.Speed * SpeedUnit * dt;
                float off = Ahead(c.X) * Scale;
                if (off > RoadAhead) c.Hit = false;   // it comes back the next time round
                bool seen = !c.Hit && off < RoadAhead;
                if (c.At.gameObject.activeSelf != seen) c.At.gameObject.SetActive(seen);
                if (!seen) continue;
                c.At.localPosition = new Vector3((c.Side - 540f) * Scale, 0f, off);
                if (Time.time < spinOver || Mathf.Abs(off) > HitLong || Mathf.Abs(c.Side - side) * Scale > HitSide) continue;
                c.Hit = true;
                c.At.gameObject.SetActive(false);
                speed = AfterCrash;
                spinOver = Time.time + SpinFor;
                Voices.Play("Motorist", "crash");
                Shake();
                LogManager.Info("midnight motorist: crash");
            }
        }

        static void Shake()
        {
            GorillaTagger tagger = GorillaTagger.Instance;
            foreach (bool left in new[] { true, false }) tagger.StartVibration(left, tagger.tagHapticStrength, tagger.tagHapticDuration * 2f);
        }

        // big in front of the car; null for none
        void Banner(string look)
        {
            bannerAt.gameObject.SetActive(look != null);
            Texture2D picture = look == null ? null : pictures[look];
            if (picture == null) return;
            banner.mainTexture = picture;
            bannerAt.localScale = new Vector3(picture.width, picture.height, 1f) * 0.006f;
        }

        // ---- the drive

        IEnumerator Drive()
        {
            black.Show(1f);
            at = "drive";
            Object.Destroy(race.gameObject);
            yield return pictures.Load(new[] { "sign0", "sign1", "green", "grave", "bin", "grass", "step", "broken", "window", "man", "tv", "paw0", "paw1", "bush" });
            BuildMap();
            yield return null;
            BuildYard();
            Camera.main.farClipPlane = NightFar;
            Sit();
            music.clip = Voices.Clip("Motorist", "Smashing Windshields v2");
            rain.clip = Voices.Clip("Puppet", "rain2");
            Fades();
            foreach (float _ in Over(1f, false)) yield return null;
            music.Play();
            rain.Play();
            LogManager.Info("midnight motorist: later that night");
            bool home = false, greeted = false, away = false;
            while (!home && !skip)
            {
                if (black.Alpha > 0f) black.Show(Mathf.Max(0f, black.Alpha - Time.deltaTime / BlinkFor));
                Fades();
                if (!walking)
                {
                    if (Steer()) GetOut();
                    away = false;
                }
                else
                {
                    Vector2 me = OnMap(PlayerUtilities.Head.position);
                    float off = (PlayerUtilities.Head.position - outside.position).Flat().magnitude;
                    away |= off > LeftFor;
                    if (away && off < BackIn) GetIn();
                    if (!greeted && Vector2.Distance(me, NightMap.GreenMan) * Scale < 2.5f)
                    {
                        greeted = true;
                        Tell("Come on, you know you can't be here. Don't make this more difficult than it has to be.", Green);
                    }
                    home = Mathf.Abs(me.x - NightMap.Enter.x) < 60f && Mathf.Abs(me.y - NightMap.Enter.y) < 55f;
                }
                yield return null;
            }
            skip = false;
        }

        // A frame of driving, hands on the wheel, or slowing down with them off; true where the player gets out.
        bool Steer()
        {
            Hands();
            float dt = Time.deltaTime, wheel = car.Steer;
            if (Mathf.Abs(wheel) > Loose) facing = Mathf.Repeat(facing + wheel * TurnSpeed * dt, 360f);
            else facing = Mathf.MoveTowardsAngle(facing, Way * 90f, Straightens * dt);
            float want = car.Held ? DriveSpeed * (1f - SlowerInTurn * Mathf.Abs(wheel)) : 0f;
            going = Mathf.MoveTowards(going, want, (going < want ? DriveQuicker : DriveBrake) * dt);

            float angle = facing * Mathf.Deg2Rad;
            Vector2 was = now, step = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * going * dt;
            if (Mathf.Abs(wheel) > TurnsIn) step = IntoRoad(step, wheel > 0f, dt);
            if (Free(now + step)) now += step;
            else
            {
                // along the wall, unless it is straight into it
                Vector2 more = new Vector2(step.x, 0f), less = new Vector2(0f, step.y);
                if (more.sqrMagnitude < less.sqrMagnitude) (more, less) = (less, more);
                Vector2 right = Ways[(Way + 1) % 4];
                float around;
                if (Free(now + more)) now += more;
                else if ((around = WayAround(now + more, right)) != 0f) now += right * around * PastNarrow * dt;
                else if (less.magnitude > step.magnitude * Glancing && Free(now + less)) now += less;
                else going = 0f;
            }
            Place();
            return Way == West && NightMap.GetOut.Any(o => was.x > o.x && now.x <= o.x && Mathf.Abs(now.y - o.y) < NightMap.GetOutHigh);
        }

        // Turning toward a road to the side: never past it, and brought in line with it, or the narrow ones are hard to hit.
        Vector2 IntoRoad(Vector2 step, bool right, float dt)
        {
            int to = right ? Mathf.CeilToInt((facing + 15f) / 90f) : Mathf.FloorToInt((facing - 15f) / 90f);
            Vector2 aside = Ways[(to + 4) % 4], along = Ways[(to + 5) % 4];
            for (float off = 0f; off <= LookAround; off += 20f)
                foreach (float sign in new[] { 1f, -1f })
                {
                    Vector2 from = now + along * off * sign;
                    if (!Free(from) || !Open(from, aside)) continue;
                    if (off == 0f) return step;
                    float past = Vector2.Dot(step, along);
                    if (past * sign < 0f) step -= along * past;
                    return step + along * sign * Mathf.Min(off, PulledIn * dt);
                }
            return step;
        }

        static bool Open(Vector2 from, Vector2 aside)
        {
            for (float k = 40f; k <= OpenFor; k += 40f) if (!Free(from + aside * k)) return false;
            return true;
        }

        void Hands()
        {
            car.Tick(leftHand, rightHand);
            told.gameObject.SetActive(!car.Held);
        }

        // where the road narrows: which side it goes on, or 0; never into the hidden way, that one is for the player to find
        static float WayAround(Vector2 next, Vector2 right)
        {
            for (float off = 10f; off <= NarrowsBy; off += 10f)
                foreach (float to in new[] { 1f, -1f })
                    if (Free(next + right * to * off, false)) return to;
            return 0f;
        }

        static bool Free(Vector2 p, bool hidden = true) => NightMap.OnRoad(p + Vector2.left * CarHalf, hidden) && NightMap.OnRoad(p + Vector2.right * CarHalf, hidden)
            && NightMap.OnRoad(p + Vector2.up * CarHalf, hidden) && NightMap.OnRoad(p + Vector2.down * CarHalf, hidden);

        // The map around the car, which stays where it is.
        void Place()
        {
            map.localRotation = Quaternion.Euler(0f, -facing, 0f);
            map.localPosition = -(map.localRotation * OnGround(now));
        }

        static Vector3 OnGround(Vector2 p) => new Vector3(p.x, 0f, -p.y) * Scale;

        Vector2 OnMap(Vector3 world)
        {
            Vector3 p = map.InverseTransformPoint(world) / Scale;
            return new Vector2(p.x, -p.z);
        }

        void Sit()
        {
            walking = false;
            foot.gameObject.SetActive(false);
            outside.gameObject.SetActive(false);
            car.Root.gameObject.SetActive(true);
            car.LetGo();
            going = 0f;
            Place();
            TeleportUtilities.Hold();
            PutPlayer(root.position + Eyes);
            foreach (Transform block in drops) block.GetComponent<MeshFilter>().sharedMesh = block == drops[4] || block == drops[13] ? wetCar : wet;
        }

        void GetIn()
        {
            black.Show(1f);
            facing = East * 90f;
            now.x += CarHalf * 2f;   // out of the place that puts them out
            Sit();
            LogManager.Info("midnight motorist: back in the car");
        }

        void GetOut()
        {
            black.Show(1f);
            walking = true;
            facing = West * 90f;   // lined up with the ground he gets out on
            Place();
            outside.localPosition = OnGround(now);
            outside.gameObject.SetActive(true);
            car.Root.gameObject.SetActive(false);
            foot.gameObject.SetActive(true);
            Physics.SyncTransforms();   // the ground is there before the player is
            PutPlayer(root.position + new Vector3(-1.6f, Standing, 1.4f));
            TeleportUtilities.Release();
            foreach (Transform block in drops) block.GetComponent<MeshFilter>().sharedMesh = wet;
            LogManager.Info("midnight motorist: out of the car at " + now);
        }

        // looking the way the car goes
        static void PutPlayer(Vector3 to)
        {
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
            TeleportUtilities.PutHead(to, Quaternion.identity);
            TeleportUtilities.Face(to + Vector3.forward);
        }

        void Fades()
        {
            foreach (Vector2 at in NightMap.Fades) if (Vector2.Distance(now, at) < 330f) faded.Add(at);
            music.volume = 0.5f * (0.9f - faded.Count * 0.09f);
            rain.volume = 0.1f + faded.Count * 0.09f;
        }

        // ---- the yard

        IEnumerator Home()
        {
            at = "home";
            black.Show(1f);
            music.Stop();
            rain.volume = 1f;
            map.gameObject.SetActive(false);
            foot.gameObject.SetActive(false);
            car.Root.gameObject.SetActive(false);
            yard.gameObject.SetActive(true);
            Physics.SyncTransforms();
            foreach (Transform block in drops) block.GetComponent<MeshFilter>().sharedMesh = wet;
            walking = true;
            PutPlayer(yard.TransformPoint(InYard(NightMap.YardStart) + Vector3.up * Standing));
            TeleportUtilities.Release();
            LogManager.Info("midnight motorist: home");
            bool greeted = false;
            int said = 0;   // of what he says at the door
            float since = 0f;
            while (said < 5 && !skip)
            {
                if (black.Alpha > 0f) black.Show(Mathf.Max(0f, black.Alpha - Time.deltaTime / BlinkFor));
                Vector3 head = PlayerUtilities.Head.position;
                Vector2 me = YardMap(head);
                bool inside = NightMap.In(NightMap.HouseAll, me);
                Inside(inside);
                glow.sharedMaterial = Mathf.PerlinNoise(Time.time * 4f, 0f) > 0.5f ? glowLit : glowDark;
                if (!greeted && inside && Vector2.Distance(me, NightMap.Told) * YardScale < 1.6f)
                {
                    greeted = true;
                    Tell("Leave him alone tonight. He had a rough day.", Grey);
                }
                bool atDoor = Touching(head, yard.TransformPoint(InYard(NightMap.HisDoor) + Vector3.up * 0.9f), AtDoor, HandAtDoor);
                bool away = Vector2.Distance(me, NightMap.Away) * YardScale < 1.2f || me.y > NightMap.Away.y || Time.time - since > NotYet;
                if (said % 2 == 0 && said < 4 && atDoor && Time.time > lineOver - 1f)
                {
                    Vector3 door = yard.TransformPoint(InYard(NightMap.HisDoor) + Vector3.up);
                    Voices.PlayAt("Motorist", said == 0 ? "knock1" : "knock3", door);
                    Shake();
                    Tell(said == 0 ? "I told you not to close your door." : "OPEN THE DOOR!", Yellow);
                    said++;
                    since = Time.time;
                }
                else if (said % 2 == 1 && away && Time.time > lineOver - 1f)
                {
                    Tell(said == 1 ? "This is my house. He can't ignore me like that." : "I'll find a way in from outside...", Yellow);
                    if (++said == 4) shut.enabled = false;
                }
                else if (said == 4 && Vector2.Distance(me, NightMap.Gap) * YardScale < 1.7f)
                {
                    Tell("Ran off to that place again. He will be sorry when he gets back.", Yellow);
                    said++;
                }
                yield return null;
            }
            LogManager.Info("midnight motorist: he is gone");
            done();
            if (!skip) foreach (float _ in Over(Mathf.Max(0f, lineOver - Time.time))) yield return null;
            float loud = rain.volume;
            foreach (float t in Over(FadeFor, false))
            {
                black.Show(Mathf.Max(black.Alpha, t / FadeFor));
                rain.volume = loud * (1f - t / FadeFor);
                yield return null;
            }
        }

        // no rain under the roof, only its sound
        void Inside(bool inside)
        {
            if (drops[0].gameObject.activeSelf == !inside) return;
            foreach (Transform block in drops) block.gameObject.SetActive(!inside);
            rain.clip = Voices.Clip("Puppet", inside ? "rain3" : "rain2");
            rain.volume = 1f;
            rain.Play();
        }

        static Vector3 InYard(Vector2 p) => new Vector3(p.x - NightMap.Yard.xMin, 0f, NightMap.Yard.yMax - p.y) * YardScale;

        Vector2 YardMap(Vector3 world)
        {
            Vector3 p = yard.InverseTransformPoint(world) / YardScale;
            return new Vector2(p.x + NightMap.Yard.xMin, NightMap.Yard.yMax - p.z);
        }

        // ---- every frame

        void Tell(string text, Color color)
        {
            line.text = text;
            line.color = color;
            lineOver = Time.time + LineLeast + text.Length * LineLetter;
            lineAt.position = LineSpot();
            lineAt.gameObject.SetActive(true);
            LogManager.Info("midnight motorist: " + text);
        }

        static Vector3 LineSpot()
        {
            Transform head = PlayerUtilities.Head;
            return head.position + head.forward.Flat().normalized * LineAway + Vector3.down * 0.3f;
        }

        protected override void Step(Vector3 head)
        {
            if (lineAt.gameObject.activeSelf)
            {
                if (Time.time > lineOver) lineAt.gameObject.SetActive(false);
                lineAt.position = Vector3.Lerp(lineAt.position, LineSpot(), Time.deltaTime * 3f);
                Vector3 to = (lineAt.position - head).Flat();
                if (to != Vector3.zero) lineAt.rotation = Quaternion.LookRotation(to);
            }
            if (drops.Length == 0 || !drops[0].gameObject.activeSelf) return;
            // three by three around the player, two high; each falls its own height and starts over
            Vector3 middle = walking ? new Vector3(Mathf.Round((head.x - root.position.x) / RainCell), 0f, Mathf.Round((head.z - root.position.z) / RainCell)) * RainCell : Vector3.zero;
            float fallen = Time.time * RainFalls % RainHigh;
            for (int i = 0; i < drops.Length; i++)
                drops[i].localPosition = middle + new Vector3((i % 3 - 1) * RainCell, i / 9 * RainHigh - fallen, (i / 3 % 3 - 1) * RainCell);
        }

        // ---- making it

        Renderer Show(string name, Blocks blocks, Transform on) => Show(name, Quads(blocks.At, blocks.Uv), paint, on);

        void BuildRace()
        {
            race = root.Child("Race");
            track = race.Child("Track");
            road = Full("road");
            Vector3 corner = new Vector3(-13.5f, 0f, -RoadBehind);
            float wide = 27f, far = RoadBehind + RoadAhead;
            Show("Road", Quads(new[] { corner, corner + Vector3.forward * far, corner + new Vector3(wide, 0f, far), corner + Vector3.right * wide },
                new[] { U(-RoadBehind, 1f), U(RoadAhead, 1f), U(RoadAhead, 0f), U(-RoadBehind, 0f) }), road, track);
            Vector2 U(float z, float v) => new Vector2(z / Scale / 1920f, v);

            finish = track.Child("Finish");
            Flat(finish, "finish", Full("finish"), new Vector3(0f, 0.01f, 1.2f), new Vector2(27f, 2.4f), new Vector2(33.75f, 3f));
            gap = track.Child("Gap");
            var hole = new Blocks(palette);
            hole.Floor(new Vector3(10.4f, 0.015f, 0f), 6.5f, (TurnTo - TurnFrom) * Scale, Night);
            Show("Hole", hole, gap);

            var body = new Blocks(palette);
            body.Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.5f, 2.5f), White);
            foreach (float z in new[] { -0.7f, 0.7f }) body.Box(new Vector3(0f, 0.36f, z), new Vector3(1.6f, 0.5f, 0.55f), White);
            body.Box(new Vector3(0f, 0.8f, -0.1f), new Vector3(0.66f, 0.3f, 1f), White);
            Mesh shape = Quads(body.At, body.Uv);
            Material under = Look("other");
            foreach ((int[,] all, int to) in new[] { (SameWay, 1), (Oncoming, -1) })
                for (int i = 0; i < all.GetLength(0); i++)
                {
                    Transform t = track.Child("Car");
                    Show("Body", shape, paint, t);
                    Flat(t, "Glow", under, Vector3.up * 0.02f, new Vector2(3.2f, 4f), Vector2.one, true);
                    cars.Add(new Car { At = t, X = all[i, 0], Side = all[i, 1], Speed = to * (20f + Random.Range(0, 20)) });
                }
            cars.RemoveAll(c =>
            {
                bool inTheWay = Mathf.Abs(Ahead(c.X)) < 700f && Mathf.Abs(c.Side - side) < 120f;
                if (inTheWay) Object.Destroy(c.At.gameObject);
                return inTheWay;
            });

            car = Inside(race, White, Pink);
            Transform dash = car.Root;
            lapText = Label(dash, "LAP 1", 0.7f, new Vector2(0.5f, 0.1f), new Vector3(-0.48f, -0.46f, 0.57f), Color.white);
            speedText = Label(dash, "0 MPH", 0.7f, new Vector2(0.5f, 0.1f), new Vector3(0.48f, -0.46f, 0.57f), Color.white);
            pointText = Label(dash, "0", 1.1f, new Vector2(0.6f, 0.12f), new Vector3(0f, 0.31f, 0.46f), Color.white);
            banner = Paint(Color.white, true);
            bannerAt = MaterialUtilities.Quad(race, banner, new Vector3(0f, 2.7f, 7f), Vector2.one);
            Banner(null);

            lineAt = root.Child("Line");
            Show("Box", Quads(new[] { new Vector3(-0.62f, -0.17f, 0.01f), new Vector3(-0.62f, 0.17f, 0.01f), new Vector3(0.62f, 0.17f, 0.01f), new Vector3(0.62f, -0.17f, 0.01f) }, Whole), Paint(new Color32(24, 28, 24, 255)), lineAt);
            line = Label(lineAt, "", 0.62f, new Vector2(1.14f, 0.3f), Vector3.zero, Color.white);
            OnTop(line, 3110);
            lineAt.gameObject.SetActive(false);
        }

        Cockpit Inside(Transform on, Color32 paintOf, Color32 trim)
        {
            Blocks body = new Blocks(palette), rim = new Blocks(palette);
            var made = new Cockpit(on, Eyes, body, rim, paintOf, trim, Seat);
            Show("Body", body, made.Root);
            Show("Rim", rim, made.Wheel);
            told = Label(made.Root, "GRIP THE WHEEL", 0.55f, new Vector2(0.8f, 0.1f), new Vector3(0f, -0.1f, 0.75f), Color.white);
            return made;
        }

        // lying on the ground, its top away along Z, or along X for one drawn sideways
        void Flat(Transform on, string name, Material look, Vector3 middle, Vector2 size, Vector2 often, bool sideways = false)
        {
            Vector3 x = Vector3.right * size.x / 2f, z = Vector3.forward * size.y / 2f;
            Vector2[] uv = sideways ? new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up } : new[] { Vector2.zero, Vector2.up * often.y, often, Vector2.right * often.x };
            Show(name, Quads(new[] { middle - x - z, middle - x + z, middle + x + z, middle + x - z }, uv), look, on);
        }

        void BuildMap()
        {
            map = root.Child("Map");
            var ground = new Blocks(palette);
            ground.Floor(OnGround(new Vector2(-1500f, 11500f)) + Vector3.down * 0.05f, 11500f * Scale, 12500f * Scale, Night);
            foreach ((RectInt[] rects, Color32 color, float high) in new[] { (NightMap.Hidden, Dark, 0f), (NightMap.Roads, RoadGrey, 0.005f) })
                foreach (RectInt r in rects) ground.Floor(OnGround(new Vector2(r.xMin, r.yMax)) + Vector3.up * high, r.width * Scale, r.height * Scale, color);
            Show("Ground", ground, map);

            // the pines, in pieces of the map so the ones behind the player are not drawn
            var pieces = new Dictionary<Vector2Int, Blocks>();
            for (int i = 0; i < NightMap.Pines.GetLength(0); i++)
                for (int n = 0; n < NightMap.Pines[i, 2] * NightMap.Pines[i, 3]; n++)
                {
                    var p = new Vector2(NightMap.Pines[i, 0] + (n % NightMap.Pines[i, 2] + 0.5f) * 202f, NightMap.Pines[i, 1] + (n / NightMap.Pines[i, 2] + 1f) * 291f - 60f);
                    var key = new Vector2Int((int)(p.x / 3000f), (int)(p.y / 2500f));
                    if (!pieces.TryGetValue(key, out Blocks piece)) pieces[key] = piece = new Blocks(palette);
                    Tree(piece, OnGround(p));
                }
            foreach (Blocks piece in pieces.Values) Show("Pines", piece, map);
            Places();

            car = Inside(root, CarPaint, CarTrim);
            foot = map.Child("Foot");
            GameObject solid = foot.gameObject;
            Vector3 middle = OnGround(new Vector2(4500f, 5000f));
            Solid(solid, middle + Vector3.down * 0.5f, new Vector3(12000f * Scale, 1f, 12500f * Scale));
            foreach ((Vector2 a, Vector2 b) in NightMap.Edges(NightMap.Roads.Concat(NightMap.Hidden))) Wall(solid, OnGround(a), OnGround(b), WallHigh);
            foot.gameObject.SetActive(false);

            outside = map.Child("Car");
            var own = new Blocks(palette);
            Parked(own, Vector3.zero, -90f, CarPaint, CarTrim);
            Show("Body", own, outside);
            Solid(outside.gameObject, Vector3.up * 0.7f, new Vector3(4.2f, 1.4f, 2.2f));

            Transform falls = root.Child("Rain");
            Material wetPaint = RainPaint();
            Vector3 half = new Vector3(RainCell / 2f, 0f, RainCell / 2f);
            wet = Drops(Streaks, -half, half + Vector3.up * RainHigh, RainDrop);
            wetCar = Drops(Streaks, -half, half + Vector3.up * RainHigh, RainDrop, CarDry);
            drops = Enumerable.Range(0, 18).Select(_ => Show("Drops", wet, wetPaint, falls).transform).ToArray();
        }

        // thin, along a side; nobody sees it
        static void Wall(GameObject on, Vector3 a, Vector3 b, float high) =>
            Solid(on, (a + b) / 2f + Vector3.up * high / 2f, new Vector3(Mathf.Abs(b.x - a.x) + 0.1f, high, Mathf.Abs(b.z - a.z) + 0.1f));

        static void Tree(Blocks on, Vector3 at)
        {
            on.Box(at + Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.9f), Trunk);
            for (int i = 0; i < 4; i++) on.Box(at + Vector3.up * (1.6f + i * 1.6f), new Vector3(4.6f - i * 1.15f, 1.6f, 4.6f - i * 1.15f), i % 2 == 0 ? Pine : PineLight);
        }

        // nose along Z before it is turned
        static void Parked(Blocks on, Vector3 at, float turned, Color32 paintOf, Color32 roof)
        {
            Quaternion q = Quaternion.Euler(0f, turned, 0f);
            void Part(float x, float y, float z, float wide, float high, float far, Color32 color) => on.Box(at + q * new Vector3(x, y, z), new Vector3(wide, high, far), color, q);
            Part(0f, 0.6f, 0f, 1.95f, 0.6f, 4.2f, paintOf);
            Part(0f, 1.1f, -0.15f, 1.7f, 0.5f, 2.2f, Glass);
            Part(0f, 1.38f, -0.2f, 1.72f, 0.08f, 1.5f, roof);
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                foreach (float z in new[] { -1.3f, 1.3f }) Part(x, 0.32f, z, 0.3f, 0.64f, 0.7f, Trunk);
                Part(x * 0.65f, 0.65f, 2.11f, 0.35f, 0.2f, 0.04f, Lamp);
            }
        }

        // JR's, the house from outside, and what lies in the clearing
        void Places()
        {
            var on = new Blocks(palette);
            void Block(float x, float y, float wide, float far, float low, float high, Color32 color) =>
                on.Box(OnGround(new Vector2(x + wide / 2f, y + far / 2f)) + Vector3.up * (low + high) / 2f, new Vector3(wide * Scale, high - low, far * Scale), color);

            Color32 brick = new Color32(120, 48, 32, 255), brown = new Color32(32, 4, 0, 255);
            Block(4052f, 3600f, 418f, 170f, 0f, 3.2f, brick);
            Block(4030f, 3585f, 462f, 200f, 3.2f, 3.9f, brown);
            Block(4362f, 3768f, 58f, 4f, 0f, 2.3f, brown);
            Color32 lineOf = new Color32(144, 148, 144, 255);
            foreach ((float x, float y) in new[] { (4730f, 3555f), (5180f, 3475f) })
            {
                on.Floor(OnGround(new Vector2(x - 4f, y + 580f)) + Vector3.up * 0.012f, 8f * Scale, 580f * Scale, lineOf);
                for (int i = 0; i < 5; i++) on.Floor(OnGround(new Vector2(x - 200f, y + 145f * i + 4f)) + Vector3.up * 0.012f, 400f * Scale, 8f * Scale, lineOf);
            }
            Color32 blue = new Color32(24, 48, 72, 255), red = new Color32(88, 16, 0, 255), teal = new Color32(0, 76, 76, 255);
            foreach ((float x, float y, float turned, Color32 color) in new[] { (4624f, 3770f, 90f, blue), (4824f, 3910f, -90f, red), (4624f, 4060f, 90f, teal), (4824f, 4060f, -90f, blue), (5064f, 3625f, 90f, blue) })
                Parked(on, OnGround(new Vector2(x, y)), turned, color, new Color32(16, 32, 40, 255));

            Color32 house = new Color32(8, 40, 72, 255), pane = new Color32(128, 136, 128, 255);
            Block(4104f, 8800f, 251f, 187f, 0f, 3.2f, house);
            for (int i = 0; i < 4; i++) Block(4080f + 36f * i, 8780f + 10f * i, 299f - 72f * i, 220f - 20f * i, 3.2f + 0.65f * i, 3.85f + 0.65f * i, Roof);
            Block(4128f, 8985f, 36f, 3f, 1.1f, 2.4f, pane);
            Block(4184f, 8985f, 36f, 3f, 1.1f, 2.4f, pane);
            Block(4243f, 8985f, 43f, 4f, 0.1f, 2.2f, new Color32(32, 64, 120, 255));
            Block(4239f, 8985f, 56f, 20f, 0f, 0.1f, Trunk);
            Show("Places", on, map);

            Sprite jrs = Add(map, OnGround(new Vector2(NightMap.Sign.x + 20f, 3700f)) + Vector3.up * 4f, Scale * 0.8f, "sign0", "sign1");
            jrs.Every = 0.5f;
            Add(map, OnGround(NightMap.GreenMan), 0.019f, "green");
            Add(map, OnGround(NightMap.Grave), 0.014f, "grave");
        }

        void BuildYard()
        {
            yard = root.Child("Yard");
            RectInt all = NightMap.Yard;
            float wide = all.width * YardScale, far = all.height * YardScale;
            var on = new Blocks(palette);
            on.Floor(new Vector3(-20f, -0.02f, -20f), wide + 40f, far + 40f, Night);
            on.Floor(Vector3.zero, wide, far, RoadGrey);
            Vector3 Middle(RectInt r) => InYard(r.center);
            Vector3 Size(RectInt r, float high) => new Vector3(r.width * YardScale, high, r.height * YardScale);
            GameObject solid = yard.gameObject;
            Solid(solid, new Vector3(wide / 2f, -0.5f, far / 2f), new Vector3(wide + 6f, 1f, far + 6f));
            foreach (RectInt r in NightMap.House)
            {
                on.Box(Middle(r) + Vector3.up * HouseHigh / 2f, Size(r, HouseHigh), WallOut);
                Solid(solid, Middle(r) + Vector3.up * HouseHigh / 2f, Size(r, HouseHigh));
            }
            RectInt whole = NightMap.HouseAll;
            on.Box(Middle(whole) + Vector3.up * (HouseHigh + 0.05f), Size(whole, 0.1f), Night);   // the ceiling
            Solid(solid, Middle(whole) + Vector3.up * (HouseHigh + 0.5f), Size(whole, 1f));
            for (int i = 0; i < 4; i++) on.Box(Middle(whole) + Vector3.up * (HouseHigh + 0.35f + 0.5f * i), Size(whole, 0.5f) + new Vector3(0.5f - 2.4f * i, 0f, 0.5f - 2.4f * i), Roof);

            // his wall and his door, on the far side of the back room
            Vector3 door = InYard(NightMap.HisDoor);
            on.Box(new Vector3(Middle(new RectInt(15630, 8000, 1380, 0)).x, HouseHigh / 2f, door.z - 0.01f), new Vector3(1380f * YardScale, HouseHigh, 0.02f), WallIn);
            on.Box(door + new Vector3(0f, 0.85f, -0.05f), new Vector3(1.1f, 1.7f, 0.06f), Wood);
            on.Box(door + new Vector3(0.38f, 0.8f, -0.09f), new Vector3(0.14f, 0.14f, 0.06f), Knob);
            Show("Yard", on, yard);

            foreach (Vector3 side in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
            {
                Vector3 across = new Vector3(Mathf.Abs(side.z), 0f, Mathf.Abs(side.x));
                Vector3 middle = new Vector3(wide / 2f, WallHigh / 2f, far / 2f) + Vector3.Scale(side, new Vector3(wide / 2f + 0.5f, 0f, far / 2f + 0.5f));
                Solid(solid, middle, Vector3.Scale(across, new Vector3(wide + 2f, 0f, far + 2f)) + (Vector3.one - across - Vector3.up) + Vector3.up * WallHigh);
            }
            shut = Solid(solid, Middle(NightMap.FrontDoor) + Vector3.up * HouseHigh / 2f, Size(NightMap.FrontDoor, HouseHigh));
            shut.enabled = false;

            // on the outside: two at the back, one of them broken, two on the west side
            Pane("window", InYard(new Vector2(15800f, 7310f)) + Vector3.forward * 0.02f, Vector3.left);
            Pane("broken", InYard(new Vector2(16410f, 7310f)) + Vector3.forward * 0.02f, Vector3.left);
            foreach (float y in new[] { 8900f, 9500f }) Pane("window", InYard(new Vector2(15100f, y)) + Vector3.left * 0.02f, Vector3.back);
            void Pane(string look, Vector3 middle, Vector3 right)
            {
                Vector3 half = right * 0.95f, low = middle + Vector3.up * 0.8f;
                Show(look, Quads(Upright(low - half, low + half, 1.12f), Whole), Look(look), yard);
            }

            foreach (string look in new[] { "bush", "grass" })
            {
                int[,] from = look == "bush" ? NightMap.Bushes : NightMap.Grass;
                Vector2 size = (look == "bush" ? new Vector2(675f, 347f) : new Vector2(144f, 144f)) * YardScale;
                var corners = new List<Vector3>();
                for (int i = 0; i < from.GetLength(0); i++)
                {
                    int across = look == "bush" ? 1 : from[i, 2], down = look == "bush" ? 1 : from[i, 3];
                    for (int n = 0; n < across * down; n++)
                    {
                        Vector3 p = InYard(new Vector2(from[i, 0], from[i, 1])) + new Vector3((n % across + 0.5f) * size.x, 0f, -(n / across + 1f) * size.y);
                        foreach (Vector3 half in new[] { Vector3.right * size.x / 2f, Vector3.forward * size.x / 2f }) corners.AddRange(Upright(p - half, p + half, size.y));   // across each other
                    }
                }
                Show(look, Quads(corners, Enumerable.Repeat(Whole, corners.Count / 4).SelectMany(q => q).ToArray()), Look(look), yard);
            }
            for (int i = 0; i < NightMap.Bins.GetLength(0); i++) Add(yard, InYard(new Vector2(NightMap.Bins[i, 0] + 100f, NightMap.Bins[i, 1] + 265f)), 0.0045f, "bin");
            foreach ((int[,] marks, string look, float size) in new[] { (NightMap.Steps, "step", 0.3f), (NightMap.Paws, "paw0", 0.6f) })
                for (int i = 0; i < marks.GetLength(0); i++)
                    Flat(yard, look, Look(look == "paw0" ? "paw" + i : look), InYard(new Vector2(marks[i, 0] + 30f, marks[i, 1] + 20f)) + Vector3.up * 0.01f, new Vector2(size, size), Vector2.one);

            Add(yard, InYard(NightMap.Man), YardScale, "man");
            Add(yard, InYard(NightMap.Tv), YardScale, "tv");
            glowLit = Paint(new Color32(96, 96, 104, 255));
            glowDark = Paint(Color.black);
            Vector3 rug = InYard(new Vector2(16660f, 9360f)) + Vector3.up * 0.008f;
            Vector3 x = Vector3.right * 1.6f, z = Vector3.forward * 0.55f;
            glow = Show("Glow", Quads(new[] { rug - x - z, rug - x + z, rug + x + z, rug + x - z }, Whole), glowDark, yard);
            yard.gameObject.SetActive(false);
        }
    }
}
