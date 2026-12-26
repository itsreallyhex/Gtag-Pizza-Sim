using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // Where things are on FNAF 6's map of the drive, and in the yard at its end, in its own pixels: x to the east, y to the south.
    public static class NightMap
    {
        // a road is wherever one of these is
        public static readonly RectInt[] Roads =
        {
            new RectInt(800, 20, 580, 940), new RectInt(800, 640, 3640, 320), new RectInt(4100, 100, 340, 860), new RectInt(4100, 100, 3420, 260),
            new RectInt(7160, 100, 360, 1460), new RectInt(5920, 1240, 1600, 320), new RectInt(5920, 1240, 400, 840), new RectInt(5920, 1840, 1120, 240),
            new RectInt(6600, 1840, 440, 2960), new RectInt(6660, 4700, 340, 1320), new RectInt(6720, 5900, 240, 980), new RectInt(6760, 6700, 200, 2500),
            new RectInt(5680, 3720, 1360, 280),                                                                                    // to JR's
            new RectInt(4500, 3520, 1180, 560), new RectInt(4040, 3780, 1180, 300), new RectInt(4040, 3780, 900, 480), new RectInt(4840, 3380, 840, 700),
            new RectInt(3920, 9000, 3000, 140), new RectInt(5860, 8740, 1100, 400), new RectInt(4380, 8740, 560, 540), new RectInt(3920, 9000, 1020, 280),   // home
        };
        public static readonly RectInt[] Hidden = { new RectInt(5000, 1600, 940, 140), new RectInt(4340, 1240, 670, 680) };   // darker

        // pines: the first one's corner, then how many across and down; each is 202 by 291
        public static readonly int[,] Pines =
        {
            { 140, 20, 3, 3 }, { 1500, -320, 3, 3 }, { 2200, -320, 9, 3 }, { 4450, 370, 9, 3 }, { 6700, 410, 2, 2 }, { 6370, 1550, 2, 1 }, { 7080, 1890, 3, 3 },
            { 5960, 2200, 3, 3 }, { 7080, 3300, 3, 3 }, { 6180, 3140, 2, 2 }, { 6170, 4030, 2, 2 }, { 7100, 4430, 3, 3 }, { 5940, 4710, 3, 3 }, { 7070, 5580, 3, 3 },
            { 6070, 5600, 3, 3 }, { 6100, 6610, 3, 3 }, { 6990, 6520, 3, 3 }, { 4410, 2920, 2, 2 }, { 3360, 3410, 3, 3 }, { 6510, 7610, 1, 2 }, { 6970, 7990, 1, 2 },
            { 5910, 9160, 1, 2 }, { 4960, 8680, 2, 1 }, { 3970, 9320, 2, 1 }, { 4960, 9160, 2, 2 }, { 4510, 9320, 2, 1 }, { 7040, 8620, 1, 2 }, { 6170, 9220, 9, 3 },
            { 5020, 1750, 2, 1 }, { 3700, 1150, 3, 3 },
        };

        // Driving west past one of these the player is on foot: at JR's, at the clearing, at home.
        public static readonly Vector2[] GetOut = { new Vector2(5207, 3741), new Vector2(5857, 1571), new Vector2(6077, 9111) };
        public const float GetOutHigh = 428f;
        public static readonly Vector2 Start = new Vector2(1087, 193), GreenMan = new Vector2(4410, 3831), Sign = new Vector2(4133, 3540), Grave = new Vector2(4494, 1444), Enter = new Vector2(4263, 8994);
        // the music gives way to the rain a step at each
        public static readonly Vector2[] Fades =
        {
            new Vector2(3953, 755), new Vector2(5873, 235), new Vector2(7263, 1295), new Vector2(6733, 2045), new Vector2(5613, 3825), new Vector2(6833, 5615),
            new Vector2(6823, 6695), new Vector2(6863, 7775), new Vector2(6863, 8775), new Vector2(6863, 8945),
        };

        // ---- the yard

        public static readonly RectInt Yard = new RectInt(13516, 6530, 5574, 4220);
        // the last is the room behind his door, shut for good
        public static readonly RectInt[] House =
        {
            new RectInt(15100, 7310, 530, 2590), new RectInt(17010, 7310, 530, 2590), new RectInt(15630, 8510, 480, 290), new RectInt(16420, 8510, 590, 290),
            new RectInt(15630, 9610, 480, 290), new RectInt(16530, 9610, 480, 290), new RectInt(15630, 7310, 1380, 716),
        };
        public static readonly RectInt HouseAll = new RectInt(15100, 7310, 2440, 2590);
        public static readonly RectInt FrontDoor = new RectInt(16110, 9610, 420, 290);
        public static readonly Vector2 YardStart = new Vector2(16344, 10586), Man = new Vector2(16608, 9330), Tv = new Vector2(16880, 9330), Told = new Vector2(16550, 9386),
            HisDoor = new Vector2(16275, 8026), Away = new Vector2(16241, 8621), Gap = new Vector2(15763, 6700);
        public static readonly int[,] Bushes =
        {
            { 13800, 10300 }, { 14300, 10390 }, { 13530, 10390 }, { 13530, 10150 }, { 13530, 8910 }, { 13740, 9040 }, { 13530, 6530 }, { 14210, 6530 }, { 14930, 6530 },
            { 13830, 6570 }, { 14740, 6560 }, { 15930, 6530 }, { 16630, 6550 }, { 16380, 6510 }, { 18420, 6520 }, { 17750, 6530 }, { 18410, 7010 }, { 18100, 6650 },
            { 18010, 7820 }, { 18400, 10380 }, { 16820, 9740 }, { 15150, 9730 },
        };
        // the first one's corner, then how many across and down; each is 144 by 144
        public static readonly int[,] Grass =
        {
            { 18380, 8910, 1, 1 }, { 18710, 7790, 1, 1 }, { 17750, 7960, 1, 1 }, { 18240, 8360, 1, 1 }, { 17800, 6940, 1, 1 }, { 18240, 7050, 1, 1 }, { 16060, 6940, 1, 1 },
            { 17000, 6940, 1, 1 }, { 16800, 7000, 1, 1 }, { 14000, 7130, 1, 1 }, { 14020, 8260, 1, 1 }, { 14560, 9360, 1, 1 }, { 17600, 9330, 1, 1 }, { 17870, 9300, 1, 1 },
            { 18650, 8660, 3, 2 }, { 17920, 10430, 3, 2 }, { 14650, 9790, 3, 2 }, { 13790, 7790, 3, 2 }, { 14510, 8050, 3, 2 }, { 15630, 9980, 3, 2 },
            { 16610, 10000, 4, 1 }, { 14500, 8690, 4, 1 }, { 14400, 8840, 4, 1 }, { 13620, 6940, 4, 1 }, { 14620, 6920, 4, 1 },
        };
        public static readonly int[,] Bins = { { 17550, 8952 }, { 17550, 9152 }, { 17760, 9100 } };
        public static readonly int[,] Steps =
        {
            { 16290, 7235 }, { 16150, 7255 }, { 16080, 7175 }, { 15940, 7170 }, { 15870, 7095 }, { 15750, 7020 }, { 15800, 6925 }, { 15670, 6845 }, { 15750, 6750 },
            { 15680, 6645 }, { 15830, 6565 },
        };
        public static readonly int[,] Paws = { { 15520, 6935 }, { 15576, 6878 } };   // not his

        // plain loops: it is asked many times a frame
        public static bool OnRoad(Vector2 p, bool hidden = true) => InAny(Roads, p) || hidden && InAny(Hidden, p);

        static bool InAny(RectInt[] rects, Vector2 p)
        {
            foreach (RectInt r in rects) if (In(r, p)) return true;
            return false;
        }

        public static bool In(RectInt r, Vector2 p) => p.x >= r.xMin && p.x <= r.xMax && p.y >= r.yMin && p.y <= r.yMax;

        // Every rectangle's sides, without the parts another of them goes on from: what is left is around them all.
        public static IEnumerable<(Vector2 From, Vector2 To)> Edges(IEnumerable<RectInt> all)
        {
            RectInt[] rects = all.ToArray();
            foreach (RectInt r in rects)
                foreach ((bool upright, int at, int next, int from, int to) in new[] { (true, r.xMin, r.xMin - 1, r.yMin, r.yMax), (true, r.xMax, r.xMax + 1, r.yMin, r.yMax), (false, r.yMin, r.yMin - 1, r.xMin, r.xMax), (false, r.yMax, r.yMax + 1, r.xMin, r.xMax) })
                {
                    var left = new List<(int From, int To)> { (from, to) };
                    foreach (RectInt o in rects)
                    {
                        bool past = upright ? o.xMin <= next && o.xMax >= next : o.yMin <= next && o.yMax >= next;
                        if (!past) continue;
                        int a = upright ? o.yMin : o.xMin, b = upright ? o.yMax : o.xMax;
                        left = left.SelectMany(l => new[] { (l.From, Mathf.Min(l.To, a)), (Mathf.Max(l.From, b), l.To) }).Where(l => l.Item2 > l.Item1).ToList();
                    }
                    foreach ((int a, int b) in left) yield return upright ? (new Vector2(at, a), new Vector2(at, b)) : (new Vector2(a, at), new Vector2(b, at));
                }
        }
    }
}
