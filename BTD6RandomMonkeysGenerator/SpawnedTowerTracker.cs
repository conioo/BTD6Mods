using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts;
using Il2CppAssets.Scripts.Simulation;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using System;
using System.Collections.Generic;

namespace BTD6RandomMonkeysGenerator
{
    internal sealed class SpawnedTowerRecord
    {
        public uint TowerDataId;
        public uint ParentDataId;
        public float SalvageCash;
        public bool SalvagePaid;
        public int StartSimFrame;
        public int TotalFrames;
        public float TotalSeconds;
        public bool IsParagon;
    }

    internal static class SpawnedTowerTracker
    {
        private static readonly Dictionary<uint, SpawnedTowerRecord> Records = new();
        private static readonly Dictionary<uint, List<uint>> ChildrenByParent = new();

        public static void Clear()
        {
            Records.Clear();
            ChildrenByParent.Clear();
        }

        public static void EnforceCapBeforeSpawn(TowerManager tm, uint parentDataId, int maxCap)
        {
            if (tm == null || maxCap <= 0 || !ChildrenByParent.TryGetValue(parentDataId, out var list) || list.Count == 0)
            {
                return;
            }

            // Prune stale entries first so destroyed towers never eat into the cap
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var existing = tm.GetTowerById(ObjectId.FromData(list[i]));
                if (existing == null || existing.IsDestroyed)
                {
                    Records.Remove(list[i]);
                    list.RemoveAt(i);
                }
            }

            while (list.Count >= maxCap && list.Count > 0)
            {
                uint oldestId = list[0];
                list.RemoveAt(0);
                Records.Remove(oldestId);

                var oldestTower = tm.GetTowerById(ObjectId.FromData(oldestId));
                if (oldestTower != null && !oldestTower.IsDestroyed)
                {
                    tm.DestroyTower(oldestTower, -1);
                }
            }
        }

        public static bool IsSpawnedTower(Tower tower)
        {
            return tower != null && !tower.IsDestroyed && Records.ContainsKey(tower.Id.data);
        }

        public static bool TryGetRecord(uint towerDataId, out SpawnedTowerRecord record)
        {
            return Records.TryGetValue(towerDataId, out record);
        }

        public static int CountActiveParagons(TowerManager tm, uint parentDataId)
        {
            if (parentDataId == 0u || !ChildrenByParent.TryGetValue(parentDataId, out var list) || list.Count == 0)
            {
                return 0;
            }

            int count = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                uint childId = list[i];
                if (!Records.TryGetValue(childId, out var rec))
                {
                    list.RemoveAt(i);
                    continue;
                }

                if (tm != null)
                {
                    var existing = tm.GetTowerById(ObjectId.FromData(childId));
                    if (existing == null || existing.IsDestroyed)
                    {
                        Records.Remove(childId);
                        list.RemoveAt(i);
                        continue;
                    }
                }

                if (rec.IsParagon)
                {
                    count++;
                }
            }

            return count;
        }

        public static void Register(Tower spawnedTower, uint parentDataId, float salvageCash, float totalSeconds = 0f, bool isParagon = false)
        {
            if (spawnedTower == null || spawnedTower.IsDestroyed)
            {
                return;
            }

            var sim = InGame.instance != null ? InGameExt.GetSimulation(InGame.instance) : null;
            var expireModel = spawnedTower.towerModel?.GetBehavior<Il2CppAssets.Scripts.Models.Towers.Behaviors.TowerExpireModel>();
            int startFrame = sim?.time != null ? sim.time.elapsed : spawnedTower.createdAt;
            int totalFrames = expireModel != null && expireModel.lifespanFrames > 0
                ? expireModel.lifespanFrames
                : Math.Max(60, (int)Math.Round(Math.Max(1f, totalSeconds) * 60f));
            float resolvedSeconds = expireModel != null && expireModel.lifespan > 0.01f
                ? expireModel.lifespan
                : Math.Max(1f, totalSeconds);

            uint id = spawnedTower.Id.data;
            Records[id] = new SpawnedTowerRecord
            {
                TowerDataId = id,
                ParentDataId = parentDataId,
                SalvageCash = salvageCash,
                SalvagePaid = false,
                StartSimFrame = startFrame,
                TotalFrames = totalFrames,
                TotalSeconds = resolvedSeconds,
                IsParagon = isParagon
            };

            if (parentDataId == 0u)
            {
                return;
            }

            if (!ChildrenByParent.TryGetValue(parentDataId, out var children))
            {
                children = new List<uint>();
                ChildrenByParent[parentDataId] = children;
            }

            if (!children.Contains(id))
            {
                children.Add(id);
            }
        }

        public static void HandleExpired(Tower expiredTower)
        {
            if (expiredTower == null || InGame.instance == null)
            {
                return;
            }

            uint id = expiredTower.Id.data;
            if (!Records.TryGetValue(id, out var record))
            {
                return;
            }

            Records.Remove(id);
            RemoveChildFromParentList(record.ParentDataId, id);

            if (record.SalvagePaid || record.SalvageCash <= 0f)
            {
                return;
            }

            record.SalvagePaid = true;

            var sim = InGameExt.GetSimulation(InGame.instance);
            var tm = sim?.towerManager;
            var parentTower = tm != null ? tm.GetTowerById(ObjectId.FromData(record.ParentDataId)) : null;
            if (sim == null || parentTower == null || parentTower.IsDestroyed)
            {
                return;
            }

            int cashIndex = ResolveValidCashIndex(sim, parentTower);
            if (cashIndex < 0 && (sim.cashManagers == null || sim.cashManagers.Count == 0))
            {
                return;
            }

            double finalCash = Math.Round(record.SalvageCash * Settings.SalvageCashMultiplier);
            if (finalCash <= 0d)
            {
                return;
            }

            sim.AddCash(finalCash, Simulation.CashType.Normal, cashIndex, Simulation.CashSource.Normal, parentTower, true);
            parentTower.cashEarned += (float)finalCash;
        }

        public static void Unregister(Tower tower)
        {
            if (tower == null)
            {
                return;
            }

            uint id = tower.Id.data;
            if (Records.TryGetValue(id, out var record))
            {
                Records.Remove(id);
                RemoveChildFromParentList(record.ParentDataId, id);
            }

            // If a Generator itself was sold or destroyed, clear its child index list cleanly
            ChildrenByParent.Remove(id);
        }

        private static void RemoveChildFromParentList(uint parentId, uint childId)
        {
            if (ChildrenByParent.TryGetValue(parentId, out var list))
            {
                list.Remove(childId);
                if (list.Count == 0)
                {
                    ChildrenByParent.Remove(parentId);
                }
            }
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
    }
}
