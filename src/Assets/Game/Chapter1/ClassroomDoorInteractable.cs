using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.FinalExam;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Interactive classroom door in AREA-03 corridor with clear navy number plaque
    /// and persistent wrong-check marker (both symbol and text border).
    /// </summary>
    public sealed class ClassroomDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string roomCode = "B102";
        [SerializeField] bool isTargetRoom;
        [SerializeField] TextMeshPro plaqueText;
        [SerializeField] SpriteRenderer plaqueBgRenderer;
        [SerializeField] GameObject wrongMarkerRoot;
        [SerializeField] RoomSearchMinigame minigame;

        bool triedWrong;

        public string RoomCode => roomCode;
        public bool IsTargetRoom => isTargetRoom;
        public bool HasTriedWrong => triedWrong;
        public string InteractableId => $"DOOR_{roomCode}";
        public string DisplayName => $"Phòng {roomCode}";
        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (isTargetRoom && slot != null && slot.IsFinalExamUnlocked)
                {
                    if (slot.examStageCompleted == 0) return $"Vào phòng thi {roomCode} — Môn 1: Lý thuyết (E)";
                    if (slot.examStageCompleted == 1) return $"Vào phòng thi {roomCode} — Môn 2: Tự luận (E)";
                }
                return $"Kiểm tra / Vào phòng {roomCode}";
            }
        }
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled;

        public void Configure(string code, bool targetRoom, TextMeshPro plaque, SpriteRenderer plaqueBg,
            GameObject wrongMarker, RoomSearchMinigame mg)
        {
            roomCode = code;
            isTargetRoom = targetRoom;
            plaqueText = plaque;
            plaqueBgRenderer = plaqueBg;
            wrongMarkerRoot = wrongMarker;
            minigame = mg;
            RefreshVisualState();
        }

        void Start() => RefreshVisualState();

        public void HighlightWrongAttempt()
        {
            triedWrong = true;
            RefreshVisualState();
        }

        public void ResetVisualState()
        {
            triedWrong = false;
            RefreshVisualState();
        }

        void RefreshVisualState()
        {
            if (plaqueText != null)
                plaqueText.text = triedWrong ? $"x {roomCode}" : roomCode;
            if (plaqueBgRenderer != null)
                plaqueBgRenderer.color = triedWrong ? new Color(0.68f, 0.20f, 0.16f, 0.92f) : new Color(0f, 0f, 0f, 0f);
            if (wrongMarkerRoot != null)
                wrongMarkerRoot.SetActive(triedWrong);
        }

        public void Interact(PlayerExplorer player)
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (isTargetRoom && slot != null && slot.IsFinalExamUnlocked)
            {
                FinalExamManager.EnsureInstance().TryStartNextClassroomExam();
                return;
            }

            if (minigame == null) minigame = FindAnyObjectByType<RoomSearchMinigame>();
            if (minigame != null)
                minigame.TryEnterDoor(this, player);
        }
    }
}
