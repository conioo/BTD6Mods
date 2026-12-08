using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Profile;
using Il2CppAssets.Scripts.Simulation.Towers;
using RandomMonkeys.DefaultOptions;
using RandomMonkeys.MonkeysRandomGenerator;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace RandomMonkeys.BloonsMod
{
    internal sealed class RandomTowerEntry
    {
        public int TowerId { get; set; }
        public RandomRollKind Kind { get; set; } = RandomRollKind.None;
        public float PaidCost { get; set; }
        public bool HasRerolled { get; set; }
        public int ParagonDegree { get; set; }
        public int HeroLevel { get; set; }
        public float NormalValue { get; set; }
        public bool HideUpgrades { get; set; }
    }

    static internal class RandomTowerTracker
    {
        private const string IsRandomMetaKey = "RandomMonkeys_IsRandom";
        private const string HideUpgradesMetaKey = "RandomMonkeys_HideUpgrades";
        private const string RollKindMetaKey = "RandomMonkeys_RollKind";
        private const string PaidCostMetaKey = "RandomMonkeys_PaidCost";
        private const string HasRerolledMetaKey = "RandomMonkeys_HasRerolled";
        private const string ParagonDegreeMetaKey = "RandomMonkeys_ParagonDegree";
        private const string HeroLevelMetaKey = "RandomMonkeys_HeroLevel";
        private const string NormalValueMetaKey = "RandomMonkeys_NormalValue";

        private static readonly Dictionary<int, RandomTowerEntry> TrackedTowers = new Dictionary<int, RandomTowerEntry>();

        public static void Mark(Tower tower, RandomTowerEntry entry)
        {
            if (tower == null || entry == null)
            {
                return;
            }

            entry.TowerId = tower.Id.Id;
            TrackedTowers[entry.TowerId] = entry;
        }

        public static void Unmark(Tower tower)
        {
            if (tower != null)
            {
                TrackedTowers.Remove(tower.Id.Id);
            }
        }

        public static void Clear()
        {
            TrackedTowers.Clear();
        }

        public static bool IsRandomTower(Tower tower)
        {
            return tower != null
                   && !tower.WasCollected
                   && tower.Pointer != IntPtr.Zero
                   && !tower.IsDestroyed
                   && TrackedTowers.ContainsKey(tower.Id.Id);
        }

        public static bool TryGetEntry(Tower tower, out RandomTowerEntry entry)
        {
            if (tower != null)
            {
                return TrackedTowers.TryGetValue(tower.Id.Id, out entry);
            }

            entry = null;
            return false;
        }

        public static List<RandomTowerEntry> GetSnapshot()
        {
            return new List<RandomTowerEntry>(TrackedTowers.Values);
        }

        public static bool CanReroll(Tower tower)
        {
            return TryGetEntry(tower, out var entry)
                   && entry.Kind != RandomRollKind.None
                   && !entry.HasRerolled;
        }

        public static bool IsUpgradeBlockedRandomTower(Tower tower)
        {
            if (!IsRandomTower(tower))
            {
                return false;
            }

            // Heroes level up via XP / Hero UI rather than path upgrades
            return tower.towerModel != null && !tower.towerModel.IsHero();
        }

        public static void SaveMetaData(Tower tower, TowerSaveDataModel saveData)
        {
            if (saveData == null || !TryGetEntry(tower, out var entry))
            {
                return;
            }

            saveData.metaData ??= new Il2CppSystem.Collections.Generic.Dictionary<string, string>();
            saveData.metaData[IsRandomMetaKey] = "1";
            saveData.metaData[RollKindMetaKey] = ((int)entry.Kind).ToString(CultureInfo.InvariantCulture);
            saveData.metaData[PaidCostMetaKey] = entry.PaidCost.ToString("R", CultureInfo.InvariantCulture);
            saveData.metaData[HasRerolledMetaKey] = entry.HasRerolled ? "1" : "0";
            saveData.metaData[ParagonDegreeMetaKey] = entry.ParagonDegree.ToString(CultureInfo.InvariantCulture);
            saveData.metaData[HeroLevelMetaKey] = entry.HeroLevel.ToString(CultureInfo.InvariantCulture);
            saveData.metaData[NormalValueMetaKey] = entry.NormalValue.ToString("R", CultureInfo.InvariantCulture);

            if (entry.HideUpgrades || tower.towerModel?.dontDisplayUpgrades == true)
            {
                saveData.metaData[HideUpgradesMetaKey] = "1";
            }
        }

        public static void LoadMetaData(Tower tower, TowerSaveDataModel saveData)
        {
            if (tower == null || saveData?.metaData == null)
            {
                return;
            }

            if (!saveData.metaData.TryGetValue(IsRandomMetaKey, out var isRandom) || isRandom != "1")
            {
                return;
            }

            var entry = new RandomTowerEntry
            {
                TowerId = tower.Id.Id,
                Kind = RandomRollKind.None,
                HideUpgrades = saveData.metaData.TryGetValue(HideUpgradesMetaKey, out var hideUpgrades) && hideUpgrades == "1"
            };

            if (saveData.metaData.TryGetValue(RollKindMetaKey, out var kindStr) &&
                int.TryParse(kindStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var kindInt) &&
                Enum.IsDefined(typeof(RandomRollKind), kindInt))
            {
                entry.Kind = (RandomRollKind)kindInt;
            }

            if (saveData.metaData.TryGetValue(PaidCostMetaKey, out var paidStr) &&
                float.TryParse(paidStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var paidCost))
            {
                entry.PaidCost = paidCost;
            }

            if (saveData.metaData.TryGetValue(HasRerolledMetaKey, out var rerollStr))
            {
                entry.HasRerolled = rerollStr == "1";
            }

            if (saveData.metaData.TryGetValue(ParagonDegreeMetaKey, out var degStr) &&
                int.TryParse(degStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var deg))
            {
                entry.ParagonDegree = deg;
            }

            if (saveData.metaData.TryGetValue(HeroLevelMetaKey, out var lvlStr) &&
                int.TryParse(lvlStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var lvl))
            {
                entry.HeroLevel = lvl;
            }

            if (saveData.metaData.TryGetValue(NormalValueMetaKey, out var valStr) &&
                float.TryParse(valStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var normVal))
            {
                entry.NormalValue = normVal;
            }

            Mark(tower, entry);

            if (entry.HideUpgrades && tower.towerModel != null && !tower.towerModel.dontDisplayUpgrades)
            {
                var copy = tower.towerModel.Duplicate();
                copy.dontDisplayUpgrades = true;
                tower.SetTowerModel(copy);
            }

            if (entry.ParagonDegree > 1)
            {
                GeneratorMonkeys.RestoreLoadedParagonDegree(tower, entry.ParagonDegree);
            }
        }
    }
}
