using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // Pictures by name from the mod's folder, kept until Dispose: from pictures\<folder>.bundle, ready made, for a folder with
    // too many to read one by one, or else pictures\<folder>\<name>.jpg, or .png for one with clear parts.
    public sealed class Pictures
    {
        readonly string folder;
        readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();
        AssetBundleCreateRequest bundle;   // null for a folder without one

        public Pictures(string folder)
        {
            this.folder = folder;
        }

        // null if it is not loaded, or was missing
        public Texture2D this[string name] => loaded.TryGetValue(name, out Texture2D p) ? p : null;

        // beyond its edges the picture starts over
        public void Repeat(string name)
        {
            if (this[name] != null) this[name].wrapMode = TextureWrapMode.Repeat;
        }

        public bool Has(string name) => loaded.ContainsKey(name);

        // While the screen is black: a JPG takes about 0.1 s, one a frame.
        public IEnumerator Load(IEnumerable<string> names)
        {
            List<string> left = names.Distinct().Where(n => !Has(n)).ToList();
            string path = Path.Combine(Plugin.Folder, "pictures", folder);
            if (bundle == null && File.Exists(path + ".bundle")) yield return bundle = AssetBundle.LoadFromFileAsync(path + ".bundle");
            if (bundle?.assetBundle != null)
            {
                // all asked for at once, so many come in a frame
                List<AssetBundleRequest> asked = left.Select(n => bundle.assetBundle.LoadAssetAsync<Texture2D>(n)).ToList();
                for (int i = 0; i < left.Count; i++)
                {
                    while (!asked[i].isDone) yield return null;
                    loaded[left[i]] = (Texture2D)asked[i].asset;
                    if (asked[i].asset == null) LogManager.Warn("picture missing: " + folder + "/" + left[i]);
                }
                yield break;
            }
            foreach (string name in left)
            {
                string file = Path.Combine(path, name);
                loaded[name] = Read(File.Exists(file + ".png") ? file + ".png" : file + ".jpg");
                yield return null;
            }
        }

        public void Dispose()
        {
            if (bundle?.assetBundle != null) bundle.assetBundle.Unload(true);
            else MaterialUtilities.Destroy(loaded.Values.ToArray());
        }

        // null, and logged, if it is missing or unreadable
        static Texture2D Read(string path)
        {
            // made as DXT1, so the picture comes out compressed (as DXT5): a quarter of the memory
            var picture = new Texture2D(4, 4, TextureFormat.DXT1, true) { wrapMode = TextureWrapMode.Clamp };
            if (File.Exists(path) && Decode(picture, File.ReadAllBytes(path))) return picture;
            LogManager.Warn("picture missing or unreadable: " + path);
            Object.Destroy(picture);
            return null;
        }

        // by reflection: LoadImage also has a ReadOnlySpan overload, which a .NET 4.8 mod cannot compile against
        static bool Decode(Texture2D picture, byte[] file) =>
            (bool)System.Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
                .GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) })
                .Invoke(null, new object[] { picture, file, true });
    }
}
