using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // How the week ends, by who got in: all four, some, nobody. Too much liability risk ends it blacklisted, spending the
    // last money on lawsuits bankrupt. Insanity is a secret on the office computer, open to who owns Egg Baby.
    // FNAF 6's Mediocrity is for never investing in the restaurant; here it is for nobody getting in.
    public enum Ending { Completion, Fired, Mediocrity, Bankruptcy, Blacklisted, Insanity, Lorekeeper }

    // What the player has done, kept between sessions as key=value lines next to the game.
    public sealed class Progress
    {
        public const int LastNight = 6;
        const int StartMoney = 100;       // FNAF 6's
        static readonly int[] CatalogsAt = { 0, 100, 1000, 3000 };   // FNAF 6's: what is spent in the catalogs before each opens
        public static readonly string[] Days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        static readonly int[] RoomCosts = { 250, 1000 };       // FNAF 6's two upgrades
        public static readonly int[] EquipmentCosts = { 500, 500, 900 };   // FNAF 6's, by the task list each speeds up (Night.TaskNames)
        static readonly int[] Markdowns = { 2, 3, 4, 5, 5 };   // what each of the day's five sales divides a price by
        const int BlacklistRisk = 25;   // FNAF 6's is 50; our shop has about half of its risk to buy
        static string FilePath => Path.Combine(Plugin.SaveFolder, "save.txt");
        static string NewPath => Path.Combine(Plugin.SaveFolder, "save-new.txt");
        static string BackupPath => Path.Combine(Plugin.SaveFolder, "save-backup.txt");
        static Task writing = Task.CompletedTask;

        public bool PizzaDone { get; private set; }     // the game before the opening
        public bool OpeningDone { get; private set; }
        public bool SalvagedBefore { get; private set; }   // FNAF 6's Henry intro is for the first salvage only
        public int Night { get; private set; } = 1;
        public List<string> Kept { get; private set; } = new List<string>();   // who the salvages kept so far
        public int Money { get; private set; } = StartMoney;
        public List<string> Owned { get; private set; } = new List<string>();   // what the catalog sold, by Good.Id
        // Good.Number of today's five sales, from FNAF 6's whole catalog, so most are not in the shop; none on day 1.
        int[] sales = new int[0];
        int shocks;   // in the last salvage; not saved, as a day left halfway starts over
        public int Room { get; private set; }   // the pizzeria's upgrades so far, 0 to 2
        // where things stand in the pizzeria, by name: x and z in metres from its middle, then degrees turned
        public Dictionary<string, Vector3> Layout { get; private set; } = new Dictionary<string, Vector3>();
        // who stands on which place of which stage (Floorplan names the places); null until they are given places
        public Dictionary<string, string> OnStage { get; private set; }
        public DayTotals LastDay { get; private set; }   // what the day just over made, until the player has seen it; not saved, the money is
        public Court Court { get; } = new Court();
        readonly Dictionary<string, int> soldAsIs = new Dictionary<string, int>();   // the risk a sale added, by Good.Id
        public List<int> Ads { get; private set; } = new List<int>();   // the sponsors signed, by their day
        public List<int> Equipment { get; private set; } = new List<int>();   // the office computer's upgrades, by task list
        public int MazeRound { get; private set; } = 1;   // of Fruity Maze, the one PLAY starts
        public bool MazeSecret { get; private set; }      // its last round was seen to the end
        int puppetPlays;                                  // of Security Puppet's party
        public bool PuppetSecret { get; private set; }    // what comes after them was seen to the end
        public bool MotoristSecret { get; private set; }  // the way home was driven to its end
        bool AllSecrets => MazeSecret && PuppetSecret && MotoristSecret;
        public bool PuppetSecretNext => puppetPlays >= SecurityPuppet.Plays && !PuppetSecret;
        public bool OfferOpen => Night <= Offer.Pays.Length && !Ads.Contains(Night);
        // who got in by themselves, and the last night they had their chance; FNAF 6 never tells the player
        List<string> sneaked = new List<string>();
        int sneakedFor;
        public bool SneakedIn(string name) => sneaked.Contains(name);
        public IEnumerable<string> Inside => Cast.Week.Where(name => Kept.Contains(name) || sneaked.Contains(name));
        public string Day => Days[Night - 1];
        public int Risk => Owned.Sum(id => Good.Find(id).Risk) + soldAsIs.Values.Sum();
        public Ending Ending => Risk >= BlacklistRisk ? Ending.Blacklisted : Inside.Count() == Cast.Week.Length ? (AllSecrets ? Ending.Lorekeeper : Ending.Completion) : Inside.Any() ? Ending.Fired : Ending.Mediocrity;

        public static Progress Load()
        {
            // only the new one: Write was stopped before its last step
            string path = File.Exists(FilePath) ? FilePath : NewPath;
            if (!File.Exists(path)) return new Progress();
            Progress progress = Read(path) ?? Read(BackupPath) ?? new Progress();
            LogManager.Info("save: night " + progress.Night + ", opening " + (progress.OpeningDone ? "done" : "not seen") + ", kept " + string.Join(",", progress.Kept)
                + ", money " + progress.Money + ", room " + progress.Room + ", owned " + string.Join(",", progress.Owned));
            return progress;
        }

        // null when it is broken
        static Progress Read(string path)
        {
            try
            {
                var progress = new Progress();
                var values = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
                string Text(string key) => values.TryGetValue(key, out string v) ? v : "";
                bool Yes(string key) => Text(key) == "1";
                int Whole(string key, int otherwise) => int.TryParse(Text(key), out int n) ? n : otherwise;
                if (Whole("night", 0) == 0) throw new InvalidDataException("it is empty or cut off");

                progress.PizzaDone = Yes("pizza");
                progress.OpeningDone = Yes("opening");
                progress.SalvagedBefore = Yes("salvaged");
                progress.Night = InWeek(Whole("night", 1));
                // a save from before the list: the days already passed count as kept, not as thrown back
                progress.Kept = (values.ContainsKey("kept") ? List(Text("kept")).Intersect(Cast.Week) : Cast.Week.Take(progress.Night - 1)).ToList();
                progress.Money = Math.Max(0, Whole("money", StartMoney));
                progress.Owned = List(Text("owned")).Intersect(Good.All.Select(g => g.Id)).ToList();
                progress.sales = Numbers(Text("sales")).Take(Markdowns.Length).ToArray();
                progress.Room = Math.Max(0, Math.Min(RoomCosts.Length, Whole("room", 0)));
                if (values.ContainsKey("stage")) progress.OnStage = Entries(Text("stage"), 2).GroupBy(p => p[0]).ToDictionary(p => p.Key, p => p.First()[1]);
                progress.Ads = Numbers(Text("ads")).Where(day => day >= 1 && day <= Offer.Pays.Length).Distinct().ToList();
                progress.Equipment = Numbers(Text("equipment")).Where(list => list >= 0 && list < EquipmentCosts.Length).Distinct().ToList();
                progress.MazeRound = Math.Max(1, Math.Min(FruityMaze.Rounds, Whole("maze", 1)));
                progress.MazeSecret = Yes("mazesecret");
                progress.puppetPlays = Math.Max(0, Whole("puppet", 0));
                progress.PuppetSecret = Yes("puppetsecret");
                progress.MotoristSecret = Yes("motoristsecret");
                progress.sneaked = List(Text("sneaked")).Intersect(Cast.Week).ToList();
                progress.sneakedFor = Whole("sneakedfor", 0);
                progress.Court.Load(Text("suits"), Yes("suitsdone"));
                foreach (string[] p in Entries(Text("risks"), 2))
                    if (progress.Owned.Contains(p[0]) && int.TryParse(p[1], out int added)) progress.soldAsIs[p[0]] = Math.Max(0, added);
                foreach (string[] p in Entries(Text("layout"), 4))
                    if (Number(p[1], out float x) && Number(p[2], out float z) && Number(p[3], out float turned)) progress.Layout[p[0]] = new Vector3(x, z, turned);
                return progress;
            }
            catch (Exception e)
            {
                LogManager.Error("could not read " + Path.GetFileName(path) + ": " + e.Message);
                return null;
            }
        }

        public void FinishPizza()
        {
            PizzaDone = true;
            Save();
        }

        public void FinishOpening()
        {
            OpeningDone = true;
            Save();
        }

        // a day can be played again, so its last outcome counts
        public void FinishSalvage(string name, bool keep, int shocksUsed)
        {
            shocks = shocksUsed;
            SalvagedBefore = true;
            Kept.Remove(name);
            if (keep) Kept.Add(name);
            Save();
        }

        // Moves on to the next night, with the day's money. False after the last one: the save stays on Saturday, so the
        // night and its ending can be played again.
        public bool SurviveNight()
        {
            if (Night == LastNight) return false;
            string who = Cast.Week.ElementAtOrDefault(Night - 1);
            LastDay = new DayTotals(Owned.Where(id => !Waiting(Good.Find(id))), Room, Night == 1, Kept.Contains(who) ? Cast.Pay(who, shocks) : 0);
            Money += LastDay.Revenue;
            LogManager.Info("the day made " + string.Join(", ", LastDay.Lines) + "; money " + Money);
            sales = Markdowns.Select(_ => Random.Range(1, 5) * 100 + Random.Range(1, 16)).ToArray();
            Court.NextDay(Risk);
            LogManager.Info("risk " + Risk + ": " + Court.New + " new lawsuits, " + Court.Suits.Count + " in all");
            Night++;
            Save();
            return true;
        }

        // shortcut: by what is owned at full price, so a sale opens the next one a little early
        public int OpenCatalogs
        {
            get
            {
                int spent = Owned.Sum(id => Good.Find(id).Cost);
                return CatalogsAt.Count(at => spent >= at);
            }
        }

        // the stages in the third catalog are too big for the smaller rooms
        public bool HasRoomFor(Good good) => Room >= good.Room;

        // an owned animatronic with no place on a stage: it is not in the room, and earns nothing, as in FNAF 6
        public bool Waiting(Good good) => good.Weight > 0 && Owned.Contains(good.Id) && OnStage != null && !OnStage.ContainsValue(good.Id);

        // already owned, or a better one is
        public bool SoldOut(Good good) => Owned.Contains(good.Id) || Replaced(good);

        public bool Replaced(Good good) => good.Better != null && SoldOut(Good.Find(good.Better));

        // 1 when it is not on sale; picked twice, the later sale counts, as in FNAF 6
        public int Markdown(Good good)
        {
            int at = Array.LastIndexOf(sales, good.Number);
            return at < 0 ? 1 : Markdowns[at];
        }

        public int Price(Good good) => good.Cost / Markdown(good);

        // the cheaper the sale, the worse its condition
        public int SaleRisk(Good good) => good.Wears ? Markdown(good) - 1 : 0;

        // what it adds, or would at today's price
        public int RiskOf(Good good) => good.Risk + (!Owned.Contains(good.Id) ? SaleRisk(good) : soldAsIs.TryGetValue(good.Id, out int worn) ? worn : 0);

        public bool Buy(Good good)
        {
            if (SoldOut(good) || !HasRoomFor(good) || Money < Price(good)) return false;
            Money -= Price(good);
            Owned.Add(good.Id);
            if (SaleRisk(good) > 0) soldAsIs[good.Id] = SaleRisk(good);
            Save();
            return true;
        }

        public bool BuyEquipment(int list)
        {
            if (Equipment.Contains(list) || Money < EquipmentCosts[list]) return false;
            Money -= EquipmentCosts[list];
            Equipment.Add(list);
            Save();
            return true;
        }

        // 0 when there is no bigger room
        public int NextRoomCost => Room < RoomCosts.Length ? RoomCosts[Room] : 0;

        // The old layout is for the old room: everything finds a new place.
        public bool Upgrade()
        {
            if (NextRoomCost == 0 || Money < NextRoomCost) return false;
            Money -= NextRoomCost;
            Room++;
            Layout.Clear();
            Save();
            return true;
        }

        public void SetLayout(Dictionary<string, Vector3> layout, Dictionary<string, string> onStage)
        {
            Layout = layout;
            OnStage = onStage;
            Save();
        }

        public void SeenLastDay() => LastDay = null;

        public void AcceptOffer()
        {
            if (!OfferOpen) return;
            Money += Offer.Pays[Night - 1];
            Ads.Add(Night);
            Save();
        }

        // FNAF 6's frame 29, as the day's shopping ends: once a night each of the four may slip in, the easier the riskier the pizzeria
        public void LetIn()
        {
            if (sneakedFor == Night) return;
            sneakedFor = Night;
            foreach (string name in Cast.Week.Where(_ => Court.Unlucky(Risk)).Except(Inside).ToList())
            {
                sneaked.Add(name);
                LogManager.Info(name + " sneaked in");
            }
            Save();
        }

        // one more lawsuit now, for testing
        public void Sue()
        {
            Court.Sue();
            Save();
        }

        public void PayLawsuit(Suit suit, Suit.Stamp stamp, int cost)
        {
            suit.Stamped = stamp;
            Money -= cost;
            Save();
        }

        public void FinishLawsuits()
        {
            Court.Finish();
            Save();
        }

        public void Earn(int money)
        {
            Money += money;
            Save();
        }

        // on to the next one; after the last, the first again
        public void FinishMaze()
        {
            if (MazeRound == FruityMaze.Rounds) MazeSecret = true;
            MazeRound = MazeRound % FruityMaze.Rounds + 1;
            Save();
        }

        public void CountPuppet()
        {
            puppetPlays++;
            Save();
        }

        public void FinishPuppet()
        {
            PuppetSecret = true;
            Save();
        }

        public void FinishMotorist()
        {
            MotoristSecret = true;
            Save();
        }

        public void SetNight(int night)
        {
            Night = InWeek(night);
            Save();
        }

        // after going bankrupt: Monday again, without the opening
        public void StartWeekOver()
        {
            Reset();
            FinishOpening();
        }

        public void Reset()
        {
            PizzaDone = false;
            OpeningDone = false;
            Court.Clear();
            soldAsIs.Clear();
            Ads.Clear();
            Equipment.Clear();
            MazeRound = 1;
            MazeSecret = false;
            puppetPlays = 0;
            PuppetSecret = false;
            MotoristSecret = false;
            sneaked.Clear();
            sneakedFor = 0;
            SalvagedBefore = false;
            Night = 1;
            Kept.Clear();
            Money = StartMoney;
            Owned.Clear();
            sales = new int[0];
            Room = 0;
            Layout.Clear();
            OnStage = null;
            LastDay = null;
            Save();
        }

        // how the save writes more than one of something: a,b,c
        static string[] List(string text) => text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        static IEnumerable<int> Numbers(string text) => List(text).Select(v => int.TryParse(v, out int number) ? number : 0);

        // a:1,b:2, each split up; any without all its parts is left out
        internal static IEnumerable<string[]> Entries(string text, int parts) => List(text).Select(e => e.Split(':')).Where(p => p.Length == parts);

        static string Pairs<T>(Dictionary<string, T> all) => string.Join(",", all.Select(p => p.Key + ":" + p.Value));

        static bool Number(string text, out float value) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        static int InWeek(int night) => Math.Max(1, Math.Min(LastNight, night));

        void Save()
        {
            var lines = new List<string>
            {
                "pizza=" + (PizzaDone ? 1 : 0),
                "opening=" + (OpeningDone ? 1 : 0),
                "salvaged=" + (SalvagedBefore ? 1 : 0),
                "kept=" + string.Join(",", Kept),
                "money=" + Money,
                "owned=" + string.Join(",", Owned),
                "sales=" + string.Join(",", sales),
                "room=" + Room,
                "ads=" + string.Join(",", Ads),
                "equipment=" + string.Join(",", Equipment),
                "maze=" + MazeRound,
                "mazesecret=" + (MazeSecret ? 1 : 0),
                "puppet=" + puppetPlays,
                "puppetsecret=" + (PuppetSecret ? 1 : 0),
                "motoristsecret=" + (MotoristSecret ? 1 : 0),
                "sneaked=" + string.Join(",", sneaked),
                "sneakedfor=" + sneakedFor,
                "suits=" + Court.Save(),
                "suitsdone=" + (Court.DoneToday ? 1 : 0),
                "risks=" + Pairs(soldAsIs),
                "layout=" + string.Join(",", Layout.Select(p => string.Format(CultureInfo.InvariantCulture, "{0}:{1:0.###}:{2:0.###}:{3:0.#}", p.Key, p.Value.x, p.Value.y, p.Value.z))),
            };
            if (OnStage != null) lines.Add("stage=" + Pairs(OnStage));
            lines.Add("night=" + Night);   // last, so Read can tell when the end is missing
            byte[] text = Encoding.UTF8.GetBytes(string.Join("\n", lines) + "\n");
            // in the background, one after the other: getting it onto a hard disk takes long enough to drop frames
            writing = writing.ContinueWith(_ => Write(text));
        }

        public static void FinishWriting() => writing.Wait();

        // Never over a good save: a crash or a full disk halfway would lose the whole week.
        static void Write(byte[] text)
        {
            try
            {
                Directory.CreateDirectory(Plugin.SaveFolder);
                using (FileStream file = File.Create(NewPath))
                {
                    file.Write(text, 0, text.Length);
                    file.Flush(true);   // on the disk itself before the old one moves
                }
                if (File.Exists(FilePath))
                {
                    File.Delete(BackupPath);
                    File.Move(FilePath, BackupPath);
                }
                File.Move(NewPath, FilePath);
            }
            catch (Exception e)
            {
                LogManager.Error("could not write the save: " + e.Message);
            }
        }
    }
}
