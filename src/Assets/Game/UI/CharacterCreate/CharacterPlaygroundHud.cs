using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Journal;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.UI
{
    public sealed class CharacterPlaygroundHud : MonoBehaviour
    {
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] TextMeshProUGUI studentTitleText;
        [SerializeField] TextMeshProUGUI studentDetailText;
        [SerializeField] UnityEngine.UI.Button backToCreateButton;
        [SerializeField] UnityEngine.UI.Button saveAndMenuButton;
        [SerializeField] UnityEngine.UI.Button journalButton;
        [SerializeField] MemoryJournalUI memoryJournal;
        [SerializeField] TextMeshProUGUI statusText;
        [SerializeField] bool compactHeader;

        public bool CompactHeader => compactHeader;

        /// <summary>One-line "Tên · Quê" header used when the name sits inside the survival stats block.</summary>
        public void SetCompactHeader(bool compact) => compactHeader = compact;

        public TextMeshProUGUI StudentTitleText => studentTitleText;
        public TextMeshProUGUI StudentDetailText => studentDetailText;

        public void Wire(CharacterAppearanceCatalog appearanceCatalog, TextMeshProUGUI titleText, TextMeshProUGUI detailText,
            UnityEngine.UI.Button backBtn, UnityEngine.UI.Button menuBtn = null, TextMeshProUGUI statusLabel = null,
            UnityEngine.UI.Button openJournalBtn = null, MemoryJournalUI journalUi = null)
        {
            catalog = appearanceCatalog;
            studentTitleText = titleText;
            studentDetailText = detailText;
            backToCreateButton = backBtn;
            saveAndMenuButton = menuBtn;
            statusText = statusLabel;
            journalButton = openJournalBtn;
            memoryJournal = journalUi;
        }

        void Start()
        {
            RefreshLabels();

            if (backToCreateButton != null)
            {
                backToCreateButton.onClick.AddListener(() =>
                {
                    if (Application.CanStreamedLevelBeLoaded("CharacterCreate"))
                        SceneManager.LoadScene("CharacterCreate");
                });
            }

            if (saveAndMenuButton != null)
            {
                saveAndMenuButton.onClick.AddListener(ClickSaveAndReturnToMenu);
            }

            if (journalButton != null)
            {
                journalButton.onClick.AddListener(() =>
                {
                    if (memoryJournal == null) memoryJournal = FindFirstObjectByType<MemoryJournalUI>();
                    if (memoryJournal != null) memoryJournal.Toggle();
                });
            }
        }

        public void RefreshLabels()
        {
            var slot = GameSession.Instance.CurrentSlot;
            var profile = slot != null
                ? slot.profile
                : new PlayerProfile { playerName = "Tân sinh viên" };

            string outfitName = catalog != null && catalog.FindOutfit(profile.outfitId) != null
                ? catalog.FindOutfit(profile.outfitId).displayName
                : profile.outfitId;

            if (compactHeader)
            {
                // Exploration HUD header inside the stats block: "Tên · Quê" on one line.
                if (studentTitleText != null)
                    studentTitleText.text = $"{profile.playerName}  <size=82%><color=#E8DCC4>· {GameIds.HometownDisplayName(profile.hometown)}</color></size>";
                if (studentDetailText != null)
                    studentDetailText.text = "";
                return;
            }

            if (studentTitleText != null)
                studentTitleText.text = profile.playerName;
            if (studentDetailText != null)
            {
                string chapterInfo = slot != null ? $"Ô {slot.slotIndex} · Chương {slot.currentChapter} · " : "";
                string endingTag = slot != null && slot.endingSeen ? " · Đã hoàn thành" : "";
                studentDetailText.text = $"{chapterInfo}{GameIds.GenderDisplayName(profile.gender)} · {outfitName} · Quê: {GameIds.HometownDisplayName(profile.hometown)}{endingTag}";
            }
        }

        public void ClickSaveAndReturnToMenu()
        {
            var session = GameSession.Instance;
            if (session.CurrentSlot != null)
            {
                var res = session.SaveCurrentSlot();
                if (!res.success)
                {
                    if (statusText != null)
                        statusText.text = "Chưa lưu được tiến độ: " + res.errorMessage;
                    return;
                }
            }
            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                SceneManager.LoadScene("MainMenu");
        }
    }
}
