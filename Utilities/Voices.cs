using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GtagPizzaSim
{
    // Every sound is in a bundle of its folder's, voices\<character>, compressed; a line is its file's name.
    public static class Voices
    {
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AssetBundle> bundles = new Dictionary<string, AssetBundle>();
        static readonly Dictionary<string, int> lastPlayed = new Dictionary<string, int>();
        static readonly List<AudioSource> sources = new List<AudioSource>();   // every one made here, for Silence
        static AudioSource source;

        // Plays a line; null if it could not.
        public static AudioClip Play(string character, string line)
        {
            AudioClip clip = Clip(character, line);
            if (clip == null) return null;
            if (source == null)
            {
                var host = new GameObject("GtagPizzaSim_Voices");
                Object.DontDestroyOnLoad(host);
                source = Source(host);
            }
            source.PlayOneShot(clip);
            return clip;
        }

        // Plays a line from a point in the room, heard in 3D.
        public static void PlayAt(string character, string line, Vector3 at, float volume = 1f)
        {
            AudioClip clip = Clip(character, line);
            if (clip == null) return;
            var host = new GameObject("GtagPizzaSim_Sound");
            host.transform.position = at;
            AudioSource s = Source(host, false, 1f);
            s.clip = clip;
            s.volume = volume;
            s.Play();
            Object.Destroy(host, clip.length);
        }

        // spatialBlend 0 is flat, heard the same wherever the head is; 1 comes from `on`
        public static AudioSource Source(GameObject on, bool loop = false, float spatialBlend = 0f)
        {
            AudioSource s = on.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = spatialBlend;
            sources.RemoveAll(old => old == null);
            sources.Add(s);
            return s;
        }

        // Stops everything the mod is playing.
        public static void Silence()
        {
            foreach (AudioSource s in sources) if (s != null) s.Stop();
        }

        // A loop ready to Run. line: null for one that gets its clip later
        public static AudioSource Loop(GameObject on, string character, string line, float volume, float spatialBlend = 1f)
        {
            AudioSource s = Source(on, true, spatialBlend);
            s.volume = volume;
            if (line != null) s.clip = Clip(character, line);
            return s;
        }

        // Plays a line on a source of its own, which can then be paused or stopped; null if it could not.
        public static AudioClip PlayOn(AudioSource source, string character, string line)
        {
            source.clip = Clip(character, line);
            if (source.clip != null) source.Play();
            return source.clip;
        }

        // Starts or stops a loop; nothing happens while it already is as asked.
        public static void Run(AudioSource source, bool on)
        {
            if (on && !source.isPlaying && source.clip != null) source.Play();
            else if (!on && source.isPlaying) source.Stop();
        }

        // Plays one of the given lines at random, never the same one twice in a row.
        public static AudioClip PlayRandom(string character, string[] names)
        {
            if (names.Length == 0) return null;
            int last = lastPlayed.TryGetValue(character, out int l) ? l : -1;
            // last+1 + [0, n-2] mod n lands on every index except the last one played
            int i = last < 0 || last >= names.Length || names.Length == 1
                ? Random.Range(0, names.Length)
                : (last + 1 + Random.Range(0, names.Length - 1)) % names.Length;
            lastPlayed[character] = i;
            return Play(character, names[i]);
        }

        // How long a played line lasts: 0 when it did not play, so a wait after it is skipped.
        public static float Length(AudioClip clip) => clip != null ? clip.length : 0f;

        // when a line played now is over
        public static float EndsAt(AudioClip clip) => Time.time + Length(clip);

        // Loads on first use; null if missing, and not retried.
        public static AudioClip Clip(string character, string line)
        {
            string key = character + "/" + line;
            if (cache.TryGetValue(key, out AudioClip cached)) return cached;

            AssetBundle from = Bundle(character);
            AudioClip clip = from != null ? from.LoadAsset<AudioClip>(line) : null;
            if (clip == null) LogManager.Warn("voice line missing: " + key);
            cache[key] = clip;
            return clip;
        }

        static AssetBundle Bundle(string character)
        {
            if (!bundles.TryGetValue(character, out AssetBundle bundle))
                bundles[character] = bundle = AssetBundle.LoadFromFile(Path.Combine(Plugin.Folder, "voices", character.ToLowerInvariant()));
            return bundle;
        }

        public static void Unload()
        {
            foreach (AssetBundle b in bundles.Values) if (b != null) b.Unload(true);
            bundles.Clear();
            cache.Clear();
            lastPlayed.Clear();
            if (source != null) Object.Destroy(source.gameObject);
            source = null;
        }
    }
}
