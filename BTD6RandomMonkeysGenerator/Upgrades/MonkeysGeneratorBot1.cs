using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorBot1 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => BOTTOM;
        public override int Tier => 1;
        public override int Cost => 550;
        public override string DisplayName => "Tactical Optics";
        public override string Description => "Increases Generator throw range (+15) and grants +2 Camo damage to all spawned monkeys.";
        public override string Icon => "Bot1-Icon";
        public override string Portrait => "Bot1-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            towerModel.range += 15f;
            var spawner = MonkeysGenerator.FindSpawnerAttack(towerModel);
            if (spawner != null)
            {
                spawner.range += 15f;
            }
        }
    }
}
