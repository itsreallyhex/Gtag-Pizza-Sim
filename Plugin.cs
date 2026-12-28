using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace GtagPizzaSim
{
    // The mod itself, whichever loader started it (BepInExEntry, MelonEntry).
    public class Plugin : MonoBehaviour
    {
        const float LookForForestEvery = 1f;

        public static Plugin Instance { get; private set; }

        // "" when ScriptEngine loaded it, from memory
        public static readonly string Dll = typeof(Plugin).Assembly.Location;

        // next to the game, so replacing the mod's folder never takes the save with it
        public static readonly string SaveFolder = Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName), "GtagPizzaSim");

        // the mod's sounds, models and pictures: beside its DLL if they came with it, as in the zip. A DLL alone may be
        // straight in plugins or Mods, so its files go in SaveFolder.
        public static readonly string Folder = Dll != "" && ModFiles.AnyIn(Path.GetDirectoryName(Dll)) ? Path.GetDirectoryName(Dll) : SaveFolder;

        public static bool DllAlone => Dll != "" && Folder == SaveFolder;

        readonly Game game = new Game();
        readonly Pointer pointer = new Pointer();
        readonly WristMenu menu = new WristMenu();
        ModButton startButton;
        float nextLook;
        bool ready;

        // The DLL can be in the game twice (plugins and scripts, or one per loader): only the first one runs.
        public static void StartOn(GameObject on)
        {
            if (AppDomain.CurrentDomain.GetData(PluginInfo.GUID) != null)
            {
                LogManager.Warn("not started: another copy of the DLL runs already");
                return;
            }
            AppDomain.CurrentDomain.SetData(PluginInfo.GUID, true);
            on.AddComponent<Plugin>();
        }

        void Awake()
        {
            Instance = this;
            PatchHandler.PatchAll();
            GorillaTagger.OnPlayerSpawned(OnReady);
        }

        void OnDestroy()
        {
            game.Dispose();
            menu.Dispose();
            pointer.Dispose();
            if (startButton != null) Destroy(startButton.gameObject);
            PatchHandler.UnpatchAll();
            AppDomain.CurrentDomain.SetData(PluginInfo.GUID, null);   // ScriptEngine loads the next build into the same game
        }

        // The game does not catch errors here: one would stop its own player setup.
        void OnReady()
        {
            try
            {
                ready = true;
                LogManager.Info(PluginInfo.NAME + " " + PluginInfo.Version + " ready");
            }
            catch (Exception e)
            {
                LogManager.Error(e.ToString());
            }
        }

        void Update()
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            if (!ready || !GorillaTagger.hasInstance || poller == null) return;

            bool menuOpen = menu.Tick(poller, pointer, game, startButton);
            game.Tick(poller, menuOpen ? null : pointer);
            pointer.HideIfIdle();

            // the forest can be unloaded and loaded again, taking the button with it
            if (startButton == null && Time.time >= nextLook)
            {
                nextLook = Time.time + LookForForestEvery;
                startButton = StartButton.TryCreate(game.Enter, game.LetGo);
            }
        }

        void LateUpdate()
        {
            if (ready && GorillaTagger.hasInstance) game.LateTick();
        }
    }
}
