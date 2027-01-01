using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Reusable builder for simple translucent thin-wood modals (ThinWoodPanel) with
    /// clean left-aligned structured info rows, highlighted [Key] hints, and readable results.
    /// Keeps the game scene subtly visible behind the panel while eliminating dense centered walls of text.
    /// </summary>
    public static class UiModalKit
    {
        public sealed class StandardModalView
        {
            public GameObject overlayRoot;
            public RectTransform cardRect;
            public RectTransform headerBar;
            public TextMeshProUGUI titleText;
            public Button closeButton;
            public RectTransform bodyRoot;
            public RectTransform footerRoot;
        }

        static readonly Regex KeyTokenRegex = new Regex(@"\[([^\[\]\n]{1,18})\]", RegexOptions.Compiled);

        public static StandardModalView CreateStandardModal(
            Transform parent,
            string overlayName,
            string title,
            Vector2 cardSize,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyBold,
            bool withDimBackdrop = true,
            Action onClose = null)
        {
            var dim = UiFactory.CreatePanel(overlayName, parent,
                withDimBackdrop ? UiDesignTokens.ModalBackdrop : new Color(0f, 0f, 0f, 0f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            var cardImg = UiFactory.CreatePanel("ModalCard", dim.transform, Color.white, UiDesignTokens.ThinWoodPanel, true, 1.5f);
            var cardRt = cardImg.rectTransform;
            cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = cardSize;

            // Clean transparent header row inside the translucent wood frame + subtle gold divider
            var hRt = UiFactory.CreateRect("HeaderStrip", cardRt);
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -14f);
            hRt.sizeDelta = new Vector2(-48f, UiDesignTokens.HeaderHeight);

            var titleTxt = UiFactory.CreateText("Title", hRt, title ?? "", displayBold,
                UiDesignTokens.TitleFontSize, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(titleTxt.rectTransform, 4f, 4f, onClose != null ? 46f : 4f, 6f);
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 14f;
            titleTxt.fontSizeMax = 21f;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            titleTxt.overflowMode = TextOverflowModes.Ellipsis;

            var divider = UiFactory.CreatePanel("HeaderDivider", hRt, UiDesignTokens.SubtleDivider, null, false);
            divider.rectTransform.anchorMin = new Vector2(0f, 0f);
            divider.rectTransform.anchorMax = new Vector2(1f, 0f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0f);
            divider.rectTransform.anchoredPosition = Vector2.zero;
            divider.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            Button closeBtn = null;
            if (onClose != null)
            {
                closeBtn = UiFactory.CreateCozyButton("BtnClose", hRt, "X", bodyBold ?? displayBold,
                    UiDesignTokens.ThinWoodPanel, UiTheme.TextLight, out _, 15f, 3.4f, true);
                var cRt = closeBtn.GetComponent<RectTransform>();
                cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(1f, 0.5f);
                cRt.anchoredPosition = new Vector2(0f, 2f);
                cRt.sizeDelta = new Vector2(34f, 34f);
                closeBtn.onClick.AddListener(() => onClose());
            }

            // Padded Left-Aligned Content Body
            var bodyRt = UiFactory.CreateRect("Body", cardRt);
            UiFactory.StretchFill(bodyRt, UiDesignTokens.ModalPaddingH, UiDesignTokens.FooterHeight + 16f,
                UiDesignTokens.ModalPaddingH, UiDesignTokens.HeaderHeight + 24f);
            var bodyVlg = bodyRt.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyVlg.spacing = UiDesignTokens.RowSpacing;
            bodyVlg.childAlignment = TextAnchor.UpperLeft;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = true;
            bodyVlg.childForceExpandWidth = true;
            bodyVlg.childForceExpandHeight = false;

            // Fixed Bottom Action Footer
            var footerRt = UiFactory.CreateRect("Footer", cardRt);
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.anchoredPosition = new Vector2(0f, 16f);
            footerRt.sizeDelta = new Vector2(-48f, UiDesignTokens.FooterHeight);
            var footerHlg = footerRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 14f;
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = false;

            return new StandardModalView
            {
                overlayRoot = dim.gameObject,
                cardRect = cardRt,
                headerBar = hRt,
                titleText = titleTxt,
                closeButton = closeBtn,
                bodyRoot = bodyRt,
                footerRoot = footerRt
            };
        }

        public static void ClearChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(root.GetChild(i).gameObject);
        }

        public static GameObject AddInfoRow(
            Transform bodyRoot,
            string tagLabel,
            string bodyText,
            TMP_FontAsset bodyBold,
            TMP_FontAsset bodyFont,
            bool highlightCard = false)
        {
            // Cozy Wood Minimal (Hướng A): no flat web <div> card per row; separate rows with a hairline divider
            if (bodyRoot != null && bodyRoot.childCount > 0)
            {
                var div = UiFactory.CreatePanel("RowDivider", bodyRoot, new Color(0.96f, 0.78f, 0.40f, 0.22f), null, false);
                var divLe = div.gameObject.AddComponent<LayoutElement>();
                divLe.minHeight = 1f;
                divLe.preferredHeight = 1f;
            }

            var rowRt = UiFactory.CreateRect("InfoRow", bodyRoot);
            var hlg = rowRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(2, 4, 6, 6);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var le = rowRt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 36f;

            if (!string.IsNullOrEmpty(tagLabel))
            {
                // Mini 9-slice ThinWoodPanel badge matching the outer frame (never a flat solid web box!)
                Color badgeTint = highlightCard ? UiDesignTokens.PrimaryButtonTint : Color.white;
                var pillImg = UiFactory.CreatePanel("TagBadge", rowRt, badgeTint, UiDesignTokens.ThinWoodPanel, false, 4.4f);
                var pillLe = pillImg.gameObject.AddComponent<LayoutElement>();
                pillLe.preferredWidth = 108f;
                pillLe.minWidth = 96f;
                pillLe.preferredHeight = 28f;

                var tagTxt = UiFactory.CreateText("TagTxt", pillImg.transform, tagLabel, bodyBold ?? bodyFont,
                    11.5f, highlightCard ? UiTheme.BannerGold : UiDesignTokens.TagLabelInk,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(tagTxt.rectTransform, 6f, 2f, 6f, 2f);
                tagTxt.textWrappingMode = TextWrappingModes.NoWrap;
                tagTxt.enableAutoSizing = true;
                tagTxt.fontSizeMin = 9.5f;
                tagTxt.fontSizeMax = 11.5f;
            }

            var txt = UiFactory.CreateText("RowText", rowRt, HighlightKeyTokens(bodyText), bodyFont,
                UiDesignTokens.BodyFontSize, highlightCard ? new Color(1f, 0.96f, 0.84f, 1f) : UiTheme.TextLight,
                TextAlignmentOptions.MidlineLeft);
            txt.lineSpacing = 4f;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 11.5f;
            txt.fontSizeMax = UiDesignTokens.BodyFontSize;
            var txtLe = txt.gameObject.AddComponent<LayoutElement>();
            txtLe.flexibleWidth = 1f;

            return rowRt.gameObject;
        }

        public static void PopulateIntroLines(Transform bodyRoot, string rawBody, TMP_FontAsset bodyBold, TMP_FontAsset bodyFont)
        {
            ClearChildren(bodyRoot);
            if (bodyRoot == null || string.IsNullOrWhiteSpace(rawBody)) return;

            string[] rawLines = rawBody.Replace("\r\n", "\n").Split('\n');
            var cleanLines = new List<string>(6);
            for (int i = 0; i < rawLines.Length; i++)
            {
                string trimmed = rawLines[i].Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;
                if (trimmed.StartsWith("•")) trimmed = trimmed.Substring(1).Trim();
                else if (trimmed.StartsWith("- ")) trimmed = trimmed.Substring(2).Trim();
                cleanLines.Add(trimmed);
            }

            for (int i = 0; i < cleanLines.Count; i++)
            {
                string line = cleanLines[i];
                string tag = InferLineTag(line, i, cleanLines.Count);
                AddInfoRow(bodyRoot, tag, line, bodyBold, bodyFont, highlightCard: i == cleanLines.Count - 1 && tag == "MỤC TIÊU");
            }
        }

        static string InferLineTag(string line, int index, int total)
        {
            string lower = line.ToLowerInvariant();
            if (lower.Contains("phím") || lower.Contains("[") || lower.Contains("kéo") || lower.Contains("click")
                || lower.Contains("chạm") || lower.Contains("giữ") || lower.Contains("nhấn"))
                return "ĐIỀU KHIỂN";
            if (lower.Contains("xu") || lower.Contains("thưởng") || lower.Contains("tinh thần")
                || lower.Contains("thể lực") || lower.Contains("kiến thức") || lower.Contains("rank")
                || lower.Contains("mở khóa") || lower.Contains("hoàn thành") || lower.Contains("≥")
                || lower.Contains("đạt"))
                return "MỤC TIÊU";
            if (index == 0) return "NHIỆM VỤ";
            if (index == total - 1) return "MỤC TIÊU";
            return "MẸO CHƠI";
        }

        public static string HighlightKeyTokens(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return KeyTokenRegex.Replace(raw, "<color=#FFD97A><b>[$1]</b></color>");
        }

        /// <summary>
        /// Reusable thin-wood action button (ThinWoodPanel @ ppu 3.2f) with consistent padding,
        /// single-line auto-sizing and zero border overlap.
        /// </summary>
        public static Button CreateActionButton(
            Transform parent,
            string name,
            string label,
            TMP_FontAsset font,
            bool primary,
            UnityEngine.Events.UnityAction onClick,
            float preferredHeight = 40f,
            float preferredWidth = 0f,
            float maxFontSize = 14.5f)
        {
            var btn = UiFactory.CreateCozyButton(name, parent, label, font,
                UiDesignTokens.ThinWoodPanel, UiTheme.TextLight, out var labelTxt, maxFontSize, 3.2f, true);
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (primary && btn.targetGraphic != null)
                btn.targetGraphic.color = UiDesignTokens.PrimaryButtonTint;

            UiFactory.StretchFill(labelTxt.rectTransform, 14f, 6f, 14f, 6f);
            labelTxt.textWrappingMode = TextWrappingModes.NoWrap;
            labelTxt.overflowMode = TextOverflowModes.Ellipsis;
            labelTxt.enableAutoSizing = true;
            labelTxt.fontSizeMin = 11f;
            labelTxt.fontSizeMax = maxFontSize;

            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;
            if (preferredWidth > 0f)
            {
                le.minWidth = preferredWidth;
                le.preferredWidth = preferredWidth;
                le.flexibleWidth = 0f;
            }
            else
            {
                le.flexibleWidth = 1f;
            }

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    if (UnityEngine.EventSystems.EventSystem.current != null)
                        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    onClick();
                });
            }
            return btn;
        }

        /// <summary>Reusable section heading with optional subtle gold hairline divider inside a vertical modal body.</summary>
        public static void CreateSectionHeader(Transform parent, string label, TMP_FontAsset font, bool withTopDivider = true)
        {
            if (withTopDivider)
            {
                var div = UiFactory.CreatePanel("SectionDivider", parent, UiDesignTokens.SubtleDivider, null, false);
                var divLe = div.gameObject.AddComponent<LayoutElement>();
                divLe.minHeight = 1f;
                divLe.preferredHeight = 1f;
            }

            var txt = UiFactory.CreateText("SectionTitle", parent, label, font,
                13.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            var le = txt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 22f;
            le.preferredHeight = 22f;
        }

        /// <summary>
        /// Reusable screen-space RPG speech/thought bubble (warm cream parchment + crisp dark-brown border + downward pointer)
        /// that auto-sizes to Vietnamese TMP text with zero overflow and smoothly tracks a world position while staying clamped on-screen.
        /// </summary>
        public sealed class SpeechBubbleView
        {
            public RectTransform rootRect;
            public RectTransform boxRect;
            public RectTransform tailRect;
            public TextMeshProUGUI bodyText;
            public CanvasGroup canvasGroup;
            public float maxTextWidth = 340f;
            string lastText = "";

            public void SetVisible(bool visible)
            {
                if (rootRect != null && rootRect.gameObject.activeSelf != visible)
                    rootRect.gameObject.SetActive(visible);
            }

            public void SetText(string text)
            {
                if (bodyText == null || boxRect == null) return;
                string safe = text ?? "";
                if (safe == lastText) return;
                lastText = safe;

                if (string.IsNullOrEmpty(safe))
                {
                    SetVisible(false);
                    return;
                }

                SetVisible(true);
                bodyText.text = safe;
                bodyText.ForceMeshUpdate();
                Vector2 pref = bodyText.GetPreferredValues(safe, maxTextWidth, 0f);
                float w = Mathf.Clamp(pref.x + 36f, 120f, maxTextWidth + 36f);
                float h = Mathf.Clamp(pref.y + 24f, 44f, 160f);
                boxRect.sizeDelta = new Vector2(w, h);
                if (canvasGroup != null) canvasGroup.alpha = 0.25f;
            }

            public void FadeStep(float dt)
            {
                if (canvasGroup != null && canvasGroup.alpha < 1f)
                    canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, dt * 4.5f);
            }

            public void TrackWorldPoint(Vector3 worldAnchor, Camera worldCam, RectTransform canvasRect)
            {
                if (rootRect == null || boxRect == null || worldCam == null || canvasRect == null) return;
                Vector3 sp = worldCam.WorldToScreenPoint(worldAnchor);
                if (sp.z < 0f) { SetVisible(false); return; }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out Vector2 localPt);

                float halfW = boxRect.sizeDelta.x * 0.5f;
                float boxH = boxRect.sizeDelta.y;
                Rect cr = canvasRect.rect;

                float clampedX = Mathf.Clamp(localPt.x, cr.xMin + halfW + 24f, cr.xMax - halfW - 24f);
                float clampedY = Mathf.Clamp(localPt.y + 16f, cr.yMin + 28f, cr.yMax - boxH - 86f);
                rootRect.anchoredPosition = new Vector2(clampedX, clampedY);

                if (tailRect != null)
                {
                    float tailOffsetX = Mathf.Clamp(localPt.x - clampedX, -(halfW - 26f), halfW - 26f);
                    tailRect.anchoredPosition = new Vector2(tailOffsetX, 0f);
                }
            }
        }

        public static SpeechBubbleView CreateSpeechBubble(Transform canvasRoot, TMP_FontAsset font, float maxTextWidth = 340f)
        {
            var rootRt = UiFactory.CreateRect("SpeechBubbleRoot", canvasRoot);
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.sizeDelta = Vector2.zero;

            var cg = rootRt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Downward diamond tail pointer (dark border + warm cream fill)
            var tailBorder = UiFactory.CreatePanel("TailBorder", rootRt, new Color(0.24f, 0.15f, 0.09f, 1f), null, false);
            var tailRt = tailBorder.rectTransform;
            tailRt.anchorMin = tailRt.anchorMax = new Vector2(0.5f, 0f);
            tailRt.pivot = new Vector2(0.5f, 0.5f);
            tailRt.sizeDelta = new Vector2(18f, 18f);
            tailRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tailRt.anchoredPosition = new Vector2(0f, 2f);

            var tailFill = UiFactory.CreatePanel("TailFill", tailRt, new Color(0.99f, 0.96f, 0.89f, 1f), null, false);
            UiFactory.StretchFill(tailFill.rectTransform, 3f, 3f, 3f, 3f);

            // Outer dark-brown pixel border box
            var outer = UiFactory.CreatePanel("BubbleBorder", rootRt, new Color(0.24f, 0.15f, 0.09f, 1f), null, false);
            var boxRt = outer.rectTransform;
            boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0f);
            boxRt.pivot = new Vector2(0.5f, 0f);
            boxRt.anchoredPosition = new Vector2(0f, 4f);
            boxRt.sizeDelta = new Vector2(260f, 54f);

            // Inner warm cream parchment surface
            var fill = UiFactory.CreatePanel("BubbleFill", boxRt, new Color(0.99f, 0.96f, 0.89f, 0.98f), null, false);
            UiFactory.StretchFill(fill.rectTransform, 3f, 3f, 3f, 3f);

            // Mask tail seam nicely where tail meets bottom border
            var seamMask = UiFactory.CreatePanel("TailSeamMask", fill.transform, new Color(0.99f, 0.96f, 0.89f, 1f), null, false);
            seamMask.rectTransform.anchorMin = new Vector2(0.15f, 0f);
            seamMask.rectTransform.anchorMax = new Vector2(0.85f, 0f);
            seamMask.rectTransform.pivot = new Vector2(0.5f, 0f);
            seamMask.rectTransform.sizeDelta = new Vector2(0f, 6f);
            seamMask.rectTransform.anchoredPosition = Vector2.zero;

            var txt = UiFactory.CreateText("BubbleText", fill.transform, "", font,
                16f, new Color(0.19f, 0.11f, 0.06f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.lineSpacing = 3f;
            UiFactory.StretchFill(txt.rectTransform, 14f, 8f, 14f, 8f);

            rootRt.gameObject.SetActive(false);

            return new SpeechBubbleView
            {
                rootRect = rootRt,
                boxRect = boxRt,
                tailRect = tailRt,
                bodyText = txt,
                canvasGroup = cg,
                maxTextWidth = maxTextWidth
            };
        }

        /// <summary>
        /// Reusable minimalist thin-wood Cutscene HUD (top-left title+clock+progress pill, top-right skip button,
        /// optional bottom subtitle bar) — zero heavy letterbox bars, consistent ThinWoodPanel border weights.
        /// </summary>
        public static void CreateCutsceneHud(
            Transform canvasRoot,
            string title,
            TMP_FontAsset font,
            out TextMeshProUGUI clockText,
            out Image progressFill,
            out Button skipButton,
            out TextMeshProUGUI subtitleText,
            out CanvasGroup subtitleGroup,
            Action onSkip,
            bool withSubtitleBar = true)
        {
            // Top-Left Header Pill (ThinWoodPanel @ ppu 3.0f)
            var headerPanel = UiFactory.CreatePanel("CutsceneHeaderPill", canvasRoot, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.0f);
            var hRt = headerPanel.rectTransform;
            hRt.anchorMin = hRt.anchorMax = hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(20f, -16f);
            hRt.sizeDelta = new Vector2(470f, 56f);

            var titleTxt = UiFactory.CreateText("Title", hRt, title ?? "", font,
                14.5f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.66f, 0.92f);
            titleTxt.rectTransform.offsetMin = new Vector2(18f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(0f, -4f);
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            titleTxt.overflowMode = TextOverflowModes.Ellipsis;

            clockText = UiFactory.CreateText("Clock", hRt, "", font,
                14f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            clockText.rectTransform.anchorMin = new Vector2(0.66f, 0.36f);
            clockText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            clockText.rectTransform.offsetMin = Vector2.zero;
            clockText.rectTransform.offsetMax = new Vector2(-18f, -4f);
            clockText.textWrappingMode = TextWrappingModes.NoWrap;

            var track = UiFactory.CreatePanel("ProgressTrack", hRt, new Color(0.06f, 0.04f, 0.02f, 0.70f), null, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(18f, 12f);
            track.rectTransform.offsetMax = new Vector2(-18f, 17f);

            progressFill = UiFactory.CreatePanel("ProgressFill", track.transform, UiDesignTokens.PrimaryButtonTint, null, false);
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.offsetMin = Vector2.zero;
            progressFill.rectTransform.offsetMax = Vector2.zero;

            // Top-Right Skip Button (ThinWoodPanel @ ppu 3.2f)
            skipButton = CreateActionButton(canvasRoot, "CutsceneSkipBtn", "Bỏ qua  [Space / ESC]", font,
                primary: false, onClick: () => onSkip?.Invoke(), preferredHeight: 44f, preferredWidth: 214f, maxFontSize: 14f);
            var sRt = skipButton.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(1f, 1f);
            sRt.anchoredPosition = new Vector2(-20f, -20f);
            sRt.sizeDelta = new Vector2(214f, 44f);

            subtitleText = null;
            subtitleGroup = null;
            if (withSubtitleBar)
            {
                var subPanel = UiFactory.CreatePanel("CutsceneSubtitleBar", canvasRoot, Color.white, UiDesignTokens.ThinWoodPanel, false, 2.2f);
                var subRt = subPanel.rectTransform;
                subRt.anchorMin = subRt.anchorMax = subRt.pivot = new Vector2(0.5f, 0f);
                subRt.anchoredPosition = new Vector2(0f, 22f);
                subRt.sizeDelta = new Vector2(960f, 72f);

                subtitleGroup = subPanel.gameObject.AddComponent<CanvasGroup>();
                subtitleGroup.alpha = 1f;

                subtitleText = UiFactory.CreateText("SubtitleTxt", subRt, "", font,
                    18f, UiTheme.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
                subtitleText.lineSpacing = 4f;
                UiFactory.StretchFill(subtitleText.rectTransform, 28f, 10f, 28f, 10f);
            }
        }
    }
}
