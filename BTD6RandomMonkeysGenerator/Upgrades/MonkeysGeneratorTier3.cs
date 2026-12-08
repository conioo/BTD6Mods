using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorTier3 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => TOP;

        public override int Tier => 3;

        public override int Cost => 5200;

        public override string Description => "Spawns Tier 3 random monkeys (40s lifespan, 1 round).";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeTier3);
        }

        public override string DisplayName => "Generator Tier 3";

        public override string Icon => "Tier3-Icon";
        public override string Portrait => "Tier3-Icon";
    }
}
