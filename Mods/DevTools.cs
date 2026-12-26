using System;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // What the DEV page changes. A release build has no DEV page, so these stay at the game's rules.
    public static class DevTools
    {
        public static float Aggression = 1f;   // the salvage threat's pace and the night's moves, times this
        public static bool Harmless;           // no death comes on its own: the salvage holds its last pose, the night never kills
        public static string Salvage;          // who is on the table: null as the day says, else that one
        public static string Hunter;           // who hunts at night: null as the salvage decided, "" nobody, else that one
        public static bool Story;              // the next press on Candy Cadet tells one
    }

#if DEBUG
    // The wrist menu's DEV page, in test builds only; in metres
    public sealed class DevPage
    {
        static readonly float[] Aggressions = { 0.5f, 1f, 2f, 4f };
        const float CaptionX = -0.124f;
        const float TextSize = 0.11f;
        static readonly Vector2 Arrow = new Vector2(0.024f, 0.022f);

        readonly Game game;
        readonly Panel panel;
        readonly Material line;
        readonly Transform page;
        readonly TextMeshPro salvageName;
        readonly TextMeshPro hunterName;
        readonly TextMeshPro night;
        readonly TextMeshPro feedback;
        readonly MenuButton[] aggression = new MenuButton[Aggressions.Length];
        readonly MenuButton harmless;
        readonly MenuButton skip;
        readonly MenuButton ending;
        int salvaged = -1;   // an index in Cast.Week; -1 as the day says
        int hunter = -1;   // an index in Cast.Week; -1 as the salvage decided, its length nobody

        public DevPage(Transform page, Material line, Panel panel, Game game)
        {
            this.page = page;
            this.line = line;
            this.panel = panel;
            this.game = game;
            Button(-0.101f, 0.062f, new Vector2(0.046f, 0.022f), "ATTACK", 0.09f, () => Say(game.DevAttack()));
            Button(-0.055f, 0.062f, new Vector2(0.036f, 0.022f), "POSE", 0.09f, () => Say(game.DevNextPose()));
            Button(-0.021f, 0.062f, Arrow, "<", 0.12f, () => End(-1));
            ending = Button(0.045f, 0.062f, new Vector2(0.1f, 0.022f), "", 0.08f, () => Say(game.DevEnding()));
            Button(0.111f, 0.062f, Arrow, ">", 0.12f, () => End(1));
            salvageName = Picker(0.032f, "SALVAGE", Salvage);
            hunterName = Picker(0.004f, "HUNTER", Hunt);

            Caption(-0.024f, "AGGRESSION");
            for (int i = 0; i < Aggressions.Length; i++)
            {
                float a = Aggressions[i];
                aggression[i] = Button(-0.006f + i * 0.036f, -0.024f, new Vector2(0.031f, 0.022f), "x" + a, TextSize, () =>
                {
                    DevTools.Aggression = a;
                    Say("AGGRESSION x" + a);
                });
            }

            Caption(-0.052f, "NIGHT");
            Button(-0.064f, -0.052f, Arrow, "-", 0.14f, () => Night(-1));
            night = TextUtilities.Label(page, "", 0.15f, Arrow, new Vector3(-0.04f, -0.052f, -0.001f), FontStyles.Bold, color: Crt.Ink);
            Button(-0.016f, -0.052f, Arrow, "+", 0.14f, () => Night(1));
            skip = Button(0.068f, -0.052f, new Vector2(0.11f, 0.022f), "", TextSize, () => Say(game.DevSkip()));

            Button(-0.099f, -0.08f, new Vector2(0.046f, 0.022f), "TASKS", TextSize, () => Say(game.DevFinishTasks()));
            Button(-0.049f, -0.08f, new Vector2(0.046f, 0.022f), "+$10K", TextSize, () => Say(game.DevMoney()));
            Button(0.001f, -0.08f, new Vector2(0.046f, 0.022f), "SUE ME", TextSize, () => Say(game.DevSue()));
            harmless = Button(0.076f, -0.08f, new Vector2(0.094f, 0.022f), "", 0.1f, () =>
            {
                DevTools.Harmless = !DevTools.Harmless;
                Say("HARMLESS " + (DevTools.Harmless ? "ON" : "OFF"));
            });
            feedback = TextUtilities.Label(page, "", 0.08f, new Vector2(0.25f, 0.014f), new Vector3(CaptionX + 0.125f, -0.104f, -0.001f),
                FontStyles.Normal, TextAlignmentOptions.Left, Crt.Line);
            Salvage(0);
            Hunt(0);
        }

        public void Tick()
        {
            night.Show(game.Saved.Night.ToString());
            for (int i = 0; i < Aggressions.Length; i++) aggression[i].Selected = DevTools.Aggression == Aggressions[i];
            harmless.Selected = DevTools.Harmless;
            skip.Label.Show("SKIP " + game.DevSkippable);
            ending.Label.Show("END: " + game.DevPick.ToString().ToUpperInvariant());
            harmless.Label.Show("HARMLESS: " + (DevTools.Harmless ? "ON" : "OFF"));
        }

        void Salvage(int step)
        {
            salvaged = Next(salvaged, step, Cast.Week.Length - 1);
            DevTools.Salvage = salvaged < 0 ? null : Cast.Week[salvaged];
            salvageName.text = salvaged < 0 ? "BY THE DAY" : TextUtilities.Spaced(DevTools.Salvage);
            if (step != 0) Say("NEXT SALVAGE: " + salvageName.text);
        }

        void Hunt(int step)
        {
            hunter = Next(hunter, step, Cast.Week.Length);
            DevTools.Hunter = hunter < 0 ? null : hunter == Cast.Week.Length ? "" : Cast.Week[hunter];
            hunterName.text = hunter < 0 ? "AS SALVAGED" : DevTools.Hunter == "" ? "NOBODY" : TextUtilities.Spaced(DevTools.Hunter);
            if (step != 0) Say("HUNTER FROM THE NEXT NIGHT: " + hunterName.text);
        }

        // a step through -1 to last, round and round
        static int Next(int choice, int step, int last)
        {
            int options = last + 2;
            return (choice + 1 + step + options) % options - 1;
        }

        void End(int step)
        {
            int all = Enum.GetValues(typeof(Ending)).Length;
            game.DevPick = (Ending)(((int)game.DevPick + step + all) % all);
            Say("ENDING PICKED: " + game.DevPick.ToString().ToUpperInvariant());
        }

        void Night(int step)
        {
            game.Saved.SetNight(game.Saved.Night + step);
            Say("NIGHT " + game.Saved.Night + ", SAVED");
        }

        void Say(string what)
        {
            feedback.text = "> " + what;
            LogManager.Info("dev: " + what);
        }

        // a caption, < name >; the name is returned
        TextMeshPro Picker(float y, string caption, Action<int> step)
        {
            Caption(y, caption);
            Button(-0.05f, y, Arrow, "<", 0.12f, () => step(-1));
            Button(0.106f, y, Arrow, ">", 0.12f, () => step(1));
            return TextUtilities.Label(page, "", TextSize, new Vector2(0.13f, 0.022f), new Vector3(0.028f, y, -0.001f), FontStyles.Bold, color: Crt.Ink);
        }

        void Caption(float y, string text) =>
            TextUtilities.Label(page, text, 0.1f, new Vector2(0.07f, 0.02f), new Vector3(CaptionX + 0.035f, y, -0.001f),
                FontStyles.Bold, TextAlignmentOptions.Left, Crt.Line);

        MenuButton Button(float x, float y, Vector2 size, string text, float textSize, Action onPress) =>
            panel.Add(new MenuButton(page, line, new Vector2(x, y), size, text, textSize, onPress));
    }
#endif
}
