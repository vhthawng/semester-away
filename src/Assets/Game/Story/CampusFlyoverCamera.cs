using System;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// First-visit establishing pan over the Đông Hòa campus. The story director feeds a
    /// multi-waypoint path (Tòa Điều Hành → cổng → Vườn Điều/Hồ → các tòa học → Tòa B) and
    /// a wide zoom so every landmark can be seen. Moves the shared main camera and hands
    /// control back to the player when it ends or is skipped by key or on-screen button.
    /// </summary>
    public sealed class CampusFlyoverCamera : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset font;

        Camera targetCamera;
        Vector3[] waypoints;
        float duration;
        float elapsed;
        float startSize;
        float zoomSize;
        Vector3 startPosition;
        int beginFrame;
        bool playing;
        Action onComplete;

        Canvas skipCanvas;
        Button skipButton;

        public bool IsPlaying => playing;
        public float Duration => duration;
        public int WaypointCount => waypoints != null ? waypoints.Length : 0;
        public float ZoomOutSize => zoomSize;

        public void SetFont(TMP_FontAsset fontAsset) => font = fontAsset;

        public void Begin(Camera camera, Vector3[] path, float seconds, float zoomOutSize, Action completed)
        {
            if (camera == null || path == null || path.Length == 0) return;
            targetCamera = camera;
            waypoints = path;
            duration = Mathf.Max(0.5f, seconds);
            zoomSize = Mathf.Max(camera.orthographicSize, zoomOutSize > 0.1f ? zoomOutSize : camera.orthographicSize);
            startSize = camera.orthographicSize;
            startPosition = camera.transform.position;
            onComplete = completed;
            elapsed = 0f;
            beginFrame = Time.frameCount;
            playing = true;
            enabled = true;

            targetCamera.transform.position = new Vector3(path[0].x, path[0].y, startPosition.z);
            targetCamera.orthographicSize = startSize;

            EnsureSkipVisual();
            if (skipCanvas != null) skipCanvas.gameObject.SetActive(true);
        }

        public void Skip()
        {
            if (!playing) return;
            Finish();
        }

        void Update()
        {
            if (!playing || targetCamera == null)
            {
                if (playing) Finish();
                return;
            }

            if (Time.frameCount > beginFrame &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)))
            {
                Finish();
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Vector3 point = EvaluatePath(eased);
            targetCamera.transform.position = new Vector3(point.x, point.y, targetCamera.transform.position.z);

            // Pull out to the wide campus view early and hold it for the whole sweep.
            float zoomT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.16f));
            targetCamera.orthographicSize = Mathf.Lerp(startSize, zoomSize, zoomT);

            if (t >= 1f)
                Finish();
        }

        Vector3 EvaluatePath(float t)
        {
            if (waypoints.Length == 1) return waypoints[0];

            int segments = waypoints.Length - 1;
            float scaled = Mathf.Clamp01(t) * segments;
            int index = Mathf.Min(segments - 1, Mathf.FloorToInt(scaled));
            float local = Mathf.Clamp01(scaled - index);
            float smooth = Mathf.SmoothStep(0f, 1f, local);
            return Vector3.Lerp(waypoints[index], waypoints[index + 1], smooth);
        }

        void Finish()
        {
            if (!playing) return;
            playing = false;
            enabled = false;

            if (skipCanvas != null) skipCanvas.gameObject.SetActive(false);

            if (targetCamera != null)
            {
                targetCamera.orthographicSize = startSize;
                targetCamera.transform.position = startPosition;
            }

            var callback = onComplete;
            onComplete = null;
            callback?.Invoke();
        }

        void EnsureSkipVisual()
        {
            if (skipCanvas != null) return;

            var canvasGo = new GameObject("CampusFlyoverSkipCanvas");
            canvasGo.transform.SetParent(transform, false);
            skipCanvas = canvasGo.AddComponent<Canvas>();
            skipCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            skipCanvas.sortingOrder = 31500;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var esGo = new GameObject("CampusFlyoverEventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            var root = UiFactory.CreateRect("Root", canvasGo.transform);
            UiFactory.StretchFill(root);

            var bg = UiFactory.CreatePanel("SkipButton", root, new Color(0.10f, 0.08f, 0.06f, 0.84f), null, true);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-28f, 28f);
            rt.sizeDelta = new Vector2(312f, 44f);

            skipButton = bg.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = bg;
            var colors = skipButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.08f, 0.96f, 1f);
            colors.pressedColor = new Color(0.85f, 0.82f, 0.76f, 1f);
            colors.fadeDuration = 0.08f;
            skipButton.colors = colors;
            skipButton.onClick.AddListener(Skip);

            var label = UiFactory.CreateText("Label", bg.transform, "Bỏ qua giới thiệu  ▸  Space / Click",
                ResolveFont(), 15f, new Color(1f, 0.90f, 0.62f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(label.rectTransform, 10f, 4f, 10f, 4f);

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
