using System.Collections;
using System.Linq;
using GorillaLocomotion;
using UnityEngine;

namespace GtagPizzaSim
{
    // The loop: a morning in the pizzeria, the salvage room, where the clipboard decides, the night in the office, the next day.
    // A death starts the same salvage or night over, as in FNAF 6. Only the wrist menu's LEAVE and the week's ending go back to
    // Gorilla Tag. The game moves the player between rooms; GT's maps are unloaded meanwhile, so they cost no frames.
    public sealed class Game
    {
        const float FarClip = 60f;
        const float LeaveLobbyTimeout = 15f;   // the screen stays black while the game leaves the lobby

        // The death screen, as in FNAF 6: the jumpscare freezes on its last frame while the view pulses red, deepening until
        // the scream ends; then black, one of its lines, and the salvage or the night starts over.
        const float Scream = 4.8f;           // jumpscare.wav is silent after 4.77 s
        const float RedMost = 0.65f;
        const float PulsesPerSecond = 1.2f;
        const float PulseDepth = 0.3f;       // how far each pulse dips below the deepening red
        const float LookAway = 60f;          // degrees off the animatronic before the view is turned back to it
        const float AfterLine = 0.8f;        // black a moment after the line, before the move
        static readonly Color Red = new Color(0.7f, 0f, 0f);

        // The shock, timed from FNAF 6's footage: a white flash, the lamp flickering out, dark while the animatronic is put
        // back in its default pose, then the lamp slowly back.
        const float ShockCooldown = 5f;      // from the press
        const float FlashMost = 0.8f;
        const float FlashOut = 0.3f;         // seconds for the flash to fade
        const float FlickerUntil = 1.3f;
        const float FlickersPerSecond = 6f;
        const float DarkUntil = 3f;
        const float LampBackBy = 7f;
        static readonly Color Flash = new Color(0.85f, 0.9f, 0.95f);

        // The opening, the first visit of a save, as in FNAF 6: Henry's tape (the game's own, which ends where she cuts it
        // at his "three"), she says "two.. one..", then her eyes find the player and it goes black. She never moves or attacks in it.
        const string OpeningTape = "introrecording04e";
        const string Look = "BabySee";   // her eyes from down to the player
        // timed from the walkthrough: the gap after the tape's stop click, then from the end of her line to her eyes moving
        // and to the hard cut to black
        const float BeforeHerLine = 0.9f;
        const float LookAfterLine = 1f;
        const float CutAfterLine = 2.9f;
        // Then the narrator's intro, black this long first. It plays in a dark nowhere, with no room loaded.
        const float BlackAfterCut = 3.6f;

        // Completion's black after the last beep, before the certificate
        const float BlackAfterFire = 5f;
        // Fired: FNAF 6 fades in on the tape player alone in the dark, plays him, stops it and fades slowly out
        const string FiredTape = "Dave_2linerB";
        const float FiredLamp = 0.35f;       // of the room's light
        const float FiredSpot = 1.6f;        // of the table's light, brought beside the player's head to show the tape player's face
        const float FiredSpotAngle = 35f;
        const float FiredFade = 4.25f;

        static readonly Vector3 SlideSeat = new Vector3(0f, 500f, 120f);
        static readonly Vector3 MinigameCorner = new Vector3(-14.4f, 500f, -180f);

        // extra dark, so only the lamp shows the animatronic: in VR any move is easy to spot. The glow's colour is FNAF 6's.
        readonly Place salvage = new Place("salvage.bundle", "Salvage", new Vector3(0f, 500f, 60f), 1f, 0.6f,
            new Vector4(0.003f, 0.003f, 0.0035f, 0f), new Vector4(0.006f, 0.005f, 0.004f, 0f), "L_Lamp", new Color(0.2f, 0.084f, 0.0024f), 1.5f);
        // real size: the player stands on the chair to be above the desk, as on the salvage room's chair
        readonly Place office = new Place("office.bundle", "Office", new Vector3(0f, 500f, 0f), 1f, 0.6f,
            new Vector4(0.012f, 0.012f, 0.014f, 0f), Vector4.zero);
        // The gain is what makes the lamps as bright as in Blender, where the room was matched to FNAF 6's picture.
        readonly Place[] pizzerias =
        {
            Pizzeria("", new Vector4(0.11f, 0.088f, 0.06f, 0f)),
            Pizzeria("2", new Vector4(0.105f, 0.102f, 0.11f, 0f)),
            Pizzeria("3", new Vector4(0.105f, 0.102f, 0.11f, 0f)),
        };

