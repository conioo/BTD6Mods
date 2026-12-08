using BTD_Mod_Helper;
using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Extensions;
using BTD6RandomMonkeysGenerator.MonkeysRandomGenerator;
using HarmonyLib;
using Il2CppAssets.Scripts;
using Il2CppAssets.Scripts.Models;
using Il2CppAssets.Scripts.Models.Profile;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Simulation.Towers.Behaviors.Abilities;
using Il2CppAssets.Scripts.Unity;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using System;
using System.Collections.Generic;

namespace BTD6RandomMonkeysGenerator
{
    class Main : BloonsTD6Mod
    {
        public static readonly string Code = "001122Tier";
        public static readonly string CodeTier0 = "001122Tier0!";
        public static readonly string CodeTier1 = "001122Tier1!";
        public static readonly string CodeTier2 = "001122Tier2!";
        public static readonly string CodeTier3 = "001122Tier3!";
        public static readonly string CodeTier4 = "001122Tier4!";
        public static readonly string CodeTier5 = "001122Tier5!";
        public static readonly string CodeParagon = "001122Paragon!";

        public static readonly string CodeAbilityPrefix = "001122Ability";
        public static readonly string CodeAbility040 = "001122Ability040!";
        public static readonly string CodeAbility050 = "001122Ability050!";
        public static readonly string CodeAbilityParagon = "001122AbilityParagon!";

        public const string AbilityNameMonkeySurge = "AbilityModel_MonkeySurge";
        public const string AbilityNameHyperSurge = "AbilityModel_HyperSurge";
        public const string AbilityNameOmegaSurge = "AbilityModel_OmegaSurge";

        internal static readonly Dictionary<IntPtr, PendingSpawnContext> PendingSpawns = new();
        private static readonly Dictionary<string, float> BaseSpawnerRates = new();
        private static bool isMatchEnding = false;

        public override void OnApplicationStart()
        {
            base.OnApplicationStart();
            GeneratorMonkeys.ApplySeedSetting(Settings.UseFixedSeed, Settings.Seed);
        }

        public override void OnMatchStart()
        {
            base.OnMatchStart();
            isMatchEnding = false;
            PendingSpawns.Clear();
            SpawnedTowerTracker.Clear();
            GeneratorMonkeys.ApplySeedSetting(Settings.UseFixedSeed, Settings.Seed);
            RefreshGeneratorRatesInGame(Settings.SpawnRateMultiplier);
        }

        public override void OnMatchEnd()
        {
            base.OnMatchEnd();
            ResetMatchTracking();
        }

        public override void OnRestart()
        {
            base.OnRestart();
            ResetMatchTracking();
        }

        public override void OnGameObjectsReset()
        {
            base.OnGameObjectsReset();
            ResetMatchTracking();
        }

        private static void ResetMatchTracking()
        {
            isMatchEnding = true;
            PendingSpawns.Clear();
            SpawnedTowerTracker.Clear();
            GeneratorAnimationManager.Clear();
            GeneratorSounds.ResetCooldown();
            SpawnedTimerAndLockUI.Reset();
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            GeneratorAnimationManager.Update(UnityEngine.Time.deltaTime);
            SpawnedTimerAndLockUI.Update();
        }

        public override void OnTowerCreated(Tower tower, Il2CppAssets.Scripts.Simulation.Objects.Entity target, Model modelToUse)
        {
            base.OnTowerCreated(tower, target, modelToUse);
            ApplyRateSettingToSingleTower(tower);
            GeneratorAnimationManager.OnTowerCreatedOrUpgraded(tower);
        }

        public override void OnTowerUpgraded(Tower tower, string upgradeName, TowerModel newBaseTowerModel)
        {
            base.OnTowerUpgraded(tower, upgradeName, newBaseTowerModel);
            ApplyRateSettingToSingleTower(tower);
            GeneratorAnimationManager.OnTowerCreatedOrUpgraded(tower);
        }

        public override void OnTowerDestroyed(Tower tower)
        {
            base.OnTowerDestroyed(tower);
            SpawnedTowerTracker.Unregister(tower);
        }

        public override void OnTowerSold(Tower tower, float amount)
        {
            base.OnTowerSold(tower, amount);
            SpawnedTowerTracker.Unregister(tower);
        }

        public override void OnAbilityCast(Ability ability)
        {
            base.OnAbilityCast(ability);

            string abName = ability?.abilityModel?.name;
            if (string.IsNullOrEmpty(abName) || ability.tower == null || ability.tower.IsDestroyed)
            {
                return;
            }

            if (abName == AbilityNameMonkeySurge)
            {
                GeneratorMonkeys.SpawnAbilityBurst(ability.tower, 3, CodeAbility040);
            }
            else if (abName == AbilityNameHyperSurge)
            {
                GeneratorMonkeys.SpawnAbilityBurst(ability.tower, 4, CodeAbility050);
            }
            else if (abName == AbilityNameOmegaSurge)
            {
                GeneratorMonkeys.SpawnAbilityBurst(ability.tower, 3, CodeAbilityParagon);
            }
        }

