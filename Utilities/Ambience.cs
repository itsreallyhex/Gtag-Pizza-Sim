using UnityEngine;

namespace GtagPizzaSim
{
    // A room's background loops, from <game>\GtagPizzaSim\voices\Ambience. Low enough that voice lines play over them.
    public sealed class Ambience
    {
        readonly string[] names;
        readonly float[] volumes;
        AudioSource[] sources;

        public Ambience(string[] names, float[] volumes)
        {
            this.names = names;
            this.volumes = volumes;
        }

        // level 0..1 follows the screen fade; playing false stops and starts over next visit
        public void Tick(bool playing, float level)
        {
            if (sources == null)
            {
                if (!playing) return;
                Make();
            }
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] == null) continue;
                sources[i].volume = volumes[i] * level;
                Voices.Run(sources[i], playing);
            }
        }

        public void Dispose()
        {
            if (sources != null && sources.Length > 0 && sources[0] != null) Object.Destroy(sources[0].gameObject);
            sources = null;
        }

        void Make()
        {
            var host = new GameObject("GtagPizzaSim_Ambience");
            Object.DontDestroyOnLoad(host);
            sources = new AudioSource[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                sources[i] = Voices.Loop(host, "Ambience", names[i], 0f, 0f);
                sources[i].priority = 200;   // the first to go if the game runs out of voices, never a line
            }
        }
    }
}
