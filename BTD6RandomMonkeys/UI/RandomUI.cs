using BTD_Mod_Helper.Api.Components;
using BTD_Mod_Helper.Api.Enums;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppAssets.Scripts.Unity.UI_New.InGame.TowerSelectionMenu;
using Il2CppTMPro;
using RandomMonkeys.BloonsMod;
using RandomMonkeys.MonkeysRandomGenerator;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RandomMonkeys.UI
{
    static internal class RollPopupOverlay
    {
        private sealed class ActiveBubble
        {
            public Tower Tower;
            public ModHelperPanel Panel;
            public CanvasGroup CanvasGroup;
            public Vector2 SimWorldPos;
            public float Elapsed;
            public float Lifetime;
            public bool IsBanner;
            public float BaseYOffset;
        }

        private static readonly List<ActiveBubble> ActiveBubbles = new List<ActiveBubble>();
        private static ModHelperPanel PopupLayer;
        private static RectTransform PopupLayerRect;
        private static int LoggedPositionWarnings = 0;

        public static void ShowRollBubble(Tower tower, string title, float normalValue, float paidCost, bool compact = false)
        {
            if (!Main.ShowRollPopup || tower == null || InGame.instance == null)
            {
                return;
            }

            if (!EnsureLayer())
            {
                return;
            }

            float roundedNormal = MathF.Round(normalValue);
            float roundedPaid = MathF.Round(paidCost);
            float diff = roundedNormal - roundedPaid;
            bool isProfit = diff >= 0f;

            string diffText = isProfit
                ? $"+${MathF.Abs(diff):N0}"
                : $"-${MathF.Abs(diff):N0}";

            Color diffColor = isProfit
                ? new Color(0.22f, 1.0f, 0.34f, 1f)
                : new Color(1.0f, 0.24f, 0.24f, 1f);

            float width = 1200f;
            float height = 210f;
            float fontSize = compact ? 96f : 122f;

            Vector2 simPos = tower.Position != null
                ? new Vector2(tower.Position.X, tower.Position.Y)
                : Vector2.zero;
            float staggerOffset = (ActiveBubbles.Count % 3) * 60f;

            var panel = CreateSingleLinePanel(width, height, diffText, diffColor, fontSize);
            panel.RectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panel.RectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panel.RectTransform.pivot = new Vector2(0.5f, 0.5f);

            var cg = panel.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;
            cg.alpha = 1f;

            var bubble = new ActiveBubble
            {
                Tower = tower,
                Panel = panel,
                CanvasGroup = cg,
                SimWorldPos = simPos,
                Elapsed = 0f,
                Lifetime = compact ? 2.4f : 3.0f,
                IsBanner = false,
                BaseYOffset = 120f + staggerOffset
            };

            UpdateBubblePosition(bubble);
            ActiveBubbles.Add(bubble);
        }

        public static void ShowShuffleBanner(int towerCount, int displayRound, float totalNormalValue, float totalPaidCost)
        {
            if (!Main.ShowRollPopup || towerCount <= 0 || InGame.instance == null)
            {
                return;
            }

            if (!EnsureLayer())
            {
                return;
            }

            float diff = MathF.Round(totalNormalValue - totalPaidCost);
            bool isProfit = diff >= 0f;
            string diffText = isProfit
                ? $"Shuffle R{displayRound}: +${MathF.Abs(diff):N0}"
                : $"Shuffle R{displayRound}: -${MathF.Abs(diff):N0}";

            Color diffColor = isProfit
                ? new Color(0.22f, 1.0f, 0.34f, 1f)
                : new Color(1.0f, 0.24f, 0.24f, 1f);

            var panel = CreateSingleLinePanel(1100f, 150f, diffText, diffColor, 86f);

            var cg = panel.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;
            cg.alpha = 1f;

            panel.RectTransform.anchorMin = new Vector2(0.5f, 1f);
            panel.RectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.RectTransform.pivot = new Vector2(0.5f, 1f);
            panel.RectTransform.anchoredPosition = new Vector2(0f, -150f);

            ActiveBubbles.Add(new ActiveBubble
            {
                Panel = panel,
                CanvasGroup = cg,
                Elapsed = 0f,
                Lifetime = 3.5f,
                IsBanner = true
            });
        }

        public static void Update(float deltaTime)
        {
            if (ActiveBubbles.Count == 0)
            {
                return;
            }

            float dt = Math.Clamp(deltaTime, 0f, 0.05f);

            for (int i = ActiveBubbles.Count - 1; i >= 0; i--)
            {
                var bubble = ActiveBubbles[i];
                if (bubble.Panel == null || bubble.Panel.gameObject == null)
                {
                    ActiveBubbles.RemoveAt(i);
                    continue;
                }

                bubble.Elapsed += dt;
                if (bubble.Elapsed >= bubble.Lifetime)
                {
                    bubble.Panel.DeleteObject();
                    ActiveBubbles.RemoveAt(i);
                    continue;
                }

                float fadeStart = Math.Max(0.1f, bubble.Lifetime - 0.8f);
                if (bubble.Elapsed > fadeStart && bubble.CanvasGroup != null)
                {
                    bubble.CanvasGroup.alpha = Math.Clamp(1f - (bubble.Elapsed - fadeStart) / 0.8f, 0f, 1f);
                }

                if (!bubble.IsBanner)
                {
                    UpdateBubblePosition(bubble);
                }
            }
        }

        public static void Clear()
        {
            for (int i = ActiveBubbles.Count - 1; i >= 0; i--)
            {
                if (ActiveBubbles[i].Panel != null && ActiveBubbles[i].Panel.gameObject != null)
                {
                    ActiveBubbles[i].Panel.DeleteObject();
                }
            }

            ActiveBubbles.Clear();

            if (PopupLayer != null && PopupLayer.gameObject != null)
            {
                PopupLayer.DeleteObject();
            }

            PopupLayer = null;
            PopupLayerRect = null;
            LoggedPositionWarnings = 0;
        }

        private static Transform ResolvePopupParent(InGame inGame)
        {
            if (inGame == null)
            {
                return null;
            }

            if (inGame.fullScreenRect != null && inGame.fullScreenRect.gameObject.activeInHierarchy)
            {
                return inGame.fullScreenRect.transform;
            }

            if (inGame.uiRect != null && inGame.uiRect.gameObject.activeInHierarchy)
            {
                return inGame.uiRect.transform;
            }

            return InGameExt.GetInGameUI(inGame)?.transform;
        }

        private static bool EnsureLayer()
        {
            var inGame = InGame.instance;
            if (inGame == null)
            {
                return false;
            }

            var targetParent = ResolvePopupParent(inGame);
            if (targetParent == null)
            {
                return false;
            }

            if (PopupLayer != null && PopupLayer.gameObject != null && PopupLayerRect != null)
            {
                if (PopupLayer.gameObject.activeInHierarchy && PopupLayerRect.parent == targetParent)
                {
                    return true;
                }

                PopupLayer.DeleteObject();
                PopupLayer = null;
                PopupLayerRect = null;
            }

            PopupLayer = ModHelperPanel.Create(new Info("RandomMonkeysPopupLayer", InfoPreset.FillParent));
            PopupLayer.SetParent(targetParent);
            PopupLayerRect = PopupLayer.RectTransform;
            PopupLayerRect.anchorMin = Vector2.zero;
            PopupLayerRect.anchorMax = Vector2.one;
            PopupLayerRect.pivot = new Vector2(0.5f, 0.5f);
            PopupLayerRect.offsetMin = Vector2.zero;
            PopupLayerRect.offsetMax = Vector2.zero;
            PopupLayerRect.localScale = Vector3.one;
            PopupLayerRect.SetAsLastSibling();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(PopupLayerRect);

            var cg = PopupLayer.gameObject.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            return true;
        }

        private static ModHelperPanel CreateSingleLinePanel(
            float width,
            float height,
            string textContent,
            Color textColor,
            float fontSize)
        {
            var panel = PopupLayer.AddPanel(
                new Info("RandomRollFloatingText", width, height),
                null,
                RectTransform.Axis.Vertical,
                0f,
                0);

            var txt = panel.AddText(new Info("DiffText", width, height), textContent, fontSize, TextAlignmentOptions.Center);
            txt.EnableAutoSizing(fontSize, fontSize * 0.7f);
            if (txt.Text != null)
            {
                txt.Text.color = textColor;
                txt.Text.raycastTarget = false;
                txt.Text.fontStyle = FontStyles.Bold;
                txt.Text.enableWordWrapping = false;

                var mat = txt.Text.fontMaterial;
                if (mat != null)
                {
                    txt.Text.SetOutlineColor(new Color32(0, 0, 0, 255));
                    txt.Text.SetOutlineThickness(0.36f);
                }
            }

            return panel;
        }

        private static void UpdateBubblePosition(ActiveBubble bubble)
        {
            var inGame = InGame.instance;
            if (inGame == null || PopupLayerRect == null || bubble.Panel == null)
            {
                return;
            }

            if (bubble.Tower != null && !bubble.Tower.IsDestroyed && bubble.Tower.Position != null)
            {
                bubble.SimWorldPos = new Vector2(bubble.Tower.Position.X, bubble.Tower.Position.Y);
            }

            if (inGame.mapRect == null || inGame.fullScreenRect == null)
            {
                LogPositionWarningOnce("UpdateBubblePosition skipped: mapRect or fullScreenRect is null.");
                return;
            }

            // InGame.GetUIFromWorld expects (sim.X, -sim.Y) (matching Unity XZ ground where +Z is top of map)
            // and returns UI canvas world-space coordinates directly inside the InGame UI hierarchy.
            Vector2 uiWorldPos = inGame.GetUIFromWorld(new Vector2(bubble.SimWorldPos.x, -bubble.SimWorldPos.y), false);
            if (float.IsNaN(uiWorldPos.x) || float.IsNaN(uiWorldPos.y) ||
                float.IsInfinity(uiWorldPos.x) || float.IsInfinity(uiWorldPos.y))
            {
                LogPositionWarningOnce($"UpdateBubblePosition skipped: invalid uiWorldPos={uiWorldPos} for sim={bubble.SimWorldPos}");
                return;
            }

            Vector3 worldPt = new Vector3(uiWorldPos.x, uiWorldPos.y, PopupLayerRect.position.z);
            Vector3 localPt = PopupLayerRect.InverseTransformPoint(worldPt);
            if (float.IsNaN(localPt.x) || float.IsNaN(localPt.y) ||
                float.IsInfinity(localPt.x) || float.IsInfinity(localPt.y))
            {
                LogPositionWarningOnce($"UpdateBubblePosition skipped: invalid localPt={localPt} for uiWorldPos={uiWorldPos}");
                return;
            }

            var rect = PopupLayerRect.rect;
            float drift = bubble.Elapsed * 70f;
            Vector2 target = new Vector2(localPt.x, localPt.y + bubble.BaseYOffset + drift);

            if (rect.width > 100f && rect.height > 100f)
            {
                float marginX = Math.Min(rect.width * 0.25f, 160f);
                float marginY = Math.Min(rect.height * 0.25f, 95f);
                target.x = Math.Clamp(target.x, rect.xMin + marginX, rect.xMax - marginX);
                target.y = Math.Clamp(target.y, rect.yMin + marginY, rect.yMax - marginY);
            }

            bubble.Panel.RectTransform.anchoredPosition = target;
        }

        private static void LogPositionWarningOnce(string message)
        {
            if (LoggedPositionWarnings < 5)
            {
                LoggedPositionWarnings++;
                MelonLoader.MelonLogger.Warning($"[RandomMonkeys] {message}");
            }
        }
    }

    static internal class RerollSelectionUI
    {
        private static ModHelperButton RerollButton;
        private static ModHelperImage RerollIcon;
        private static ModHelperText RerollLabel;
        private static TowerSelectionMenu CurrentMenu;
        private static int LastSelectedId = -1;
        private static double LastDisplayedCash = -1;

        public static void EnsureButton(TowerSelectionMenu menu)
        {
            if (menu == null)
            {
                return;
            }

            CurrentMenu = menu;

            if (RerollButton != null && RerollButton.gameObject != null)
            {
                UpdateButtonLayout(menu);
                return;
            }

            Transform container = menu.scalar != null ? menu.scalar.transform : menu.transform;
            if (container == null)
            {
                return;
            }

            // Default dimensions scaled to match BTD6's TowerSelectionMenu reference space (~4K UI units)
            RerollButton = ModHelperButton.Create(
                new Info("RandomMonkeysRerollBtn", 480f, 145f),
                VanillaSprites.GreenBtnLong,
                new Action(OnRerollClicked));

            RerollButton.SetParent(container);

            var le = RerollButton.AddLayoutElement();
            le.ignoreLayout = true;

            var btnRect = RerollButton.RectTransform;
            btnRect.anchorMin = new Vector2(0.5f, 0.5f);
            btnRect.anchorMax = new Vector2(0.5f, 0.5f);
            btnRect.pivot = new Vector2(0.5f, 0.5f);
            btnRect.localScale = Vector3.one;
            btnRect.SetAsLastSibling();

            RerollIcon = RerollButton.AddImage(
                new Info("RerollShuffleIcon", -145f, 0f, 82f, 82f, new Vector2(0.5f, 0.5f)),
                VanillaSprites.ShuffleIcon);
            if (RerollIcon.Image != null)
            {
                RerollIcon.Image.raycastTarget = false;
            }

            RerollLabel = RerollButton.AddText(
                new Info("RerollCostLabel", 42f, 0f, 320f, 125f, new Vector2(0.5f, 0.5f)),
                "Reroll",
                54f,
                TextAlignmentOptions.Center);
            RerollLabel.EnableAutoSizing(56f, 28f);
            if (RerollLabel.Text != null)
            {
                RerollLabel.Text.raycastTarget = false;
                RerollLabel.Text.fontStyle = FontStyles.Bold;
            }

            UpdateButtonLayout(menu);
            RerollButton.SetActive(false);
        }

        private static void UpdateButtonLayout(TowerSelectionMenu menu)
        {
            if (RerollButton == null || menu == null)
            {
                return;
            }

            RectTransform containerRect = menu.scalar != null ? menu.scalar : menu.GetComponent<RectTransform>();
            var btnRect = RerollButton.RectTransform;
            btnRect.SetAsLastSibling();

            float btnW = 480f;
            float btnH = 145f;
            float centerX = 0f;
            float targetY = -580f;

            if (menu.sellButton != null && containerRect != null)
            {
                var sellRect = menu.sellButton.GetComponent<RectTransform>();
                if (sellRect != null)
                {
                    Vector3 sellLossy = sellRect.lossyScale;
                    Vector3 contLossy = containerRect.lossyScale;
                    float sx = Math.Abs(contLossy.x) > 0.0001f ? Math.Abs(sellLossy.x / contLossy.x) : 1f;
                    float sy = Math.Abs(contLossy.y) > 0.0001f ? Math.Abs(sellLossy.y / contLossy.y) : 1f;

                    float sellW = sellRect.rect.width * sx;
                    float sellH = sellRect.rect.height * sy;
                    if (sellW > 50f && sellH > 30f)
                    {
                        btnW = Math.Clamp(sellW * 1.15f, 400f, 640f);
                        btnH = Math.Clamp(sellH * 0.88f, 125f, 195f);
                    }

                    Vector3 sellBottomWorld = sellRect.TransformPoint(new Vector3(sellRect.rect.center.x, sellRect.rect.yMin, 0f));
                    Vector2 sellBottomAnchored = (Vector2)containerRect.InverseTransformPoint(sellBottomWorld) - containerRect.rect.center;
                    if (!float.IsNaN(sellBottomAnchored.y) && sellBottomAnchored.y < -150f)
                    {
                        targetY = sellBottomAnchored.y - (btnH * 0.5f) - 28f;
                    }

                    var barRect = sellRect.parent != null ? sellRect.parent.GetComponent<RectTransform>() : null;
                    if (barRect != null && barRect != containerRect)
                    {
                        float bx = Math.Abs(contLossy.x) > 0.0001f ? Math.Abs(barRect.lossyScale.x / contLossy.x) : 1f;
                        float barW = barRect.rect.width * bx;
                        if (barW > sellW * 1.45f && barW < 1500f)
                        {
                            Vector3 barCenterWorld = barRect.TransformPoint(barRect.rect.center);
                            Vector2 barCenterAnchored = (Vector2)containerRect.InverseTransformPoint(barCenterWorld) - containerRect.rect.center;
                            if (!float.IsNaN(barCenterAnchored.x))
                            {
                                centerX = barCenterAnchored.x;
                            }
                        }
                    }
                }
            }

            btnRect.sizeDelta = new Vector2(btnW, btnH);
            btnRect.anchoredPosition = new Vector2(centerX, targetY);

            if (RerollIcon != null)
            {
                float iconSize = btnH * 0.58f;
                RerollIcon.RectTransform.sizeDelta = new Vector2(iconSize, iconSize);
                RerollIcon.RectTransform.anchoredPosition = new Vector2(-btnW * 0.30f, 0f);
            }

            if (RerollLabel != null)
            {
                RerollLabel.RectTransform.sizeDelta = new Vector2(btnW * 0.66f, btnH * 0.86f);
                RerollLabel.RectTransform.anchoredPosition = new Vector2(btnW * 0.09f, 0f);
            }
        }

        public static void Refresh(TowerSelectionMenu menu)
        {
            if (menu != null)
            {
                CurrentMenu = menu;
            }

            if (CurrentMenu == null)
            {
                return;
            }

            EnsureButton(CurrentMenu);
            if (RerollButton == null || RerollButton.gameObject == null)
            {
                return;
            }

            var selected = CurrentMenu.SelectedTower?.tower;
            bool menuOpen = CurrentMenu.gameObject != null && CurrentMenu.gameObject.activeInHierarchy;
            if (!menuOpen || selected == null || !RandomTowerTracker.CanReroll(selected))
            {
                RerollButton.SetActive(false);
                LastSelectedId = -1;
                return;
            }

            RerollButton.SetActive(true);
            UpdateButtonLayout(CurrentMenu);
            LastSelectedId = selected.Id.Id;
            UpdateVisuals(selected);
        }

        public static void Hide()
        {
            if (RerollButton != null && RerollButton.gameObject != null)
            {
                RerollButton.SetActive(false);
            }
            LastSelectedId = -1;
        }

        public static void TickUpdate()
        {
            if (CurrentMenu == null)
            {
                return;
            }

            var selected = CurrentMenu.SelectedTower?.tower;
            bool menuOpen = CurrentMenu.gameObject != null && CurrentMenu.gameObject.activeInHierarchy;
            bool shouldShow = menuOpen && selected != null && RandomTowerTracker.CanReroll(selected);

            if (RerollButton == null || RerollButton.gameObject == null)
            {
                if (shouldShow)
                {
                    Refresh(CurrentMenu);
                }
                return;
            }

            if (!shouldShow)
            {
                if (RerollButton.gameObject.activeSelf)
                {
                    RerollButton.SetActive(false);
                    LastSelectedId = -1;
                }
                return;
            }

            if (!RerollButton.gameObject.activeSelf)
            {
                RerollButton.SetActive(true);
                UpdateButtonLayout(CurrentMenu);
            }

            double cash = InGame.instance != null ? InGameExt.GetCash(InGame.instance) : 0;
            if (selected.Id.Id != LastSelectedId || Math.Abs(cash - LastDisplayedCash) >= 0.5)
            {
                if (selected.Id.Id != LastSelectedId)
                {
                    UpdateButtonLayout(CurrentMenu);
                }
                LastSelectedId = selected.Id.Id;
                LastDisplayedCash = cash;
                UpdateVisuals(selected);
            }

            if (Main.RerollHotkey.JustPressed())
            {
                OnRerollClicked();
            }
        }

        public static void Clear()
        {
            if (RerollButton != null && RerollButton.gameObject != null)
            {
                RerollButton.DeleteObject();
            }

            RerollButton = null;
            RerollIcon = null;
            RerollLabel = null;
            CurrentMenu = null;
            LastSelectedId = -1;
            LastDisplayedCash = -1;
        }

        private static void UpdateVisuals(Tower selected)
        {
            if (!RandomTowerTracker.TryGetEntry(selected, out var entry))
            {
                return;
            }

            var gameModel = InGame.instance != null ? InGameExt.GetGameModel(InGame.instance) : null;
            float rerollCost = GeneratorMonkeys.GetRerollCost(entry, gameModel, selected.Position.ToVector3(), selected.owner);
            double cash = InGame.instance != null ? InGameExt.GetCash(InGame.instance) : 0;
            bool canAfford = cash + 0.01 >= rerollCost;

            if (RerollLabel != null)
            {
                RerollLabel.SetText($"Reroll ${MathF.Round(rerollCost):N0}");
                if (RerollLabel.Text != null)
                {
                    RerollLabel.Text.color = canAfford ? Color.white : new Color(1f, 0.62f, 0.62f, 1f);
                }
            }

            if (RerollButton.Button != null)
            {
                RerollButton.Button.interactable = canAfford;
            }

            if (RerollButton.Image != null)
            {
                RerollButton.Image.color = canAfford ? Color.white : new Color(0.60f, 0.45f, 0.45f, 0.90f);
            }
        }

        private static void OnRerollClicked()
        {
            if (CurrentMenu == null)
            {
                return;
            }

            var selected = CurrentMenu.SelectedTower?.tower;
            if (selected == null)
            {
                return;
            }

            GeneratorMonkeys.RerollSelectedTower(selected, CurrentMenu);
        }
    }
}
