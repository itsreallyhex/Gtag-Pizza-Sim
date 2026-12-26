using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // The night in the office on FNAF 6's own rules: the computer and the fan make noise and heat, the animatronics crawl the
    // vents and come in when they hear you while their side is not lit, and it ends when every task is done and you log off.
    public sealed class Night
    {
        public enum End { None, Caught, Overheated, LoggedOff, Insane }

        // the computer's tools: only one runs at a time
        public enum Tool { None, Motion, Lure, Silent }

        public const int TasksTab = 0;
        public const int MotionTab = 1;
        public const int AudioTab = 2;
        public const int VentTab = 3;
        public const int EquipmentTab = 4;   // a page under TASKS, as in FNAF 6
        public const int Rooms = 15;

        public static readonly string[] TaskNames = { "Order supplies", "Advertising", "Maintenance" };
        public static readonly int[] TaskItems = { 5, 3, 3 };
        public static readonly string[] EquipmentNames = { "HI-SPD UPLINK", "X2 PRINTER", "HIRE HANDYMAN" };   // each speeds up the list in its place
        static readonly int AllTasks = TaskItems.Sum();
        static readonly float[] TaskSeconds = { 500f / 60f, 1000f / 60f, 750f / 60f };   // FNAF 6 counts frames at 60 fps
        static readonly float[] FastSeconds = { 400f / 60f, 800f / 60f, 600f / 60f };
        const int Ordering = 0;
        const int Printing = 1;   // ad tasks print, which is noise

        static readonly float[] MoveEvery = { 8f, 5f, 4f, 3f, 2.5f, 2f };   // nights 1 to 6 and later
        const float Slower = 1.2f;   // our call: a bit easier than the game, as VR is harder
        const float BootTime = 1f;
        const float HearEvery = 1f;
        const float PushBackEvery = 4f;
        const float KillEvery = 5f;
        const float RattleEvery = 3f;   // while one waits at an opening, a loud vent sound 1 time in 3
        const float HeatStepEvery = 0.5f;
        internal const float CoolHeat = 60f;
        internal const float HotHeat = 100f;
        const float MaxHeat = 120f;
        const float VeilMost = 0.35f;
        const float VeilTime = 5f;
        // Our rule: a lit lamp goes out once the head is this far from its button, since lighting a side stands for looking
        // at it, and in FNAF 6 you can't look and use the computer at once.
        const float LampReach = 1.5f;
        const float DeskReach = 1.9f;   // measured: at the screen the head stays within 1.7 m of it, at the vents past 2.1
        const float SwitchAtLeast = 0.08f;   // the switches are 10 cm apart
        const float SwitchReach = 0.06f;     // measured: a hand stopped by the switch box fell 0.3 cm short of a 4 cm zone
        const float ButtonAtLeast = 0.12f;
        const float FanTurnsPerSecond = 3f;
        const float FanSpinUp = 0.7f;   // seconds from still to full speed
        // FNAF 6's volumes, out of its 100
        const float LoudVent = 0.3f;
        const float QuietVent = 0.1f;
        const float FanHum = 0.5f;
        const float ComputerHum = 1f;
        const float TaskLoop = 0.5f;
        // our call: FNAF 6 blips for 20 frames (a third of a second), easy to miss on a CRT seen in VR
        const float BlipTime = 1f;
        // the sponsors' ads, FNAF 6's numbers
        const float AdsEvery = 20f;
        const int AdChance = 4;        // one in this many, for each one still to come
        const float AdLasts = 200f / 60f;
        const float AdStep = 50f / 60f;   // of its countdown
        const int AdNoise = 2;
        const float AdVolume = 0.6f;
        const float SilentEvery = 1f;
        const float SilentFloor = 70f;   // silent ventilation cools only above this
        const float VoiceAfter = 60f;
        // the totals after logging off, FNAF 6's night totals: a blip a line, a drumroll and a rimshot for the last
        const float FirstLineAfter = 3f;   // after the closing chime
        const float LineEvery = 0.8f;
        const float Drumroll = 1.6f;
        const float TotalsMusic = 0.4f;
        // Henry's hidden files, FNAF 6's: who owns Egg Baby holds the monitor's light, blue then, while switching the computer on
        public static readonly string[] Files = { "SCUP", "RASC", "LEFTE", "HRY223" };
        const string FilesTape = "Tape03";
        const float FileEvery = 15f;
        const float LightReach = 0.15f;   // of a hand from the light; the monitor stops a hand 6 cm short of it
        const int GotYou = 16;
        const int Left = -1;
        const int Right = 1;
        static readonly Color LensGlow = new Color(1f, 0.9f, 0.7f);
        static readonly Color LedGlow = new Color(0.1f, 1f, 0.2f);
        static readonly Color SecretGlow = new Color(0.05f, 0.35f, 1f);

        // Where a move can go from each room: four picks at random, so a room listed twice is 50%. 12 and 13, the two
        // openings, decide by hearing and looking instead.
        static readonly int[][] Next =
        {
            null,
            new[] { 2, 2, 6, 6 },
            new[] { 7, 7, 3, 1 },
            new[] { 2, 2, 4, 4 },
            new[] { 8, 8, 3, 5 },
            new[] { 4, 4, 9, 9 },
            new[] { 7, 7, 1, 10 },
            new[] { 11, 11, 2, 6 },
            new[] { 14, 14, 4, 9 },
            new[] { 8, 8, 5, 15 },
            new[] { 11, 11, 6, 6 },
            new[] { 12, 12, 12, 7 },
            null,
            null,
            new[] { 13, 13, 13, 8 },
            new[] { 14, 14, 14, 9 },
        };

        // The rooms the audio lure reaches when placed in each room, from FNAF 6's 178 px circle; 12 and 13 take no lure.
        static readonly int[][] LureReach =
        {
            null,
            new[] { 1, 2, 6, 7 },
            new[] { 1, 2, 3, 6, 7 },
            new[] { 2, 3, 4, 7, 8 },
            new[] { 3, 4, 5, 8, 9 },
            new[] { 4, 5, 8, 9 },
            new[] { 1, 2, 6, 7, 10, 11 },
            new[] { 1, 2, 3, 6, 7, 10, 11, 12 },
            new[] { 3, 4, 5, 8, 9, 13, 14, 15 },
            new[] { 4, 5, 8, 9, 14, 15 },
            new[] { 6, 7, 10, 11 },
            new[] { 6, 7, 10, 11, 12, 13 },
            null,
            null,
            new[] { 8, 9, 13, 14, 15 },
            new[] { 8, 9, 14, 15 },
        };

        // said once a night from room 11 or 14; Lefty says nothing
        static readonly Dictionary<string, string[]> NightLines = new Dictionary<string, string[]>
        {
            { "MoltenFreddy", new[] { "laugh1", "laugh2", "laugh3" } },
            { "Scraptrap", new[] { "Fascinating", "Itsstillme", "HowcanIresist" } },
            { "ScrapBaby", new[] { "home2", "whereareyou2", "heardyourcall" } },
        };

        readonly Machine computer = new Machine();
        readonly Machine fan = new Machine();
        readonly Lever computerSwitch;
        readonly Lever fanSwitch;
        readonly Renderer monitorLight;
        readonly Material monitorLook;
        readonly bool secret;   // the files can be opened
        readonly VentLamp leftLamp;
        readonly VentLamp rightLamp;
        readonly Transform crt;   // the middle of the screen, where the computer is heard from
        readonly Transform fanHub;
        readonly Vector3 fanAxis;
        readonly List<Transform> blades = new List<Transform>();
        readonly AudioSource computerHum;
        readonly AudioSource fanHum;
        readonly AudioSource taskLoop;
        readonly AudioSource adSound;
        readonly List<int> adsLeft;   // tonight's, each plays once
        readonly Queue<int> adsReady = new Queue<int>();
        float nextAds = AdsEvery;
        float adOver;
        readonly List<Hunter> hunters = new List<Hunter>();
        readonly Terminal terminal;
        readonly ScreenFade veil = new ScreenFade(Color.black, 3997);   // under the death screen's red
        readonly int[] done = new int[TaskNames.Length];
        readonly float[] blipUntil = new float[Rooms + 1];
        readonly Narrator call;   // night 1's only

        float clock;
        float closedAt = -1f;
        float filesAt = -1f;
        float filesOver;
        float nextMove;
        float nextHear = HearEvery;
        float nextPush = PushBackEvery;
        float nextKill = KillEvery;
        float nextRattle = RattleEvery;
        float nextHeat = HeatStepEvery;
        float nextSilent = SilentEvery;
        readonly Progress saved;
        readonly int number;
        float monotony;
        float taskLeft;
        float veilLevel;
        float fanSpeed;
        bool heard;
        Hunter killer;   // whoever the player turned to; it kills at once
        bool loggedOff;
        int lit;

        // number: 1 (Monday) to 6 (Saturday). hunting: everyone kept so far, the day's own too; our call, not FNAF 6's (they
        // wait for the next night there), as an empty first night is dull in VR
        public Night(Place office, Progress saved, IEnumerable<string> hunting)
        {
            this.saved = saved;
            number = saved.Night;
            adsLeft = saved.Ads.ToList();
            Transform glass = office.Find("CRT_Screen");
            crt = glass.ChildInMetres("Computer", glass.GetComponent<Renderer>().bounds.center, glass.rotation);   // the glass's own origin is on the floor
            // the desk faces the room's +Z (Blender's -Y); not toward the spawn, which is off the screen's centre line
            Vector3 towardPlayer = crt.root.forward;
            terminal = new Terminal(glass, office.Find("SwitchBox"), towardPlayer, this);

            computerSwitch = new Lever(office, "Switch_Terminal", towardPlayer);
            fanSwitch = new Lever(office, "Switch_Fan", towardPlayer);
            monitorLight = office.Find<Renderer>("CRT_LED");
            monitorLook = monitorLight.material;
            monitorLook.SetTexture("_BaseMap", Texture2D.blackTexture);   // its own green still showed with the light out
            secret = saved.Owned.Contains("EggBaby");
            office.Attach("Switch_Terminal", ToggleComputer, SwitchAtLeast, towardPlayer * SwitchReach);
            office.Attach("Switch_Fan", ToggleFan, SwitchAtLeast, towardPlayer * SwitchReach);
            leftLamp = new VentLamp(office, "L");
            rightLamp = new VentLamp(office, "R");
            office.Attach("VentButton_L", () => Light(Left), ButtonAtLeast);
            office.Attach("VentButton_R", () => Light(Right), ButtonAtLeast);

            fanHub = office.Find("Fan_Hub");
            fanAxis = (fanHub.position - office.Find("Fan_Motor").position).normalized;
            foreach (Transform part in office.Find("Fan"))
                if (part.name.StartsWith("Fan_Blade")) blades.Add(part);

            computerHum = Loop(crt, "computer2", ComputerHum);
            fanHum = Loop(fanHub, "fanblow", FanHum);
            taskLoop = Loop(crt, null, TaskLoop);
            adSound = Loop(crt, "ad", AdVolume);

            // FNAF 6 starts each animatronic in its own top-row room
            var rooms = new List<int> { 1, 2, 3, 4, 5 };
            foreach (string name in hunting)
            {
                int room = rooms.Pick();
                hunters.Add(new Hunter(name, room));
                rooms.Remove(room);
            }
            nextMove = MoveInterval;

            // both start booting, as in FNAF 6, with silent ventilation picked
            SetComputer(true);
            SetFan(true);
            Active = Tool.Silent;
            LightOnly(0);

            // shortcut: the call plays from the CRT, as there is no phone; a desk phone would be closer to FNAF 6's speaker
            if (number == 1)
            {
                call = new Narrator(crt.gameObject);
                call.Say("tutorial02");
            }
            LogManager.Info("Night " + number + ": " + (hunters.Count == 0 ? "nobody hunts" : string.Join(", ", hunters.ConvertAll(h => h.Name + " in room " + h.Room))));
        }

        // the ads' and the files' pictures, while the screen is black
        public IEnumerator Load()
        {
            if (secret) Voices.Clip("Henry", FilesTape);
            yield return terminal.Load(adsLeft, secret);
        }

        public int Ad { get; private set; }   // the one over the screen, by its sponsor's day; 0 for none
        public int AdCount => clock >= adOver ? 0 : (int)((adOver - clock) / AdStep) + 1;   // 0 when it can be skipped
        public bool Reading => filesAt >= 0f;
        public string File => Files[Mathf.Min(Files.Length - 1, (int)((clock - filesAt) / FileEvery))];
        public bool ComputerOn => computer.On;
        public bool ComputerReady => computer.Ready;
        public int Done(int list) => done[list];
        public int Running { get; private set; } = -1;
        public float Progress => Running < 0 ? 0f : 1f - taskLeft / Seconds(Running);
        public int Money => saved.Money;
        public bool Owns(int list) => saved.Equipment.Contains(list);
        float Seconds(int list) => Owns(list) ? FastSeconds[list] : TaskSeconds[list];
        public bool AllDone => TasksLeft == 0;
        public int Tab { get; private set; } = TasksTab;
        public Tool Active { get; private set; }
        public int Lure { get; private set; }   // the room the audio lure is in, 0 if none
        public bool Blipping(int room) => blipUntil[room] > clock;
        public bool InLure(int room) => Active == Tool.Lure && System.Array.IndexOf(LureReach[Lure], room) >= 0;
        public static bool TakesLure(int room) => LureReach[room] != null;
        public bool CanMute => call != null && call.CanMute;
        bool CallPlaying => call != null && call.Talking;
        public bool Closed => closedAt >= 0f;   // logged off: the CRT shows the night's totals
        public string[] Totals { get; private set; }
        public int TotalsShown { get; private set; }
        public bool CanContinue => Closed && TotalsShown == Totals.Length && !CallPlaying;   // night 1's waits for the narrator
        public float Heat { get; private set; } = CoolHeat;
        public bool Hot => Heat >= HotHeat;

        public int TasksLeft
        {
            get
            {
                int left = AllTasks;
                foreach (int items in done) left -= items;
                return left;
            }
        }

        // the risk meter, out of 10 (an ad can go over): each second they hear you if a roll of 0 to 9 comes in under it
        public int Risk => 1 + computer.Noise + fan.Noise + (Running == Printing && computer.Ready ? 2 : 0) + (Ad > 0 ? AdNoise : 0);

        // who gets the player: the one they turned to, else the first in "got you"; null if nobody is in
        Hunter Killer => killer ?? hunters.Find(h => h.Room == GotYou);

        public string KillerName => Killer?.Name;

        // the mouth of the vent it got in by
        public Vector3 KillerVent => Lamp(Killer?.Side ?? Left).Mouth.position;

        float MoveInterval => Slower / DevTools.Aggression * (number >= 3 && monotony >= 45f ? 1f : number >= 3 && monotony >= 30f ? 2f : MoveEvery[Mathf.Min(number, MoveEvery.Length) - 1]);

        End LoggedOff => loggedOff ? End.LoggedOff : End.None;

        public End Tick()
        {
            float dt = Time.deltaTime;
            clock += dt;
            if (Closed)
            {
                Machines(dt);
                ShowTotals();
                terminal.Tick(this);
                return LoggedOff;
            }
            if (Reading)
            {
                Machines(dt);
                terminal.Tick(this);
                return clock < filesOver ? LoggedOff : End.Insane;
            }

            if (lit != 0 && !PlayerUtilities.HeadWithin(LampReach, Lamp(lit).Button.position)) LightOnly(0);
            if (lit != 0 || !PlayerUtilities.HeadWithin(DeskReach, crt.position)) DropTask();
            if (lit != 0) monotony = 0f;
            else if (number >= 3) monotony += dt;

            Machines(dt);
            Tasks(dt);
            Ads();
            Temperature(dt);
            if (Every(ref nextHear, HearEvery)) heard = Random.Range(0, 10) < Risk;
            Hunt();
            terminal.Tick(this);

            bool kill = Every(ref nextKill, KillEvery) && Killer != null || killer != null;
            if (DevTools.Harmless)
            {
                killer = null;
                return LoggedOff;
            }
            if (kill) return End.Caught;
            if (Heat >= MaxHeat) return End.Overheated;
            return LoggedOff;
        }

#if DEBUG
        internal void DevSkip() => loggedOff = true;

        // somebody to attack, whether or not anyone got in; false when nobody hunts
        internal bool DevKill()
        {
            killer = Killer ?? hunters.FirstOrDefault();
            return killer != null;
        }

        internal void DevFinish()
        {
            DropTask();
            for (int i = 0; i < done.Length; i++) done[i] = TaskItems[i];
        }
#endif

        public void Dispose()
        {
            terminal.Dispose();
            veil.Dispose();
            MaterialUtilities.Destroy(monitorLook);
        }

        void Hunt()
        {
            // night 1: nobody moves while the call plays. FNAF 6 holds the move tick; holding the early jump too is our call.
            if (CallPlaying) return;

            foreach (Hunter h in hunters)
            {
                if (!h.Jumped && clock >= h.JumpAt)
                {
                    h.Jumped = true;
                    if (h.Room == 3) MoveTo(h, h.JumpTo, true);
                }
                if (!h.Spoke && clock >= VoiceAfter && NextToOpening(h.Room) && NightLines.TryGetValue(h.Name, out string[] lines))
                {
                    h.Spoke = true;
                    string said = lines.Pick();
                    Voices.PlayAt(h.Name, said, Lamp(SideOf(h.Room)).Mouth.position);
                    LogManager.Info(h.Name + " says " + said + " from room " + h.Room);
                }
            }

            if (Every(ref nextMove, MoveInterval))
                foreach (Hunter h in hunters)
                    if (Random.Range(0, 3) == 0) Step(h);

            if (Every(ref nextPush, PushBackEvery) && Risk <= 1)
                foreach (Hunter h in hunters)
                {
                    if (lit != 0 && SideOf(h.Room) == lit && (Opening(h.Room) || NextToOpening(h.Room))) MoveTo(h, lit == Left ? 1 : 5);
                }

            if (Every(ref nextRattle, RattleEvery))
                foreach (Hunter h in hunters)
                    if (Opening(h.Room) && Random.Range(0, 3) == 0) Rattle(SideOf(h.Room), true);
        }

        void Step(Hunter h)
        {
            if (h.Room == GotYou) return;
            // in the lure's reach: half the time straight onto it, linked or not
            if (InLure(h.Room))
            {
                bool drawn = Random.Range(0, 2) == 0;
                LogManager.Info(h.Name + (drawn ? " drawn to the lure" : " not drawn to the lure"));
                if (drawn)
                {
                    Play(crt, "block4");
                    MoveTo(h, Lure);
                    return;
                }
                Play(crt, "away");
            }
            int to =
                h.Room == 12 ? (heard ? (lit == Left ? 10 : GotYou) : 7) :
                h.Room == 13 ? (heard ? (lit == Right ? 15 : GotYou) : 8) :
                Next[h.Room][Random.Range(0, 4)];
            MoveTo(h, to);
        }

        // jump: the early jump to the room before an opening, which is loud
        void MoveTo(Hunter h, int to, bool jump = false)
        {
            int from = h.Room;
            h.Room = to;
            int side = SideOf(from) != 0 ? SideOf(from) : SideOf(to);
            if (to == GotYou)
            {
                h.Side = side;
                LogManager.Info(h.Name + " got in by the " + (side == Left ? "left" : "right") + " vent");
                return;
            }
            LogManager.Info(h.Name + " " + from + " -> " + to);
            if (Active == Tool.Motion || InLure(from) || InLure(to))
            {
                blipUntil[to] = clock + BlipTime;
                if (Active == Tool.Motion) Play(crt, "movement");
            }
            bool loud = jump || Opening(from) || Opening(to);
            if (loud || NextToOpening(from) || NextToOpening(to)) Rattle(side, loud);
        }

        // the last duct before the office, one on each side
        internal static bool Opening(int room) => room == 12 || room == 13;

        static bool NextToOpening(int room) => room == 11 || room == 14;

        static int SideOf(int room) =>
            room == 6 || room == 7 || room == 10 || room == 11 || room == 12 ? Left :
            room == 8 || room == 9 || room == 13 || room == 14 || room == 15 ? Right : 0;

        void Rattle(int side, bool loud)
        {
            Voices.PlayAt("Office", "vent" + (loud ? Random.Range(1, 7) : Random.Range(7, 13)), Lamp(side).Mouth.position, loud ? LoudVent : QuietVent);
        }

        // Lights a vent, or puts it out. Only one is lit at a time. Lighting the side one came in by is turning to it.
        void Light(int side)
        {
            if (lit != side) killer = hunters.Find(h => h.Room == GotYou && h.Side == side) ?? killer;
            if (killer != null) LogManager.Info("lit the vent " + killer.Name + " came in by");
            LightOnly(lit == side ? 0 : side);
            monotony = 0f;
        }

        // 0 for neither
        void LightOnly(int side)
        {
            lit = side;
            leftLamp.Show(lit == Left);
            rightLamp.Show(lit == Right);
        }

        VentLamp Lamp(int side) => side == Left ? leftLamp : rightLamp;

        void ToggleComputer()
        {
            if (Reading) return;
            SetComputer(!computer.On);
            if (computer.On && secret && !Closed && HandOnLight()) OpenFiles();
        }

        bool HandOnLight()
        {
            Vector3 light = monitorLight.bounds.center;
            GorillaTagger tagger = GorillaTagger.Instance;
            float near = new[] { tagger.leftHandTriggerCollider, tagger.rightHandTriggerCollider }
                .Min(hand => Vector3.Distance(hand.transform.position, light));
            LogManager.Info("computer on, a hand " + near.ToString("0.00") + " m from the light");
            return near <= LightReach;
        }

        // Nobody hunts from here on, and it ends with the tape.
        void OpenFiles()
        {
            filesAt = clock;
            LightOnly(0);
            call?.Mute();
            AudioClip tape = Voices.PlayOn(Voices.Source(crt.gameObject, false, 1f), "Henry", FilesTape);
            filesOver = clock + Mathf.Max(Voices.Length(tape), Files.Length * FileEvery);
            LogManager.Info("Henry's files are open");
        }

        void ToggleFan() => SetFan(!fan.On);

        void SetComputer(bool on)
        {
            computer.Set(on);
            computerSwitch.Show(on);
            MaterialUtilities.Glow(monitorLight, !on ? Color.black : secret ? SecretGlow : LedGlow);
            if (!on)
            {
                // turning it off loses the running task and tool; after a reboot nothing runs until one is picked
                StopTools();
                CloseAd();
                Tab = TasksTab;
            }
            Play(crt, on ? "bootup2" : "powerdown4");
        }

        void SetFan(bool on)
        {
            fan.Set(on);
            fanSwitch.Show(on);
            Play(fanHub, on ? "fanstart2" : "powerdown5");
        }

        void Machines(float dt)
        {
            Voices.Run(computerHum, computer.Ready);
            Voices.Run(fanHum, fan.Ready);
            fanSpeed = Mathf.MoveTowards(fanSpeed, fan.On ? 1f : 0f, dt / FanSpinUp);
            float turn = fanSpeed * FanTurnsPerSecond * 360f * dt;
            foreach (Transform blade in blades) blade.RotateAround(fanHub.position, fanAxis, turn);
        }

        // the CRT's presses

        internal void Pick(int list)
        {
            if (!computer.Ready || done[list] >= TaskItems[list] || Running == list) return;
            DropTask();
            Running = list;
            taskLeft = Seconds(list);
            LightOnly(0);   // at the computer or at a vent, never both
            Play(crt, "bing6");
        }

        // bought at once and for good, even if this night is lost
        internal void BuyEquipment(int list)
        {
            if (!computer.Ready || !saved.BuyEquipment(list)) return;
            Play(crt, "bing1");
            LogManager.Info("bought " + EquipmentNames[list] + ", " + Money + " left");
        }

        // closing time: the hunt stops and the CRT counts up the night
        internal void LogOff()
        {
            if (!computer.Ready || !AllDone || Closed) return;
            closedAt = clock;
            StopTools();
            CloseAd();
            LightOnly(0);
            Totals = new[]
            {
                GtagPizzaSim.Progress.Days[number - 1].ToUpperInvariant() + ": NIGHT " + number + " SURVIVED",
                "TASKS DONE: " + (AllTasks - TasksLeft) + "/" + AllTasks,
                "SALVAGED: " + (hunters.Count == 0 ? "NONE" : string.Join(", ", hunters.ConvertAll(h => TextUtilities.Spaced(h.Name)))),
            };
            Play(crt, "win game 1");
            Loop(crt, "Thank You For Your Patience (2)", TotalsMusic).Play();
            call?.Say("tutorial03", mutable: false);   // FNAF 6's night 1 closes with the narrator, and CONTINUE waits for him
            LogManager.Info("closing time: " + string.Join(" | ", Totals));
        }

        internal void Continue()
        {
            if (CanContinue) loggedOff = true;
        }

        void ShowTotals()
        {
            float since = clock - closedAt - FirstLineAfter;
            int last = Totals.Length - 1;
            int lines = since < 0f ? 0 : Mathf.Min(last, Mathf.FloorToInt(since / LineEvery) + 1);
            if (since >= (last - 1) * LineEvery + Drumroll) lines = Totals.Length;   // the rimshot as the drumroll ends
            if (lines == TotalsShown) return;
            TotalsShown = lines;
            Play(crt, lines == Totals.Length ? "rimshot" : lines == last ? "drumroll1" : "blip");
        }

        internal void ShowTab(int tab)
        {
            if (!computer.Ready || tab == Tab) return;
            DropTask();
            Tab = tab;
        }

        internal void Activate(Tool tool)
        {
            if (!computer.Ready || Active == tool) return;
            Active = tool;
            Lure = 0;   // switching tools removes the lure
            Play(crt, "bing6");
            LogManager.Info("tool: " + tool);
        }

        internal void PlaceLure(int room)
        {
            if (!computer.Ready || !TakesLure(room)) return;
            Active = Tool.Lure;
            Lure = room;
            Play(crt, "bing6");
            LogManager.Info("audio lure in room " + room);
        }

        // Leaving the computer or the tab, or picking another task, loses the running one, as in FNAF 6.
        void DropTask()
        {
            if (Running >= 0) LogManager.Info(TaskNames[Running] + " starts over");
            Running = -1;
        }

        void StopTools()
        {
            DropTask();
            Active = Tool.None;
            Lure = 0;
        }

        internal void Mute() => call?.Mute();

        // They only come to a player at the computer, and stop its tool.
        void Ads()
        {
            if (Every(ref nextAds, AdsEvery) && Killer == null)
                foreach (int ready in adsLeft.FindAll(_ => Random.Range(0, AdChance) == 0))
                {
                    adsLeft.Remove(ready);
                    adsReady.Enqueue(ready);
                }
            if (Ad > 0 || adsReady.Count == 0 || !computer.Ready || lit != 0) return;
            Ad = adsReady.Dequeue();
            adOver = clock + AdLasts;
            StopTools();
            Tab = TasksTab;
            if (adSound.clip != null) adSound.Play();
            LogManager.Info("ad " + Ad);
        }

        internal void SkipAd()
        {
            if (Ad > 0 && AdCount == 0) CloseAd();
        }

        // turning the computer off closes it too
        void CloseAd()
        {
            Ad = 0;
            adSound.Stop();
        }

        void Tasks(float dt)
        {
            if (Running >= 0)
            {
                taskLeft -= dt;
                if (taskLeft <= 0f)
                {
                    done[Running]++;
                    LogManager.Info(TaskNames[Running] + " " + done[Running] + "/" + TaskItems[Running] + ", " + TasksLeft + " tasks left");
                    Running = -1;
                    Play(crt, "bing1");
                }
            }
            // FNAF 6's: ordering is silent with the uplink, and the X2 Printer has its own sound
            AudioClip loop = Running == Ordering && !Owns(Ordering) ? Voices.Clip("Office", "orderitem3")
                : Running == Printing ? Voices.Clip("Office", Owns(Printing) ? "laserprinter3" : "printing") : null;
            if (taskLoop.clip != loop)
            {
                taskLoop.clip = loop;
                if (loop != null) taskLoop.Play();
                else taskLoop.Stop();
            }
        }

        void Temperature(float dt)
        {
            if (Every(ref nextHeat, HeatStepEvery) && Random.value < 0.5f)
            {
                // on average a step a second, so the steps are FNAF 6's average changes per second
                float step = fan.On ? (computer.On ? -1f : -1.25f) : (computer.On ? 1f : 0.5f);
                Heat = Mathf.Clamp(Heat + step, CoolHeat, MaxHeat);
            }
            if (Every(ref nextSilent, SilentEvery) && Active == Tool.Silent && computer.Ready && Heat > SilentFloor && Random.value < 0.5f)
                Heat -= 1f;
            float was = veilLevel;
            veilLevel = Mathf.MoveTowards(veilLevel, Hot ? 1f : 0f, dt / VeilTime);
            if (veilLevel != was) veil.Show(VeilMost * veilLevel);
        }

        bool Every(ref float next, float interval)
        {
            if (clock < next) return false;
            next = clock + interval;
            return true;
        }

        static void Play(Transform at, string sound) => Voices.PlayAt("Office", sound, at.position);

        static AudioSource Loop(Transform on, string sound, float volume) => Voices.Loop(on.gameObject, "Office", sound, volume);

        // off, booting for a second, then on. FNAF 6 also has a powering-down state; here off is at once.
        sealed class Machine
        {
            float since;

            public bool On { get; private set; }
            public bool Booting => On && Time.time - since < BootTime;
            public bool Ready => On && !Booting;
            public int Noise => !On ? 0 : Booting ? 2 : 4;

            public void Set(bool on)
            {
                On = on;
                since = Time.time;
            }
        }

        // A desk switch: flipped toward the player when off, its lamp lit when on.
        sealed class Lever
        {
            readonly Transform lever;
            readonly Vector3 onPosition;
            readonly Quaternion onRotation;
            readonly Vector3 offPosition;
            readonly Quaternion offRotation;
            readonly Renderer led;

            public Lever(Place office, string name, Vector3 towardPlayer)
            {
                lever = office.Find(name);
                led = office.Find<Renderer>(name + "_Lamp");
                Vector3 pivot = office.Find(name + "_Plate").position;
                Vector3 arm = lever.position - pivot;
                Quaternion flip = Quaternion.FromToRotation(arm, arm - 2f * Vector3.Project(arm, towardPlayer));
                onPosition = lever.position;
                onRotation = lever.rotation;
                offPosition = pivot + flip * arm;
                offRotation = flip * lever.rotation;
            }

            public void Show(bool on)
            {
                lever.SetPositionAndRotation(on ? onPosition : offPosition, on ? onRotation : offRotation);
                MaterialUtilities.Glow(led, on ? LedGlow : Color.black);
            }
        }

        sealed class VentLamp
        {
            readonly Light[] lights;
            readonly Renderer lens;

            public VentLamp(Place office, string side)
            {
                Button = office.Find("VentButton_" + side);
                Mouth = office.Find("VentLamp_" + side);
                lens = office.Find<Renderer>("VentLamp_" + side + "_Lens");
                lights = new[]
                {
                    office.Find<Light>("LightPos_L_Vent_" + side),
                    office.Find<Light>("LightPos_L_VentSpill_" + side),
                };
            }

            public Transform Button { get; }
            public Transform Mouth { get; }

            public void Show(bool on)
            {
                foreach (Light l in lights) l.enabled = on;   // Place.Tick sends a disabled light as off
                MaterialUtilities.Glow(lens, on ? LensGlow : Color.black);
            }
        }

        sealed class Hunter
        {
            public readonly string Name;
            public readonly float JumpAt;
            public readonly int JumpTo;
            public int Room;
            public int Side;   // the vent it came in by, once in "got you"
            public bool Jumped;
            public bool Spoke;

            public Hunter(string name, int room)
            {
                Name = name;
                Room = room;
                // the early jump: from room 3 straight to the room before an opening. Lefty has none.
                JumpAt = name == "MoltenFreddy" ? 10f : name == "Lefty" ? float.MaxValue : 20f;
                JumpTo = name == "MoltenFreddy" ? 11 : 14;
            }
        }
    }
}
