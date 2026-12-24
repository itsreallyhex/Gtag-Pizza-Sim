using System;
using System.Linq;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // FNAF 6's "night totals" on the sheet in the hand: what the day made, counted up, then a drumroll for the new lawsuits.
    public sealed class Board
    {
        static readonly Rect GreatAt = new Rect(366f, 82f, 188f, 104f);
        static readonly Rect ContinueAt = new Rect(390f, 262f, 140f, 34f);
        static readonly float[] LinesAt = { 70f, 100f, 130f, 160f, 190f, 220f, 249f, 279f };   // the middle of each number
        const float LawsuitsAt = 324f;
        const float NumbersRight = 299f;
        const int FirstMoneyLine = 4;
        const float DrumrollFor = 1.5f;

        readonly Progress saved;
        readonly Sheet sheet;
        readonly Transform root;
        readonly Material board;
        readonly GameObject great;
        readonly CountUp count;
        readonly TextMeshPro lawsuits;
        readonly Action onDone;
        AudioSource drums;
        float drumsEnd;
        bool told;

        public Board(Panel panel, Sheet sheet, Progress saved, Action onDone)
        {
            this.saved = saved;
            this.sheet = sheet;
            this.onDone = onDone;
            root = panel.Root.Child("Summary");
            board = Sheet.Look(sheet.Picture(root, null, Sheet.Page, 0f));
            great = sheet.Picture(root, "great", GreatAt, 0.0005f).gameObject;
            great.SetActive(false);
            panel.Add(new MenuButton(root, panel.Paint(Crt.Line), Sheet.Middle(ContinueAt), ContinueAt.size * Sheet.Metres, "CONTINUE", 0.13f, Continue));
            count = new CountUp(saved.LastDay.Lines, LinesAt.Select(Number).ToArray(), FirstMoneyLine);
            lawsuits = Number(LawsuitsAt);
        }

        public static readonly string[] Pictures = { "summary", "summary_sued" };

        public bool Shows => root.gameObject.activeSelf;

        public void Loaded() => sheet.Set(board, "summary");

        public void Tick()
        {
            count.Tick();
            if (!count.Done || told) return;
            if (drums == null)
            {
                drums = Voices.Source(root.gameObject);
                Voices.PlayOn(drums, "Office", "drumroll1");
                drumsEnd = Time.time + DrumrollFor;
            }
            lawsuits.Show((Random.Range(1, 10) * 10 + Random.Range(0, 10)).ToString());
            if (Time.time >= drumsEnd) Tell();
        }

        TextMeshPro Number(float y) => Sheet.Text(root, new Rect(NumbersRight - 70f, y - 12f, 70f, 24f), 0.12f, TextAlignmentOptions.Right, Color.white, FontStyles.Bold);

        void Tell()
        {
            told = true;
            if (drums != null) drums.Stop();
            int sued = saved.Court.New;
            lawsuits.Show(sued.ToString());
            if (sued > 0) sheet.Set(board, "summary_sued");
            else great.SetActive(true);
            Voices.Play("Office", sued > 0 ? "wah wah wah" : "rimshot");
        }

        // the first press shows all the numbers, the next goes on
        void Continue()
        {
            if (!told)
            {
                count.Finish();
                Tell();
                return;
            }
            saved.SeenLastDay();
            root.gameObject.SetActive(false);
            onDone();
        }
    }
}