        static Place Pizzeria(string room, Vector4 ambient) =>
            new Place("pizzeria" + room + ".bundle", "Pizzeria" + room, new Vector3(0f, 500f, -60f), 1f, 0.253f, ambient, Vector4.zero);

        const string NothingSalvaged = "tutorial04";   // "Don't forget Saturday, you want them all to be in one place."
        readonly Animatronic[] cast = Cast.Make();
        readonly LampShadow lampShadow = new LampShadow();
        readonly ScreenFade fade = new ScreenFade();
        readonly ScreenFade red = new ScreenFade(Red, 3999);   // under the black
        readonly ScreenFade flash = new ScreenFade(Flash, 3998);
        readonly SalvageThreat threat = new SalvageThreat();
        // winds is mostly low rumble and barely heard through a headset, so it plays at full (still ~7 dB under Henry's lines)
        readonly Ambience salvageSounds = new Ambience(new[] { "winds", "crickets01" }, new[] { 1f, 0.5f });
        readonly Ambience officeSounds = new Ambience(new[] { "amb_env", "amb_people" }, new[] { 0.5f, 0.25f });   // FNAF 6's 50 and 25
        readonly Ambience pizzeriaSounds = new Ambience(new[] { "Just Add Water" }, new[] { 0.35f });   // full in FNAF 6, too loud all round you

        readonly Ambience lawsuitSounds = new Ambience(new[] { "Legal_Woes" }, new[] { 0.35f });

        // What the jumpscares are made for: how far from the player's head it stands (the salvage room's spot is that far),
        // and the head's height once settled on each room's chair (the spawns are higher, for the player to drop from).
        const float JumpscareDistance = 2.3f;
        const float SalvageSeated = 1.3f;
        const float SalvageLift = 0.3f;   // the salvage lunges were made for a head at 1 m
        const float OfficeSeated = 1.05f;
        const float OfficeView = 60f;   // degrees, the desktop's picture of an attack
        // what the office chair faces: the CRT's glow, since CRT_Screen's own position is the middle of the room
        const string Desk = "LightPos_L_ScreenGlow";

        Animatronic who;   // on the table, then hunting at night
        Place current;
        Clipboard clipboard;
        GTZone[] mapZones;   // where the player came from; null outside the pizzeria
        Vector3 mapHead;   // the head, not the play space: that one is off by every step taken in the real room since
        Quaternion mapRotation;
        bool busy;
        bool cutscene;   // dying, the opening's end or the week's: the player can only watch
        bool ending;     // the week's, which has its own sound
        bool attacked;   // until the next try: only the scream and the death line are heard, and the desktop sees it too
        bool shocking;
        float nextShock;
        int shocks;
        Tape tape;       // the opening's; none on a normal day
        DayTapes day;    // a normal day's; none in the opening
        Morning morning;
        Minigame minigame;      // played from the morning, with no room loaded
        Night night;
        SlideShow slides;       // the narrator's: after the opening, and the certificates
        Completion completion;
        Progress progress;
        // read on first use: the game is made before the log is ready
        internal Progress Saved => progress ?? (progress = Progress.Load());

        public void Enter()
        {
            LogManager.Info("start pressed: busy " + busy + ", cutscene " + cutscene + ", in a room " + Inside + ", player " + (GTPlayer.Instance != null) + ", zones " + (ZoneManagement.instance != null) + ", public lobby " + InPublicLobby);
            if (!CanMove || Inside) return;
            LeavePublicLobby();
            Run(Move(Begin()));
        }

        // Inside the pizzeria nobody can tag you, so a public lobby must never have you there: it is left first.
        // Single player and private rooms are fine.
        static bool InPublicLobby => NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom && !NetworkSystem.Instance.SessionIsPrivate;

        static void LeavePublicLobby()
        {
            if (!InPublicLobby || NetworkSystem.Instance.netState != NetSystemState.InGame) return;
            LogManager.Info("in a public lobby: leaving it");
            _ = NetworkSystem.Instance.ReturnToSinglePlayer();
        }

        // out of a minigame, back to the pizzeria; out of a room, back to Gorilla Tag
        public void Exit()
        {
            if (CanLeave) Run(Move(minigame != null && Saved.OpeningDone ? StartMorning() : Leave()));
        }

        // moving, or only watching: nothing the player does counts
        bool Occupied => busy || cutscene;

        bool Inside => current != null || minigame != null;

