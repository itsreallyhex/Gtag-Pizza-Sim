using System.Collections.Generic;
using System.Linq;
using GorillaLocomotion;
using UnityEngine;

namespace GtagPizzaSim
{
    // What stands in the pizzeria and where. In blueprint mode the player points at a table or an attraction and turns it with
    // the left stick, or holds the trigger to take it along, the stick up or down for further or closer; a frame round it is
    // red where it won't fit. As in FNAF 6, stages stay at the back wall and animatronics only stand on their places: point at one and pick who. The rest
    // wait, out of the room. Whatever the player never placed finds a place by itself.
    public sealed class Floorplan
    {
        const float TurnSpeed = 120f;     // degrees a second with the stick all the way
        const float PushSpeed = 3f;       // metres a second, the same
        const float StickRest = 0.25f;    // how far the stick moves before it counts
        const float Straight = 4f;        // degrees: let go this close to a quarter turn and it is one
        const float Nearest = 0.6f;       // metres from the hand
        const float Search = 0.2f;        // metres between the places tried
        static readonly Vector2 Day1Half = new Vector2(4.03f, 3.2f);
        const float StageGap = 0.05f;
        // how far from a stage's middle its places are, of half its width; FNAF 6 fills the inner two first
        static readonly Dictionary<int, float[]> PlacesAt = new Dictionary<int, float[]> { [1] = new[] { 0f }, [2] = new[] { -0.36f, 0.36f }, [4] = new[] { -0.27f, 0.27f, -0.78f, 0.78f } };
        const int NamedWaiting = 5;       // how many the sheet has lines for
        const float MarkFront = 0.35f;    // of a place's middle: in front of who stands there
        static readonly Vector2 MarkSize = new Vector2(0.95f, 1.7f);
        static readonly Color MarkLit = new Color32(225, 242, 255, 255);
        const float PlayerHalf = 0.25f;
        const float FrameWidth = 0.025f;
        const float FrameOver = 0.02f;    // over the floor's logs
        static readonly Vector2 EntranceHalf = new Vector2(0.5f, 0.75f);   // round the spawn, back to the door
        static readonly Color Free = new Color32(90, 170, 255, 255);
        static readonly Color Taken = new Color32(255, 45, 30, 255);

        // One thing on the floor. Its box is about its root at no turn, in metres, without its shadow.
        sealed class Piece
        {
            public string Id;
            public Good Good;   // null for a table
            public Transform Root;
            public Quaternion Upright;
            public Vector3 Home;
            public Bounds Box;
            public Bounds Deck;   // a stage's: what is stood on, without its steps and speakers
            public GameObject Frame;   // none for a stage or an act: they are not moved
            public Collider[] Colliders;
            public Sway Sway;
            public float Yaw;

            public int Weight => Good != null ? Good.Weight : 0;
            public bool Act => Weight > 0;
            public bool Moves => !Act && Holds == 0;
            public int Holds => Good != null ? Good.Holds : 0;
            public bool Shown { get => Root.gameObject.activeSelf; set => Root.gameObject.SetActive(value); }
            public Vector3 At => Root.position;
            public Quaternion Turn => Quaternion.AngleAxis(Yaw, Vector3.up);
            public Footprint Print => new Footprint(At + Turn * Box.center, new Vector2(Box.extents.x, Box.extents.z), Yaw);

            public void Put(Vector3 at, float yaw)
            {
                Yaw = Mathf.Repeat(yaw, 360f);
                Root.SetPositionAndRotation(at, Turn * Upright);
            }
        }

        // Where one animatronic stands on a stage.
        sealed class Spot
        {
            public string Name;   // in the save: its stage's From and which place
            public Piece Stage;
            public float Side;    // metres from the stage's middle
            public Piece Act;     // null when empty
            public Transform Mark;
            public GameObject Plus;
            public Material Look;

            public Vector3 At => Stage.At + new Vector3(Side, Stage.Deck.max.y, 0f);
        }

        // a turned rectangle on the floor
        struct Footprint
        {
            readonly Vector2 centre, half, right, ahead;

