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
            recStrip.rectTransform.anchoredPosition = new Vector2(0f, 68f);
            recStrip.rectTransform.sizeDelta = new Vector2(680f, 36f);
            var recTxt = UiFactory.CreateText("HintLabel", recStrip.transform,
                "OVERTHINKING! Khóa học tập & nhiệm vụ — Hãy uống Trà đá vỉa hè, Dọn phòng hoặc Ngủ nghỉ để hồi Tinh thần.",
                bodyBold, 13.5f, UiTheme.InkOnDark, TextAlignmentOptions.Center);
            UiFactory.StretchFill(recTxt.rectTransform, 12f, 4f, 12f, 4f);
            recStrip.gameObject.SetActive(false);

            overthinkingUi = ovtRoot.AddComponent<OverthinkingEffectUI>();
            overthinkingUi.WireReferences(vignette, noiseImg, bubblePanel.rectTransform, bubbleTxt,
                recStrip.gameObject, player, worldCamera, canvasRt);

            // 3. Survival Stats Panel (Top-Left below Student Card)
            var statsPanel = UiFactory.CreatePanel("SurvivalStatsPanel", rootCanvas.transform, Color.white, sectionBoxSp, false, 1.3f);
            statsPanel.rectTransform.anchorMin = new Vector2(0f, 1f);
            statsPanel.rectTransform.anchorMax = new Vector2(0f, 1f);
            statsPanel.rectTransform.pivot = new Vector2(0f, 1f);
            statsPanel.rectTransform.anchoredPosition = new Vector2(20f, -92f);
            statsPanel.rectTransform.sizeDelta = new Vector2(336f, 166f);

            // Row 1: Stamina dual-layer bar + Exhausted pill
            BuildDualBarRow(statsPanel.transform, "StaminaRow", -14f, stamSp, "Thể lực",
                new Color(0.26f, 0.78f, 0.45f, 1f), bodyBold, roundedSp,
                out var stamFill, out var stamTrail, out var stamTxt, "KIỆT SỨC", out var exhBadge);

            // Row 2: Sanity dual-layer bar + Overthinking pill
            BuildDualBarRow(statsPanel.transform, "SanityRow", -54f, sanSp, "Tinh thần",
                new Color(0.42f, 0.62f, 0.92f, 1f), bodyBold, roundedSp,
                out var sanFill, out var sanTrail, out var sanTxt, "OVERTHINKING", out var ovtBadge);

            // Row 3: Knowledge (/300 milestone bar)
            BuildDualBarRow(statsPanel.transform, "KnowledgeRow", -94f, knowSp, "Kiến thức",
                new Color(0.28f, 0.56f, 0.84f, 1f), bodyBold, roundedSp,
                out var knowFill, out _, out var knowTxt, null, out _);

            // Row 4: Coins rolling counter
            var coinRow = new GameObject("CoinsRow", typeof(RectTransform));
            coinRow.transform.SetParent(statsPanel.transform, false);
            var coinRt = coinRow.GetComponent<RectTransform>();
            coinRt.anchorMin = new Vector2(0f, 1f);
            coinRt.anchorMax = new Vector2(1f, 1f);
            coinRt.pivot = new Vector2(0.5f, 1f);
            coinRt.anchoredPosition = new Vector2(0f, -130f);
            coinRt.sizeDelta = new Vector2(-24f, 28f);

            CreateHudIcon(coinRow.transform, "CoinIcon", coinSp, new Vector2(0f, 0.5f), new Vector2(4f, 0f), 26f);
            var coinTxt = UiFactory.CreateText("CoinsValue", coinRow.transform, "0 Xu",
                displayBold, 17f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(coinTxt.rectTransform, 38f, 0f, 8f, 0f);

            // Floating Delta Popup Anchor right beside statsPanel
            var deltaAnchorGo = new GameObject("StatDeltaPopupAnchor", typeof(RectTransform));
            deltaAnchorGo.transform.SetParent(rootCanvas.transform, false);
            var deltaAnchor = deltaAnchorGo.GetComponent<RectTransform>();
            deltaAnchor.anchorMin = new Vector2(0f, 1f);
            deltaAnchor.anchorMax = new Vector2(0f, 1f);
            deltaAnchor.pivot = new Vector2(0f, 1f);
            deltaAnchor.anchoredPosition = new Vector2(364f, -104f);
            deltaAnchor.sizeDelta = new Vector2(230f, 140f);

            // 4. Diegetic Day/Shift Clock & Student Card Widget (Top-Center)
            var clockCard = UiFactory.CreatePanel("DayShiftClockCard", rootCanvas.transform, Color.white, woodBtnNormalSp, false, 1.4f);
            clockCard.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            clockCard.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            clockCard.rectTransform.pivot = new Vector2(0.5f, 1f);
            clockCard.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            clockCard.rectTransform.sizeDelta = new Vector2(410f, 58f);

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

            // Student Card Pill on right side of clock widget
            var cardPill = UiFactory.CreatePanel("StudentCardBadge", clockCard.transform, new Color(0.42f, 0.38f, 0.34f, 0.85f), roundedSp, false);
            cardPill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            cardPill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            cardPill.rectTransform.pivot = new Vector2(1f, 0.5f);
            cardPill.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
            cardPill.rectTransform.sizeDelta = new Vector2(154f, 36f);
            CreateHudIcon(cardPill.transform, "CardIcon", cardSp, new Vector2(0f, 0.5f), new Vector2(6f, 0f), 26f);
            var cardTxt = UiFactory.CreateText("CardLabel", cardPill.transform, "Chưa có Thẻ SV",
                bodyBold, 12.5f, UiTheme.InkOnDark, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(cardTxt.rectTransform, 36f, 2f, 6f, 2f);

            // 5. Severity-Coded System Toast Banner (Top-Center below clock)
            var toastPanel = UiFactory.CreatePanel("SurvivalSystemToast", rootCanvas.transform, new Color(0.24f, 0.20f, 0.16f, 0.94f), roundedSp, false);
            toastPanel.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.pivot = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchoredPosition = new Vector2(0f, -82f);
            toastPanel.rectTransform.sizeDelta = new Vector2(580f, 40f);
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

        static void BuildDualBarRow(
            Transform parent, string name, float yOffset, Sprite iconSp, string label, Color barColor,
            TMP_FontAsset font, Sprite roundedSp,
            out Image mainFill, out Image trailFill, out TextMeshProUGUI valueTxt,
            string statusPillText, out GameObject statusPillObj)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(-24f, 34f);

            CreateHudIcon(row.transform, "Icon", iconSp, new Vector2(0f, 0.5f), new Vector2(4f, 0f), 26f);

            var lbl = UiFactory.CreateText("Label", row.transform, label, font, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
            lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 1f);
            lbl.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            lbl.rectTransform.sizeDelta = new Vector2(90f, 16f);

            valueTxt = UiFactory.CreateText("Value", row.transform, "100 / 100", font, 12.5f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineRight);
            valueTxt.rectTransform.anchorMin = new Vector2(1f, 1f);
            valueTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueTxt.rectTransform.pivot = new Vector2(1f, 1f);
            valueTxt.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
            valueTxt.rectTransform.sizeDelta = new Vector2(94f, 16f);

            // Track background
            var track = UiFactory.CreatePanel("Track", row.transform, new Color(0.24f, 0.18f, 0.14f, 0.90f), roundedSp, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.anchoredPosition = new Vector2(16f, 2f);
            track.rectTransform.sizeDelta = new Vector2(-40f, 14f);

            // Trailing fill (white-red flash)
            var trailGo = new GameObject("TrailFill", typeof(RectTransform), typeof(Image));
            trailGo.transform.SetParent(track.transform, false);
            UiFactory.StretchFill(trailGo.GetComponent<RectTransform>(), 2f, 2f, 2f, 2f);
            trailFill = trailGo.GetComponent<Image>();
            trailFill.sprite = roundedSp;
            trailFill.type = Image.Type.Filled;
            trailFill.fillMethod = Image.FillMethod.Horizontal;
            trailFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            trailFill.color = new Color(0.98f, 0.90f, 0.78f, 0.88f);
            trailFill.raycastTarget = false;

            // Front main fill
            var fillGo = new GameObject("MainFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(track.transform, false);
            UiFactory.StretchFill(fillGo.GetComponent<RectTransform>(), 2f, 2f, 2f, 2f);
            mainFill = fillGo.GetComponent<Image>();
            mainFill.sprite = roundedSp;
            mainFill.type = Image.Type.Filled;
            mainFill.fillMethod = Image.FillMethod.Horizontal;
            mainFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            mainFill.color = barColor;
            mainFill.raycastTarget = false;

            statusPillObj = null;
            if (!string.IsNullOrEmpty(statusPillText))
            {
                var pill = UiFactory.CreatePanel("StatusPill", row.transform, new Color(0.76f, 0.18f, 0.16f, 0.96f), roundedSp, false);
                pill.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                pill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                pill.rectTransform.pivot = new Vector2(0.5f, 1f);
                pill.rectTransform.anchoredPosition = new Vector2(16f, 0f);
                pill.rectTransform.sizeDelta = new Vector2(94f, 16f);
                var pTxt = UiFactory.CreateText("PillLabel", pill.transform, statusPillText, font, 10f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(pTxt.rectTransform, 2f, 0f, 2f, 0f);
                pill.gameObject.SetActive(false);
                statusPillObj = pill.gameObject;
            }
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
