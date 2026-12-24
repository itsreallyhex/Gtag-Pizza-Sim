using UnityEngine;

namespace GtagPizzaSim
{
    // Our salvage rule, not FNAF 6's: while the player reads the checklist, the animatronic makes one move, to a random pose. A shock
    // undoes it; looking up, missing it and reading on brings the attack. Someone who never looks up is attacked too, only later.
    // In VR it stays in the corner of the eye, where a jump is seen at once, so it creeps, and freezes when the player looks up.
    public sealed class SalvageThreat
    {
        const float LookedUp = 0.5f;     // seconds off the clipboard that count as a look, not a slip of the hand
        const float MissedWait = 3f;     // seconds of reading, on average, from a missed move to the attack

        float away;

        public bool Moved { get; private set; }

        // the player looked up at the finished move and went back to reading
        public bool Missed { get; private set; }

        public void Reset()
        {
            Moved = Missed = false;
            away = 0f;
        }

        // seen: 0..1, how much the player is looking at the clipboard. True when it attacks.
        public bool Tick(float seen, Animatronic who)
        {
            who.CreepOn(seen * Time.deltaTime);
            // a half-made move is no fair warning, so neither a look nor the attack counts yet
            if (Moved && who.Creeping) return false;
            if (seen <= 0f)
            {
                away += Time.deltaTime;
                return false;
            }
            if (Moved && away >= LookedUp) Missed = true;
            away = 0f;
            // a chance per frame scaled by the frame's length, so 72 Hz and 120 Hz headsets get the same pace
            float wait = Missed ? MissedWait : who.MeanWait;
            return Random.value < 1f - Mathf.Exp(-seen * DevTools.Aggression * Time.deltaTime / wait) && Advance(who);
        }

        // its next act at once; true when it is the attack
        public bool Advance(Animatronic who)
        {
            if (Moved) return !DevTools.Harmless;
            Moved = true;
            string pose = who.Shifts[Random.Range(0, who.Shifts.Length)];
            who.Creep(pose);
            LogManager.Info(who.Name + " creeps toward " + pose);
            return false;
        }
    }
}