        bool InPizzeria => current != null && pizzerias.Contains(current);

        bool CanMove => !Occupied && GTPlayer.Instance != null && ZoneManagement.instance != null;

        public bool CanLeave => CanMove && Inside;

        // only outside the pizzeria, so a night is never wiped from under the player
        public bool CanStartOver => CanMove && !Inside;

        public void NewGame()
        {
            if (!CanStartOver) return;
            Saved.Reset();
            LogManager.Info("new game: back to the opening");
        }

        // the title, the place, then a hint
        public string Status => "NIGHT " + Saved.Night + "  |  " + Saved.Day.ToUpperInvariant() + "\n" + Where;

        string Where =>
            ending ? "The end of the week." :
            Occupied ? "Moving..." :
            minigame != null ? minigame.Status :
            current == null ? "Not in the pizzeria.\nPress GTAG PIZZASIM in the treehouse." :
            InPizzeria ? "Pizzeria\nShop, then press FINISHED! on the door." :
            current == salvage ? "Salvage room\n" + (tape != null ? "Press the tape player." : day != null && day.HenryTalking ? "Listen to Henry." : "Fill in the checklist.") :
            night != null ? "Office\n" + night.TasksLeft + " tasks left, " + Mathf.RoundToInt(night.Heat) + "\u00B0" :
            "Office";

        // pointer is null while the wrist menu has it
        public void Tick(ControllerInputPoller poller, Pointer pointer)
        {
            fade.Tick(busy);
            TeleportUtilities.KeepStill();
            void Hear(Ambience sounds, bool here) => sounds.Tick(here && !ending && !attacked, 1f - fade.Alpha);
            bool suing = morning != null && morning.Suing;
            Hear(salvageSounds, current == salvage);
            Hear(officeSounds, current == office);
            Hear(pizzeriaSounds, InPizzeria && !suing && !(morning != null && morning.Silent));
            Hear(lawsuitSounds, suing);
            if (mapZones != null) LeavePublicLobby();   // a party can pull you into one while you are inside
            if (current != null)
            {
                current.Tick();
                if (who != null)
                {
                    lampShadow.Tick(current, who);
                    who.Lurk(day != null && !cutscene && threat.Missed);
                }
            }
            if (Occupied) return;
            if (minigame != null)
            {
                if (minigame.Tick()) Run(Move(StartDay()));
                return;
            }
            if (morning != null)
            {
                morning.Tick(poller, pointer);
                return;
            }
            if (night != null)
            {
                Night.End end = night.Tick();
                if (end == Night.End.Caught) Run(Caught());
                else if (end == Night.End.Overheated)
                {
                    LogManager.Info("heat death");
                    Run(Move(StartNight()));
                }
                else if (end == Night.End.Insane) Run(End(Ending.Insanity));   // the save stays on this night, as in FNAF 6
                else if (end == Night.End.LoggedOff)
                {
                    bool more = Saved.SurviveNight();
                    LogManager.Info("logged off: the night is over, " + (more ? "next is night " + Saved.Night : "and it was the last"));
                    Run(more ? Move(StartDay()) : End(Saved.Ending));
                }
                return;
            }
            if (clipboard == null) return;
            // the board waits in the dark until Henry is done, as FNAF 6 hides its buttons
            bool? decided = clipboard.Tick(day != null && day.HenryTalking ? null : pointer, poller);
            if (tape != null)
            {
                if (tape.Tick()) Run(EndOpening());
                return;   // the opening has no decision and no attack
            }
            bool taped = day != null && day.Tick(clipboard);
            if (decided.HasValue || taped) Run(Move(ToOffice(decided ?? true)));
            else if (!shocking && who.Shown && day != null && day.Started && threat.Tick(clipboard.Seen(PlayerUtilities.Head), who))
                Run(Die());
        }

        // after the Animation has posed it this frame
        public void LateTick()
        {
            if (current == null || who == null) return;
            who.AimEyes(Look, PlayerUtilities.Head.position);
            who.LateTick();
        }

        // Every move between places: it starts once the screen is black, and the player is held still until it is done.
        // hardCut: black at once instead of fading
        IEnumerator Move(IEnumerator work, bool hardCut = false)
        {
            busy = true;
            if (hardCut) fade.Show(1f);
            yield return new WaitUntil(() => fade.Black);
            TeleportUtilities.Hold();
            try
            {
                yield return work;
            }
            finally
            {
                TeleportUtilities.Release();
                busy = false;
            }
        }

