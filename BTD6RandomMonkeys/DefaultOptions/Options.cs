using System.Collections.Generic;

namespace RandomMonkeys.DefaultOptions
{
    public enum RandomRollKind
    {
        None = -1,
        Tier0 = 0,
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3,
        Tier4 = 4,
        Tier5 = 5,
        TierAnyLite = 6,
        TierAny = 7,
        Hero = 8,
        Paragon = 9,
        SubTower = 10
    }

    public enum HeroLevelRollMode
    {
        Fixed,
        Random,
        RoundScaled
    }

    public enum ParagonDegreeRollMode
    {
        Fixed,
        Random,
        Weighted,
        RoundScaled
    }

    static public class Options
    {
        public static List<int> DefaultProbabilityRandomTier = new List<int>
        {
            8,
            10,
            24,
            32,
            18,
            8
        };

        public static List<int> DefaultProbabilityRandomTierLite = new List<int>
        {
            16,
            18,
            24,
            25,
            17
        };

        public static int paragonIndex = 6;
        public static int heroIndex = 7;
        public static int subTowerIndex = 8;
        public static int randomLiteIndex = 9;
        public static int randomIndex = 10;
    }
}
