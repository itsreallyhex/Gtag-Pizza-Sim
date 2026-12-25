namespace GtagPizzaSim
{
    // Something the catalog sells. Its name and picture are on the page (pictures\Catalog), its model in the items bundle.
    public sealed class Good
    {
        // The catalogs' things that have a model, in their order, at FNAF 6's prices and stats.
        public static readonly Good[] All =
        {
            new Good(101, "BalloonBarrel", 30) { Stands = true, Entertainment = 1, Revenue = 1 },
            new Good(103, "PaperCups", 5) { Better = "ColorfulCups" },
            new Good(104, "ColorfulCups", 20) { Atmosphere = 1 },
            new Good(105, "SingleStage", 25) { Stands = true, Name = "the stage", Holds = 1, From = 1, Carries = 1, Better = "DoubleStage" },
            new Good(106, "DoubleStage", 75) { Stands = true, Name = "the stage", Holds = 2, From = 1, Carries = 1 },
            new Good(109, "DuckPond", 45) { Stands = true, Entertainment = 2, Revenue = 1 },
            new Good(110, "BucketBob", 10) { Stands = true, Name = "Bucket Bob", Weight = 1, Entertainment = 1 },
            new Good(111, "MrCanDo", 10) { Stands = true, Name = "Mr. Can-Do", Weight = 1, Entertainment = 1 },
            new Good(112, "MrHugs", 15) { Stands = true, Name = "Mr. Hugs", Weight = 1, Entertainment = 3, Risk = 1 },
            new Good(113, "NumberOneCrate", 10) { Stands = true, Name = "No. 1 Crate", Weight = 1, Entertainment = 1 },
            new Good(114, "PanStan", 10) { Stands = true, Name = "Pan Stan", Weight = 1, Entertainment = 1 },
            new Good(115, "PaperPals", 5) { Atmosphere = 1 },
            new Good(202, "EnhancedSpeakerSet", 125) { Stands = true, Atmosphere = 3 },
            new Good(204, "FruityMazeArcade", 150) { Stands = true, Entertainment = 3, Revenue = 1 },
            new Good(205, "MidnightMotoristArcade", 170) { Stands = true, Entertainment = 4, Revenue = 1 },
            new Good(206, "GumballSwivelhands", 125) { Stands = true, Safe = true, Entertainment = 1, Revenue = 3 },
            new Good(208, "SturdyStage", 110) { Stands = true, Name = "the sturdy stage", Holds = 1, From = 2, Carries = 2, Better = "SturdyStageExtended" },
            new Good(209, "SturdyStageExtended", 200) { Stands = true, Name = "the sturdy stage", Holds = 2, From = 2, Carries = 2, Better = "DeluxeConcertStage" },
            new Good(211, "HappyFrog", 200) { Stands = true, Name = "Happy Frog", Weight = 2, Entertainment = 4 },
            new Good(212, "MrHippo", 190) { Stands = true, Name = "Mr. Hippo", Weight = 2, Entertainment = 4 },
            new Good(213, "Neddbear", 260) { Stands = true, Name = "Nedd Bear", Weight = 2, Entertainment = 5, Risk = 1 },
            new Good(214, "Pigpatch", 230) { Stands = true, Name = "Pigpatch", Weight = 2, Entertainment = 4 },
            new Good(215, "CandyCadet", 310) { Stands = true, Entertainment = 3, Revenue = 3 },
            new Good(301, "StarCurtainStage", 500) { Stands = true, Name = "the curtain stage", Holds = 1, From = 3, Carries = 3, Room = 2 },
            new Good(302, "DeluxeConcertStage", 810) { Stands = true, Name = "the concert stage", Holds = 4, From = 2, Carries = 3, Room = 2 },
            new Good(303, "BallpitTower", 750) { Stands = true, Entertainment = 6, Risk = 3 },
            new Good(304, "LadderTower", 900) { Stands = true, Entertainment = 7, Risk = 4 },
            new Good(307, "LemonadeClown", 390) { Stands = true, Atmosphere = 3, Entertainment = 1, Revenue = 1 },
            new Good(308, "FruitPunchClown", 490) { Stands = true, Atmosphere = 3, Entertainment = 2, Revenue = 1 },
            new Good(309, "NeonJukebox", 1000) { Stands = true, Safe = true, Entertainment = 5, Revenue = 5 },
            new Good(312, "RockstarFreddy", 2000) { Stands = true, Name = "Rockstar Freddy", Weight = 3, Entertainment = 7, Risk = 1 },
            new Good(313, "RockstarBonnie", 2000) { Stands = true, Name = "Rockstar Bonnie", Weight = 3, Entertainment = 7, Risk = 1 },
            new Good(314, "RockstarChica", 2000) { Stands = true, Name = "Rockstar Chica", Weight = 3, Entertainment = 7, Risk = 1 },
            new Good(315, "RockstarFoxy", 2500) { Stands = true, Name = "Rockstar Foxy", Weight = 3, Entertainment = 8, Risk = 1 },
            new Good(405, "EggBaby", 6000) { Stands = true, Atmosphere = 5, Entertainment = 5 },
            new Good(407, "GravityVortex", 9000) { Stands = true, Room = 2, Entertainment = 9, Revenue = 5, Risk = 5 },
            new Good(408, "OrvilleElephant", 4100) { Stands = true, Name = "Orville Elephant", Weight = 2, Atmosphere = 1, Entertainment = 7, Revenue = 1 },
            new Good(409, "PrizeKing", 7770) { Stands = true, Entertainment = 3, Revenue = 8 },
            new Good(410, "SecurityPuppet", 12500) { Stands = true, Entertainment = 7 },
            new Good(412, "MusicMan", 19000) { Stands = true, Name = "Music Man", Weight = 3, Entertainment = 9, Risk = 1 },
            new Good(413, "ElChip", 32000) { Stands = true, Name = "El Chip", Weight = 3, Atmosphere = 7, Entertainment = 7 },
            new Good(414, "FuntimeChica", 71000) { Stands = true, Name = "Funtime Chica", Weight = 3, Atmosphere = 9, Entertainment = 9, Revenue = 9 },
            new Good(415, "Pickles", 15) { Stands = true, Safe = true },
        };

        public readonly int Number;   // FNAF 6's: the catalog x 100 + the place in it
        public readonly string Id;
        public readonly int Cost;
        public string Name { get; private set; }     // an animatronic's or a stage's
        public string Better { get; private set; }   // owning that one takes this one's place and sells it out
        public bool Stands { get; private set; }     // a model of its own; the rest is a set or hangs on the wall
        public int Weight { get; private set; }      // an animatronic, which only stands on a stage: 1 light, 2 mid-size, 3 heavy
        public int Holds { get; private set; }       // a stage: how many places it has
        public int From { get; private set; }        // a stage: the lightest that goes on it by itself. A better one has the same, so who stands there stays.
        public int Carries { get; private set; }     // a stage: the heaviest it takes
        public int Room { get; private set; }        // the smallest room it fits in, as Progress.Room
        public int Atmosphere { get; private set; }
        public int Entertainment { get; private set; }
        public int Revenue { get; private set; }
        public int Risk { get; private set; }        // of being sued, before what a sale adds
        public bool Safe { get; private set; }       // stands and still adds none on sale
        public bool Wears => Stands && Holds == 0 && !Safe;

        public int Catalog => Number / 100;

        Good(int number, string id, int cost)
        {
            Number = number;
            Id = id;
            Cost = cost;
        }

        public static Good Find(string id) => System.Array.Find(All, g => g.Id == id);
    }
}
