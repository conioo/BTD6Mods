using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorBot4 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => BOTTOM;
        public override int Tier => 4;
        public override int Cost => 8200;
        public override string DisplayName => "Golden Blueprint";
        public override string Description => "Tier 3+ base (Tier 4 with Top 2), 40% +1 tier, 25% Hero chance, +3 dmg, +4 pierce & $115 x (Tier + 1) salvage.";
        public override string Icon => "Bot4-Icon";
        public override string Portrait => "Bot4-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
        }
    }
}
