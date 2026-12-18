using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Journal
{
    /// <summary>
    /// Non-blocking ~2.2s corner toast displayed when a new memory page is unlocked.
    /// Clickable to dismiss early; never blocks gameplay or dialogue choices.
    /// </summary>
    public sealed class MemoryToastUI : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Image thumbImage;
        [SerializeField] TextMeshProUGUI titleText;
        [SerializeField] TextMeshProUGUI subtitleText;
        [SerializeField] Button dismissButton;
        [SerializeField] float displayDuration = 2.4f;

        float remaining;

        public bool IsShowing => root != null && root.activeSelf;

        public void WireReferences(GameObject toastRoot, Image thumb, TextMeshProUGUI title, TextMeshProUGUI subtitle, Button dismiss)
        {
            root = toastRoot;
            thumbImage = thumb;
            titleText = title;
            subtitleText = subtitle;
            dismissButton = dismiss;
        }

        void Awake()
        {
            if (dismissButton != null)
                dismissButton.onClick.AddListener(Hide);
            Hide();
        }

        void Update()
        {
            if (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                if (remaining <= 0f)
                    Hide();
            }
        }

        public void Show(MemoryDefinition memory)
        {
            Audio.AudioDirector.PlaySfx("memory");
            if (memory == null || root == null) return;
            if (thumbImage != null)
            {
                thumbImage.sprite = memory.illustration;
                thumbImage.gameObject.SetActive(memory.illustration != null);
            }
            if (titleText != null) titleText.text = $"Kỷ niệm mới: {memory.title}";
            if (subtitleText != null) subtitleText.text = $"{memory.CategoryDisplayName} · Nhấn Tab để xem Sổ";
            root.SetActive(true);
            remaining = displayDuration;
        }

        public void Hide()
        {
            remaining = 0f;
            if (root != null) root.SetActive(false);
        }
    }
}
