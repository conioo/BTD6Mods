using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorTier4 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => TOP;

        public override int Tier => 4;

        public override int Cost => 16000;

        public override string Description => "Spawns Tier 4 random monkeys (60s lifespan, 2 rounds).";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeTier4);
        }

        public override string DisplayName => "Generator Tier 4";

        public override string Icon => "Tier4-Icon";
        public override string Portrait => "Tier4-Icon";
    }
}
