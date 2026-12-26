using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GtagPizzaSim
{
    // What the mod reads: files inside its DLL, and the ones in its folder.
    public static class ModFiles
    {
        const int NamesAtMost = 4;

        public static byte[] Resource(string name)
        {
            using (Stream stream = typeof(ModFiles).Assembly.GetManifestResourceStream(name))
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        // files.txt is the csproj's list of what the mod needs
        static string[] Names => Encoding.UTF8.GetString(Resource("files.txt")).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        public static bool AnyIn(string folder) => Names.Any(f => File.Exists(Path.Combine(folder, f)));

        // For the player to read; "" if all is there.
        public static string Missing()
        {
            List<string> gone = Names.Where(f => !File.Exists(Path.Combine(Plugin.Folder, f))).ToList();
            if (gone.Count == 0) return "";
            LogManager.Warn("missing files: " + string.Join(", ", gone));
            IEnumerable<string> what = gone.Count <= NamesAtMost ? gone : gone.GroupBy(f => f.Split('\\')[0]).Select(g => g.Count() + " in " + g.Key);
            return (gone.Count == 1 ? "1 FILE IS" : gone.Count + " FILES ARE") + " MISSING\n" + string.Join("\n", what).Replace('\\', '/');   // a label reads \t as a tab
        }
    }
}
