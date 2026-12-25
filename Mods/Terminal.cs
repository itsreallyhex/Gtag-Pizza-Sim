using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // The computer's screen, laid over the CRT's glass in FNAF 6's look, in metres: the TASKS / MOTION D. / AUDIO / VENT
    // tabs and their pages, the ads, the night's totals, and the gauge on the switch box.
    public sealed class Terminal
    {
        const float TextSize = 0.16f;    // letters about 16 mm high
        const float SmallText = 0.12f;
        static readonly Vector2 FrameInset = new Vector2(0.03f, 0.03f);
        static readonly string[] TabNames = { "TASKS", "MOTION D.", "AUDIO", "VENT" };
        static readonly string[] ToolNames = { "NOTHING", "MOTION D.", "AUDIO LURE", "SILENT VENT" };
        const float TabY = 0.165f;
        const float FirstTabX = -0.165f;
        const float TabStep = 0.11f;
        static readonly Vector2 TabSize = new Vector2(0.1f, 0.03f);
        const float RowX = -0.05f;
        static readonly float[] RowY = { 0.09f, 0.01f, -0.07f };
        static readonly Vector2 RowSize = new Vector2(0.3f, 0.065f);
        const float RowPadding = 0.01f;   // the name and count sit this far inside the row's outline
        static readonly Vector2 LogOffAt = new Vector2(-0.135f, -0.16f);
        static readonly Vector2 LogOffSize = new Vector2(0.13f, 0.034f);
        static readonly Vector2 EquipmentAt = new Vector2(0.002f, -0.16f);
        static readonly Vector2 EquipmentSize = new Vector2(0.12f, 0.034f);
        static readonly Vector2 MoneyAt = new Vector2(0.16f, 0.09f);
        static readonly Vector2 MoneySize = new Vector2(0.11f, 0.03f);
        static readonly Vector2 MapAt = new Vector2(0f, 0.02f);
        const float MapWidth = 0.4f;
        static readonly Vector2 PromptAt = new Vector2(-0.03f, -0.12f);
        static readonly Vector2 PromptSize = new Vector2(0.34f, 0.03f);
        static readonly Vector2 YesAt = new Vector2(0.17f, -0.12f);
        static readonly Vector2 YesSize = new Vector2(0.07f, 0.034f);
        static readonly Vector2 StatusAt = new Vector2(0.09f, -0.163f);
        static readonly Vector2 StatusSize = new Vector2(0.26f, 0.025f);
        const string SilentText = "Silent Ventilation is a secondary ventilation system that runs in the background, creating minimal noise.";
        static readonly float[] TotalLineY = { 0.1f, 0.03f, -0.04f };
        static readonly Vector2 TotalLineSize = new Vector2(0.44f, 0.05f);
        const float TotalText = 0.2f;
        static readonly Vector2 ContinueAt = new Vector2(0f, -0.14f);
        static readonly Vector2 ContinueSize = new Vector2(0.16f, 0.034f);
        // the ads, in FNAF 6's 650x550 pictures: where each has its skip button, and the countdown beside that
        static readonly Vector2 AdPixels = new Vector2(650f, 550f);
        static readonly Vector2[] SkipAt = { new Vector2(493f, 490f), new Vector2(493f, 300f), new Vector2(493f, 300f), new Vector2(493f, 490f), new Vector2(161f, 470f) };
        static readonly Vector2 SkipPixels = new Vector2(125f, 55f);
        static readonly Vector2 AdCountFrom = new Vector2(84f, 14f);
        static readonly Vector2 MuteSize = new Vector2(0.13f, 0.03f);

        readonly Material screen = MaterialUtilities.Unlit(Crt.Off);
        readonly Material face = MaterialUtilities.Unlit(Crt.Glass);   // the pressable parts, the same navy as the glass
        readonly Material line = MaterialUtilities.Unlit(Crt.Line);
        readonly Material dim = MaterialUtilities.Unlit(Crt.Dim);
        readonly Material fill = MaterialUtilities.Unlit(Crt.Fill);
        readonly GameObject panel;
        readonly Gauge gauge;
        readonly GameObject desktop;   // everything shown once the computer is ready
        readonly TextMeshPro status;
        readonly GameObject[] tabFills = new GameObject[TabNames.Length];
        readonly TextMeshPro[] tabLabels = new TextMeshPro[TabNames.Length];
        readonly GameObject tasksPage;
        readonly TextMeshPro[] counts = new TextMeshPro[Night.TaskNames.Length];
        readonly Transform[] bars = new Transform[Night.TaskNames.Length];
        readonly GameObject logOff;
        readonly GameObject equipmentPage;
        readonly GameObject[] offers = new GameObject[Night.EquipmentNames.Length];
        readonly TextMeshPro[] offerLabels = new TextMeshPro[Night.EquipmentNames.Length];
        readonly TextMeshPro money;
        readonly VentMap map;
        readonly GameObject ventPage;
        readonly TextMeshPro prompt;
        readonly GameObject yes;
        readonly TextMeshPro running;
        readonly GameObject mute;
        readonly GameObject totals;   // after logging off
        readonly TextMeshPro[] totalLines = new TextMeshPro[TotalLineY.Length];
        readonly GameObject proceed;
        readonly GameObject ad;   // over everything until it is skipped
        readonly Material adLook = MaterialUtilities.Unlit(Color.white);
        readonly TextMeshPro adCount;
        readonly Transform skip;
        readonly float adPixel;   // metres
        readonly Pictures adPictures = new Pictures("Sponsor");
        readonly GameObject file;   // Henry's, over the whole glass
        readonly Material fileLook = MaterialUtilities.Unlit(Color.white);
        readonly Pictures files = new Pictures("Insanity");

        public Terminal(Transform glass, Transform switchBox, Vector3 towardPlayer, Night night)
        {
            Quaternion facing = Quaternion.LookRotation(-towardPlayer);   // quads and text show their -Z side
            Transform p = Crt.OverGlass("Terminal", glass, facing, out Vector2 size);
            panel = p.gameObject;
            panel.AddComponent<TouchScreen>();
            MaterialUtilities.Quad(p, screen, Vector3.zero, size);
            status = TextUtilities.Label(p, "", 0.4f, size, new Vector3(0f, 0f, -0.001f), FontStyles.Bold, color: Crt.Ink);

            file = MaterialUtilities.Quad(p, fileLook, Vector3.back * 0.002f, size).gameObject;
            desktop = p.Child("Desktop").gameObject;
            Transform t = desktop.transform;
            Border(t, size);
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                Vector2 at = new Vector2(FirstTabX + i * TabStep, TabY);
                Outlined(t, at, TabSize, () => night.ShowTab(tab));
                tabFills[i] = MaterialUtilities.Quad(t, line, Front(at, 0.0005f), TabSize).gameObject;
                tabLabels[i] = Label(t, TabNames[i], at, TabSize, FontStyles.Bold, TextAlignmentOptions.Center);
            }
            running = Label(t, "", StatusAt, StatusSize, FontStyles.Normal, TextAlignmentOptions.Right, SmallText);

            tasksPage = t.Child("Tasks").gameObject;
            Transform tp = tasksPage.transform;
            Vector2 inside = new Vector2(RowSize.x - 2f * RowPadding, RowSize.y);
            for (int i = 0; i < RowY.Length; i++)
            {
                int list = i;
                Vector2 at = new Vector2(RowX, RowY[i]);
                Outlined(tp, at, RowSize, () => night.Pick(list));
                bars[i] = MaterialUtilities.Quad(tp, fill, Front(at, 0.0005f), RowSize);
                Label(tp, Night.TaskNames[i].ToUpperInvariant(), at, inside, FontStyles.Normal, TextAlignmentOptions.Left);
                counts[i] = Label(tp, "", at, inside, FontStyles.Bold, TextAlignmentOptions.Right);
            }
            logOff = Labelled(tp, "LOG OFF", LogOffAt, LogOffSize, night.LogOff);
            Labelled(tp, "EQUIPMENT", EquipmentAt, EquipmentSize, () => night.ShowTab(Night.EquipmentTab));

            equipmentPage = t.Child("Equipment").gameObject;
            Transform ep = equipmentPage.transform;
            for (int i = 0; i < offers.Length; i++)
            {
                int list = i;
                Vector2 at = new Vector2(RowX, RowY[i]);
                Transform offer = Outlined(ep, at, RowSize, () => night.BuyEquipment(list));
                offerLabels[i] = Label(ep, Night.EquipmentNames[i] + "<pos=84%>$" + Progress.EquipmentCosts[i], at, inside, FontStyles.Normal, TextAlignmentOptions.Left);
                offerLabels[i].transform.SetParent(offer, true);
                offers[i] = offer.gameObject;
            }
            Labelled(ep, "BACK", LogOffAt, LogOffSize, () => night.ShowTab(Night.TasksTab));
            money = Label(t, "", MoneyAt, MoneySize, FontStyles.Bold, TextAlignmentOptions.Right);

            map = new VentMap(t, MapAt, MapWidth, line, fill, face, night.PlaceLure);

            ventPage = t.Child("Vent").gameObject;
            Label(ventPage.transform, SilentText, new Vector2(0f, 0.06f), new Vector2(0.4f, 0.14f), FontStyles.Normal, TextAlignmentOptions.TopLeft);

            prompt = Label(t, "", PromptAt, PromptSize, FontStyles.Normal, TextAlignmentOptions.Left);
            yes = Labelled(t, "YES", YesAt, YesSize, () => night.Activate(night.Tab == Night.VentTab ? Night.Tool.Silent : Night.Tool.Motion));

            totals = p.Child("Totals").gameObject;
            Border(totals.transform, size);
            for (int i = 0; i < TotalLineY.Length; i++)
                totalLines[i] = Label(totals.transform, "", new Vector2(0f, TotalLineY[i]), TotalLineSize, i == 0 ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Center, TotalText);
            proceed = Labelled(totals.transform, "CONTINUE", ContinueAt, ContinueSize, night.Continue);

            ad = p.Child("Ad").gameObject;
            adPixel = Mathf.Min(size.x / AdPixels.x, size.y / AdPixels.y);
            MaterialUtilities.Quad(ad.transform, adLook, Front(Vector2.zero, 0.0005f), AdPixels * adPixel);
            skip = Crt.Button(ad.transform, face, Vector2.zero, SkipPixels * adPixel, night.SkipAd);
            adCount = Label(ad.transform, "", Vector2.zero, SkipPixels * adPixel, FontStyles.Bold, TextAlignmentOptions.Center, 0.3f);
            adCount.color = Color.white;

            gauge = new Gauge(switchBox, facing);
            // night 1's call can be muted for its first seconds, as FNAF 6's MUTE VOICE
            mute = Labelled(gauge.Root, "MUTE CALL", new Vector2(0f, Gauge.Size.y / 2f + MuteSize.y / 2f + 0.01f), MuteSize, night.Mute);
        }

        public void Tick(Night night)
        {
            bool ready = night.ComputerReady;
            screen.color = night.ComputerOn ? Crt.Glass : Crt.Off;
            status.text = night.ComputerOn && !ready && !night.Reading ? "BOOTING..." : "";
            file.SetActive(night.Reading);
            if (night.Reading) fileLook.mainTexture = files[night.File];
            totals.SetActive(night.Closed && night.ComputerOn);
            if (night.Closed)
            {
                for (int i = 0; i < totalLines.Length; i++)
                    totalLines[i].text = i < night.TotalsShown ? night.Totals[i] : "";
                proceed.SetActive(night.CanContinue);
            }
            desktop.SetActive(ready && !night.Closed && !night.Reading && night.Ad == 0);
            ShowAd(night);
            if (ready && !night.Closed)
            {
                int tab = night.Tab;
                bool equipment = tab == Night.EquipmentTab;
                for (int i = 0; i < TabNames.Length; i++)
                {
                    bool open = i == (equipment ? Night.TasksTab : tab);
                    tabFills[i].SetActive(open);
                    tabLabels[i].color = open ? Crt.Glass : Crt.Ink;
                }

                equipmentPage.SetActive(equipment);
                for (int i = 0; i < offers.Length; i++)
                {
                    offers[i].SetActive(!night.Owns(i));
                    offerLabels[i].color = night.Money >= Progress.EquipmentCosts[i] ? Crt.Ink : Crt.Dim;
                }
                money.Show(equipment || tab == Night.TasksTab ? "$" + night.Money : "");

                tasksPage.SetActive(tab == Night.TasksTab);
                if (tab == Night.TasksTab)
                {
                    for (int i = 0; i < counts.Length; i++)
                    {
                        int done = night.Done(i);
                        counts[i].text = done >= Night.TaskItems[i] ? "DONE" : done + "/" + Night.TaskItems[i];
                        MaterialUtilities.FillFromLeft(bars[i], night.Running == i ? night.Progress : 0f, RowX - RowSize.x / 2f, RowSize.x);
                    }
                    logOff.SetActive(night.AllDone);
                }

                map.Visible = tab == Night.MotionTab || tab == Night.AudioTab;
                map.Show(night, tab == Night.AudioTab);
                ventPage.SetActive(tab == Night.VentTab);

                string ask = tab == Night.MotionTab && night.Active != Night.Tool.Motion ? "ACTIVATE MOTION SCANNING?"
                    : tab == Night.VentTab && night.Active != Night.Tool.Silent ? "ACTIVATE SILENT VENTILATION?" : null;
                prompt.text = ask ?? (tab == Night.MotionTab ? "SCANNING FOR MOVEMENT"
                    : tab == Night.AudioTab ? (night.Active == Night.Tool.Lure ? "LURE PLAYING: PRESS TO MOVE IT" : "PRESS A ROOM FOR THE LURE")
                    : tab == Night.VentTab ? "SILENT VENTILATION RUNNING" : "");
                yes.SetActive(ask != null);
                running.text = "RUNNING: " + ToolNames[(int)night.Active];
            }

            mute.SetActive(night.CanMute);
            gauge.Show(night.Heat, Mathf.Min(1f, night.Risk / 10f));
        }

        public IEnumerator Load(IEnumerable<int> ads, bool secret)
        {
            yield return adPictures.Load(ads.SelectMany(n => new[] { "ad_" + n, "skip_" + n }));
            if (secret) yield return files.Load(Night.Files);
        }

        void ShowAd(Night night)
        {
            ad.SetActive(night.Ad > 0);
            if (night.Ad == 0) return;
            bool over = night.AdCount == 0;
            adLook.mainTexture = adPictures[(over ? "skip_" : "ad_") + night.Ad];
            Vector2 at = SkipAt[night.Ad - 1];
            skip.localPosition = OnAd(at);
            skip.gameObject.SetActive(over);
            adCount.Show(over ? "" : night.AdCount.ToString());
            adCount.transform.localPosition = (Vector3)OnAd(at + AdCountFrom) + Vector3.forward * adCount.transform.localPosition.z;
        }

        Vector2 OnAd(Vector2 pixel) => new Vector2(pixel.x - AdPixels.x / 2f, AdPixels.y / 2f - pixel.y) * adPixel;

        public void Dispose()
        {
            adPictures.Dispose();
            files.Dispose();
            gauge.Dispose();
            MaterialUtilities.Destroy(panel, screen, face, line, dim, fill, adLook, fileLook);
        }

        // in front of the pressable parts' top face, by `by`
        static Vector3 Front(Vector2 at, float by) => new Vector3(at.x, at.y, -Crt.Depth - by);

        static TextMeshPro Label(Transform parent, string text, Vector2 at, Vector2 box, FontStyles style, TextAlignmentOptions align, float size = TextSize)
        {
            return TextUtilities.Label(parent, text, size, box, Front(at, 0.001f), style, align, Crt.Ink);
        }

        // the thin line round a whole page
        void Border(Transform page, Vector2 glass) =>
            MaterialUtilities.Frame(page, dim, new Vector3(0f, 0f, -0.0005f), glass - FrameInset, 0.0015f);

        Transform Outlined(Transform parent, Vector2 at, Vector2 size, Action onPress)
        {
            Transform b = Crt.Button(parent, face, at, size, onPress);
            MaterialUtilities.Frame(parent, line, Front(at, 0.0007f), size, Crt.Outline).SetParent(b, true);
            return b;
        }

        // an outlined button with its label, all hidden or shown together
        GameObject Labelled(Transform parent, string text, Vector2 at, Vector2 size, Action onPress)
        {
            Transform b = Outlined(parent, at, size, onPress);
            Label(parent, text, at, size, FontStyles.Bold, TextAlignmentOptions.Center).transform.SetParent(b, true);
            return b.gameObject;
        }
    }
}
