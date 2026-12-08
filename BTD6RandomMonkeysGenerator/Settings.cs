using BTD_Mod_Helper.Api.ModOptions;

namespace BTD6RandomMonkeysGenerator
{
    internal static class Settings
    {
        private static readonly ModSettingCategory SpawningCategory = new ModSettingCategory("Spawning & Balance")
        {
            order = 0
        };

        private static readonly ModSettingCategory PoolCategory = new ModSettingCategory("Tower Pools")
        {
            order = 1
        };

        private static readonly ModSettingCategory EconomyCategory = new ModSettingCategory("Economy & Stats")
        {
            order = 2
        };

        private static readonly ModSettingCategory SeedCategory = new ModSettingCategory("Seed")
        {
            order = 3
        };

        private static readonly ModSettingCategory VisualsCategory = new ModSettingCategory("Visuals & 3D Model")
        {
            order = 4
        };

        internal static readonly ModSettingDouble SpawnRateMultiplier = new ModSettingDouble(1.0)
        {
            category = SpawningCategory,
            displayName = "Spawn Rate Multiplier",
            description = "Multiplies how fast Generators spawn random monkeys (higher = faster spawning).",
            min = 0.25,
            max = 5.0,
            stepSize = 0.25f,
            slider = true,
            onSave = value => Main.RefreshGeneratorRatesInGame(value)
        };

        internal static readonly ModSettingDouble LifespanMultiplier = new ModSettingDouble(1.0)
        {
            category = SpawningCategory,
            displayName = "Lifespan Multiplier",
            description = "Multiplies how many seconds spawned random monkeys stay alive.",
            min = 0.25,
            max = 5.0,
            stepSize = 0.25f,
            slider = true
        };

        internal static readonly ModSettingInt ExtraRoundsBonus = new ModSettingInt(0)
        {
            category = SpawningCategory,
            displayName = "Extra Rounds Bonus",
            description = "Adds extra rounds before spawned random monkeys expire at round end.",
            min = 0,
            max = 10,
            slider = true
        };

        internal static readonly ModSettingInt MaxActivePerGenerator = new ModSettingInt(6)
        {
            category = SpawningCategory,
            displayName = "Base Max Active Monkeys",
            description = "Base limit of alive monkeys per Generator (Middle Path increases this limit; 0 = unlimited).",
            min = 0,
            max = 50,
            slider = true
        };

        internal static readonly ModSettingBool UseWeightedTierRolls = new ModSettingBool(false)
        {
            category = SpawningCategory,
            displayName = "Allow +/-1 Tier Variance",
            description = "Adds slight random +/-1 tier variance around the Generator's current tier.",
        };

        internal static readonly ModSettingBool AvoidConsecutiveDuplicates = new ModSettingBool(true)
        {
            category = SpawningCategory,
            displayName = "Avoid Consecutive Duplicates",
            description = "Reduces the chance of spawning the same monkey type twice in a row.",
        };

        internal static readonly ModSettingBool IncludeModdedTowers = new ModSettingBool(false)
        {
            category = PoolCategory,
            displayName = "Include Modded Towers",
            description = "Allows Generators to also spawn custom towers from other installed mods (excluding self).",
            onSave = _ => MonkeysRandomGenerator.GeneratorMonkeys.InvalidatePool()
        };

        internal static readonly ModSettingBool AllowHeroes = new ModSettingBool(true)
        {
            category = PoolCategory,
            displayName = "Allow Heroes (High Upgrades)",
            description = "Allows high-tier Bottom Path, Hyper Surge, and Paragon Generators to roll random Heroes.",
        };

        internal static readonly ModSettingBool AllowParagons = new ModSettingBool(true)
        {
            category = PoolCategory,
            displayName = "Allow Paragons (Tier 5 / Paragon)",
            description = "Allows Supreme Architect (0-0-5) and the Generator Paragon to roll random Paragons.",
        };

        internal static readonly ModSettingBool CreditPopsToGenerator = new ModSettingBool(true)
        {
            category = EconomyCategory,
            displayName = "Credit Pops to Generator",
            description = "Transfers pops scored by spawned monkeys to the parent Generator's pop counter.",
        };

        internal static readonly ModSettingDouble SalvageCashMultiplier = new ModSettingDouble(1.0)
        {
            category = EconomyCategory,
            displayName = "Salvage Cash Multiplier",
            description = "Multiplies cash earned when spawned monkeys expire (Bottom Path 3+ and Paragon).",
            min = 0.0,
            max = 5.0,
            stepSize = 0.25f,
            slider = true
        };

        internal static readonly ModSettingBool UseFixedSeed = new ModSettingBool(false)
        {
            category = SeedCategory,
            displayName = "Use Fixed Seed",
            description = "Use a deterministic RNG seed instead of random rolls each session.",
            onSave = enabled => MonkeysRandomGenerator.GeneratorMonkeys.ApplySeedSetting(enabled, Seed)
        };

        internal static readonly ModSettingInt Seed = new ModSettingInt(0)
        {
            category = SeedCategory,
            displayName = "Fixed Seed",
            description = "RNG seed used when 'Use Fixed Seed' is enabled.",
            min = int.MinValue,
            max = int.MaxValue,
            onSave = value => MonkeysRandomGenerator.GeneratorMonkeys.ApplySeedSetting(UseFixedSeed, (int)value)
        };

        internal static readonly ModSettingBool UseCustom3DModel = new ModSettingBool(true)
        {
            category = VisualsCategory,
            displayName = "Use Custom Blender 3D Model",
            description = "Uses the custom Blender 3D Monkeys Generator model in-game (requires restart to toggle base prefab)."
        };
    }
}