            public Footprint(Vector3 centre, Vector2 half, float yaw)
            {
                Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
                Vector3 r = turn * Vector3.right, a = turn * Vector3.forward;
                this.centre = new Vector2(centre.x, centre.z);
                this.half = half;
                right = new Vector2(r.x, r.z);
                ahead = new Vector2(a.x, a.z);
            }

            // half its length along a direction
            public float Along(Vector2 way) => half.x * Mathf.Abs(Vector2.Dot(right, way)) + half.y * Mathf.Abs(Vector2.Dot(ahead, way));

            public bool Hits(Footprint o)
            {
                Vector2 apart = o.centre - centre;
                foreach (Vector2 way in new[] { right, ahead, o.right, o.ahead })
                    if (Mathf.Abs(Vector2.Dot(apart, way)) > Along(way) + o.Along(way) - 0.001f) return false;
                return true;
            }

            // how far to move it so it is between the walls
            public Vector3 Into(Bounds room)
            {
                float x = Along(Vector2.right), z = Along(Vector2.up);
                return new Vector3(Mathf.Clamp(centre.x, room.min.x + x, room.max.x - x) - centre.x, 0f, Mathf.Clamp(centre.y, room.min.z + z, room.max.z - z) - centre.y);
            }
        }

        readonly Progress saved;
        readonly Transform room;
        readonly Bounds walls;
        readonly float floor;
        readonly float reach;   // the ray's: corner to corner
        readonly Footprint entrance;
        readonly Transform spawn;
        readonly Vector3 door;   // from the back wall to it
        readonly Material line = MaterialUtilities.Unlit(Free);
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Spot> spots = new List<Spot>();

        Piece aimed;       // under the ray, or held
        Spot aimedSpot;
        Spot picking;      // the place the player is choosing someone for
        bool arranged;     // once; the player is not in the room before
        bool holding;
        Vector3 from;      // where it was picked up
        float fromYaw;
        Vector3 at;        // where it is held; the walls may keep it from there
        bool dragging, turning;
        float far;         // from the hand, along the floor
        float side;        // degrees from where the hand points to it
        Vector3 ahead;     // where the hand points, along the floor

        // tables: in the room already; the goods' models: in it too, all shown
        public Floorplan(Place place, Progress saved)
        {
            this.saved = saved;
            room = place.PlayerSpawn.root;
            floor = place.Floor;
            walls = place.Find<Collider>("Barrier_Floor").bounds;
            reach = walls.size.Flat().magnitude;
            spawn = place.PlayerSpawn;
            door = place.TowardDoor;
            entrance = new Footprint(spawn.position + door * EntranceHalf.y / 2f, EntranceHalf, 0f);
            for (int i = 1; place.Find("Table_" + i) != null; i++) Add(place.Find("Table_" + i), null);
            foreach (Good g in Good.All.Where(g => g.Stands))
            {
                // Without a spot of its own in a bigger room, a thing goes as far from the back wall as in day 1's.
                Transform thing = place.Find(g.Id), first = place.Find("Spot_" + g.Id);
                if (thing == null)
                {
                    LogManager.Error("no model for " + g.Id);
                    continue;
                }
                if (first != null) thing.position = first.position;
                else thing.position += Vector3.right * ((thing.position.x - room.position.x) * (walls.extents.x / Day1Half.x - 1f)) - door * (walls.extents.z - Day1Half.y);
                Add(thing, g);
            }
        }

        public IEnumerable<Transform> Tables => pieces.Where(p => p.Good == null).Select(p => p.Root);

        // what the ray is on or holds, or who stands on the chosen place, by its name; null for nothing
        public string Aimed => aimed?.Id ?? (aimedSpot ?? picking)?.Act?.Id;

        // Who can go on the chosen place, null at the end to leave it empty; null when none is chosen.
        public List<Good> Choices { get; private set; }

        public bool Holding => holding;

        // "1 of 2 on the stage", a line for each stage, then who waits; null with none of either
        public string Standing { get; private set; }

