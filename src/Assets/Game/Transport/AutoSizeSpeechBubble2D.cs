using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Transport
{
    /// <summary>
    /// Auto-sizes a 9-slice SpriteRenderer speech bubble and its tail pointer to tightly fit
    /// dynamic Vietnamese TextMeshPro content with zero text overflow or awkward manual resizing.
    /// </summary>
    public sealed class AutoSizeSpeechBubble2D : MonoBehaviour
    {
        [SerializeField] SpriteRenderer backgroundRenderer;
        [SerializeField] Transform tailTransform;
        [SerializeField] SpriteRenderer tailRenderer;
        [SerializeField] TextMeshPro textMesh;

        [Header("Layout Tuning (World Units)")]
        [SerializeField] float maxTextWidth = 4.2f;
        [SerializeField] float padX = 0.32f;
        [SerializeField] float padY = 0.24f;
        [SerializeField] float minBoxWidth = 1.85f;
        [SerializeField] float minBoxHeight = 0.64f;
        [SerializeField] float tailHeight = 0.165f;

        Color baseTextColor = new Color(0.18f, 0.11f, 0.06f, 1f);

        public SpriteRenderer BackgroundRenderer => backgroundRenderer;
        public TextMeshPro TextMesh => textMesh;
        public Vector2 CurrentBoxSize => backgroundRenderer != null ? backgroundRenderer.size : Vector2.zero;

        public void Configure(
            SpriteRenderer bgSr,
            Transform tailTr,
            SpriteRenderer tailSr,
            TextMeshPro tmp,
            float maxWidth,
            Color textColor)
        {
            backgroundRenderer = bgSr;
            tailTransform = tailTr;
            tailRenderer = tailSr;
            textMesh = tmp;
            maxTextWidth = maxWidth;
            baseTextColor = textColor;
            if (textMesh != null)
            {
                textMesh.textWrappingMode = TextWrappingModes.Normal;
                textMesh.overflowMode = TextOverflowModes.Overflow;
                textMesh.color = baseTextColor;
            }
            RefreshLayout();
        }

        void OnEnable()
        {
            RefreshLayout();
        }

        public void SetText(string text)
        {
            if (textMesh == null) return;
            textMesh.text = text ?? string.Empty;
            RefreshLayout();
        }

        public void RefreshLayout()
        {
            if (backgroundRenderer == null || textMesh == null) return;

            string content = textMesh.text ?? string.Empty;
            textMesh.enableAutoSizing = false;
            textMesh.textWrappingMode = TextWrappingModes.Normal;
            textMesh.overflowMode = TextOverflowModes.Overflow;
            textMesh.ForceMeshUpdate();

            Vector2 preferred = string.IsNullOrEmpty(content)
                ? new Vector2(minBoxWidth, minBoxHeight * 0.5f)
                : textMesh.GetPreferredValues(content, maxTextWidth, 0f);

            float textW = Mathf.Clamp(preferred.x, Mathf.Max(0.8f, minBoxWidth - padX * 2f), maxTextWidth);
            float textH = Mathf.Max(0.28f, preferred.y);

            float boxW = Mathf.Max(minBoxWidth, textW + padX * 2f);
            float boxH = Mathf.Max(minBoxHeight, textH + padY * 2f);

            // Set TMP rect strictly inside the 9-slice inner cream box and rebuild mesh bounds immediately
            textMesh.rectTransform.sizeDelta = new Vector2(textW + 0.08f, textH + 0.08f);
            textMesh.ForceMeshUpdate();

            backgroundRenderer.drawMode = SpriteDrawMode.Sliced;
            backgroundRenderer.size = new Vector2(boxW, boxH);

            float boxCenterY = tailHeight + boxH * 0.5f;
            backgroundRenderer.transform.localPosition = new Vector3(0f, boxCenterY, 0f);
            textMesh.transform.localPosition = new Vector3(0f, boxCenterY + 0.01f, 0f);

            if (tailTransform != null)
                tailTransform.localPosition = new Vector3(0f, 0.01f, 0f);
        }

        public void SetAlpha(float alpha)
        {
            float a = Mathf.Clamp01(alpha);
            if (backgroundRenderer != null)
                backgroundRenderer.color = new Color(1f, 1f, 1f, a * 0.97f);
            if (tailRenderer != null)
                tailRenderer.color = new Color(1f, 1f, 1f, a * 0.97f);
            if (textMesh != null)
                textMesh.color = new Color(baseTextColor.r, baseTextColor.g, baseTextColor.b, a);
        }
    }
}
