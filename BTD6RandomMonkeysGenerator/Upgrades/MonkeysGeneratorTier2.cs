using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorTier2 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => TOP;

        public override int Tier => 2;

        public override int Cost => 2100;

        public override string Description => "Spawns Tier 2 random monkeys (30s lifespan) or boosts T3+ Middle/Bottom builds by +1 base tier (2-5-0 / 2-0-5!).";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeTier2);
        }

        public override string DisplayName => "Generator Tier 2";

        public override string Icon => "Tier2-Icon";
        public override string Portrait => "Tier2-Icon";
    }
}