        internal static void RefreshGeneratorRatesInGame(double rateMultiplier)
        {
            float mult = Math.Clamp((float)rateMultiplier, 0.25f, 5.0f);
            string generatorId = ModContent.GetInstance<MonkeysGenerator>()?.Id;
            if (string.IsNullOrEmpty(generatorId))
            {
                return;
            }

            ApplyRateToGameModel(Game.instance?.model, generatorId, mult);

            if (InGame.instance != null)
            {
                ApplyRateToGameModel(InGameExt.GetGameModel(InGame.instance), generatorId, mult);

                foreach (var tower in InGameExt.GetTowers(InGame.instance))
                {
                    ApplyRateSettingToSingleTower(tower);
                }
            }
        }

        private static void ApplyRateToGameModel(GameModel gameModel, string generatorId, float mult)
        {
            if (gameModel == null)
            {
                return;
            }

            foreach (var tm in gameModel.GetTowerModels(generatorId))
            {
                ScaleSpawnerRateForModel(tm, mult);
            }
        }

        private static void ApplyRateSettingToSingleTower(Tower tower)
        {
            if (tower?.towerModel == null)
            {
                return;
            }

            string generatorId = ModContent.GetInstance<MonkeysGenerator>()?.Id;
            if (string.IsNullOrEmpty(generatorId) || tower.towerModel.baseId != generatorId)
            {
                return;
            }

            float mult = Math.Clamp((float)Settings.SpawnRateMultiplier, 0.25f, 5.0f);
            if (Math.Abs(mult - 1f) < 0.001f && !BaseSpawnerRates.ContainsKey(tower.towerModel.name))
            {
                return;
            }

            var copy = tower.towerModel.Duplicate();
            ScaleSpawnerRateForModel(copy, mult);
            tower.SetTowerModel(copy);
        }

        private static void ScaleSpawnerRateForModel(TowerModel tm, float mult)
        {
            if (tm == null)
            {
                return;
            }

            var spawnerAttack = MonkeysGenerator.FindSpawnerAttack(tm);
            var weapon = spawnerAttack?.weapons != null && spawnerAttack.weapons.Count > 0 ? spawnerAttack.weapons[0] : null;
            if (weapon == null)
            {
                return;
            }

            if (!BaseSpawnerRates.TryGetValue(tm.name, out float baseRate))
            {
                baseRate = weapon.rate;
                BaseSpawnerRates[tm.name] = baseRate;
            }

            weapon.rate = Math.Max(0.15f, baseRate / mult);
        }

        [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.CreateTower))]
        internal static class TowerManager_CreateTower_Patch
        {
            [HarmonyPrefix]
            private static bool Prefix(TowerManager __instance, ref TowerModel def, ObjectId parentTowerId)
            {
                if (def == null || string.IsNullOrEmpty(def.name))
                {
                    return true;
                }

                string originalName = def.name;
                bool isGeneratorSpawn = originalName.StartsWith(Code) ||
                                        originalName == CodeParagon ||
                                        originalName.StartsWith(CodeAbilityPrefix);
                if (!isGeneratorSpawn)
                {
                    return true;
                }

                Tower parentTower = parentTowerId.IsValid ? __instance.GetTowerById(parentTowerId) : null;
                if (GeneratorMonkeys.TryPrepareSpawn(parentTower, originalName, out var preparedModel, out var ctx))
                {
                    // Enforce optional per-generator active cap only on passive spawns (allow bursts to exceed slightly or cap safely)
                    if (!originalName.StartsWith(CodeAbilityPrefix) && ctx.ParentDataId != 0u && ctx.Stats.MaxActiveCap > 0)
                    {
                        SpawnedTowerTracker.EnforceCapBeforeSpawn(__instance, ctx.ParentDataId, ctx.Stats.MaxActiveCap);
                    }

                    def = preparedModel;
                    if (PendingSpawns.Count > 64)
                    {
                        PendingSpawns.Clear();
                    }

                    PendingSpawns[preparedModel.Pointer] = ctx;
                }

                return true;
            }

            [HarmonyPostfix]
            private static void Postfix(Tower __result, TowerModel def)
            {
                PendingSpawnContext ctx = null;
                if (def != null && PendingSpawns.TryGetValue(def.Pointer, out ctx))
                {
                    PendingSpawns.Remove(def.Pointer);
                }
                else if (__result?.towerModel != null && PendingSpawns.TryGetValue(__result.towerModel.Pointer, out ctx))
                {
                    PendingSpawns.Remove(__result.towerModel.Pointer);
                }

                if (ctx != null && __result != null && !__result.IsDestroyed)
                {
                    GeneratorMonkeys.FinalizeSpawnedTower(__result, ctx);
                    if (ctx.ParentDataId != 0u)
                    {
                        GeneratorAnimationManager.TriggerBuildAnimation(ctx.ParentDataId);
                        GeneratorSounds.PlaySpawnSound();
                    }
                }
            }
        }

        [HarmonyPatch(typeof(Tower), nameof(Tower.OnExpire))]
        internal static class Tower_OnExpire_Patch
        {
            [HarmonyPrefix]
            private static void Prefix(Tower __instance)
            {
                if (!isMatchEnding && __instance != null)
                {
                    SpawnedTowerTracker.HandleExpired(__instance);
                }
            }
        }
    }
}
