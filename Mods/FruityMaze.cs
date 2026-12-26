using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's Fruity Maze from the inside: a new maze every time, and enough of its fruit before the clock runs out. The girl
    // who plays it, and who stands behind her, are reflected in the machine's glass. Each of its three rounds is worse for her
    // than the one before, and the last can't be won: it goes on until the time is up.
    public sealed class FruityMaze : Minigame
    {
        const int Size = 12;            // squares a side
        const float Square = 2.4f;
        const float WallHalf = 0.09f;
        const float Height = 1.6f;      // higher ones hide who is behind her, and the clock
        const float Lid = 2f;           // nobody sees it; the walls are solid up to it
        const float Tuck = 0.002f;      // a wall ends this much inside the one across it, or the two faces flicker
        const float HeadStart = 1.2f;   // over the floor

        // FNAF 6's numbers
        public const int Rounds = 3;
        const float FirstTime = 45f;
        const int PointsForTime = 30;   // more than this many
        const float LastSeconds = 10f;  // with a ping each; the horn in the last round, and no more time to win
        const float PullFrom = 1.6f * Square;
        const float EndFor = 3f;
        const float LineFor = 5f;       // each of the last round's
        const float DarkIn = 4.25f;
        const float TornFor = 1f / 6f;
        const int Bleeds = 5;           // drops for a dead dog
        const float DropEvery = 0.15f, DropEveryFast = 0.05f;
        float TimeWon => 6 - round;
        float HelperTime => 45 - 5 * round;
        float BootsTime => 13 - round;
        static readonly int[] Points = { 1, 3, 5 };
        static readonly string[] Music = { "Four Bits to the Left", "FourBitsV2", "FourBitsV3" };
        static readonly string[] LastLines = { "TIME IS UP!", "He's not really dead...", "He is over here.", "Follow me..." };
        static readonly Color[] LastColors = { new Color32(255, 230, 60, 255), new Color32(110, 160, 255, 255), new Color32(255, 230, 60, 255), new Color32(110, 160, 255, 255) };
        static readonly Kind[] Fruit = { Kind.Orange, Kind.Orange, Kind.Orange, Kind.Orange, Kind.Cherry, Kind.Grape };

        const int Needed = 200;
        const int Laid = 2 * Size * Size;
        const float Pull = 7f;          // metres a second
        const float Reach = 0.7f;       // along the floor, from the head
        const float HandReach = 0.35f;
        // FNAF 6 doubles the speed, too much in VR
        const float Boost = 1.2f;       // of a push
        const float BoostMost = 1.35f;  // of the fastest one
        const float BodyClear = 0.35f;  // a wall comes back once the head is this far out of it
        const float HandClear = 0.1f;

        const float SpriteSize = 0.75f;
        const float SpriteUnder = 0.3f;   // of it is below where it is
        const float SpriteAt = 0.55f;     // over the floor
        const float RabbitSize = 1.5f;
        const float RabbitGone = 0.6f;    // closer than this he would cover everything
        const float DropAt = 0.02f;

        // He comes up where the player was, once that is this far off and behind them.
        const float RabbitFrom = 2f * Square;
        const float RabbitBehind = 75f;   // degrees from where they look
        const float RabbitEvery = 5f, RabbitEveryLast = 1f;

        // the glass, by how far it is; all of it stays inside the dark box
        const float GlassAway = 18f;
        static readonly Vector2 GlassSize = new Vector2(2.5f, 1.4f) * GlassAway;
        const float GlassUp = 0.58f * GlassAway;
        const float GlassBulge = 0.3f * GlassAway;
        const int GlassParts = 12;
        const float GlassTurn = 0.6f;   // seconds behind the player's turn
        const float FaceDim = 0.75f;
        const float LitFor = 2f;        // her face, and the words, when time is won

        enum Kind { Orange, Cherry, Grape, Bolt, Magnet, Boots, Rabbit }

        // as on their picture, in rows of eight
        enum Look { Orange, Cherry, Grape, Bolt, Magnet, Boots, Dog, DeadDog, Box, Flower, Rabbit, RabbitUp, Hollow, HollowUp, Drop, DeadDogUp }

        // what each kind is by round
        static readonly Look[][] Looks =
        {
            new[] { Look.Orange, Look.Cherry, Look.Grape, Look.Bolt, Look.Magnet, Look.Boots, Look.Rabbit },
            new[] { Look.Dog, Look.Cherry, Look.Grape, Look.Bolt, Look.Magnet, Look.Boots, Look.Hollow },
            new[] { Look.DeadDog, Look.Box, Look.Flower, Look.Bolt, Look.Magnet, Look.Boots, Look.Hollow },
        };

        // what one turns into for a moment: a piece of something, which may be something else
        static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f), Low = new Rect(0f, 0f, 1f, 0.35f), High = new Rect(0f, 0.35f, 1f, 0.65f),
            Left = new Rect(0f, 0f, 0.5f, 1f), Right = new Rect(0.5f, 0f, 0.5f, 1f);
        static readonly (Look, Rect)[] TornCherry = { (Look.Cherry, Low), (Look.Cherry, High) };
        static readonly (Look, Rect)[] TornDog = { (Look.Grape, Low), (Look.Grape, High), (Look.Flower, Right), (Look.DeadDog, Left), (Look.Orange, Right) };
        static readonly (Look, Rect)[] TornBolt = { (Look.Bolt, Low), (Look.Bolt, High), (Look.Bolt, Left), (Look.Bolt, Right) };

        sealed class Item
        {
            public Kind Kind;
            public Vector3 At;
            public float Away;
            public (Look, Rect) Torn;
            public float TornOver;
        }

        sealed class Wall
        {
            public BoxCollider Box;
            public Bounds Bounds;   // a collider switched off has none
        }

        readonly int round;
        readonly bool last;
        readonly System.Action done;
        readonly Transform reflection;
        readonly MazePlan plan = new MazePlan(Size, new System.Random());
        readonly List<Renderer> level = new List<Renderer>();   // all but the glass
        readonly Material edge, inside, floor, sprites, blood, glass;
        readonly List<Wall> walls = new List<Wall>();   // the ones inside, which the boots go through
        readonly GorillaSurfaceOverride[] grips;
        readonly List<Item> items = new List<Item>();
        readonly Mesh flat;
        readonly Mesh drops;
        readonly Vector3[] dropCorners;
        int dropped;
        readonly Vector3[] corners;
        readonly Vector2[] uvs;
        readonly TextMeshPro clock, count, helpers, banner;

        float left = FirstTime;
        int taken;
        int points;
        float boltOver, magnetOver, bootsOver, bannerOver;
        float turn, turning;
        float ended;   // when it was won or lost; 0 until then
        Item rabbit;
        Vector2Int mark;   // where he comes up next
        float nextRabbit, nextDrop;
        int bleeding;

        public override string Status => "Fruity Maze\nround " + round + ", " + taken + (last ? "" : " of " + Needed);

        // round: from 1; done is called once it is finished, not when the time ran out on one that can be won
        public FruityMaze(Vector3 corner, int round, System.Action done) : base("FruityMaze", "Maze", corner)
        {
            this.round = round;
            this.done = done;
            last = round == Rounds;
            edge = Paint(Color.white);
            inside = Paint(Color.white);
            floor = Paint(Color.white);
            grips = new[] { Build(true), Build(false) };

            List<Vector2Int> free = plan.Squares.ToList();
            foreach (int x in new[] { 0, Size - 1 })
                foreach (int y in new[] { 0, Size - 1 }) Lay(new Vector2Int(x, y), Kind.Bolt, free);
            foreach (Kind helper in new[] { Kind.Magnet, Kind.Magnet, Kind.Boots, Kind.Boots }) Lay(free.Pick(), helper, free);
            Vector2Int start = free.Pick();
            free.Remove(start);
            mark = start;
            Start = Middle(start) + Vector3.up * HeadStart;
            Vector2Int ahead = MazePlan.Ways.First(w => plan.Open(start, w));
            Facing = Quaternion.LookRotation(new Vector3(ahead.x, 0f, ahead.y));
            turn = Facing.eulerAngles.y;
            LayFruit(free);

            corners = new Vector3[(items.Count + 100) * 4];   // the last round is over before there are that many rabbits
            uvs = new Vector2[corners.Length];
            flat = Quads(corners, uvs);
            flat.MarkDynamic();
            flat.bounds = new Bounds(Vector3.one * Size * Square / 2f, Vector3.one * Size * Square * 2f);
            sprites = Paint(Color.white, true);
            sprites.renderQueue++;   // over the glass's words, and the blood
            level.Add(Show("Items", flat, sprites, root));
            dropCorners = new Vector3[last ? items.Count * Bleeds * 4 : 0];
            var dropUvs = new Vector2[dropCorners.Length];
            for (int i = 0; i < dropUvs.Length; i += 4) On(Look.Drop, Whole, dropUvs, i);
            drops = Quads(dropCorners, dropUvs);
            drops.bounds = flat.bounds;
            blood = Paint(Color.white, true);
            level.Add(Show("Blood", drops, blood, root));

            glass = Paint(Color.white * FaceDim);
            glass.renderQueue = 1001;   // on the dark, under everything else
            glass.SetFloat("_ZWrite", 0f);
            reflection = root.Child("Reflection");
            Show("Glass", Glass(), glass, reflection);

            clock = Words(-33f, 31f, 15f);
            count = Words(33f, 31f, 15f);
            helpers = Words(0f, 47f, 11f);
            banner = Words(0f, 41f, 17f);
            banner.color = LastColors[0];
        }

        public override IEnumerator Load()
        {
            music.clip = Voices.Clip("Maze", Music[round - 1]);
            foreach (string sound in new[] { "fruit1", "fruit2", "fruit3", "fruit4", "speed2", "win", last ? "horn" : "ping" }) Voices.Clip("Maze", sound);
            string face = "glass" + round;
            yield return pictures.Load(new[] { "wall", "floor", "items", face });
            pictures.Repeat("wall");
            pictures.Repeat("floor");
            edge.mainTexture = inside.mainTexture = pictures["wall"];
            floor.mainTexture = pictures["floor"];
            sprites.mainTexture = blood.mainTexture = pictures["items"];
            glass.mainTexture = pictures[face];
            LogManager.Info("fruity maze: round " + round + ", " + items.Count + " things in it");
        }

        protected override bool Play(Vector3 head)
        {
            if (ended == 0f) Collect(head);
            else if (last) Darken(Time.time - ended);
            Reflect(head);
            Draw(head);
            return ended > 0f && Time.time >= ended + (last ? LineFor * LastLines.Length : EndFor);
        }

        public override void DevSkip()
        {
            if (last) left = 0f;
            else taken = Needed;
        }

        void Collect(Vector3 head)
        {
            float before = left;
            left = Mathf.Max(0f, left - Time.deltaTime);
            if (last && left <= LastSeconds && before > LastSeconds)
            {
                music.Stop();
                music.clip = Voices.Clip("Maze", "horn");
            }
            else if (!last && left <= LastSeconds && left > 0f && Mathf.CeilToInt(left) < Mathf.CeilToInt(before)) Voices.Play("Maze", "ping");
            Voices.Run(music, true);

            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item item = items[i];
                if (item.Kind == Kind.Rabbit) continue;
                Vector3 to = (head - item.At).Flat();
                if (item.Kind < Kind.Bolt && Time.time < magnetOver && to.magnitude < PullFrom) item.At += Vector3.ClampMagnitude(to, Pull * Time.deltaTime);
                if (!Touching(head, item.At, Reach, HandReach)) continue;
                items.RemoveAt(i);
                Take(item.Kind);
            }

            bool fast = Time.time < boltOver;
            foreach (GorillaSurfaceOverride grip in grips)
            {
                grip.extraVelMultiplier = fast ? Boost : 1f;
                grip.extraVelMaxMultiplier = fast ? BoostMost : 1f;
            }
            Boots(Time.time < bootsOver, head);

            ComeUp(head);
            Bleed(head, fast);
            if (round > 1) Tear(Kind.Cherry, TornCherry, 12f);
            if (last)
            {
                Tear(Kind.Orange, TornDog, 20f);
                Tear(Kind.Bolt, TornBolt, 12f);
            }

            if (!last && taken >= Needed) End("AMAZING!", true);
            else if (left == 0f) End(LastLines[0], last);
            Tell();
        }

        // The rabbit, where the player was a moment ago, and only while they can't see it. In the last round every one stays.
        void ComeUp(Vector3 head)
        {
            if (!TimeUtilities.Due(ref nextRabbit, last ? RabbitEveryLast : RabbitEvery)) return;
            if (!Behind(Middle(mark), head) || rabbit != null && !last && !Behind(rabbit.At, head) || items.Count * 4 >= corners.Length) return;
            if (!last) items.Remove(rabbit);
            rabbit = new Item { Kind = Kind.Rabbit, At = Middle(mark) + Vector3.up * RabbitSize * SpriteUnder };
            items.Add(rabbit);
            Vector3 at = (head - root.position) / Square;
            mark = new Vector2Int(Mathf.Clamp((int)at.x, 0, Size - 1), Mathf.Clamp((int)at.z, 0, Size - 1));
        }

        static bool Behind(Vector3 at, Vector3 head)
        {
            Vector3 to = (at - head).Flat();
            return to.magnitude > RabbitFrom && Vector3.Angle(PlayerUtilities.Head.forward.Flat(), to) > RabbitBehind;
        }

        // what a dead dog leaves behind the player, for good
        void Bleed(Vector3 head, bool fast)
        {
            if (bleeding == 0 || !TimeUtilities.Due(ref nextDrop, fast ? DropEveryFast : DropEvery)) return;
            bleeding--;
            Vector3 at = (head - root.position).Flat() + new Vector3(Random.Range(-0.15f, 0.15f), DropAt, Random.Range(-0.15f, 0.15f));
            Vector3 right = Vector3.right * SpriteSize / 2f, up = Vector3.forward * SpriteSize / 2f;
            foreach (Vector3 corner in new[] { at - right - up, at - right + up, at + right + up, at + right - up }) dropCorners[dropped++] = corner;
            drops.SetVertices(dropCorners);
        }

        // one of a kind at a time, that often a second
        void Tear(Kind kind, (Look, Rect)[] pieces, float often)
        {
            if (Random.value >= often * Time.deltaTime) return;
            int from = Random.Range(0, items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[(from + i) % items.Count];
                if (item.Kind != kind) continue;
                item.Torn = pieces.Pick();
                item.TornOver = Time.time + TornFor;
                return;
            }
        }

        void Take(Kind kind)
        {
            if (kind >= Kind.Bolt)
            {
                Voices.Play("Maze", "speed2");
                LogManager.Info("fruity maze: " + kind + " taken");
                if (kind == Kind.Bolt) boltOver = Time.time + HelperTime;
                else if (kind == Kind.Magnet) magnetOver = Time.time + HelperTime;
                else bootsOver = Time.time + BootsTime;
                return;
            }
            Voices.Play("Maze", "fruit" + ((int)kind + 1));
            taken++;
            points += Points[(int)kind];
            if (last && kind == Kind.Orange) bleeding = Bleeds;
            if (points <= PointsForTime || last && left <= LastSeconds) return;
            points = 0;
            left += TimeWon;
            Voices.Play("Maze", "fruit4");
            Say("TIME EXTENDED", LitFor);
        }

        void Say(string words, float seconds)
        {
            banner.text = words;
            bannerOver = Time.time + seconds;
        }

        void End(string words, bool finished)
        {
            ended = Time.time;
            music.Stop();
            Voices.Play("Maze", "win");
            Say(words, EndFor);
            LogManager.Info("fruity maze: " + words + " " + Status + ", " + left.ToString("F1") + " s left");
            if (finished) done();
        }

        // The last round's end: everything goes black but the two in the glass.
        void Darken(float since)
        {
            Color light = Color.white * Mathf.Clamp01(1f - since / DarkIn);
            edge.color = inside.color = floor.color = sprites.color = blood.color = light;
            clock.alpha = count.alpha = helpers.alpha = light.a;
            if (light.a == 0f) foreach (Renderer part in level) part.enabled = false;   // black walls would still hide the two
            int line = Mathf.Min((int)(since / LineFor), LastLines.Length - 1);
            Say(LastLines[line], LineFor);
            banner.color = LastColors[line];
        }

        // Through the walls inside, dim meanwhile. After, each is solid again once the player is out of it.
        void Boots(bool on, Vector3 head)
        {
            inside.color = Color.white * (on ? 0.25f : 1f);
            foreach (Wall wall in walls)
            {
                if (on) wall.Box.enabled = false;
                else if (!wall.Box.enabled) wall.Box.enabled = Clear(wall, head, BodyClear) && Clear(wall, leftHand, HandClear) && Clear(wall, rightHand, HandClear);
            }
        }

        static bool Clear(Wall wall, Vector3 of, float by) => wall.Bounds.SqrDistance(of) > by * by;

        // The glass goes with the head and turns after it.
        void Reflect(Vector3 head)
        {
            turn = Mathf.SmoothDampAngle(turn, PlayerUtilities.Head.eulerAngles.y, ref turning, GlassTurn);
            reflection.SetPositionAndRotation(head, Quaternion.AngleAxis(turn, Vector3.up));
            glass.color = Color.white * (last && ended > 0f ? Random.Range(0.9f, 1f) : Mathf.Lerp(FaceDim, 1f, bannerOver - Time.time));
            banner.gameObject.SetActive(Time.time < bannerOver);
        }

        void Tell()
        {
            clock.Show("TIME\n" + Mathf.CeilToInt(left));
            clock.color = left <= LastSeconds ? new Color32(255, 70, 50, 255) : new Color32(255, 255, 255, 255);
            count.Show("FRUIT\n" + taken + (last ? "" : "/" + Needed));
            helpers.Show((For("SPEED", boltOver) + For("MAGNET", magnetOver) + For("WALLS", bootsOver)).Trim());
        }

        static string For(string helper, float over) => over > Time.time ? helper + " " + Mathf.CeilToInt(over - Time.time) + "   " : "";

        // Every item flat and turned to the head, the furthest first, since each covers those behind it.
        void Draw(Vector3 head)
        {
            foreach (Item item in items) item.Away = (item.At - head).sqrMagnitude;
            // one by one into place: they hardly change order between two frames, so this is far quicker than a whole sort
            for (int i = 1; i < items.Count; i++)
            {
                Item item = items[i];
                int at = i;
                for (; at > 0 && items[at - 1].Away < item.Away; at--) items[at] = items[at - 1];
                if (at < i) items[at] = item;
            }
            System.Array.Clear(corners, 0, corners.Length);   // the ones taken shrink to a point
            float now = Time.time;
            bool second = now % 1f < 0.5f;   // of the two pictures some have
            Vector3 corner = root.position;
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[i];
                (Look look, Rect part) = now < item.TornOver ? item.Torn : (Looks[round - 1][(int)item.Kind], Whole);
                if (second)
                {
                    if (look == Look.DeadDog) look = Look.DeadDogUp;
                    else if (look == Look.Rabbit || look == Look.Hollow && !last) look++;
                }
                bool him = item.Kind == Kind.Rabbit;
                Vector3 at = item.At;
                float x = at.x - head.x, y = him ? 0f : at.y - head.y, z = at.z - head.z;
                float along = Mathf.Max(Mathf.Sqrt(x * x + z * z), 0.001f);
                if (him && along < RabbitGone) continue;
                // one side of it to the right, the other up, both across the way to the head. In plain numbers: with vectors
                // this is most of what the maze costs
                float size = him ? RabbitSize : SpriteSize;
                float rightX = z / along * size, rightZ = -x / along * size;
                float away = Mathf.Sqrt(along * along + y * y);
                float upX = y * rightZ / away, upY = (z * rightX - x * rightZ) / away, upZ = -y * rightX / away;
                for (int c = 0; c < 4; c++)
                {
                    float over = (c < 2 ? part.xMin : part.xMax) - 0.5f, above = (c == 0 || c == 3 ? part.yMin : part.yMax) - SpriteUnder;
                    corners[i * 4 + c] = new Vector3(at.x - corner.x + rightX * over + upX * above, at.y - corner.y + upY * above,
                        at.z - corner.z + rightZ * over + upZ * above);
                }
                On(look, part, uvs, i * 4);
            }
            flat.SetVertices(corners);
            flat.SetUVs(0, uvs);
        }

        // where a part of a look is on their picture
        static void On(Look look, Rect part, Vector2[] to, int at)
        {
            float u = (int)look % 8, v = (int)look / 8;
            to[at] = new Vector2((u + part.xMin) / 8f, (v + part.yMin) / 2f);
            to[at + 1] = new Vector2((u + part.xMin) / 8f, (v + part.yMax) / 2f);
            to[at + 2] = new Vector2((u + part.xMax) / 8f, (v + part.yMax) / 2f);
            to[at + 3] = new Vector2((u + part.xMax) / 8f, (v + part.yMin) / 2f);
        }

        Vector3 Middle(Vector2Int square) => root.position + new Vector3(square.x + 0.5f, 0f, square.y + 0.5f) * Square;

        void Lay(Vector2Int square, Kind kind, List<Vector2Int> free)
        {
            free.Remove(square);
            Add(Middle(square), kind);
        }

        void Add(Vector3 at, Kind kind) => items.Add(new Item { Kind = kind, At = at + Vector3.up * SpriteAt });

        // Along the ways: one in each free square, the rest in the openings between two.
        void LayFruit(List<Vector2Int> free)
        {
            IEnumerable<Vector3> openings = plan.Squares.SelectMany(s => new[] { Vector2Int.right, Vector2Int.up }.Where(w => plan.Open(s, w))
                .Select(w => Middle(s) + new Vector3(w.x, 0f, w.y) * Square / 2f));
            foreach (Vector3 at in free.Select(Middle).Concat(openings.OrderBy(_ => Random.value)).Take(Laid)) Add(at, Fruit.Pick());
        }

        // The walls all round, with the floor and the lid; or the ones inside. Each on one object, so one grip has them all.
        GorillaSurfaceOverride Build(bool round)
        {
            float all = Size * Square;
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            GameObject on = root.Child(round ? "Edge" : "Inside").gameObject;
            foreach ((Vector2Int from, Vector2Int to, bool isEdge) in plan.Walls())
            {
                if (isEdge != round) continue;
                Vector3 a = new Vector3(from.x, 0f, from.y) * Square, b = new Vector3(to.x, 0f, to.y) * Square;
                Vector3 along = (b - a).normalized, side = Vector3.Cross(along, Vector3.up) * WallHalf;
                a -= along * (WallHalf - Tuck);
                b += along * (WallHalf - Tuck);
                Side(at, uv, a - side, b - side);
                Side(at, uv, b - side, b + side);
                Side(at, uv, b + side, a + side);
                Side(at, uv, a + side, a - side);
                Vector3 size = b - a + side * 2f;
                BoxCollider box = Solid(on, (a + b) / 2f + Vector3.up * Lid / 2f, new Vector3(Mathf.Abs(size.x), Lid, Mathf.Abs(size.z)));
                if (!round) walls.Add(new Wall { Box = box, Bounds = new Bounds(root.position + box.center, box.size) });
            }
            level.Add(Show("Walls", Quads(at, uv), round ? edge : inside, on.transform));
            if (round)
            {
                level.Add(Ground(on.transform, all, all, floor, 1f / Square));
                Solid(on, new Vector3(all / 2f, Lid + 0.5f, all / 2f), new Vector3(all + 2f, 1f, all + 2f));
            }
            return on.AddComponent<GorillaSurfaceOverride>();
        }

        // one side of a wall, seen from its right when going from a to b
        static void Side(List<Vector3> at, List<Vector2> uv, Vector3 a, Vector3 b)
        {
            at.AddRange(Upright(a, b, Height));
            // by where it is, so the bricks go on round the corners
            float from = (a.x + a.z) / Square, to = (b.x + b.z) / Square;
            uv.AddRange(new[] { new Vector2(from, 0f), new Vector2(from, 1f), new Vector2(to, 1f), new Vector2(to, 0f) });
        }

        // the front of an old screen, its middle furthest from the player
        Mesh Glass()
        {
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int y = 0; y < GlassParts; y++)
                for (int x = 0; x < GlassParts; x++)
                    foreach ((int right, int up) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) })
                    {
                        Vector2 of = new Vector2(x + right, y + up) / GlassParts, off = of - Vector2.one / 2f;
                        at.Add(new Vector3(off.x * GlassSize.x, GlassUp + off.y * GlassSize.y, GlassAway + GlassBulge * (1f - 2f * off.sqrMagnitude)));
                        uv.Add(of);
                    }
            return Quads(at, uv);
        }

        // on the glass, by degrees to the right and up
        TextMeshPro Words(float right, float up, float size)
        {
            Vector3 at = Quaternion.Euler(-up, right, 0f) * Vector3.forward * GlassAway;
            TextMeshPro words = Label(reflection, "", size, new Vector2(30f, 6f), at, Color.white);
            words.transform.localRotation = Quaternion.LookRotation(at);
            return words;
        }
    }
}
