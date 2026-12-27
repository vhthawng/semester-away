using TMPro;
using HocKyDauTien.Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Khung gỗ mảnh dùng chung cho nhãn tương tác và hộp chọn hành động. Khung tự giãn theo chữ
    /// nên nội dung không tràn ra ngoài.
    /// </summary>
    internal static class CozyFrameBuilder
    {
        static readonly Color PrimaryTint = new Color(1f, 0.84f, 0.48f, 1f);

        static Sprite Thin => AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.ThinPanelPath);
        static Sprite Rounded => AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);

        /// <summary>Phím E và một cụm chữ, đặt giữa cạnh dưới màn hình.</summary>
        public static GameObject Prompt(Transform parent, string name, TMP_FontAsset font, float bottom, out TextMeshProUGUI label)
        {
            var panel = UiFactory.CreatePanel(name, parent, Color.white, Thin, false, 3f);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, bottom);

            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 22, 10, 10);
            row.spacing = 12f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            Fit(panel.gameObject, true);

            var key = UiFactory.CreatePanel("KeyCap", panel.transform, UiTheme.TextLight, Rounded, false, 2f);
            var keySize = key.gameObject.AddComponent<LayoutElement>();
            keySize.preferredWidth = keySize.preferredHeight = 30f;
            var keyText = UiFactory.CreateText("Key", key.transform, "E", font, 18f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(keyText.rectTransform);

            label = UiFactory.CreateText("PromptText", panel.transform, "Trò chuyện", font, 18f, UiTheme.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        /// <summary>
        /// Hộp chọn: tiêu đề, mô tả ngắn và các nút xếp dọc. Trả về vùng "Inner" để thêm nút.
        /// </summary>
        public static Transform Modal(Transform overlay, string cardName, string heading, float width,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, out TextMeshProUGUI info)
        {
            var card = UiFactory.CreatePanel(cardName, overlay, Color.white, Thin, true, 1.5f);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f);
            Stack(card.gameObject, new RectOffset(34, 34, 28, 30), 14f);
            Fit(card.gameObject, false);

            var title = UiFactory.CreateText("Title", card.transform, heading, displayBold, 22f, UiTheme.BannerGold,
                TextAlignmentOptions.Center, FontStyles.Bold);
            title.margin = new Vector4(36f, 0f, 36f, 0f);

            var inner = UiFactory.CreateRect("Inner", card.transform);
            Stack(inner.gameObject, new RectOffset(), 10f);

            info = UiFactory.CreateText("Info", inner, "", bodyFont, 15.5f, UiTheme.TextLight, TextAlignmentOptions.TopLeft);
            info.lineSpacing = 4f;
            return inner;
        }

        public static Button Choice(Transform inner, string name, string text, TMP_FontAsset font, bool primary, out TextMeshProUGUI label)
        {
            var button = UiFactory.CreateCozyButton(name, inner, text, font, Thin, UiTheme.TextLight, out label, 16f, 3f, true);
            if (primary) button.targetGraphic.color = PrimaryTint;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 16f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            return button;
        }

        /// <summary>Nút đóng nhỏ ở góc trên bên phải của hộp.</summary>
        public static Button Close(Transform inner, string name, TMP_FontAsset font)
        {
            var card = inner.parent;
            var button = UiFactory.CreateCozyButton(name, card, "X", font, Thin, UiTheme.TextLight, out _, 16f, 3.6f, true);
            button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-14f, -14f);
            rt.sizeDelta = new Vector2(38f, 38f);
            return button;
        }

        static void Stack(GameObject go, RectOffset padding, float spacing)
        {
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.padding = padding;
            column.spacing = spacing;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandHeight = false;
        }

        static void Fit(GameObject go, bool horizontal)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            if (horizontal) fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }
}
