using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Extensions;
using Il2Cpp;
using Il2CppAssets.Scripts;
using Il2CppAssets.Scripts.Models;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Attack;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Attack.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Filters;
using Il2CppAssets.Scripts.Models.Towers.Projectiles;
using Il2CppAssets.Scripts.Models.Towers.Projectiles.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Weapons;
using Il2CppAssets.Scripts.Simulation;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Simulation.Towers.Behaviors;
using Il2CppAssets.Scripts.Unity;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using System;
using System.Collections.Generic;
using Math = System.Math;
using SVector2 = Il2CppAssets.Scripts.Simulation.SMath.Vector2;
using SVector3 = Il2CppAssets.Scripts.Simulation.SMath.Vector3;

namespace BTD6RandomMonkeysGenerator.MonkeysRandomGenerator
{
    internal enum SpawnedKind
    {
        Standard,
        Hero,
        Paragon
    }

    internal sealed class GeneratorBuildStats
    {
        public int TopTier { get; set; }
        public int MidTier { get; set; }
        public int BotTier { get; set; }
        public bool IsParagon { get; set; }
        public int GeneratorParagonDegree { get; set; }

        public float BaseLifespan { get; set; }
        public int BaseRounds { get; set; }
        public int MaxActiveCap { get; set; }
        public float AttackSpeedMultiplier { get; set; } = 1f;
        public float RangeMultiplier { get; set; } = 1f;
        public int MinRolledTier { get; set; }
        public int MaxParagonsCap { get; set; }
        public int DamageBonus { get; set; }
        public int PierceBonus { get; set; }
        public int CamoDamageBonus { get; set; }
        public int ArmorDamageBonus { get; set; }
        public bool GrantCamo { get; set; }
        public bool GrantAllBloonPop { get; set; }
        public bool GuaranteeTier2Crosspath { get; set; }
        public float BonusTierChance { get; set; }
        public float HeroChance { get; set; }
        public float ParagonChance { get; set; }
        public float SalvageCashBasePerTier { get; set; }
    }

    internal sealed class PendingSpawnContext
    {
        public SpawnedKind Kind { get; set; }
        public GeneratorBuildStats Stats { get; set; }
        public float FinalLifespan { get; set; }
        public int FinalRounds { get; set; }
        public int EffectiveTier { get; set; }
        public int TargetHeroLevel { get; set; } = 1;
        public int TargetParagonDegree { get; set; } = 1;
        public uint ParentDataId { get; set; }
        public float SalvageCash { get; set; }
    }

    internal static class GeneratorMonkeys
    {
        private static readonly float[] TierLifespans = { 15f, 20f, 30f, 40f, 60f, 100f };
        private static readonly int[] TierRounds = { 1, 1, 1, 1, 2, 2 };

        private static readonly List<string> FallbackMonkeys = new()
        {
            TowerType.DartMonkey,
            TowerType.BoomerangMonkey,
            TowerType.BombShooter,
            TowerType.TackShooter,
            TowerType.IceMonkey,
            TowerType.GlueGunner,
            TowerType.SniperMonkey,
            TowerType.MonkeySub,
            TowerType.MonkeyBuccaneer,
            TowerType.MonkeyAce,
            TowerType.HeliPilot,
            TowerType.MortarMonkey,
            TowerType.DartlingGunner,
            TowerType.WizardMonkey,
            TowerType.SuperMonkey,
            TowerType.NinjaMonkey,
            TowerType.Alchemist,
            TowerType.Druid,
            TowerType.BananaFarm,
            TowerType.SpikeFactory,
            TowerType.MonkeyVillage,
            TowerType.EngineerMonkey,
            TowerType.BeastHandler,
            TowerType.Mermonkey,
            TowerType.Desperado
        };

        private static readonly List<string> AllMonkeys = new();
        private static readonly List<string> AllHeroes = new();
        private static readonly List<string> AllParagons = new();
        private static bool poolInitialized = false;
        private static string lastPickedBaseId;
        private static Random RandomGenerator = new Random();

        public static void InvalidatePool()
        {
            poolInitialized = false;
        }

        public static void ApplySeedSetting(bool useFixedSeed, int seed)
        {
            RandomGenerator = useFixedSeed ? new Random(seed) : new Random();
        }