        // Everything owned, where the save says; what it does not know finds its own place.
        public void Arrange()
        {
            foreach (Piece p in pieces) p.Shown = p.Good == null || !p.Act && saved.Owned.Contains(p.Id) && !saved.Replaced(p.Good);
            SetStages();
            if (saved.OnStage == null) Fill(spots);
            // All in place first, or one the save has where another first stood is pushed off it. The new ones make way.
            List<Piece> loose = Loose.OrderBy(p => saved.Layout.ContainsKey(p.Id)).ToList();
            foreach (Piece p in loose)
            {
                bool known = saved.Layout.TryGetValue(p.Id, out Vector3 at);
                Move(p, known ? new Vector3(room.position.x + at.x, floor, room.position.z + at.y) : p.Home, known ? at.z : 0f);
            }
            foreach (Piece p in loose) if (p.Good != null || OnStages(p)) Settle(p);
            arranged = true;
            Save();
        }

        public void PutBack()
        {
            Drop(false);
            Pick(null);
            saved.SetLayout(new Dictionary<string, Vector3>(), null);
            Arrange();
        }

        public void Bought(Good good)
        {
            Piece p = pieces.Find(q => q.Id == good.Id);
            if (p == null) return;
            if (p.Act) Fill(spots, p);
            else if (p.Holds > 0)
            {
                p.Shown = true;
                foreach (Piece old in pieces.Where(q => q.Shown && q.Good != null && saved.Replaced(q.Good))) old.Shown = false;
                SetStages();
                Fill(spots.Where(s => s.Stage == p));
                foreach (Piece q in Loose.Where(OnStages).ToList()) Settle(q);
            }
            else
            {
                p.Shown = true;
                Move(p, p.Home, 0f);
                Settle(p);
            }
            Save();
        }

        // Puts someone on the chosen place, or nobody with null; who stood there waits.
        public void Stand(Good good)
        {
            if (picking == null) return;
            Put(picking, good == null ? null : pieces.Find(p => p.Id == good.Id));
            Voices.PlayAt("Sfx", good != null ? "poof02" : "poof08", picking.At);
            LogManager.Info("place " + picking.Name + ": " + (good != null ? good.Id : "empty"));
            Pick(null);
            Save();
        }

        // Once a frame in blueprint mode, unless the ray is the sheet's. True when something was put in a new place.
        public bool Tick(Pointer pointer, bool clicked, ControllerInputPoller poller)
        {
            Ray ray = Pointer.Ray;
            Vector2 stick = poller.leftControllerPrimary2DAxis;
            bool drag = Pointer.Held(poller);
            float push = drag && Mathf.Abs(stick.y) > Mathf.Abs(stick.x) ? Lean(stick.y) : 0f;
            float turn = push == 0f ? Lean(stick.x) : 0f;
            if (!holding)
            {
                Aim(ray, out float distance);
                bool on = aimed != null || aimedSpot != null;
                pointer.Point(on ? distance : reach, on);
                if (clicked && (aimedSpot != null || picking != null)) Pick(aimedSpot);
                if (aimed == null || !clicked && turn == 0f) return false;
                Lift();
            }

            if (drag) Drag(ray, push);
            dragging = drag;
            float yaw = aimed.Yaw + turn * TurnSpeed * Time.deltaTime;
            float quarter = Mathf.Round(yaw / 90f) * 90f;
            if (turning && turn == 0f && Mathf.Abs(yaw - quarter) < Straight) yaw = quarter;
            turning = turn != 0f;
            Move(aimed, at, yaw);
            pointer.Point(Mathf.Min(Vector3.Distance(ray.origin, aimed.At), reach), false);
            bool fits = Fits(aimed);
            line.color = fits ? Free : Taken;
            return !drag && !turning && Drop(fits);
        }

        static float Lean(float stick) => Mathf.Sign(stick) * Mathf.InverseLerp(StickRest, 1f, Mathf.Abs(stick));

