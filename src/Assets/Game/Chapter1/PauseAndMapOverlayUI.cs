using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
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

        [SerializeField] Sprite normalTileSprite;
        [SerializeField] Sprite activeTileSprite;

        public bool IsPauseOpen => pauseModalRoot != null && pauseModalRoot.activeSelf;
        public bool IsMapOpen => mapModalRoot != null && mapModalRoot.activeSelf;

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
            if (pauseModalRoot != null) pauseModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void OpenMapFromPause()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && slot.currentChapter >= 5) return;

            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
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

        public void CloseAll()
        {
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

            bool q1Done = slot != null && slot.completedQuests.Contains(GameIds.Q_01);
            bool q2Done = slot != null && slot.completedQuests.Contains(GameIds.Q_02);
            bool knowsRoom = slot != null && (slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204)
                || slot.storyFlags.Contains(GameIds.FLAG_READ_SCHEDULE_BOARD) || q2Done);

            string targetArea = "";
            string targetSummary;
            if (slot != null && slot.currentChapter >= 2)
            {
                targetArea = GameIds.AREA_06;
                targetSummary = "Khu mục tiêu: AREA-06 Quán nước / Khu sinh hoạt (Chương 2)";
            }
            else if (q1Done && q2Done)
            {
                targetArea = GameIds.AREA_01;
                targetSummary = "Khu mục tiêu: AREA-01 Cổng & Sân (Mốc sang Chương 2)";
            }
            else if (!q1Done && knowsRoom)
            {
                targetArea = GameIds.AREA_03;
                targetSummary = "Khu mục tiêu: AREA-03 Giảng đường (Tìm phòng B204)";
            }
            else if (!q2Done && q1Done)
            {
                targetArea = GameIds.AREA_01;
                targetSummary = "Khu mục tiêu: AREA-01 Cổng & Sân (Gặp bạn cùng lớp Vy)";
            }
            else
            {
                targetSummary = "Mục tiêu chưa chốt một khu — Hỏi Vy hoặc xem Bảng Lịch Học tại AREA-01";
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
            GameIds.AREA_06 => "AREA-06 · Khu sinh hoạt CLB",
            _ => areaId
        };
    }
}
