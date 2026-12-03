using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Helpers;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts;
using Il2CppAssets.Scripts.Models;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Simulation.SMath;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Simulation.Towers.Behaviors;
using Il2CppAssets.Scripts.Unity;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppAssets.Scripts.Unity.UI_New.InGame.TowerSelectionMenu;
using Il2CppNinjaKiwi.Localization;
using MelonLoader;
using RandomMonkeys.BloonsMod;
using RandomMonkeys.DefaultOptions;
using RandomMonkeys.Towers;
using RandomMonkeys.UI;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Math = System.Math;

namespace RandomMonkeys.MonkeysRandomGenerator
{
    internal sealed class RolledTowerSpec
    {
        public TowerModel Model { get; set; }
        public RandomRollKind Kind { get; set; }
        public int TargetHeroLevel { get; set; } = 1;
        public int TargetParagonDegree { get; set; } = 1;
    }

    static internal class GeneratorMonkeys
    {
        static private readonly int[] Converter = new int[100];
        static private readonly int[] ConverterLite = new int[100];

        static private readonly List<List<int>> SidePathConverter = new List<List<int>>
        {
            new List<int>{ 0 },                                                 // 0
            new List<int>{ 0, 1 },                                              // 1
            new List<int>{ 0, 0, 1, 1, 2, 2 },                                  // 2
            new List<int>{ 0, 0, 1, 1, 1, 2, 2, 2 },                            // 3
            new List<int>{ 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2 },                // 4 (~17% 0, ~33% 1, 50% 2)
            new List<int>{ 0, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, // 5 (5% 0, 20% 1, 75% 2)
        };

        static internal readonly List<string> AllMonkeys = new List<string>();
        static internal readonly List<string> UnlockedMonkeys = new List<string>();

        static internal readonly List<string> AllHeroes = new List<string>();
        static internal readonly List<string> UnlockedHeroes = new List<string>();

        static internal readonly List<string> AllParagons = new List<string>();
        static internal readonly List<string> UnlockedParagons = new List<string>();

        static internal readonly List<string> AllSubTowers = new List<string>();
        static internal readonly List<string> UnlockedSubTowers = new List<string>();

        static private readonly int numberConverters = 100;
        static private Random RandomGenerator = new Random();

        static private bool initialized = false;
        // 0..5 -> tier costs, 6 -> paragon, 7 -> hero, 8 -> subtower, 9 -> random lite, 10 -> random
        static internal List<float> randomMonkeyCosts = null;

        public static RandomRollKind ParseRollKind(string modelName)
        {
            if (string.IsNullOrEmpty(modelName))
            {
                return RandomRollKind.None;
            }

            if (modelName.Contains("Tier_0")) return RandomRollKind.Tier0;
            if (modelName.Contains("Tier_1")) return RandomRollKind.Tier1;
            if (modelName.Contains("Tier_2")) return RandomRollKind.Tier2;
            if (modelName.Contains("Tier_3")) return RandomRollKind.Tier3;
            if (modelName.Contains("Tier_4")) return RandomRollKind.Tier4;
            if (modelName.Contains("Tier_5")) return RandomRollKind.Tier5;
            if (modelName.Contains("Tier_AnyLite")) return RandomRollKind.TierAnyLite;
            if (modelName.Contains("Tier_Any")) return RandomRollKind.TierAny;
            if (modelName.Contains("RandomHero")) return RandomRollKind.Hero;
            if (modelName.Contains("RandomParagon")) return RandomRollKind.Paragon;
            if (modelName.Contains("RandomSubTower")) return RandomRollKind.SubTower;

            return RandomRollKind.None;
        }

        public static int RollHeroLevel()
        {
            if (BloonsMod.Main.HeroLevelMode == HeroLevelRollMode.Fixed)
            {
                return 1;
            }

            int rawMin = Math.Clamp((int)BloonsMod.Main.HeroMinLevel, 1, 20);
            int rawMax = Math.Clamp((int)BloonsMod.Main.HeroMaxLevel, 1, 20);
            int min = Math.Min(rawMin, rawMax);
            int max = Math.Max(rawMin, rawMax);

            if (BloonsMod.Main.HeroLevelMode == HeroLevelRollMode.RoundScaled)
            {
                // Level increases by +1 every 5 rounds: 1..5 -> Lv 1, 6..10 -> Lv 2, ..., 96..100 -> max Lv 20
                int displayRound = GetCurrentDisplayRound();
                int roundStep = Math.Clamp((displayRound - 1) / 5, 0, 19);
                float fraction = roundStep / 19f;
                int scaled = min + (int)MathF.Round(fraction * (max - min));
                return Math.Clamp(scaled, min, max);
            }

            return RandomGenerator.Next(min, max + 1);
        }

        public static int RollParagonDegree()
        {
            if (BloonsMod.Main.ParagonDegreeMode == ParagonDegreeRollMode.Fixed)
            {
                return 1;
            }

            int rawMin = Math.Clamp((int)BloonsMod.Main.ParagonMinDegree, 1, 100);
            int rawMax = Math.Clamp((int)BloonsMod.Main.ParagonMaxDegree, 1, 100);
            int min = Math.Min(rawMin, rawMax);
            int max = Math.Max(rawMin, rawMax);

            if (BloonsMod.Main.ParagonDegreeMode == ParagonDegreeRollMode.Weighted)
            {
                // Strong skew toward lower/mid degrees so high degrees (80-100) are genuinely rare
                double skewed = Math.Pow(RandomGenerator.NextDouble(), 3.5);
                int degree = min + (int)Math.Floor(skewed * (max - min + 1));
                return Math.Clamp(degree, min, max);
            }

            if (BloonsMod.Main.ParagonDegreeMode == ParagonDegreeRollMode.RoundScaled)
            {
                int displayRound = GetCurrentDisplayRound();
                float progress = Math.Clamp((displayRound - 1) / 140f, 0f, 1f);
                int target = (int)MathF.Round(min + progress * (max - min));
                int lo = Math.Clamp(target - 10, min, max);
                int hi = Math.Clamp(target + 10, min, max);
                return RandomGenerator.Next(lo, hi + 1);
            }

            return RandomGenerator.Next(min, max + 1);
        }

        static private int GetCurrentDisplayRound()
        {
            var sim = InGame.instance != null ? InGameExt.GetSimulation(InGame.instance) : null;
            return sim != null ? Math.Max(1, sim.GetCurrentRound() + 1) : 1;
        }

        static private string GetMonkey(List<string> monkeys, string excludeBaseId = null)
        {
            if (monkeys == null || monkeys.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(excludeBaseId) && monkeys.Count > 1)
            {
                for (int i = 0; i < 6; i++)
                {
                    string pick = monkeys[RandomGenerator.Next(monkeys.Count)];
                    if (pick != excludeBaseId)
                    {
                        return pick;
                    }
                }
            }

            return monkeys[RandomGenerator.Next(monkeys.Count)];
        }

        static internal RolledTowerSpec RollSpecForKind(RandomRollKind kind, GameModel gameModel, string excludeBaseOrModelName = null)
        {
            if (gameModel == null)
            {
                gameModel = InGame.instance != null ? InGameExt.GetGameModel(InGame.instance) : Game.instance?.model;
            }

            if (gameModel == null)
            {
                return null;
            }

            switch (kind)
            {
                case RandomRollKind.Tier0:
                case RandomRollKind.Tier1:
                case RandomRollKind.Tier2:
                case RandomRollKind.Tier3:
                case RandomRollKind.Tier4:
                case RandomRollKind.Tier5:
                    return RollStandardSpec(kind, (int)kind, gameModel, excludeBaseOrModelName);

                case RandomRollKind.TierAnyLite:
                    return RollStandardSpec(kind, ConverterLite[RandomGenerator.Next(numberConverters)], gameModel, excludeBaseOrModelName);

                case RandomRollKind.TierAny:
                    return RollStandardSpec(kind, Converter[RandomGenerator.Next(numberConverters)], gameModel, excludeBaseOrModelName);

                case RandomRollKind.Hero:
                {
                    var heroName = GetMonkey(UnlockedHeroes, excludeBaseOrModelName);
                    if (string.IsNullOrEmpty(heroName))
                    {
                        return null;
                    }

                    var model = gameModel.GetHeroWithNameAndLevel(heroName, 1);
                    if (model == null)
                    {
                        return null;
                    }

                    model = ApplyHideUpgradesIfNeeded(model);
                    return new RolledTowerSpec
                    {
                        Model = model,
                        Kind = kind,
                        TargetHeroLevel = RollHeroLevel()
                    };
                }

                case RandomRollKind.Paragon:
                {
                    var paragonBaseId = GetMonkey(UnlockedParagons, excludeBaseOrModelName);
                    if (string.IsNullOrEmpty(paragonBaseId))
                    {
                        return null;
                    }

                    var model = gameModel.GetParagonTower(paragonBaseId);
                    if (model == null)
                    {
                        return null;
                    }

                    model = ApplyHideUpgradesIfNeeded(model);
                    return new RolledTowerSpec
                    {
                        Model = model,
                        Kind = kind,
                        TargetParagonDegree = RollParagonDegree()
                    };
                }

                case RandomRollKind.SubTower:
                {
                    var subTowerName = GetMonkey(UnlockedSubTowers, excludeBaseOrModelName);
                    var model = string.IsNullOrEmpty(subTowerName) ? null : gameModel.GetTower(subTowerName);
                    if (model == null)
                    {
                        return null;
                    }

                    return new RolledTowerSpec
                    {
                        Model = ApplyHideUpgradesIfNeeded(model),
                        Kind = kind
                    };
                }

                default:
                    return null;
            }
        }

        static private RolledTowerSpec RollStandardSpec(RandomRollKind kind, int tier, GameModel gameModel, string excludeModelName)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                string towerType = GetMonkey(UnlockedMonkeys);
                if (string.IsNullOrEmpty(towerType))
                {
                    return null;
                }

                int mainPath = RandomGenerator.Next(3);
                int sidePath = RandomGenerator.Next(2);
                int clampedTier = Math.Clamp(tier, 0, 5);
                int tierSidePath = SidePathConverter[clampedTier][RandomGenerator.Next(SidePathConverter[clampedTier].Count)];

                int path0 = 0, path1 = 0, path2 = 0;
                if (mainPath == 0)
                {
                    path0 = clampedTier;
                    if (sidePath == 0) path1 = tierSidePath;
                    else path2 = tierSidePath;
                }
                else if (mainPath == 1)
                {
                    path1 = clampedTier;
                    if (sidePath == 0) path0 = tierSidePath;
                    else path2 = tierSidePath;
                }
                else
                {
                    path2 = clampedTier;
                    if (sidePath == 0) path0 = tierSidePath;
                    else path1 = tierSidePath;
                }

                var model = gameModel.GetTower(towerType, path0, path1, path2);
                if (model == null)
                {
                    continue;
                }

                // Avoid rerolling into the exact same tower upgrade combination when alternatives exist
                if (!string.IsNullOrEmpty(excludeModelName) && model.name == excludeModelName && attempt < 8)
                {
                    continue;
                }

                return new RolledTowerSpec
                {
                    Model = ApplyHideUpgradesIfNeeded(model),
                    Kind = kind
                };
            }

