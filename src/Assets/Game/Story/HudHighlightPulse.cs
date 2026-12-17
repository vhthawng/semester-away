using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Short golden pulse used by the onboarding story to point at one HUD readout
    /// (stamina, sanity, knowledge, coins, student card) without changing its value.
    /// Tints a label colour and gently scales a container; never touches bar fill amounts.
    /// </summary>
    public sealed class HudHighlightPulse : MonoBehaviour
    {
        static readonly Color PulseColor = new Color(1f, 0.84f, 0.32f, 1f);

        Graphic tintTarget;
        RectTransform scaleTarget;
        Color baseColor = Color.white;
        Vector3 baseScale = Vector3.one;
        float duration;
        float elapsed;

        public static bool Play(Graphic tintGraphic, float seconds = 1.8f)
        {
            if (tintGraphic == null) return false;
            return Play(tintGraphic, null, seconds);
        }

        public static bool Play(Graphic tintGraphic, RectTransform scaleRect, float seconds = 1.8f)
        {
            if (tintGraphic == null && scaleRect == null) return false;
            var host = (tintGraphic != null ? tintGraphic.transform : scaleRect.transform);
            var pulse = host.GetComponent<HudHighlightPulse>();
            if (pulse == null) pulse = host.gameObject.AddComponent<HudHighlightPulse>();
            pulse.Begin(tintGraphic, scaleRect, seconds);
            return true;
        }

        void Begin(Graphic tintGraphic, RectTransform scaleRect, float seconds)
        {
            tintTarget = tintGraphic;
            scaleTarget = scaleRect;

            if (tintTarget != null) baseColor = tintTarget.color;
            if (scaleTarget != null) baseScale = scaleTarget.localScale;

            elapsed = 0f;
            duration = Mathf.Max(0.35f, seconds);
            enabled = true;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            if (progress >= 1f)
            {
                Restore();
                enabled = false;
                return;
            }

            float wave = Mathf.Sin(progress * Mathf.PI * 5f) * (1f - progress);
            float blend = Mathf.Clamp01(0.28f + 0.42f * Mathf.Abs(wave));
            if (tintTarget != null)
                tintTarget.color = Color.Lerp(baseColor, PulseColor, blend);
            if (scaleTarget != null)
                scaleTarget.localScale = baseScale * (1f + 0.06f * Mathf.Abs(wave));
        }

        void OnDisable() => Restore();

        void Restore()
        {
            if (tintTarget != null) tintTarget.color = baseColor;
            if (scaleTarget != null) scaleTarget.localScale = baseScale;
        }
    }
}
