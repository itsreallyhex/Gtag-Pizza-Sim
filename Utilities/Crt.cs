using System;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's computer look, for the office's CRT, the gauge and the wrist menu: its colours and the parts of a screen
    public static class Crt
    {
        public static readonly Color Glass = new Color32(22, 32, 62, 255);
        public static readonly Color Line = new Color32(140, 172, 228, 255);
        public static readonly Color Ink = new Color32(185, 205, 240, 255);
        public static readonly Color Dim = new Color32(70, 90, 135, 255);
        public static readonly Color Fill = new Color32(40, 70, 130, 255);
        public static readonly Color Off = new Color(0.004f, 0.004f, 0.006f);

        public const float Depth = 0.004f;   // the pressable parts lie almost flat on the glass, as in FNAF 6
        public const float Outline = 0.002f;
        const float OffGlass = 0.003f;   // past the glass's front face

        // a panel just off the CRT's glass; size is the glass's
        public static Transform OverGlass(string name, Transform glass, Quaternion facing, out Vector2 size)
        {
            Bounds g = glass.GetComponent<Renderer>().bounds;
            Vector3 towardPlayer = facing * Vector3.back;
            Transform p = glass.root.ChildInMetres(name, g.center + towardPlayer * (Mathf.Abs(Vector3.Dot(g.extents, towardPlayer)) + OffGlass), facing);
            size = new Vector2(Mathf.Abs(Vector3.Dot(g.size, p.right)), Mathf.Abs(Vector3.Dot(g.size, p.up)));
            return p;
        }

        // under a TouchScreen
        public static Transform Button(Transform parent, Material face, Vector2 at, Vector2 size, Action onPress)
        {
            Transform b = MaterialUtilities.Primitive(PrimitiveType.Cube, face, parent);
            b.localPosition = new Vector3(at.x, at.y, -Depth / 2f);
            b.localScale = new Vector3(size.x, size.y, Depth);
            parent.GetComponentInParent<TouchScreen>(true).Add(b, onPress);
            return b;
        }
    }
}
