using HocKyDauTien.Game.Core;
using System;
using System.Collections.Generic;
using System.Text;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Phone app "Việc làm thêm": read-only list of the 12 repeatable quests grouped by mechanic,
    /// with live status (Sẵn sàng / Hồi mm:ss / Khóa + lý do), filters, a low-stat suggestion line,
    /// and a detail page whose "Dẫn đường" button toggles <see cref="QuestGuidance"/>.
    /// Never starts a minigame or touches stats/cooldowns.
    /// </summary>
    public sealed class PhoneJobsAppUI : MonoBehaviour
    {
        public enum JobStatus { Ready, Cooldown, Locked }

        public enum JobFilter { All = 0, Ready = 1, Stamina = 2, Sanity = 3, Knowledge = 4 }

        static readonly string[] FilterLabels = { "Tất cả", "Sẵn sàng", "Hồi Thể lực", "Hồi Tinh thần", "Tăng Kiến thức" };
        const float LowStatThreshold = 30f;
        const float RefreshInterval = 0.5f;

        static readonly Color ReadyColor = new Color(0.22f, 0.70f, 0.36f, 1f);
        static readonly Color CooldownColor = new Color(0.58f, 0.60f, 0.64f, 1f);
        static readonly Color LockedColor = new Color(0.82f, 0.26f, 0.22f, 1f);
        static readonly Color GuidedColor = new Color(1.0f, 0.80f, 0.12f, 1f);
        static readonly Color ChipOn = new Color(0.20f, 0.36f, 0.62f, 1f);
        static readonly Color ChipOff = new Color(0.90f, 0.91f, 0.94f, 1f);
        static readonly Color InkDark = new Color(0.13f, 0.14f, 0.18f, 1f);
        static readonly Color InkMuted = new Color(0.40f, 0.42f, 0.48f, 1f);

        [Header("List")]
        [SerializeField] GameObject listRoot;
        [SerializeField] RectTransform listContent;
        [SerializeField] TextMeshProUGUI suggestionText;
        [SerializeField] Button[] filterButtons;

        [Header("Detail")]
        [SerializeField] GameObject detailRoot;
        [SerializeField] TextMeshProUGUI detailTitle;
        [SerializeField] TextMeshProUGUI detailLocation;
        [SerializeField] TextMeshProUGUI detailBody;
        [SerializeField] Button guideButton;
        [SerializeField] Image guideButtonBg;
        [SerializeField] TextMeshProUGUI guideButtonLabel;

        [Header("Style")]
        [SerializeField] TMP_FontAsset bodyFont;
        [SerializeField] TMP_FontAsset boldFont;
        [SerializeField] Sprite roundedSprite;

        sealed class Row
        {
            public string questId;
            public GameObject root;
            public Image dot;
            public TextMeshProUGUI name;
            public TextMeshProUGUI sub;
        }

        readonly List<Row> rows = new List<Row>();
        readonly List<Row> finalExamRows = new List<Row>();
        GameObject finalExamHeaderGo;
        readonly List<GameObject> groupHeaders = new List<GameObject>();

        static readonly (string id, string title, string location, string desc)[] FinalExamTasks =
        {
            ("FE_NIGHT_HEIST", "Canh Đêm: Đột nhập lấy đề thi", "Tòa Nhà Điều Hành (chỉ mở Canh Đêm)",
                "• Khi trời chuyển Canh Đêm, đến Tòa Nhà Điều Hành (khu vực Thẻ SV) có dấu [!] vàng bấm [E].\n• Màn 1: Kết hợp cả 3 bằng chứng để mở đúng 1/5 ổ khóa (25 giây · 2 lần thử).\n• Màn 2 (7 phút): Bấm [E] gần vật cản để trốn vào hẳn (bấm [E] để ra), giữ [E] 1.6s lấy đề bên phải rồi quay lại cửa gỗ bên trái giữ [E] 2 giây để thoát!\n• THẮNG: Knowledge nhảy thẳng lên 300 + Buff +20% tốc độ thi cuối kỳ!\n• BỊ BẮT: Mất toàn bộ Knowledge (về 0) & mất 1/2 số Xu!"),
            ("FE_STUDY", "Ôn thi cuối kỳ (Bắt buộc)", "Bàn học Phòng trọ P.204",
                "• Về Phòng trọ P.204, đến Bàn học có dấu [!] vàng bấm [E].\n• Bấm [SPACE] ôn bài tới 100%, cân đối [1] Cà phê sữa đá và [2] Bình Trà nóng để giữ tỉnh táo!"),
            ("FE_PHOTO", "Săn Tài liệu Tiệm Photocopy", "Tiệm Photocopy Thời Đại (trái bến xe buýt)",
                "• Tới Tiệm Photocopy Thời Đại có dấu [!] vàng bấm [E].\n• Bắn bóng ghép 3+ quả cùng màu, đạt 10.000 điểm nhận +1 Bản Tài liệu (+30% tốc độ Chặng 1 & 2; không áp dụng cho Thể chất)."),
            ("FE_STAGE1", "Thi Chặng 1: Lý thuyết (Tòa B)", "Cổng Tòa B / Phòng B204",
                "• Sau khi đã ôn bài tại P.204, đến cổng Tòa B có dấu [!] vàng bấm [E].\n• Giữ [SPACE] tra AI khi thầy viết bảng, thả tay ngay khi thầy quay xuống! (Tối đa 1 lượt thi/ngày)."),
            ("FE_STAGE2", "Thi Chặng 2: Truyền phao cứu bạn", "Cổng Tòa B / Phòng B204",
                "• Sau khi qua Chặng 1 và ngủ qua ngày mới, quay lại cổng Tòa B bấm [E].\n• Giữ [SPACE]/[E] truyền đủ 6/6 tờ phao, bấm [C] Ho chiến thuật để đánh lạc hướng thầy!"),
            ("FE_STAGE3", "Thi Chặng 3: Thể chất (Điểm tối đa)", "Nhà Thể Dục KHTN",
                "• Sau khi qua Chặng 2 và ngủ qua ngày mới, ra Nhà Thể Dục có dấu [!] vàng.\n• Chơi 1 môn bất kỳ (Penalty / Bóng rổ / Aerobic) và đạt mức điểm tối đa để hoàn thành kỳ thi!"),
            ("FE_PACK", "Gấp đồ vào Vali về quê", "Bàn học Phòng trọ P.204",
                "• Sau khi qua đủ 3 chặng thi, về Bàn học Phòng trọ P.204 có dấu [!] vàng bấm [E].\n• Điều khiển nhân vật đi lấy 4 món đồ quanh phòng bỏ vào Vali về quê đoàn tụ!"),
        };

        static bool IsFinalExamTaskId(string id) => !string.IsNullOrEmpty(id) && id.StartsWith("FE_");
        JobFilter filter = JobFilter.All;
        string selectedQuestId;
        float refreshTimer;
        bool built;

        /// <summary>Raised when "Dẫn đường" starts guidance so the phone can close.</summary>
        public event Action OnGuidanceStarted;

        public bool IsDetailVisible => detailRoot != null && detailRoot.activeSelf;
        public string SelectedQuestId => selectedQuestId;
        public JobFilter CurrentFilter => filter;
        public string SuggestionText => suggestionText != null && suggestionText.gameObject.activeSelf ? suggestionText.text : "";
        public string DetailBodyText => detailBody != null ? detailBody.text : "";
        public int RowCount => rows.Count;

        public void WireReferences(
            GameObject list, RectTransform content, TextMeshProUGUI suggestion, Button[] filters,
            GameObject detail, TextMeshProUGUI title, TextMeshProUGUI location, TextMeshProUGUI body,
            Button guideBtn, Image guideBg, TextMeshProUGUI guideLbl,
            TMP_FontAsset font, TMP_FontAsset fontBold, Sprite rounded)
        {
            listRoot = list;
            listContent = content;
            suggestionText = suggestion;
            filterButtons = filters;
            detailRoot = detail;
            detailTitle = title;
            detailLocation = location;
            detailBody = body;
            guideButton = guideBtn;
            guideButtonBg = guideBg;
            guideButtonLabel = guideLbl;
            bodyFont = font;
            boldFont = fontBold;
            roundedSprite = rounded;
        }

        public static string FilterLabel(int index) => index >= 0 && index < FilterLabels.Length ? FilterLabels[index] : "";

        void Awake()
        {
            if (filterButtons != null)
            {
                for (int i = 0; i < filterButtons.Length; i++)
                {
                    int idx = i;
                    if (filterButtons[i] != null) filterButtons[i].onClick.AddListener(() => SetFilter((JobFilter)idx));
                }
            }
            if (guideButton != null) guideButton.onClick.AddListener(PressGuide);
            EnsureBuilt();
        }

        void OnEnable() => QuestGuidance.OnGuidanceChanged += HandleGuidanceChanged;
        void OnDisable() => QuestGuidance.OnGuidanceChanged -= HandleGuidanceChanged;

        void Update()
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = RefreshInterval;
            Refresh();
        }

        /// <summary>Shows the list screen (called when the app opens).</summary>
        public void ShowList()
        {
            EnsureBuilt();
            selectedQuestId = null;
            if (detailRoot != null) detailRoot.SetActive(false);
            if (listRoot != null) listRoot.SetActive(true);
            Refresh();
        }

        public void ShowDetail(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            selectedQuestId = questId;
            if (listRoot != null) listRoot.SetActive(false);
            if (detailRoot != null) detailRoot.SetActive(true);
            Refresh();
        }

        /// <summary>Back inside the app: detail → list. Returns false when already on the list.</summary>
        public bool Back()
        {
            if (!IsDetailVisible) return false;
            ShowList();
            return true;
        }

        public void SetFilter(JobFilter newFilter)
        {
            filter = newFilter;
            Refresh();
        }

        public void PressGuide()
        {
            if (string.IsNullOrEmpty(selectedQuestId)) return;
            var guidance = QuestGuidance.EnsureInstance();
            guidance.ToggleGuidance(selectedQuestId);
            Refresh();
            if (guidance.IsGuiding) OnGuidanceStarted?.Invoke();
        }

        public bool IsRowVisible(string questId)
        {
            var row = rows.Find(r => r.questId == questId);
            return row != null && row.root.activeSelf;
        }

        public string GetRowStatusText(string questId)
        {
            var row = rows.Find(r => r.questId == questId);
            return row != null && row.sub != null ? row.sub.text : "";
        }

        public int VisibleRowCount()
        {
            int n = 0;
            foreach (var r in rows) if (r.root.activeSelf) n++;
            return n;
        }

        /// <summary>Status of one quest, matching the rules of RepeatableQuestManager.CanStartQuest.</summary>
        public static JobStatus EvaluateStatus(string questId, out string shortText, out string fullReason)
        {
            var manager = RepeatableQuestManager.EnsureInstance();
            var data = RepeatableQuestCatalog.GetQuest(questId);
            float cd = manager.GetRemainingCooldown(questId);
            if (cd > 0.01f)
            {
                shortText = "Hồi " + RepeatableQuestManager.FormatCooldown(cd);
                fullReason = $"Đang hồi chiêu, còn {RepeatableQuestManager.FormatCooldown(cd)}.";
                return JobStatus.Cooldown;
            }

            if (manager.CanStartQuest(questId, out fullReason))
            {
                shortText = "Sẵn sàng";
                return JobStatus.Ready;
            }

            var stats = PlayerStatsManager.Instance;
            var cycle = DayCycleManager.Instance;
            if (cycle != null && cycle.MustReturnHomeToSleep) shortText = "Khóa · Quá giờ, về ngủ";
            else if (stats != null && stats.IsOverthinking && data != null && data.rewardSanity <= 0f) shortText = "Khóa · Overthinking";
            else if (stats != null && data != null && stats.Stamina < data.staminaCost) shortText = "Khóa · Thiếu Thể lực";
            else shortText = "Khóa";
            return JobStatus.Locked;
        }

        void HandleGuidanceChanged(string _) => Refresh();

        void EnsureBuilt()
        {
            if (built || listContent == null) return;
            built = true;

            // Highlighted top group for Final Exam Week (shown automatically once 300 Knowledge is reached!)
            var feHdr = UiFactory.CreateText("Group_FinalExam", listContent, "TUẦN THI CUỐI KỲ (NHIỆM VỤ CHÍNH)", boldFont, 12.5f, new Color(0.76f, 0.44f, 0.05f, 1f),
                TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            feHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            finalExamHeaderGo = feHdr.gameObject;
            foreach (var fe in FinalExamTasks)
                finalExamRows.Add(CreateFinalExamRow(fe.id, fe.title));

            var groups = new[]
            {
                (RepeatableQuestMechanicGroup.TimingRhythm, "NHỊP ĐIỆU"),
                (RepeatableQuestMechanicGroup.PhysicsMovement, "VẬN ĐỘNG"),
                (RepeatableQuestMechanicGroup.ManagementPuzzle, "GIẢI ĐỐ"),
            };

            foreach (var (group, label) in groups)
            {
                var header = UiFactory.CreateText("Group_" + group, listContent, label, boldFont, 12f, InkMuted,
                    TextAlignmentOptions.BottomLeft, FontStyles.Bold);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                groupHeaders.Add(header.gameObject);

                foreach (var id in RepeatableQuestGuideTable.QuestIds)
                {
                    var data = RepeatableQuestCatalog.GetQuest(id);
                    if (data == null || data.mechanicGroup != group) continue;
                    rows.Add(CreateRow(id, data));
                }
            }
        }

        Row CreateRow(string questId, RepeatableQuestDataSO data)
        {
            var bg = UiFactory.CreatePanel("Job_" + questId, listContent, Color.white, roundedSprite, true);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.93f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.89f, 0.97f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => ShowDetail(questId));

            var dot = UiFactory.CreatePanel("StatusDot", bg.transform, ReadyColor, roundedSprite, false);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.pivot = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            dot.rectTransform.sizeDelta = new Vector2(12f, 12f);

            var name = UiFactory.CreateText("Name", bg.transform, data.displayName, boldFont, 14.5f, InkDark,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.anchoredPosition = new Vector2(34f, -6f);
            name.rectTransform.sizeDelta = new Vector2(-44f, 20f);
            name.raycastTarget = false;

            var sub = UiFactory.CreateText("Sub", bg.transform, "", bodyFont, 11.5f, InkMuted, TextAlignmentOptions.BottomLeft);
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0f);
            sub.rectTransform.pivot = new Vector2(0f, 0f);
            sub.rectTransform.anchoredPosition = new Vector2(34f, 6f);
            sub.rectTransform.sizeDelta = new Vector2(-44f, 18f);
            sub.raycastTarget = false;

            return new Row { questId = questId, root = bg.gameObject, dot = dot, name = name, sub = sub };
        }

        Row CreateFinalExamRow(string taskId, string title)
        {
            var bg = UiFactory.CreatePanel("Job_" + taskId, listContent, new Color(1f, 0.97f, 0.88f, 1f), roundedSprite, true);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => ShowDetail(taskId));

            var dot = UiFactory.CreatePanel("StatusDot", bg.transform, GuidedColor, roundedSprite, false);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.pivot = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            dot.rectTransform.sizeDelta = new Vector2(12f, 12f);

            var name = UiFactory.CreateText("Name", bg.transform, title, boldFont, 14.5f, InkDark,
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.anchoredPosition = new Vector2(34f, -6f);
            name.rectTransform.sizeDelta = new Vector2(-44f, 20f);
            name.raycastTarget = false;

            var sub = UiFactory.CreateText("Sub", bg.transform, "", bodyFont, 11.5f, InkMuted, TextAlignmentOptions.BottomLeft);
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0f);
            sub.rectTransform.pivot = new Vector2(0f, 0f);
            sub.rectTransform.anchoredPosition = new Vector2(34f, 6f);
            sub.rectTransform.sizeDelta = new Vector2(-44f, 18f);
            sub.raycastTarget = false;

            return new Row { questId = taskId, root = bg.gameObject, dot = dot, name = name, sub = sub };
        }

        void RefreshFinalExamRows()
        {
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            bool unlocked = slot != null && slot.IsFinalExamUnlocked;
            var shift = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentShift : (slot != null ? slot.CurrentShift : DayShiftId.Morning);
            bool showHeistRow = slot != null && (shift == DayShiftId.Night || slot.examHeistCompleted || unlocked);
            if (finalExamHeaderGo != null) finalExamHeaderGo.SetActive(unlocked || showHeistRow);
            int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
            bool hasTurn = slot != null && slot.lastExamAttemptDay != today;

            for (int i = 0; i < finalExamRows.Count; i++)
            {
                var row = finalExamRows[i];
                var info = FinalExamTasks[i];
                bool showThis = info.id == "FE_NIGHT_HEIST" ? showHeistRow : unlocked;
                row.root.SetActive(showThis);
                if (!showThis) continue;
                EvaluateFinalExamTask(slot, info.id, hasTurn, out string statusTxt, out Color dotCol);
                if (row.dot != null) row.dot.color = dotCol;
                if (row.sub != null) row.sub.text = $"{statusTxt} · {info.location}";
            }
        }

        static void EvaluateFinalExamTask(SaveSlotData slot, string taskId, bool hasTurn, out string statusTxt, out Color dotCol)
        {
            if (slot == null) { statusTxt = "Khóa"; dotCol = LockedColor; return; }
            switch (taskId)
            {
                case "FE_NIGHT_HEIST":
                {
                    int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : Mathf.Max(1, slot.dayIndex);
                    var shift = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentShift : slot.CurrentShift;
                    if (slot.examHeistCompleted) { statusTxt = "[ĐÃ XONG] (+20% Tốc độ thi)"; dotCol = ReadyColor; }
                    else if (slot.examStageCompleted >= 2) { statusTxt = "Không còn cần thiết"; dotCol = CooldownColor; }
                    else if (shift != DayShiftId.Night) { statusTxt = "Chỉ mở vào Canh Đêm"; dotCol = LockedColor; }
                    else if (slot.lastExamHeistAttemptDay == today) { statusTxt = "Hẹn Canh Đêm ngày mai"; dotCol = CooldownColor; }
                    else { statusTxt = "Sẵn sàng [!] (Rủi ro cao!)"; dotCol = GuidedColor; }
                    break;
                }
                case "FE_STUDY":
                    if (slot.examStudiedAtDorm) { statusTxt = "[ĐÃ XONG]"; dotCol = ReadyColor; }
                    else { statusTxt = "Sẵn sàng [!]"; dotCol = GuidedColor; }
                    break;
                case "FE_PHOTO":
                    if (slot.examStageCompleted >= 2) { statusTxt = "Không áp dụng cho Thể chất"; dotCol = CooldownColor; }
                    else if (slot.examDocCount >= slot.RemainingDocumentExams) { statusTxt = $"Đã đủ ({slot.examDocCount} bản)"; dotCol = ReadyColor; }
                    else { statusTxt = $"Sẵn sàng [!] ({slot.examDocCount} bản)"; dotCol = GuidedColor; }
                    break;
                case "FE_STAGE1":
                    if (slot.examStageCompleted >= 1) { statusTxt = "[ĐÃ QUA]"; dotCol = ReadyColor; }
                    else if (!slot.examStudiedAtDorm) { statusTxt = "Khóa (Cần ôn bài P.204)"; dotCol = LockedColor; }
                    else if (!hasTurn) { statusTxt = "Chờ ngày mai (hết lượt hôm nay)"; dotCol = CooldownColor; }
                    else { statusTxt = "Sẵn sàng [!]"; dotCol = GuidedColor; }
                    break;
                case "FE_STAGE2":
                    if (slot.examStageCompleted >= 2) { statusTxt = "[ĐÃ QUA]"; dotCol = ReadyColor; }
                    else if (slot.examStageCompleted < 1) { statusTxt = "Khóa (Qua Chặng 1 trước)"; dotCol = LockedColor; }
                    else if (!hasTurn) { statusTxt = "Chờ ngày mai (hết lượt hôm nay)"; dotCol = CooldownColor; }
                    else { statusTxt = "Sẵn sàng [!]"; dotCol = GuidedColor; }
                    break;
                case "FE_STAGE3":
                    if (slot.examStageCompleted >= 3) { statusTxt = "[ĐÃ QUA]"; dotCol = ReadyColor; }
                    else if (slot.examStageCompleted < 2) { statusTxt = "Khóa (Qua Chặng 2 trước)"; dotCol = LockedColor; }
                    else if (!hasTurn) { statusTxt = "Chờ ngày mai (hết lượt hôm nay)"; dotCol = CooldownColor; }
                    else { statusTxt = "Sẵn sàng [!]"; dotCol = GuidedColor; }
                    break;
                default: // FE_PACK
                    if (slot.examPackingCompleted) { statusTxt = "[ĐÃ XONG]"; dotCol = ReadyColor; }
                    else if (slot.examStageCompleted < 3) { statusTxt = "Khóa (Qua đủ 3 chặng trước)"; dotCol = LockedColor; }
                    else { statusTxt = "Sẵn sàng [!]"; dotCol = GuidedColor; }
                    break;
            }
        }

        void Refresh()
        {
            EnsureBuilt();
            RefreshFilterChips();
            RefreshSuggestion();
            RefreshFinalExamRows();

            string activeScene = SceneManager.GetActiveScene().name;
            foreach (var row in rows)
            {
                var data = RepeatableQuestCatalog.GetQuest(row.questId);
                var status = EvaluateStatus(row.questId, out string shortText, out _);
                RepeatableQuestGuideTable.TryGet(row.questId, out var entry);
                bool otherScene = entry.sceneName != activeScene;
                bool guided = QuestGuidance.IsGuidingQuest(row.questId);

                row.root.SetActive(PassesFilter(data, status));
                if (row.dot != null)
                    row.dot.color = guided ? GuidedColor : status switch
                    {
                        JobStatus.Ready => ReadyColor,
                        JobStatus.Cooldown => CooldownColor,
                        _ => LockedColor
                    };
                if (row.sub != null)
                {
                    string where = otherScene ? $"{entry.locationName} · {entry.AreaLabel} (đi VinBus 08)" : entry.locationName;
                    row.sub.text = guided ? $"Đang dẫn đường · {where}" : $"{shortText} · {where}";
                }
            }

            // Hide group headers whose rows are all filtered out.
            int rowIdx = 0;
            for (int g = 0; g < groupHeaders.Count; g++)
            {
                bool any = false;
                int start = groupHeaders[g].transform.GetSiblingIndex();
                int end = g + 1 < groupHeaders.Count ? groupHeaders[g + 1].transform.GetSiblingIndex() : int.MaxValue;
                for (; rowIdx < rows.Count; rowIdx++)
                {
                    int sib = rows[rowIdx].root.transform.GetSiblingIndex();
                    if (sib < start) continue;
                    if (sib >= end) break;
                    any |= rows[rowIdx].root.activeSelf;
                }
                groupHeaders[g].SetActive(any);
            }

            if (IsDetailVisible) RefreshDetail();
        }

        bool PassesFilter(RepeatableQuestDataSO data, JobStatus status)
        {
            if (data == null) return false;
            return filter switch
            {
                JobFilter.Ready => status == JobStatus.Ready,
                JobFilter.Stamina => data.rewardStamina > 0f || data.rewardMaxStaminaBonus > 0f,
                JobFilter.Sanity => data.rewardSanity > 0f,
                JobFilter.Knowledge => data.rewardKnowledge > 0,
                _ => true
            };
        }

        void RefreshFilterChips()
        {
            if (filterButtons == null) return;
            for (int i = 0; i < filterButtons.Length; i++)
            {
                var b = filterButtons[i];
                if (b == null) continue;
                bool on = i == (int)filter;
                if (b.targetGraphic is Image img) img.color = on ? ChipOn : ChipOff;
                var lbl = b.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.color = on ? Color.white : InkDark;
            }
        }

        void RefreshSuggestion()
        {
            if (suggestionText == null) return;
            string text = BuildSuggestion();
            suggestionText.text = text;
            suggestionText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Low Sanity (or Overthinking) suggests a Sanity quest; low Stamina a Stamina quest.</summary>
        public static string BuildSuggestion()
        {
            var guideSlot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            string guideId = Story.FirstDayGuide.SuggestedQuestId(guideSlot);
            if (guideId != null)
            {
                var guided = RepeatableQuestCatalog.GetQuest(guideId);
                return "Nên làm hôm nay: " + (guided != null ? guided.displayName : guideId);
            }

            var stats = PlayerStatsManager.Instance;
            if (stats == null || !stats.HasActiveSlot) return "";

            if (stats.IsOverthinking || stats.Sanity < LowStatThreshold)
            {
                string q = FirstReadyWith(d => d.rewardSanity > 0f);
                if (!string.IsNullOrEmpty(q)) return $"Tinh thần đang thấp → thử \"{q}\"";
            }
            if (stats.Stamina < LowStatThreshold)
            {
                string q = FirstReadyWith(d => d.rewardStamina > 0f);
                if (!string.IsNullOrEmpty(q)) return $"Thể lực đang thấp → thử \"{q}\"";
            }
            return "";
        }

        static string FirstReadyWith(Func<RepeatableQuestDataSO, bool> predicate)
        {
            foreach (var id in RepeatableQuestGuideTable.QuestIds)
            {
                var data = RepeatableQuestCatalog.GetQuest(id);
                if (data == null || !predicate(data)) continue;
                if (EvaluateStatus(id, out _, out _) == JobStatus.Ready) return data.displayName;
            }
            return "";
        }

        void RefreshDetail()
        {
            if (IsFinalExamTaskId(selectedQuestId))
            {
                var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
                int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
                bool hasTurn = slot != null && slot.lastExamAttemptDay != today;
                foreach (var fe in FinalExamTasks)
                {
                    if (fe.id != selectedQuestId) continue;
                    EvaluateFinalExamTask(slot, fe.id, hasTurn, out string st, out _);
                    if (detailTitle != null) detailTitle.text = fe.title;
                    if (detailLocation != null) detailLocation.text = $"Địa điểm: {fe.location} (có nút [!] màu vàng)";
                    if (detailBody != null) detailBody.text = $"<b>Trạng thái</b>   {st}\n\n<b>Hướng dẫn thực hiện</b>\n{fe.desc}";
                    if (guideButton != null) guideButton.gameObject.SetActive(false);
                    break;
                }
                return;
            }

            if (guideButton != null) guideButton.gameObject.SetActive(true);
            var data = RepeatableQuestCatalog.GetQuest(selectedQuestId);
            if (data == null) return;
            RepeatableQuestGuideTable.TryGet(selectedQuestId, out var entry);
            var status = EvaluateStatus(selectedQuestId, out string shortText, out string fullReason);

            if (detailTitle != null) detailTitle.text = data.displayName;
            if (detailLocation != null)
            {
                bool otherScene = entry.sceneName != SceneManager.GetActiveScene().name;
                detailLocation.text = otherScene
                    ? $"{entry.locationName} · {entry.AreaLabel} — đi VinBus 08"
                    : $"{entry.locationName} · {entry.AreaLabel}";
            }

            if (detailBody != null)
            {
                var sb = new StringBuilder();
                sb.Append("<b>Thưởng</b>   ").Append(FormatRewards(data)).Append('\n');
                if (data.staminaCost > 0f)
                    sb.Append("<b>Tốn</b>   ").Append(Mathf.RoundToInt(data.staminaCost)).Append(" Thể lực\n");
                sb.Append("<b>Hồi chiêu</b>   ").Append(FormatCooldownRule(data)).Append('\n');
                sb.Append("<b>Trạng thái</b>   ").Append(shortText);
                if (status == JobStatus.Locked && !string.IsNullOrEmpty(fullReason))
                    sb.Append("\n<size=88%><color=#FF9B8C>").Append(fullReason).Append("</color></size>");
                sb.Append("\n\n<b>Cách chơi</b>\n").Append(string.IsNullOrEmpty(data.description) ? "—" : data.description);
                detailBody.text = sb.ToString();
            }

            bool guided = QuestGuidance.IsGuidingQuest(selectedQuestId);
            if (guideButtonLabel != null) guideButtonLabel.text = guided ? "Đang dẫn đường · Bấm để tắt" : "Dẫn đường";
            if (guideButtonBg != null) guideButtonBg.color = guided ? new Color(0.78f, 0.58f, 0.08f, 1f) : ChipOn;
        }

        public static string FormatRewards(RepeatableQuestDataSO d)
        {
            var parts = new List<string>();
            if (d.rewardCoins != 0) parts.Add($"+{d.rewardCoins} Xu");
            if (d.rewardKnowledge != 0) parts.Add($"+{d.rewardKnowledge} Kiến thức");
            if (d.rewardStamina != 0f) parts.Add($"+{Mathf.RoundToInt(d.rewardStamina)} Thể lực");
            if (d.rewardMaxStaminaBonus != 0f) parts.Add($"+{Mathf.RoundToInt(d.rewardMaxStaminaBonus)} Thể lực tối đa");
            if (d.rewardSanity != 0f) parts.Add($"+{Mathf.RoundToInt(d.rewardSanity)} Tinh thần");
            if (d.rewardFriendlyPoints != 0) parts.Add($"+{d.rewardFriendlyPoints} Thân thiện");
            if (d.unlocksFastTravelDorm) parts.Add("Mở xe về trọ nhanh");
            return parts.Count > 0 ? string.Join(" · ", parts) : "—";
        }

        /// <summary>RQ-03 and RQ-04 recover by in-game days, not by seconds.</summary>
        static string FormatCooldownRule(RepeatableQuestDataSO data)
        {
            if (data.questId == GameIds.RQ_03) return "1 ngày / môn";
            if (data.questId == GameIds.RQ_04) return SaveSlotData.CourseRegistrationCooldownDays + " ngày";
            return FormatMinutes(data.cooldownSeconds);
        }

        static string FormatMinutes(float seconds)
        {
            int total = Mathf.RoundToInt(seconds);
            int m = total / 60, s = total % 60;
            return s == 0 ? $"{m} phút" : $"{m} phút {s} giây";
        }
    }
}
