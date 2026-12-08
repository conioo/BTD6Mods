using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorTier5 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => TOP;

        public override int Tier => 5;

        public override int Cost => 68000;

        public override string Description => "Guarantees 100% Tier 5 random monkeys (100s lifespan), +2 active cap, and a rare Hero (10%) or Paragon (5%) high-roll.";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeTier5);
        }

        public override string DisplayName => "Generator Tier 5";

        public override string Icon => "Tier5-Icon";
        public override string Portrait => "Tier5-Icon";
    }
}