            return null;
        }

        static private TowerModel ApplyHideUpgradesIfNeeded(TowerModel model)
        {
            if (model != null && BloonsMod.Main.HideUpgrades)
            {
                var copy = model.Duplicate();
                copy.dontDisplayUpgrades = true;
                return copy;
            }

            return model;
        }

        static private int ResolveValidCashIndex(Tower tower)
        {
            var sim = InGame.instance != null ? InGameExt.GetSimulation(InGame.instance) : null;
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

        /// <summary>
        /// Levels a newly placed Hero tower up to targetLevel using BTD6's native XP-upgrade cost per step
        /// so its total normal cash value accurately reflects Level 1 cost + cash level-ups.
        /// </summary>
        static internal float FinalizeHeroAndCalculateNormalCost(Tower tower, GameModel gameModel, int targetLevel)
        {
            if (tower?.towerModel == null)
            {
                return 0f;
            }

            float normalCost = gameModel?.GetTower(tower.towerModel.baseId)?.cost ?? tower.towerModel.cost;
            var hero = tower.GetTowerBehavior<Hero>();
            if (hero == null || targetLevel <= 1)
            {
                return normalCost;
            }

            int maxLevel = hero.maxLevel > 0 ? hero.maxLevel : 20;
            int clampedTarget = Math.Clamp(targetLevel, 1, maxLevel);
            int cashIndex = ResolveValidCashIndex(tower);

            for (int lvl = 2; lvl <= clampedTarget; lvl++)
            {
                normalCost += MathF.Max(0f, hero.GetCostToLevelUp());
                hero.UpgradeToLevel(lvl, cashIndex, false, true);
            }

            if (BloonsMod.Main.HideUpgrades && tower.towerModel != null && !tower.towerModel.dontDisplayUpgrades)
            {
                var copy = tower.towerModel.Duplicate();
                copy.dontDisplayUpgrades = true;
                tower.SetTowerModel(copy);
            }

            return normalCost;
        }

        /// <summary>
        /// Applies a rolled Paragon Degree by populating InvestmentInfo with the required power threshold
        /// and running UpdateDegree so stats, mutators, and degree visuals match the target degree.
        /// </summary>
        static internal void FinalizeParagonDegree(Tower tower, GameModel gameModel, int targetDegree, bool showDegreeText)
        {
            if (tower == null || targetDegree <= 1)
            {
                return;
            }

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

            if (showDegreeText)
            {
                paragon.CreateDegreeText();
            }
        }

        static internal void RestoreLoadedParagonDegree(Tower tower, int savedDegree)
        {
            if (tower == null || savedDegree <= 1)
            {
                return;
            }

            var paragon = tower.GetTowerBehavior<ParagonTower>();
            if (paragon == null || paragon.GetCurrentDegree() >= savedDegree)
            {
                return;
            }

            var gameModel = InGame.instance != null ? InGameExt.GetGameModel(InGame.instance) : Game.instance?.model;
            FinalizeParagonDegree(tower, gameModel, savedDegree, showDegreeText: false);
        }

        static internal float CalculateNormalTowerCost(GameModel gameModel, TowerModel model, float heroCostOverride = 0f)
        {
            if (model == null)
            {
                return 0f;
            }

            if (heroCostOverride > 0f || model.IsHero())
            {
                return heroCostOverride > 0f
                    ? heroCostOverride
                    : (gameModel?.GetTower(model.baseId)?.cost ?? model.cost);
            }

            if (gameModel == null)
            {
                return model.cost;
            }

            var baseModel = gameModel.GetTower(model.baseId);
            float baseCost = baseModel?.cost ?? model.cost;

            if (model.isParagon)
            {
                float paragonTotal = baseCost * 3f;
                if (baseModel != null)
                {
                    for (int path = 0; path < 3; path++)
                    {
                        for (int tier = 1; tier <= 5; tier++)
                        {
                            paragonTotal += baseModel.GetUpgrade(path, tier)?.cost ?? 0f;
                        }
                    }
                }

                var paragonUpgrade = gameModel.GetParagonUpgrade(model.baseId)
                                     ?? gameModel.GetParagonUpgradeForTowerId(model.baseId);
                paragonTotal += paragonUpgrade?.cost ?? model.cost;
                return paragonTotal;
            }

            float total = baseCost;
            if (model.appliedUpgrades != null && model.appliedUpgrades.Count > 0)
            {
                foreach (var upgradeId in model.appliedUpgrades)
                {
                    total += gameModel.GetUpgrade(upgradeId)?.cost ?? 0f;
                }
            }
            else if (baseModel != null && model.tiers != null)
            {
                for (int path = 0; path < Math.Min(3, model.tiers.Count); path++)
                {
                    for (int tier = 1; tier <= model.tiers[path]; tier++)
                    {
                        total += baseModel.GetUpgrade(path, tier)?.cost ?? 0f;
                    }
                }
            }

            return total;
        }

        static internal float GetShopCostForKind(RandomRollKind kind, GameModel gameModel, Il2CppAssets.Scripts.Simulation.SMath.Vector3 position, int owner)
        {
            if (kind == RandomRollKind.None)
            {
                return 0f;
            }

            BaseMonkey matchedMonkey = null;
            foreach (var monkey in ModContent.GetInstances<BaseMonkey>())
            {
                if (ParseRollKind(monkey.Id) == kind)
                {
                    matchedMonkey = monkey;
                    break;
                }
            }

            if (matchedMonkey != null && InGame.instance != null && gameModel != null)
            {
                var shopModel = gameModel.GetTowerModel(matchedMonkey.Id);
                var tm = InGameExt.GetTowerManager(InGame.instance);
                var ti = InGameExt.GetTowerInventory(InGame.instance);
                if (shopModel != null && tm != null && ti != null)
                {
                    return tm.GetTowerCost(shopModel, position, ti, owner);
                }

                if (shopModel != null)
                {
                    return shopModel.cost;
                }
            }

            int index = GetCostIndex(kind);
            float baseCost = MathF.Round(GetRandomMonkeyCost(index) * (float)BloonsMod.Main.PriceMultiplier);
            return gameModel != null
                ? CostHelper.CostForDifficulty((int)baseCost, gameModel)
                : baseCost;
        }

        static internal float GetRerollCost(RandomTowerEntry entry, GameModel gameModel, Il2CppAssets.Scripts.Simulation.SMath.Vector3 position, int owner)
        {
            if (entry == null)
            {
                return 0f;
            }

            if (entry.PaidCost > 0f)
            {
                return entry.PaidCost;
            }

            return GetShopCostForKind(entry.Kind, gameModel, position, owner);
        }

        static internal string GetDisplayTowerTitle(Tower tower, GameModel gameModel, int heroLevel, int paragonDegree)
        {
            var model = tower?.towerModel;
            if (model == null)
            {
                return "Random Tower";
            }

            string baseName = ResolveDisplayName(model, gameModel);

            if (model.IsHero())
            {
                int actualLevel = tower.GetTowerBehavior<Hero>()?.GetHeroLevel() ?? Math.Max(1, heroLevel);
                return $"{baseName} (Lv {actualLevel})";
            }

            if (model.isParagon)
            {
                int actualDegree = tower.GetTowerBehavior<ParagonTower>()?.GetCurrentDegree() ?? Math.Max(1, paragonDegree);
                return $"{baseName} (Deg {actualDegree})";
            }

            if (model.tiers != null && model.tiers.Count >= 3)
            {
                return $"{baseName} ({model.tiers[0]}-{model.tiers[1]}-{model.tiers[2]})";
            }

            return baseName;
        }

        static private string ResolveDisplayName(TowerModel model, GameModel gameModel)
        {
            var loc = LocalizationManager.Instance;
            if (model.isParagon && gameModel != null)
            {
                var pu = gameModel.GetParagonUpgrade(model.baseId) ?? gameModel.GetParagonUpgradeForTowerId(model.baseId);
                if (pu != null)
                {
                    if (loc != null && loc.ContainsKey(pu.name))
                    {
                        return loc.GetText(pu.name);
                    }
                    if (!string.IsNullOrEmpty(pu.localizedNameOverride))
                    {
                        return pu.localizedNameOverride;
                    }
                }
            }

            string id = !string.IsNullOrEmpty(model.baseId) ? model.baseId : model.name;
            if (loc != null && !string.IsNullOrEmpty(id) && loc.ContainsKey(id))
            {
                return loc.GetText(id);
            }

            return Regex.Replace(id ?? "Monkey", "([a-z])([A-Z])", "$1 $2");
        }

        static internal void FinalizeShopSpawnedTower(Tower tower, RollContext ctx)
        {
            if (tower?.towerModel == null || ctx == null)
            {
                return;
            }

            var gameModel = InGame.instance != null ? InGameExt.GetGameModel(InGame.instance) : null;
            float heroNormalCost = 0f;

            if (tower.towerModel.IsHero())
            {
                heroNormalCost = FinalizeHeroAndCalculateNormalCost(tower, gameModel, ctx.TargetHeroLevel);
            }
            else if (tower.towerModel.isParagon)
            {
                FinalizeParagonDegree(tower, gameModel, ctx.TargetParagonDegree, showDegreeText: true);
            }

            float paidCost = tower.worth;
            if (paidCost <= 0f && ctx.OriginalShopModel != null && InGame.instance != null)
            {
                var tm = InGameExt.GetTowerManager(InGame.instance);
                var ti = InGameExt.GetTowerInventory(InGame.instance);
                if (tm != null && ti != null)
                {
                    paidCost = tm.GetTowerCost(ctx.OriginalShopModel, tower.Position.ToVector3(), ti, tower.owner >= 0 ? tower.owner : 0);
                }

                if (paidCost <= 0f)
                {
                    paidCost = ctx.OriginalShopModel.cost;
                }
            }

            float normalValue = CalculateNormalTowerCost(gameModel, tower.towerModel, heroNormalCost);

            RandomTowerTracker.Mark(tower, new RandomTowerEntry
            {
                Kind = ctx.Kind,
                PaidCost = paidCost,
                HasRerolled = false,
                HeroLevel = ctx.TargetHeroLevel,
                ParagonDegree = ctx.TargetParagonDegree,
                NormalValue = normalValue,
                HideUpgrades = BloonsMod.Main.HideUpgrades
            });

            string title = GetDisplayTowerTitle(tower, gameModel, ctx.TargetHeroLevel, ctx.TargetParagonDegree);
            RollPopupOverlay.ShowRollBubble(tower, title, normalValue, paidCost, compact: false);
        }

        static internal void RerollSelectedTower(Tower selectedTower, TowerSelectionMenu menu)
        {
            if (selectedTower == null || InGame.instance == null)
            {
                return;
            }

            if (!RandomTowerTracker.TryGetEntry(selectedTower, out var entry) || entry.HasRerolled || entry.Kind == RandomRollKind.None)
            {
                return;
            }

            var gameModel = InGameExt.GetGameModel(InGame.instance);
            float rerollCost = GetRerollCost(entry, gameModel, selectedTower.Position.ToVector3(), selectedTower.owner);
            double cash = InGameExt.GetCash(InGame.instance);
            if (cash + 0.01 < rerollCost)
            {
                return;
            }

            if (ReplaceRandomTower(selectedTower, entry, isPaidReroll: true, rerollCost, out var newTower, out var normalVal, out var title))
            {
                RollPopupOverlay.ShowRollBubble(newTower, title, normalVal, rerollCost, compact: false);

                var newTts = newTower.GetTowerToSim();
                if (menu != null && newTts != null)
                {
                    menu.SelectTower(newTts);
                }
            }
        }

        static internal void ShuffleAllRandomTowers(int displayRound)
        {
            var inGame = InGame.instance;
            if (inGame == null)
            {
                return;
            }

            var snapshot = RandomTowerTracker.GetSnapshot();
            if (snapshot.Count == 0)
            {
                return;
            }

            var tm = InGameExt.GetTowerManager(inGame);
            if (tm == null)
            {
                return;
            }

            var targets = new List<(Tower Tower, RandomTowerEntry Entry)>();
            foreach (var entry in snapshot)
            {
                if (entry.Kind == RandomRollKind.None)
                {
                    continue;
                }

                var tower = tm.GetTowerById(ObjectId.FromData((uint)entry.TowerId));
                if (tower != null && !tower.IsDestroyed)
                {
                    targets.Add((tower, entry));
                }
            }

            if (targets.Count == 0)
            {
                return;
            }

            bool compact = targets.Count > 3;
            int shuffledCount = 0;
            float totalNormalValue = 0f;
            float totalPaidCost = 0f;

            foreach (var pair in targets)
            {
                try
                {
                    if (ReplaceRandomTower(pair.Tower, pair.Entry, isPaidReroll: false, 0f, out var newTower, out var normalVal, out var title))
                    {
                        shuffledCount++;
                        totalNormalValue += normalVal;
                        totalPaidCost += pair.Entry.PaidCost;

                        if (targets.Count <= 6)
                        {
                            RollPopupOverlay.ShowRollBubble(newTower, title, normalVal, pair.Entry.PaidCost, compact: compact);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"Auto-shuffle skipped tower {pair.Tower?.towerModel?.name}: {ex.Message}");
                }
            }

            if (shuffledCount > 0)
            {
                RollPopupOverlay.ShowShuffleBanner(shuffledCount, displayRound, totalNormalValue, totalPaidCost);
            }
        }

        static private bool ReplaceRandomTower(
            Tower oldTower,
            RandomTowerEntry oldEntry,
            bool isPaidReroll,
            float paidRerollCost,
            out Tower newTower,
            out float normalValue,
            out string title)
        {
            newTower = null;
            normalValue = 0f;
            title = string.Empty;

            var inGame = InGame.instance;
            var gameModel = inGame != null ? InGameExt.GetGameModel(inGame) : null;
            var tm = inGame != null ? InGameExt.GetTowerManager(inGame) : null;
            if (inGame == null || gameModel == null || tm == null || oldTower == null)
            {
                return false;
            }

            string exclude = oldTower.towerModel != null
                ? (oldTower.towerModel.IsHero() || oldTower.towerModel.isParagon ? oldTower.towerModel.baseId : oldTower.towerModel.name)
                : null;

            var spec = RollSpecForKind(oldEntry.Kind, gameModel, exclude);
            if (spec?.Model == null)
            {
                return false;
            }

            var pos = oldTower.Position.ToVector3();
            int owner = oldTower.owner;
            var area = oldTower.areaPlacedOn;
            float rotation = oldTower.Rotation;
            float oldWorth = oldTower.worth;
            var fallbackModel = oldTower.towerModel;

            if (isPaidReroll && paidRerollCost > 0f)
            {
                InGameExt.AddCash(inGame, -paidRerollCost);
            }

            tm.DestroyTower(oldTower, owner);

            newTower = tm.CreateTower(spec.Model, pos, owner, area, ObjectId.Invalid, null, false, false, rotation, isPaidReroll, -1, -1);
            if (newTower == null && fallbackModel != null)
            {
                // Restore original tower and refund reroll cash if spawning the replacement failed
                if (isPaidReroll && paidRerollCost > 0f)
                {
                    InGameExt.AddCash(inGame, paidRerollCost);
                }
                tm.CreateTower(fallbackModel, pos, owner, area, ObjectId.Invalid, null, false, false, rotation, false, -1, -1);
                return false;
            }

            if (newTower == null)
            {
                return false;
            }

            newTower.worth = oldWorth + (isPaidReroll ? paidRerollCost : 0f);

            float heroNormalCost = 0f;
            if (newTower.towerModel.IsHero())
            {
                heroNormalCost = FinalizeHeroAndCalculateNormalCost(newTower, gameModel, spec.TargetHeroLevel);
            }
            else if (newTower.towerModel.isParagon)
            {
                FinalizeParagonDegree(newTower, gameModel, spec.TargetParagonDegree, showDegreeText: true);
            }

            normalValue = CalculateNormalTowerCost(gameModel, newTower.towerModel, heroNormalCost);
            title = GetDisplayTowerTitle(newTower, gameModel, spec.TargetHeroLevel, spec.TargetParagonDegree);

            var newEntry = new RandomTowerEntry
            {
                Kind = oldEntry.Kind,
                PaidCost = oldEntry.PaidCost,
                HasRerolled = oldEntry.HasRerolled || isPaidReroll,
                HeroLevel = spec.TargetHeroLevel,
                ParagonDegree = spec.TargetParagonDegree,
                NormalValue = normalValue,
                HideUpgrades = BloonsMod.Main.HideUpgrades
            };
            RandomTowerTracker.Mark(newTower, newEntry);
            return true;
        }

        static private int GetCostIndex(RandomRollKind kind)
        {
            switch (kind)
            {
                case RandomRollKind.Tier0: return 0;
                case RandomRollKind.Tier1: return 1;
                case RandomRollKind.Tier2: return 2;
                case RandomRollKind.Tier3: return 3;
                case RandomRollKind.Tier4: return 4;
                case RandomRollKind.Tier5: return 5;
                case RandomRollKind.TierAnyLite: return Options.randomLiteIndex;
                case RandomRollKind.TierAny: return Options.randomIndex;
                case RandomRollKind.Hero: return Options.heroIndex;
                case RandomRollKind.Paragon: return Options.paragonIndex;
                case RandomRollKind.SubTower: return Options.subTowerIndex;
                default: return 0;
            }
        }

        static internal void SetConverter()
        {
            int index = 0;

            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < Options.DefaultProbabilityRandomTier[i]; j++)
                {
                    Converter[index++] = i;
                }
            }
        }

