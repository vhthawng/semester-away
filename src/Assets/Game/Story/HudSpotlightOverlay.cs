using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Full-screen dim layer with a rectangular cut-out and golden frame around one HUD readout.
    /// Used while Vy explains each survival stat so the player sees only the mentioned stat and
    /// can still read the dialogue box underneath. Never locks input or changes stat values.
    /// </summary>
    public sealed class HudSpotlightOverlay : MonoBehaviour
    {
        public const float DimAlpha = 0.72f;
        const float FrameThickness = 4f;
        const float FramePadding = 8f;

        static readonly Color DimColor = new Color(0.03f, 0.03f, 0.05f, DimAlpha);
        static readonly Color GoldColor = new Color(1f, 0.84f, 0.32f, 1f);

        RectTransform rootRect;
        Image topDim;
        Image bottomDim;
        Image leftDim;
        Image rightDim;
        Image topBar;
        Image bottomBar;
        Image leftBar;
        Image rightBar;
        readonly Vector3[] corners = new Vector3[4];

        RectTransform target;
        string targetKey = "";
        float autoHideSeconds;
        float elapsed;
        bool active;

        public bool IsActive => active;
        public string TargetKey => active ? targetKey : "";
        public RectTransform CurrentTarget => target;

        public static HudSpotlightOverlay Create(Transform canvasRoot)
        {
            if (canvasRoot == null) return null;

            var go = new GameObject("HudSpotlightOverlay", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            var rt = go.GetComponent<RectTransform>();
            UiFactory.StretchFill(rt);

            var overlay = go.AddComponent<HudSpotlightOverlay>();
            overlay.Build(rt);
            go.SetActive(false);
            return overlay;
        }

        void Build(RectTransform root)
        {
            rootRect = root;
            topDim = CreateImage("DimTop", root, DimColor);
            bottomDim = CreateImage("DimBottom", root, DimColor);
            leftDim = CreateImage("DimLeft", root, DimColor);
            rightDim = CreateImage("DimRight", root, DimColor);

            topBar = CreateImage("FrameTop", root, GoldColor);
            bottomBar = CreateImage("FrameBottom", root, GoldColor);
            leftBar = CreateImage("FrameLeft", root, GoldColor);
            rightBar = CreateImage("FrameRight", root, GoldColor);
        }

        public void Show(RectTransform newTarget, string key, float seconds = 0f)
        {
            if (newTarget == null)
            {
                Hide();
                return;
            }

            target = newTarget;
            targetKey = key ?? "";
            autoHideSeconds = Mathf.Max(0f, seconds);
            elapsed = 0f;
            active = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            // Draw above every HUD panel so the dim layer covers non-focused widgets,
            // then keep the dialogue box on top so the guidance line stays readable.
            transform.SetAsLastSibling();
            var parent = transform.parent;
            if (parent != null)
            {
                var dialogueRoot = parent.Find("DialogueOverlayRoot");
                if (dialogueRoot != null) dialogueRoot.SetAsLastSibling();
            }

            UpdateGeometry();
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            ResetState();
        }

        void OnDisable() => ResetState();

        void ResetState()
        {
            active = false;
            target = null;
            targetKey = "";
            autoHideSeconds = 0f;
            elapsed = 0f;
        }

        void LateUpdate()
        {
            if (!active) return;
            if (target == null)
            {
                Hide();
                return;
            }

            if (autoHideSeconds > 0f)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= autoHideSeconds)
                {
                    Hide();
                    return;
                }
            }

            UpdateGeometry();
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 4.5f);
            var frameColor = GoldColor;
            frameColor.a = pulse;
            SetBarColor(frameColor);
        }

        void UpdateGeometry()
        {
            if (rootRect == null || target == null) return;
            Rect area = rootRect.rect;
            if (area.width <= 0.01f || area.height <= 0.01f) return;

            target.GetWorldCorners(corners);
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 local = rootRect.InverseTransformPoint(corners[i]);
                if (local.x < minX) minX = local.x;
                if (local.x > maxX) maxX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.y > maxY) maxY = local.y;
            }

            minX = Mathf.Clamp(minX - FramePadding, area.xMin, area.xMax);
            maxX = Mathf.Clamp(maxX + FramePadding, area.xMin, area.xMax);
            minY = Mathf.Clamp(minY - FramePadding, area.yMin, area.yMax);
            maxY = Mathf.Clamp(maxY + FramePadding, area.yMin, area.yMax);
            if (maxX - minX <= 1f || maxY - minY <= 1f) return;

            float nxMin = (minX - area.xMin) / area.width;
            float nxMax = (maxX - area.xMin) / area.width;
            float nyMin = (minY - area.yMin) / area.height;
            float nyMax = (maxY - area.yMin) / area.height;

            SetAnchors(topDim.rectTransform, 0f, nyMax, 1f, 1f);
            SetAnchors(bottomDim.rectTransform, 0f, 0f, 1f, nyMin);
            SetAnchors(leftDim.rectTransform, 0f, nyMin, nxMin, nyMax);
            SetAnchors(rightDim.rectTransform, nxMax, nyMin, 1f, nyMax);

            float t = FrameThickness;
            SetAnchors(topBar.rectTransform, nxMin, nyMax, nxMax, nyMax, Vector2.zero, new Vector2(0f, t));
            SetAnchors(bottomBar.rectTransform, nxMin, nyMin, nxMax, nyMin, new Vector2(0f, -t), Vector2.zero);
            SetAnchors(leftBar.rectTransform, nxMin, nyMin, nxMin, nyMax, new Vector2(-t, 0f), Vector2.zero);
            SetAnchors(rightBar.rectTransform, nxMax, nyMin, nxMax, nyMax, Vector2.zero, new Vector2(t, 0f));
        }

        void SetBarColor(Color color)
        {
            if (topBar != null) topBar.color = color;
            if (bottomBar != null) bottomBar.color = color;
            if (leftBar != null) leftBar.color = color;
            if (rightBar != null) rightBar.color = color;
        }

        static void SetAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            SetAnchors(rt, xMin, yMin, xMax, yMax, Vector2.zero, Vector2.zero);
        }

        static void SetAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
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