        private static void EnsurePoolInitialized()
        {
            if (poolInitialized)
            {
                return;
            }

            AllMonkeys.Clear();
            AllHeroes.Clear();
            AllParagons.Clear();

            var baseGameModel = Game.instance?.model;
            bool includeModded = Settings.IncludeModdedTowers;
            string selfGeneratorId = ModContent.GetInstance<MonkeysGenerator>()?.Id;

            if (baseGameModel != null)
            {
                var seenMonkeys = new HashSet<string>();

                // Include all shop standard towers (water towers, MonkeyAce, BeastHandler, Mermonkey, Desperado, etc.)
                foreach (var details in baseGameModel.GetAllShopTowerDetails())
                {
                    if (details == null || string.IsNullOrEmpty(details.towerId))
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(selfGeneratorId) && details.towerId == selfGeneratorId)
                    {
                        continue;
                    }

                    var baseTower = baseGameModel.GetTower(details.towerId, 0, 0, 0);
                    if (baseTower == null || !baseTower.IsStandardTower())
                    {
                        continue;
                    }

                    if (!includeModded && !baseTower.IsStandardVanillaTower())
                    {
                        continue;
                    }

                    if (baseTower.GetModTower() is MonkeysGenerator)
                    {
                        continue;
                    }

                    if (seenMonkeys.Add(details.towerId))
                    {
                        AllMonkeys.Add(details.towerId);
                    }
                }

                // Scan heroes & paragons cleanly across all base towers
                foreach (var tower in baseGameModel.towers)
                {
                    if (tower == null || !tower.IsBaseTower)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(selfGeneratorId) && tower.baseId == selfGeneratorId)
                    {
                        continue;
                    }

                    if (tower.GetModTower() is MonkeysGenerator)
                    {
                        continue;
                    }

                    if (includeModded || tower.IsStandardVanillaTower())
                    {
                        if (tower.IsStandardTower() && seenMonkeys.Add(tower.baseId))
                        {
                            AllMonkeys.Add(tower.baseId);
                        }

                        if (tower.IsHero() && !tower.IsSubEntity && tower.name != "Sheriff")
                        {
                            AllHeroes.Add(tower.baseId);
                        }

                        if (baseGameModel.GetParagonTower(tower.baseId) != null && !AllParagons.Contains(tower.baseId))
                        {
                            AllParagons.Add(tower.baseId);
                        }
                    }
                }

                poolInitialized = AllMonkeys.Count > 0;
            }

