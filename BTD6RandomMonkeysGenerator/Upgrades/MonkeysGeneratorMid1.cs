using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorMid1 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => MIDDLE;
        public override int Tier => 1;
        public override int Cost => 600;
        public override string DisplayName => "Rapid Fabrication";
        public override string Description => "Spawns random monkeys 15% faster and increases active monkey cap by +1.";
        public override string Icon => "Mid1-Icon";
        public override string Portrait => "Mid1-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.MultiplySpawnRate(towerModel, 0.85f);
        }
    }
}
