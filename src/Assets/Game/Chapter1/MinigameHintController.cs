using HocKyDauTien.Game.Core;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Fixed top-right Minigame Hint button and Cozy Wood modal.
    /// Can be opened immediately from the start and closed without resetting player position or progress.
    /// </summary>
    public sealed class MinigameHintController : MonoBehaviour
    {
        [SerializeField] Button hintHudButton;
        [SerializeField] GameObject hintModalRoot;
        [SerializeField] TextMeshProUGUI hintTitleText;
        [SerializeField] TextMeshProUGUI hintBodyText;
        [SerializeField] Button closeButton;

        string currentTitle = "Gợi ý: Tìm phòng học";
        string currentBody = "";
        InputContext returnContext = InputContext.Exploration;

        public int LastClosedFrame { get; private set; } = -1;
        public bool IsHintVisibleOnHud => hintHudButton != null && hintHudButton.gameObject.activeSelf;
        public bool IsHintOpen => hintModalRoot != null && hintModalRoot.activeSelf;
        public Button HintHudButton => hintHudButton;

        public void WireReferences(Button hudBtn, GameObject modalRoot, TextMeshProUGUI titleTxt,
            TextMeshProUGUI bodyTxt, Button closeBtn)
        {
            hintHudButton = hudBtn;
            hintModalRoot = modalRoot;
            hintTitleText = titleTxt;
            hintBodyText = bodyTxt;
            closeButton = closeBtn;
        }

        void Awake()
        {
            if (hintHudButton != null)
                hintHudButton.onClick.AddListener(OpenHint);
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseHint);
            UiModal.CloseOnBackdrop(hintModalRoot, CloseHint);
            if (hintModalRoot != null)
                hintModalRoot.SetActive(false);
            if (hintHudButton != null)
                hintHudButton.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsHintOpen) return;
            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape))
                CloseHint();
        }

        public void ConfigureContent(string title, string body)
        {
            currentTitle = title ?? "";
            currentBody = body ?? "";
            if (IsHintOpen) RefreshText();
        }

        public void SetHudVisible(bool visible)
        {
            if (hintHudButton != null)
                hintHudButton.gameObject.SetActive(visible);
        }

        public void OpenHint()
        {
            if (IsHintOpen) return;
            returnContext = InputContextManager.Current;
            RefreshText();
            UiModal.BringToFront(hintModalRoot);
            if (hintModalRoot != null) hintModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.MinigameUI);
        }

        public void CloseHint()
        {
            if (!IsHintOpen) return;
            LastClosedFrame = Time.frameCount;
            if (hintModalRoot != null) hintModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.MinigameUI)
                InputContextManager.SetContext(returnContext);
        }

        void RefreshText()
        {
            if (hintTitleText != null) hintTitleText.text = currentTitle;
            if (hintBodyText != null) hintBodyText.text = currentBody;
        }
    }
}
