using BTD_Mod_Helper.Api.Towers;
using BTD_Mod_Helper.Extensions;
using BTD6RandomMonkeysGenerator.Set;
using Il2CppAssets.Scripts.Models;
using Il2CppAssets.Scripts.Models.GenericBehaviors;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Abilities;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Attack;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Attack.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Projectiles.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Weapons.Behaviors;
using Il2CppAssets.Scripts.Unity;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Linq;

namespace BTD6RandomMonkeysGenerator
{
    class MonkeysGenerator : ModTower<RandomMonkeysSet>
    {
        public override string BaseTower => TowerType.EngineerMonkey + "-100";
        public override int Cost => 800;

        public override int TopPathUpgrades => 5;
        public override int MiddlePathUpgrades => 5;
        public override int BottomPathUpgrades => 5;
        public override ParagonMode ParagonMode => ParagonMode.Base555;

        public override string Description => "Generates temporary random monkeys around itself. Top increases tier, Middle speeds up & surges, Bottom adds crosspaths, camo, buffs & salvage cash.";

        public override void ModifyBaseTowerModel(TowerModel towerModel)
        {
            var attacks = towerModel.GetAttackModels();
            var spawnerAttack = FindSpawnerAttack(towerModel);
            var mainAttack = attacks.FirstOrDefault(model => model != spawnerAttack && model.name.Contains("AttackModel_Attack"))
                             ?? attacks.FirstOrDefault(model => model != spawnerAttack);

            if (spawnerAttack != null)
            {
                // Remove Engineer's vanilla "Sentry" SubTowerFilterModel so random baseIds obey our per-generator cap tracker
                if (spawnerAttack.weapons != null && spawnerAttack.weapons.Count > 0 && spawnerAttack.weapons[0] != null)
                {
                    spawnerAttack.weapons[0].RemoveBehaviors<SubTowerFilterModel>();
                }

                SetSpawnerDummyTower(spawnerAttack, Main.CodeTier0);
                spawnerAttack.range += 20;
            }

            towerModel.range += 20;

            if (mainAttack != null)
            {
                towerModel.RemoveBehavior(mainAttack);
            }

            MultiplySpawnRate(towerModel, 1.35f);
            DisableTowerRotation(towerModel);
            GeneratorSounds.ApplyTowerInteractionSounds(towerModel);
        }

        internal static void DisableTowerRotation(TowerModel towerModel)
        {
            if (towerModel == null)
            {
                return;
            }

            towerModel.doesntRotate = true;
            towerModel.RemoveBehaviors<RotateToDefaultPositionTowerModel>();

            var displayModel = towerModel.GetBehavior<DisplayModel>();
            if (displayModel != null)
            {
                displayModel.ignoreRotation = true;
            }

            foreach (var attack in towerModel.GetAttackModels())
            {
                if (attack == null) continue;
                attack.RemoveBehaviors<RotateToTargetModel>();
                attack.RemoveBehaviors<RotateSideToTargetModel>();
                attack.RemoveBehaviors<RotateToPointerModel>();
                attack.RemoveBehaviors<RotateToParentModel>();
                attack.RemoveBehaviors<RotateToMiddleOfTargetsModel>();
                attack.RemoveBehaviors<RotateToDefaultPositionModel>();
            }
        }

        internal static void ConfigureUpgradeSpawner(TowerModel towerModel, string spawnCode)
        {
            var spawnerAttack = FindSpawnerAttack(towerModel);
            if (spawnerAttack != null)
            {
                SetSpawnerDummyTower(spawnerAttack, spawnCode);
            }
        }

        internal static void MultiplySpawnRate(TowerModel towerModel, float rateMultiplier)
        {
            var spawnerAttack = FindSpawnerAttack(towerModel);
            var weapon = spawnerAttack?.weapons != null && spawnerAttack.weapons.Count > 0 ? spawnerAttack.weapons[0] : null;
            if (weapon != null)
            {
                weapon.rate = Math.Max(0.25f, weapon.rate * rateMultiplier);
            }
        }

        internal static void AddSurgeAbility(
            TowerModel towerModel,
            string abilityModelName,
            string displayName,
            string description,
            string iconName,
            float cooldown,
            string upgradeId)
        {
            var ability = CreateAbilityModelExt.Create(new CreateAbilityModelExt.Args
            {
                modelName = abilityModelName,
                displayName = displayName,
                description = description,
                icon = GetSpriteReference<Main>(iconName),
                cooldown = cooldown,
                canActivateBetweenRounds = false,
                startOffCooldown = true,
                addedViaUpgrade = upgradeId,
                enabled = true,
                behaviors = new Il2CppReferenceArray<Model>(new Model[]
                {
                    GeneratorSounds.CreateAbilitySoundBehavior(abilityModelName)
                })
            });

            towerModel.AddBehavior(ability);
        }

        internal static AttackModel FindSpawnerAttack(TowerModel towerModel)
        {
            var attacks = towerModel.GetAttackModels();
            return attacks.FirstOrDefault(model => model.name.Contains("AttackModel_Spawner"))
                   ?? attacks.FirstOrDefault(model => model.weapons != null && model.weapons.Any(w => w?.projectile?.GetBehavior<CreateTowerModel>() != null))
                   ?? towerModel.GetAttackModel();
        }

        private static void SetSpawnerDummyTower(AttackModel spawnerAttack, string spawnCode)
        {
            if (spawnerAttack.weapons == null || spawnerAttack.weapons.Count == 0)
            {
                return;
            }

            var createModel = spawnerAttack.weapons[0]?.projectile?.GetBehavior<CreateTowerModel>();
            if (createModel == null)
            {
                return;
            }

            var addMonkey = Game.instance.model.GetTowerModel(TowerType.DartMonkey).Duplicate();
            addMonkey.cost = 0;
            addMonkey.name = spawnCode;

            createModel.tower = addMonkey;
        }

        public override string Icon => "GeneratorIcon";
        public override string Portrait => "GeneratorIcon";
    }
}
