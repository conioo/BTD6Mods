using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorBot2 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => BOTTOM;
        public override int Tier => 2;
        public override int Cost => 1250;
        public override string DisplayName => "Crosspath Mastery";
        public override string Description => "Guarantees Tier-2 crosspaths on spawned monkeys (Tier 1+), +1 damage, and +2 damage vs Lead & Fortified armor.";
        public override string Icon => "Bot2-Icon";
        public override string Portrait => "Bot2-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
        }
    }
}
