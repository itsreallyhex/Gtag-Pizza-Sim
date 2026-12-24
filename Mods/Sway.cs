using System.Collections.Generic;
using UnityEngine;

namespace GtagPizzaSim
{
    // How a cheap animatronic moves: all of it, or one part, swings there and back about a fixed line. Mr. Hugs and
    // Mr. Can-Do as measured on FNAF 6's frames; it has one picture each of the others, so theirs is ours.
    // The bigger ones go between two poses kept in their mesh, FNAF 6's two ends of the move.
    public sealed class Sway
    {
        const float SwingTime = 2f / 3f;   // from one side to the other
        // The bigger ones' seconds there and back, timed on the walkthrough for the first three; the rest are not in it, so theirs are guesses.
        static readonly Dictionary<string, float> Loops = new Dictionary<string, float>
        {
            ["HappyFrog"] = 0.67f, ["MrHippo"] = 0.63f, ["Pigpatch"] = 0.57f,
            ["Neddbear"] = 0.64f, ["OrvilleElephant"] = 0.64f,
            ["RockstarFreddy"] = 0.64f, ["RockstarBonnie"] = 0.6f, ["RockstarChica"] = 0.6f, ["RockstarFoxy"] = 0.67f,
            ["MusicMan"] = 0.6f, ["ElChip"] = 0.6f, ["FuntimeChica"] = 0.67f,
        };

        readonly SkinnedMeshRenderer poses;   // the bigger ones'; the rest below is for the others
        readonly float loop;   // seconds, there and back
        readonly Transform part;
        readonly Quaternion rest;
        readonly Vector3 restAt;
        readonly Vector3 axis;    // in the thing's own space, as is pivot
        readonly Vector3 pivot;
        readonly float middle;    // degrees
        readonly float swing;
        readonly float offset;

        Sway(Transform thing, string name, Vector3 worldAxis, float swing, float middle, float height)
        {
            part = thing.FindDeep(name);
            rest = part.localRotation;
            restAt = part.localPosition;
            axis = thing.InverseTransformDirection(worldAxis);
            pivot = thing.InverseTransformPoint(thing.position + Vector3.up * height);
            this.swing = swing;
            this.middle = middle;
            offset = Random.value;   // or two bought together move as one
        }

        Sway(Transform thing, string id, float loop)
        {
            poses = thing.FindDeep(id + "_junk_" + id).GetComponent<SkinnedMeshRenderer>();
            this.loop = loop;
            offset = Random.value;
        }

        // null for anything that stands still. Call before the thing is turned.
        public static Sway Of(string id, Transform thing)
        {
            string body = id + "_junk_" + id;
            switch (id)
            {
                case "MrHugs": return new Sway(thing, body, Vector3.up, 13.6f, 1.6f, 0f);
                case "MrCanDo": return new Sway(thing, "MrCanDo_Swing_junk_MrCanDo", Vector3.forward, 4.3f, 0f, 0.8f);   // the balloon on its string
                case "BucketBob": return new Sway(thing, body, Vector3.up, 7f, 0f, 0f);
                case "PanStan": return new Sway(thing, body, Vector3.up, 7f, 0f, 0f);
                case "NumberOneCrate": return new Sway(thing, body, Vector3.up, 5f, 0f, 0f);
                default: return Loops.TryGetValue(id, out float loop) ? new Sway(thing, id, loop) : null;
            }
        }

        public void Tick()
        {
            if (poses != null)
            {
                poses.SetBlendShapeWeight(0, 50f - 50f * Mathf.Cos(2f * Mathf.PI * (Time.time / loop + offset)));
                return;
            }
            float angle = middle + swing * Mathf.Cos(Mathf.PI * (Time.time / SwingTime + 2f * offset));
            Quaternion turn = Quaternion.AngleAxis(angle, axis);
            part.localRotation = turn * rest;
            part.localPosition = pivot + turn * (restAt - pivot);
        }
    }
}