        void Run(IEnumerator work) => CoroutineManager.Run(work, Recover);

        // After an error the player would be left in the dark: back to Gorilla Tag instead. A second one is only logged.
        void Recover()
        {
            shocking = false;
            Attack(false);
            if (busy) return;   // another move is still going
            cutscene = ending = false;
            red.Show(0f);
            flash.Show(0f);
            if (mapZones != null) CoroutineManager.Run(Move(Leave(), true));
        }

        IEnumerator Begin()
        {
            for (float waited = 0f; InPublicLobby; waited += Time.unscaledDeltaTime)
            {
                if (waited > LeaveLobbyTimeout)
                {
                    LogManager.Error("could not leave the public lobby; not entering");
                    yield break;
                }
                yield return null;
            }
            mapZones = ZoneManagement.instance.activeZones.ToArray();
            if (mapZones.Length == 0) mapZones = new[] { GTZone.forest };
            mapHead = PlayerUtilities.Head.position;
            mapRotation = GTPlayer.Instance.transform.rotation;
            LogManager.Info("entering from " + string.Join(", ", mapZones));
            yield return StartDay();
        }

        // The save's day from its start. A new game's opening comes before there is a pizzeria to walk.
        IEnumerator StartDay() => Saved.OpeningDone ? StartMorning() : Saved.PizzaDone ? StartSalvage() : ToMinigame("the pizza game", () => new PizzaGame(MinigameCorner, Saved.FinishPizza));

        IEnumerator StartMorning()
        {
            Place pizzeria = pizzerias[Saved.Room];
            yield return Open(pizzeria);
            if (!pizzeria.Loaded) yield break;
            who = null;
            pizzeria.Attach("Finish_Button", FinishMorning, 0f, pizzeria.TowardDoor * -0.05f);
            morning = new Morning(pizzeria, Saved, Upgrade, Bankrupt, PlayMaze, PlayPuppet, PlayMotorist);
            yield return morning.Load();
            yield return Show(pizzeria, "Ahead");
            LogManager.Info("Morning in the pizzeria");
        }

        void FinishMorning()
        {
            if (!InPizzeria || Occupied) return;
            Voices.Play("Sfx", "twinkle05");
            Saved.LetIn();
            Run(Move(StartSalvage()));
        }

        void PlayMaze() => Play("the fruity maze", () => new FruityMaze(MinigameCorner, Saved.MazeRound, Saved.FinishMaze));

        void PlayPuppet() => Play("the security puppet", () => new SecurityPuppet(MinigameCorner, Saved.PuppetSecretNext, Saved.CountPuppet, Saved.FinishPuppet));

        void PlayMotorist() => Play("midnight motorist", () => new MidnightMotorist(MinigameCorner, Saved.FinishMotorist));

        void Play(string name, System.Func<Minigame> make)
        {
            if (InPizzeria && !Occupied) Run(Move(ToMinigame(name, make)));
        }

        IEnumerator ToMinigame(string name, System.Func<Minigame> make)
        {
            Clear();
            minigame = make();
            yield return minigame.Load();
            yield return TeleportUtilities.SwitchZones(new[] { GTZone.none }, FarClip);   // also the physics step its colliders need
            TeleportUtilities.PutHead(minigame.Start, minigame.Facing);
            TeleportUtilities.Face(minigame.Start + minigame.Facing * Vector3.forward);
            LogManager.Info("In " + name);
        }

        // the morning goes on in the bigger room
        void Upgrade()
        {
            if (Occupied || !Saved.Upgrade()) return;
            Voices.Play("Sfx", "reg3");
            Voices.Play("Sfx", "con7");
            LogManager.Info("moving to room " + (Saved.Room + 1) + ", " + Saved.Money + " left");
            Run(Move(StartMorning()));
        }

        void Bankrupt()
        {
            if (!Occupied) Run(End(Ending.Bankruptcy));
        }

