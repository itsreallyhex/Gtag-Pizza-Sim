using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace GtagPizzaSim
{
    [BepInPlugin(PluginInfo.GUID, PluginInfo.NAME, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        const float LookForForestEvery = 1f;

        public static Plugin Instance { get; private set; }

        // "" when ScriptEngine loaded it, from memory
        public static readonly string Dll = typeof(Plugin).Assembly.Location;

        // the mod's sounds, models and pictures: beside its DLL if they came with it, as in the zip. A DLL alone may be
        // straight in plugins, so its files go in SaveFolder.
        public static readonly string Folder = Dll != "" && ModFiles.AnyIn(Path.GetDirectoryName(Dll)) ? Path.GetDirectoryName(Dll) : SaveFolder;

        public static bool DllAlone => Dll != "" && Folder == SaveFolder;

        // next to the game, so replacing the mod's folder never takes the save with it
        public static string SaveFolder => Path.Combine(Paths.GameRootPath, "GtagPizzaSim");

        readonly Game game = new Game();
        readonly Pointer pointer = new Pointer();
        readonly WristMenu menu = new WristMenu();
        ModButton startButton;
        float nextLook;
        bool ready;

        void Awake()
        {
            Instance = this;
            LogManager.Init(Logger);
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
