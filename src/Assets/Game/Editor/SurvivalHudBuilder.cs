using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.UI;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Reusable Editor builder that attaches the complete A1/A2 Survival Kit
    /// (DayCycleLightingOverlay, OverthinkingEffectUI, SurvivalHudUI with dual-layer bars,
    /// rolling coin counter, Knowledge/300 tracker, Day/Shift clock, Student Card badge,
    /// floating stat delta popups & severity-coded system toasts) onto any scene Canvas.
    /// </summary>
    public static class SurvivalHudBuilder
    {
        const string IconRoot = "Assets/Game/Art/Survival/Icons/";

        public static void BuildSurvivalOverlayKit(
            Canvas rootCanvas,
            PlayerExplorer player,
            Camera worldCamera,
            out SurvivalHudUI hudUi,
            out DayCycleLightingOverlay lightingOverlay,
            out OverthinkingEffectUI overthinkingUi)
        {
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Survival");

            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? bodyBold;

            var sectionBoxSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            var slotSelectedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileSelectedPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);

            var coinSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-coin.png");
            var stamSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-stamina.png");
            var sanSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-sanity.png");
            var knowSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-knowledge.png");
            var cardSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-student-card.png");
            var morningSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-shift-morning.png");
            var afternoonSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-shift-afternoon.png");
            var nightSp = AssetDatabase.LoadAssetAtPath<Sprite>(IconRoot + "icon-shift-night.png");

            var canvasRt = rootCanvas.GetComponent<RectTransform>();

            // 1. Full-screen Ambient Day/Shift Lighting Overlay (placed at index 0 so it sits BEHIND all HUD panels!)
            var lightPanel = UiFactory.CreatePanel("DayCycleLightingOverlay", rootCanvas.transform, new Color(1f, 0.96f, 0.84f, 0.03f), null, false);
            UiFactory.StretchFill(lightPanel.rectTransform);
            lightPanel.transform.SetAsFirstSibling();
            lightingOverlay = lightPanel.gameObject.AddComponent<DayCycleLightingOverlay>();
            lightingOverlay.Wire(lightPanel);

            // 2. Overthinking Psychological VFX Layer (non-blocking vignette + static noise + shaky thought bubble + recovery hint)
            var ovtRoot = new GameObject("OverthinkingVfxLayer", typeof(RectTransform));
            ovtRoot.transform.SetParent(rootCanvas.transform, false);
            var ovtRt = ovtRoot.GetComponent<RectTransform>();
            UiFactory.StretchFill(ovtRt);
            ovtRoot.transform.SetSiblingIndex(1);

            var vignette = UiFactory.CreatePanel("OverthinkingVignette", ovtRoot.transform, new Color(0.10f, 0.11f, 0.14f, 0f), null, false);
            UiFactory.StretchFill(vignette.rectTransform);

            var noiseGo = new GameObject("OverthinkingStaticNoise", typeof(RectTransform), typeof(RawImage));
            noiseGo.transform.SetParent(ovtRoot.transform, false);
            UiFactory.StretchFill(noiseGo.GetComponent<RectTransform>());
            var noiseImg = noiseGo.GetComponent<RawImage>();
            noiseImg.color = new Color(0.8f, 0.8f, 0.85f, 0f);
            noiseImg.raycastTarget = false;

            var bubblePanel = UiFactory.CreatePanel("ThoughtBubble", ovtRoot.transform, new Color(0.14f, 0.15f, 0.19f, 0.92f), roundedSp, false);
            bubblePanel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            bubblePanel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bubblePanel.rectTransform.pivot = new Vector2(0.5f, 0f);
            bubblePanel.rectTransform.sizeDelta = new Vector2(310f, 54f);
            var bubbleTxt = UiFactory.CreateText("ThoughtText", bubblePanel.transform, "", bodyFont, 13.5f,
                new Color(0.90f, 0.91f, 0.96f, 1f), TextAlignmentOptions.Center, FontStyles.Italic);
            UiFactory.StretchFill(bubbleTxt.rectTransform, 12f, 6f, 12f, 6f);
            bubblePanel.gameObject.SetActive(false);

            var recStrip = UiFactory.CreatePanel("OverthinkingRecoveryHint", ovtRoot.transform, new Color(0.58f, 0.16f, 0.16f, 0.94f), roundedSp, false);
            recStrip.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            recStrip.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            recStrip.rectTransform.pivot = new Vector2(0.5f, 0f);
            recStrip.rectTransform.anchoredPosition = new Vector2(0f, 84f);
            recStrip.rectTransform.sizeDelta = new Vector2(680f, 36f);
            var recTxt = UiFactory.CreateText("HintLabel", recStrip.transform,
                "OVERTHINKING! Khóa học tập & nhiệm vụ — Hãy uống Trà đá vỉa hè, Dọn phòng hoặc Ngủ nghỉ để hồi Tinh thần.",
                bodyBold, 13.5f, UiTheme.InkOnDark, TextAlignmentOptions.Center);
            UiFactory.StretchFill(recTxt.rectTransform, 12f, 4f, 12f, 4f);
            recStrip.gameObject.SetActive(false);

            overthinkingUi = ovtRoot.AddComponent<OverthinkingEffectUI>();
            overthinkingUi.WireReferences(vignette, noiseImg, bubblePanel.rectTransform, bubbleTxt,
                recStrip.gameObject, player, worldCamera, canvasRt);

            // 3. Survival Stats Block (top-left): round avatar + "Tên · Quê", two value bars and a
            //    bottom line Xu · Kiến thức · Thẻ SV (change refactor-hud-phone-jobs, compact layout).
            var statsPanel = UiFactory.CreatePanel("SurvivalStatsPanel", rootCanvas.transform, HudDark, roundedSp, false);
            statsPanel.rectTransform.anchorMin = new Vector2(0f, 1f);
            statsPanel.rectTransform.anchorMax = new Vector2(0f, 1f);
            statsPanel.rectTransform.pivot = new Vector2(0f, 1f);
            statsPanel.rectTransform.anchoredPosition = new Vector2(ExplorationHudLayout.EdgeMargin, -ExplorationHudLayout.EdgeMargin);
            statsPanel.rectTransform.sizeDelta = ExplorationHudLayout.StatsSize;

            BuildAvatar(statsPanel.transform);

            float columnX = 96f;
            float columnWidth = ExplorationHudLayout.StatsSize.x - columnX - 8f;

            // Header row: the student name/hometown text is moved in by ExplorationHudLayout.
            var headerRt = CreateRowRect(statsPanel.transform, "HeaderRow", columnX, -6f, columnWidth, 22f);

            BuildValueBar(statsPanel.transform, "StaminaRow", columnX, -31f, columnWidth, stamSp,
                new Color(0.26f, 0.78f, 0.45f, 1f), bodyBold, roundedSp,
                out var stamFill, out var stamTrail, out var stamTxt, "KIỆT SỨC", out var exhBadge);

            BuildValueBar(statsPanel.transform, "SanityRow", columnX, -51f, columnWidth, sanSp,
                new Color(0.42f, 0.62f, 0.92f, 1f), bodyBold, roundedSp,
                out var sanFill, out var sanTrail, out var sanTxt, "OVERTHINKING", out var ovtBadge);

            // Coins (rolling counter)
            var coinRow = CreateRowRect(statsPanel.transform, "CoinsRow", columnX, -72f, 68f, 18f);
            CreateHudIcon(coinRow, "CoinIcon", coinSp, new Vector2(0f, 0.5f), Vector2.zero, 16f);
            var coinTxt = UiFactory.CreateText("CoinsValue", coinRow, "0 Xu",
                bodyBold, 11.5f, HudGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(coinTxt.rectTransform, 19f, 0f, 0f, 0f);
            coinTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Knowledge (/300 milestone): value with a thin progress line under it
            var knowRow = CreateRowRect(statsPanel.transform, "KnowledgeRow", columnX + 72f, -72f, 68f, 18f);
            CreateHudIcon(knowRow, "Icon", knowSp, new Vector2(0f, 0.5f), Vector2.zero, 16f);
            var knowTxt = UiFactory.CreateText("Value", knowRow, "0 / 300",
                bodyBold, 11f, HudInk, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(knowTxt.rectTransform, 19f, 3f, 0f, 0f);
            knowTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var knowTrack = UiFactory.CreatePanel("Track", knowRow, new Color(0f, 0f, 0f, 0.5f), roundedSp, false);
            UiFactory.StretchFill(knowTrack.rectTransform, 19f, 0f, 4f, 15f);
            var knowFill = CreateFill(knowTrack.transform, "MainFill", roundedSp, new Color(0.28f, 0.56f, 0.84f, 1f), 0f);

            // Student card badge
            var cardPill = UiFactory.CreatePanel("StudentCardBadge", statsPanel.transform, new Color(0.42f, 0.38f, 0.34f, 0.85f), roundedSp, false);
            cardPill.rectTransform.anchorMin = cardPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            cardPill.rectTransform.pivot = new Vector2(1f, 1f);
            cardPill.rectTransform.anchoredPosition = new Vector2(-8f, -72f);
            cardPill.rectTransform.sizeDelta = new Vector2(columnWidth - 144f, 18f);
            CreateHudIcon(cardPill.transform, "CardIcon", cardSp, new Vector2(0f, 0.5f), new Vector2(2f, 0f), 14f);
            var cardTxt = UiFactory.CreateText("CardLabel", cardPill.transform, "Chưa có Thẻ SV",
                bodyBold, 10f, UiTheme.InkOnDark, TextAlignmentOptions.Center);
            UiFactory.StretchFill(cardTxt.rectTransform, 17f, 0f, 2f, 0f);
            cardTxt.textWrappingMode = TextWrappingModes.NoWrap;
            cardTxt.enableAutoSizing = true;
            cardTxt.fontSizeMin = 8f;
            cardTxt.fontSizeMax = 10f;

            // Floating stat delta popups stack just below the stats block.
            var deltaAnchorGo = new GameObject("StatDeltaPopupAnchor", typeof(RectTransform));
            deltaAnchorGo.transform.SetParent(rootCanvas.transform, false);
            var deltaAnchor = deltaAnchorGo.GetComponent<RectTransform>();
            deltaAnchor.anchorMin = new Vector2(0f, 1f);
            deltaAnchor.anchorMax = new Vector2(0f, 1f);
            deltaAnchor.pivot = new Vector2(0f, 1f);
            deltaAnchor.anchoredPosition = new Vector2(ExplorationHudLayout.EdgeMargin + 6f,
                -(ExplorationHudLayout.EdgeMargin + ExplorationHudLayout.StatsSize.y + 8f));
            deltaAnchor.sizeDelta = new Vector2(230f, 120f);

            // 4. Day/Shift Clock (top-center); the Thẻ SV badge now sits in the stats header.
            var clockCard = UiFactory.CreatePanel("DayShiftClockCard", rootCanvas.transform, Color.white, woodBtnNormalSp, false, 1.4f);
            clockCard.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            clockCard.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            clockCard.rectTransform.pivot = new Vector2(0.5f, 1f);
            clockCard.rectTransform.anchoredPosition = new Vector2(0f, -ExplorationHudLayout.EdgeMargin);
            clockCard.rectTransform.sizeDelta = ExplorationHudLayout.ClockSize;

            var shiftImg = CreateHudIcon(clockCard.transform, "ShiftIcon", morningSp, new Vector2(0f, 0.5f), new Vector2(14f, 0f), 36f);
            var clkTxt = UiFactory.CreateText("ClockTime", clockCard.transform, "06:00",
                displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            clkTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            clkTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            clkTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            clkTxt.rectTransform.anchoredPosition = new Vector2(58f, 8f);
            clkTxt.rectTransform.sizeDelta = new Vector2(96f, 24f);

            var dayTxt = UiFactory.CreateText("DayShiftLabel", clockCard.transform, "Ngày 1 · Ca Sáng",
                bodyBold, 13.5f, UiTheme.InkOnWood, TextAlignmentOptions.MidlineLeft);
            dayTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            dayTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dayTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            dayTxt.rectTransform.anchoredPosition = new Vector2(58f, -12f);
            dayTxt.rectTransform.sizeDelta = new Vector2(178f, 20f);

            // 5. Severity-Coded System Toast Banner (Top-Center below clock)
            var toastPanel = UiFactory.CreatePanel("SurvivalSystemToast", rootCanvas.transform, new Color(0.24f, 0.20f, 0.16f, 0.94f), roundedSp, false);
            toastPanel.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.pivot = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchoredPosition = new Vector2(0f, -(ExplorationHudLayout.EdgeMargin + ExplorationHudLayout.ClockSize.y + 8f));
            toastPanel.rectTransform.sizeDelta = new Vector2(540f, 38f);
            var toastTxt = UiFactory.CreateText("ToastLabel", toastPanel.transform, "",
                bodyBold, 14f, UiTheme.InkOnDark, TextAlignmentOptions.Center);
            UiFactory.StretchFill(toastTxt.rectTransform, 16f, 4f, 16f, 4f);
            toastPanel.gameObject.SetActive(false);

            hudUi = rootCanvas.gameObject.AddComponent<SurvivalHudUI>();
            hudUi.WireReferences(
                stamFill, stamTrail, stamTxt, exhBadge,
                sanFill, sanTrail, sanTxt, ovtBadge,
                coinTxt, knowFill, knowTxt,
                shiftImg, morningSp, afternoonSp, nightSp,
                clkTxt, dayTxt, cardPill, cardTxt,
                deltaAnchor, bodyBold, toastPanel.gameObject, toastPanel, toastTxt);
        }

        static readonly Color HudDark = new Color(0.14f, 0.11f, 0.10f, 0.86f);
        static readonly Color HudInk = new Color(0.97f, 0.94f, 0.88f, 1f);
        static readonly Color HudGold = new Color(0.98f, 0.80f, 0.34f, 1f);

        static RectTransform CreateRowRect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rt = UiFactory.CreateRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        static void BuildAvatar(Transform statsPanel)
        {
            var circle = HudIconAssets.Load(HudIconAssets.Circle);
            var ring = UiFactory.CreatePanel("Avatar", statsPanel, HudGold, circle, false);
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ring.rectTransform.pivot = new Vector2(0f, 0.5f);
            ring.rectTransform.anchoredPosition = new Vector2(8f, 0f);
            ring.rectTransform.sizeDelta = new Vector2(80f, 80f);

            const float inner = 72f;
            var face = UiFactory.CreatePanel("Portrait", ring.transform, new Color(0.56f, 0.74f, 0.88f, 1f), circle, false);
            UiFactory.StretchFill(face.rectTransform, 4f, 4f, 4f, 4f);
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            float scale = inner / HudAvatar.CropSize;
            float size = HudAvatar.FrameSize * scale;
            float offsetY = -(HudAvatar.FrameSize * 0.5f - HudAvatar.CropCentreFromTop) * scale;

            Image Layer(string name)
            {
                var rt = UiFactory.CreateRect(name, face.transform);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, offsetY);
                rt.sizeDelta = new Vector2(size, size);
                var img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.enabled = false;
                return img;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            var avatar = ring.gameObject.AddComponent<HudAvatar>();
            avatar.Wire(catalog, Layer("Outfit"), Layer("Hair"), Layer("Eyes"));
        }

        static Image CreateFill(Transform track, string name, Sprite roundedSp, Color color, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(track, false);
            UiFactory.StretchFill(go.GetComponent<RectTransform>(), inset, inset, inset, inset);
            var img = go.GetComponent<Image>();
            img.sprite = roundedSp;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>One bar: icon, dark track with trailing + main fill, value centred on the bar, status pill.</summary>
        static void BuildValueBar(
            Transform parent, string name, float x, float y, float width, Sprite iconSp, Color barColor,
            TMP_FontAsset font, Sprite roundedSp,
            out Image mainFill, out Image trailFill, out TextMeshProUGUI valueTxt,
            string statusPillText, out GameObject statusPillObj)
        {
            var row = CreateRowRect(parent, name, x, y, width, 17f);
            CreateHudIcon(row, "Icon", iconSp, new Vector2(0f, 0.5f), Vector2.zero, 17f);

            var track = UiFactory.CreatePanel("Track", row, new Color(0f, 0f, 0f, 0.55f), roundedSp, false);
            UiFactory.StretchFill(track.rectTransform, 21f, 0f, 0f, 0f);

            trailFill = CreateFill(track.transform, "TrailFill", roundedSp, new Color(0.98f, 0.90f, 0.78f, 0.88f), 2f);
            mainFill = CreateFill(track.transform, "MainFill", roundedSp, barColor, 2f);

            valueTxt = UiFactory.CreateText("Value", row, "100 / 100", font, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(valueTxt.rectTransform, 21f, 0f, 0f, 0f);
            var shadow = valueTxt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1f, -1f);

            var pill = UiFactory.CreatePanel("StatusPill", row, new Color(0.76f, 0.18f, 0.16f, 0.96f), roundedSp, false);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pill.rectTransform.pivot = new Vector2(1f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(-2f, 0f);
            pill.rectTransform.sizeDelta = new Vector2(84f, 14f);
            var pTxt = UiFactory.CreateText("PillLabel", pill.transform, statusPillText, font, 9f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(pTxt.rectTransform, 2f, 0f, 2f, 0f);
            pill.gameObject.SetActive(false);
            statusPillObj = pill.gameObject;
        }

        static Image CreateHudIcon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
