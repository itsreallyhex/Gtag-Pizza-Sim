using GtagPizzaSim;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(MelonEntry), PluginInfo.NAME, PluginInfo.Version, "itsreallyhex")]
[assembly: MelonGame("Another Axiom", "Gorilla Tag")]
[assembly: MelonOptionalDependencies("BepInEx")]   // only BepInExEntry needs it
[assembly: HarmonyDontPatchAll]   // PatchHandler does it

namespace GtagPizzaSim
{
    public class MelonEntry : MelonMod
    {
        public override void OnInitializeMelon()
        {
            LogManager.Init(LoggerInstance.Msg, LoggerInstance.Warning, LoggerInstance.Error);
            var on = new GameObject(PluginInfo.NAME);
            Object.DontDestroyOnLoad(on);
            Plugin.StartOn(on);
        }
    }
}
