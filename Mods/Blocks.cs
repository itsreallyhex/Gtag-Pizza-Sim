using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // Plain coloured boxes joined into one mesh, so a whole map is drawn at once. The colours are the pixels of one picture.
    public sealed class Blocks
    {
        const int Most = 256;   // colours; a box takes three
        const float NorthSouth = 0.86f, EastWest = 0.72f;   // or a box of one colour has no edges

        // shared by all the meshes of a minigame
        public sealed class Palette
        {
            readonly List<Color32> colors = new List<Color32>();
            public readonly Texture2D Picture = new Texture2D(Most, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            internal Vector2 Of(Color32 color)
            {
                int i = colors.FindIndex(c => c.r == color.r && c.g == color.g && c.b == color.b);
                if (i < 0)
                {
                    i = Mathf.Min(colors.Count, Most - 1);
                    colors.Add(color);
                    Picture.SetPixel(i, 0, color);
                    Picture.Apply();
                }
                return new Vector2((i + 0.5f) / Most, 0.5f);
            }
        }

        readonly Palette palette;
        public readonly List<Vector3> At = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();

        public Blocks(Palette palette)
        {
            this.palette = palette;
        }

        // four corners, clockwise from where it is seen
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            At.AddRange(new[] { a, b, c, d });
            Uv.AddRange(Enumerable.Repeat(palette.Of(color), 4));
        }

        // flat on the ground, by its south west corner; x is east, y is north
        public void Floor(Vector3 at, float wide, float far, Color32 color) =>
            Quad(at, at + Vector3.forward * far, at + new Vector3(wide, 0f, far), at + Vector3.right * wide, color);

        // turned: degrees around its middle
        public void Box(Vector3 middle, Vector3 size, Color32 color, float turned = 0f) => Box(middle, size, color, Quaternion.Euler(0f, turned, 0f));

        public void Box(Vector3 middle, Vector3 size, Color32 color, Quaternion turned)
        {
            Vector3 half = size / 2f;
            Vector3 P(float x, float y, float z) => middle + turned * new Vector3(x * half.x, y * half.y, z * half.z);
            Color32 front = Darker(color, NorthSouth), side = Darker(color, EastWest);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), color);
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), side);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), front);
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), front);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), side);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), side);
        }

        // a bar from one point to another
        public void Beam(Vector3 from, Vector3 to, float thick, Color32 color) =>
            Box((from + to) / 2f, new Vector3(thick, thick, (to - from).magnitude), color, Quaternion.LookRotation(to - from));

        static Color32 Darker(Color32 c, float by) => new Color32((byte)(c.r * by), (byte)(c.g * by), (byte)(c.b * by), 255);
    }
}
