using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

namespace GtagPizzaSim
{
    // What the pizzeria made in a day, by FNAF 6's own sums (its frame 2, "night totals")
    public sealed class DayTotals
    {
        static readonly int[] Seats = { 50, 100, 500 };   // by room

        public readonly int NewVisitors;
        public readonly int Returning;
        public readonly int TurnedAway;
        public readonly int Visitors;
        public readonly int Food;
        public readonly int Bonus;
        public readonly int Salvage;

        public DayTotals(IEnumerable<string> owned, int room, bool firstDay, int salvage)
        {
            Good[] goods = owned.Select(Good.Find).ToArray();
            int atmosphere = goods.Sum(g => g.Atmosphere), entertainment = goods.Sum(g => g.Entertainment), revenue = goods.Sum(g => g.Revenue);
            NewVisitors = 20 + atmosphere * 2 + Random.Range(0, atmosphere) + Random.Range(0, 10);
            Returning = firstDay ? 0 : entertainment * 2 + Random.Range(0, entertainment);
            TurnedAway = System.Math.Max(0, NewVisitors + Returning - Seats[room]);
            Visitors = NewVisitors + Returning - TurnedAway;
            Food = Visitors * 4 + Random.Range(0, Visitors) / 2 + 100;
            Bonus = revenue * Visitors / 3 + Random.Range(0, revenue) * 2;
            Salvage = salvage;
        }

        public int Revenue => Food + Bonus + Salvage;

        // in the board's order
        public int[] Lines => new[] { NewVisitors, Returning, TurnedAway, Visitors, Food, Bonus, Salvage, Revenue };
    }
}
