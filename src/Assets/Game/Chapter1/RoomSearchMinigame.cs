using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// MG-03 Room Search controller inside AREA-03 corridor.
    /// Zero countdown timer, zero penalty/fail state; shows readable inline feedback on wrong door
    /// and completes MG-03/Q-01 cleanly when entering B204.
    /// </summary>
    public sealed class RoomSearchMinigame : MonoBehaviour
    {
        [SerializeField] Chapter1Controller chapterController;
        [SerializeField] MinigameHintController hintController;
        [SerializeField] GameObject feedbackBannerRoot;
        [SerializeField] TextMeshProUGUI feedbackBannerText;

        int currentFloor = 1;
        int wrongAttempts;
        string lastWrongRoom = "";

        public int CurrentFloor => currentFloor;
        public int WrongAttempts => wrongAttempts;
        public string LastFeedbackText => feedbackBannerText != null ? feedbackBannerText.text : "";
        public bool IsFeedbackVisible => feedbackBannerRoot != null && feedbackBannerRoot.activeSelf;

        public void WireReferences(Chapter1Controller ch1, MinigameHintController hints,
            GameObject bannerRoot, TextMeshProUGUI bannerTxt)
        {
            chapterController = ch1;
            hintController = hints;
            feedbackBannerRoot = bannerRoot;
            feedbackBannerText = bannerTxt;
        }

        void Awake()
        {
            HideFeedback();
        }

        public void EnterCorridorState(int floorNumber = 1)
        {
            currentFloor = Mathf.Clamp(floorNumber, 1, 3);
            HideFeedback();
            if (hintController != null)
            {
                bool knowsRoom = chapterController != null && chapterController.KnowsRoomB204();
                string roomHint = knowsRoom
                    ? $"Bạn đang ở <b>Tầng {currentFloor} — Tòa B</b>. Lớp đầu tiên ở <b>Phòng B204 (Tầng 2)</b>."
                    : $"Bạn đang ở <b>Tầng {currentFloor} — Tòa B</b>. Mở <b>Điện thoại (P)</b> xem Lịch học hoặc hỏi <b>Vy</b> để biết đúng tầng & số phòng.";

                hintController.ConfigureContent(
                    $"Gợi ý MG-03: Tìm phòng (Tầng {currentFloor}/3)",
                    $"{roomHint}\n\n• Các phòng Tầng 1 mang số <b>B1xx</b>, Tầng 2 mang số <b>B2xx</b>, Tầng 3 mang số <b>B3xx</b>.\n• Dùng <b>Cầu thang</b> ở hai đầu hành lang để lên/xuống tầng.\n• Nhấn <b>E</b> trước cửa phòng để kiểm tra hoặc bước vào (không giới hạn thời gian).");
                hintController.SetHudVisible(true);
            }
        }

        public void ExitCorridorState()
        {
            HideFeedback();
            if (hintController != null)
            {
                hintController.CloseHint();
                hintController.SetHudVisible(false);
            }
        }

        public void HideFeedback()
        {
            if (feedbackBannerRoot != null)
                feedbackBannerRoot.SetActive(false);
        }

        public void TryEnterDoor(ClassroomDoorInteractable door, PlayerExplorer player)
        {
            if (door == null) return;

            if (door.IsTargetRoom || door.RoomCode == "B204")
            {
                HideFeedback();
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null && !slot.wonMinigames.Contains(GameIds.MG_03))
                {
                    slot.wonMinigames.Add(GameIds.MG_03);
                    GameSession.Instance.SaveCurrentSlot();
                }

                if (chapterController == null) chapterController = FindAnyObjectByType<Chapter1Controller>();
                if (chapterController != null)
                    chapterController.EnterClassroomB204(player);
                return;
            }

            wrongAttempts++;
            lastWrongRoom = door.RoomCode;
            door.HighlightWrongAttempt();

            string floorTip = currentFloor == 1
                ? "Đây là Tầng 1 — hãy lên cầu thang sang Tầng 2 để tìm phòng B204!"
                : (currentFloor == 3
                    ? "Đây là Tầng 3 — phòng B204 nằm ở Tầng 2, hãy đi cầu thang xuống dưới!"
                    : "Đúng Tầng 2 rồi — hãy kiểm tra các cửa còn lại để tìm đúng phòng B204!");

            string hintLine = chapterController != null && chapterController.KnowsRoomB204()
                ? $"Phòng {door.RoomCode} chưa phải lớp của mình. {floorTip}"
                : $"Đây là phòng {door.RoomCode} (Tầng {currentFloor}). Mở Điện thoại [P] xem Lịch học hoặc hỏi Vy để biết đúng số phòng nhé!";

            if (feedbackBannerText != null) feedbackBannerText.text = hintLine;
            if (feedbackBannerRoot != null) feedbackBannerRoot.SetActive(true);
        }
    }
}
