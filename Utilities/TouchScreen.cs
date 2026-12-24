using System;
using System.Collections.Generic;
using UnityEngine;

namespace GtagPizzaSim
{
    // The buttons of a flat screen, pressed where a hand lands: GT's own press on the way in, up to 7 cm beside that, and again
    // whatever the hand brushes. Here one push is one press, on the nearest button. The screen's units are metres, and the
    // player is on its -Z side.
    public sealed class TouchScreen : MonoBehaviour
    {
        const float Reach = 0.07f;       // a hand this close is pressing: measured, a real press gets within 5 cm, one brushing past 8
        const float Free = 0.09f;        // this far off, its next reach is a new press
        const float Pull = 0.025f;       // so is a pull back of this much and a push in again: quick taps never go as far as Free
        const float Push = 0.015f;
        const float Settle = 0.05f;      // landed: this many seconds with no move further in or along the glass
        const float MoveIn = 0.003f;
        const float MoveAlong = 0.01f;
        const float TurnBack = 0.01f;    // a quick tap never settles, it turns back
        const float Miss = 0.03f;        // a landing further than this from every button presses nothing

        sealed class Hand
        {
            public bool Left;
            public bool Touching;
            public bool Spent;    // it has pressed, and has not come in again yet
            public bool Pulled;   // spent, and pulled back
            public float Turn;    // spent: the furthest in it got, or once pulled, the furthest out
            public Vector3 At;    // the furthest in it got, and where along the glass
            public float Since;
        }

        readonly Hand left = new Hand { Left = true };
        readonly Hand right = new Hand();
        readonly List<(Transform Part, Action OnPress)> buttons = new List<(Transform, Action)>();
        Bounds area;   // round every button, shown or not, so a page changing under a hand doesn't free it

        // part: a box whose scale is its size in metres
        public void Add(Transform part, Action onPress)
        {
            Bounds box = Box(part);
            box.Expand(Miss * 2f);
            if (buttons.Count == 0) area = box;
            else area.Encapsulate(box);
            buttons.Add((part, onPress));
        }

        void Update()
        {
            Follow(left, GorillaTagger.Instance.leftHandTriggerCollider);
            Follow(right, GorillaTagger.Instance.rightHandTriggerCollider);
        }

        void Follow(Hand hand, GameObject trigger)
        {
            // the game switches a hand off while the Steam overlay is open
            if (!trigger.activeInHierarchy)
            {
                hand.Touching = hand.Spent = false;
                return;
            }
            Vector3 at = transform.InverseTransformPoint(trigger.transform.position);
            bool over = area.Contains((Vector2)at), near = over && at.z > -Free;
            if (hand.Spent)
            {
                if (near && !PushedAgain(hand, at.z)) return;
                hand.Spent = false;
                if (!near) return;
            }

            bool done = hand.Touching;   // it left without settling
            if (over && at.z > -Reach)
            {
                if (!hand.Touching || at.z > hand.At.z + MoveIn) Land(hand, at);
                else if (((Vector2)(at - hand.At)).magnitude > MoveAlong) Land(hand, new Vector3(at.x, at.y, hand.At.z));
                hand.Touching = true;
                done = Time.time - hand.Since >= Settle || at.z < hand.At.z - TurnBack;
            }
            if (!done) return;
            hand.Touching = false;
            hand.Spent = near;
            hand.Pulled = false;
            hand.Turn = at.z;
            Press(hand);
        }

        static bool PushedAgain(Hand hand, float z)
        {
            if (hand.Pulled)
            {
                hand.Turn = Mathf.Min(hand.Turn, z);
                return z >= hand.Turn + Push && z > -Reach;
            }
            hand.Turn = Mathf.Max(hand.Turn, z);
            if (z < hand.Turn - Pull) (hand.Pulled, hand.Turn) = (true, z);
            return false;
        }

        static void Land(Hand hand, Vector3 at)
        {
            hand.At = at;
            hand.Since = Time.time;
        }

        void Press(Hand hand)
        {
            Action nearest = null;
            float least = Miss * Miss;
            foreach ((Transform part, Action onPress) in buttons)
            {
                if (!part.gameObject.activeInHierarchy) continue;
                float away = Box(part).SqrDistance((Vector2)hand.At);
                if (away > least) continue;
                least = away;
                nearest = onPress;
            }
            if (nearest == null) return;
            ControllerUtilities.Tap(hand.Left);
            nearest();
        }

        // where the button is on the glass, flat
        Bounds Box(Transform part) => new Bounds((Vector2)transform.InverseTransformPoint(part.position), (Vector2)part.localScale);
    }
}