        // The day's salvage; the opening in a new game. A day with nobody to salvage goes straight into its night.
        IEnumerator StartSalvage()
        {
            bool opening = !Saved.OpeningDone;
            string found = opening ? "ScrapBaby" : DevTools.Salvage ?? Cast.Week.ElementAtOrDefault(Saved.Night - 1);
            if (found == null)
            {
                yield return StartNight(Voices.EndsAt(Voices.Play("Narrator", NothingSalvaged)));
                yield break;
            }
            yield return Open(salvage);
            if (!salvage.Loaded) yield break;
            who = Member(found);
            // whoever slipped in already has left an empty chair: no pay, and nothing to do but throw it back
            bool gone = !opening && Saved.SneakedIn(found);
            yield return who.Load();
            if (who.Loaded && !gone)
            {
                who.StandAt(salvage.Find("AnimatronicSpot"));
                // her look's first frame is her default pose with the eyes still down
                if (opening) who.Play(Look, 0f);
                else who.Play(Animatronic.Rest);
            }
            threat.Reset();
            shocks = 0;
            salvage.Attach("Shock_Button", Shocked);
            Transform cassette = salvage.Find("Cassette");
            if (cassette == null) LogManager.Error("the salvage room has no Cassette");
            else if (opening)
            {
                tape = new Tape(cassette, new[] { OpeningTape });
                ModButton.Attach(cassette, tape.Press);
            }
            yield return Show(salvage, "AnimatronicSpot");
            clipboard = new Clipboard(salvage.Find("Clipboard"), opening, !gone);
            if (!opening && cassette != null) day = new DayTapes(cassette, !Saved.SalvagedBefore);
            LogManager.Info((opening ? "The opening" : "Day") + " starts in the salvage room with " + (gone ? "an empty chair" : who.Name));
        }

        IEnumerator EndOpening()
        {
            cutscene = true;
            LogManager.Info("she cuts the tape");
            yield return new WaitForSeconds(BeforeHerLine);
            AudioClip line = Voices.Play("ScrapBaby", "twoone3");
            yield return new WaitForSeconds(Voices.Length(line) + LookAfterLine);
            who.Play(Look);
            yield return new WaitForSeconds(CutAfterLine - LookAfterLine);
            Saved.FinishOpening();
            LogManager.Info("the opening is over");
            yield return Watch(SlideShow.Intro, BlackAfterCut);
            cutscene = false;
            yield return Move(StartDay(), true);
        }

        // Cuts to black, then plays one of the narrator's cartoons.
        IEnumerator Watch((string, SlideShow.Shot)[] show, float black)
        {
            yield return Move(ToSlides(show, black), true);
            TeleportUtilities.Hold();   // nothing to stand on; the next move lets go
            yield return slides.Play();
        }

        IEnumerator ToSlides((string, SlideShow.Shot)[] show, float black)
        {
            float cut = Time.time;
            Clear();
            slides = new SlideShow(SlideSeat, show);
            yield return slides.Load();
            TeleportUtilities.PutHead(SlideSeat, Quaternion.identity);
            TeleportUtilities.Face(slides.Screen);
            yield return new WaitUntil(() => Time.time - cut >= black);
        }

        // How the week ends, then back to Gorilla Tag.
        IEnumerator End(Ending which)
        {
            LogManager.Info("ending: " + which);
            cutscene = true;
            ending = true;
            if (which == Ending.Completion || which == Ending.Lorekeeper)
            {
                yield return Move(ToCompletion());
                if (completion != null)
                {
                    yield return completion.Play();
                    yield return Watch(SlideShow.Good, BlackAfterFire);
                    yield return slides.Credits(which == Ending.Lorekeeper);
                }
            }
            else if (which == Ending.Mediocrity) yield return Watch(SlideShow.Mediocre, 0f);
            else if (which == Ending.Blacklisted) yield return Watch(SlideShow.Blacklisted, 0f);
            else if (which == Ending.Insanity) yield return Watch(SlideShow.Insane, 0f);
            else if (which == Ending.Bankruptcy)
            {
                yield return Watch(SlideShow.Bankruptcy, 0f);
                Saved.StartWeekOver();
            }
            else
            {
                yield return Move(ToFired());
                if (salvage.Loaded) yield return Fired();
            }
            cutscene = false;
            if (mapZones != null) yield return Move(Leave(), true);   // null when a room could not load, which already left
            ending = false;
        }

        IEnumerator ToCompletion()
        {
            yield return Open(office);
            if (!office.Loaded) yield break;
            completion = new Completion(office, Seat(office, office.Floor));
            yield return completion.Load();
            yield return Show(office, Desk);
        }

        IEnumerator ToFired()
        {
            yield return Open(salvage);
            if (!salvage.Loaded) yield break;
            salvage.Find("Clipboard").gameObject.SetActive(false);
            Light spot = salvage.Find<Light>("LightPos_L_Table");
            spot.transform.position = salvage.PlayerSpawn.position + Vector3.up * 0.2f;
            spot.transform.LookAt(salvage.Find("Cassette").GetComponentInChildren<Renderer>().bounds.center);
            spot.spotAngle = FiredSpotAngle;
            spot.innerSpotAngle = FiredSpotAngle * 0.3f;
            spot.intensity *= FiredSpot;
            salvage.LampLevel = 0f;
            yield return Show(salvage, "Cassette");
        }

