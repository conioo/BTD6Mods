using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Towers;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Effects;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors;
using Il2CppAssets.Scripts.Unity;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace BTD6RandomMonkeysGenerator.Upgrades
{
    class MonkeysGeneratorParagon : ModParagonUpgrade<MonkeysGenerator>
    {
        public override int Cost => 450000;
        public override string DisplayName => "Omega Monkey Synthesizer";
        public override string Description => "Synthesizes Random Paragons (max 4 active, random Degree 1-100), Tier 5s & high-level Heroes with massive buffs, salvage cash, and Omega Surge.";
        public override string Icon => "Paragon-Icon";
        public override string Portrait => "Paragon-Icon";

        public override void ApplyUpgrade(TowerModel towerModel)
        {
            var engiParagon = Game.instance?.model?.GetParagonTower(TowerType.EngineerMonkey);
            var paragonBehavior = towerModel.GetBehavior<ParagonTowerModel>();

            if (!Settings.UseCustom3DModel && engiParagon != null)
            {
                towerModel.display = engiParagon.display;
                var engiBehavior = engiParagon.GetBehavior<ParagonTowerModel>();
                if (paragonBehavior != null && engiBehavior?.displayDegreePaths != null && engiBehavior.displayDegreePaths.Count > 0)
                {
                    paragonBehavior.displayDegreePaths = engiBehavior.displayDegreePaths;
                }
            }
            else if (paragonBehavior != null)
            {
                int degreeCount = engiParagon?.GetBehavior<ParagonTowerModel>()?.displayDegreePaths?.Count ?? 5;
                if (degreeCount <= 0)
                {
                    degreeCount = 5;
                }

                var customParagonRef = ModContent.GetDisplayReference<MonkeysGeneratorParagonDisplay>();
                var paths = new AssetPathModel[degreeCount];
                for (int i = 0; i < degreeCount; i++)
                {
                    paths[i] = new AssetPathModel($"MonkeysGeneratorParagonDegree_{i}", customParagonRef);
                }

                paragonBehavior.displayDegreePaths = new Il2CppReferenceArray<AssetPathModel>(paths);
            }

            if (paragonBehavior != null)
            {
                paragonBehavior.sound = GeneratorSounds.CreateSound(GeneratorSounds.ClipUpgrade);
                paragonBehavior.altSound = GeneratorSounds.CreateSound(GeneratorSounds.ClipSurge);
            }

            MonkeysGenerator.DisableTowerRotation(towerModel);

            MonkeysGenerator.ConfigureUpgradeSpawner(towerModel, Main.CodeParagon);
            MonkeysGenerator.MultiplySpawnRate(towerModel, 1.60f);

            towerModel.range += 25f;
            var spawner = MonkeysGenerator.FindSpawnerAttack(towerModel);
            if (spawner != null)
            {
                spawner.range += 25f;
            }

            MonkeysGenerator.AddSurgeAbility(
                towerModel,
                Main.AbilityNameOmegaSurge,
                "Omega Surge",
                "Synthesizes an immediate ring of 3 elite Random Paragons (max 4 active), Tier 5s, and Level 18-20 Heroes.",
                "Paragon-Icon",
                35f,
                Id);
        }
    }
}
