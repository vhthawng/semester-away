using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI.Survival
{
    /// <summary>
    /// Renders psychological Overthinking feedback when Sanity hits 0 (plus subtle early warning <= 25):
    /// - Desaturated grey-dark screen vignette & animated static grain shimmer (non-blocking raycast).
    /// - World-anchored floating negative thought bubble bobbing/shaking above the player's head.
    /// - Clear bottom recovery hint strip.
    /// </summary>
    public sealed class OverthinkingEffectUI : MonoBehaviour
    {
        static readonly string[] NegativeThoughts =
        {
            "Lỡ rớt Giải tích kỳ đầu thì biết nói sao với mẹ...",
            "Tiền trọ tháng sau xoay đâu ra đủ đây...",
            "Sao bạn bè ai cũng bắt nhịp nhanh còn mình cứ lạc lõng...",
            "Đầu óc quay cuồng quá, không tập trung học nổi nữa...",
            "Hay mình chọn nhầm ngành rồi ta..."
        };

        [SerializeField] Image vignetteImage;
        [SerializeField] RawImage staticNoiseImage;
        [SerializeField] RectTransform thoughtBubbleRect;
        [SerializeField] TextMeshProUGUI thoughtBubbleText;
        [SerializeField] GameObject recoveryHintStrip;
        [SerializeField] PlayerExplorer targetPlayer;
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform canvasRect;

        bool isOverthinking;
        float sanityRatio = 1f;
        float thoughtTimer;
        int thoughtIndex;
        float noiseOffsetX;
        float noiseOffsetY;

        public bool IsOverthinkingActive => isOverthinking;
        public bool IsBubbleVisible => thoughtBubbleRect != null && thoughtBubbleRect.gameObject.activeSelf;

        public void WireReferences(
            Image vignette, RawImage noiseImg,
            RectTransform bubbleRect, TextMeshProUGUI bubbleTxt,
            GameObject hintStrip, PlayerExplorer player, Camera cam, RectTransform rootCanvasRect)
        {
            vignetteImage = vignette;
            staticNoiseImage = noiseImg;
            thoughtBubbleRect = bubbleRect;
            thoughtBubbleText = bubbleTxt;
            recoveryHintStrip = hintStrip;
            targetPlayer = player;
            worldCamera = cam;
            canvasRect = rootCanvasRect;
        }

        void OnEnable()
        {
            GameEventManager.OnOverthinkingChanged += HandleOverthinkingChanged;
            GameEventManager.OnStatChanged += HandleStatChanged;
        }

        void OnDisable()
        {
            GameEventManager.OnOverthinkingChanged -= HandleOverthinkingChanged;
            GameEventManager.OnStatChanged -= HandleStatChanged;
        }

        void Start()
        {
            if (staticNoiseImage != null && staticNoiseImage.texture == null)
                staticNoiseImage.texture = GenerateStaticNoiseTexture();

            var stats = PlayerStatsManager.Instance;
            if (stats != null)
            {
                sanityRatio = Mathf.Clamp01(stats.Sanity / Mathf.Max(1f, stats.MaxSanity));
                HandleOverthinkingChanged(stats.IsOverthinking);
            }
            else
            {
                HandleOverthinkingChanged(false);
            }
        }

        void HandleStatChanged(StatChangedEvent e)
        {
            if (e.statType == StatType.Sanity)
                sanityRatio = Mathf.Clamp01(e.newValue / Mathf.Max(1f, e.maxValue));
        }

        void HandleOverthinkingChanged(bool active)
        {
            isOverthinking = active;
            if (thoughtBubbleRect != null) thoughtBubbleRect.gameObject.SetActive(active);
            if (recoveryHintStrip != null) recoveryHintStrip.SetActive(active);
            if (active)
            {
                thoughtTimer = 0f;
                thoughtIndex = Random.Range(0, NegativeThoughts.Length);
                if (thoughtBubbleText != null) thoughtBubbleText.text = NegativeThoughts[thoughtIndex];
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Vignette intensity: 0 normally, subtle pulse when Sanity <= 25%, heavy grey-dark when Overthinking
            float targetVigAlpha = 0f;
            if (isOverthinking)
                targetVigAlpha = 0.56f + 0.08f * Mathf.Sin(Time.unscaledTime * 3.8f);
            else if (sanityRatio <= 0.25f)
                targetVigAlpha = Mathf.Lerp(0.24f, 0.06f, sanityRatio / 0.25f) * (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4.5f));

            if (vignetteImage != null)
            {
                var c = vignetteImage.color;
                c.a = Mathf.Lerp(c.a, targetVigAlpha, dt * 6f);
                vignetteImage.color = c;
            }

            if (staticNoiseImage != null)
            {
                float targetNoiseAlpha = isOverthinking ? 0.11f : 0f;
                var nc = staticNoiseImage.color;
                nc.a = Mathf.Lerp(nc.a, targetNoiseAlpha, dt * 6f);
                staticNoiseImage.color = nc;
                if (nc.a > 0.005f)
                {
                    noiseOffsetX = (noiseOffsetX + dt * 7.3f) % 1f;
                    noiseOffsetY = (noiseOffsetY + dt * 11.7f) % 1f;
                    staticNoiseImage.uvRect = new Rect(noiseOffsetX, noiseOffsetY, 4f, 4f);
                }
            }

            if (!isOverthinking) return;

            // Cycle negative thoughts every 4.5s
            thoughtTimer += dt;
            if (thoughtTimer >= 4.5f)
            {
                thoughtTimer = 0f;
                thoughtIndex = (thoughtIndex + 1) % NegativeThoughts.Length;
                if (thoughtBubbleText != null) thoughtBubbleText.text = NegativeThoughts[thoughtIndex];
            }

            // Anchor shaky thought bubble above player's head
            if (thoughtBubbleRect != null && targetPlayer != null && worldCamera != null && canvasRect != null)
            {
                Vector3 headWorld = targetPlayer.transform.position + new Vector3(0f, 1.85f, 0f);
                Vector3 screenPt = worldCamera.WorldToScreenPoint(headWorld);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPt, null, out Vector2 localPt))
                {
                    float jitterX = Mathf.Sin(Time.unscaledTime * 22f) * 2.5f;
                    float jitterY = Mathf.Cos(Time.unscaledTime * 17f) * 2.0f;
                    thoughtBubbleRect.anchoredPosition = localPt + new Vector2(jitterX, jitterY);
                }
            }
        }

        static Texture2D GenerateStaticNoiseTexture()
        {
            var tex = new Texture2D(96, 96, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[96 * 96];
            var rng = new System.Random(1337);
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)rng.Next(40, 210);
                pixels[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
