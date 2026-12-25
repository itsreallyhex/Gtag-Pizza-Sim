using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's own pages on a panel in the hand, laid out in a frame that is its 1920x1080 by 3, from the top left: pieces of its
    // pictures (pictures\<folder>), buttons over them and numbers. Lay it out, then Load.
    public sealed class Sheet
    {
        public const float Metres = 0.38f / 640f;   // of one unit of the frame
        public static readonly Rect Page = new Rect(0f, 0f, 640f, 360f);
        static readonly Color Paper = new Color(0.85f, 0.85f, 0.85f);   // white glares in the dark room

        readonly Panel panel;
        readonly Pictures pictures;
        readonly Dictionary<Material, string> fixedLooks = new Dictionary<Material, string>();   // the ones whose picture never changes

        public Sheet(Panel panel, string folder)
        {
            this.panel = panel;
            pictures = new Pictures(folder);
        }

        // While the screen is black: what is on the sheet for good, and the names of what will be Set.
        public IEnumerator Load(IEnumerable<string> names)
        {
            yield return pictures.Load(names.Concat(fixedLooks.Values));
            foreach (var m in fixedLooks) m.Key.mainTexture = pictures[m.Value];
        }

        public bool Has(string name) => pictures.Has(name);

        public void Set(Material look, string name) => look.mainTexture = pictures[name];

        public static Material Look(Transform picture) => picture.GetComponent<Renderer>().sharedMaterial;

        // name: null for one that is Set later. over: metres in front of the page
        public Transform Picture(Transform page, string name, Rect at, float over)
        {
            Material look = panel.Paint(Paper);
            if (name != null) fixedLooks[look] = name;
            Vector2 middle = Middle(at);
            return MaterialUtilities.Quad(page, look, new Vector3(middle.x, middle.y, -over), at.size * Metres);
        }

        // a piece of the page whose picture is Set later
        public Material Slot(Transform page, Rect at, float over) => Look(Picture(page, null, at, over));

        // name: its own picture; null when it is drawn on the page already
        public GameObject Button(Transform page, string name, Rect at, Action onPress)
        {
            MenuButton b = panel.Add(new MenuButton(page, Middle(at), at.size * Metres, onPress));
            if (name != null) Picture(b.Root, name, at, 0f).localPosition = Vector3.zero;
            return b.Root.gameObject;
        }

        public static TextMeshPro Text(Transform page, Rect at, float size, TextAlignmentOptions align, Color color, FontStyles style = FontStyles.Normal)
        {
            Vector2 middle = Middle(at);
            return TextUtilities.Label(page, "", size, at.size * Metres, new Vector3(middle.x, middle.y, -0.0015f), style, align, color * Paper);
        }

        public static Vector2 Middle(Rect at) => new Vector2(at.center.x - Page.width / 2f, Page.height / 2f - at.center.y) * Metres;

        public void Dispose() => pictures.Dispose();
    }
}