        IEnumerator Fired()
        {
            AudioSource hum = Voices.Source(salvage.Find("Cassette").gameObject, true);
            Voices.PlayOn(hum, "Sfx", "play7e (2)");
            float over = Voices.EndsAt(Voices.Play("Henry", FiredTape));
            for (float lit = 0f; Time.time < over; lit += Time.deltaTime / FiredFade)
            {
                salvage.LampLevel = FiredLamp * Mathf.Clamp01(lit);
                yield return null;
            }
            hum.Stop();
            Voices.Play("Sfx", "tapeplay");   // stop4
            for (float lit = 1f; lit > 0f; lit -= Time.deltaTime / FiredFade)
            {
                salvage.LampLevel = FiredLamp * lit;
                yield return null;
            }
        }

        IEnumerator ToOffice(bool keep, bool voiced = true)
        {
            LogManager.Info(keep ? "Kept the animatronic" : "Threw the animatronic back into the alley");
            day?.Stop();
            if (!keep) Voices.Play("Sfx", "tapeplay");   // FNAF 6's throw-back plays stop4
            Saved.FinishSalvage(who.Name, keep, shocks);
            // FNAF 6's voice in the dark: the animatronic's own, else the narrator's
            AudioClip voice = !voiced ? null : keep && who.AfterSalvage != null ? Voices.Play(who.Name, who.AfterSalvage) : Voices.Play("Narrator", NothingSalvaged);
            yield return StartNight(Voices.EndsAt(voice));
        }

        // The save's night from its start, with everyone who is in so far. notBefore: stays black until then, for a voice in the dark.
        IEnumerator StartNight(float notBefore = 0f)
        {
            yield return Open(office);
            if (!office.Loaded) yield break;
            // the DEV page can pick another
            string[] hunters = DevTools.Hunter == null ? Saved.Inside.ToArray() : DevTools.Hunter == "" ? new string[0] : new[] { DevTools.Hunter };
            foreach (string name in hunters) yield return Member(name).Load();
            hunters = System.Array.FindAll(hunters, name => Member(name).Loaded);
            yield return new WaitUntil(() => Time.time >= notBefore);
            yield return Show(office, Desk);
            var next = new Night(office, Saved, hunters);
            yield return next.Load();
            night = next;
            LogManager.Info("Night starts in the office");
        }

        // Out of the room the player is in and loads the next; a room that cannot load sends them back to Gorilla Tag.
        IEnumerator Open(Place place)
        {
            Clear();
            yield return place.Load();
            if (!place.Loaded) yield return Leave();
        }

        // Puts the player in a loaded room, facing one of its parts.
        IEnumerator Show(Place place, string lookAt)
        {
            current = place;
            place.Visitor = who;
            place.Tick();
            // also the physics step a room's new colliders need before the player lands on them
            yield return TeleportUtilities.SwitchZones(new[] { GTZone.none }, FarClip);
            Transform spawn = place.PlayerSpawn;
            TeleportUtilities.PutHead(spawn.position, Quaternion.LookRotation((place.Find(lookAt).position - spawn.position).Flat()));
        }

        // The player's head once settled on a room's chair. floor: the height of the animatronic's feet
        Vector3 Seat(Place place, float floor)
        {
            Vector3 seat = place.PlayerSpawn.position;
            seat.y = floor + (place == salvage ? SalvageSeated : OfficeSeated);
            return seat;
        }

        // On the chair, held there until the next move lets go.
        void Sit(float floor)
        {
            TeleportUtilities.Hold();
            TeleportUtilities.PutHead(Seat(current, floor), GTPlayer.Instance.transform.rotation);
        }

        Animatronic Member(string name) => System.Array.Find(cast, a => a.Name == name);

#if DEBUG
        // the DEV page's; each returns what happened, for its feedback line
        public string DevAttack()
        {
            if (Occupied) return "BUSY, TRY AGAIN";
            if (night != null)
            {
                if (!night.DevKill()) return "NOBODY HUNTS TONIGHT";
                Run(Caught());
                return who.Title + " GETS YOU IN THE OFFICE";
            }
            if (!SalvageLive) return "NOBODY TO ATTACK HERE";
            Run(Die());
            return who.Title + " ATTACKS";
        }

