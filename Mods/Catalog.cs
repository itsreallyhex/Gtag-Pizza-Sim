using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's catalog as a sheet in the left hand, used with the right hand's pointer: what the day before made, then buy, or go
    // to blueprint mode, where the sheet says how to move things. The pictures are pieces of its page; places are in the Sheet's frame.
    public sealed class Catalog
    {
        static readonly Vector3 HandOffset = new Vector3(0.06f, 0f, -0.02f);   // metres. shortcut: a guess, tune it in VR
        static readonly Rect DayAt = new Rect(258f, 12f, 98f, 26f);
        static readonly Rect ItemAt = new Rect(286f, 50f, 246f, 244f);
        static readonly Rect TabsAt = new Rect(20f, 48f, 244f, 134f);
        static readonly Rect[] TabAt = { new Rect(22f, 50f, 232f, 31f), new Rect(22f, 83f, 232f, 30f), new Rect(22f, 117f, 232f, 30f), new Rect(22f, 150f, 232f, 30f) };   // the four catalogs
        static readonly Rect StatsAt = new Rect(22f, 206f, 246f, 122f);
        static readonly Rect RiskAt = new Rect(22f, 276f, 246f, 20f);      // the stats' last row, as a sale changes it
        static readonly Rect WarningAt = new Rect(22f, 296f, 246f, 32f);   // under it, for a sale that adds risk
        static readonly Rect BuyAt = new Rect(402f, 298f, 128f, 36f);
        static readonly Rect UpgradeAt = new Rect(392f, 248f, 132f, 38f);
        static readonly Rect MuteAt = new Rect(22f, 333f, 110f, 20f);
        static readonly Rect MoneyAt = new Rect(300f, 298f, 92f, 30f);
        const float MoneySize = 0.15f;
        static readonly Rect LeftAt = new Rect(464f, 261f, 28f, 28f);
        static readonly Rect RightAt = new Rect(497f, 261f, 28f, 28f);
        static readonly Rect WaitingAt = new Rect(290f, 246f, 238f, 16f);
        const float SmallText = 0.09f;
        static readonly Rect ModeAt = new Rect(600f, 37f, 28f, 157f);
        static readonly Rect FirstFaceAt = new Rect(28f, 228f, 32f, 32f);   // who can go on a place, in three rows
        const float FaceStep = 33f;
        const int FacesAcross = 7;
        static readonly Rect HelpAt = new Rect(22f, 84f, 246f, 112f);
        static readonly Color Ink = new Color32(20, 48, 112, 255);
        const float PutBackFor = 1.2f;   // seconds held
        const float MoneyPerSecond = 60f;   // FNAF 6 counts the money down; a lot of it goes faster, or an animatronic would take a minute
        const float MoneyRush = 2f;
        const int MostRisk = 9;   // the pictures' last

        readonly Progress saved;
        readonly Action<Good> bought;
        readonly Panel panel = new Panel("GtagPizzaSimCatalog", new Vector2(Sheet.Page.width, Sheet.Page.height) * Sheet.Metres, HandOffset);
        readonly Sheet sheet;
        readonly Transform shop;
        readonly Transform blueprint;
        readonly Material tabs;
        readonly Material item;
        readonly Material stats, risk, warning;
        readonly GameObject warned;
        readonly Material pointed;
        readonly TextMeshPro money, moneyToo;   // the shop's, blueprint mode's
        readonly TextMeshPro standing;
        readonly TextMeshPro waiting;   // the shop's, for one bought with no stage to stand on, or a stage too big for the room
        readonly GameObject buy, mute, left, right, pointedAt, upgrade;
        readonly GameObject[] tabButtons;   // one for each catalog
        readonly HoldButton putBack;
        readonly Action onPutBack;
        readonly Action<Good> onPick;
        readonly List<(GameObject button, Material look)> faces = new List<(GameObject, Material)>();
        List<Good> choices;   // the faces shown, null in it for the cross; null for none
        readonly Board board;    // null but on a morning after a day's work
        readonly Papers papers;  // null on a morning without lawsuits
        readonly Offer sponsor;  // null once signed, and on Saturday
        readonly string bigger;   // the bigger room's picture; null when there is none
        int shown;       // in Good.All
        float counted;   // the money shown

        public Catalog(Progress saved, Action<Good> bought, Action muted, Action onPutBack, Action onUpgrade, Action<Good> onPick, Action onBankrupt)
        {
            this.saved = saved;
            this.bought = bought;
            this.onPutBack = onPutBack;
            this.onPick = onPick;
            counted = saved.Money;
            sheet = new Sheet(panel, "Catalog");
            bigger = saved.NextRoomCost > 0 ? "room_" + (saved.Room + 1) : null;
            Transform back = MaterialUtilities.Primitive(PrimitiveType.Cube, panel.Paint(Ink * 0.4f), panel.Root);
            back.localPosition = new Vector3(0f, 0f, 0.005f);
            back.localScale = new Vector3((Sheet.Page.width + 24f) * Sheet.Metres, (Sheet.Page.height + 24f) * Sheet.Metres, 0.008f);

            shop = panel.Root.Child("Shop");
            sheet.Picture(shop, "page", Sheet.Page, 0f);
            sheet.Picture(shop, "day_" + saved.Night, DayAt, 0.0005f);
            tabs = Sheet.Look(sheet.Picture(shop, null, TabsAt, 0.0005f));
            tabButtons = TabAt.Select((at, i) => sheet.Button(shop, null, at, () => OpenCatalog(i + 1))).ToArray();
            item = Sheet.Look(sheet.Picture(shop, null, ItemAt, 0.0005f));
            stats = Sheet.Look(sheet.Picture(shop, null, StatsAt, 0.0005f));
            risk = Sheet.Look(sheet.Picture(shop, null, RiskAt, 0.0008f));
            Transform note = sheet.Picture(shop, null, WarningAt, 0.0008f);
            warning = Sheet.Look(note);
            warned = note.gameObject;
            buy = sheet.Button(shop, "buy", BuyAt, Buy);
            mute = sheet.Button(shop, "mute", MuteAt, muted);
            left = sheet.Button(shop, null, LeftAt, () => Turn(-1));
            right = sheet.Button(shop, null, RightAt, () => Turn(1));
            sheet.Button(shop, null, ModeAt, () => Show(true));
            money = Money(shop);
            waiting = Sheet.Text(shop, WaitingAt, 0.09f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);

            blueprint = panel.Root.Child("Blueprint");
            sheet.Picture(blueprint, "blueprint", Sheet.Page, 0f);
            Transform thing = sheet.Picture(blueprint, null, ItemAt, 0.0005f);
            pointed = Sheet.Look(thing);
            pointedAt = thing.gameObject;
            upgrade = sheet.Button(blueprint, "upgrade", UpgradeAt, onUpgrade);
            moneyToo = Money(blueprint);
            sheet.Button(blueprint, null, ModeAt, () => Show(false));
            Sheet.Text(blueprint, HelpAt, SmallText, TextAlignmentOptions.TopLeft, Ink)
                .Show("Point at a thing in the room and hold the trigger: it slides where you point. A turns it. Red: it won't fit there.\nPull the trigger on a stage's place to pick who stands there.");
            putBack = new HoldButton(panel, blueprint, Sheet.Middle(BuyAt), BuyAt.size * Sheet.Metres, "HOLD: PUT BACK", 0.075f, PutBackFor);
            standing = Sheet.Text(blueprint, new Rect(StatsAt.x + 8f, StatsAt.y + 8f, StatsAt.width - 16f, StatsAt.height - 16f), SmallText, TextAlignmentOptions.TopLeft, Color.white);
            for (int i = 0; i < Good.All.Count(g => g.Weight > 0); i++) AddFace(i);
            Show(false, silent: true);
            if (saved.OfferOpen) sponsor = new Offer(panel, blueprint, saved);
            // the board first, then the lawsuits, then the shop
            if (!saved.Court.DoneToday) papers = new Papers(panel, saved, () => Show(false), onBankrupt);
            if (saved.LastDay != null) board = new Board(panel, sheet, saved, AfterBoard);
            if (board != null || papers != null) shop.gameObject.SetActive(false);
            if (board == null) papers?.Open();
        }

        public bool Blueprint => blueprint.gameObject.activeSelf;

        // the ray is on it, and so is a click
        public bool Aimed => panel.Aimed;
        public bool Clicked => panel.Clicked;

        // the lawsuits are up, with their own music; none once they broke the player
        public bool Suing => papers != null && papers.Shows && !papers.Broke;
        public bool Silent => papers != null && papers.Broke;

        // All of them while the screen is black, one a frame.
        public IEnumerator Load()
        {
            var names = new List<string> { "face_none", "warning_slight", "warning_moderate", "warning_significant" };
            for (int open = saved.OpenCatalogs; open <= TabAt.Length; open++)
                for (int on = 1; on <= open; on++) names.Add(Tabs(on, open));
            for (int n = 0; n <= MostRisk; n++) names.Add("risk_" + n);
            if (bigger != null) names.Add(bigger);
            if (board != null) names.AddRange(Board.Pictures);
            foreach (Good g in Good.All)
            {
                names.AddRange(new[] { ForSale(g), "sold_" + g.Id, "stats_" + g.Id });
                if (g.Stands && g.Holds == 0) names.Add("place_" + g.Id);   // a stage is never pointed at
                if (g.Weight > 0) names.Add("face_" + g.Id);
            }
            yield return sheet.Load(names);
            if (papers != null) yield return papers.Load();
            if (sponsor != null) yield return sponsor.Load();
            board?.Loaded();
            Refresh();
        }

        // pointer is null while the wrist menu has it: the sheet is put away, as both sit on the left hand
        public void Tick(ControllerInputPoller poller, Pointer pointer, bool canMute)
        {
            panel.Root.gameObject.SetActive(pointer != null);
            if (pointer == null) return;
            mute.SetActive(canMute);
            Good g = Good.All[shown];
            buy.SetActive(!saved.SoldOut(g) && saved.HasRoomFor(g) && saved.Money >= saved.Price(g));   // FNAF 6 hides it when the money is short
            waiting.Show(saved.Waiting(g) ? "Waiting for a stage" : !saved.HasRoomFor(g) ? (g.Room == 1 ? "Needs a bigger room" : "Only fits the biggest room") : "");
            counted = Mathf.Max(saved.Money, counted - Mathf.Max(MoneyPerSecond, (counted - saved.Money) * MoneyRush) * Time.deltaTime);
            string amount = Mathf.RoundToInt(counted).ToString();
            money.Show(amount);
            moneyToo.Show(amount);
            panel.Tick(poller, pointer, false);
            if (putBack.Tick())
            {
                Voices.Play("Sfx", "poof08");
                LogManager.Info("everything put back");
                onPutBack();
            }
            if (board != null && board.Shows) board.Tick();
            if (papers != null && papers.Shows) papers.Tick(amount);
        }

        // the shop's sheet, after a purchase or a turned page
        void Refresh()
        {
            Good g = Good.All[shown];
            sheet.Set(item, saved.SoldOut(g) ? "sold_" + g.Id : ForSale(g));
            sheet.Set(stats, "stats_" + g.Id);
            sheet.Set(risk, "risk_" + Mathf.Min(MostRisk, saved.RiskOf(g)));
            bool worn = !saved.SoldOut(g) && saved.SaleRisk(g) > 0;
            warned.SetActive(worn);
            if (worn) sheet.Set(warning, "warning_" + (saved.Markdown(g) < 4 ? "slight" : saved.Markdown(g) == 4 ? "moderate" : "significant"));
            left.SetActive(InCatalog(shown - 1, g.Catalog));
            right.SetActive(InCatalog(shown + 1, g.Catalog));
            int open = saved.OpenCatalogs;
            for (int i = 0; i < tabButtons.Length; i++) tabButtons[i].SetActive(i < open);
            sheet.Set(tabs, Tabs(g.Catalog, open));
        }

        // Blueprint mode: what the ray is on, or the bigger room while there is one; who is on stage, or who could go on the chosen place.
        public void Tell(string thing, string onStage, List<Good> canStand)
        {
            bool known = thing != null && sheet.Has("place_" + thing);   // a table has none
            string picture = known ? "place_" + thing : bigger;
            pointedAt.SetActive(picture != null);
            if (picture != null) sheet.Set(pointed, picture);
            upgrade.SetActive(!known && bigger != null && saved.Money >= saved.NextRoomCost);
            standing.Show(canStand == null ? onStage ?? ""
                : canStand.Count > 0 ? "Who stands here?" : "Nobody waiting can stand here.");
            if (canStand == choices) return;
            choices = canStand;
            for (int i = 0; i < faces.Count; i++)
            {
                bool on = canStand != null && i < canStand.Count;
                faces[i].button.SetActive(on);
                if (on) sheet.Set(faces[i].look, "face_" + (canStand[i]?.Id ?? "none"));
            }
        }

        public void Dispose()
        {
            panel.Dispose();
            sheet.Dispose();
            papers?.Dispose();
            sponsor?.Dispose();
        }

        void Buy()
        {
            Good g = Good.All[shown];
            int open = saved.OpenCatalogs;
            if (!saved.Buy(g)) return;
            Voices.Play("Sfx", "reg3");
            if (saved.OpenCatalogs > open) Voices.Play("Sfx", "twinkle08");
            LogManager.Info("bought " + g.Id + " for " + saved.Price(g) + ", " + saved.Money + " left");
            Refresh();
            bought(g);
        }

        string ForSale(Good g) => (saved.Markdown(g) == 1 ? "item_" : "sale" + saved.Markdown(g) + "_") + g.Id;

        // the tabs with one catalog in front and the first few open
        static string Tabs(int on, int open) => "tabs_" + on + "_" + open;

        void Turn(int step)
        {
            if (!InCatalog(shown + step, Good.All[shown].Catalog)) return;
            shown += step;
            Voices.Play("Sfx", "reg6");
            Refresh();
        }

        static bool InCatalog(int at, int catalog) => at >= 0 && at < Good.All.Length && Good.All[at].Catalog == catalog;

        void OpenCatalog(int catalog)
        {
            if (Good.All[shown].Catalog == catalog) return;
            shown = Array.FindIndex(Good.All, g => g.Catalog == catalog);
            Voices.Play("Sfx", "reg5");
            Refresh();
        }

        void AfterBoard()
        {
            if (papers != null) papers.Open();
            else Show(false);
        }

        void Show(bool blueprintMode, bool silent = false)
        {
            shop.gameObject.SetActive(!blueprintMode);
            blueprint.gameObject.SetActive(blueprintMode);
            if (!silent) Voices.Play("Sfx", "reg5");
        }

        void AddFace(int i)
        {
            var at = new Rect(FirstFaceAt.x + FaceStep * (i % FacesAcross), FirstFaceAt.y + FaceStep * (i / FacesAcross), FirstFaceAt.width, FirstFaceAt.height);
            GameObject button = sheet.Button(blueprint, null, at, () => onPick(choices[i]));
            Transform picture = sheet.Picture(button.transform, null, at, 0f);
            picture.localPosition = Vector3.zero;
            button.SetActive(false);
            faces.Add((button, Sheet.Look(picture)));
        }

        // six figures and up get smaller letters, to stay on one line in the box
        static TextMeshPro Money(Transform page)
        {
            TextMeshPro t = Sheet.Text(page, MoneyAt, MoneySize, TextAlignmentOptions.Right, Color.white, FontStyles.Bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            (t.fontSizeMin, t.fontSizeMax) = (MoneySize / 3f, MoneySize);
            return t;
        }
    }
}
