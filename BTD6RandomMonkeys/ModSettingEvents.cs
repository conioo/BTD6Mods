using MelonLoader;
using RandomMonkeys.MonkeysRandomGenerator;
using System;

namespace RandomMonkeys.Events
{
    static public class ModSettingEvents
    {
        static public Action<double> PriceMultiplierSaved = (double newValue) =>
        {
            MelonLogger.Msg($"Set the new PriceMultiplier to {newValue}");
            GeneratorMonkeys.ApplyPriceMultiplierToAll(newValue);
        };

        static public Action<bool> IncludeModdedTowersSaved = (bool includeModded) =>
        {
            MelonLogger.Msg($"Set IncludeModdedTowers to {includeModded}");
            GeneratorMonkeys.RefreshPoolsAndCosts();
        };

        static public void ApplySeedSetting(bool log = true)
        {
            if (BloonsMod.Main.RandomSeed)
            {
                GeneratorMonkeys.SetGeneratorRandom();
                if (log)
                {
                    MelonLogger.Msg("Set random seed");
                }
            }
            else
            {
                GeneratorMonkeys.SetGeneratorSeed();
                if (log)
                {
                    MelonLogger.Msg($"Set seed to: {BloonsMod.Main.Seed.GetValue()}");
                }
            }
        }

        static public Action<bool> RandomSeedSaved = (bool _) => ApplySeedSetting();

        static public Action<long> SeedSaved = (long _) => ApplySeedSetting();
    }
}