            if (AllMonkeys.Count == 0)
            {
                AllMonkeys.AddRange(FallbackMonkeys);
            }
        }

        private static GameModel GetActiveGameModel()
        {
            if (InGame.instance != null)
            {
                var matchModel = InGameExt.GetGameModel(InGame.instance);
                if (matchModel != null)
                {
                    return matchModel;
                }
            }

            return Game.instance?.model;
        }

        public static GeneratorBuildStats ComputeStats(Tower parentGenerator, string dummyCode)
        {
            int fallbackTier = ParseCodeTier(dummyCode);
            int topTier = fallbackTier;
            int midTier = 0;
            int botTier = 0;
            bool isParagon = dummyCode != null && dummyCode.Contains(Main.CodeParagon);
            int paragonDegree = 1;

            if (parentGenerator?.towerModel != null)
            {
                var tm = parentGenerator.towerModel;
                isParagon = tm.isParagon || isParagon;
                if (isParagon)
                {
                    topTier = 5;
                    midTier = 5;
                    botTier = 5;
                    var paragonBehavior = parentGenerator.GetTowerBehavior<ParagonTower>();
                    if (paragonBehavior != null)
                    {
                        paragonDegree = Math.Max(1, paragonBehavior.GetCurrentDegree());
                    }
                }
                else
                {
                    var tiers = tm.tiers;
                    if (tiers != null && tiers.Count >= 3)
                    {
                        topTier = Math.Clamp(tiers[0], 0, 5);
                        midTier = Math.Clamp(tiers[1], 0, 5);
                        botTier = Math.Clamp(tiers[2], 0, 5);
                    }
                }
            }

            var stats = new GeneratorBuildStats
            {
                TopTier = topTier,
                MidTier = midTier,
                BotTier = botTier,
                IsParagon = isParagon,
                GeneratorParagonDegree = paragonDegree
            };

            // Base floor from Middle/Bottom Tier 3+, plus crosspath synergy from Top 1 & Top 2 so 2-5-0 / 2-0-5 are meaningfully stronger than 0-5-0 / 0-0-5!
            int minTier = topTier;
            if (midTier >= 3 || botTier >= 3)
            {
                int specialtyFloor = Math.Max(
                    midTier >= 5 ? 3 : (midTier >= 4 ? 3 : (midTier >= 3 ? 2 : 0)),
                    botTier >= 5 ? 3 : (botTier >= 4 ? 3 : (botTier >= 3 ? 2 : 0)));

                // Top crosspath (1-x-x / 2-x-x) boosts specialty floor (+1 at Top 2, +20% bonus tier at Top 1)
                int crosspathTierLift = (topTier >= 2 && topTier < 5) ? 1 : 0;
                minTier = Math.Max(minTier, Math.Min(4, specialtyFloor + crosspathTierLift));
            }

            stats.MinRolledTier = Math.Clamp(minTier, 0, 5);
            int lifeTierIndex = isParagon ? 5 : stats.MinRolledTier;
            stats.BaseLifespan = TierLifespans[lifeTierIndex];
            stats.BaseRounds = TierRounds[lifeTierIndex];

            // Middle path progression: faster rate, lifespan, rounds, cap, attack speed & range buffs
            int capBonus = 0;
            float lifeMult = 1f;
            int extraRounds = 0;

            if (midTier >= 1) capBonus += 1;
            if (midTier >= 2) { lifeMult = 1.5f; extraRounds += 1; }
            if (midTier >= 3)
            {
                capBonus += 2;
                stats.AttackSpeedMultiplier = 1.25f;
                stats.RangeMultiplier = 1.15f;
            }
            if (midTier >= 4)
            {
                lifeMult = 2.0f;
                extraRounds += 2;
                capBonus += 2;
            }
            if (midTier >= 5)
            {
                lifeMult = 2.5f;
                extraRounds += 3;
                capBonus += 3;
                stats.AttackSpeedMultiplier = 1.45f;
                stats.RangeMultiplier = 1.25f;
                stats.BonusTierChance = Math.Max(stats.BonusTierChance, 0.25f);
                stats.HeroChance = Math.Max(stats.HeroChance, 0.15f);
            }

            // Top path Tier 5 capstone bonus: pure T5 army + extra slot + rare Hero/Paragon high-roll
            if (topTier >= 5 && !isParagon)
            {
                capBonus += 2;
                stats.HeroChance = Math.Max(stats.HeroChance, 0.10f);
                stats.ParagonChance = Math.Max(stats.ParagonChance, 0.05f);
                stats.MaxParagonsCap = Math.Max(stats.MaxParagonsCap, 1);
            }

            // Inherently allow all generated monkeys to hit Camo & Lead/Armored Bloons; Bottom path upgrades empower them further
            stats.GrantCamo = true;
            stats.GrantAllBloonPop = true;

            // Bottom path progression: camo/armor specialization, crosspaths, tier boosts, heroes, jackpot Paragons & salvage income
            if (botTier >= 1) stats.CamoDamageBonus = 2;
            if (botTier >= 2)
            {
                stats.GuaranteeTier2Crosspath = true;
                stats.DamageBonus = 1;
                stats.ArmorDamageBonus = 2;
            }
            if (botTier >= 3)
            {
                stats.BonusTierChance = Math.Max(stats.BonusTierChance, 0.30f);
                stats.SalvageCashBasePerTier = 55f;
            }
            if (botTier >= 4)
            {
                stats.BonusTierChance = Math.Max(stats.BonusTierChance, 0.40f);
                stats.HeroChance = Math.Max(stats.HeroChance, 0.25f);
                stats.DamageBonus = 3;
                stats.PierceBonus = 4;
                stats.SalvageCashBasePerTier = 115f;
            }
            if (botTier >= 5)
            {
                stats.BonusTierChance = Math.Max(stats.BonusTierChance, 0.45f);
                stats.HeroChance = Math.Max(stats.HeroChance, 0.35f);
                stats.ParagonChance = Math.Max(stats.ParagonChance, 0.12f);
                stats.MaxParagonsCap = Math.Max(stats.MaxParagonsCap, 2);
                stats.DamageBonus = 6;
                stats.PierceBonus = 8;
                stats.CamoDamageBonus = 4;
                stats.ArmorDamageBonus = 5;
                stats.AttackSpeedMultiplier = Math.Max(stats.AttackSpeedMultiplier, 1.30f);
                stats.SalvageCashBasePerTier = 250f;
            }

            // Top crosspath Tier 1 adds +15% +1 tier chance when backing up Middle/Bottom T3+
            if (topTier == 1 && (midTier >= 3 || botTier >= 3))
            {
                stats.BonusTierChance += 0.15f;
            }

            int baseCap = Settings.MaxActivePerGenerator;
            if (isParagon)
            {
                // Keep Paragon lag-free: shorter lifespan & calm total cap; Paragon roll cap enforced separately at max 4
                stats.BaseLifespan = 52f;
                stats.BaseRounds = 2;
                lifeMult = 1f;
                extraRounds = 0;
                stats.MaxActiveCap = baseCap <= 0 ? 6 : Math.Clamp(baseCap, 4, 6);
                stats.MaxParagonsCap = 4;
                stats.AttackSpeedMultiplier = 1.45f;
                stats.RangeMultiplier = 1.25f;
                stats.DamageBonus = 8;
                stats.PierceBonus = 12;
                stats.CamoDamageBonus = 5;
                stats.ArmorDamageBonus = 6;
                stats.GrantCamo = true;
                stats.GrantAllBloonPop = true;
                stats.GuaranteeTier2Crosspath = true;
                stats.BonusTierChance = 0.75f;
                stats.HeroChance = 0.20f;
                stats.ParagonChance = 0.52f;
                stats.SalvageCashBasePerTier = 600f;
            }
            else
            {
                stats.MaxActiveCap = baseCap <= 0 ? 0 : baseCap + capBonus;
            }

            stats.BaseLifespan *= lifeMult * (float)Settings.LifespanMultiplier;
            stats.BaseRounds += extraRounds + Settings.ExtraRoundsBonus;

            return stats;
        }

        private static int ParseCodeTier(string code)
        {
            if (string.IsNullOrEmpty(code)) return 0;
            if (code.Contains(Main.CodeTier5) || code.Contains(Main.CodeParagon)) return 5;
            if (code.Contains(Main.CodeTier4)) return 4;
            if (code.Contains(Main.CodeTier3)) return 3;
            if (code.Contains(Main.CodeTier2)) return 2;
            if (code.Contains(Main.CodeTier1)) return 1;
            return 0;
        }

        private static string PickFromPool(List<string> pool)
        {
            if (pool == null || pool.Count == 0)
            {
                return null;
            }

            if (Settings.AvoidConsecutiveDuplicates && !string.IsNullOrEmpty(lastPickedBaseId) && pool.Count > 1)
            {
                for (int i = 0; i < 6; i++)
                {
                    string candidate = pool[RandomGenerator.Next(pool.Count)];
                    if (candidate != lastPickedBaseId)
                    {
                        lastPickedBaseId = candidate;
                        return candidate;
                    }
                }
            }

            string picked = pool[RandomGenerator.Next(pool.Count)];
            lastPickedBaseId = picked;
            return picked;
        }

        public static bool TryPrepareSpawn(
            Tower parentGenerator,
            string dummyCode,
            out TowerModel preparedModel,
            out PendingSpawnContext pendingCtx)
        {
            preparedModel = null;
            pendingCtx = null;

            var gameModel = GetActiveGameModel();
            if (gameModel == null)
            {
                return false;
            }

            EnsurePoolInitialized();

            var stats = ComputeStats(parentGenerator, dummyCode);
            bool isAbilityBurst = dummyCode != null && dummyCode.StartsWith(Main.CodeAbilityPrefix);
            int abilityTierBonus = (dummyCode == Main.CodeAbility040 || dummyCode == Main.CodeAbility050) ? 1 : 0;

            SpawnedKind kind = SpawnedKind.Standard;
            int rolledTier = Math.Clamp(stats.MinRolledTier + abilityTierBonus, 0, 5);

            // Optional slight RNG +/-1 tier variance
            if (Settings.UseWeightedTierRolls && !stats.IsParagon)
            {
                double r = RandomGenerator.NextDouble();
                if (r < 0.15 && rolledTier > stats.MinRolledTier) rolledTier--;
                else if (r > 0.85 && rolledTier < 5) rolledTier++;
            }

            // Lucky bonus tier from Mid5 / Bottom Path 3+
            if (stats.BonusTierChance > 0f && RandomGenerator.NextDouble() < stats.BonusTierChance)
            {
                if (rolledTier < 5)
                {
                    rolledTier++;
                }
            }

            // Check Paragon roll (Paragon = max 4 active; Bot5 = max 2 active; Top5 = max 1 active)
            int maxAllowedParagons = stats.MaxParagonsCap;
            bool canRollParagon = Settings.AllowParagons && AllParagons.Count > 0 &&
                                  maxAllowedParagons > 0 && stats.ParagonChance > 0f;
            float effectiveParagonChance = stats.ParagonChance;
            if (canRollParagon && parentGenerator != null)
            {
                var tm = InGame.instance != null ? InGameExt.GetSimulation(InGame.instance)?.towerManager : null;
                int activeParagons = SpawnedTowerTracker.CountActiveParagons(tm, parentGenerator.Id.data);
                if (activeParagons >= maxAllowedParagons)
                {
                    canRollParagon = false;
                }
                else if (stats.IsParagon && activeParagons >= maxAllowedParagons - 1)
                {
                    // Make hitting 4 simultaneous Paragons rare so 2-3 is the typical board state
                    effectiveParagonChance = Math.Min(effectiveParagonChance, 0.22f);
                }
            }

            if (canRollParagon && RandomGenerator.NextDouble() < effectiveParagonChance)
            {
                kind = SpawnedKind.Paragon;
            }
            else if (Settings.AllowHeroes && AllHeroes.Count > 0)
            {
                float heroChance = stats.HeroChance;
                if (dummyCode == Main.CodeAbility050)
                {
                    heroChance = Math.Max(heroChance, 0.35f);
                }

                if (heroChance > 0f && RandomGenerator.NextDouble() < heroChance)
                {
                    kind = SpawnedKind.Hero;
                }
            }

            TowerModel rawPicked = null;
            int targetHeroLevel = 1;
            int targetParagonDegree = 1;

            if (kind == SpawnedKind.Paragon)
            {
                string paragonBase = PickFromPool(AllParagons);
                rawPicked = paragonBase != null ? gameModel.GetParagonTower(paragonBase) : null;
                if (rawPicked != null)
                {
                    targetParagonDegree = stats.IsParagon
                        ? RandomGenerator.Next(1, 101)
                        : RandomGenerator.Next(1, 41);
                }
                else
                {
                    kind = SpawnedKind.Standard;
                }
            }
            else if (kind == SpawnedKind.Hero)
            {
                string heroBase = PickFromPool(AllHeroes);
                rawPicked = heroBase != null ? gameModel.GetTower(heroBase, 0, 0, 0) : null;
                if (rawPicked != null)
                {
                    int minLvl = stats.IsParagon ? 18 : (stats.BotTier >= 5 ? 14 : (dummyCode == Main.CodeAbility050 ? 12 : 8));
                    targetHeroLevel = RandomGenerator.Next(minLvl, 21);
                }
                else
                {
                    kind = SpawnedKind.Standard;
                }
            }

            if (kind == SpawnedKind.Standard)
            {
                string towerId = PickFromPool(AllMonkeys);
                rawPicked = RollStandardTower(gameModel, towerId, rolledTier, stats.GuaranteeTier2Crosspath);
            }

            if (rawPicked == null)
            {
                return false;
            }

            float finalLifespan = isAbilityBurst ? stats.BaseLifespan * 1.15f : stats.BaseLifespan;
            int finalRounds = stats.BaseRounds;
            int effectiveTier = kind == SpawnedKind.Standard ? rolledTier : 5;
            float salvageCash = stats.SalvageCashBasePerTier > 0f
                ? stats.SalvageCashBasePerTier * (effectiveTier + 1)
                : 0f;

            preparedModel = rawPicked.Duplicate();
            ApplyBuffsAndMetadata(preparedModel, stats, finalLifespan, finalRounds);

            pendingCtx = new PendingSpawnContext
            {
                Kind = kind,
                Stats = stats,
                FinalLifespan = finalLifespan,
                FinalRounds = finalRounds,
                EffectiveTier = effectiveTier,
                TargetHeroLevel = targetHeroLevel,
                TargetParagonDegree = targetParagonDegree,
                ParentDataId = parentGenerator != null ? parentGenerator.Id.data : 0u,
                SalvageCash = salvageCash
            };

            return true;
        }

        private static TowerModel RollStandardTower(GameModel model, string towerId, int tier, bool guaranteeTier2Crosspath)
        {
            if (model == null || string.IsNullOrEmpty(towerId))
            {
                return null;
            }

            if (tier <= 0)
            {
                return model.GetTower(towerId, 0, 0, 0);
            }

            int mainPath = RandomGenerator.Next(3);
            int sidePath = RandomGenerator.Next(2);
            int tierSidePath = guaranteeTier2Crosspath
                ? 2
                : (tier == 1 ? RandomGenerator.Next(2) : RandomGenerator.Next(3));

            int p1 = 0, p2 = 0, p3 = 0;
            if (mainPath == 0)
            {
                p1 = tier;
                if (sidePath == 0) p2 = tierSidePath; else p3 = tierSidePath;
            }
            else if (mainPath == 1)
            {
                p2 = tier;
                if (sidePath == 0) p1 = tierSidePath; else p3 = tierSidePath;
            }
            else
            {
                p3 = tier;
                if (sidePath == 0) p1 = tierSidePath; else p2 = tierSidePath;
            }

            return model.GetTower(towerId, p1, p2, p3)
                   ?? model.GetTower(towerId, mainPath == 0 ? tier : 0, mainPath == 1 ? tier : 0, mainPath == 2 ? tier : 0)
                   ?? model.GetTower(towerId, 0, 0, 0);
        }

        public static void ApplyBuffsAndMetadata(TowerModel model, GeneratorBuildStats stats, float lifespan, int rounds)
        {
            if (model == null)
            {
                return;
            }

            // Replace any existing TowerExpireModel cleanly
            model.RemoveBehaviors<TowerExpireModel>();
            model.AddBehavior(new TowerExpireModel(
                "TowerExpireModel_",
                Math.Max(1f, lifespan),
                Math.Max(1, rounds),
                false,
                false,
                string.Empty,
                string.Empty));

            if (Settings.CreditPopsToGenerator && !model.HasBehavior<CreditPopsToParentTowerModel>())
            {
                model.AddBehavior(new CreditPopsToParentTowerModel("CreditPopsToParentTowerModel_"));
            }

            // Show the rolled monkey's actual upgrades while blocking further manual upgrades
            model.dontDisplayUpgrades = false;
            model.cost = 0;

            int p1 = model.tiers != null && model.tiers.Count > 0 ? Math.Clamp(model.tiers[0], 0, 5) : 0;
            int p2 = model.tiers != null && model.tiers.Count > 1 ? Math.Clamp(model.tiers[1], 0, 5) : 0;
            int p3 = model.tiers != null && model.tiers.Count > 2 ? Math.Clamp(model.tiers[2], 0, 5) : 0;
            model.RemoveBehaviors<TowerUpgradeBlockerModel>();
            model.AddBehavior(new TowerUpgradeBlockerModel(
                "TowerUpgradeBlockerModel_MonkeysGenerator",
                p1,
                p2,
                p3,
                "MonkeysGenerator_SpawnLock",
                false));

            if (stats == null)
            {
                return;
            }

            ApplyCombatBuffsRecursive(model, stats, new HashSet<IntPtr>());
        }

        private static void ApplyCombatBuffsRecursive(TowerModel model, GeneratorBuildStats stats, HashSet<IntPtr> visited)
        {
            if (model == null || !visited.Add(model.Pointer))
            {
                return;
            }

            if (stats.RangeMultiplier > 1.001f)
            {
                model.range *= stats.RangeMultiplier;
                foreach (var attack in model.FindDescendants<AttackModel>())
                {
                    if (attack != null)
                    {
                        attack.range *= stats.RangeMultiplier;
                    }
                }
            }

            if (stats.AttackSpeedMultiplier > 1.001f)
            {
                foreach (var weapon in model.FindDescendants<WeaponModel>())
                {
                    if (weapon != null && weapon.rate > 0.02f)
                    {
                        weapon.rate = Math.Max(0.02f, weapon.rate / stats.AttackSpeedMultiplier);
                    }
                }
            }

            if (stats.GrantCamo)
            {
                if (!model.HasBehavior<OverrideCamoDetectionModel>())
                {
                    model.AddBehavior(new OverrideCamoDetectionModel("OverrideCamoDetectionModel_", true));
                }

                foreach (var attack in model.FindDescendants<AttackModel>())
                {
                    RemoveInvisibleFiltersFromAttack(attack);
                }

                foreach (var proj in model.FindDescendants<ProjectileModel>())
                {
                    EnsureProjectileHitsCamo(proj);
                }
            }

            if (stats.DamageBonus > 0 || stats.GrantAllBloonPop)
            {
                foreach (var dmg in model.FindDescendants<DamageModel>())
                {
                    if (dmg == null) continue;
                    if (stats.DamageBonus > 0)
                    {
                        dmg.damage += stats.DamageBonus;
                    }
                    if (stats.GrantAllBloonPop)
                    {
                        dmg.immuneBloonProperties = BloonProperties.None;
                        dmg.immuneBloonPropertiesOriginal = BloonProperties.None;
                    }
                }
            }

            foreach (var proj in model.FindDescendants<ProjectileModel>())
            {
                if (proj == null)
                {
                    continue;
                }

                if (stats.PierceBonus > 0 && proj.pierce > 0f && proj.pierce < 999999f)
                {
                    proj.pierce += stats.PierceBonus;
                    if (proj.maxPierce > 0f)
                    {
                        proj.maxPierce += stats.PierceBonus;
                    }
                }

                if (stats.CamoDamageBonus > 0 || stats.ArmorDamageBonus > 0)
                {
                    if (proj.behaviors == null)
                    {
                        proj.behaviors = new Il2CppReferenceArray<Model>(0);
                    }

                    if (stats.CamoDamageBonus > 0)
                    {
                        proj.AddBehavior(new DamageModifierForTagModel(
                            "DamageModifierForTagModel_MonkeysGenCamo",
                            "Camo",
                            1f,
                            stats.CamoDamageBonus,
                            false,
                            false,
                            false));
                    }

                    if (stats.ArmorDamageBonus > 0)
                    {
                        proj.AddBehavior(new DamageModifierForTagModel(
                            "DamageModifierForTagModel_MonkeysGenFortified",
                            "Fortified",
                            1f,
                            stats.ArmorDamageBonus,
                            false,
                            false,
                            false));
                        proj.AddBehavior(new DamageModifierForTagModel(
                            "DamageModifierForTagModel_MonkeysGenLead",
                            "Lead",
                            1f,
                            stats.ArmorDamageBonus,
                            false,
                            false,
                            false));
                    }
                }
            }

            foreach (var createSubTower in model.FindDescendants<CreateTowerModel>())
            {
                if (createSubTower?.tower != null)
                {
                    ApplyCombatBuffsRecursive(createSubTower.tower, stats, visited);
                }
            }
        }

        private static void RemoveInvisibleFiltersFromAttack(AttackModel attack)
        {
            if (attack == null)
            {
                return;
            }

            foreach (var attackFilter in attack.GetBehaviors<AttackFilterModel>())
            {
                if (attackFilter?.filters != null)
                {
                    var cleaned = StripInvisibleFilters(attackFilter.filters, out bool changed);
                    if (changed)
                    {
                        attackFilter.filters = cleaned;
                    }
                }
            }
        }

        private static void EnsureProjectileHitsCamo(ProjectileModel proj)
        {
            if (proj == null)
            {
                return;
            }

            if (proj.filters != null)
            {
                var cleanedDirect = StripInvisibleFilters(proj.filters, out bool changedDirect);
                if (changedDirect)
                {
                    proj.filters = cleanedDirect;
                }
            }

            foreach (var projFilter in proj.GetBehaviors<ProjectileFilterModel>())
            {
                if (projFilter?.filters != null)
                {
                    var cleaned = StripInvisibleFilters(projFilter.filters, out bool changed);
                    if (changed)
                    {
                        projFilter.filters = cleaned;
                    }
                }
            }
        }

        private static Il2CppReferenceArray<FilterModel> StripInvisibleFilters(
            Il2CppReferenceArray<FilterModel> filters,
            out bool changed)
        {
            changed = false;
            if (filters == null || filters.Count == 0)
            {
                return filters;
            }

            var kept = new List<FilterModel>(filters.Count);
            foreach (var f in filters)
            {
                if (f == null)
                {
                    continue;
                }

                if (f.TryCast<FilterInvisibleModel>() != null)
                {
                    changed = true;
                    continue;
                }

                kept.Add(f);
            }

            return changed ? new Il2CppReferenceArray<FilterModel>(kept.ToArray()) : filters;
        }

        public static void FinalizeSpawnedTower(Tower tower, PendingSpawnContext ctx)
        {
            if (tower == null || tower.IsDestroyed || ctx == null)
            {
                return;
            }

            var sim = InGame.instance != null ? InGameExt.GetSimulation(InGame.instance) : null;
            var gameModel = GetActiveGameModel();

            if (ctx.Kind == SpawnedKind.Hero && ctx.TargetHeroLevel > 1)
            {
                ApplyHeroLevelSafe(tower, sim, ctx.TargetHeroLevel);
                var updatedCopy = tower.towerModel?.Duplicate();
                if (updatedCopy != null)
                {
                    ApplyBuffsAndMetadata(updatedCopy, ctx.Stats, ctx.FinalLifespan, ctx.FinalRounds);
                    tower.SetTowerModel(updatedCopy);
                }
            }
            else if (ctx.Kind == SpawnedKind.Paragon && ctx.TargetParagonDegree > 1)
            {
                ApplyParagonDegreeSafe(tower, gameModel, ctx.TargetParagonDegree);
                var updatedCopy = tower.towerModel?.Duplicate();
                if (updatedCopy != null)
                {
                    ApplyBuffsAndMetadata(updatedCopy, ctx.Stats, ctx.FinalLifespan, ctx.FinalRounds);
                    tower.SetTowerModel(updatedCopy);
                }
            }

            ConfigureSmartTargeting(tower, sim);
            SpawnedTowerTracker.Register(tower, ctx.ParentDataId, ctx.SalvageCash, ctx.FinalLifespan, ctx.Kind == SpawnedKind.Paragon);
        }

        private static void ConfigureSmartTargeting(Tower tower, Simulation sim)
        {
            var model = tower?.towerModel;
            var targetTypes = model?.TargetTypes;
            if (tower == null || tower.IsDestroyed || model == null || targetTypes == null || targetTypes.Count == 0)
            {
                return;
            }

            try
            {
                bool hasCursorFollow = false;
                bool hasManualPoint = false;
                TargetType autonomousTarget = null;
                TargetType lockedTarget = null;

                foreach (var supplier in model.FindDescendants<TargetSupplierModel>())
                {
                    if (supplier == null || !supplier.IsSelectable())
                    {
                        continue;
                    }

                    string supplierId = supplier.GetName();
                    TargetType matchedType = FindMatchingTargetType(targetTypes, supplier, supplierId);

                    if (supplier.TryCast<PursuitSettingModel>() != null ||
                        supplier.TryCast<TargetIndependantModel>() != null)
                    {
                        autonomousTarget ??= matchedType;
                    }
                    else if (supplier.TryCast<FollowTouchSettingModel>() != null ||
                             supplier.TryCast<TargetPointerModel>() != null)
                    {
                        hasCursorFollow = true;
                    }
                    else if (supplier.TryCast<LockInPlaceSettingModel>() != null)
                    {
                        hasManualPoint = true;
                        lockedTarget = matchedType;
                    }
                    else if (supplier.TryCast<TargetSelectedPointModel>() != null)
                    {
                        hasManualPoint = true;
                        lockedTarget ??= matchedType;
                    }
                }

                // Fallback ID scan in case a custom or crosspathed tower registers TargetTypes directly
                for (int i = 0; i < targetTypes.Count; i++)
                {
                    var tt = targetTypes[i];
                    if (tt == null || string.IsNullOrEmpty(tt.id)) continue;

                    if (tt.id == TargetType.Pursuit ||
                        tt.id.Contains("Pursuit", StringComparison.OrdinalIgnoreCase) ||
                        tt.id.Contains("Indep", StringComparison.OrdinalIgnoreCase))
                    {
                        autonomousTarget ??= tt;
                    }
                    else if (tt.id == TargetType.FollowTouch ||
                             tt.id.Contains("Follow", StringComparison.OrdinalIgnoreCase) ||
                             tt.id.Contains("Mouse", StringComparison.OrdinalIgnoreCase))
                    {
                        hasCursorFollow = true;
                    }
                    else if (tt.id == TargetType.LockInPlace ||
                             tt.id.Contains("Lock", StringComparison.OrdinalIgnoreCase))
                    {
                        hasManualPoint = true;
                        lockedTarget ??= tt;
                    }
                }

                if (!hasCursorFollow && !hasManualPoint)
                {
                    return;
                }

                if (autonomousTarget != null)
                {
                    tower.SetTargetType(autonomousTarget);
                    tower.UpdateTargetType();
                    return;
                }

                if (lockedTarget != null)
                {
                    bool isHeli = model.baseId == TowerType.HeliPilot ||
                                  model.HasBehavior<HeliMovementModel>() ||
                                  model.HasBehavior<AirUnitModel>();

                    SVector2 aimPoint = ResolveFixedTargetPoint(sim, tower, isHeli);
                    tower.SetTargetType(lockedTarget);
                    tower.ApplyTargetTypeData(lockedTarget, aimPoint);
                    tower.UpdateTargetType();
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[MonkeysGenerator] Failed configuring smart targeting: {ex.Message}");
            }
        }

        private static TargetType FindMatchingTargetType(
            Il2CppReferenceArray<TargetType> targetTypes,
            TargetSupplierModel supplier,
            string supplierId)
        {
            if (targetTypes != null && !string.IsNullOrEmpty(supplierId))
            {
                for (int i = 0; i < targetTypes.Count; i++)
                {
                    var tt = targetTypes[i];
                    if (tt != null && string.Equals(tt.id, supplierId, StringComparison.OrdinalIgnoreCase))
                    {
                        return tt;
                    }
                }
            }

            return new TargetType(
                string.IsNullOrEmpty(supplierId) ? TargetType.LockInPlace : supplierId,
                supplier.GetIsActionable(),
                supplier.ActionsOnCreate(),
                supplier.ContinueToNextPriority());
        }

        private static SVector2 ResolveFixedTargetPoint(Simulation sim, Tower tower, bool isHeli)
        {
            var pathManager = sim?.Map?.pathManager;
            if (pathManager?.paths != null && pathManager.paths.Count > 0)
            {
                Il2CppAssets.Scripts.Simulation.Track.Path chosenPath = null;
                foreach (var p in pathManager.paths)
                {
                    if (p != null && !p.isHidden && p.isActive && p.segments != null && p.segments.Count > 0)
                    {
                        chosenPath = p;
                        break;
                    }
                }

                if (chosenPath == null)
                {
                    foreach (var p in pathManager.paths)
                    {
                        if (p != null && p.segments != null && p.segments.Count > 0)
                        {
                            chosenPath = p;
                            break;
                        }
                    }
                }

                if (chosenPath?.segments != null && chosenPath.segments.Count > 0)
                {
                    // Walk forward from track entrance until the point enters visible playfield bounds
                    int selectedIdx = Math.Min(chosenPath.segments.Count - 1, Math.Max(0, chosenPath.segments.Count / 14));
                    for (int i = 0; i < chosenPath.segments.Count; i++)
                    {
                        var seg = chosenPath.segments[i];
                        if (seg == null) continue;
                        var pt = seg.point;
                        if (MathF.Abs(pt.x) <= 128f && MathF.Abs(pt.y) <= 96f)
                        {
                            selectedIdx = Math.Min(chosenPath.segments.Count - 1, i + 2);
                            break;
                        }
                    }

                    var targetSeg = chosenPath.segments[selectedIdx];
                    if (targetSeg != null)
                    {
                        float tx = targetSeg.point.x;
                        float ty = targetSeg.point.y;
                        if (isHeli)
                        {
                            // Slight per-tower scatter so multiple locked Helis don't stack on identical coordinates
                            int slot = (int)(tower.Id.data % 5u) - 2;
                            tx = Math.Clamp(tx + slot * 4.5f, -134f, 134f);
                            ty = Math.Clamp(ty + (slot % 2 == 0 ? 4f : -4f), -100f, 100f);
                        }

                        return new SVector2(tx, ty);
                    }
                }
            }

            // Clean fallback: hover/aim near the tower's own position
            float fx = tower.Position != null ? tower.Position.X : 0f;
            float fy = tower.Position != null ? tower.Position.Y : 0f;
            return new SVector2(fx, fy);
        }

        private static void ApplyHeroLevelSafe(Tower tower, Simulation sim, int targetLevel)
        {
            var hero = tower.GetTowerBehavior<Hero>();
            if (hero == null)
            {
                return;
            }

            int maxLevel = hero.maxLevel > 0 ? hero.maxLevel : 20;
            int clamped = Math.Clamp(targetLevel, 1, maxLevel);
            int cashIndex = ResolveValidCashIndex(sim, tower);

            for (int lvl = 2; lvl <= clamped; lvl++)
            {
                hero.UpgradeToLevel(lvl, cashIndex, false, true);
            }
        }

        private static void ApplyParagonDegreeSafe(Tower tower, GameModel gameModel, int targetDegree)
        {
            var paragon = tower.GetTowerBehavior<ParagonTower>();
            var reqs = gameModel?.paragonDegreeDataModel?.powerDegreeRequirements;
            if (paragon == null || reqs == null || reqs.Count == 0)
            {
                return;
            }

            int idx = Math.Clamp(targetDegree - 1, 0, reqs.Count - 1);
            float requiredPower = reqs[idx];

            var info = paragon.investmentInfo;
            info.powerFromBonus = requiredPower;
            info.totalInvestment = requiredPower;
            paragon.investmentInfo = info;
            paragon.UpdateDegree();

            if (paragon.GetCurrentDegree() < targetDegree && idx + 1 < reqs.Count)
            {
                requiredPower = reqs[idx + 1];
                info = paragon.investmentInfo;
                info.powerFromBonus = requiredPower;
                info.totalInvestment = requiredPower;
                paragon.investmentInfo = info;
                paragon.UpdateDegree();
            }

            paragon.CreateDegreeText();
        }

        private static int ResolveValidCashIndex(Simulation sim, Tower tower)
        {
            var managers = sim?.cashManagers;
            if (managers != null && managers.Count > 0)
            {
                if (tower != null && managers.ContainsKey(tower.owner))
                {
                    return tower.owner;
                }

                if (managers.ContainsKey(-1))
                {
                    return -1;
                }

                foreach (var key in managers.Keys)
                {
                    return key;
                }
            }

            return tower != null ? tower.owner : -1;
        }

        public static void SpawnAbilityBurst(Tower parentGenerator, int count, string burstCode)
        {
            if (parentGenerator == null || parentGenerator.IsDestroyed || InGame.instance == null)
            {
                return;
            }

            var sim = InGameExt.GetSimulation(InGame.instance);
            var tm = sim?.towerManager;
            var baseDummy = Game.instance?.model?.GetTowerModel(TowerType.DartMonkey);
            if (sim == null || tm == null || baseDummy == null || parentGenerator.Position == null)
            {
                return;
            }

            float centerX = parentGenerator.Position.X;
            float centerY = parentGenerator.Position.Y;
            float z = parentGenerator.Position.Z;
            float baseAngle = (float)(RandomGenerator.NextDouble() * Math.PI * 2.0);

            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + i * (MathF.PI * 2f / count) + (float)(RandomGenerator.NextDouble() * 0.35 - 0.175);
                float dist = 20f + (float)(RandomGenerator.NextDouble() * 14f);
                float x = Math.Clamp(centerX + MathF.Cos(angle) * dist, -142f, 142f);
                float y = Math.Clamp(centerY + MathF.Sin(angle) * dist, -108f, 108f);

                var area = sim.Map?.GetAreaAtPoint(new SVector2(x, y), null, false, false);
                ObjectId areaId = area != null ? area.Id : parentGenerator.areaPlacedOn;

                var dummy = baseDummy.Duplicate();
                dummy.cost = 0;
                dummy.name = burstCode;

                try
                {
                    tm.CreateTower(
                        dummy,
                        new SVector3(x, y, z),
                        parentGenerator.owner,
                        areaId,
                        parentGenerator.Id,
                        null,
                        false,
                        false,
                        0f,
                        true,
                        0,
                        -1);
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"[MonkeysGenerator] Burst spawn failed: {ex.Message}");
                }
            }
        }
    }
}
