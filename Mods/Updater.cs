using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace GtagPizzaSim
{
    // Compares the mod's folder with the newest release and, once the player says so, gets what is new, missing or broken.
    // The release is only the zip: its index has every file's size and checksum, and single files are read out of it.
    public static class Updater
    {
        public enum Step { Idle, Looking, Offered, Getting, Got, Done, Failed }

        sealed class Entry
        {
            public string Name;        // from the mod's folder
            public uint Crc;
            public int Size, Packed;   // Packed: in the zip
            public long Start, End;    // in the zip, with its header
        }

        const string DllName = "GtagPizzaSim.dll";
        const string Root = "GtagPizzaSim/";   // the zip's one folder
        const int AtOnce = 32 << 20;           // files side by side in the zip come in one request, up to this many bytes
        const int Timeout = 20000;

        const string Releases = "https://github.com/itsreallyhex/Gtag-Pizza-Sim/releases/";
#if MONKEFORGE
        // MonkeForge gets the DLL alone and does its updates: this only gets the files that belong to it
        public const string Verb = "DOWNLOAD";
        static string from = Releases + "download/v" + PluginInfo.Version + "/GtagPizzaSim.zip";
#else
        public const string Verb = "UPDATE";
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
        public static string Size => Math.Max(1, size >> 20) + " MB";
        public static int Percent => (int)(100 * got / size);

        // Not in plugins: a DLL left there half-done would be loaded.
        static string Waiting => Path.Combine(Plugin.SaveFolder, "update");

        static string Old => Plugin.Dll + ".old";

        public static void Look()
        {
            if (from == "" || Plugin.Dll == "" || step != Step.Idle) return;
            Run(Step.Looking, Step.Idle, () =>
            {
                File.Delete(Old);
                if (Directory.Exists(Waiting)) Directory.Delete(Waiting, true);
                List<Entry> all = Index();
#if MONKEFORGE
                all.RemoveAll(e => e.Name == DllName);
#endif
                // a new release always has a new DLL; without one, sizes are enough and nothing has to be read
                bool newer = all.Any(e => e.Name == DllName && !Same(e, true));
                wanted = all.Where(e => !Same(e, newer)).ToList();
                size = wanted.Sum(e => e.End - e.Start);
                if (wanted.Count > 0) LogManager.Info("update: " + Size + ", " + string.Join(", ", wanted.Select(e => e.Name)));
                return wanted.Count > 0 ? Step.Offered : Step.Idle;
            });
        }

        public static void Fetch()
        {
            if (!CanFetch) return;
            Run(Step.Getting, Step.Failed, () =>
            {
                got = 0;
                for (int i = 0, next; i < wanted.Count; i = next)
                {
                    next = i + 1;
                    while (next < wanted.Count && wanted[next].Start == wanted[next - 1].End && wanted[next].End - wanted[i].Start <= AtOnce) next++;
                    byte[] part = Get(wanted[i].Start, wanted[next - 1].End - 1, out _);
                    foreach (Entry e in wanted.GetRange(i, next - i)) Unpack(e, part, (int)(e.Start - wanted[i].Start));
                }
                return Step.Got;
            });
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
                    File.Move(Path.Combine(Waiting, e.Name), to);
                }
                step = Step.Done;
                LogManager.Info("update: done, the game has to be restarted");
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

        static string PathOf(Entry e) => e.Name == DllName ? Plugin.Dll : Path.Combine(Plugin.Folder, e.Name);

        // makes the folder it goes in, if there is none
        static string WithFolder(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return path;
        }

        static bool Same(Entry e, bool inside)
        {
            var file = new FileInfo(PathOf(e));
            return file.Exists && file.Length == e.Size && (!inside || Crc(File.ReadAllBytes(file.FullName)) == e.Crc);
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
            if (Crc(file) != e.Crc) throw new InvalidDataException(e.Name + " came broken");
            File.WriteAllBytes(WithFolder(Path.Combine(Waiting, e.Name)), file);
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

        static uint Crc(byte[] bytes)
        {
            uint c = uint.MaxValue;
            foreach (byte b in bytes) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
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