        public string DevNextPose()
        {
            if (!SalvageLive) return "ONLY IN THE SALVAGE ROOM";
            if (threat.Advance(who))
            {
                Run(Die());
                return "OUT OF POSES: " + who.Title + " ATTACKS";
            }
            who.CreepOn(float.MaxValue);   // the button shows the pose at once
            return who.Title + " MOVED" + (DevTools.Harmless ? "" : ", NEXT IS THE ATTACK");
        }

        // what the skip button would skip now; "" when there is nothing to
        public string DevSkippable =>
            NightLive ? "NIGHT" :
            !Occupied && minigame != null ? "ROUND" :
            !busy && completion != null ? "ENDING" :
            !Occupied && InPizzeria ? "MORNING" :
            Occupied || current != salvage || clipboard == null ? "" :
            tape != null ? "OPENING" : "SALVAGE";

        public string DevSkip()
        {
            string part = DevSkippable;
            if (part == "") return "NOTHING TO SKIP";
            if (part == "NIGHT") night.DevSkip();
            else if (part == "ROUND") minigame.DevSkip();
            else if (part == "ENDING") completion.Skipped = true;   // on to the certificate
            else if (part == "MORNING") FinishMorning();
            else if (part == "SALVAGE") Run(Move(ToOffice(true, false)));
            else
            {
                // the narrator's intro goes with it
                tape.Stop();
                Saved.FinishOpening();
                Run(Move(StartDay()));
            }
            return part + " SKIPPED";
        }

        // plays the picked one, whoever was kept. Bankruptcy starts the week over, as in the game.
        public string DevEnding()
        {
            if (Occupied) return "BUSY, TRY AGAIN";
            if (current == null) return "ONLY IN THE PIZZERIA";
            Run(End(DevPick));
            return "ENDING: " + DevPick.ToString().ToUpperInvariant();
        }

        public Ending DevPick = Ending.Lorekeeper;

        public string DevMoney()
        {
            Saved.Earn(10000);   // the whole shop and both rooms, in one press
            return "MONEY: $" + Saved.Money;
        }

        public string DevSue()
        {
            if (Occupied || !InPizzeria) return "ONLY IN THE MORNING";
            Saved.Sue();
            Run(Move(StartMorning()));
            return "SUED";
        }

        public string DevFinishTasks()
        {
            if (morning != null)
            {
                DevTools.Story = true;
                return "CANDY CADET'S NEXT WORDS: A STORY";
            }
            if (!NightLive) return "ONLY DURING A NIGHT";
            night.DevFinish();
            return "TASKS DONE";
        }

        bool NightLive => !Occupied && night != null;
        bool SalvageLive => !Occupied && current == salvage && clipboard != null && tape == null && who.Shown;
#endif

        // Out of nowhere, as in FNAF 6, on the side of the vent it got in by: nothing in the office stands between them.
        IEnumerator Caught()
        {
            cutscene = true;
            who = Member(night.KillerName);
            office.Visitor = who;
            Transform spawn = office.PlayerSpawn;
            Vector3 toPlayer = (spawn.position - night.KillerVent).Flat().normalized;
            Vector3 feet = spawn.position - toPlayer * JumpscareDistance;
            feet.y = office.Floor;
            who.Appear(feet, Quaternion.LookRotation(toPlayer), spawn.root.localScale.x);
            // the chair swivels with the player, or its back hides half of what comes from the right
            Vector3 desk = (office.Find(Desk).position - spawn.position).Flat();
            office.Find("Chair").Rotate(Vector3.up, Vector3.SignedAngle(desk, -toPlayer, Vector3.up), Space.World);
            yield return Die();
        }

        void Shocked()
        {
            if (current != salvage || tape != null || Occupied || shocking || Time.time < nextShock) return;
            nextShock = Time.time + ShockCooldown;
            Run(Shock());
        }

