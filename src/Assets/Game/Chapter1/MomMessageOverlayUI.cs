using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Journal;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Cozy Wood overlay for mother messages (FAM-01) at chapter start and transition.
    /// Waits for manual player advance with no countdown or auto-dismiss timer.
    /// </summary>
    public sealed class MomMessageOverlayUI : MonoBehaviour
    {
        [SerializeField] MemoryCatalog catalog;
        [SerializeField] GameObject modalRoot;
        [SerializeField] Image portraitImage;
        [SerializeField] TextMeshProUGUI senderTitleText;
        [SerializeField] TextMeshProUGUI messageBodyText;
        [SerializeField] Button continueButton;

        Action pendingOnDismiss;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public void WireReferences(MemoryCatalog memCatalog, GameObject root, Image portrait,
            TextMeshProUGUI titleTxt, TextMeshProUGUI bodyTxt, Button contBtn)
        {
            catalog = memCatalog;
            modalRoot = root;
            portraitImage = portrait;
            senderTitleText = titleTxt;
            messageBodyText = bodyTxt;
            continueButton = contBtn;
        }

        void Awake()
        {
            if (continueButton != null)
                continueButton.onClick.AddListener(Dismiss);
            if (modalRoot != null)
                modalRoot.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
            {
                Dismiss();
            }
        }

        public void Show(string title, string body, Action onDismissed = null)
        {
            pendingOnDismiss = onDismissed;
            if (senderTitleText != null) senderTitleText.text = string.IsNullOrEmpty(title) ? "Tin nhắn từ Mẹ" : title;
            if (messageBodyText != null) messageBodyText.text = body ?? "";
            if (portraitImage != null && catalog != null && catalog.momPortrait != null)
                portraitImage.sprite = catalog.momPortrait;

            UiModal.BringToFront(modalRoot);
            if (modalRoot != null) modalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void Dismiss()
        {
            if (!IsOpen) return;
            if (modalRoot != null) modalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);

            var cb = pendingOnDismiss;
            pendingOnDismiss = null;
            cb?.Invoke();
        }
    }
}
