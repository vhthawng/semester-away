using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Quests;
using UnityEngine;

namespace HocKyDauTien.Game.Library
{
    /// <summary>
    /// Interactable hotspot inside Thư viện KHTN (Quầy Thủ thư, Kệ sách Dewey, Bàn tự học Laptop, Máy tính ĐKTC).
    /// </summary>
    public sealed class LibraryInteractableStation : MonoBehaviour, IInteractable
    {
        [SerializeField] string stationId = "LIB_STATION";
        [SerializeField] string promptTitle = "Tương tác";
        [SerializeField] LibraryStationKind kind = LibraryStationKind.Bookshelf;
        [SerializeField] int topicIndex = -1;
        [SerializeField] LibraryInteriorController controller;
        [SerializeField] GameObject highlightMarker;

        Vector3 markerBasePos;

        public string InteractableId => stationId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public LibraryStationKind Kind => kind;
        public int TopicIndex => topicIndex;

        public string PromptLabel
        {
            get
            {
                if (kind == LibraryStationKind.LibrarianCounter)
                    return "Hỏi Cô Thủ Thư mã kệ ôn bài (E / Click)";
                if (kind == LibraryStationKind.Bookshelf)
                    return $"{promptTitle} — Lấy sách (E / Click)";
                if (kind == LibraryStationKind.StudyLaptopTable)
                {
                    if (controller != null && controller.IsCarryingBook)
                        return "Ngồi bàn laptop bắt đầu học RQ-01 (E / Click)";
                    return "Bàn tự học trống (Cần lấy sách trước)";
                }
                if (kind == LibraryStationKind.CourseRegPc)
                {
                    var mgr = RepeatableQuestManager.Instance;
                    if (mgr != null && mgr.IsOnCooldown(GameIds.RQ_04))
                        return $"Máy tính ĐKTC (Hồi chiêu {RepeatableQuestManager.FormatCooldown(mgr.GetRemainingCooldown(GameIds.RQ_04))})";
                    return "Máy tính Đăng Ký Tín Chỉ · RQ-04 (E / Click)";
                }
                return $"{promptTitle} (E / Click)";
            }
        }

        public void Configure(
            string id,
            string title,
            LibraryStationKind stationKind,
            int topicIdx,
            LibraryInteriorController ctrl,
            GameObject targetMarker = null)
        {
            stationId = id;
            promptTitle = title;
            kind = stationKind;
            topicIndex = topicIdx;
            controller = ctrl;
            highlightMarker = targetMarker;
            if (highlightMarker != null)
                markerBasePos = highlightMarker.transform.localPosition;
        }

        public void SetTargetHighlight(bool active)
        {
            if (highlightMarker != null)
                highlightMarker.SetActive(active);
        }

        void Awake()
        {
            if (highlightMarker != null)
                markerBasePos = highlightMarker.transform.localPosition;
        }

        void Update()
        {
            if (highlightMarker != null && highlightMarker.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.12f;
                highlightMarker.transform.localPosition = markerBasePos + new Vector3(0f, bob, 0f);
            }
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = GetComponentInParent<LibraryInteriorController>();
            controller?.HandleStationInteract(this, player);
        }
    }
}
