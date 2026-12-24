using System;
using System.Collections;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's sponsors: one offer a day in blueprint mode, up to Friday. The money comes at once; the ad then pops up on the
    // office's computer once every night of the week.
    public sealed class Offer
    {
        public static readonly int[] Pays = { 250, 500, 1000, 2500, 5000 };   // by day
        static readonly Rect ButtonAt = new Rect(398f, 13f, 114f, 21f);
        static readonly Rect AcceptAt = new Rect(353f, 233f, 187f, 54f);
        static readonly Rect NoAt = new Rect(388f, 300f, 117f, 34f);

        readonly Progress saved;
        readonly Sheet sheet;
        readonly GameObject blueprint;
        readonly GameObject button;
        readonly GameObject contract;

        public Offer(Panel panel, Transform blueprint, Progress saved)
        {
            this.saved = saved;
            this.blueprint = blueprint.gameObject;
            sheet = new Sheet(panel, "Sponsor");
            button = sheet.Button(blueprint, "button", ButtonAt, () => Show(true));
            Transform root = panel.Root.Child("Offer");
            contract = root.gameObject;
            sheet.Picture(root, "offer_" + saved.Night, Sheet.Page, 0f);
            sheet.Button(root, null, AcceptAt, Accept);
            sheet.Button(root, null, NoAt, () => Show(false));
            contract.SetActive(false);
        }

        public bool Shows => contract.activeSelf;

        public IEnumerator Load() => sheet.Load(new string[0]);

        public void Dispose() => sheet.Dispose();

        void Show(bool on)
        {
            Voices.Play("Sfx", "pageturn1");
            Swap(on);
        }

        void Swap(bool on)
        {
            contract.SetActive(on);
            blueprint.SetActive(!on);
        }

        void Accept()
        {
            saved.AcceptOffer();
            LogManager.Info("sponsor " + saved.Night + " signed, money " + saved.Money);
            Voices.Play("Sfx", "twinkle05");
            button.SetActive(false);
            Swap(false);
        }
    }
}
