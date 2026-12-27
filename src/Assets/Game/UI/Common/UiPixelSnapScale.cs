using UnityEngine;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Keeps UI pixel-art sprites sharp across CanvasScaler resolutions (1280x720, 1440x900,
    /// 1920x1080, Free Aspect) by snapping the rendered physical pixel size of a sprite container
    /// to clean integer multiples (or half-integer >= 160px when exact integer would diverge too
    /// far from layout bounds) and snapping anchored positions to whole physical pixels.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiPixelSnapScale : MonoBehaviour
    {
        [SerializeField] RectTransform targetRect;
        [SerializeField] float nativeSpritePixels = 160f;
        [SerializeField] float maxScaleDeviation = 0.14f;

        Canvas cachedCanvas;
        float lastCanvasScale = -1f;
        Vector2 lastParentSize = new Vector2(-1f, -1f);
        float snappedScaleMultiplier = 1f;

        public float SnappedScaleMultiplier => snappedScaleMultiplier;

        public void Configure(RectTransform target, float nativePixels = 160f)
        {
            targetRect = target;
            nativeSpritePixels = Mathf.Max(16f, nativePixels);
            lastCanvasScale = -1f;
            RefreshSnap();
        }

        void OnEnable()
        {
            cachedCanvas = GetComponentInParent<Canvas>();
            lastCanvasScale = -1f;
            RefreshSnap();
        }

        void OnRectTransformDimensionsChange()
        {
            RefreshSnap();
        }

        void LateUpdate()
        {
            if (cachedCanvas == null) cachedCanvas = GetComponentInParent<Canvas>();
            float cf = cachedCanvas != null ? cachedCanvas.scaleFactor : 1f;
            var host = transform as RectTransform;
            Vector2 sz = host != null ? host.rect.size : Vector2.zero;
            if (!Mathf.Approximately(cf, lastCanvasScale) || (sz - lastParentSize).sqrMagnitude > 0.01f)
                RefreshSnap();
        }

        public void RefreshSnap()
        {
            if (targetRect == null) targetRect = transform as RectTransform;
            if (targetRect == null) return;

            if (cachedCanvas == null) cachedCanvas = GetComponentInParent<Canvas>();
            float scaleFactor = cachedCanvas != null && cachedCanvas.scaleFactor > 0.01f
                ? cachedCanvas.scaleFactor
                : 1f;
            var host = transform as RectTransform;
            Vector2 hostSize = host != null ? host.rect.size : targetRect.sizeDelta;
            lastCanvasScale = scaleFactor;
            lastParentSize = hostSize;

            float designDim = Mathf.Min(hostSize.x, hostSize.y);
            if (designDim <= 1f || nativeSpritePixels <= 1f)
            {
                snappedScaleMultiplier = 1f;
                return;
            }

            float physicalDim = designDim * scaleFactor;
            float exactRatio = physicalDim / nativeSpritePixels;

            // Prefer exact integer pixel multiples (1x, 2x, 3x...) whenever within layout tolerance.
            float nearestInt = Mathf.Max(1f, Mathf.Round(exactRatio));
            float snappedPhysical = nearestInt * nativeSpritePixels;
            float ratioMul = snappedPhysical / physicalDim;

            if (Mathf.Abs(ratioMul - 1f) <= maxScaleDeviation)
            {
                snappedScaleMultiplier = ratioMul;
            }
            else
            {
                // Otherwise round to an even physical pixel size so sprite texels stay crisp without blowing up layout.
                float evenPhysical = Mathf.Max(2f, Mathf.Round(physicalDim * 0.5f) * 2f);
                snappedScaleMultiplier = evenPhysical / physicalDim;
            }

            Vector3 cur = targetRect.localScale;
            float signX = cur.x < 0f ? -1f : 1f;
            float absY = Mathf.Abs(cur.y);
            float baseY = absY > 0.01f && absY < 0.98f ? absY : 1f;
            targetRect.localScale = new Vector3(signX * snappedScaleMultiplier, baseY * snappedScaleMultiplier, 1f);

            // Snap anchored position to whole physical pixels to eliminate half-texel shimmer.
            Vector2 ap = targetRect.anchoredPosition;
            float inv = 1f / scaleFactor;
            targetRect.anchoredPosition = new Vector2(
                Mathf.Round(ap.x * scaleFactor) * inv,
                Mathf.Round(ap.y * scaleFactor) * inv);
        }

        public float SnapPositionOffset(float logicalValue)
        {
            float sf = cachedCanvas != null && cachedCanvas.scaleFactor > 0.01f ? cachedCanvas.scaleFactor : 1f;
            return Mathf.Round(logicalValue * sf) / sf;
        }
    }
}
