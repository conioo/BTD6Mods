using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorBot5 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => BOTTOM;
        public override int Tier => 5;
        public override int Cost => 42000;
        public override string DisplayName => "Supreme Architect";
        public override string Description => "Tier 3+ base (Tier 4+ with Top 2; 45% +1 tier, 35% Hero, 12% Jackpot Paragon up to 2), +6 dmg, +8 pierce, +30% speed & $250 x (Tier+1) salvage.";
        public override string Icon => "Bot5-Icon";
        public override string Portrait => "Bot5-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
        }
    }
}
