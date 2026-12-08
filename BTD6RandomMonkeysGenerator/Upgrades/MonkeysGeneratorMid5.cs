using BTD_Mod_Helper.Api.Towers;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Towers;
using System.Linq;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorMid5 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => MIDDLE;
        public override int Tier => 5;
        public override int Cost => 36000;
        public override string DisplayName => "Hyper-Factory Core";
        public override string Description => "2.5x lifespan, +3 cap, Tier 3+ base (Tier 4+ with Top 2; 25% +1 tier, 15% Hero), +45% attack speed & Hyper Surge ability.";
        public override string Icon => "Mid5-Icon";
        public override string Portrait => "Mid5-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.MultiplySpawnRate(towerModel, 0.85f);

            var prevSurge = towerModel.GetAbilities().FirstOrDefault(a => a.name == Main.AbilityNameMonkeySurge);
            if (prevSurge != null)
            {
                towerModel.RemoveBehavior(prevSurge);
            }

            MonkeysGenerator.AddSurgeAbility(
                towerModel,
                Main.AbilityNameHyperSurge,
                "Hyper Surge",
                "Immediately spawns 4 boosted Tier 5 / High-Level Hero monkeys (35% Hero chance) around the Generator.",
                "Mid5-Icon",
                35f,
                Id);
        }
    }
}
