using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's "legal trouble" on the sheet in the hand, before the shop: each lawsuit is settled, or put off by paying the legal
    // fees, while Helpy writes at his desk. Whoever spends their last money on it goes bankrupt.
    public sealed class Papers
    {
        static readonly Rect HelpyAt = new Rect(0f, 104f, 353f, 220f);
        static readonly Rect PaperAt = new Rect(360f, 6f, 268f, 318f);
        static readonly Rect SettleAt = new Rect(8f, 10f, 344f, 46f);
        static readonly Rect FeesAt = new Rect(8f, 60f, 344f, 48f);
        static readonly Rect NextAt = new Rect(362f, 329f, 100f, 27f);
        static readonly Rect CountAt = new Rect(466f, 329f, 58f, 27f);
        static readonly Rect DoneAt = new Rect(528f, 328f, 100f, 29f);
        static readonly Rect MoneyAt = new Rect(30f, 329f, 86f, 25f);
        const float CostRight = 334f;
        const float WritesPerSecond = 15f;
        const float FlashFor = 0.1f;
        const float BrokeFor = 3f;   // FNAF 6's, from the sound to its ending

        readonly Progress saved;
        readonly Sheet sheet;
        readonly Transform root;
        readonly Action onDone;
        readonly Action onBankrupt;
        readonly Material helpy, paper;
        readonly GameObject paperShown, settle, fees, next, done;
        readonly TextMeshPro settleCost, legalFees, count, money;
        int at;
        float brokeAt;

        public Papers(Panel panel, Progress saved, Action onDone, Action onBankrupt)
        {
            this.saved = saved;
            this.onDone = onDone;
            this.onBankrupt = onBankrupt;
            sheet = new Sheet(panel, "Legal");
            root = panel.Root.Child("Papers");
            sheet.Picture(root, "sheet", Sheet.Page, 0f);
            helpy = Sheet.Look(sheet.Picture(root, null, HelpyAt, 0.0003f));
            Transform picture = sheet.Picture(root, null, PaperAt, 0.0005f);
            paper = Sheet.Look(picture);
            paperShown = picture.gameObject;
            settle = sheet.Button(root, "settle", SettleAt, () => Pay(Suit.Stamp.Settled, Shown.SettleCost, "stamp1"));
            fees = sheet.Button(root, "fees", FeesAt, () => Pay(Suit.Stamp.Pending, Shown.LegalFees, "stamp2"));
            next = sheet.Button(root, "next", NextAt, () => Turn(at + 1));
            done = sheet.Button(root, "done", DoneAt, Done);
            settleCost = Cost(settle.transform, SettleAt);
            legalFees = Cost(fees.transform, FeesAt);
            count = Sheet.Text(root, CountAt, 0.1f, TextAlignmentOptions.Center, Color.white);
            money = Sheet.Text(root, MoneyAt, 0.13f, TextAlignmentOptions.Right, Color.white, FontStyles.Bold);
            root.gameObject.SetActive(false);
        }

        public bool Shows => root.gameObject.activeSelf;
        public bool Broke { get; private set; }   // the music stops

        Suit Shown => saved.Court.Suits[at];

        public IEnumerator Load()
        {
            yield return sheet.Load(new[] { "helpy_0", "helpy_1", "helpy_broke" }
                .Concat(saved.Court.Suits.SelectMany(s => Enum.GetValues(typeof(Suit.Stamp)).Cast<Suit.Stamp>().Select(stamp => Name(s, stamp)))));
            if (Shows) Refresh();
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            Turn(0);
        }

        public void Tick(string moneyLeft)
        {
            sheet.Set(helpy, Broke ? "helpy_broke" : "helpy_" + (int)(Time.time * WritesPerSecond) % 2);
            money.Show(moneyLeft);
            if (!Broke) return;
            money.enabled = Mathf.Repeat(Time.time, FlashFor * 2f) < FlashFor;
            if (Time.time >= brokeAt + BrokeFor) onBankrupt();
        }

        public void Dispose() => sheet.Dispose();

        static string Name(Suit suit, Suit.Stamp stamp) => "page_" + suit.Severity + "_" + stamp.ToString().ToLowerInvariant();

        // over the button's own "$"
        static TextMeshPro Cost(Transform button, Rect on)
        {
            TextMeshPro text = Sheet.Text(button, new Rect(CostRight - 90f, on.y, 90f, on.height), 0.17f, TextAlignmentOptions.Right, Color.white);
            text.transform.localPosition -= (Vector3)Sheet.Middle(on);
            return text;
        }

        void Turn(int to)
        {
            at = to % saved.Court.Suits.Count;
            Voices.Play("Sfx", "pageturn1");
            Refresh();
        }

        void Refresh()
        {
            bool open = Shown.Stamped == Suit.Stamp.Open;
            sheet.Set(paper, Name(Shown, Shown.Stamped));
            settle.SetActive(open);
            fees.SetActive(open);
            settleCost.Show(Shown.SettleCost.ToString());
            legalFees.Show(Shown.LegalFees.ToString());
            next.SetActive(saved.Court.Suits.Count > 1);
            count.Show((at + 1) + " of " + saved.Court.Suits.Count);
            done.SetActive(saved.Court.AllStamped);
        }

        // more than there is can be spent, as in FNAF 6
        void Pay(Suit.Stamp stamp, int cost, string sound)
        {
            saved.PayLawsuit(Shown, stamp, cost);
            LogManager.Info("lawsuit " + Shown.Severity + " " + stamp + " for " + cost + ", " + saved.Money + " left");
            Voices.Play("Sfx", sound);
            Refresh();
            if (saved.Money > 0) return;
            LogManager.Info("bankrupt");
            Broke = true;
            brokeAt = Time.time;
            foreach (GameObject gone in new[] { paperShown, settle, fees, next, done, count.gameObject }) gone.SetActive(false);
            Voices.Play("Sfx", "bankrupt");
        }

        void Done()
        {
            saved.FinishLawsuits();
            root.gameObject.SetActive(false);
            onDone();
        }
    }
}
