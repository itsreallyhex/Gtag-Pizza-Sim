using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GtagPizzaSim
{
    // B opens a panel on the left wrist in FNAF 6's computer look: the night, where you are and the way out, or
    // outside a new game; in test builds a DEV page too. Aimed at with the clipboard's pointer. 5 on the keyboard opens it on
    // the desktop view instead, clicked with the mouse; each side sees only its own.
    public sealed class WristMenu
    {
        // metres. shortcut: a guess at "close to the palm"; tune it in VR
        static readonly Vector3 HandOffset = new Vector3(0.06f, 0f, -0.04f);
        static readonly Vector2 PanelSize = new Vector2(0.28f, 0.24f);
        const float HeaderY = 0.101f;
        const float DividerY = 0.084f;
        const float Thin = 0.0012f;
        static readonly Vector2 TabSize = new Vector2(0.044f, 0.022f);
        static readonly Vector2 ExitAt = new Vector2(0f, -0.062f);
        static readonly Vector2 ExitSize = new Vector2(0.17f, 0.04f);
        static readonly Vector2 StartAt = new Vector2(0f, -0.014f);
        static readonly Vector2 StartSize = new Vector2(0.17f, 0.034f);
        const float HoldFor = 2.5f;   // NEW GAME wipes the save, so it is held, not clicked

        readonly Press toggle = new Press();
        Panel panel;
        GameObject mainPage;
        TextMeshPro title;
        TextMeshPro room;
        TextMeshPro hint;
        MenuButton leave;
        MenuButton start;       // the treehouse button, for the desktop, where hands can't reach it
        ModButton treehouse;
        HoldButton newGame;
#if DEBUG
        GameObject devPage;
        DevPage dev;
        MenuButton mainTab;
        MenuButton devTab;
#endif
        bool open;
        bool desktop;   // opened with 5: on the desktop view, not in the headset

        // True while open in the headset: the pointer is the menu's then.
        public bool Tick(ControllerInputPoller poller, Pointer pointer, Game game, ModButton treehouse)
        {
            this.treehouse = treehouse;
            Keyboard keys = Keyboard.current;
            bool five = keys != null && (keys.digit5Key.wasPressedThisFrame || keys.numpad5Key.wasPressedThisFrame);
            if (toggle.Down(poller.rightControllerSecondaryButton) || five)
            {
                // its own side closes it; the other side takes it over
                open = !(open && desktop == five);
                desktop = five;
                if (!desktop) ControllerUtilities.Click();
                if (desktop && open) LogManager.Info("wrist menu on the desktop, cursor " + Cursor.lockState + (Cursor.visible ? " shown" : " hidden"));
            }
            if (panel == null && open) Build(game);
            panel?.Root.gameObject.SetActive(open);
            if (!open)
            {
                newGame?.Cancel();
                return false;
            }

            string[] lines = game.Status.Split(new[] { '\n' }, 3);
            title.Show(lines[0]);
            room.Show(lines.Length > 1 ? lines[1].ToUpperInvariant() : "");
            hint.Show(lines.Length > 2 ? lines[2] : "");
            leave.Root.gameObject.SetActive(game.CanLeave);
            newGame.Root.gameObject.SetActive(game.CanStartOver);
            bool canStart = desktop && game.CanStartOver && treehouse != null;
            start.Root.gameObject.SetActive(canStart);
            hint.gameObject.SetActive(!canStart);   // its words are in the same place
#if DEBUG
            dev.Tick();
            mainTab.Selected = mainPage.activeSelf;
            devTab.Selected = devPage.activeSelf;
#endif

            panel.Desktop = desktop;
            panel.Tick(poller, pointer);
            if (newGame.Tick()) game.NewGame();
            return !desktop;
        }

        public void Dispose() => panel?.Dispose();

        void Build(Game game)
        {
            panel = new Panel("GtagPizzaSimWristMenu", PanelSize, HandOffset);
            Transform t = panel.Root;

            Material line = panel.Paint(Crt.Line);
            Material dim = panel.Paint(Crt.Dim);
            MaterialUtilities.Quad(t, panel.Paint(Crt.Glass), Vector3.zero, PanelSize);
            MaterialUtilities.Frame(t, dim, new Vector3(0f, 0f, -0.0005f), PanelSize - Vector2.one * 0.012f, Thin);
            TextUtilities.Label(t, "GTAG PIZZASIM", 0.13f, new Vector2(0.13f, 0.022f), new Vector3(-0.059f, HeaderY, -0.001f),
                FontStyles.Bold, TextAlignmentOptions.Left, Crt.Ink);
            MaterialUtilities.Quad(t, dim, new Vector3(0f, DividerY, -0.0005f), new Vector2(PanelSize.x - 0.02f, Thin));

            mainPage = t.Child("Main").gameObject;
            Transform m = mainPage.transform;
            title = Text(m, 0.16f, 0.04f, FontStyles.Bold, Crt.Ink);
            room = Text(m, 0.12f, 0.016f, FontStyles.Bold, Crt.Line);
            hint = Text(m, 0.11f, -0.008f, FontStyles.Normal, Crt.Ink);
            // never shown together: LEAVE inside the pizzeria, NEW GAME outside
            leave = panel.Add(new MenuButton(m, line, ExitAt, ExitSize, "LEAVE", 0.16f, () =>
            {
                open = false;
                game.Exit();
            }));
            start = panel.Add(new MenuButton(m, line, StartAt, StartSize, "START", 0.16f, () =>
            {
                open = false;
                this.treehouse.ButtonActivationWithHand(false);
            }));
            newGame = new HoldButton(panel, m, ExitAt, ExitSize, "HOLD: NEW GAME", 0.14f, HoldFor);

#if DEBUG
            devPage = t.Child("Dev").gameObject;
            devPage.SetActive(false);
            dev = new DevPage(devPage.transform, line, panel, game);
            mainTab = panel.Add(new MenuButton(t, line, new Vector2(0.058f, HeaderY), TabSize, "MAIN", 0.11f, () => ShowDev(false)));
            devTab = panel.Add(new MenuButton(t, line, new Vector2(0.108f, HeaderY), TabSize, "DEV", 0.11f, () => ShowDev(true)));
#endif
        }

#if DEBUG
        void ShowDev(bool on)
        {
            devPage.SetActive(on);
            mainPage.SetActive(!on);
            newGame.Cancel();
        }
#endif

        static TextMeshPro Text(Transform parent, float size, float y, FontStyles style, Color color) =>
            TextUtilities.Label(parent, "", size, new Vector2(PanelSize.x - 0.02f, 0.03f), new Vector3(0f, y, -0.001f),
                style, TextAlignmentOptions.Center, color);
    }
}
