using BTD_Mod_Helper;
using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.ModOptions;
using BTD_Mod_Helper.Extensions;
using HarmonyLib;
using Il2CppAssets.Scripts.Models;
using Il2CppAssets.Scripts.Models.Profile;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.TowerSets;
using Il2CppAssets.Scripts.Simulation;
using Il2CppAssets.Scripts.Simulation.Input;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Unity.Bridge;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppAssets.Scripts.Unity.UI_New.InGame.TowerSelectionMenu;
using MelonLoader;
using RandomMonkeys.DefaultOptions;
using RandomMonkeys.Events;
using RandomMonkeys.MonkeysRandomGenerator;
using RandomMonkeys.Towers;
using RandomMonkeys.UI;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RandomMonkeys.BloonsMod
{
    class Main : BloonsTD6Mod
    {
        private bool FirstLoaded = true;

        internal static string ModIdPrefix { get; private set; } = "BTD6RandomMonkeys-";
        internal static int LastAutoShuffledRound = -1;
        internal static readonly Dictionary<IntPtr, RollContext> PendingShopRolls = new Dictionary<IntPtr, RollContext>();

        private static readonly ModSettingCategory GameplayCategory = new ModSettingCategory("Gameplay")
        {
            order = 0
        };

        private static readonly ModSettingCategory HeroAndParagonCategory = new ModSettingCategory("Hero & Paragon")
        {
            order = 1
        };

        private static readonly ModSettingCategory ShopCategory = new ModSettingCategory("Shop")
        {
            order = 2
        };

        private static readonly ModSettingCategory SeedCategory = new ModSettingCategory("Seed")
        {
            order = 3
        };

        private static readonly ModSettingCategory HotkeysCategory = new ModSettingCategory("Hotkeys")
        {
            order = 4
        };

        internal static readonly ModSettingFloat PriceMultiplier = new ModSettingFloat(1)
        {
            category = GameplayCategory,
            displayName = "Price Multiplier",
            description = "Multiplies the shop cost of all Random Monkeys.",
            min = 0.1,
            max = 5,
            stepSize = 0.05f,
            slider = true,
            onSave = ModSettingEvents.PriceMultiplierSaved,
        };

        internal static readonly ModSettingBool BlockUpgrades = new ModSettingBool(true)
        {
            category = GameplayCategory,
            displayName = "Block Upgrades",
            description = "Shows the rolled upgrades on placed Random Monkeys, but prevents upgrading them further.",
        };

        internal static readonly ModSettingBool HideUpgrades = new ModSettingBool(false)
        {
            category = GameplayCategory,
            displayName = "Hide Upgrades",
            description = "Completely hides the upgrade panel on placed Random Monkeys.",
        };

        internal static readonly ModSettingBool ShowRollPopup = new ModSettingBool(true)
        {
            category = GameplayCategory,
            displayName = "Show Roll Value Popup",
            description = "Shows a floating bubble above rolled monkeys comparing normal upgrade value vs. price paid (profit in green, loss in red).",
        };

        internal static readonly ModSettingBool AutoRerollEnabled = new ModSettingBool(false)
        {
            category = GameplayCategory,
            displayName = "Auto-Shuffle Every X Rounds",
            description = "Automatically re-rolls all placed Random Monkeys every X completed rounds.",
        };

        internal static readonly ModSettingInt AutoRerollRounds = new ModSettingInt(10)
        {
            category = GameplayCategory,
            displayName = "Auto-Shuffle Interval (Rounds)",
            description = "Number of rounds between automatic Random Monkey shuffles (default: 10).",
            min = 1,
            max = 100,
            slider = true,
        };

        internal static readonly ModSettingEnum<HeroLevelRollMode> HeroLevelMode = new ModSettingEnum<HeroLevelRollMode>(HeroLevelRollMode.RoundScaled)
        {
            category = HeroAndParagonCategory,
            displayName = "Hero Level Mode",
            description = "RoundScaled = +1 level every 5 rounds (max at 96-100), Random = Min-Max, Fixed = Level 1.",
        };

        internal static readonly ModSettingInt HeroMinLevel = new ModSettingInt(1)
        {
            category = HeroAndParagonCategory,
            displayName = "Hero Min Level",
            description = "Minimum rolled level for Random Heroes (1-20).",
            min = 1,
            max = 20,
            slider = true,
        };

        internal static readonly ModSettingInt HeroMaxLevel = new ModSettingInt(20)
        {
            category = HeroAndParagonCategory,
            displayName = "Hero Max Level",
            description = "Maximum rolled level for Random Heroes (1-20).",
            min = 1,
            max = 20,
            slider = true,
        };

        internal static readonly ModSettingEnum<ParagonDegreeRollMode> ParagonDegreeMode = new ModSettingEnum<ParagonDegreeRollMode>(ParagonDegreeRollMode.Weighted)
        {
            category = HeroAndParagonCategory,
            displayName = "Paragon Degree Mode",
            description = "Weighted = lower/mid degrees common and high degrees rare, Random = uniform Min-Max, RoundScaled = scales with round, Fixed = Degree 1.",
        };

        internal static readonly ModSettingInt ParagonMinDegree = new ModSettingInt(1)
        {
            category = HeroAndParagonCategory,
            displayName = "Paragon Min Degree",
            description = "Minimum rolled degree for Random Paragons (1-100).",
            min = 1,
            max = 100,
            slider = true,
        };

        internal static readonly ModSettingInt ParagonMaxDegree = new ModSettingInt(100)
        {
            category = HeroAndParagonCategory,
            displayName = "Paragon Max Degree",
            description = "Maximum rolled degree for Random Paragons (1-100).",
            min = 1,
            max = 100,
            slider = true,
        };

        internal static readonly ModSettingBool OnlyRandomMonkeysInShop = new ModSettingBool(false)
        {
            category = ShopCategory,
            displayName = "Only Random Monkeys In Shop",
            description = "Hides vanilla towers from the shop, leaving only Random Monkeys.",
        };

        internal static readonly ModSettingBool OnlyRandomMonkeysInShop_AddBananaFarmToShop = new ModSettingBool(false)
        {
            category = ShopCategory,
            displayName = "Keep Banana Farm In Shop",
            description = "When 'Only Random Monkeys In Shop' is enabled, keeps Banana Farm available.",
        };

        internal static readonly ModSettingBool AddRandomHeroToShop = new ModSettingBool(true)
        {
            category = ShopCategory,
            displayName = "Add Random Hero To Shop",
            description = "Shows the Random Hero tower in the shop.",
        };

        internal static readonly ModSettingBool IncludeModdedTowers = new ModSettingBool(false)
        {
            category = ShopCategory,
            displayName = "Include Modded Towers",
            description = "Includes custom towers, heroes, and paragons from other installed mods in the random pools and cost calculations.",
            onSave = ModSettingEvents.IncludeModdedTowersSaved,
        };

        internal static readonly ModSettingBool RandomSeed = new ModSettingBool(true)
        {
            category = SeedCategory,
            displayName = "Random Seed",
            description = "Uses a non-deterministic random seed instead of the fixed Seed value.",
            onSave = ModSettingEvents.RandomSeedSaved,
        };

        internal static readonly ModSettingInt Seed = new ModSettingInt(0)
        {
            category = SeedCategory,
            displayName = "Seed",
            description = "Fixed seed used when Random Seed is disabled.",
            onSave = ModSettingEvents.SeedSaved,
        };

        internal static readonly ModSettingHotkey RandomTier0 = new ModSettingHotkey(KeyCode.F1) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomTier1 = new ModSettingHotkey(KeyCode.F2) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomTier2 = new ModSettingHotkey(KeyCode.F3) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomTier3 = new ModSettingHotkey(KeyCode.F4) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomTier4 = new ModSettingHotkey(KeyCode.F5) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomTier5 = new ModSettingHotkey(KeyCode.F6) { category = HotkeysCategory };

        internal static readonly ModSettingHotkey RandomHero = new ModSettingHotkey(KeyCode.F7) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomParagon = new ModSettingHotkey(KeyCode.F8) { category = HotkeysCategory };

        internal static readonly ModSettingHotkey RandomAny = new ModSettingHotkey(KeyCode.Z) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RandomAnyLite = new ModSettingHotkey(KeyCode.X) { category = HotkeysCategory };
        internal static readonly ModSettingHotkey RerollHotkey = new ModSettingHotkey(KeyCode.R) { category = HotkeysCategory, displayName = "Reroll Selected Tower" };

        public override void OnInitialize()
        {
            base.OnInitialize();
            ModIdPrefix = IDPrefix;
        }

        public override void OnMainMenu()
        {
            base.OnMainMenu();

            if (FirstLoaded)
            {
                GeneratorMonkeys.SetConverter();
                GeneratorMonkeys.SetConverterLite();
                GeneratorMonkeys.PopulateAvailablePools();

                ModSettingEvents.ApplySeedSetting();
                GeneratorMonkeys.ApplyPriceMultiplierToAll(PriceMultiplier);

                FirstLoaded = false;
            }
        }

        private static void ResetMatchState(bool clearTracker)
        {
            LastAutoShuffledRound = -1;
            PendingShopRolls.Clear();
            if (clearTracker)
            {
                RandomTowerTracker.Clear();
            }
            RollPopupOverlay.Clear();
            RerollSelectionUI.Clear();
        }

        public override void OnMatchStart()
        {
            base.OnMatchStart();
            ResetMatchState(clearTracker: false);

            if (!RandomSeed)
            {
                ModSettingEvents.ApplySeedSetting(log: false);
            }
        }

        public override void OnMatchEnd()
        {
            base.OnMatchEnd();
            ResetMatchState(clearTracker: true);
        }

        public override void OnRestart()
        {
            base.OnRestart();
            ResetMatchState(clearTracker: true);
        }

        public override void OnGameObjectsReset()
        {
            base.OnGameObjectsReset();
            ResetMatchState(clearTracker: true);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            RollPopupOverlay.Update(Time.unscaledDeltaTime);
            RerollSelectionUI.TickUpdate();
        }

        public override void OnTowerDestroyed(Tower tower)
        {
            base.OnTowerDestroyed(tower);
            RandomTowerTracker.Unmark(tower);
        }

        public override void OnTowerSaved(Tower tower, TowerSaveDataModel saveData)
        {
            base.OnTowerSaved(tower, saveData);
            RandomTowerTracker.SaveMetaData(tower, saveData);
        }

        public override void OnTowerLoaded(Tower tower, TowerSaveDataModel saveData)
        {
            base.OnTowerLoaded(tower, saveData);
            RandomTowerTracker.LoadMetaData(tower, saveData);
        }

        public override void OnTowerSelected(Tower tower)
        {
            base.OnTowerSelected(tower);
            RerollSelectionUI.Refresh(null);
        }

        public override void OnTowerDeselected(Tower tower)
        {
            base.OnTowerDeselected(tower);
            RerollSelectionUI.Refresh(null);
        }

        public override void OnTowerInventoryInit(TowerInventory towerInventory, List<TowerDetailsModel> baseTowers)
        {
            base.OnTowerInventoryInit(towerInventory, baseTowers);

            var randomHeroId = ModContent.GetInstance<Towers.RandomHero>()?.Id;
            var newTowerDisplayOrder = new Il2CppSystem.Collections.Generic.List<string>();

            foreach (var towerName in towerInventory.towerDisplayOrder)
            {
                if (towerName.StartsWith(IDPrefix))
                {
                    if (towerName == randomHeroId && !AddRandomHeroToShop)
                    {
                        continue;
                    }

                    newTowerDisplayOrder.Add(towerName);
                }
                else
                {
                    if (!OnlyRandomMonkeysInShop)
                    {
                        newTowerDisplayOrder.Add(towerName);
                    }
                    else if (OnlyRandomMonkeysInShop_AddBananaFarmToShop && towerName == TowerType.BananaFarm)
                    {
                        newTowerDisplayOrder.Add(towerName);
                    }
                }
            }

            towerInventory.towerDisplayOrder = newTowerDisplayOrder;
        }
    }

    public sealed class RollContext
    {
        public TowerModel OriginalShopModel { get; set; }
        public RandomRollKind Kind { get; set; }
        public int TargetHeroLevel { get; set; } = 1;
        public int TargetParagonDegree { get; set; } = 1;
    }

    [HarmonyPatch(typeof(Tower), nameof(Tower.Initialise))]
    public class TowerInitialise_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(Tower __instance, ref Model modelToUse)
        {
            if (__instance == null || modelToUse == null || !modelToUse.name.StartsWith(Main.ModIdPrefix))
            {
                return true;
            }

            var originalModel = modelToUse.TryCast<TowerModel>();
            var kind = GeneratorMonkeys.ParseRollKind(modelToUse.name);
            if (kind == RandomRollKind.None)
            {
                return true;
            }

            var gameModel = InGame.instance != null ? InGameExt.GetGameModel(InGame.instance) : null;
            var spec = GeneratorMonkeys.RollSpecForKind(kind, gameModel);
            if (spec?.Model == null)
            {
                MelonLogger.Warning($"Failed to roll a random tower for '{modelToUse.name}', keeping fallback model.");
                return true;
            }

            modelToUse = spec.Model;
            if (Main.PendingShopRolls.Count > 16)
            {
                Main.PendingShopRolls.Clear();
            }

            Main.PendingShopRolls[__instance.Pointer] = new RollContext
            {
                OriginalShopModel = originalModel,
                Kind = kind,
                TargetHeroLevel = spec.TargetHeroLevel,
                TargetParagonDegree = spec.TargetParagonDegree
            };
            return true;
        }
    }

    [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.CreateTower))]
    internal static class TowerManager_CreateTower_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(Tower __result)
        {
            if (__result == null || !Main.PendingShopRolls.TryGetValue(__result.Pointer, out var ctx))
            {
                return;
            }

            Main.PendingShopRolls.Remove(__result.Pointer);
            GeneratorMonkeys.FinalizeShopSpawnedTower(__result, ctx);
        }
    }

    [HarmonyPatch(typeof(Simulation), nameof(Simulation.RoundEnd))]
    internal static class Simulation_RoundEnd_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(int round)
        {
            if (!Main.AutoRerollEnabled || round < 0 || round == Main.LastAutoShuffledRound)
            {
                return;
            }

            int interval = Math.Clamp((int)Main.AutoRerollRounds, 1, 100);
            int displayRound = round + 1;
            if (displayRound % interval != 0)
            {
                return;
            }

            Main.LastAutoShuffledRound = round;
            GeneratorMonkeys.ShuffleAllRandomTowers(displayRound);
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.Show))]
    internal static class TowerSelectionMenu_Show_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(TowerSelectionMenu __instance)
        {
            RerollSelectionUI.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.SelectTower), new[] { typeof(TowerToSimulation) })]
    internal static class TowerSelectionMenu_SelectTower_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(TowerSelectionMenu __instance)
        {
            RerollSelectionUI.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.UpdateTower))]
    internal static class TowerSelectionMenu_UpdateTower_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(TowerSelectionMenu __instance)
        {
            RerollSelectionUI.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.OnUpdateUpgradeVisuals))]
    internal static class TowerSelectionMenu_OnUpdateUpgradeVisuals_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(TowerSelectionMenu __instance)
        {
            RerollSelectionUI.Refresh(__instance);
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.OnClose))]
    internal static class TowerSelectionMenu_OnClose_Patch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            RerollSelectionUI.Hide();
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.IsUpgradePathClosed))]
    internal static class TowerSelectionMenu_IsUpgradePathClosed_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(TowerSelectionMenu __instance, ref bool __result)
        {
            if (Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(__instance.selectedTower?.tower))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(UpgradeObject), nameof(UpgradeObject.CheckBlockedPath))]
    internal static class UpgradeObject_CheckBlockedPath_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(UpgradeObject __instance, ref int __result)
        {
            var tower = __instance.tts?.tower;
            if (!Main.BlockUpgrades || !RandomTowerTracker.IsUpgradeBlockedRandomTower(tower))
            {
                return;
            }

            var tiers = tower.towerModel?.tiers;
            if (tiers != null && __instance.path >= 0 && __instance.path < tiers.Count)
            {
                __result = Math.Min(__result, tiers[__instance.path]);
            }
        }
    }

    [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.UpgradeTower), new[] { typeof(int), typeof(bool) })]
    internal static class TowerSelectionMenu_UpgradeTower_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(TowerSelectionMenu __instance)
        {
            return !(Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(__instance.selectedTower?.tower));
        }
    }

    [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.CanUpgradeTower))]
    internal static class TowerManager_CanUpgradeTower_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(Tower tower, ref bool __result)
        {
            if (Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(tower))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.CanUpgradeTowerParagon))]
    internal static class TowerManager_CanUpgradeTowerParagon_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(Tower tower, ref bool __result)
        {
            if (Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(tower))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.UpgradeTower))]
    internal static class TowerManager_UpgradeTower_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(Tower tower)
        {
            return !(Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(tower));
        }
    }

    [HarmonyPatch(typeof(Tower), nameof(Tower.CanUpgradeToParagon))]
    internal static class Tower_CanUpgradeToParagon_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(Tower __instance, ref bool __result)
        {
            if (Main.BlockUpgrades && RandomTowerTracker.IsUpgradeBlockedRandomTower(__instance))
            {
                __result = false;
            }
        }
    }
}
