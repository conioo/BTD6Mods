using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorMid2 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => MIDDLE;
        public override int Tier => 2;
        public override int Cost => 1200;
        public override string DisplayName => "Temporal Stabilizer";
        public override string Description => "Spawned monkeys last 50% longer and survive +1 extra round.";
        public override string Icon => "Mid2-Icon";
        public override string Portrait => "Mid2-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
        }
    }
}
