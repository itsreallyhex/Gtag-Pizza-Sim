using System;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's vent map on the CRT, laid out as the game's own map picture: rooms 1-15, with 12 and 13 the
    // ducts at the two openings and YOU between them. A move lights its room; the audio lure fills its reach.
    public sealed class VentMap
    {
        // fractions of the map picture's width and height, measured on vent_map_labelled.png
        static readonly float[] Col = { 0.0435f, 0.2696f, 0.4978f, 0.7283f, 0.9565f };
        static readonly float[] Row = { 0.0835f, 0.499f, 0.9145f };
        static readonly Vector2[] At =
        {
            default,
            new Vector2(Col[0], Row[0]), new Vector2(Col[1], Row[0]), new Vector2(Col[2], Row[0]), new Vector2(Col[3], Row[0]), new Vector2(Col[4], Row[0]),
            new Vector2(Col[0], Row[1]), new Vector2(Col[1], Row[1]), new Vector2(Col[3], Row[1]), new Vector2(Col[4], Row[1]),
            new Vector2(Col[0], Row[2]), new Vector2(Col[1], Row[2]), new Vector2(0.399f, Row[2]), new Vector2(0.604f, Row[2]), new Vector2(Col[3], Row[2]), new Vector2(Col[4], Row[2]),
        };
        static readonly int[,] Links =
        {
            { 1, 2 }, { 2, 3 }, { 3, 4 }, { 4, 5 }, { 1, 6 }, { 2, 7 }, { 4, 8 }, { 5, 9 },
            { 6, 7 }, { 8, 9 }, { 6, 10 }, { 7, 11 }, { 8, 14 }, { 9, 15 }, { 10, 11 }, { 14, 15 },
        };
        const float Aspect = 503f / 920f;
        // of the map's width
        const float RoomSize = 0.076f;
        const float DuctLength = 0.128f;
        const float DuctWidth = 0.024f;
        const float YouSize = 0.054f;
        const float Gap = 0.011f;
        const float PressSize = 0.06f;   // in metres: the rooms are 9 cm apart, their boxes 3 cm

        readonly GameObject root;
        readonly GameObject buttons;
        readonly GameObject[] bright = new GameObject[Night.Rooms + 1];
        readonly GameObject[] soft = new GameObject[Night.Rooms + 1];

        public VentMap(Transform parent, Vector2 centre, float width, Material line, Material fill, Material face, Action<int> pressRoom)
        {
            Transform t = parent.Child("VentMap");
            root = t.gameObject;
            buttons = t.Child("LureButtons").gameObject;
            Vector2 Place(Vector2 f) => centre + new Vector2((f.x - 0.5f) * width, (0.5f - f.y) * width * Aspect);
            float front = -Crt.Depth - 0.0007f;
            Vector3 Front(Vector2 p) => new Vector3(p.x, p.y, front);

            for (int room = 1; room <= Night.Rooms; room++)
            {
                Vector2 p = Place(At[room]);
                Vector2 size = Night.Opening(room) ? new Vector2(DuctLength, DuctWidth) * width : Vector2.one * RoomSize * width;
                MaterialUtilities.Frame(t, line, Front(p), size, Crt.Outline);
                bright[room] = MaterialUtilities.Quad(t, line, new Vector3(p.x, p.y, front + 0.0002f), size).gameObject;
                soft[room] = MaterialUtilities.Quad(t, fill, new Vector3(p.x, p.y, front + 0.0003f), size).gameObject;
                int r = room;
                if (Night.TakesLure(room)) Crt.Button(buttons.transform, face, p, Vector2.one * PressSize, () => pressRoom(r));
            }

            for (int i = 0; i < Links.GetLength(0); i++)
            {
                Vector2 a = Place(At[Links[i, 0]]), b = Place(At[Links[i, 1]]);
                bool across = Mathf.Approximately(a.y, b.y);
                float length = (across ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.y - a.y)) - (RoomSize + 2f * Gap) * width;
                Vector2 size = across ? new Vector2(length, DuctWidth * width) : new Vector2(DuctWidth * width, length);
                MaterialUtilities.Frame(t, line, Front((a + b) / 2f), size, Crt.Outline);
            }

            MaterialUtilities.Frame(t, line, Front(Place(new Vector2(0.499f, Row[2]))), Vector2.one * YouSize * width, Crt.Outline);
            MaterialUtilities.Frame(t, line, Front(Place(new Vector2(0.5f, Row[1]))), new Vector2(0.304f * width, 0.52f * width * Aspect), Crt.Outline);
        }

        public bool Visible { set => root.SetActive(value); }

        public void Show(Night night, bool lureButtons)
        {
            for (int room = 1; room <= Night.Rooms; room++)
            {
                bright[room].SetActive(night.Blipping(room) || (night.Active == Night.Tool.Lure && night.Lure == room));
                soft[room].SetActive(night.InLure(room));
            }
            buttons.SetActive(lureButtons);
        }
    }
}
