using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // Numbers that count up one after the other with blips, at FNAF 6's pace: one a frame of its 60, eleven for money far
    // from done, twice that for the total.
    public sealed class CountUp
    {
        const float FramesPerSecond = 60f;
        const float Before = 1f;
        const float Between = 0.5f;
        const float BlipEvery = 0.07f;
        const float FastBlipEvery = 0.04f;

        readonly int[] targets;
        readonly TextMeshPro[] labels;
        readonly int firstMoney;   // from this line on
        int line;
        float shown;
        float wait = Before;
        float nextBlip;

        public CountUp(int[] targets, TextMeshPro[] labels, int firstMoney)
        {
            this.targets = targets;
            this.labels = labels;
            this.firstMoney = firstMoney;
        }

        public bool Done => line == targets.Length;

        // True once, when the last one is there.
        public bool Tick()
        {
            if (Done) return false;
            wait -= Time.deltaTime;
            if (wait > 0f) return false;
            int target = targets[line];
            bool total = line == targets.Length - 1;
            float step = Time.deltaTime * FramesPerSecond * (total ? 2f : 1f);
            shown = Mathf.Min(target, shown + step * (line >= firstMoney && target - shown > 10f ? 11f : 1f));
            labels[line].Show(Mathf.FloorToInt(shown).ToString());
            if (shown < target)
            {
                if (Time.time < nextBlip) return false;
                nextBlip = Time.time + (line >= targets.Length - 2 ? FastBlipEvery : BlipEvery);
                Voices.Play("Office", "blip");
                return false;
            }
            line++;
            shown = 0f;
            wait = Between;
            return Done;
        }

        public void Finish()
        {
            for (; line < targets.Length; line++) labels[line].Show(targets[line].ToString());
        }
    }
}
