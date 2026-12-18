using System;
using System.Globalization;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [Serializable]
        public sealed class SlotCardRefs
        {
            public int slotIndex;
            public UnityEngine.UI.Image cardBg;
            public TextMeshProUGUI headerText;
            public TextMeshProUGUI statusBadgeText;
            public UnityEngine.UI.Image hometownImage;
            public UnityEngine.UI.Image outfitImage;
            public GameObject emptyIconRoot;
            public GameObject corruptedIconRoot;
            public TextMeshProUGUI playerNameText;
            public TextMeshProUGUI metaLineText;
            public TextMeshProUGUI detailLineText;
            public UnityEngine.UI.Button continueButton;
            public UnityEngine.UI.Image continueBg;
            public TextMeshProUGUI continueLabel;
            public UnityEngine.UI.Button newGameButton;
            public UnityEngine.UI.Image newGameBg;
            public TextMeshProUGUI newGameLabel;
        }

        [Header("Catalog & Theme Sprites")]
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] Sprite cardNormalSprite;
        [SerializeField] Sprite cardHighlightSprite;
        [SerializeField] Sprite greenButtonSprite;
        [SerializeField] Sprite woodButtonNormalSprite;
        [SerializeField] Sprite woodButtonSelectedSprite;

        [Header("3 Independent Save Slot Cards")]
        [SerializeField] SlotCardRefs[] slotCards = new SlotCardRefs[3];

        [Header("Bottom Bar & Status")]
        [SerializeField] TextMeshProUGUI statusBannerText;
        [SerializeField] UnityEngine.UI.Button settingsButton;
        [SerializeField] UnityEngine.UI.Button creditsButton;
        [SerializeField] UnityEngine.UI.Button quitButton;

        [Header("Overwrite Confirmation Modal")]
        [SerializeField] GameObject overwriteModalRoot;
        [SerializeField] TextMeshProUGUI overwriteMessageText;
        [SerializeField] UnityEngine.UI.Button overwriteCancelButton;
        [SerializeField] UnityEngine.UI.Button overwriteConfirmButton;

        [Header("Settings Modal (3 Audio Channels)")]
        [SerializeField] GameObject settingsModalRoot;
        [SerializeField] UnityEngine.UI.Slider masterSlider;
        [SerializeField] TextMeshProUGUI masterValueText;
        [SerializeField] UnityEngine.UI.Slider musicSlider;
        [SerializeField] TextMeshProUGUI musicValueText;
        [SerializeField] UnityEngine.UI.Slider sfxSlider;
        [SerializeField] TextMeshProUGUI sfxValueText;
        [SerializeField] UnityEngine.UI.Button settingsCloseButton;

        [Header("Credits Modal")]
        [SerializeField] GameObject creditsModalRoot;
        [SerializeField] UnityEngine.UI.Button creditsCloseButton;

        [Header("Title Screen")]
        [SerializeField] GameObject titleRoot;
        [SerializeField] UnityEngine.UI.Button startButton;
        [SerializeField] UnityEngine.UI.Button titleSettingsButton;
        [SerializeField] UnityEngine.UI.Button titleQuitButton;

        /// <summary>The title screen greets the player once per run; returning to the menu lands on the slots.</summary>
        static bool titleDismissed;

        SaveSlotSummary[] summaries = new SaveSlotSummary[3];
        int pendingOverwriteSlotIndex = -1;
        bool suppressingSliderEvents;

        public SaveSlotSummary[] Summaries => summaries;
        public SlotCardRefs[] SlotCards => slotCards;
        public GameObject OverwriteModalRoot => overwriteModalRoot;
        public GameObject SettingsModalRoot => settingsModalRoot;
        public GameObject CreditsModalRoot => creditsModalRoot;
        public TextMeshProUGUI StatusBannerText => statusBannerText;
        public UnityEngine.UI.Button OverwriteCancelButton => overwriteCancelButton;
        public bool IsTitleVisible => titleRoot != null && titleRoot.activeSelf;

        public void WireTitle(GameObject root, UnityEngine.UI.Button start, UnityEngine.UI.Button settings, UnityEngine.UI.Button quit)
        {
            titleRoot = root;
            startButton = start;
            titleSettingsButton = settings;
            titleQuitButton = quit;
        }

        public void ClickStart()
        {
            titleDismissed = true;
            CloseAllModals();
            if (titleRoot != null) titleRoot.SetActive(false);
        }

        public void WireReferences(
            CharacterAppearanceCatalog appearanceCatalog,
            Sprite cardNormal,
            Sprite cardHighlight,
            Sprite greenBtn,
            Sprite woodNormal,
            Sprite woodSelected,
            SlotCardRefs[] cards,
            TextMeshProUGUI statusTxt,
            UnityEngine.UI.Button setBtn,
            UnityEngine.UI.Button credBtn,
            UnityEngine.UI.Button qBtn,
            GameObject ovRoot,
            TextMeshProUGUI ovMsg,
            UnityEngine.UI.Button ovCancel,
            UnityEngine.UI.Button ovConfirm,
            GameObject setRoot,
            UnityEngine.UI.Slider mSlider,
            TextMeshProUGUI mVal,
            UnityEngine.UI.Slider muSlider,
            TextMeshProUGUI muVal,
            UnityEngine.UI.Slider sSlider,
            TextMeshProUGUI sVal,
            UnityEngine.UI.Button setClose,
            GameObject credRoot,
            UnityEngine.UI.Button credClose)
        {
            catalog = appearanceCatalog;
            cardNormalSprite = cardNormal;
            cardHighlightSprite = cardHighlight;
            greenButtonSprite = greenBtn;
            woodButtonNormalSprite = woodNormal;
            woodButtonSelectedSprite = woodSelected;
            slotCards = cards;
            statusBannerText = statusTxt;
            settingsButton = setBtn;
            creditsButton = credBtn;
            quitButton = qBtn;
            overwriteModalRoot = ovRoot;
            overwriteMessageText = ovMsg;
            overwriteCancelButton = ovCancel;
            overwriteConfirmButton = ovConfirm;
            settingsModalRoot = setRoot;
            masterSlider = mSlider;
            masterValueText = mVal;
            musicSlider = muSlider;
            musicValueText = muVal;
            sfxSlider = sSlider;
            sfxValueText = sVal;
            settingsCloseButton = setClose;
            creditsModalRoot = credRoot;
            creditsCloseButton = credClose;
        }

        void Start()
        {
            BindListeners();
            CloseAllModals();
            if (titleRoot != null) titleRoot.SetActive(!titleDismissed);
            GameSession.Instance.ReloadAudioSettings();
            SyncSlidersFromSession();
            RefreshSlots();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                CloseAllModals();
            else if (IsTitleVisible && Input.GetKeyDown(KeyCode.Return))
                ClickStart();
        }

        void BindListeners()
        {
            if (startButton != null) startButton.onClick.AddListener(ClickStart);
            if (titleSettingsButton != null) titleSettingsButton.onClick.AddListener(OpenSettingsModal);
            if (titleQuitButton != null) titleQuitButton.onClick.AddListener(ClickQuit);

            if (slotCards != null)
            {
                for (int i = 0; i < slotCards.Length; i++)
                {
                    var card = slotCards[i];
                    if (card == null) continue;
                    int slotIdx = card.slotIndex;
                    if (card.continueButton != null)
                        card.continueButton.onClick.AddListener(() => ClickContinueSlot(slotIdx));
                    if (card.newGameButton != null)
                        card.newGameButton.onClick.AddListener(() => ClickNewGameSlot(slotIdx));
                }
            }

            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettingsModal);
            if (creditsButton != null) creditsButton.onClick.AddListener(OpenCreditsModal);
            if (quitButton != null) quitButton.onClick.AddListener(ClickQuit);

            if (overwriteCancelButton != null) overwriteCancelButton.onClick.AddListener(CancelOverwrite);
            if (overwriteConfirmButton != null) overwriteConfirmButton.onClick.AddListener(ConfirmOverwrite);

            if (masterSlider != null) masterSlider.onValueChanged.AddListener(_ => OnAudioSliderChanged());
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(_ => OnAudioSliderChanged());
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(_ => OnAudioSliderChanged());
            if (settingsCloseButton != null) settingsCloseButton.onClick.AddListener(CloseAllModals);
            if (creditsCloseButton != null) creditsCloseButton.onClick.AddListener(CloseAllModals);
        }

        public void RefreshSlots()
        {
            summaries = SaveSlotManager.InspectAllSlots();
            bool anyCorrupted = false;

            for (int i = 0; i < slotCards.Length && i < summaries.Length; i++)
            {
                var card = slotCards[i];
                var sum = summaries[i];
                if (card == null || sum == null) continue;

                if (card.headerText != null) card.headerText.text = $"Ô LƯU {sum.slotIndex}";

                if (sum.status == SaveSlotStatus.Valid && sum.data != null)
                {
                    var d = sum.data;
                    bool done = d.endingSeen;
                    if (card.cardBg != null) card.cardBg.sprite = cardHighlightSprite != null ? cardHighlightSprite : cardNormalSprite;
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = done ? "ĐÃ HOÀN THÀNH" : $"CHƯƠNG {d.currentChapter}";
                        card.statusBadgeText.color = done ? UiTheme.BannerGold : UiTheme.TextLight;
                    }
                    if (card.emptyIconRoot != null) card.emptyIconRoot.SetActive(false);
                    if (card.corruptedIconRoot != null) card.corruptedIconRoot.SetActive(false);

                    if (card.hometownImage != null && catalog != null)
                    {
                        card.hometownImage.gameObject.SetActive(true);
                        card.hometownImage.sprite = d.profile.hometown == HometownId.QuangNgai ? catalog.quangNgaiIcon : catalog.binhDinhIcon;
                    }
                    if (card.outfitImage != null && catalog != null)
                    {
                        var outfit = catalog.FindOutfit(d.profile.outfitId);
                        card.outfitImage.gameObject.SetActive(outfit != null && outfit.icon != null);
                        if (outfit != null) card.outfitImage.sprite = outfit.icon;
                    }

                    if (card.playerNameText != null) card.playerNameText.text = d.profile.playerName;
                    if (card.metaLineText != null)
                        card.metaLineText.text = $"{GameIds.GenderDisplayName(d.profile.gender)}  ·  Quê: {GameIds.HometownDisplayName(d.profile.hometown)}";

                    string outfitName = catalog != null && catalog.FindOutfit(d.profile.outfitId) != null
                        ? catalog.FindOutfit(d.profile.outfitId).displayName
                        : d.profile.outfitId;
                    string timeStr = FormatSavedTime(d.savedAtUtc);
                    if (card.detailLineText != null)
                        card.detailLineText.text = $"{outfitName}  ·  {d.unlockedMemories.Count}/9 Kỷ niệm\nLưu lúc: {timeStr}";

                    SetContinueState(card, true, done ? "Xem lại kết" : "Tiếp tục");
                    if (card.newGameLabel != null) card.newGameLabel.text = "Chơi mới";
                }
                else if (sum.status == SaveSlotStatus.Corrupted)
                {
                    anyCorrupted = true;
                    if (card.cardBg != null) card.cardBg.sprite = cardNormalSprite;
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = "TỆP LỖI";
                        card.statusBadgeText.color = UiTheme.TextError;
                    }
                    if (card.hometownImage != null) card.hometownImage.gameObject.SetActive(false);
                    if (card.outfitImage != null) card.outfitImage.gameObject.SetActive(false);
                    if (card.emptyIconRoot != null) card.emptyIconRoot.SetActive(false);
                    if (card.corruptedIconRoot != null) card.corruptedIconRoot.SetActive(true);

                    if (card.playerNameText != null) card.playerNameText.text = "Tệp lưu bị lỗi";
                    if (card.metaLineText != null) card.metaLineText.text = "Không đọc được dữ liệu ô này";
                    if (card.detailLineText != null) card.detailLineText.text = "Tệp gốc được giữ nguyên.\nBạn có thể tải ô khác hoặc tạo mới.";

                    SetContinueState(card, false, "Không thể tải");
                    if (card.newGameLabel != null) card.newGameLabel.text = "Thay bằng lượt mới";
                }
                else // Empty
                {
                    if (card.cardBg != null) card.cardBg.sprite = cardNormalSprite;
                    if (card.statusBadgeText != null)
                    {
                        card.statusBadgeText.text = "Ô TRỐNG";
                        card.statusBadgeText.color = UiTheme.TextMuted;
                    }
                    if (card.hometownImage != null) card.hometownImage.gameObject.SetActive(false);
                    if (card.outfitImage != null) card.outfitImage.gameObject.SetActive(false);
                    if (card.emptyIconRoot != null) card.emptyIconRoot.SetActive(true);
                    if (card.corruptedIconRoot != null) card.corruptedIconRoot.SetActive(false);

                    if (card.playerNameText != null) card.playerNameText.text = "Chưa có lượt chơi";
                    if (card.metaLineText != null) card.metaLineText.text = "Sẵn sàng bắt đầu học kỳ mới";
                    if (card.detailLineText != null) card.detailLineText.text = "Mỗi ô lưu độc lập một nhân vật,\nmột quê và tiến độ riêng.";

                    SetContinueState(card, false, "Tiếp tục");
                    if (card.newGameLabel != null) card.newGameLabel.text = "Chơi mới";
                }
            }

            if (statusBannerText != null)
            {
                statusBannerText.text = anyCorrupted
                    ? "Lưu ý: Có ô lưu bị lỗi không thể tải; các ô hợp lệ khác vẫn hoạt động bình thường."
                    : "3 ô lưu cục bộ độc lập — không cần mạng hay tài khoản.";
                statusBannerText.color = anyCorrupted ? UiTheme.TextError : UiTheme.TextMuted;
            }
        }

        void SetContinueState(SlotCardRefs card, bool interactable, string label)
        {
            if (card.continueButton != null) card.continueButton.interactable = interactable;
            if (card.continueBg != null)
            {
                UiSkin.Apply(card.continueBg, interactable ? greenButtonSprite : woodButtonNormalSprite);
                card.continueBg.color = interactable ? Color.white : UiTheme.DisabledTint;
            }
            if (card.continueLabel != null)
            {
                card.continueLabel.text = label;
                card.continueLabel.color = interactable ? UiTheme.InkOnDark : new Color(0.91f, 0.85f, 0.77f, 0.85f);
            }
        }

        public bool ClickContinueSlot(int slotIndex)
        {
            var sum = SaveSlotManager.InspectSlot(slotIndex);
            if (sum.status != SaveSlotStatus.Valid || sum.data == null)
            {
                if (statusBannerText != null)
                {
                    statusBannerText.text = sum.status == SaveSlotStatus.Corrupted
                        ? sum.errorMessage
                        : $"Ô {slotIndex} đang trống — hãy chọn Chơi mới để tạo nhân vật.";
                    statusBannerText.color = UiTheme.TextError;
                }
                return false;
            }

            GameSession.Instance.LoadSlot(sum.data);
            string targetScene;
            if (sum.data.currentAreaId == GameIds.SCENE_HOMETOWN_STATION && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_HOMETOWN_STATION))
                targetScene = GameIds.SCENE_HOMETOWN_STATION;
            else if (sum.data.currentAreaId == GameIds.SCENE_DORM_STREET && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
                targetScene = GameIds.SCENE_DORM_STREET;
            else if (sum.data.currentAreaId == GameIds.SCENE_CAMPUS && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CAMPUS))
                targetScene = GameIds.SCENE_CAMPUS;
            else if (sum.data.currentAreaId.StartsWith("AREA-") && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CAMPUS))
                targetScene = GameIds.SCENE_CAMPUS;
            else if (!sum.data.hasStudentCard && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
                targetScene = GameIds.SCENE_DORM_STREET;
            else if (Application.CanStreamedLevelBeLoaded("Chapter1_FirstDay"))
                targetScene = "Chapter1_FirstDay";
            else
                targetScene = "GamePlayground";
            if (Application.CanStreamedLevelBeLoaded(targetScene))
                SceneManager.LoadScene(targetScene);
            return true;
        }

        public void ClickNewGameSlot(int slotIndex)
        {
            var sum = SaveSlotManager.InspectSlot(slotIndex);
            if (sum.status == SaveSlotStatus.Empty)
            {
                LaunchCharacterCreate(slotIndex, null);
                return;
            }

            pendingOverwriteSlotIndex = slotIndex;
            if (overwriteMessageText != null)
            {
                if (sum.status == SaveSlotStatus.Valid && sum.data != null)
                {
                    string town = GameIds.HometownDisplayName(sum.data.profile.hometown);
                    overwriteMessageText.text =
                        $"Ô {slotIndex} đang lưu lượt của \"{sum.data.profile.playerName}\" (Quê: {town}, Chương {sum.data.currentChapter}).\n\n" +
                        "Tạo nhân vật mới sẽ thay thế lượt cũ này sau khi bạn bấm Bắt đầu học kỳ.\n" +
                        "Nếu bạn hủy ở màn Tạo nhân vật, lượt cũ vẫn được giữ nguyên.";
                }
                else
                {
                    overwriteMessageText.text =
                        $"Ô {slotIndex} hiện có tệp lưu bị lỗi ({sum.errorMessage}).\n\n" +
                        "Bạn có muốn bắt đầu lượt mới để ghi đè lên ô này sau khi tạo nhân vật không?";
                }
            }

            CloseAllModals();
            if (overwriteModalRoot != null) overwriteModalRoot.SetActive(true);
            // Default focus MUST be Cancel (never default to destructive overwrite)
            if (EventSystem.current != null && overwriteCancelButton != null)
                EventSystem.current.SetSelectedGameObject(overwriteCancelButton.gameObject);
        }

        public void CancelOverwrite()
        {
            pendingOverwriteSlotIndex = -1;
            CloseAllModals();
            if (statusBannerText != null)
            {
                statusBannerText.text = "Đã hủy — giữ nguyên dữ liệu các ô lưu.";
                statusBannerText.color = UiTheme.TextMuted;
            }
        }

        public void ConfirmOverwrite()
        {
            if (pendingOverwriteSlotIndex < 1 || pendingOverwriteSlotIndex > SaveSlotManager.SlotCount)
                return;
            int target = pendingOverwriteSlotIndex;
            var existing = SaveSlotManager.InspectSlot(target);
            pendingOverwriteSlotIndex = -1;
            CloseAllModals();
            LaunchCharacterCreate(target, existing.status == SaveSlotStatus.Valid ? existing.data : null);
        }

        void LaunchCharacterCreate(int slotIndex, SaveSlotData existingSlot)
        {
            string nextGameplayScene = Application.CanStreamedLevelBeLoaded(GameIds.SCENE_HOMETOWN_STATION)
                ? GameIds.SCENE_HOMETOWN_STATION
                : (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET)
                    ? GameIds.SCENE_DORM_STREET
                    : (Application.CanStreamedLevelBeLoaded("Chapter1_FirstDay") ? "Chapter1_FirstDay" : "GamePlayground"));
            GameSession.Instance.BeginNewCharacterFlow(slotIndex, existingSlot, "MainMenu", nextGameplayScene);
            if (Application.CanStreamedLevelBeLoaded("CharacterCreate"))
                SceneManager.LoadScene("CharacterCreate");
        }

        public void OpenSettingsModal()
        {
            CloseAllModals();
            SyncSlidersFromSession();
            if (settingsModalRoot != null) settingsModalRoot.SetActive(true);
        }

        public void OpenCreditsModal()
        {
            CloseAllModals();
            if (creditsModalRoot != null) creditsModalRoot.SetActive(true);
        }

        public void CloseAllModals()
        {
            if (overwriteModalRoot != null) overwriteModalRoot.SetActive(false);
            if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
            if (creditsModalRoot != null) creditsModalRoot.SetActive(false);
        }

        public void SetAudioVolumes(float master, float music, float sfx)
        {
            suppressingSliderEvents = true;
            if (masterSlider != null) masterSlider.value = Mathf.Clamp01(master);
            if (musicSlider != null) musicSlider.value = Mathf.Clamp01(music);
            if (sfxSlider != null) sfxSlider.value = Mathf.Clamp01(sfx);
            suppressingSliderEvents = false;
            OnAudioSliderChanged();
        }

        void SyncSlidersFromSession()
        {
            var a = GameSession.Instance.AudioSettings ?? new AudioSettingsData();
            suppressingSliderEvents = true;
            if (masterSlider != null) masterSlider.value = a.masterVolume;
            if (musicSlider != null) musicSlider.value = a.musicVolume;
            if (sfxSlider != null) sfxSlider.value = a.sfxVolume;
            suppressingSliderEvents = false;
            RefreshVolumeLabels(a.masterVolume, a.musicVolume, a.sfxVolume);
        }

        void OnAudioSliderChanged()
        {
            if (suppressingSliderEvents) return;
            float m = masterSlider != null ? masterSlider.value : 0.85f;
            float mu = musicSlider != null ? musicSlider.value : 0.75f;
            float s = sfxSlider != null ? sfxSlider.value : 0.85f;
            RefreshVolumeLabels(m, mu, s);
            GameSession.Instance.UpdateAudioSettings(m, mu, s);
        }

        void RefreshVolumeLabels(float m, float mu, float s)
        {
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(m * 100f)}%";
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(mu * 100f)}%";
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(s * 100f)}%";
        }

        void ClickQuit()
        {
#if UNITY_EDITOR
            if (statusBannerText != null)
            {
                statusBannerText.text = "Đã bấm Thoát (trong bản build Windows sẽ đóng ứng dụng).";
                statusBannerText.color = UiTheme.TextMuted;
            }
#else
            Application.Quit();
#endif
        }

        static string FormatSavedTime(string utcIso)
        {
            if (string.IsNullOrEmpty(utcIso)) return "Vừa tạo";
            if (DateTime.TryParse(utcIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                return dt.ToLocalTime().ToString("dd/MM HH:mm");
            return "Vừa tạo";
        }
    }
}
