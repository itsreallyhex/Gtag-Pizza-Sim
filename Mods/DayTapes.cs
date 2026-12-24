using UnityEngine;

namespace GtagPizzaSim
{
    // What a normal day plays from the cassette, from FNAF 6's code (frame 15): Henry starts 2 s in (Part2A on the first
    // salvage only, then Part2C) and the throw/proceed page waits for him; the cassette skips him after 10 s. Proceed starts
    // the five prompts, which the cassette pauses, and their end keeps the animatronic. The ticks are never checked.
    public sealed class DayTapes
    {
        const float HenryAfter = 2f;
        const float SkipAfter = 10f;
        // each next prompt waits until the board was read this recently: what makes the player look away from her
        const float ReadWithin = 10f;
        static readonly string[] Lines = { "prompt1", "prompt2", "prompt3", "prompt4", "prompt5", "complete" };

        readonly Tape henry;
        readonly Tape tape;
        readonly float henryAt;

        // made once the player has arrived, as Henry's 2 s count from there
        public DayTapes(Transform cassette, bool firstSalvage)
        {
            henry = new Tape(cassette, firstSalvage ? new[] { "Part2A", "Part2C" } : new[] { "Part2C" }, clicks: false);
            tape = new Tape(cassette, Lines);
            henryAt = Time.time + HenryAfter;
            ModButton.Attach(cassette, Press);
        }

        public bool HenryTalking => !henry.Over;

        // she starts with the first prompt, as FNAF 6's aggression does
        public bool Started => tape.Started;

        // True on the frame the tape ends.
        public bool Tick(Clipboard board)
        {
            if (Time.time >= henryAt) henry.Start();
            henry.Tick();
            if (board.Proceeded) tape.Start();
            return tape.Tick(Time.time - board.LastRead <= ReadWithin);
        }

        public void Stop()
        {
            henry.Stop();
            tape.Stop();
        }

        // FNAF 6's skip button while Henry talks, its pause button once the tape runs
        void Press()
        {
            if (HenryTalking)
            {
                if (Time.time >= henryAt + SkipAfter) henry.Stop();
            }
            else if (tape.Started) tape.Press();
        }
    }
}