        // It goes round the player with the hand, always as far away as it was: a ray to the floor runs off, or never lands.
        void Drag(Ray ray, float push)
        {
            Vector3 flat = ray.direction.Flat();
            if (flat.magnitude > 0.1f || !dragging) ahead = flat.normalized;   // straight up or down points nowhere
            Vector3 away = (aimed.At - ray.origin).Flat();
            if (!dragging)
            {
                far = away.magnitude;
                side = Vector3.SignedAngle(ahead, away, Vector3.up);
            }
            // from where it really is, or at a wall the stick would do nothing for a while
            if (push != 0f) far = Mathf.Max(Mathf.Min(far, away.magnitude) + push * PushSpeed * Time.deltaTime, Mathf.Min(far, Nearest));
            at = ray.origin + Quaternion.AngleAxis(side, Vector3.up) * ahead * far;
        }

        public void Animate()
        {
            foreach (Piece p in pieces) if (p.Shown) p.Sway?.Tick();
        }

        // the ray is elsewhere: nothing aimed at, and what was held is back where it was
        public void Rest()
        {
            Drop(false);
            Show(null, null);
        }

        // The stages' places, in blueprint mode only: an empty one always, a taken one while it is aimed at or chosen.
        public void ShowPlaces(bool on)
        {
            if (!on) Pick(null);
            foreach (Spot s in Places)
            {
                bool lit = s == aimedSpot || s == picking;
                s.Mark.gameObject.SetActive(on && (lit || s.Act == null));
                s.Plus.SetActive(s.Act == null);
                s.Look.color = lit ? MarkLit : Free;
            }
        }

        public void Dispose()
        {
            MaterialUtilities.Destroy(line);
            foreach (Spot s in spots) MaterialUtilities.Destroy(s.Look);
        }

        void Add(Transform root, Good good)
        {
            var p = new Piece { Id = root.name, Good = good, Root = root, Upright = root.rotation, Home = root.position };
            Renderer[] parts = root.GetComponentsInChildren<Renderer>().Where(r => !r.name.EndsWith("_Shade")).ToArray();
            Bounds box = parts[0].bounds;
            foreach (Renderer r in parts) box.Encapsulate(r.bounds);
            box.center -= root.position;
            p.Box = p.Deck = box;
            Renderer deck = parts.FirstOrDefault(r => r.name.EndsWith("_boards"));
            if (deck != null) p.Deck = new Bounds(deck.bounds.center - root.position, deck.bounds.size);
            p.Sway = Sway.Of(p.Id, root);
            if (p.Sway != null) Box(p);
            p.Colliders = root.GetComponentsInChildren<Collider>();
            pieces.Add(p);
            for (int i = 0; i < p.Holds; i++) AddSpot(p, i);
            if (!p.Moves) return;

            Transform frame = root.ChildInMetres("Frame", root.position + new Vector3(box.center.x, FrameOver, box.center.z), Quaternion.LookRotation(Vector3.down, Vector3.forward));
            MaterialUtilities.Frame(frame, line, Vector3.zero, new Vector2(box.size.x, box.size.z) + Vector2.one * FrameWidth * 2f, FrameWidth);
            frame.gameObject.SetActive(false);
            p.Frame = frame.gameObject;
        }

        void AddSpot(Piece stage, int number)
        {
            var s = new Spot { Name = stage.Good.From + "." + number, Stage = stage, Look = MaterialUtilities.Unlit(Free) };
            s.Side = stage.Deck.extents.x * PlacesAt[stage.Holds][number];
            s.Mark = stage.Root.ChildInMetres("Mark", s.At + door * MarkFront + Vector3.up * MarkSize.y / 2f, Quaternion.LookRotation(-door));
            MaterialUtilities.Frame(s.Mark, s.Look, Vector3.zero, MarkSize, FrameWidth);
            s.Plus = TextUtilities.Label(s.Mark, "+", 5f, MarkSize, Vector3.zero, color: Free).gameObject;
            s.Mark.gameObject.SetActive(false);
            spots.Add(s);
        }

        // One still box to bump into, in place of a mesh that would shove the player as it sways.
        static void Box(Piece p)
        {
            Collider mesh = p.Root.GetComponentInChildren<MeshCollider>();
            Transform body = p.Root.ChildInMetres("Body", p.At, Quaternion.identity);
            body.gameObject.layer = mesh.gameObject.layer;
            var box = body.gameObject.AddComponent<BoxCollider>();
            box.center = p.Box.center;
            box.size = p.Box.size;
            Object.DestroyImmediate(mesh);
        }

