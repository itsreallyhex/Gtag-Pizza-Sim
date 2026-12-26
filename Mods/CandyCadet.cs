using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's Candy Cadet: pressed, he nearly always says to come back later, and now and then tells one of his stories.
    public sealed class CandyCadet
    {
        const int Presses = 50;   // each story comes up once in this many; FNAF 6: 100
        static readonly string[] Stories = { "story1", "story2b", "story3b" };
        static string told;       // the last one, never told twice in a row

        readonly AudioSource voice;
        bool telling;
        bool met;                 // this morning

        public CandyCadet(GameObject on)
        {
            voice = Voices.Source(on, false, 1f);
        }

        // The shop's music stops for a story, as in FNAF 6.
        public bool Telling => telling && voice.isPlaying;

        public void Press()
        {
            if (voice.isPlaying) return;
            telling = DevTools.Story || Random.Range(0, Presses) < Stories.Length;
            DevTools.Story = false;
            if (telling) told = Stories.Where(s => s != told).ToList().Pick();
            string line = telling ? told : met ? "returnlater" : "Iamcadet";
            met = true;
            LogManager.Info("Candy Cadet: " + line);
            Voices.PlayOn(voice, "CandyCadet", line);
        }
    }
}
