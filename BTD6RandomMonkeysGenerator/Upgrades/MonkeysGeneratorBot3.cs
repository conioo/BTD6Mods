using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorBot3 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => BOTTOM;
        public override int Tier => 3;
        public override int Cost => 2900;
        public override string DisplayName => "Lucky Salvage";
        public override string Description => "Tier 2+ base (Tier 3+ with Top 2), 30% +1 tier chance, and refunds $55 x (Tier + 1) cash when spawned monkeys expire.";
        public override string Icon => "Bot3-Icon";
        public override string Portrait => "Bot3-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
        }
    }
}
