using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    public static class TextUtilities
    {
        static TMP_FontAsset font, pixel;

        // the game's default, LiberationSans SDF
        public static TMP_FontAsset Font => font != null ? font : font = TMP_Settings.defaultFontAsset ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();

        // the one on GT's own signs, or the default without it
        public static TMP_FontAsset Pixel => pixel != null ? pixel : pixel = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f.name == "UtopiumPixel SDF") ?? Font;

        // Text read from the parent's -Z side, like a quad. box and at are in the parent's units.
        public static TextMeshPro Label(Transform parent, string text, float size, Vector2 box, Vector3 at,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            TextMeshPro tmp = parent.Child("Text", at).gameObject.AddComponent<TextMeshPro>();
            if (Font != null) tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color ?? Color.white;
            tmp.alignment = align;
            tmp.rectTransform.sizeDelta = box;
            return tmp;
        }

        // "ScrapBaby" to "SCRAP BABY"
        public static string Spaced(string name) => Regex.Replace(name, "(?<!^)([A-Z])", " $1").ToUpperInvariant();

        // only when it changed, so a label set every frame is not rebuilt every frame
        public static void Show(this TMP_Text label, string text)
        {
            if (label.text != text) label.text = text;
        }
    }
}