        static internal void SetConverterLite()
        {
            int index = 0;

            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < Options.DefaultProbabilityRandomTierLite[i]; j++)
                {
                    ConverterLite[index++] = i;
                }
            }
        }

        static internal void SetGeneratorSeed()
        {
            RandomGenerator = new Random(BloonsMod.Main.Seed);
        }

        static internal void SetGeneratorRandom()
        {
            RandomGenerator = new Random();
        }

        static internal void RefreshPoolsAndCosts()
        {
            EnsureInitialized(forceRebuild: true);
            PopulateAvailablePools();
            ApplyPriceMultiplierToAll(BloonsMod.Main.PriceMultiplier);
        }

        static internal void ApplyPriceMultiplierToAll(double multiplier)
        {
            ApplyPriceMultiplier(Game.instance?.model, multiplier, isInGame: false);
            if (InGame.instance != null)
            {
                ApplyPriceMultiplier(InGameExt.GetGameModel(InGame.instance), multiplier, isInGame: true);
            }
        }

        static internal void PopulateAvailablePools()
        {
            EnsureInitialized();

            UnlockedMonkeys.Clear();
            UnlockedMonkeys.AddRange(AllMonkeys);

            UnlockedHeroes.Clear();
            UnlockedHeroes.AddRange(AllHeroes);

            UnlockedParagons.Clear();
            UnlockedParagons.AddRange(AllParagons);

            UnlockedSubTowers.Clear();
            UnlockedSubTowers.AddRange(AllSubTowers);
        }

        static internal void EnsureInitialized(bool forceRebuild = false)
        {
            if ((initialized && !forceRebuild) || Game.instance?.model == null)
            {
                return;
            }

            initialized = true;
            bool includeModded = BloonsMod.Main.IncludeModdedTowers;

            AllMonkeys.Clear();
            AllHeroes.Clear();
            AllParagons.Clear();
            AllSubTowers.Clear();

            List<float> monkeyCosts = new List<float> { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

            foreach (var tower in Game.instance.model.towers)
            {
                if (tower == null || tower.name.StartsWith(BloonsMod.Main.ModIdPrefix) || tower.baseId.StartsWith(BloonsMod.Main.ModIdPrefix))
                {
                    continue;
                }

                if (tower.IsBaseTower)
                {
                    if (tower.IsStandardTower() && (includeModded || tower.IsStandardVanillaTower()))
                    {
                        AllMonkeys.Add(tower.name);
                        monkeyCosts[0] += tower.cost;

                        for (int i = 1; i <= 5; ++i)
                        {
                            monkeyCosts[i] += tower.GetUpgrade(0, i)?.cost ?? 0f;
                            monkeyCosts[i] += tower.GetUpgrade(1, i)?.cost ?? 0f;
                            monkeyCosts[i] += tower.GetUpgrade(2, i)?.cost ?? 0f;
                        }
                    }

                    if (tower.IsHero() && !tower.IsSubEntity && tower.name != "Sheriff" && (includeModded || tower.IsStandardVanillaTower()))
                    {
                        AllHeroes.Add(tower.name);
                        monkeyCosts[Options.heroIndex] += tower.cost;
                    }

                    if (Game.instance.model.GetParagonTower(tower.baseId) != null && (includeModded || tower.IsStandardVanillaTower()))
                    {
                        AllParagons.Add(tower.name);
                        var paragonUpgrade = Game.instance.model.GetParagonUpgrade(tower.baseId)
                                             ?? Game.instance.model.GetParagonUpgrade(tower.name);
                        monkeyCosts[Options.paragonIndex] += paragonUpgrade?.cost ?? 0f;
                    }
                }

                if (tower.isSubTower && tower.isBakable && (includeModded || tower.IsStandardVanillaTower()))
                {
                    AllSubTowers.Add(tower.name);
                    monkeyCosts[Options.subTowerIndex] += tower.cost;
                }
            }

            randomMonkeyCosts = new List<float> { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

            if (AllMonkeys.Count > 0)
            {
                float numberOfMonkeys = AllMonkeys.Count;
                float numberOfTiers = AllMonkeys.Count * 3f;

                randomMonkeyCosts[0] = monkeyCosts[0] / numberOfMonkeys;
                randomMonkeyCosts[1] = randomMonkeyCosts[0] + (monkeyCosts[1] / numberOfTiers);
                randomMonkeyCosts[2] = randomMonkeyCosts[1] + (monkeyCosts[2] / numberOfTiers);
                randomMonkeyCosts[3] = randomMonkeyCosts[2] + (monkeyCosts[3] / numberOfTiers);
                randomMonkeyCosts[4] = randomMonkeyCosts[3] + (monkeyCosts[4] / numberOfTiers);
                randomMonkeyCosts[5] = randomMonkeyCosts[4] + (monkeyCosts[5] / numberOfTiers);
            }
            else
            {
                MelonLogger.Warning("No standard monkeys found while calculating RandomMonkeys costs.");
            }

            if (AllHeroes.Count > 0)
            {
                randomMonkeyCosts[Options.heroIndex] = (monkeyCosts[Options.heroIndex] / AllHeroes.Count) * 4f;
            }

            if (AllSubTowers.Count > 0)
            {
                randomMonkeyCosts[Options.subTowerIndex] = monkeyCosts[Options.subTowerIndex] / AllSubTowers.Count;
            }

            if (AllParagons.Count > 0)
            {
                randomMonkeyCosts[Options.paragonIndex] = monkeyCosts[Options.paragonIndex] / AllParagons.Count;
            }

            randomMonkeyCosts[Options.randomLiteIndex] = CalculateRandomPrice(Options.DefaultProbabilityRandomTierLite);
            randomMonkeyCosts[Options.randomIndex] = CalculateRandomPrice(Options.DefaultProbabilityRandomTier);
        }

        static internal int GetRandomMonkeyCost(int tier)
        {
            EnsureInitialized();

            if (randomMonkeyCosts == null || tier < 0 || tier >= randomMonkeyCosts.Count)
            {
                return 0;
            }

            return (int)randomMonkeyCosts[tier];
        }

        static internal void ApplyPriceMultiplier(GameModel gameModel, double multiplier, bool isInGame = false)
        {
            if (gameModel == null)
            {
                return;
            }

            EnsureInitialized();

            foreach (var monkey in ModContent.GetInstances<BaseMonkey>())
            {
                var towerModel = gameModel.GetTowerModel(monkey.Id);
                if (towerModel != null)
                {
                    float baseScaled = MathF.Round(GetRandomMonkeyCost(monkey.Index) * (float)multiplier);
                    towerModel.cost = isInGame
                        ? CostHelper.CostForDifficulty((int)baseScaled, gameModel)
                        : baseScaled;
                }
            }
        }

        static private float CalculateRandomPrice(List<int> probabilities)
        {
            float priceSum = 0;

            for (int i = 0; i < probabilities.Count; i++)
            {
                priceSum += randomMonkeyCosts[i] * probabilities[i];
            }

            return priceSum / 100f;
        }
    }
}
