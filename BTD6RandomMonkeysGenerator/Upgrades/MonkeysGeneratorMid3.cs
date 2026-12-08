using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorMid3 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => MIDDLE;
        public override int Tier => 3;
        public override int Cost => 3200;
        public override string DisplayName => "Assembly Overclock";
        public override string Description => "15% faster spawns, +2 cap, guarantees at least Tier 2 monkeys, and grants +25% attack speed & +15% range.";
        public override string Icon => "Mid3-Icon";
        public override string Portrait => "Mid3-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.MultiplySpawnRate(towerModel, 0.85f);
        }
    }
}
