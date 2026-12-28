using BepInEx;

namespace GtagPizzaSim
{
    // BepInEx starts the mod here, MelonLoader in MelonEntry. Nothing else may name either loader: only one of them is there.
    [BepInPlugin(PluginInfo.GUID, PluginInfo.NAME, PluginInfo.Version)]
    public class BepInExEntry : BaseUnityPlugin
    {
        void Awake()
        {
            LogManager.Init(Logger.LogInfo, Logger.LogWarning, Logger.LogError);
            Plugin.StartOn(gameObject);
        }
    }
}
