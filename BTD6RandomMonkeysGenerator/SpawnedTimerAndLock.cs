using BTD_Mod_Helper.Api.Components;
using BTD_Mod_Helper.Api.Enums;
using BTD_Mod_Helper.Extensions;
using HarmonyLib;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Simulation.Towers.Behaviors;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppAssets.Scripts.Unity.UI_New.InGame.TowerSelectionMenu;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using System;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BTD6RandomMonkeysGenerator
{
    internal static class SpawnedTimerAndLockUI
    {
        private const string BadgeObjectName = "MonkeysGenerator_SpawnTimerBadge";
        private static readonly Il2CppStructArray<Vector3> Il2CppCorners = new(4);
        private static ModHelperPanel timerBadge;
        private static ModHelperImage timerIcon;
        private static ModHelperText timerText;
        private static Canvas cachedCanvas;
        private static IntPtr boundMenuPointer = IntPtr.Zero;
        private static string lastRenderedText;
        private static bool lastWarningState;

        public static void Reset()
        {
            if (timerBadge != null && !timerBadge.WasCollected)
            {
                UnityEngine.Object.Destroy(timerBadge.gameObject);
            }

            timerBadge = null;
            timerIcon = null;
            timerText = null;
            cachedCanvas = null;
            boundMenuPointer = IntPtr.Zero;
            lastRenderedText = null;
            lastWarningState = false;
        }

        public static void Update()
        {
            var tsm = TowerSelectionMenuExt.get_instance();
            if (tsm == null || tsm.WasCollected || !tsm.showing)
            {
                SetBadgeVisible(false);
                return;
            }

            var tower = tsm.selectedTower?.tower;
            if (tower == null || tower.IsDestroyed || !SpawnedTowerTracker.TryGetRecord(tower.Id.data, out var record))
            {
                SetBadgeVisible(false);
                return;
            }

            EnsureLockVisualsOnSelectionMenu(tsm);
            EnsureBadgeCreated(tsm);

            if (timerBadge == null || timerText == null || timerBadge.WasCollected)
            {
                return;
            }

            PositionBadge(tsm);
            SetBadgeVisible(true);

            ComputeRemaining(tower, record, out float remainingSeconds);
            string formatted = $"{remainingSeconds:0.0}s";

            bool isWarning = remainingSeconds <= 5.0f;
            if (formatted != lastRenderedText)
            {
                lastRenderedText = formatted;
                timerText.SetText(formatted);
            }

            if (isWarning != lastWarningState || timerText.Text != null)
            {
                lastWarningState = isWarning;
                if (timerText.Text != null)
                {
                    timerText.Text.color = isWarning
                        ? new Color(1f, 0.45f, 0.32f, 1f)
                        : new Color(1f, 0.96f, 0.78f, 1f);
                }
            }
        }

        private static void ComputeRemaining(Tower tower, SpawnedTowerRecord record, out float remainingSeconds)
        {
            var expire = tower.GetTowerBehavior<TowerExpire>();
            var expireModel = expire?.towerExpireModel ?? tower.towerModel?.GetBehavior<TowerExpireModel>();

            var sim = InGame.instance?.bridge?.Simulation;
            int currentFrame = sim?.time != null ? sim.time.elapsed : 0;
            int startFrame = record.StartSimFrame > 0 ? record.StartSimFrame : tower.createdAt;
            int totalFrames = expireModel != null && expireModel.lifespanFrames > 0
                ? expireModel.lifespanFrames
                : record.TotalFrames;
            float totalSeconds = expireModel != null && expireModel.lifespan > 0.01f
                ? expireModel.lifespan
                : record.TotalSeconds;

            float fps = totalSeconds > 0.01f && totalFrames > 0 ? totalFrames / totalSeconds : 60f;
            int remainingFrames = Math.Max(0, (startFrame + totalFrames) - currentFrame);

            remainingSeconds = Math.Max(0f, remainingFrames / fps);
        }

        private static void EnsureLockVisualsOnSelectionMenu(TowerSelectionMenu tsm)
        {
            if (tsm.unlockNextHeroLevelBtn != null)
            {
                tsm.unlockNextHeroLevelBtn.interactable = false;
            }

            if (tsm.UnlockNextHeroCost != null && tsm.UnlockNextHeroCost.text != "LOCKED")
            {
                tsm.UnlockNextHeroCost.text = "LOCKED";
            }

            if (tsm.paragonButton != null)
            {
                tsm.paragonButton.interactable = false;
            }
        }

        private static void EnsureBadgeCreated(TowerSelectionMenu tsm)
        {
            if (timerBadge != null && !timerBadge.WasCollected && boundMenuPointer == tsm.Pointer)
            {
                return;
            }

            Reset();

            var parentGo = tsm.scalar != null ? tsm.scalar.gameObject : tsm.gameObject;
            if (parentGo == null)
            {
                return;
            }

            var existing = parentGo.transform.Find(BadgeObjectName);
            if (existing != null)
            {
                UnityEngine.Object.Destroy(existing.gameObject);
            }

            try
            {
                cachedCanvas = tsm.GetComponentInParent<Canvas>();

                timerBadge = parentGo.AddModHelperPanel(
                    new Info(BadgeObjectName, 0f, -450f, 470f, 100f),
                    VanillaSprites.BrownInsertPanelDark,
                    RectTransform.Axis.Horizontal,
                    14,
                    10);

                timerBadge.gameObject.layer = parentGo.layer;

                timerIcon = timerBadge.AddImage(
                    new Info("TimerIcon", 62f, 62f),
                    VanillaSprites.CooldownClockWhite);
                if (timerIcon?.Image != null)
                {
                    timerIcon.Image.preserveAspect = true;
                    timerIcon.Image.raycastTarget = false;
                }

                timerText = timerBadge.AddText(
                    new Info("TimerText", 340f, 80f),
                    "0.0s",
                    56f,
                    TextAlignmentOptions.Center);

                if (timerText?.Text != null)
                {
                    timerText.Text.fontStyle = FontStyles.Bold;
                    timerText.Text.enableAutoSizing = true;
                    timerText.Text.fontSizeMin = 34f;
                    timerText.Text.fontSizeMax = 64f;
                    timerText.Text.raycastTarget = false;
                }

                var badgeImg = timerBadge.GetComponent<Image>();
                if (badgeImg != null)
                {
                    badgeImg.raycastTarget = false;
                }

                timerBadge.transform.SetAsLastSibling();
                boundMenuPointer = tsm.Pointer;
                lastRenderedText = null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[MonkeysGenerator] Failed creating spawn timer badge: {ex.Message}");
                timerBadge = null;
                timerIcon = null;
                timerText = null;
                cachedCanvas = null;
            }
        }

        private static void PositionBadge(TowerSelectionMenu tsm)
        {
            if (timerBadge == null || timerBadge.RectTransform == null)
            {
                return;
            }

            var parentRect = timerBadge.RectTransform.parent as RectTransform;
            if (parentRect == null)
            {
                return;
            }

            if (cachedCanvas == null || cachedCanvas.WasCollected)
            {
                cachedCanvas = tsm.GetComponentInParent<Canvas>();
            }

            Camera uiCam = cachedCanvas != null && cachedCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? cachedCanvas.worldCamera
                : null;

            float badgeWidth = 470f;
            float badgeHeight = 100f;
            Vector3 localPos = new Vector3(0f, -450f, 0f);

            var sellGo = tsm.GetSellButton ?? tsm.sellButton;
            var fallbackPanel = (tsm.towerDetails != null && tsm.towerDetails.activeInHierarchy) ? tsm.towerDetails
                : (tsm.heroDetails != null && tsm.heroDetails.activeInHierarchy) ? tsm.heroDetails
                : (tsm.paragonDetails != null && tsm.paragonDetails.activeInHierarchy) ? tsm.paragonDetails
                : null;

            RectTransform measureBottomRect = null;
            RectTransform measureWidthRect = fallbackPanel != null ? fallbackPanel.GetComponent<RectTransform>() : null;

            if (sellGo != null && sellGo.activeInHierarchy)
            {
                measureBottomRect = sellGo.GetComponent<RectTransform>();
                measureWidthRect ??= (sellGo.transform.parent as RectTransform) ?? measureBottomRect;
            }
            else if (fallbackPanel != null)
            {
                measureBottomRect = fallbackPanel.GetComponent<RectTransform>();
                measureWidthRect = measureBottomRect;
            }

            if (measureBottomRect != null)
            {
                measureBottomRect.GetWorldCorners(Il2CppCorners);
                Vector2 botScreen0 = RectTransformUtility.WorldToScreenPoint(uiCam, Il2CppCorners[0]);
                Vector2 topScreen1 = RectTransformUtility.WorldToScreenPoint(uiCam, Il2CppCorners[1]);

                float refBottomScreenY = Mathf.Min(botScreen0.y, topScreen1.y);
                float refScreenH = Mathf.Max(36f, Mathf.Abs(topScreen1.y - botScreen0.y));
                float badgeScreenH = Mathf.Clamp(refScreenH * 1.15f, 56f, 110f);

                float centerScreenX = (botScreen0.x + RectTransformUtility.WorldToScreenPoint(uiCam, Il2CppCorners[3]).x) * 0.5f;
                if (measureWidthRect != null)
                {
                    measureWidthRect.GetWorldCorners(Il2CppCorners);
                    Vector2 w0 = RectTransformUtility.WorldToScreenPoint(uiCam, Il2CppCorners[0]);
                    Vector2 w3 = RectTransformUtility.WorldToScreenPoint(uiCam, Il2CppCorners[3]);
                    centerScreenX = (w0.x + w3.x) * 0.5f;

                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, w0, uiCam, out Vector2 l0) &&
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, w3, uiCam, out Vector2 l3))
                    {
                        float rowLocalW = Mathf.Abs(l3.x - l0.x);
                        if (rowLocalW > 180f)
                        {
                            badgeWidth = Mathf.Clamp(rowLocalW * 0.90f, 440f, 560f);
                        }
                    }
                }

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, botScreen0, uiCam, out Vector2 lb0) &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, topScreen1, uiCam, out Vector2 lt1))
                {
                    float rowLocalH = Mathf.Abs(lt1.y - lb0.y);
                    if (sellGo != null && sellGo.activeInHierarchy && rowLocalH > 32f)
                    {
                        badgeHeight = Mathf.Clamp(rowLocalH * 1.15f, 94f, 122f);
                    }
                }

                // Tuck cleanly right below the visual Sell bar (+18px higher than before so no large gap)
                float desiredScreenY = refBottomScreenY - (badgeScreenH * 0.5f) + 18f;
                float minScreenY = (badgeScreenH * 0.5f) + 8f;
                float maxScreenY = Math.Max(minScreenY + 10f, Screen.height - (badgeScreenH * 0.5f) - 8f);
                float clampedScreenY = Mathf.Clamp(desiredScreenY, minScreenY, maxScreenY);

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    new Vector2(centerScreenX, clampedScreenY),
                    uiCam,
                    out Vector2 convertedLocal))
                {
                    localPos = new Vector3(convertedLocal.x, convertedLocal.y, 0f);
                }
            }

            timerBadge.RectTransform.sizeDelta = new Vector2(badgeWidth, badgeHeight);
            timerBadge.RectTransform.localPosition = localPos;
            timerBadge.transform.SetAsLastSibling();

            float iconSize = Mathf.Clamp(badgeHeight * 0.64f, 52f, 74f);
            if (timerIcon?.RectTransform != null)
            {
                timerIcon.RectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            }

            if (timerText?.RectTransform != null)
            {
                timerText.RectTransform.sizeDelta = new Vector2(Math.Max(260f, badgeWidth - iconSize - 40f), badgeHeight - 12f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(timerBadge.RectTransform);
        }

        private static void SetBadgeVisible(bool visible)
        {
            if (timerBadge != null && !timerBadge.WasCollected && timerBadge.gameObject.activeSelf != visible)
            {
                timerBadge.gameObject.SetActive(visible);
            }
        }

        // Block upgrading via UpgradeObject / TowerSelectionMenu while keeping installed upgrades visible
        [HarmonyPatch(typeof(UpgradeObject), nameof(UpgradeObject.CheckBlockedPath))]
        internal static class UpgradeObject_CheckBlockedPath_Patch
        {
            [HarmonyPostfix]
            private static void Postfix(UpgradeObject __instance, ref int __result)
            {
                var tower = __instance?.tts?.tower;
                if (tower != null && SpawnedTowerTracker.IsSpawnedTower(tower))
                {
                    __result = Math.Min(__result, __instance.GetTier());
                }
            }
        }

        [HarmonyPatch(typeof(UpgradeObject), nameof(UpgradeObject.ConfirmCanUpgrade))]
        internal static class UpgradeObject_ConfirmCanUpgrade_Patch
        {
            [HarmonyPrefix]
            private static bool Prefix(UpgradeObject __instance, ref bool __result)
            {
                var tower = __instance?.tts?.tower;
                if (tower != null && SpawnedTowerTracker.IsSpawnedTower(tower))
                {
                    __result = false;
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.UpgradeTower), typeof(int), typeof(bool))]
        internal static class TowerSelectionMenu_UpgradeTower_Patch
        {
            [HarmonyPrefix]
            private static bool Prefix(TowerSelectionMenu __instance)
            {
                var tower = __instance?.selectedTower?.tower;
                return tower == null || !SpawnedTowerTracker.IsSpawnedTower(tower);
            }
        }

        [HarmonyPatch(typeof(TowerSelectionMenu), nameof(TowerSelectionMenu.UnlockNextHeroLevel))]
        internal static class TowerSelectionMenu_UnlockNextHeroLevel_Patch
        {
            [HarmonyPrefix]
            private static bool Prefix(TowerSelectionMenu __instance)
            {
                var tower = __instance?.selectedTower?.tower;
                return tower == null || !SpawnedTowerTracker.IsSpawnedTower(tower);
            }
        }

        [HarmonyPatch(typeof(TowerManager), nameof(TowerManager.UpgradeTower))]
        internal static class TowerManager_UpgradeTower_Patch
        {
            [HarmonyPrefix]
            private static bool Prefix(Tower tower)
            {
                return tower == null || !SpawnedTowerTracker.IsSpawnedTower(tower);
            }
        }
    }
}
