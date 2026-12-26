using UnityEngine;

namespace GtagPizzaSim
{
    // Each animatronic's own numbers and lines, from FNAF 6's code: a new one is a new entry here and in Week.
    public static class Cast
    {
        // Who is on the table each day, Monday to Thursday; as in FNAF 6, nobody after.
        public static readonly string[] Week = { "MoltenFreddy", "Scraptrap", "ScrapBaby", "Lefty" };
        static readonly int[] Value = { 500, 1000, 2000, 5000 };   // FNAF 6's, for keeping each of them
        const int FreeShocks = 3, LeastPay = 100;

        // every shock after the free ones takes half its value off
        public static int Pay(string name, int shocks)
        {
            int value = Value[System.Array.IndexOf(Week, name)];
            return Mathf.Max(LeastPay, value - Mathf.Max(0, shocks - FreeShocks) * value / 2);
        }

        public static Animatronic[] Make() => new[]
        {
            new Animatronic("ScrapBaby")
            {
                // 2.2 m tall. 1.5 m fitted the FNAF 6 shots but looked small in VR; 2.5 m put her head in the lamp shade
                // (bottom at about 2.25 m).
                Scale = 0.1806f * 2.2f / 1.5f,
                Shifts = new[] { "RandomPose", "RandomPose2", "RandomPose3" },
                MeanWait = 9.5f,
                AfterSalvage = "employer",
                SalvageDeathLines = new[] { "offguard" },
                NightDeathLines = new[] { "shouldhaveknown1", "notexpected", "birthday1" },
                AttackLight = 0.7f,
                SalvageAttack = new Jumpscare { Clip = "SalvageGrab" },
                SalvageRise = 0.15f,   // her face ends above the player's eyes
                NightAttack = new Jumpscare { Clip = "NightJumpscare" },
            },
            new Animatronic("MoltenFreddy")
            {
                Scale = 2.2f / 7.96f,   // the model stands 7.96 units tall in his default pose
                Shifts = new[] { "Shift1", "Shift2" },
                // FNAF 6 raises him by 30 a second while you read and Scrap Baby by 55, both to 1200: 40 s against 22.
                // Here that is two waits and the 5 s creep between them.
                MeanWait = 17.5f,
                Presence = "clicks1B",
                AfterSalvage = "jointheparty",
                SalvageDeathLines = new[] { "knockknock2" },
                NightDeathLines = new[] { "happyfamily", "surprise2", "togetheragain" },
                AttackLight = 0.7f,
                // On the table Back keeps his face, 0.5 m in front of his feet, under the lamp; his clip lunges from there.
                // The eye lights on the clip's fifth frame, and on the office one's third, in red.
                SalvageAttack = new Jumpscare { Back = 0.46f, EyeLitAt = 4f / 30f, EyeGlow = Color.white * 2f },
                SalvageView = 92f,   // his face ends the closest; the camera can't go back, the player's own gorilla is there
                NightAttack = new Jumpscare { Clip = "NightJumpscare", EyeLitAt = 2f / 30f, EyeGlow = new Color(2f, 0.1f, 0.1f) },
            },
            new Animatronic("Lefty")
            {
                Scale = 2.2f / 8.15f,   // the model stands 8.15 units tall
                Shifts = new[] { "Shift1", "Shift2" },
                MeanWait = 6.4f,   // FNAF 6 raises him by 67.5 a second, the fastest of the four: 18 s, counted as above
                Presence = "whirringb",
                // he never speaks: Shh2 is all he has, in both rooms
                SalvageDeathLines = new[] { "Shh2" },
                NightDeathLines = new[] { "Shh2" },
                AttackLight = 0.7f,
                NightAttack = new Jumpscare { Clip = "NightJumpscare" },
            },
            new Animatronic("Scraptrap")
            {
                Scale = 2.2f / 8.15f,   // Lefty's: the attacks were posed at it
                Shifts = new[] { "Shift1", "Shift2" },
                MeanWait = 11.6f,   // FNAF 6 raises him by 42.5 a second: 28 s, counted as above
                Presence = "heartbeatsC",
                AfterSalvage = "Deceptive",
                SalvageDeathLines = new[] { "Ialwayscomeback" },
                NightDeathLines = new[] { "BitterSweet", "Thatwaseasier", "Ialwayscomeback" },
                AttackLight = 0.7f,
                NightAttack = new Jumpscare { Clip = "NightJumpscare" },
            },
        };
    }
}
