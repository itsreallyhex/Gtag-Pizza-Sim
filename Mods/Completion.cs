using System.Collections;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's true ending, from its event code (frame 53): Scrap Baby speaks in the dark, Henry cuts in and the computer
    // comes back on, then the place heats up and burns around the player while he speaks.
    public sealed class Completion
    {
        // The whole sound is one track; the times below are where Henry's lines start in it, with the picture the game shows on each.
        const string Track = "ending_full";
        const string Cursor = "cursor";
        const float ScreenOn = 47.1f;
        static readonly (float At, string Picture)[] Screens =
        {
            (ScreenOn, Cursor), (64.8f, "map"), (77.1f, "map empty"), (92f, "map lit"),
            (119.5f, "fire 1"), (126.7f, "fire 2"), (132.9f, "fire 3"), (141.3f, Cursor),
            (148.3f, "cake"), (153.1f, "locked out"), (158.3f, "alley"), (167.7f, "masks"),
        };
        // the older pizzerias, drifting faintly across the wall behind the desk; the game lays them over the whole view
        static readonly (float At, string Picture)[] Memories = { (109f, "memory 1"), (116f, "memory 2"), (167.7f, "memory 3") };
        const float ScreenOffFrom = 172.8f;
        const float ScreenOffFor = 3.5f;
        const float End = 176.8f;   // the last beep, which cuts to black

        const float ScreenFadeIn = 4f;
        const float BlinksPerSecond = 1f;
        const float MemoryFor = 8f;
        const float MemoryMost = 0.4f;
        const float MemoryUp = 0.45f;      // above the seated head, clear of the monitor
        const float WallReach = 4f;
        static readonly Vector2 MemorySize = new Vector2(4.2f, 1.89f);
        const float MemoryDrift = 0.06f;   // metres a second

        // the footage's thermometer reads about the track's seconds, a degree a second, and it burns from 100
        const float CoolHeat = 60f;
        const float BurnFor = 25f;         // seconds from the first glow to the full fire
        const float FireStrength = 3f;
        const float FireRange = 5f;
        static readonly Color FireColor = new Color(1f, 0.28f, 0.04f);
        const float HazeRadius = 2.4f;
        static readonly Color HazeColor = new Color(0.3f, 0.09f, 0.01f);
        // the office's own lights, moved to the floor around the player: ahead and to the right of the way they face
        static readonly (string Light, float Ahead, float Right)[] Fires =
        {
            ("LightPos_L_Bulb", 1.3f, 0f), ("LightPos_L_VentSpill_L", 0.4f, -1.5f), ("LightPos_L_VentSpill_R", 0.4f, 1.5f),
        };
        const float FireHeight = 0.1f;
        const float EmbersPerSecond = 4f;   // FNAF 6's
        const int MostEmbers = 30;

        readonly Material screen = MaterialUtilities.Unlit(Color.black);
        readonly Material memory = MaterialUtilities.Unlit(Color.clear, true);
        readonly Material ember = MaterialUtilities.Unlit(Color.white, true);
        readonly Pictures pictures = new Pictures("Ending");
        readonly Transform memorySheet;
        readonly Vector3 hazeAt;
        readonly Color screenGlowColor;
        readonly Gauge gauge;
        readonly Light screenGlow;
        readonly float screenGlowFull;
        readonly Light[] fires = new Light[Fires.Length];
        readonly AudioSource sound;
        readonly ParticleSystem embers;

        // seat: the player's head. Everything made here goes with the office, but the materials and pictures.
        public Completion(Place office, Vector3 seat)
        {
            Transform crt = office.Find("CRT_Screen");
            Vector3 ahead = -crt.root.forward;   // the desk faces the room's +Z
            Quaternion facing = Quaternion.LookRotation(ahead);
            Vector3 right = facing * Vector3.right;
            Transform glass = Crt.OverGlass("EndingScreen", crt, facing, out Vector2 size);
            MaterialUtilities.Quad(glass, screen, Vector3.zero, size);
            gauge = new Gauge(office.Find("SwitchBox"), facing);

            Vector3 above = seat + Vector3.up * MemoryUp;
            Physics.SyncTransforms();   // the office was placed this frame
            bool wall = Physics.Raycast(above, ahead, out RaycastHit hit, WallReach);
            if (!wall) LogManager.Error("no wall behind the desk for the memories");
            memorySheet = MaterialUtilities.Quad(crt.root.ChildInMetres("EndingMemory", above + ahead * (wall ? hit.distance - 0.03f : WallReach), facing), memory, Vector3.zero, MemorySize);
            LogManager.Info("memories on " + (wall ? hit.collider.name + ", " + hit.distance.ToString("F2") + " m ahead" : "nothing"));

            foreach (Light light in crt.root.GetComponentsInChildren<Light>(true)) light.enabled = false;
            screenGlow = office.Find<Light>("LightPos_L_ScreenGlow");
            screenGlowFull = screenGlow.intensity;
            screenGlowColor = screenGlow.color;
            Vector3 floor = new Vector3(seat.x, crt.root.position.y + FireHeight, seat.z);
            for (int i = 0; i < Fires.Length; i++)
            {
                Light fire = fires[i] = office.Find<Light>(Fires[i].Light);
                fire.transform.position = floor + ahead * Fires[i].Ahead + right * Fires[i].Right;
                fire.color = FireColor;
                fire.range = FireRange;
            }
            hazeAt = floor + ahead;

            ember.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);   // the picture's black adds nothing
            embers = Embers(crt.root.ChildInMetres("EndingEmbers", floor + ahead * 0.7f, Quaternion.identity).gameObject);
            sound = Voices.Source(crt.root.gameObject);
        }

        // the DEV page's: on to the certificate
        public bool Skipped { get; set; }

        // while the view is black, so nothing hitches while it plays
        public IEnumerator Load()
        {
            sound.clip = Voices.Clip("Ending", Track);
            yield return pictures.Load(Screens.Concat(Memories).Select(s => s.Picture).Append("ember"));
            ember.mainTexture = pictures["ember"];
        }

        public IEnumerator Play()
        {
            LogManager.Info("completion: she speaks");
            sound.Play();
            int shown = -1;
            // the sound's own time, so a slow frame never lets the pictures run ahead of it; the clock when it is missing
            for (float t = 0f; t < End && !Skipped; t = sound.clip == null ? t + Time.deltaTime : sound.isPlaying ? sound.time : End)
            {
                while (shown + 1 < Screens.Length && t >= Screens[shown + 1].At)
                {
                    screen.mainTexture = pictures[Screens[++shown].Picture];
                    LogManager.Info("completion: " + Screens[shown].Picture + " at " + t.ToString("F1"));
                }
                Screen(t, shown);
                Memory(t);
                Burn(t);
                yield return null;
            }
            sound.Stop();
            LogManager.Info("completion over");
        }

        void Screen(float t, int shown)
        {
            float level = Mathf.Clamp01((t - ScreenOn) / ScreenFadeIn) * (1f - Mathf.Clamp01((t - ScreenOffFrom) / ScreenOffFor));
            screenGlow.enabled = level > 0f;
            screenGlow.intensity = screenGlowFull * level;
            if (shown >= 0 && Screens[shown].Picture == Cursor) level *= Mathf.Repeat(t * BlinksPerSecond, 1f) < 0.5f ? 1f : 0f;
            // FNAF 6 swaps each picture with a dimmer one; a soft waver, as a hard flicker is unpleasant in VR
            screen.color = Color.white * (level * Waver(0.7f, t * 6f));
        }

        void Memory(float t)
        {
            int now = System.Array.FindLastIndex(Memories, m => t >= m.At);
            float since = now < 0 ? MemoryFor : t - Memories[now].At;
            memorySheet.gameObject.SetActive(since < MemoryFor);
            if (since >= MemoryFor) return;
            memory.mainTexture = pictures[Memories[now].Picture];
            memory.color = new Color(1f, 1f, 1f, MemoryMost * Mathf.Sin(since / MemoryFor * Mathf.PI));
            memorySheet.localPosition = Vector3.left * ((since - MemoryFor / 2f) * MemoryDrift);
        }

        void Burn(float t)
        {
            gauge.Show(Mathf.Max(CoolHeat, t), 0f);
            float burning = Mathf.Clamp01((t - Night.HotHeat) / BurnFor);
            for (int i = 0; i < fires.Length; i++)
            {
                fires[i].enabled = burning > 0f;
                fires[i].intensity = FireStrength * burning * Waver(0.6f, t * 3f, i * 10f);
            }
            Place.Haze(hazeAt, HazeRadius, HazeColor * (burning * Waver(0.8f, t * 2f, 50f)));
            screenGlow.color = Color.Lerp(screenGlowColor, FireColor, burning);
            if (burning > 0f && !embers.isPlaying) embers.Play();
        }

        // a soft flicker between `least` and 1; another lane wavers on its own
        static float Waver(float least, float at, float lane = 0f) => Mathf.Lerp(least, 1f, Mathf.PerlinNoise(at, lane));

        ParticleSystem Embers(GameObject on)
        {
            var system = on.AddComponent<ParticleSystem>();
            system.Stop();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MostEmbers;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;   // else it waits to be seen, and never starts
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = EmbersPerSecond;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // a box sends them along its Z: up
            shape.scale = new Vector3(3f, 2f, 0.1f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.5f;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            on.GetComponent<ParticleSystemRenderer>().sharedMaterial = ember;
            return system;
        }

        public void Dispose()
        {
            gauge.Dispose();
            pictures.Dispose();
            MaterialUtilities.Destroy(screen, memory, ember);
        }
    }
}
