using BTD_Mod_Helper.Api.Towers;
using Il2CppAssets.Scripts.Models.Towers;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorMid4 : ModUpgrade<MonkeysGenerator>
    {
        public override int Path => MIDDLE;
        public override int Tier => 4;
        public override int Cost => 9500;
        public override string DisplayName => "Monkey Surge";
        public override string Description => "2x lifespan, +2 rounds, +2 cap, guarantees at least Tier 3, and Ability: burst-spawn 3 boosted Tier 4 monkeys.";
        public override string Icon => "Mid4-Icon";
        public override string Portrait => "Mid4-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            MonkeysGenerator.MultiplySpawnRate(towerModel, 0.90f);
            MonkeysGenerator.AddSurgeAbility(
                towerModel,
                Main.AbilityNameMonkeySurge,
                "Monkey Surge",
                "Immediately spawns a burst of 3 random monkeys (+1 tier bonus) around the Generator.",
                "Mid4-Icon",
                45f,
                Id);
        }
    }
}