        IEnumerator Shock()
        {
            shocking = true;
            yield return null;   // a hand's press comes from inside physics, where Unity refuses the instant deletes the flash needs
            shocks++;
            LogManager.Info("shock " + shocks + ", sound played: " + (Voices.Play("Sfx", "shock") != null));
            bool reset = false;
            for (float t = 0f; t < LampBackBy && current == salvage && !cutscene; t += Time.deltaTime)
            {
                flash.Show(FlashMost * Mathf.Clamp01(1f - t / FlashOut));
                float back = (t - DarkUntil) / (LampBackBy - DarkUntil);
                salvage.LampLevel =
                    t < FlickerUntil ? (Mathf.PerlinNoise(t * FlickersPerSecond, 0.5f) > 0.5f ? 0.6f : 0.1f) :
                    t < DarkUntil ? 0f :
                    back * back;   // slow at first, as the footage's lamp warms up
                if (!reset && t >= FlickerUntil)
                {
                    reset = true;
                    who.Play(Animatronic.Rest);
                    threat.Reset();
                    LogManager.Info("shocked back to the default pose");
                }
                yield return null;
            }
            flash.Show(0f);
            salvage.LampLevel = 1f;
            shocking = false;
        }

        void Attack(bool on)
        {
            attacked = on;
            if (on)
            {
                Voices.Silence();
                if (current == salvage) DesktopView.Watch(who.Position, who.SalvageView, who.SalvageRise);
                else DesktopView.Watch(who.Position, OfficeView);
            }
            else DesktopView.Back();
        }

        IEnumerator Die()
        {
            cutscene = true;
            LogManager.Info(who.Name + " attacks");
            day?.Stop();
            Attack(true);
            // the lunges are aimed at the chair
            Sit(who.Position.y);
            TeleportUtilities.Face(who.Position);
            // for a frame after the turn the player's own gorilla is still where it was, across the view: a red blink hides it
            red.Show(1f);
            yield return null;
            yield return null;
            who.Strike(PlayerUtilities.Head.position, current == salvage ? SalvageLift : 0f);
            Voices.Play("Sfx", "jumpscare");
            for (float t = 0f; t < Scream; t += Time.deltaTime)
            {
                float pulse = 1f - PulseDepth * (0.5f + 0.5f * Mathf.Sin(t * PulsesPerSecond * 2f * Mathf.PI));
                red.Show(RedMost * (t / Scream) * pulse);
                TeleportUtilities.Face(who.Position, LookAway);
                yield return null;
            }
            cutscene = false;
            yield return Move(StartOver());
        }

        // After a death: one of its lines in the black, then the same salvage or night again.
        IEnumerator StartOver()
        {
            red.Show(0f);
            AudioClip line = Voices.PlayRandom(who.Name, night != null ? who.NightDeathLines : who.SalvageDeathLines);
            LogManager.Info("death line: " + (line != null ? line.name : "none"));
            yield return new WaitForSeconds(Voices.Length(line) + AfterLine);
            Attack(false);
            yield return night != null ? StartNight() : StartSalvage();
        }

        IEnumerator Leave()
        {
            yield return TeleportUtilities.SwitchZones(mapZones);
            BlackSky.Restore();
            TeleportUtilities.PutHead(mapHead, mapRotation);
            Clear();
            mapZones = null;
            LogManager.Info("Back to Gorilla Tag");
        }

        // On unload there is no time to wait for a map to load.
        // shortcut: a map with its own scene may not be there yet when the player lands; revisit if reloads happen outside the forest.
        public void Dispose()
        {
            Progress.FinishWriting();   // first, so nothing that goes wrong below can cost the save
            if (mapZones != null && GTPlayer.Instance != null)
            {
                ZoneManagement.SetActiveZones(mapZones);
                TeleportUtilities.PutHead(mapHead, mapRotation);
            }
            BlackSky.Restore();
            DesktopView.Back();
            TeleportUtilities.Release();
            salvageSounds.Dispose();
            officeSounds.Dispose();
            pizzeriaSounds.Dispose();
            lawsuitSounds.Dispose();
            Clear();
            LetGo();
            lampShadow.Dispose();
            fade.Dispose();
            red.Dispose();
            flash.Dispose();
        }

        // Closes the sounds and the animatronics' files.
        public void LetGo()
        {
            Voices.Unload();
            foreach (Animatronic a in cast) a.Unload();
        }

        // Nothing left of the room the player is in.
        void Clear()
        {
            morning?.Dispose();
            morning = null;
            minigame?.Dispose();
            minigame = null;
            night?.Dispose();
            night = null;
            slides?.Dispose();
            slides = null;
            completion?.Dispose();
            completion = null;
            clipboard?.Dispose();
            clipboard = null;
            who?.Hide();
            salvage.Unload();
            office.Unload();
            foreach (Place pizzeria in pizzerias) pizzeria.Unload();
            current = null;
            tape = null;
            day = null;
        }
    }
}
