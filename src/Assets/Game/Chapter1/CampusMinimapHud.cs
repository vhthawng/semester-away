using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Round corner minimap (top-right): the Đông Hòa KHTN diagram scrolls under a centred player dot,
    /// an off-circle target is pinned to the rim, and a caption names the building only while inside it.
    /// </summary>
    public sealed class CampusMinimapHud : MonoBehaviour
    {
        [SerializeField] GameObject minimapRoot;
        [SerializeField] RectTransform mapCanvasRect;
        [SerializeField] RectTransform playerDot;
        [SerializeField] RectTransform targetDot;
        [SerializeField] TextMeshProUGUI zoneTitleText;
        [SerializeField] PlayerExplorer player;
        [SerializeField] Chapter1Controller chapterController;

        static readonly Rect CampusWorldRect = new Rect(-50f, -24f, 102f, 54f);
        static readonly Color QuestReadyColor = new Color(0.22f, 0.78f, 0.36f, 1f);
        static readonly Color QuestCooldownColor = new Color(0.58f, 0.60f, 0.64f, 0.90f);
        static readonly Color FullMapYellowDotColor = new Color(1.0f, 0.84f, 0.14f, 1f);
        public static readonly Color QuestGuidedColor = new Color(1.0f, 0.80f, 0.12f, 1f);

        sealed class QuestMarkerEntry
        {
            public string questId;
            public Vector2 worldPos;
            public RectTransform rectTransform;
            public Image image;
        }

        readonly Dictionary<string, QuestMarkerEntry> questMarkers = new Dictionary<string, QuestMarkerEntry>();
        Sprite runtimeMinimapSprite;
        Vector2? storyTarget;

        const float RimPadding = 9f;
        Vector2 playerNormalized = new Vector2(0.5f, 0.5f);

        // Interactive Full Campus Map Modal
        GameObject fullMapModalRoot;
        RectTransform fullMapBoardRect;
        RectTransform fullMapPlayerDot;
        TextMeshProUGUI fullDetailTitleText;
        TextMeshProUGUI fullDetailBodyText;
        readonly List<GameObject> fullMapPinObjects = new List<GameObject>();
        string selectedFullMapQuestId = "";

        public bool IsVisible => minimapRoot != null && minimapRoot.activeSelf;
        public bool IsFullMapOpen => fullMapModalRoot != null && fullMapModalRoot.activeSelf;
        public bool IsCaptionVisible => CaptionRoot != null && CaptionRoot.activeSelf;
        public string CaptionText => IsCaptionVisible ? zoneTitleText.text : "";
        /// <summary>Distance in canvas units of a dot from the centre of the round viewport.</summary>
        public float TargetDotRadius => targetDot != null && targetDot.gameObject.activeSelf && mapCanvasRect != null
            ? (mapCanvasRect.anchoredPosition + Vector2.Scale(targetDot.anchorMin - new Vector2(0.5f, 0.5f), mapCanvasRect.rect.size) + targetDot.anchoredPosition).magnitude
            : -1f;
        public float ViewportRadius => mapCanvasRect != null && mapCanvasRect.parent is RectTransform viewport
            ? viewport.rect.width * 0.5f : 0f;
        GameObject CaptionRoot => zoneTitleText != null ? zoneTitleText.transform.parent.gameObject : null;
        public int QuestMarkerCount => questMarkers.Count;
        public string SelectedFullMapQuestId => selectedFullMapQuestId;
        public string SelectedQuestDetailText =>
            (fullDetailTitleText != null ? fullDetailTitleText.text + "\n" : "")
            + (fullDetailBodyText != null ? fullDetailBodyText.text : "");

        public bool HasStoryTarget => storyTarget.HasValue;
        public Vector2 StoryTargetWorldPos => storyTarget ?? Vector2.zero;

        /// <summary>
        /// Onboarding step target that outranks the regular quest target dot
        /// until <see cref="ClearStoryTarget"/> is called.
        /// </summary>
        public void SetStoryTarget(Vector2 worldPos)
        {
            storyTarget = worldPos;
        }

        public void ClearStoryTarget()
        {
            storyTarget = null;
        }

        public void WireReferences(GameObject root, RectTransform mapArea, RectTransform pDot, RectTransform tDot,
            TextMeshProUGUI titleTxt, PlayerExplorer explorer, Chapter1Controller ch1)
        {
            minimapRoot = root;
            mapCanvasRect = mapArea;
            playerDot = pDot;
            targetDot = tDot;
            zoneTitleText = titleTxt;
            player = explorer;
            chapterController = ch1;
            RefreshAllQuestMarkerColors();
        }

        void Awake()
        {
            ApplyDiagramMinimapSprite();
            SetupCornerMinimapClick();
        }

        void SetupCornerMinimapClick()
        {
            GameObject clickTarget = mapCanvasRect != null ? mapCanvasRect.gameObject : minimapRoot;
            if (clickTarget == null) return;
            var img = clickTarget.GetComponent<Image>();
            if (img != null) img.raycastTarget = true;

            var btn = clickTarget.GetComponent<Button>() ?? clickTarget.AddComponent<Button>();
            if (img != null) btn.targetGraphic = img;
            btn.onClick.RemoveListener(ToggleFullMap);
            btn.onClick.AddListener(ToggleFullMap);
        }

        void OnEnable()
        {
            GameEventManager.OnQuestCooldownUpdated += HandleQuestCooldownUpdated;
            Quests.QuestGuidance.OnGuidanceChanged += HandleGuidanceChanged;
            RefreshAllQuestMarkerColors();
        }

        void OnDisable()
        {
            GameEventManager.OnQuestCooldownUpdated -= HandleQuestCooldownUpdated;
            Quests.QuestGuidance.OnGuidanceChanged -= HandleGuidanceChanged;
        }

        public void RegisterQuestMarker(string questId, Vector2 worldPos)
        {
            if (string.IsNullOrEmpty(questId)) return;

            if (!questMarkers.TryGetValue(questId, out var entry))
            {
                entry = new QuestMarkerEntry { questId = questId, worldPos = worldPos };
                questMarkers[questId] = entry;
            }
            else
            {
                entry.worldPos = worldPos;
            }

            EnsureQuestMarkerVisual(entry);
            float cooldown = Application.isPlaying
                ? (GameSession.Instance.CurrentSlot?.GetQuestCooldown(questId) ?? 0f)
                : 0f;
            UpdateQuestMarkerColor(entry, cooldown);
        }

        public void ClearQuestMarkers()
        {
            foreach (var kv in questMarkers)
            {
                if (kv.Value != null && kv.Value.rectTransform != null)
                {
                    if (Application.isPlaying)
                        Destroy(kv.Value.rectTransform.gameObject);
                    else
                        DestroyImmediate(kv.Value.rectTransform.gameObject);
                }
            }
            questMarkers.Clear();
        }

        public Color GetQuestMarkerColor(string questId)
        {
            if (!string.IsNullOrEmpty(questId) && questMarkers.TryGetValue(questId, out var entry) && entry?.image != null)
                return entry.image.color;
            return Color.clear;
        }

        void EnsureQuestMarkerVisual(QuestMarkerEntry entry)
        {
            if (entry == null || mapCanvasRect == null) return;
            if (entry.rectTransform == null)
            {
                var go = new GameObject("RQMarker_" + entry.questId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(mapCanvasRect, false);

                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(10f, 10f);

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var dotTemplate = playerDot != null ? playerDot.GetComponent<Image>() : (targetDot != null ? targetDot.GetComponent<Image>() : null);
                if (dotTemplate != null && dotTemplate.sprite != null)
                    img.sprite = dotTemplate.sprite;

                var outline = go.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                entry.rectTransform = rt;
                entry.image = img;
            }

            entry.rectTransform.gameObject.SetActive(true);
            PlaceDot(entry.rectTransform, entry.worldPos);

            if (targetDot != null) targetDot.SetAsLastSibling();
            if (playerDot != null) playerDot.SetAsLastSibling();
        }

        void HandleQuestCooldownUpdated(string questId, float remainingSeconds)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (questMarkers.TryGetValue(questId, out var entry))
                UpdateQuestMarkerColor(entry, remainingSeconds);
        }

        void RefreshAllQuestMarkerColors()
        {
            var slot = Application.isPlaying ? GameSession.Instance.CurrentSlot : null;
            foreach (var kv in questMarkers)
            {
                if (kv.Value == null) continue;
                EnsureQuestMarkerVisual(kv.Value);
                float cd = slot != null ? slot.GetQuestCooldown(kv.Key) : 0f;
                UpdateQuestMarkerColor(kv.Value, cd);
            }
        }

        static void UpdateQuestMarkerColor(QuestMarkerEntry entry, float remainingSeconds)
        {
            if (entry?.image == null) return;
            if (Quests.QuestGuidance.IsGuidingQuest(entry.questId))
            {
                entry.image.color = QuestGuidedColor;
                entry.rectTransform.sizeDelta = new Vector2(14f, 14f);
                return;
            }
            entry.rectTransform.sizeDelta = new Vector2(10f, 10f);
            entry.image.color = remainingSeconds > 0.01f ? QuestCooldownColor : QuestReadyColor;
        }

        void HandleGuidanceChanged(string _) => RefreshAllQuestMarkerColors();

        bool IsQuestMarkerTransform(Transform candidate)
        {
            foreach (var kv in questMarkers)
            {
                if (kv.Value?.rectTransform == candidate) return true;
            }
            return false;
        }

        void ApplyDiagramMinimapSprite()
        {
            if (mapCanvasRect == null) return;

            var sp = Resources.Load<Sprite>("UI/DongHoaCampusMinimap");
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>("UI/DongHoaCampusMinimap");
                if (tex != null)
                {
                    runtimeMinimapSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    sp = runtimeMinimapSprite;
                }
            }
            if (sp == null) return;

            var mapImage = mapCanvasRect.GetComponent<Image>();
            if (mapImage != null)
            {
                mapImage.sprite = sp;
                mapImage.type = Image.Type.Simple;
                mapImage.color = Color.white;
                mapImage.preserveAspect = false;
            }

            // Hide any legacy flat-rectangle blocks if running on an un-rebuilt scene
            for (int i = 0; i < mapCanvasRect.childCount; i++)
            {
                var child = mapCanvasRect.GetChild(i);
                if (child == playerDot || child == targetDot || IsQuestMarkerTransform(child)) continue;
                child.gameObject.SetActive(false);
            }

            RefreshAllQuestMarkerColors();
            EnsureDotVisibility(targetDot);
            EnsureDotVisibility(playerDot);
        }

        static void EnsureDotVisibility(RectTransform dot)
        {
            if (dot == null) return;
            dot.gameObject.SetActive(true);
            dot.SetAsLastSibling();
            if (dot.Find("Inner") == null)
            {
                dot.sizeDelta = new Vector2(12f, 12f);
                if (dot.GetComponent<Outline>() == null)
                {
                    var outline = dot.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.white;
                    outline.effectDistance = new Vector2(1.6f, -1.6f);
                }
            }
        }

        void LateUpdate()
        {
            if (minimapRoot == null || player == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            bool hideForHometown = slot != null && slot.currentChapter >= 5;
            if (minimapRoot.activeSelf == hideForHometown)
                minimapRoot.SetActive(!hideForHometown);
            if (hideForHometown) return;

            var zone = chapterController != null ? chapterController.CurrentZone : Chapter1Zone.CourtyardArea01;
            Vector2 worldPos;
            string building = "";
            if (zone == Chapter1Zone.CourtyardArea01)
            {
                worldPos = player.transform.position;
                if (slot != null && slot.currentAreaId == GameIds.AREA_05) building = "Căn-tin KHTN";
            }
            else
            {
                // Indoors the outdoor diagram stays on the building and the caption names the room.
                worldPos = zone == Chapter1Zone.CivicHallToaF ? new Vector2(34.5f, 0.0f) : new Vector2(-30.5f, 0.0f);
                building = zone switch
                {
                    Chapter1Zone.CorridorFloor1 => "Tòa B · Tầng 1",
                    Chapter1Zone.CorridorFloor2 => "Tòa B · Tầng 2",
                    Chapter1Zone.CorridorFloor3 => "Tòa B · Tầng 3",
                    Chapter1Zone.ClassroomB204Area03 => "Tòa B · Giảng đường B204",
                    Chapter1Zone.CivicHallToaF => "Tòa F · Sinh hoạt công dân",
                    Chapter1Zone.LibraryInterior => "Tòa C · Thư viện KHTN",
                    Chapter1Zone.GymnasiumInterior => "Nhà Thể Dục KHTN",
                    Chapter1Zone.AcademicCorridor => ResolveAcademicCorridorCaption(),
                    _ => "Tòa B"
                };
            }

            SetCaption(building);
            playerNormalized = Normalize(worldPos);
            PlaceDot(playerDot, worldPos);
            CentreMapOnPlayer();
            UpdateTargetDot(slot);

            if (IsFullMapOpen)
            {
                PlaceDotInBoard(fullMapPlayerDot, worldPos);
                if (Input.GetKeyDown(KeyCode.Escape))
                    CloseFullMap();
            }
        }

        public void ToggleFullMap()
        {
            if (IsFullMapOpen) CloseFullMap();
            else OpenFullMap();
        }

        public void OpenFullMap()
        {
            if (InputContextManager.Current != InputContext.Exploration && !IsFullMapOpen) return;

            EnsureFullMapModalBuilt();
            if (fullMapModalRoot == null) return;

            RebuildFullMapQuestPins();
            fullMapModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Journal);

            if (player != null)
                PlaceDotInBoard(fullMapPlayerDot, player.transform.position);

            string defaultQuest = string.IsNullOrEmpty(selectedFullMapQuestId) ? GameIds.RQ_01 : selectedFullMapQuestId;
            if (questMarkers.ContainsKey(defaultQuest))
                SelectFullMapQuest(defaultQuest);
            else if (questMarkers.Count > 0)
            {
                foreach (var k in questMarkers.Keys) { SelectFullMapQuest(k); break; }
            }
            else
            {
                SelectStudentIdLandmark();
            }
        }

        public void CloseFullMap()
        {
            if (fullMapModalRoot != null)
                fullMapModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Journal)
                InputContextManager.ResetToExploration();
        }

        public void SelectFullMapQuest(string questId)
        {
            selectedFullMapQuestId = questId ?? "";
            var data = RepeatableQuestCatalog.GetQuest(questId);
            if (data == null)
            {
                SelectStudentIdLandmark();
                return;
            }

            if (fullDetailTitleText != null)
                fullDetailTitleText.text = $"{data.questId} · {data.displayName}";

            var qMgr = RepeatableQuestManager.EnsureInstance();
            bool canStart = qMgr.CanStartQuest(questId, out string failReason);
            string statusLine = canStart
                ? "<color=#2E7D32><b>Sẵn sàng thực hiện!</b></color>"
                : $"<color=#B84A24><b>Chưa thể làm:</b> {failReason}</color>";

            if (fullDetailBodyText != null)
            {
                string cdText = data.questId == GameIds.RQ_03
                    ? "1 ngày / môn"
                    : (data.questId == GameIds.RQ_04
                        ? "2 tháng (60 ngày)"
                        : RepeatableQuestManager.FormatCooldown(data.cooldownSeconds));

                fullDetailBodyText.text =
                    $"<b>Địa điểm:</b> {GetQuestAreaLabel(data.questId)}\n" +
                    $"<b>Mô tả:</b> {data.description}\n\n" +
                    $"<b>Phần thưởng:</b> {BuildQuestRewardSummary(data)}\n" +
                    $"<b>Tiêu hao thể lực:</b> {data.staminaCost:0} · <b>Hồi chiêu:</b> {cdText}\n\n" +
                    $"<b>Trạng thái:</b> {statusLine}";
            }
        }

        static string GetQuestAreaLabel(string questId) => questId switch
        {
            GameIds.RQ_01 => "Thư viện · Tòa C",
            GameIds.RQ_02 => "Hồ Sinh Thái Trung Tâm",
            GameIds.RQ_03 => "Lớp học theo lịch",
            GameIds.RQ_04 => "Thư viện · Tòa C",
            GameIds.RQ_05 => "Dãy Tòa B – C",
            GameIds.RQ_06 => "Căn-tin Đại Học KHTN",
            GameIds.RQ_09 => "Sân Vườn Điều",
            GameIds.RQ_12 => "Bãi Giữ Xe Sinh Viên",
            _ => "Khuôn viên ĐHKHTN"
        };

        static string BuildQuestRewardSummary(RepeatableQuestDataSO data)
        {
            if (data == null) return "—";
            var parts = new List<string>(4);
            if (data.rewardCoins > 0) parts.Add($"+{data.rewardCoins} Xu");
            if (data.rewardKnowledge > 0) parts.Add($"+{data.rewardKnowledge} Kiến thức");
            if (data.rewardStamina > 0f) parts.Add($"+{data.rewardStamina:0} Thể lực");
            if (data.rewardMaxStaminaBonus > 0f) parts.Add($"+{data.rewardMaxStaminaBonus:0} Max Thể lực");
            if (data.rewardSanity > 0f) parts.Add($"+{data.rewardSanity:0} Tinh thần");
            if (data.rewardFriendlyPoints > 0) parts.Add($"+{data.rewardFriendlyPoints} Thân thiện");
            if (data.unlocksFastTravelDorm) parts.Add("Mở Fast-Travel");
            return parts.Count > 0 ? string.Join(" · ", parts) : "—";
        }

        void SelectStudentIdLandmark()
        {
            selectedFullMapQuestId = "LANDMARK_STUDENT_ID";
            if (fullDetailTitleText != null)
                fullDetailTitleText.text = "Tòa Nhà Điều Hành · Bàn Cấp Thẻ SV";
            bool hasCard = PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.HasStudentCard;
            if (fullDetailBodyText != null)
            {
                fullDetailBodyText.text =
                    "<b>Địa điểm:</b> Tòa Nhà Điều Hành (góc Đông Nam cổng trường)\n\n" +
                    "<b>Hướng dẫn:</b> Đến cầu thang trước Tòa Nhà Điều Hành bấm E hoặc Click để nhận Thẻ Sinh Viên nhựa.\n\n" +
                    "<b>Lưu ý:</b> Bắt buộc phải có Thẻ Sinh Viên trước khi làm nhiệm vụ học bài tại Thư viện (RQ-01).\n\n" +
                    $"<b>Trạng thái:</b> {(hasCard ? "<color=#2E7D32><b>Đã sở hữu Thẻ SV nhựa</b></color>" : "<color=#B84A24><b>Chưa nhận Thẻ SV</b></color>")}";
            }
        }

        void EnsureFullMapModalBuilt()
        {
            if (fullMapModalRoot != null) return;
            var parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null) parentCanvas = FindAnyObjectByType<Canvas>();
            if (parentCanvas == null) return;

            TMP_FontAsset displayFont = zoneTitleText != null ? zoneTitleText.font : TMP_Settings.defaultFontAsset;
            TMP_FontAsset bodyFont = displayFont;

            var dim = UiFactory.CreatePanel("CampusFullMapOverlay", parentCanvas.transform, new Color(0.06f, 0.05f, 0.04f, 0.72f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            fullMapModalRoot = dim.gameObject;

            var frame = UiFactory.CreatePanel("FullMapWindow", dim.transform, new Color(0.32f, 0.20f, 0.11f, 0.98f), null, true);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = frame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            frame.rectTransform.sizeDelta = new Vector2(980f, 580f);

            var inner = UiFactory.CreatePanel("ParchmentBody", frame.transform, new Color(0.96f, 0.92f, 0.82f, 1f), null, false);
            UiFactory.StretchFill(inner.rectTransform, 14f, 14f, 14f, 14f);

            var hdr = UiFactory.CreateText("Title", inner.transform,
                "BẢN ĐỒ TOÀN CẢNH ĐHQG KHTN CƠ SỞ 2 (Bấm chấm vàng để xem chi tiết)",
                displayFont, 19f, new Color(0.34f, 0.19f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            hdr.rectTransform.anchorMin = new Vector2(0f, 1f); hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            hdr.rectTransform.pivot = new Vector2(0.5f, 1f); hdr.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            hdr.rectTransform.sizeDelta = new Vector2(-140f, 32f);

            var closeBtnGo = new GameObject("BtnCloseFullMap", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGo.transform.SetParent(inner.transform, false);
            var closeRt = closeBtnGo.GetComponent<RectTransform>();
            closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-14f, -12f);
            closeRt.sizeDelta = new Vector2(116f, 34f);
            closeBtnGo.GetComponent<Image>().color = new Color(0.68f, 0.25f, 0.18f, 1f);
            closeBtnGo.GetComponent<Button>().onClick.AddListener(CloseFullMap);
            var closeTxt = UiFactory.CreateText("Lbl", closeBtnGo.transform, "Đóng (Esc)", bodyFont, 13.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(closeTxt.rectTransform, 4f, 2f, 4f, 2f);

            // Left: Full campus map diagram
            var mapPanel = UiFactory.CreatePanel("FullMapBoard", inner.transform, Color.white, null, false);
            fullMapBoardRect = mapPanel.rectTransform;
            fullMapBoardRect.anchorMin = new Vector2(0f, 0f); fullMapBoardRect.anchorMax = new Vector2(0f, 1f);
            fullMapBoardRect.pivot = new Vector2(0f, 0.5f);
            fullMapBoardRect.anchoredPosition = new Vector2(16f, -18f);
            fullMapBoardRect.sizeDelta = new Vector2(610f, -72f);

            var mapSprite = mapCanvasRect != null ? mapCanvasRect.GetComponent<Image>()?.sprite : runtimeMinimapSprite;
            if (mapSprite != null)
            {
                mapPanel.sprite = mapSprite;
                mapPanel.preserveAspect = false;
            }
            var mapOutline = mapPanel.gameObject.AddComponent<Outline>();
            mapOutline.effectColor = new Color(0.32f, 0.20f, 0.11f, 1f);
            mapOutline.effectDistance = new Vector2(2f, -2f);

            // Player dot on full map
            var pDotGo = new GameObject("FullMapPlayerDot", typeof(RectTransform), typeof(Image), typeof(Outline));
            pDotGo.transform.SetParent(fullMapBoardRect, false);
            fullMapPlayerDot = pDotGo.GetComponent<RectTransform>();
            fullMapPlayerDot.sizeDelta = new Vector2(16f, 16f);
            var pDotImg = pDotGo.GetComponent<Image>();
            var templateSp = playerDot != null ? playerDot.GetComponent<Image>()?.sprite : null;
            if (templateSp != null) pDotImg.sprite = templateSp;
            pDotImg.color = new Color(0.16f, 0.48f, 0.96f, 1f);
            pDotImg.raycastTarget = false;
            pDotGo.GetComponent<Outline>().effectColor = Color.white;

            // Right: Detail panel
            var detailBox = UiFactory.CreatePanel("QuestDetailPanel", inner.transform, new Color(0.99f, 0.97f, 0.91f, 1f), null, false);
            var dRt = detailBox.rectTransform;
            dRt.anchorMin = new Vector2(1f, 0f); dRt.anchorMax = new Vector2(1f, 1f);
            dRt.pivot = new Vector2(1f, 0.5f);
            dRt.anchoredPosition = new Vector2(-16f, -18f);
            dRt.sizeDelta = new Vector2(304f, -72f);
            var dOut = detailBox.gameObject.AddComponent<Outline>();
            dOut.effectColor = new Color(0.45f, 0.30f, 0.16f, 0.9f);

            fullDetailTitleText = UiFactory.CreateText("DetailTitle", dRt, "Chọn một điểm trên bản đồ",
                displayFont, 16.5f, new Color(0.42f, 0.22f, 0.08f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            fullDetailTitleText.rectTransform.anchorMin = new Vector2(0f, 1f); fullDetailTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fullDetailTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fullDetailTitleText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            fullDetailTitleText.rectTransform.sizeDelta = new Vector2(-28f, 52f);

            fullDetailBodyText = UiFactory.CreateText("DetailBody", dRt, "",
                bodyFont, 14f, new Color(0.18f, 0.13f, 0.09f, 1f), TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(fullDetailBodyText.rectTransform, 14f, 14f, 14f, 74f);

            fullMapModalRoot.SetActive(false);
        }

        void RebuildFullMapQuestPins()
        {
            for (int i = 0; i < fullMapPinObjects.Count; i++)
            {
                if (fullMapPinObjects[i] != null) Destroy(fullMapPinObjects[i]);
            }
            fullMapPinObjects.Clear();
            if (fullMapBoardRect == null) return;

            var dotTemplate = playerDot != null ? playerDot.GetComponent<Image>()?.sprite : null;
            TMP_FontAsset font = zoneTitleText != null ? zoneTitleText.font : TMP_Settings.defaultFontAsset;

            foreach (var kv in questMarkers)
            {
                var entry = kv.Value;
                if (entry == null) continue;
                string capturedId = entry.questId;

                var pinGo = new GameObject("FullPin_" + capturedId, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
                pinGo.transform.SetParent(fullMapBoardRect, false);
                var rt = pinGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(24f, 24f);
                PlaceDotInBoard(rt, entry.worldPos);

                var img = pinGo.GetComponent<Image>();
                if (dotTemplate != null) img.sprite = dotTemplate;
                img.color = FullMapYellowDotColor;
                pinGo.GetComponent<Outline>().effectColor = new Color(0.24f, 0.13f, 0.03f, 1f);
                pinGo.GetComponent<Outline>().effectDistance = new Vector2(1.8f, -1.8f);

                var txt = UiFactory.CreateText("Excl", pinGo.transform, "!", font, 14f, new Color(0.22f, 0.11f, 0.02f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(txt.rectTransform);
                txt.raycastTarget = false;

                pinGo.GetComponent<Button>().onClick.AddListener(() => SelectFullMapQuest(capturedId));
                fullMapPinObjects.Add(pinGo);
            }

            // Student ID Card Desk landmark pin (Tòa Nhà Điều Hành)
            var idPinGo = new GameObject("FullPin_StudentId", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
            idPinGo.transform.SetParent(fullMapBoardRect, false);
            var idRt = idPinGo.GetComponent<RectTransform>();
            idRt.sizeDelta = new Vector2(24f, 24f);
            PlaceDotInBoard(idRt, new Vector2(28.5f, -18.4f));
            var idImg = idPinGo.GetComponent<Image>();
            if (dotTemplate != null) idImg.sprite = dotTemplate;
            idImg.color = new Color(0.26f, 0.80f, 0.96f, 1f);
            idPinGo.GetComponent<Outline>().effectColor = new Color(0.08f, 0.22f, 0.34f, 1f);
            var idTxt = UiFactory.CreateText("IdLbl", idPinGo.transform, "SV", font, 10.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(idTxt.rectTransform);
            idTxt.raycastTarget = false;
            idPinGo.GetComponent<Button>().onClick.AddListener(SelectStudentIdLandmark);
            fullMapPinObjects.Add(idPinGo);

            if (fullMapPlayerDot != null)
                fullMapPlayerDot.SetAsLastSibling();
        }

        static void PlaceDotInBoard(RectTransform dot, Vector2 worldPos)
        {
            if (dot == null) return;
            float nx = Mathf.Clamp01((worldPos.x - CampusWorldRect.xMin) / CampusWorldRect.width);
            float ny = Mathf.Clamp01((worldPos.y - CampusWorldRect.yMin) / CampusWorldRect.height);
            dot.anchorMin = new Vector2(nx, ny);
            dot.anchorMax = new Vector2(nx, ny);
            dot.anchoredPosition = Vector2.zero;
        }

        void SetCaption(string building)
        {
            var root = CaptionRoot;
            if (root == null) return;
            bool show = !string.IsNullOrEmpty(building);
            if (show) zoneTitleText.text = building;
            if (root.activeSelf != show) root.SetActive(show);
        }

        void CentreMapOnPlayer()
        {
            if (mapCanvasRect == null) return;
            mapCanvasRect.anchoredPosition = -Vector2.Scale(playerNormalized - new Vector2(0.5f, 0.5f), mapCanvasRect.rect.size);
        }

        /// <summary>Places the target dot, pinning it to the rim when it falls outside the circle.</summary>
        void PlaceTarget(Vector2 worldPos)
        {
            PlaceDot(targetDot, worldPos);
            float radius = ViewportRadius - RimPadding;
            if (radius <= 0f) return;
            Vector2 offset = Vector2.Scale(Normalize(worldPos) - playerNormalized, mapCanvasRect.rect.size);
            if (offset.magnitude <= radius) return;
            targetDot.anchorMin = targetDot.anchorMax = playerNormalized;
            targetDot.anchoredPosition = offset.normalized * radius;
        }

        void UpdateTargetDot(SaveSlotData slot)
        {
            if (targetDot == null) return;

            if (storyTarget.HasValue)
            {
                if (!targetDot.gameObject.activeSelf) targetDot.gameObject.SetActive(true);
                PlaceTarget(storyTarget.Value);
                return;
            }

            bool firstLessonDone = slot != null && (slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON)
                || slot.completedQuests.Contains(GameIds.Q_01));

            // Phone "Dẫn đường": yellow target dot on the guided location (or the VinBus 08 stop).
            var guidance = Quests.QuestGuidance.Instance;
            if (guidance != null && guidance.IsGuiding && guidance.CurrentTarget != null
                && !Quests.QuestGuidance.IsInterior(guidance.CurrentTarget.position))
            {
                if (!targetDot.gameObject.activeSelf) targetDot.gameObject.SetActive(true);
                PlaceTarget(guidance.CurrentTarget.position);
                return;
            }

            if (firstLessonDone)
            {
                // Onboarding finished: the repeatable quest markers (green dots) lead the loop.
                if (targetDot.gameObject.activeSelf) targetDot.gameObject.SetActive(false);
                return;
            }

            if (!targetDot.gameObject.activeSelf) targetDot.gameObject.SetActive(true);
            PlaceTarget(new Vector2(-30.5f, 0.0f)); // Tòa B (B204 — first lesson)
        }

        static string ResolveAcademicCorridorCaption()
        {
            var ac = Object.FindAnyObjectByType<HocKyDauTien.Game.Campus.AcademicCorridorController>(FindObjectsInactive.Include);
            return ac != null ? $"{ac.ActiveBuildingLabel} · Tầng {ac.ActiveFloorNumber}" : "Tòa học · Tầng 1";
        }

        static Vector2 Normalize(Vector2 worldPos) => new Vector2(
            Mathf.Clamp01((worldPos.x - CampusWorldRect.xMin) / CampusWorldRect.width),
            Mathf.Clamp01((worldPos.y - CampusWorldRect.yMin) / CampusWorldRect.height));

        void PlaceDot(RectTransform dot, Vector2 worldPos)
        {
            if (dot == null || mapCanvasRect == null) return;
            Vector2 n = Normalize(worldPos);
            dot.anchorMin = n;
            dot.anchorMax = n;
            dot.anchoredPosition = Vector2.zero;
        }
    }
}
