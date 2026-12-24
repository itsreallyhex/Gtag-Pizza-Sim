using UnityEngine;

namespace GtagPizzaSim
{
    // Henry's lines in order, from the salvage table's tape player: a press plays or pauses it.
    public sealed class Tape
    {
        const string Voice = "Henry";

        readonly AudioSource source;
        readonly string[] lines;
        readonly bool clicks;
        int next;
        bool paused;
        bool over;

        // clicks: the cassette's stop click at the end
        public Tape(Transform player, string[] lines, bool clicks = true)
        {
            this.lines = lines;
            this.clicks = clicks;
            // flat like the other voices, so the balance with the ambience holds
            source = Voices.Source(player.gameObject);
            // loaded now, while the screen is black: a long line takes a moment to read
            foreach (string line in lines) Voices.Clip(Voice, line);
        }

        // played to its end, or stopped
        public bool Over => over;

        public bool Started => next > 0;

        public void Press()
        {
            if (over) return;
            if (next == 0)
            {
                Voices.Play("Sfx", "tapeplay");
                Start();
                return;
            }
            paused = !paused;
            Voices.Play("Sfx", paused ? "tapestop" : "tapeplay");
            if (paused) source.Pause();
            else source.UnPause();
        }

        // From the first line, with no click; does nothing once started.
        public void Start()
        {
            if (!over && next == 0) PlayNext();
        }

        // Silent, and over for good.
        public void Stop()
        {
            source.Stop();
            over = true;
        }

        // True on the frame it ends by itself, not when stopped. allowNext false holds the next line back until it turns true.
        public bool Tick(bool allowNext = true)
        {
            if (over || paused || next == 0 || source.isPlaying) return false;
            if (next < lines.Length)
            {
                if (allowNext) PlayNext();
                return false;
            }
            // the last line is done, or was missing
            if (clicks) Voices.Play("Sfx", "tapestop");
            over = true;
            return true;
        }

        void PlayNext()
        {
            string line = lines[next++];
            bool played = Voices.PlayOn(source, Voice, line) != null;
            LogManager.Info("tape: " + line + (played ? "" : " (missing)"));
        }
    }
}
