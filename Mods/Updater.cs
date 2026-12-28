using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GtagPizzaSim
{
    // Compares the mod's folder with the newest release and, once the player says so, gets what is new, missing or broken.
    // The release is only the zip: its index has every file's size and checksum, and single files are read out of it.
    public static class Updater
    {
        public enum Step { Idle, Looking, Offered, Getting, Got, Done, Failed, Ready }   // Ready: all here, no restart needed

        sealed class Entry
        {
            public string Name;        // from the mod's folder
            public uint Crc;
            public int Size, Packed;   // Packed: in the zip
            public long Start, End;    // in the zip, with its header
            public long Length => End - Start;
        }

        const string DllName = "GtagPizzaSim.dll";
        const string Root = "GtagPizzaSim/";   // the zip's one folder
        const int AtOnce = 8 << 20;            // bytes in one request, files side by side in the zip together: what a lost connection costs
        const int Timeout = 20000;

        const string Releases = "https://github.com/itsreallyhex/Gtag-Pizza-Sim/releases/";
#if MONKEFORGE
        // MonkeForge gets the DLL alone and does its updates: this only gets the files that belong to it
        public static readonly bool OnlyFiles = true;
        static string from = Releases + "download/v" + PluginInfo.Version + "/GtagPizzaSim.zip";
#else
        public static readonly bool OnlyFiles = false;
        // the newest release's zip; "" keeps all this off
        static string from = Releases + "latest/download/GtagPizzaSim.zip";
#endif
        static readonly uint[] crcTable = Enumerable.Range(0, 256).Select(CrcOfByte).ToArray();
        static volatile Step step;
        static List<Entry> wanted = new List<Entry>();
        static long size, got;   // bytes to get, and here already

        public static Step Now => step;
        public static bool CanFetch => step == Step.Offered || step == Step.Failed;
        public static bool Busy => step >= Step.Getting && step <= Step.Done;   // Done: until the game is restarted
        public static string Size => Math.Max(1, size - got >> 20) + " MB";   // still to get
        public static int Percent => (int)(100 * got / Math.Max(1, size));

        // Not in plugins: a DLL left there half-done would be loaded.
        static string Waiting => Path.Combine(Plugin.SaveFolder, "update");

        static string Old => Plugin.Dll + ".old";

        public static void Look()
        {
            if (from == "" || Plugin.Dll == "" || step != Step.Idle && step != Step.Ready) return;
            Run(Step.Looking, Step.Idle, () =>
            {
                File.Delete(Old);
                wanted = Wanted();
                if (wanted.Count == 0)
                {
                    if (Directory.Exists(Waiting)) Directory.Delete(Waiting, true);
                    return Step.Idle;
                }
                List<Entry> left = Left();
                LogManager.Info("update: " + Size + ", " + string.Join(", ", left.Select(e => e.Name)));
                return Step.Offered;
            });
        }

        public static void Fetch()
        {
            if (step == Step.Idle) Look();   // it could not look before
            if (!CanFetch) return;
            Run(Step.Getting, Step.Failed, () =>
            {
                // again: a newer release may be out by now, and a try that stopped halfway may have put some in place
                wanted = Wanted();
                List<Entry> left = Left();
                for (int i = 0, next; i < left.Count; i = next)
                {
                    next = i + 1;
                    while (next < left.Count && left[next].Start == left[next - 1].End && left[next].End - left[i].Start <= AtOnce) next++;
                    byte[] part = Get(left[i].Start, left[next - 1].End - 1, out _);
                    foreach (Entry e in left.GetRange(i, next - i)) Unpack(e, part, (int)(e.Start - left[i].Start));
                }
                return Step.Got;
            });
        }

        // What the release has and the mod's folder doesn't.
        static List<Entry> Wanted()
        {
            List<Entry> all = Index();
            if (OnlyFiles || Ahead()) all.RemoveAll(e => e.Name == DllName);
            // a new release always has a new DLL; without one, sizes are enough and nothing has to be read
            bool newer = all.Any(e => e.Name == DllName && !Same(e, PathOf(e), true));
            return all.Where(e => !Same(e, PathOf(e), newer)).ToList();
        }

        // Is this build newer than the newest release? That one's address has its version in it, and "latest" leads there.
        static bool Ahead()
        {
            var request = (HttpWebRequest)WebRequest.Create(from);
            request.Method = "HEAD";
            request.Timeout = Timeout;
            request.AllowAutoRedirect = false;
            using (WebResponse answer = request.GetResponse())
            {
                Match release = Regex.Match(answer.Headers["Location"] ?? "", @"/v(\d+\.\d+\.\d+)/");
                return release.Success && new Version(PluginInfo.Version) > new Version(release.Groups[1].Value);
            }
        }

        // What didn't come yet: a file that came whole is kept, also after a restart of the game.
        static List<Entry> Left()
        {
            List<Entry> left = wanted.Where(e => !Same(e, Downloaded(e), true)).ToList();
            size = wanted.Sum(e => e.Length);
            got = size - left.Sum(e => e.Length);
            return left;
        }

        // On the main thread. letGo: closes the mod's open files, or they can't be replaced
        public static void PutInPlace(Action letGo)
        {
            try
            {
                letGo();
                // the DLL last: if this stops halfway, the old one offers the rest again next time
                foreach (Entry e in wanted.OrderBy(e => e.Name == DllName))
                {
                    string to = WithFolder(PathOf(e));
                    if (e.Name == DllName)
                    {
                        File.Delete(Old);
                        File.Move(to, Old);   // in use, so it can only be renamed
                    }
                    else File.Delete(to);
                    File.Move(Downloaded(e), to);
                }
                // only a new DLL needs a restart: the other files are read when the game starts
                bool restart = wanted.Any(e => e.Name == DllName);
                step = restart ? Step.Done : ModFiles.Missing() == "" ? Step.Ready : Step.Idle;
                LogManager.Info("update: done" + (restart ? ", the game has to be restarted" : ""));
            }
            catch (Exception e)
            {
                if (!File.Exists(Plugin.Dll) && File.Exists(Old)) File.Move(Old, Plugin.Dll);
                LogManager.Error("update: " + e);
                step = Step.Failed;
            }
        }

        static void Run(Step meanwhile, Step failed, Func<Step> work)
        {
            step = meanwhile;
            Task.Run(() =>
            {
                try
                {
                    step = work();
                }
                catch (Exception e)
                {
                    LogManager.Warn("update: " + e.Message);
                    step = failed;
                }
            });
        }

        static string Downloaded(Entry e) => Path.Combine(Waiting, e.Name);

        static string PathOf(Entry e) => e.Name == DllName ? Plugin.Dll : Path.Combine(Plugin.Folder, e.Name);

        // makes the folder it goes in, if there is none
        static string WithFolder(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return path;
        }

        static bool Same(Entry e, string path, bool inside)
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length != e.Size) return false;
            if (!inside) return true;
            using (Stream stream = file.OpenRead()) return Crc(stream) == e.Crc;
        }

        // The zip's index is at its end, found through its last 22 bytes. The numbers are the zip format's own places.
        static List<Entry> Index()
        {
            Get(0, 0, out long length);
            byte[] end = Get(length - 22, length - 1, out _);
            if (Four(end, 0) != 0x06054B50) throw new InvalidDataException("no zip index at " + from);
            uint start = Four(end, 16);
            byte[] index = Get(start, start + Four(end, 12) - 1, out _);

            var all = new List<Entry>();
            for (int at = 0, next; at < index.Length; at = next)
            {
                int nameLength = Two(index, at + 28);
                next = at + 46 + nameLength + Two(index, at + 30) + Two(index, at + 32);
                string name = Encoding.UTF8.GetString(index, at + 46, nameLength);
                var e = new Entry
                {
                    Name = name.StartsWith(Root) ? name.Substring(Root.Length).Replace('/', '\\') : "",
                    Crc = Four(index, at + 16),
                    Packed = (int)Four(index, at + 20),
                    Size = (int)Four(index, at + 24),
                    Start = Four(index, at + 42),
                };
                // nothing may land outside the mod's folder
                if (!Path.GetFullPath(Path.Combine(Plugin.Folder, e.Name)).StartsWith(Plugin.Folder + "\\")) throw new InvalidDataException("not the mod's: " + name);
                all.Add(e);
            }
            all = all.OrderBy(e => e.Start).ToList();
            for (int i = 0; i < all.Count; i++) all[i].End = i + 1 < all.Count ? all[i + 1].Start : start;
            return all;
        }

        static void Unpack(Entry e, byte[] part, int at)
        {
            var file = new byte[e.Size];
            int data = at + 30 + Two(part, at + 26) + Two(part, at + 28);
            using (var inflate = new DeflateStream(new MemoryStream(part, data, e.Packed), CompressionMode.Decompress)) Fill(file, inflate);
            if (Crc(new MemoryStream(file)) != e.Crc) throw new InvalidDataException(e.Name + " came broken");
            File.WriteAllBytes(WithFolder(Downloaded(e)), file);
        }

        static byte[] Get(long first, long last, out long length)
        {
            var request = (HttpWebRequest)WebRequest.Create(from);
            request.Timeout = request.ReadWriteTimeout = Timeout;
            request.AddRange(first, last);
            using (var answer = (HttpWebResponse)request.GetResponse())
            using (Stream stream = answer.GetResponseStream())
            {
                if (answer.StatusCode != HttpStatusCode.PartialContent) throw new WebException("no parts of files from " + from);
                length = long.Parse(answer.Headers["Content-Range"].Split('/')[1]);
                var bytes = new byte[last - first + 1];
                Fill(bytes, stream, n => got += n);
                return bytes;
            }
        }

        static void Fill(byte[] bytes, Stream stream, Action<int> read = null)
        {
            for (int at = 0, n; at < bytes.Length; at += n)
            {
                n = stream.Read(bytes, at, Math.Min(bytes.Length - at, 1 << 16));
                if (n == 0) throw new EndOfStreamException("it stopped halfway");
                read?.Invoke(n);
            }
        }

        static uint Crc(Stream bytes)
        {
            uint c = uint.MaxValue;
            var some = new byte[1 << 16];
            for (int n; (n = bytes.Read(some, 0, some.Length)) > 0;)
                for (int i = 0; i < n; i++) c = crcTable[(c ^ some[i]) & 0xFF] ^ (c >> 8);
            return ~c;
        }

        static uint CrcOfByte(int b)
        {
            uint c = (uint)b;
            for (int bit = 0; bit < 8; bit++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            return c;
        }

        static int Two(byte[] b, int at) => BitConverter.ToUInt16(b, at);

        static uint Four(byte[] b, int at) => BitConverter.ToUInt32(b, at);
    }
}
