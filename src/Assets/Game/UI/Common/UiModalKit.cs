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
    }
}
