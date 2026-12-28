using System;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GtagPizzaSim
{
    // The way in: a copy of the treehouse's game-mode button on the forest wall, labelled for the mod. A copy, so it has
    // the game's own look, tap sound and haptics; it lives under the treehouse, so it goes and comes back with the forest.
    public static class StartButton
    {
        const string Parent = "Environment Objects/LocalObjects_Prefab/TreeRoom";
        const string Label = "GTAG PIZZASIM";
        const float Size = 3f;        // times the mode buttons, to read from across the treehouse
        const float OffWall = 0.015f * Size;

        // on the passage wall left of the treehouse's poster table; the key sits right of the spot, so that key and label
        // (on its left) are centred on it
        static readonly Vector3 Spot = new Vector3(-62.652f, 12.357f, -82.729f);
        static readonly Vector3 WallNormal = new Vector3(-0.978f, -0.150f, -0.148f);

        // metres left and up of the button
        static readonly Vector2 SignAt = new Vector2(0.37f, 0.33f);
        static readonly Vector2 UpdateAt = new Vector2(0f, -0.2f);
        static readonly Vector2 SignBox = new Vector2(1.4f, 0.4f);
        const float SignSize = 0.5f;
        static readonly Color SignColor = new Color(1f, 0.4f, 0.35f);

        // null until the forest and its mode buttons are loaded. letGo: closes the mod's open files, for an update
        public static ModButton TryCreate(Action onPress, Action letGo)
        {
            GameObject tree = GameObject.Find(Parent);
            if (tree == null) return null;
            ModeSelectButton source = Object.FindAnyObjectByType<ModeSelectButton>();
            if (source == null) return null;

            Sign sign = null;
            ModButton start = Key(source, tree.transform, "GtagPizzaSimButton", Label, Spot + WallNormal * OffWall, () =>
            {
                if (!sign.Clear()) return;
                if (Updater.Now == Updater.Step.Ready) Updater.Look();   // takes the sign down
                onPress();
            });
            Transform t = start.transform;
            ModButton update = Key(source, t, "GtagPizzaSimUpdate", "", At(t, UpdateAt), Updater.Fetch);
            Transform board = t.ChildInMetres("Sign", At(t, SignAt), Quaternion.LookRotation(-WallNormal, Vector3.up));
            TMP_Text text = TextUtilities.Label(board, "", SignSize, SignBox, Vector3.zero, FontStyles.UpperCase, TextAlignmentOptions.Bottom, SignColor);
            if (Title(t) is TMP_Text title) text.font = title.font;
            sign = Sign.On(start.gameObject, text, update.gameObject, letGo);
            Updater.Look();
            return start;
        }

        static TMP_Text Title(Transform button) => button.Find("Title")?.GetComponent<TMP_Text>();

        static Vector3 At(Transform button, Vector2 metres) => button.position + button.right * metres.x + button.up * metres.y;

        static ModButton Key(ModeSelectButton source, Transform parent, string name, string label, Vector3 at, Action onPress)
        {
            GameObject copy = Object.Instantiate(source.gameObject, parent);
            copy.name = name;
            // before its Start, so it never hooks the game-mode callbacks
            Object.DestroyImmediate(copy.GetComponent<ModeSelectButton>());
            Transform t = copy.transform;
            // its +z faces the player, as on the mode selector
            t.SetPositionAndRotation(at, Quaternion.LookRotation(WallNormal, Vector3.up));
            t.localScale = Vector3.one * (source.transform.lossyScale.x * Size / parent.lossyScale.x);
            foreach (Transform child in t) child.gameObject.SetActive(child.name == "Title");
            // the game switches the mode buttons off while you are far from them (StaticLodManager), and a copy made then stays off
            copy.GetComponent<Collider>().enabled = true;
            var look = copy.GetComponent<MeshRenderer>();
            look.enabled = true;
            if (Title(t) is TMP_Text title)
            {
                title.enabled = true;
                title.text = label;
            }

            ModButton button = ModButton.Add(copy, look, source.unpressedMaterial, source.pressedMaterial, onPress);
            button.pressButtonSoundIndex = source.pressButtonSoundIndex;
            button.debounceTime = source.debounceTime;
            button.buttonRenderer.sharedMaterial = source.unpressedMaterial;
            return button;
        }

        // The text over the button: what is missing or new. The second button shows only while there is something to get.
        sealed class Sign : MonoBehaviour
        {
            TMP_Text text;
            GameObject update;
            Action letGo;
            string missing;

            public static Sign On(GameObject button, TMP_Text text, GameObject update, Action letGo)
            {
                Sign sign = button.AddComponent<Sign>();
                (sign.text, sign.update, sign.letGo, sign.missing) = (text, update, letGo, ModFiles.Missing());
                sign.Update();
                return sign;
            }

            // may the game start; the files are looked for again, so putting them back is enough
            public bool Clear() => !Updater.Busy && (missing = ModFiles.Missing()) == "";

            void Update()
            {
                if (Updater.Now == Updater.Step.Got)
                {
                    Updater.PutInPlace(letGo);
                    missing = ModFiles.Missing();
                }
                update.SetActive(Updater.CanFetch || CouldNotLook);
                if (Title(update.transform) is TMP_Text verb) verb.Show(Verb);
                text.Show(Words());
            }

            // with the DLL alone they never had a zip, and at first every file is missing: not an update yet
            bool Alone => Updater.OnlyFiles || Plugin.DllAlone && missing != "";

            string Verb => Alone ? "DOWNLOAD" : "UPDATE";

            bool CouldNotLook => Alone && Updater.Now == Updater.Step.Idle && missing != "";

            string Words()
            {
                bool alone = Alone, all = missing == "";
                string press = "\nPRESS " + Verb;
                switch (Updater.Now)
                {
                    case Updater.Step.Offered:
                        if (alone) return (all ? "NEW GAME FILES ARE READY" : "THE GAME FILES ARE NOT HERE YET") + press + ", " + Updater.Size;
                        return (all ? "AN UPDATE IS READY" : missing + press) + ", " + Updater.Size;
                    case Updater.Step.Getting: return "DOWNLOADING " + Updater.Percent + "%";
                    case Updater.Step.Done: return (alone ? "ALL FILES ARE HERE" : "UPDATED") + "\nRESTART THE GAME";
                    case Updater.Step.Ready: return "ALL FILES ARE HERE\nPRESS " + Label;
                    case Updater.Step.Failed: return (alone ? "THE DOWNLOAD STOPPED" : "THE UPDATE FAILED") + "\nPRESS IT TO CONTINUE";
                    default:
                        if (all) return "";
                        if (!alone) return missing + "\nUNPACK THE WHOLE ZIP AGAIN";
                        return CouldNotLook ? "NO INTERNET?" + press + " TO LOOK AGAIN" : "LOOKING FOR THE GAME FILES";
                }
            }
        }
    }
}
