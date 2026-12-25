using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // One lawsuit. How bad it is, 1 to 10, sets what it costs and is also which of FNAF 6's papers it is.
    public sealed class Suit
    {
        public enum Stamp { Open, Settled, Pending, Won }

        public readonly int Severity;
        public Stamp Stamped;

        public Suit(int severity)
        {
            Severity = severity;
        }

        public int SettleCost => Severity * 100;
        public int LegalFees => Severity * 50 + 25;
    }

    // FNAF 6's "legal trouble" (its frame 3): the riskier what is owned, the more lawsuits. Settling ends one; paying the legal
    // fees only puts it off until the next day, when it may be won if nobody new sues.
    public sealed class Court
    {
        public const int Worst = 10;
        const int MostNew = 3;       // in a day
        const int RiskSides = 50;
        const int WinChance = 5;     // one in this many

        public List<Suit> Suits { get; } = new List<Suit>();
        public bool DoneToday { get; private set; } = true;   // the player has been through the papers
        public int New { get; private set; }                  // since yesterday, for the morning's board; not saved

        public bool AllStamped => Suits.All(s => s.Stamped != Suit.Stamp.Open);

        // FNAF 6's roll against the liability risk: sure to go wrong at 50
        public static bool Unlucky(int risk) => Random.Range(0, RiskSides) < risk;

        public void NextDay(int risk)
        {
            DoneToday = Suits.Count == 0;
            foreach (Suit s in Suits)
                if (s.Stamped == Suit.Stamp.Pending) s.Stamped = Suit.Stamp.Open;
            New = Enumerable.Range(0, MostNew).Count(_ => Unlucky(risk));
            if (New == 0)
                foreach (Suit s in Suits)
                    if (s.Stamped == Suit.Stamp.Open && Random.Range(0, WinChance) == 0) s.Stamped = Suit.Stamp.Won;
            for (int i = 0; i < New; i++) Sue();
        }

        public void Sue()
        {
            Suits.Add(new Suit(Random.Range(1, Worst + 1)));
            DoneToday = false;
        }

        // the papers stay until every one of them is settled or won
        public void Finish()
        {
            DoneToday = true;
            if (Suits.All(s => s.Stamped != Suit.Stamp.Pending)) Suits.Clear();
        }

        public void Clear()
        {
            Suits.Clear();
            DoneToday = true;
            New = 0;
        }

        // severity:stamp, one for each
        public string Save() => string.Join(",", Suits.Select(s => s.Severity + ":" + (int)s.Stamped));

        public void Load(string text, bool doneToday)
        {
            Clear();
            foreach (string[] p in Progress.Entries(text, 2))
                if (int.TryParse(p[0], out int severity) && int.TryParse(p[1], out int stamp) && severity >= 1 && severity <= Worst && stamp >= 0 && stamp <= (int)Suit.Stamp.Won)
                    Suits.Add(new Suit(severity) { Stamped = (Suit.Stamp)stamp });
            DoneToday = doneToday || Suits.Count == 0;
        }
    }
}
