using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HocKyDauTien.Game.UI
{
    public static class UiFactory
    {
        public static Canvas CreateRootCanvas(string name, out EventSystem eventSystem)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static void StretchFill(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static UnityEngine.UI.Image CreatePanel(string name, Transform parent, Color color, Sprite slicedSprite = null,
            bool raycastTarget = false, float ppuMultiplier = 1f)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            if (slicedSprite != null)
            {
                img.sprite = slicedSprite;
                img.type = slicedSprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                img.pixelsPerUnitMultiplier = ppuMultiplier;
                UiSkin.Apply(img, slicedSprite);
            }
            return img;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font, float fontSize, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, FontStyles style = FontStyles.Normal)
        {
            var rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = UiSkin.TextColor(parent, color);
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public static UnityEngine.UI.Button CreateCozyButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite buttonSprite,
            Color textColor, out TextMeshProUGUI labelComponent, float fontSize = 20f, float ppuMultiplier = 1.6f, bool addTextShadow = true)
        {
            var img = CreatePanel(name, parent, Color.white, buttonSprite, true, ppuMultiplier);
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.04f, 1.02f, 0.96f, 1f);
            colors.pressedColor = new Color(0.88f, 0.84f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = UiTheme.DisabledTint;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            labelComponent = CreateText("Label", img.transform, label, font, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFill(labelComponent.rectTransform, 10f, 4f, 10f, 4f);
            if (addTextShadow)
            {
                var shadow = labelComponent.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                shadow.effectColor = new Color(0.18f, 0.10f, 0.04f, 0.55f);
                shadow.effectDistance = new Vector2(0f, -1.5f);
            }
            return btn;
        }

        public static UnityEngine.UI.Button CreateCozyRoundButton(string name, Transform parent, Sprite roundSprite, float size = 54f)
        {
            var rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = roundSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.03f, 0.96f, 1f);
            colors.pressedColor = new Color(0.86f, 0.80f, 0.72f, 1f);
            colors.fadeDuration = 0.07f;
            btn.colors = colors;
            return btn;
        }

        public static UnityEngine.UI.Button CreateCozySlotCard(string name, Transform parent, Sprite iconSprite, string caption,
            TMP_FontAsset captionFont, Sprite slotSprite, out UnityEngine.UI.Image bgImage, out UnityEngine.UI.Image iconImage,
            out TextMeshProUGUI captionLabel, float iconSize = 54f, float captionSize = 13f)
        {
            bgImage = CreatePanel(name, parent, Color.white, slotSprite, true, 1.85f);
            var btn = bgImage.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImage;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.03f, 1.01f, 0.96f, 1f);
            colors.pressedColor = new Color(0.92f, 0.88f, 0.80f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.07f;
            btn.colors = colors;

            var vlg = bgImage.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 12, 13, 10);
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var iconRt = CreateRect("Icon", bgImage.transform);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            var iconLe = iconRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            iconLe.preferredWidth = iconSize;
            iconLe.preferredHeight = iconSize;
            iconImage = iconRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            iconImage.sprite = iconSprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            captionLabel = CreateText("Caption", bgImage.transform, caption, captionFont, captionSize, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            captionLabel.rectTransform.sizeDelta = new Vector2(0f, 18f);
            captionLabel.overflowMode = TextOverflowModes.Ellipsis;
            captionLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var capLe = captionLabel.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            capLe.preferredHeight = 18f;

            return btn;
        }

        public static TMP_InputField CreateCozyInputField(string name, Transform parent, string placeholderText, TMP_FontAsset font,
            Sprite inputSprite, int charLimit = 24)
        {
            var bg = CreatePanel(name, parent, Color.white, inputSprite, true, 1.15f);

            var viewport = CreateRect("TextArea", bg.transform);
            StretchFill(viewport, 18f, 6f, 18f, 6f);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            var placeholder = CreateText("Placeholder", viewport, placeholderText, font, 17f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
            StretchFill(placeholder.rectTransform);

            var textComp = CreateText("Text", viewport, "", font, 18f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            StretchFill(textComp.rectTransform);

            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            input.textViewport = viewport;
            input.textComponent = textComp;
            input.placeholder = placeholder;
            input.characterLimit = charLimit;
            input.fontAsset = font;
            input.pointSize = 18f;
            input.caretWidth = 2;
            input.caretColor = UiTheme.WoodBrown;
            input.selectionColor = new Color(0.89f, 0.66f, 0.20f, 0.30f);
            return input;
        }
    }
}
