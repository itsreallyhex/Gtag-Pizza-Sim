using UnityEngine;

namespace GtagPizzaSim
{
    // The salvage checklist, held in the left hand like a mod menu and ticked with the right hand's pointer.
    public sealed class Clipboard
    {
        // On the left controller, 5 cm along its +X, read from that side with its top along +Z.
        static readonly Vector3 HandOffset = new Vector3(0.05f, 0f, 0f);
        // Half sizes on the model, in metres: the board, a choice and a tick box; then from the No column to Unsure.
        static readonly Vector2 BoardHalf = new Vector2(0.12f, 0.165f);
        static readonly Vector2 ChoiceHit = new Vector2(0.100f, 0.025f);
        static readonly Vector2 BoxHit = new Vector2(0.020f, 0.017f);
        const float NoToUnsure = 0.080f;
        static readonly Vector2 InkLine = new Vector2(0.118f, 0.0016f);
        const float InkLift = 0.0006f;
        const float InkLeft = 0.0115f;
        static readonly string[] Columns = { "No", "Yes", "Unsure" };
        const int Rows = 5;
        // how far from the centre of the view the board still counts as read: fully within the first, not at all past the second
        const float ReadFully = 15f;
        const float ReadNotAtAll = 35f;

        readonly Transform board;
        readonly Vector3 upLocal;
        readonly Vector3 rightLocal;
        readonly Vector3 frontLocal;
        readonly Quaternion inHand;
        readonly GameObject choicePage;
        readonly Transform throwHit;
        readonly Transform proceedHit;
        readonly Transform[,] boxes = new Transform[Rows, 3];
        readonly GameObject[,] ticks = new GameObject[Rows, 3];
        readonly bool opening;
        readonly bool canProceed;
        Material ink;
        bool reading;

        // checklistOnly: no throw-or-keep page first, as in the opening. canProceed: off when there is nobody to salvage.
        public Clipboard(Transform board, bool checklistOnly = false, bool canProceed = true)
        {
            this.canProceed = canProceed;
            this.board = board;
            opening = checklistOnly;
            LastRead = Time.time;
            choicePage = Part("PageChoice").gameObject;
            choicePage.SetActive(!checklistOnly);
            throwHit = Part("Hit_Throw");
            proceedHit = Part("Hit_Proceed");
            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Columns.Length; col++)
                {
                    string tag = "R" + (row + 1) + "_" + Columns[col];
                    boxes[row, col] = Part("Hit_" + tag);
                    ticks[row, col] = Part("Tick_" + tag).gameObject;
                    ticks[row, col].SetActive(false);
                }

            // The page's own frame, read from its marks so the model's axes never matter.
            Vector3 top = boxes[0, 0].position;
            upLocal = board.InverseTransformDirection(top - boxes[Rows - 1, 0].position).normalized;
            rightLocal = board.InverseTransformDirection(boxes[0, 2].position - top).normalized;
            frontLocal = Vector3.Cross(upLocal, rightLocal);
            inHand = Quaternion.LookRotation(Vector3.right, Vector3.forward) * Quaternion.Inverse(Quaternion.LookRotation(frontLocal, upLocal));
            if (!canProceed) CrossOut();
            board.SetParent(GorillaTagger.Instance.leftHandTransform, true);
        }

        // the page as it is held now
        Vector3 Front => board.TransformDirection(frontLocal);
        Vector3 Up => board.TransformDirection(upLocal);
        Vector3 Right => board.TransformDirection(rightLocal);
        float ModelToWorld => Vector3.Distance(boxes[0, 0].position, boxes[0, 2].position) / NoToUnsure;

        // False once the player throws the animatronic back, else null. Keeping her is the tape's end with the list filled.
        // No pointer while the wrist menu has it: the board is put away, as both sit on the left hand.
        public bool? Tick(Pointer pointer, ControllerInputPoller poller)
        {
            board.gameObject.SetActive(pointer != null);
            if (pointer == null)
            {
                reading = false;
                return null;
            }
            Transform hand = board.parent;
            board.localRotation = inHand;
            board.localPosition = hand.LocalMetres(HandOffset);
            Read();

            bool onBoard = pointer.Aim(throwHit.position, Front, board.position, BoardHalf * ModelToWorld, Right, Up, out Vector3 hit);
            if (!pointer.Clicked(poller) || !onBoard) return null;
            return Choose(hit);
        }

        // 0..1: how much the player is reading the board. Its back, or the board put away, counts for nothing.
        public float Seen(Transform head)
        {
            if (!board.gameObject.activeInHierarchy) return 0f;
            Vector3 toBoard = board.position - head.position;
            if (Vector3.Dot(Front, toBoard) >= 0f) return 0f;
            return Mathf.InverseLerp(ReadNotAtAll, ReadFully, Vector3.Angle(head.forward, toBoard));
        }

        public void Dispose()
        {
            if (board != null) Object.Destroy(board.gameObject);
            MaterialUtilities.Destroy(ink);
        }

        // FNAF 6 takes the proceed line away; ours is printed on the page
        void CrossOut()
        {
            ink = MaterialUtilities.Unlit(Color.black);
            Transform line = MaterialUtilities.Quad(null, ink, Vector3.zero, InkLine * ModelToWorld);
            line.SetPositionAndRotation(proceedHit.position + (Front * InkLift - Right * InkLeft) * ModelToWorld, Quaternion.LookRotation(-Front, Up));
            line.SetParent(choicePage.transform, true);
        }

        bool? Choose(Vector3 hit)
        {
            bool On(Transform part, Vector2 half)
            {
                bool on = Pointer.Over(hit, part.position, half * ModelToWorld, Right, Up);
                if (on) ControllerUtilities.Click();
                return on;
            }

            if (choicePage.activeSelf)
            {
                if (On(throwHit, ChoiceHit)) return false;
                if (canProceed && On(proceedHit, ChoiceHit)) choicePage.SetActive(false);
                return null;
            }

            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Columns.Length; col++)
                    if (On(boxes[row, col], BoxHit))
                    {
                        Voices.Play("Sfx", "mark");
                        for (int k = 0; k < Columns.Length; k++) ticks[row, k].SetActive(k == col);
                    }
            return null;
        }

        public bool Proceeded => !choicePage.activeSelf;

        // when the board was last held up to read
        public float LastRead { get; private set; }

        // FNAF 6 turns a page as the board goes up and as it goes down; its opening has no page sounds.
        // Up once fully read, down once not read at all, so a glance at the edge does not flap.
        void Read()
        {
            float seen = Seen(PlayerUtilities.Head);
            bool was = reading;
            if (seen >= 1f) reading = true;
            else if (seen <= 0f) reading = false;
            if (reading) LastRead = Time.time;
            if (reading != was && !opening) Voices.Play("Sfx", reading ? "pageturn1" : "pageturn2");
        }

        Transform Part(string name) => board.FindDeep("Clipboard_" + name);
    }
}
