using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's narrator explaining the game, from a part of the room; his speech can be muted in its first seconds, as with
    // the game's MUTE VOICE. He goes with that part.
    public sealed class Narrator
    {
        const float MuteFor = 20f;

        readonly AudioSource source;
        float muteUntil;

        public Narrator(GameObject from)
        {
            source = Voices.Source(from, false, 1f);
        }

        public bool Talking => source.isPlaying;

        public bool CanMute => Talking && Time.time < muteUntil;

        public void Say(string line, bool mutable = true)
        {
            muteUntil = mutable ? Time.time + MuteFor : 0f;
            Voices.PlayOn(source, "Narrator", line);
        }

        public void Mute()
        {
            if (CanMute) source.Stop();
        }
    }
}
