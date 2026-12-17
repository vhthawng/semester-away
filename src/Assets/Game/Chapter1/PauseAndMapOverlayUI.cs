using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Esc Pause Menu paired with the Static Zone Campus Map (spec: world-exploration).
    /// Closing the Campus Map returns cleanly to the Pause Menu while keeping gameplay paused.
    /// Hides Campus Map completely in Chapter 5 (Hometown branches).
    /// </summary>
    public sealed class PauseAndMapOverlayUI : MonoBehaviour
    {
        [System.Serializable]
        public sealed class ZoneMapNodeRefs
        {
            public string areaId;
            public Image panelBg;
            public TextMeshProUGUI badgeText;
        }

        [SerializeField] GameObject pauseModalRoot;
        [SerializeField] Button resumeButton;
        [SerializeField] Button openMapButton;
        [SerializeField] Button saveMenuButton;

        [SerializeField] GameObject mapModalRoot;
        [SerializeField] Button closeMapButton;
        [SerializeField] TextMeshProUGUI mapCurrentZoneText;
        [SerializeField] TextMeshProUGUI mapTargetZoneText;
        [SerializeField] ZoneMapNodeRefs[] mapNodes;

        [Header("Phím điều khiển")]
        [SerializeField] Button openControlsButton;
        [SerializeField] GameObject controlsModalRoot;
        [SerializeField] Button closeControlsButton;

        [SerializeField] Sprite normalTileSprite;
        [SerializeField] Sprite activeTileSprite;

        public bool IsPauseOpen => pauseModalRoot != null && pauseModalRoot.activeSelf;
        public bool IsMapOpen => mapModalRoot != null && mapModalRoot.activeSelf;
        public bool IsControlsOpen => controlsModalRoot != null && controlsModalRoot.activeSelf;

        public void WireControls(Button openBtn, GameObject controlsRoot, Button closeBtn)
        {
            openControlsButton = openBtn;
            controlsModalRoot = controlsRoot;
            closeControlsButton = closeBtn;
        }

        public void WireReferences(
            GameObject pauseRoot, Button resBtn, Button mapBtn, Button saveBtn,
            GameObject mapRoot, Button closeMapBtn, TextMeshProUGUI curTxt, TextMeshProUGUI targetTxt,
            ZoneMapNodeRefs[] nodes, Sprite normalSp, Sprite activeSp)
        {
            pauseModalRoot = pauseRoot;
            resumeButton = resBtn;
            openMapButton = mapBtn;
            saveMenuButton = saveBtn;
            mapModalRoot = mapRoot;
            closeMapButton = closeMapBtn;
            mapCurrentZoneText = curTxt;
            mapTargetZoneText = targetTxt;
            mapNodes = nodes;
            normalTileSprite = normalSp;
            activeTileSprite = activeSp;
        }

        void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(CloseAll);
            if (openMapButton != null) openMapButton.onClick.AddListener(OpenMapFromPause);
            if (saveMenuButton != null) saveMenuButton.onClick.AddListener(SaveAndReturnToMenu);
            if (closeMapButton != null) closeMapButton.onClick.AddListener(CloseMapBackToPause);
            if (openControlsButton != null) openControlsButton.onClick.AddListener(OpenControlsFromPause);
            if (closeControlsButton != null) closeControlsButton.onClick.AddListener(CloseControlsBackToPause);
            if (controlsModalRoot != null) controlsModalRoot.SetActive(false);

            UiModal.CloseOnBackdrop(pauseModalRoot, CloseAll);
            UiModal.CloseOnBackdrop(mapModalRoot, CloseMapBackToPause);
            UiModal.CloseOnBackdrop(controlsModalRoot, CloseControlsBackToPause);

            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            if (mapModalRoot != null) mapModalRoot.SetActive(false);
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (IsMapOpen)
            {
                CloseMapBackToPause();
                return;
            }
            if (IsControlsOpen)
            {
                CloseControlsBackToPause();
                return;
            }
            if (IsPauseOpen)
            {
                CloseAll();
                return;
            }
            if (InputContextManager.Current == InputContext.Exploration)
            {
                OpenPause();
            }
        }

        public void OpenPause()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool allowCampusMap = slot == null || slot.currentChapter < 5;
            if (openMapButton != null) openMapButton.gameObject.SetActive(allowCampusMap);

            if (mapModalRoot != null) mapModalRoot.SetActive(false);
            UiModal.BringToFront(pauseModalRoot);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void OpenMapFromPause()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && slot.currentChapter >= 5) return;

            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);

            // Scenes with a minimap have a single campus map: the interactive one.
            var minimap = FindAnyObjectByType<CampusMinimapHud>();
            if (minimap != null)
            {
                InputContextManager.SetContext(InputContext.Exploration);
                minimap.OpenFullMap();
                if (minimap.IsFullMapOpen) return;
            }

            UiModal.BringToFront(mapModalRoot);
            if (mapModalRoot != null) mapModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
            RefreshCampusMap();
        }

        public void CloseMapBackToPause()
        {
            if (mapModalRoot != null) mapModalRoot.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void OpenControlsFromPause()
        {
            if (controlsModalRoot == null) return;
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            UiModal.BringToFront(controlsModalRoot);
            controlsModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void CloseControlsBackToPause()
        {
            if (controlsModalRoot != null) controlsModalRoot.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void CloseAll()
        {
            if (controlsModalRoot != null) controlsModalRoot.SetActive(false);
            if (mapModalRoot != null) mapModalRoot.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Pause)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void SaveAndReturnToMenu()
        {
            GameSession.Instance.SaveCurrentSlot();
            CloseAll();
            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                SceneManager.LoadScene("MainMenu");
        }

        public void RefreshCampusMap()
        {
            var slot = GameSession.Instance.CurrentSlot;
            string currentArea = slot != null && !string.IsNullOrEmpty(slot.currentAreaId)
                ? slot.currentAreaId
                : GameIds.AREA_01;

            bool firstLessonDone = slot != null && (slot.completedQuests.Contains(GameIds.Q_01)
                || slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON));

            string targetArea = "";
            string targetSummary;
            if (firstLessonDone)
            {
                targetSummary = "Đã xong buổi học đầu tiên — nhận nhiệm vụ lặp lại tại các dấu chấm xanh trên bản đồ nhỏ.";
            }
            else
            {
                targetArea = GameIds.AREA_03;
                targetSummary = "Khu mục tiêu: AREA-03 Giảng đường Tòa B (Tìm phòng B204 cho buổi học đầu tiên)";
            }

            if (mapCurrentZoneText != null)
                mapCurrentZoneText.text = $"Vị trí hiện tại: {FormatAreaName(currentArea)}";
            if (mapTargetZoneText != null)
                mapTargetZoneText.text = targetSummary;

            if (mapNodes == null) return;
            for (int i = 0; i < mapNodes.Length; i++)
            {
                var node = mapNodes[i];
                if (node == null) continue;
                bool isCur = node.areaId == currentArea;
                bool isTgt = !string.IsNullOrEmpty(targetArea) && node.areaId == targetArea;

                if (node.panelBg != null)
                    node.panelBg.sprite = (isCur || isTgt) && activeTileSprite != null ? activeTileSprite : normalTileSprite;

                if (node.badgeText != null)
                {
                    if (isCur && isTgt) node.badgeText.text = "[Đang ở đây · Mục tiêu]";
                    else if (isCur) node.badgeText.text = "[Đang ở đây]";
                    else if (isTgt) node.badgeText.text = "[Mục tiêu]";
                    else node.badgeText.text = "Khuôn viên KHTN";
                }
            }
        }

        static string FormatAreaName(string areaId) => areaId switch
        {
            GameIds.AREA_01 => "AREA-01 · Cổng & Sân trước",
            GameIds.AREA_02 => "AREA-02 · Sân / Hành lang giữa",
            GameIds.AREA_03 => "AREA-03 · Hành lang & Giảng đường",
            GameIds.AREA_04 => "AREA-04 · Thư viện",
            GameIds.AREA_05 => "AREA-05 · Căng tin",
            _ => areaId
        };
    }
}
