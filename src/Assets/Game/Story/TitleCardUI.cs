using System;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Short 3–4 second chapter milestone card with letterbox bars and a skip control.
    /// Only this overlay and the campus flyover take input away from the player.
    /// </summary>
    public sealed class TitleCardUI : MonoBehaviour
    {
        const float FadeInSeconds = 0.35f;
        const float FadeOutSeconds = 0.4f;

        Canvas canvas;
        CanvasGroup group;
        Image backdrop;
        Image topBar;
        Image bottomBar;
        TextMeshProUGUI titleText;
        TextMeshProUGUI subtitleText;
        TextMeshProUGUI hintText;
        [SerializeField] TMP_FontAsset font;

        float duration = 3.6f;
        float elapsed;
        bool playing;
        bool finishing;
        Action onComplete;

        public bool IsPlaying => playing;

        public void Initialize(TMP_FontAsset sceneFont)
        {
            font = sceneFont;
        }

        public void Show(string title, string subtitle, float seconds, Action completed)
        {
            EnsureVisual();
            onComplete = completed;
            duration = Mathf.Clamp(seconds, 2.6f, 5f);
            elapsed = 0f;
            finishing = false;
            playing = true;

            if (titleText != null) titleText.text = title ?? "";
            if (subtitleText != null) subtitleText.text = subtitle ?? "";
            if (canvas != null) canvas.gameObject.SetActive(true);
            if (group != null) group.alpha = 0f;
            if (backdrop != null) backdrop.color = new Color(0f, 0f, 0f, 1f);
            if (topBar != null) topBar.rectTransform.anchoredPosition = new Vector2(0f, 0f);

            InputContextManager.SetContext(InputContext.Cutscene);
        }

        public void Skip()
        {
            if (!playing) return;
            Finish();
        }

        /// <summary>
        /// Closes the card without firing its completion callback. Used when a stage is
        /// restarted or the scene tears down mid-card.
        /// </summary>
        public void Cancel()
        {
            playing = false;
            finishing = true;
            onComplete = null;
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (InputContextManager.Current == InputContext.Cutscene)
                InputContextManager.ResetToExploration();
        }

        void Update()
        {
            if (!playing) return;

            if (!finishing &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)))
            {
                Finish();
                return;
            }

            elapsed += Time.unscaledDeltaTime;

            float alpha;
            float backdropAlpha;
            if (elapsed < FadeInSeconds)
            {
                float t = elapsed / FadeInSeconds;
                alpha = t;
                backdropAlpha = Mathf.Lerp(1f, 0.62f, t);
            }
            else if (elapsed < duration - FadeOutSeconds)
            {
                alpha = 1f;
                backdropAlpha = 0.62f;
            }
            else
            {
                float t = Mathf.Clamp01((elapsed - (duration - FadeOutSeconds)) / FadeOutSeconds);
                alpha = 1f - t;
                backdropAlpha = Mathf.Lerp(0.62f, 0f, t);
            }

            if (group != null) group.alpha = alpha;
            if (backdrop != null) backdrop.color = new Color(0f, 0f, 0f, backdropAlpha);
            if (hintText != null)
            {
                var c = hintText.color;
                c.a = alpha * 0.75f;
                hintText.color = c;
            }

            if (elapsed >= duration)
                Finish();
        }

        void Finish()
        {
            if (finishing) return;
            finishing = true;
            playing = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (InputContextManager.Current == InputContext.Cutscene)
                InputContextManager.ResetToExploration();

            var callback = onComplete;
            onComplete = null;
            callback?.Invoke();
        }

        void EnsureVisual()
        {
            if (canvas != null) return;

            var canvasGo = new GameObject("StoryTitleCardCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var esGo = new GameObject("StoryEventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            group = canvasGo.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var root = UiFactory.CreateRect("Root", canvasGo.transform);
            UiFactory.StretchFill(root);

            backdrop = CreateImage("Backdrop", root, new Color(0f, 0f, 0f, 1f));
            UiFactory.StretchFill(backdrop.rectTransform);

            var skipButton = backdrop.gameObject.AddComponent<Button>();
            skipButton.transition = Selectable.Transition.None;
            skipButton.onClick.AddListener(Skip);

            topBar = CreateImage("TopBar", root, Color.black);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 150f);

            bottomBar = CreateImage("BottomBar", root, Color.black);
            bottomBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomBar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomBar.rectTransform.sizeDelta = new Vector2(0f, 150f);

            titleText = UiFactory.CreateText("Title", root, "", ResolveFont(), 46f,
                new Color(1f, 0.90f, 0.62f, 1f), TextAlignmentOptions.Center);
            var titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(1f, 0.5f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, 34f);
            titleRt.sizeDelta = new Vector2(-160f, 90f);
            titleText.fontStyle = FontStyles.Bold;

            subtitleText = UiFactory.CreateText("Subtitle", root, "", ResolveFont(), 26f,
                new Color(0.94f, 0.91f, 0.84f, 1f), TextAlignmentOptions.Center);
            var subRt = subtitleText.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.5f);
            subRt.anchorMax = new Vector2(1f, 0.5f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, -34f);
            subRt.sizeDelta = new Vector2(-200f, 50f);

            hintText = UiFactory.CreateText("SkipHint", root, "Space / Click để bỏ qua", ResolveFont(), 17f,
                new Color(0.94f, 0.91f, 0.84f, 0.75f), TextAlignmentOptions.BottomRight);
            var hintRt = hintText.rectTransform;
            hintRt.anchorMin = new Vector2(1f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.anchoredPosition = new Vector2(-36f, 30f);
            hintRt.sizeDelta = new Vector2(360f, 34f);

            canvasGo.SetActive(false);
        }

        TMP_FontAsset ResolveFont()
        {
            if (font != null) return font;
            font = TMP_Settings.defaultFontAsset;
            return font;
        }

        static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