        // the nearest thing or place under the ray
        void Aim(Ray ray, out float distance)
        {
            Piece found = null;
            Spot place = null;
            distance = reach;
            foreach (Piece p in Loose)
            {
                if (!Under(p, ray, distance, out float d)) continue;
                found = p;
                distance = d;
            }
            foreach (Spot s in Places)
            {
                var box = new Bounds(s.At + Vector3.up * MarkSize.y / 2f, new Vector3(MarkSize.x, MarkSize.y, MarkFront * 2f));
                if (!box.IntersectRay(ray, out float d) || d < 0f || d >= distance) continue;
                found = null;
                place = s;
                distance = d;
            }
            line.color = Free;
            Show(found, place);
        }

        // A table by its real shape: a gorilla looks under it at what is behind. The rest by its box, which is easier to hit.
        static bool Under(Piece p, Ray ray, float within, out float distance)
        {
            distance = 0f;
            if (p.Good == null)
            {
                distance = within;
                foreach (Collider part in p.Colliders)
                    if (part.Raycast(ray, out RaycastHit at, distance)) distance = at.distance;
                return distance < within;
            }
            Quaternion back = Quaternion.Inverse(p.Turn);
            return p.Box.IntersectRay(new Ray(back * (ray.origin - p.At), back * ray.direction), out distance) && distance >= 0f && distance < within;
        }

        void Show(Piece p, Spot place)
        {
            aimedSpot = place;
            if (p == aimed) return;
            if (aimed != null) aimed.Frame.SetActive(false);
            aimed = p;
            if (aimed != null) aimed.Frame.SetActive(true);
        }

        void Lift()
        {
            holding = true;
            dragging = turning = false;
            at = from = aimed.At;
            fromYaw = aimed.Yaw;
            Solid(false);
            ControllerUtilities.Click();
        }

        // true if it stays
        bool Drop(bool stays)
        {
            if (!holding) return false;
            holding = false;
            if (!stays) Move(aimed, from, fromYaw);
            Solid(true);
            bool moved = stays && (aimed.At != from || aimed.Yaw != fromYaw);
            Voices.PlayAt("Sfx", stays ? "poof02" : "poof08", aimed.At);
            LogManager.Info(aimed.Id + (moved ? " moved to " : stays ? " left at " : " does not fit there, back to ") + (aimed.At - room.position).ToString("F2") + ", turned " + aimed.Yaw.ToString("F0"));
            if (moved) Save();
            return moved;
        }

        // held things never push the player
        void Solid(bool on)
        {
            foreach (Collider c in aimed.Colliders) c.enabled = on;
        }

        // Moves it, between the walls.
        void Move(Piece p, Vector3 at, float yaw)
        {
            p.Put(new Vector3(at.x, floor, at.z), yaw);
            p.Put(p.At + p.Print.Into(walls), yaw);
        }

        bool Fits(Piece p)
        {
            Footprint mine = p.Print;
            return !mine.Hits(Player) && !mine.Hits(entrance) && !pieces.Exists(o => o != p && o.Shown && !o.Act && mine.Hits(o.Print));
        }

        static Footprint Player => new Footprint(PlayerUtilities.Head.position, Vector2.one * PlayerHalf, 0f);

        // The nearest place to where it is that fits, sideways only facing the room's middle; if there is none it stays.
        void Settle(Piece p)
        {
            Vector3 home = p.At;
            float yaw = p.Yaw;
            if (Fits(p)) return;
            var places = new List<Vector3>();
            for (float x = walls.min.x; x < walls.max.x; x += Search)
                for (float z = walls.min.z; z < walls.max.z; z += Search) places.Add(new Vector3(x, floor, z));
            foreach (Vector3 place in places.OrderBy(q => (q - home).Flat().sqrMagnitude))
                foreach (float turned in new[] { yaw, yaw + (place.x > room.position.x ? -90f : 90f) })
                {
                    Move(p, place, turned);
                    if (Fits(p)) return;
                }
            LogManager.Info("no free place for " + p.Id);
            Move(p, home, yaw);
        }

