using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GtagPizzaSim
{
    public static class BundleUtilities
    {
        // Spawn for a model from the mod's folder, models\<name>. Nothing is called back if it is missing.
        public static IEnumerator SpawnModel(string name, Action<AssetBundle, GameObject> done)
        {
            string path = Path.Combine(Plugin.Folder, "models", name.ToLowerInvariant());
            if (File.Exists(path)) yield return Spawn(AssetBundle.LoadFromFileAsync(path), name, done);
            else LogManager.Error(name + " bundle missing: " + path);
        }

        // Waits for a bundle, then copies its prefab into the scene, kept across scene loads. Calls back with nulls if the
        // bundle did not load.
        public static IEnumerator Spawn(AssetBundleCreateRequest load, string prefabName, Action<AssetBundle, GameObject> done)
        {
            yield return load;
            AssetBundle bundle = load.assetBundle;
            if (bundle == null)
            {
                LogManager.Error(prefabName + " bundle did not load");
                done(null, null);
                yield break;
            }
            AssetBundleRequest prefab = bundle.LoadAssetAsync<GameObject>(prefabName);
            yield return prefab;
            GameObject copy = Object.Instantiate((GameObject)prefab.asset);
            Object.DontDestroyOnLoad(copy);
            done(bundle, copy);
        }
    }
}
