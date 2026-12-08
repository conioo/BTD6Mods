using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorTier1 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => TOP;

        public override int Tier => 1;

        public override int Cost => 950;

        public override string Description => "Spawns Tier 1 random monkeys (20s lifespan) or adds +15% +1 tier chance when crosspathed with T3+ Middle/Bottom.";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeTier1);
        }

        public override string DisplayName => "Generator Tier 1";

        public override string Icon => "Tier1-Icon";
        public override string Portrait => "Tier1-Icon";
    }
}