        IEnumerable<Piece> Stages => pieces.Where(p => p.Holds > 0 && p.Shown);

        IEnumerable<Spot> Places => spots.Where(s => s.Stage.Shown);

        // what the player can move
        IEnumerable<Piece> Loose => pieces.Where(p => p.Shown && p.Moves);

        bool OnStages(Piece p) => Stages.Any(s => s.Print.Hits(p.Print));

        // The stages side by side at the middle of the back wall, the concert stage between the others, with who the save says on them.
        void SetStages()
        {
            List<Piece> row = Stages.OrderByDescending(s => s.Good.Carries).ThenBy(s => s.Holds).ToList();
            float right = (row.Sum(s => s.Box.size.x) + StageGap * (row.Count - 1)) / 2f;
            foreach (Piece s in row)
            {
                Move(s, new Vector3(room.position.x + right - s.Box.max.x, floor, s.Home.z), 0f);
                right -= s.Box.size.x + StageGap;
                StepAside(s.Print);
            }
            foreach (Piece p in pieces.Where(p => p.Act)) p.Shown = false;
            foreach (Spot s in spots)
            {
                s.Act = null;
                if (!s.Stage.Shown || saved.OnStage == null || !saved.OnStage.TryGetValue(s.Name, out string who) || !saved.Owned.Contains(who)) continue;
                Piece act = pieces.Find(p => p.Id == who);
                if (act != null && act.Act && !act.Shown && act.Weight <= s.Stage.Good.Carries) Put(s, act);
            }
        }

        // By itself one only goes on a stage meant for its weight, so Bucket Bob never takes Mr. Hippo's place. only: nobody else
        void Fill(IEnumerable<Spot> places, Piece only = null)
        {
            foreach (Spot s in places.Where(s => s.Stage.Shown && s.Act == null))
            {
                Piece next = Waiting.OrderByDescending(p => p.Weight).FirstOrDefault(p => p.Weight >= s.Stage.Good.From && p.Weight <= s.Stage.Good.Carries && (only == null || p == only));
                if (next != null) Put(s, next);
            }
        }

        IEnumerable<Piece> Waiting => pieces.Where(p => p.Act && !p.Shown && saved.Owned.Contains(p.Id));

        void Put(Spot s, Piece act)
        {
            if (s.Act != null) s.Act.Shown = false;
            s.Act = act;
            if (act == null) return;
            act.Shown = true;
            act.Put(s.At, 0f);
            StepAside(act.Print);
        }

        // Something is about to stand where the player does: back to the door.
        void StepAside(Footprint thing)
        {
            if (arranged && thing.Hits(Player)) TeleportUtilities.PutHead(spawn.position, GTPlayer.Instance.transform.rotation);
        }

        // null: done choosing
        void Pick(Spot s)
        {
            if (s != null) Voices.Play("Sfx", "reg5");
            picking = s;
            Choices = s == null ? null : Waiting.Where(p => p.Weight <= s.Stage.Good.Carries).Select(p => p.Good).ToList();
            if (s?.Act != null) Choices.Add(null);
        }

        void Save()
        {
            saved.SetLayout(Loose.ToDictionary(p => p.Id, p => new Vector3(p.At.x - room.position.x, p.At.z - room.position.z, p.Yaw)),
                Places.Where(s => s.Act != null).ToDictionary(s => s.Name, s => s.Act.Id));
            List<string> lines = Stages.Select(s => spots.Count(p => p.Stage == s && p.Act != null) + " of " + s.Holds + " on " + s.Good.Name).ToList();
            List<string> waiting = Waiting.Select(p => p.Good.Name).ToList();
            if (waiting.Count > 0) lines.Add("Waiting for a stage: " + string.Join(", ", waiting.Take(NamedWaiting)) + (waiting.Count > NamedWaiting ? " and " + (waiting.Count - NamedWaiting) + " more" : ""));
            Standing = lines.Count > 0 ? string.Join("\n", lines) : null;
        }
    }
}
