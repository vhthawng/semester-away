using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Non-blocking inner monologue strip at the bottom of the screen.
    /// Never changes the input context, so the player keeps walking while reading.
    /// </summary>
    public sealed class InternalMonologueUI : MonoBehaviour
    {
        const float FadeInSeconds = 0.2f;
        const float FadeOutSeconds = 0.3f;

        Canvas canvas;
        CanvasGroup group;
        TextMeshProUGUI bodyText;
        [SerializeField] TMP_FontAsset font;

        float duration;
        float elapsed;
        bool visible;

        public bool IsVisible => visible;
        public string CurrentLine => bodyText != null ? bodyText.text : "";

        public void Initialize(TMP_FontAsset sceneFont)
        {
            font = sceneFont;
        }

        public void Show(string line, float seconds = 3.6f)
        {
            EnsureVisual();
            if (bodyText != null) bodyText.text = line ?? "";
            duration = Mathf.Max(1f, seconds);
            elapsed = 0f;
            visible = true;
            if (canvas != null) canvas.gameObject.SetActive(true);
            if (group != null) group.alpha = 0f;
        }

        public void Hide()
        {
            visible = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!visible) return;

            elapsed += Time.unscaledDeltaTime;
            float alpha;
            if (elapsed < FadeInSeconds)
                alpha = elapsed / FadeInSeconds;
            else if (elapsed < duration - FadeOutSeconds)
                alpha = 1f;
            else
                alpha = Mathf.Clamp01(1f - (elapsed - (duration - FadeOutSeconds)) / FadeOutSeconds);

            if (group != null) group.alpha = alpha;
            if (elapsed >= duration)
                Hide();
        }

        void OnDisable()
        {
            visible = false;
        }

        void EnsureVisual()
        {
            if (canvas != null) return;

            var canvasGo = new GameObject("StoryMonologueCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            group = canvasGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var panel = new GameObject("MonologuePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var panelRt = panel.GetComponent<RectTransform>();
            panelRt.SetParent(canvasGo.transform, false);
            panelRt.anchorMin = new Vector2(0.5f, 0f);
            panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 132f);
            panelRt.sizeDelta = new Vector2(980f, 86f);

            var panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(0.10f, 0.07f, 0.05f, 0.78f);
            panelImage.raycastTarget = false;

            bodyText = UiFactory.CreateText("MonologueText", panel.transform, "", ResolveFont(), 21f,
                new Color(1f, 0.97f, 0.90f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(bodyText.rectTransform, 28f, 8f, 28f, 8f);

            canvasGo.SetActive(false);
        }

        TMP_FontAsset ResolveFont()
        {
            if (font != null) return font;
            font = TMP_Settings.defaultFontAsset;
            return font;
        }
    }
}
