using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // Pictures by name from <game>\GtagPizzaSim\pictures\<folder>\<name>.jpg, kept until Dispose.
    public sealed class Pictures
    {
        readonly string folder;
        readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

        public Pictures(string folder)
        {
            this.folder = folder;
        }

        // null if it is not loaded, or was missing
        public Texture2D this[string name] => loaded.TryGetValue(name, out Texture2D p) ? p : null;

        public bool Has(string name) => loaded.ContainsKey(name);

        // One a frame, while the screen is black: each takes about 0.1 s.
        public IEnumerator Load(IEnumerable<string> names)
        {
            foreach (string name in names.Distinct().Where(n => !Has(n)).ToList())
            {
                loaded[name] = Read(Path.Combine(Plugin.Folder, "pictures", folder, name + ".jpg"));
                yield return null;
            }
        }

        public void Dispose() => MaterialUtilities.Destroy(loaded.Values.ToArray());

        // null, and logged, if it is missing or unreadable
        static Texture2D Read(string path)
        {
            // made as DXT1, so the picture is compressed into it: an eighth of the memory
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
