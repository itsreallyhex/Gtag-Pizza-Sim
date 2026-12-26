using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GtagPizzaSim
{
    // A random maze of squares: every one can be reached, and most dead ends are opened, so there are ways round.
    public sealed class MazePlan
    {
        const double DeadEndsOpened = 0.8;

        public static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        public readonly int Size;
        readonly bool[,] below;    // [x, y]: a wall on the square's lower side; a row more than the squares for the top one
        readonly bool[,] before;   // on its left side
        readonly System.Random random;

        public MazePlan(int size, System.Random random)
        {
            Size = size;
            this.random = random;
            below = new bool[size, size + 1];
            before = new bool[size + 1, size];
            foreach (Vector2Int s in Squares)
                foreach (Vector2Int way in Ways) Wall(s, way) = true;

            var seen = new HashSet<Vector2Int> { Vector2Int.zero };
            var path = new Stack<Vector2Int>(seen);
            while (path.Count > 0)
            {
                Vector2Int at = path.Peek();
                if (!Pick(at, way => !seen.Contains(at + way), out Vector2Int to))
                {
                    path.Pop();
                    continue;
                }
                Wall(at, to) = false;
                seen.Add(at + to);
                path.Push(at + to);
            }
            foreach (Vector2Int s in Squares)
                if (Ways.Count(way => Wall(s, way)) == 3 && random.NextDouble() < DeadEndsOpened && Pick(s, way => Wall(s, way), out Vector2Int through))
                    Wall(s, through) = false;
        }

        public IEnumerable<Vector2Int> Squares => Enumerable.Range(0, Size * Size).Select(i => new Vector2Int(i % Size, i / Size));

        public bool Open(Vector2Int square, Vector2Int way) => !Wall(square, way);

        // each wall whole, from one corner of the squares to another
        public IEnumerable<(Vector2Int From, Vector2Int To, bool Edge)> Walls()
        {
            for (int line = 0; line <= Size; line++)
            {
                bool edge = line == 0 || line == Size;
                int l = line;
                foreach ((int from, int to) in Runs(i => below[i, l])) yield return (new Vector2Int(from, line), new Vector2Int(to, line), edge);
                foreach ((int from, int to) in Runs(i => before[l, i])) yield return (new Vector2Int(line, from), new Vector2Int(line, to), edge);
            }
        }

        IEnumerable<(int, int)> Runs(Func<int, bool> wall)
        {
            for (int i = 0; i < Size; i++)
            {
                if (!wall(i)) continue;
                int from = i;
                while (i < Size && wall(i)) i++;
                yield return (from, i);
            }
        }

        ref bool Wall(Vector2Int square, Vector2Int way)
        {
            if (way.x != 0) return ref before[square.x + (way.x > 0 ? 1 : 0), square.y];
            return ref below[square.x, square.y + (way.y > 0 ? 1 : 0)];
        }

        // one of the ways that fit and stay inside; false if there is none
        bool Pick(Vector2Int from, Func<Vector2Int, bool> fits, out Vector2Int way)
        {
            List<Vector2Int> left = Ways.Where(w => Inside(from + w) && fits(w)).ToList();
            way = left.Count > 0 ? left[random.Next(left.Count)] : default;
            return left.Count > 0;
        }

        bool Inside(Vector2Int s) => s.x >= 0 && s.y >= 0 && s.x < Size && s.y < Size;
    }
}
