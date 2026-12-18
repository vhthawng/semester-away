using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Play Mode verifier for change refactor-hud-phone-jobs: four-corner HUD layout (computed
    /// analytically at 1440x900, 1920x1080 and 1280x720 — no rendering), icon buttons, pause
    /// "Phím điều khiển", smartphone home + apps, "Việc làm thêm" list/filters/suggestion and the
    /// yellow "Dẫn đường" guidance (minimap marker, pulsing beacon, edge arrow, VinBus 08 hop, stop rules).
    /// </summary>
    [InitializeOnLoad]
    public static class HudPhoneJobsVerifier
    {
        const string ActiveKey = "HKDT_HudPhoneJobsVerify_Active";
        const string ModeKey = "HKDT_HudPhoneJobsVerify_Mode";
        const string BatchKey = "HKDT_HudPhoneJobsVerify_Batch";
        const string SaveRootKey = "HKDT_HudPhoneJobsVerify_SaveRoot";

        static readonly Vector2 ReferenceResolution = new Vector2(1440f, 900f);
        static readonly Vector2Int[] Resolutions = { new Vector2Int(1440, 900), new Vector2Int(1920, 1080), new Vector2Int(1280, 720) };

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;
        static int stage;
        static double stageStart;

        // Snapshot of stats before browsing the jobs app (browsing must not change them).
        static float snapStamina, snapSanity;
        static int snapCoins, snapKnowledge;

        static HudPhoneJobsVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/16 - Verify HUD + Phone Jobs App (Campus, Play Mode)")]
        public static void RunCampusFromMenu() => StartVerify(false, "Campus");

        [MenuItem("Học Kỳ Đầu Tiên/17 - Verify HUD + Phone Jobs App (DormStreet, Play Mode)")]
        public static void RunDormFromMenu() => StartVerify(false, "DormStreet");

        public static void RunCampus() => StartVerify(Application.isBatchMode, "Campus");
        public static void RunDorm() => StartVerify(Application.isBatchMode, "DormStreet");

        static void StartVerify(bool exitBatch, string mode)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HudPhoneJobsVerify", "Saves_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            string scenePath = mode == "DormStreet" ? DormStreetSceneBuilder.DormStreetScenePath : CampusExpansionSceneBuilder.CampusScenePath;
            if (!File.Exists(scenePath))
            {
                if (mode == "DormStreet") DormStreetSceneBuilder.BuildDormStreetScene();
                else CampusExpansionSceneBuilder.BuildCampusScene();
            }
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(ModeKey, mode);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);
            ticksWaited = 0;
            stage = 0;
            EditorApplication.isPlaying = true;
        }

        static void Assert(bool cond, string msg)
        {
            if (cond) { passed++; log.Add("  [PASS] " + msg); }
            else { failed++; log.Add("  [FAIL] " + msg); }
        }

        static double StageElapsed => EditorApplication.timeSinceStartup - stageStart;

        static void NextStage()
        {
            stage++;
            stageStart = EditorApplication.timeSinceStartup;
        }

        static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            ticksWaited++;
            if (ticksWaited < 5) return;

            bool dorm = SessionState.GetString(ModeKey, "Campus") == "DormStreet";
            try
            {
                switch (stage)
                {
                    case 0:
                        passed = 0; failed = 0; log.Clear();
                        if (dorm) DormStage0(); else CampusStage0();
                        NextStage();
                        break;
                    case 1:
                        if (StageElapsed < 0.5) return;
                        if (dorm) { DormStage1(); Finish(); }
                        else { CampusStage1(); NextStage(); }
                        break;
                    case 2:
                        if (StageElapsed < 0.9) return;
                        CampusStage2();
                        Finish();
                        break;
                }
            }
            catch (Exception ex)
            {
                failed++;
                log.Add("  [FAIL] Unhandled exception: " + ex);
                Finish();
            }
        }

        // ---------------------------------------------------------------- shared

        static SaveSlotData SeedSlot(int index, string name, HometownId hometown, string areaId)
        {
            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(saveRoot);
            InputContextManager.ResetToExploration();

            var slot = SaveSlotData.CreateNew(index, new PlayerProfile
            {
                playerName = name,
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_BOB,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = hometown
            });
            slot.coins = 100;
            slot.stamina = 80f;
            slot.sanity = 80f;
            slot.currentAreaId = areaId;
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);
            PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(emitEvents: true);
            return GameSession.Instance.CurrentSlot;
        }

        static Canvas FindHudCanvas(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Canvas>() : null;
        }

        /// <summary>Rect of a direct canvas child for a virtual screen size (CanvasScaler 1440x900, match 0.5).</summary>
        static Rect VirtualRect(RectTransform rt, Vector2 canvasSize)
        {
            Vector2 min = Vector2.Scale(rt.anchorMin, canvasSize) + rt.offsetMin;
            Vector2 max = Vector2.Scale(rt.anchorMax, canvasSize) + rt.offsetMax;
            return Rect.MinMaxRect(min.x + 1f, min.y + 1f, Mathf.Max(min.x + 1f, max.x - 1f), Mathf.Max(min.y + 1f, max.y - 1f));
        }

        static Vector2 CanvasSizeFor(Vector2Int screen)
        {
            float logW = Mathf.Log(screen.x / ReferenceResolution.x, 2f);
            float logH = Mathf.Log(screen.y / ReferenceResolution.y, 2f);
            float scale = Mathf.Pow(2f, Mathf.Lerp(logW, logH, 0.5f));
            return new Vector2(screen.x / scale, screen.y / scale);
        }

        static void CheckLayout(Canvas canvas, bool expectMinimap)
        {
            var root = canvas.transform;
            Assert(root.Find("StudentCard") == null && root.Find("BottomControlsBar") == null && root.Find("BtnSaveAndMenu") == null,
                "Old StudentCard, BottomControlsBar and 'Lưu & Về Menu' button are gone from the exploration HUD");

            var names = new List<string> { "SurvivalStatsPanel", "DayShiftClockCard", "SurvivalSystemToast", "ObjectiveCard",
                "MemoryToast", "InteractionPrompt", "BtnPhoneHud", "BtnOpenJournal", "BtnPauseMenu" };
            if (expectMinimap) names.Add("CampusMinimapHud");
            if (root.Find("BtnMg03Hint") != null) names.Add("BtnMg03Hint");

            var rts = new List<RectTransform>();
            foreach (var n in names)
            {
                var rt = root.Find(n) as RectTransform;
                Assert(rt != null, $"HUD element '{n}' exists as a direct canvas child");
                if (rt != null) rts.Add(rt);
            }

            var stats = root.Find("SurvivalStatsPanel") as RectTransform;
            Assert(stats != null && stats.Find("HeaderRow/StudentName") != null && stats.Find("StudentCardBadge") != null,
                "Stats block holds the student name and the Thẻ SV badge");
            Assert(stats != null && stats.sizeDelta.x <= 340f && stats.sizeDelta.y <= 100f,
                $"Stats block is compact ({stats?.sizeDelta})");
            var avatar = stats != null ? stats.GetComponentInChildren<HudAvatar>() : null;
            avatar?.Refresh();
            Assert(avatar != null && avatar.HasPortrait, "Round avatar shows the player's own outfit and hair layers");

            CheckObjectiveGrows(root.Find("ObjectiveCard") as RectTransform);

            foreach (var res in Resolutions)
            {
                var size = CanvasSizeFor(res);
                var bounds = Rect.MinMaxRect(0f, 0f, size.x, size.y);
                var overlaps = new List<string>();
                var outside = new List<string>();
                for (int a = 0; a < rts.Count; a++)
                {
                    var ra = VirtualRect(rts[a], size);
                    if (ra.xMin < bounds.xMin - 0.5f || ra.yMin < bounds.yMin - 0.5f || ra.xMax > bounds.xMax + 0.5f || ra.yMax > bounds.yMax + 0.5f)
                        outside.Add(rts[a].name);
                    for (int b = a + 1; b < rts.Count; b++)
                        if (ra.Overlaps(VirtualRect(rts[b], size))) overlaps.Add(rts[a].name + "×" + rts[b].name);
                }
                Assert(overlaps.Count == 0 && outside.Count == 0,
                    $"HUD at {res.x}x{res.y}: no overlaps and all inside the screen (overlaps=[{string.Join(", ", overlaps)}] outside=[{string.Join(", ", outside)}])");
            }

            if (expectMinimap)
            {
                var mm = root.Find("CampusMinimapHud") as RectTransform;
                Assert(mm != null && mm.anchorMin == Vector2.one && mm.anchorMax == Vector2.one,
                    "Minimap is anchored to the top-right corner");
                Assert(mm != null && Mathf.Approximately(mm.sizeDelta.x, mm.sizeDelta.y) && mm.Find("Viewport")?.GetComponent<Mask>() != null,
                    "Minimap is a round masked view");
            }
        }

        /// <summary>A long objective must grow the card instead of overlapping or spilling out.</summary>
        static void CheckObjectiveGrows(RectTransform card)
        {
            var title = card != null ? card.Find("ObjectiveTitle")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
            var detail = card != null ? card.Find("ObjectiveDetail")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
            Assert(title != null && detail != null, "Objective card has a title and a detail text");
            if (title == null || detail == null) return;

            string oldTitle = title.text, oldDetail = detail.text;
            title.text = "Mục tiêu";
            detail.text = "Ngắn gọn.";
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            float shortHeight = card.rect.height;
            title.text = "GIAI ĐOẠN 2 — VÒNG LẶP SINH TỒN";
            detail.text = "Cân bằng Xu · Thể lực · Tinh thần · Kiến thức (/300). Ghé Quán nước vỉa hè, Góc pha chế phòng P.204, "
                + "Căn-tin KHTN hoặc Thư viện để nhận việc làm thêm, rồi về phòng ngủ trước khi quá giờ.";
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);

            var cardRect = WorldRect(card);
            var titleRect = WorldRect(title.rectTransform);
            var detailRect = WorldRect(detail.rectTransform);
            bool inside = detailRect.yMin >= cardRect.yMin - 0.5f && titleRect.yMax <= cardRect.yMax + 0.5f;
            bool fits = title.preferredHeight <= title.rectTransform.rect.height + 1f
                && detail.preferredHeight <= detail.rectTransform.rect.height + 1f;
            Assert(card.rect.height > shortHeight + 1f && inside && fits && !titleRect.Overlaps(Shrink(detailRect)),
                $"Long objective grows the card ({shortHeight:0} → {card.rect.height:0}), stays inside it and does not overlap");

            title.text = oldTitle;
            detail.text = oldDetail;
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        static Rect Shrink(Rect r) => Rect.MinMaxRect(r.xMin + 1f, r.yMin + 1f, r.xMax - 1f, r.yMax - 1f);

        /// <summary>Simulates a left click whose topmost hit is <paramref name="modal"/>'s own backdrop.</summary>
        static void ClickBackdrop(GameObject modal, Vector2 screenPoint)
        {
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = screenPoint,
                pointerPressRaycast = new RaycastResult { gameObject = modal }
            };
            ExecuteEvents.Execute(modal, data, ExecuteEvents.pointerClickHandler);
        }

        static void CheckPhoneModalBehaviour(PhoneOverlayUI phone, Transform root)
        {
            var modal = root.Find("PhoneModalRoot");
            var frame = modal != null ? modal.Find("PhoneFrame") as RectTransform : null;
            phone.OpenHome();
            Assert(modal != null && modal.GetSiblingIndex() == root.childCount - 1,
                "Open phone is drawn above every HUD element (minimap included)");
            if (modal == null || frame == null) return;

            ClickBackdrop(modal.gameObject, WorldRect(frame).center);
            Assert(phone.IsOpen, "Clicking on the phone itself keeps it open");
            ClickBackdrop(modal.gameObject, new Vector2(4f, 4f));
            Assert(!phone.IsOpen && InputContextManager.Current == InputContext.Exploration,
                "Clicking the dimmed backdrop closes the phone");
        }

        static void CheckIconButtonsAndPause(Canvas canvas)
        {
            var root = canvas.transform;
            foreach (var n in new[] { "BtnOpenJournal", "BtnPauseMenu", "BtnPhoneHud" })
            {
                var btn = root.Find(n);
                var label = btn != null ? btn.Find("Label") : null;
                bool hasIcon = btn != null && (btn.Find("Icon") != null || btn.Find("PhoneIconImg") != null);
                Assert(hasIcon && (label == null || !label.gameObject.activeSelf), $"'{n}' is an icon-only button");
            }

            var journal = UnityEngine.Object.FindAnyObjectByType<MemoryJournalUI>(FindObjectsInactive.Include);
            root.Find("BtnOpenJournal")?.GetComponent<Button>()?.onClick.Invoke();
            Assert(journal != null && journal.IsOpen, "Notebook icon opens Sổ Kỷ niệm");
            Assert(root.GetChild(root.childCount - 1).name == "MemoryJournalModal", "Open journal is drawn above every HUD element");
            journal?.Close();
            InputContextManager.ResetToExploration();

            var pause = UnityEngine.Object.FindAnyObjectByType<PauseAndMapOverlayUI>(FindObjectsInactive.Include);
            root.Find("BtnPauseMenu")?.GetComponent<Button>()?.onClick.Invoke();
            Assert(pause != null && pause.IsPauseOpen, "Hamburger icon opens the pause menu");
            Assert(root.GetChild(root.childCount - 1).name == "PauseModal", "Pause menu is drawn above every HUD element");

            var ctrlBtn = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Button controls = null;
            foreach (var b in ctrlBtn) if (b.name == "BtnPauseControls") controls = b;
            controls?.onClick.Invoke();
            var list = GameObject.Find("ControlsList")?.GetComponent<TMPro.TextMeshProUGUI>();
            Assert(pause != null && pause.IsControlsOpen && list != null && list.text.Contains("WASD") && list.text.Contains("Esc"),
                "Pause → 'Phím điều khiển' shows the full key list");
            pause?.CloseControlsBackToPause();
            Assert(pause != null && pause.IsPauseOpen && !pause.IsControlsOpen, "Closing the key list returns to the pause menu");
            pause?.CloseAll();
            InputContextManager.ResetToExploration();

            var hint = UnityEngine.Object.FindAnyObjectByType<MinigameHintController>(FindObjectsInactive.Include);
            Assert(hint == null || !hint.IsHintVisibleOnHud, "Minigame 'Gợi ý' button is hidden during exploration");
        }

        static PhoneOverlayUI CheckPhoneHomeAndApps()
        {
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>(FindObjectsInactive.Include);
            Assert(phone != null && phone.PhoneHudButton != null, "PhoneOverlayUI and phone icon button present");
            if (phone == null) return null;

            phone.PhoneHudButton.onClick.Invoke();
            string clock = DayCycleManager.Instance != null ? DayCycleManager.Instance.FormattedClock : "";
            Assert(phone.IsOpen && phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.Home, "Phone icon opens the smartphone home screen");
            Assert(!string.IsNullOrEmpty(clock) && phone.StatusClockText == clock && phone.HomeClockText == clock,
                $"Status bar and home clock match the HUD clock ({phone.StatusClockText} / {phone.HomeClockText} vs {clock})");
            Assert(!string.IsNullOrEmpty(phone.HomeDateText), $"Home screen shows the date line ({phone.HomeDateText})");

            phone.OpenApp(PhoneOverlayUI.PhoneScreen.Schedule);
            Assert(phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.Schedule && phone.ScheduleText.Contains("B204"), "Lịch học app shows room B204");
            phone.Back();
            Assert(phone.IsOpen && phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.Home, "Back from an app returns to the home screen");
            phone.OpenApp(PhoneOverlayUI.PhoneScreen.Messages);
            Assert(phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.Messages && !string.IsNullOrEmpty(phone.MessageThreadText), "Tin nhắn app shows the thread");
            phone.Back();
            return phone;
        }

        // ---------------------------------------------------------------- Campus

        static void CampusStage0()
        {
            var slot = SeedSlot(1, "Trần Thu Hà", HometownId.BinhDinh, GameIds.AREA_01);
            var canvas = FindHudCanvas("Chapter1HudCanvas");
            Assert(canvas != null, "Scene_Campus HUD canvas found");
            if (canvas == null) return;

            var hud = canvas.GetComponent<CharacterPlaygroundHud>();
            hud?.RefreshLabels();
            Assert(hud != null && hud.CompactHeader && hud.StudentTitleText.text.StartsWith("Trần Thu Hà")
                && hud.StudentTitleText.text.Contains("Bình Định"), $"Compact header shows 'Tên · Quê' ({hud?.StudentTitleText?.text})");

            CheckLayout(canvas, expectMinimap: true);
            CheckIconButtonsAndPause(canvas);

            // Jobs app
            slot.SetQuestCooldown(GameIds.RQ_06, 600f);
            var stats = PlayerStatsManager.Instance;
            snapStamina = stats.Stamina; snapSanity = stats.Sanity;
            snapCoins = slot.coins; snapKnowledge = slot.knowledge;

            var phone = CheckPhoneHomeAndApps();
            if (phone == null) return;
            CheckPhoneModalBehaviour(phone, canvas.transform);
            phone.OpenApp(PhoneOverlayUI.PhoneScreen.Jobs);
            var jobs = phone.JobsApp;
            Assert(jobs != null && jobs.RowCount == 12 && jobs.VisibleRowCount() == 12, $"Việc làm thêm lists all 12 quests (rows={jobs?.RowCount})");
            if (jobs == null) return;

            Assert(jobs.GetRowStatusText(GameIds.RQ_06).Contains("Hồi"), $"RQ_06 row shows the cooldown ({jobs.GetRowStatusText(GameIds.RQ_06)})");
            Assert(jobs.GetRowStatusText(GameIds.RQ_06).Contains("Căn-tin"), "Row sub line names the location");
            Assert(jobs.GetRowStatusText(GameIds.RQ_10).Contains("Khu trọ"), $"Other-scene quest notes the area ({jobs.GetRowStatusText(GameIds.RQ_10)})");

            jobs.SetFilter(PhoneJobsAppUI.JobFilter.Ready);
            Assert(!jobs.IsRowVisible(GameIds.RQ_06) && jobs.VisibleRowCount() < 12, "Filter 'Sẵn sàng' hides the quest on cooldown");
            jobs.SetFilter(PhoneJobsAppUI.JobFilter.Sanity);
            int sanityRows = jobs.VisibleRowCount();
            Assert(sanityRows > 0 && sanityRows < 12, $"Filter 'Hồi Tinh thần' narrows the list ({sanityRows})");
            jobs.SetFilter(PhoneJobsAppUI.JobFilter.All);

            slot.sanity = 20f;
            stats.SyncFromCurrentSlot(emitEvents: false);
            jobs.ShowList();
            Assert(jobs.SuggestionText.Contains("Tinh thần"), $"Low Tinh thần shows a suggestion ({jobs.SuggestionText})");
            snapSanity = stats.Sanity;

            jobs.ShowDetail(GameIds.RQ_06);
            Assert(jobs.IsDetailVisible && jobs.DetailBodyText.Contains("Thưởng") && jobs.DetailBodyText.Contains("Hồi chiêu"),
                "Detail page shows rewards, cost, cooldown and how to play");
            Assert(phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.Jobs, "Detail stays inside the jobs app");

            // Guidance to RQ_06 (Căn-tin, same scene)
            jobs.PressGuide();
            var guidance = QuestGuidance.Instance;
            Assert(guidance != null && guidance.IsGuiding && guidance.GuidedQuestId == GameIds.RQ_06, "'Dẫn đường' starts guidance for RQ_06");
            Assert(!phone.IsOpen && InputContextManager.Current == InputContext.Exploration, "Phone closes after starting guidance");

            var beacon = QuestGuidance.FindBeaconFor(GameIds.RQ_06);
            Assert(guidance != null && beacon != null && guidance.CurrentTarget == beacon.transform && guidance.TargetIsFinal,
                "Target resolves to the RQ_06 beacon");
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            Assert(minimap != null && minimap.GetQuestMarkerColor(GameIds.RQ_06) == CampusMinimapHud.QuestGuidedColor,
                "Minimap marker of the guided quest turns yellow");

            Assert(Mathf.Approximately(stats.Stamina, snapStamina) && Mathf.Approximately(stats.Sanity, snapSanity)
                && slot.coins == snapCoins && slot.knowledge == snapKnowledge,
                "Browsing the jobs app and guiding changes no stats");
        }

        static void CampusStage1()
        {
            var guidance = QuestGuidance.Instance;
            var beacon = QuestGuidance.FindBeaconFor(GameIds.RQ_06);
            Assert(beacon != null && beacon.IsBeaconVisible && beacon.IsGuidedTarget,
                "Guided beacon stays visible and pulses even while RQ_06 is on cooldown");

            var arrow = UnityEngine.Object.FindAnyObjectByType<GuidanceArrow>(FindObjectsInactive.Include);
            Assert(arrow != null && arrow.IsArrowVisible
                && Mathf.Abs(arrow.DistanceFromPlayer - GuidanceArrow.OrbitRadius) <= 7f,
                $"Yellow arrow circles the player toward a far target (visible={arrow?.IsArrowVisible}, radius={arrow?.DistanceFromPlayer:0})");

            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            Assert(minimap != null && !minimap.IsCaptionVisible, "Minimap shows no caption out in the courtyard");
            Assert(minimap != null && minimap.TargetDotRadius >= 0f && minimap.TargetDotRadius <= minimap.ViewportRadius,
                $"Guided target stays inside the round minimap (r={minimap?.TargetDotRadius:0} of {minimap?.ViewportRadius:0})");

            var ch1 = UnityEngine.Object.FindAnyObjectByType<Chapter1Controller>();
            var walker = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            if (ch1 != null && walker != null && minimap != null)
            {
                Vector3 outside = walker.transform.position;
                ch1.TransitionPlayerToZone(Chapter1Zone.CorridorFloor2, outside);
                minimap.SendMessage("LateUpdate");
                Assert(minimap.CaptionText == "Tòa B · Tầng 2", $"Inside a building the caption names it ({minimap.CaptionText})");
                ch1.TransitionPlayerToZone(Chapter1Zone.CourtyardArea01, outside);
                minimap.SendMessage("LateUpdate");
                Assert(!minimap.IsCaptionVisible, "Leaving the building hides the caption");
            }

            // Every quest resolves a target from Scene_Campus.
            var unresolved = new List<string>();
            foreach (var id in RepeatableQuestGuideTable.QuestIds)
            {
                guidance.StartGuidance(id);
                guidance.ResolveTarget();
                RepeatableQuestGuideTable.TryGet(id, out var entry);
                bool ok = guidance.CurrentTarget != null
                    && (entry.IsCampus ? guidance.CurrentTarget.GetComponent<WorldQuestBeacon>() != null
                                         // Indoor quests (B204) lead to the building entrance first.
                                         || guidance.CurrentTarget.GetComponent<AreaPortalInteractable>() != null
                                         || guidance.CurrentTarget.GetComponent<CampusBuildingLecturePortal>() != null
                                       : guidance.CurrentTarget.GetComponent<CampusBus08Interactable>() != null);
                if (!ok) unresolved.Add(id);
            }
            Assert(unresolved.Count == 0, $"All 12 quests resolve a target from Scene_Campus (dorm quests → VinBus 08 stop) (bad=[{string.Join(", ", unresolved)}])");

            // Toggle stops guidance.
            guidance.StartGuidance(GameIds.RQ_09);
            guidance.ToggleGuidance(GameIds.RQ_09);
            Assert(!guidance.IsGuiding, "Pressing 'Dẫn đường' again on the same quest stops guidance");

            // Bus stop is not a final target: standing on it keeps guidance running.
            guidance.StartGuidance(GameIds.RQ_10);
            guidance.ResolveTarget();
            Assert(guidance.CurrentTarget != null && !guidance.TargetIsFinal, "RQ_10 from campus leads to the VinBus 08 stop (not final)");
            Teleport(guidance.CurrentTarget != null ? guidance.CurrentTarget.position : Vector3.zero);
        }

        static void CampusStage2()
        {
            var guidance = QuestGuidance.Instance;
            Assert(guidance.IsGuiding && guidance.GuidedQuestId == GameIds.RQ_10, "Guidance keeps running at the intermediate bus stop");

            // Arriving at the final target stops guidance (checked on the next frames).
            guidance.StartGuidance(GameIds.RQ_12);
            guidance.ResolveTarget();
            var target = guidance.CurrentTarget;
            Assert(target != null && guidance.TargetIsFinal, "RQ_12 resolves to its beacon on campus");
            if (target != null) Teleport(target.position);
            stage = 3;
            EditorApplication.delayCall += WaitArrive;
        }

        static double arriveStart;
        static void WaitArrive()
        {
            arriveStart = EditorApplication.timeSinceStartup;
            EditorApplication.update += ArriveTick;
        }

        static void ArriveTick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= ArriveTick; return; }
            if (EditorApplication.timeSinceStartup - arriveStart < 0.9) return;
            EditorApplication.update -= ArriveTick;
            var guidance = QuestGuidance.Instance;
            Assert(guidance != null && !guidance.IsGuiding, "Guidance stops on arrival within interaction range of the final target");
            FinishNow();
        }

        static void Teleport(Vector3 pos)
        {
            var explorer = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            if (explorer == null) return;
            var body = explorer.GetComponent<Rigidbody2D>();
            var p = new Vector3(pos.x, pos.y - 0.6f, explorer.transform.position.z);
            explorer.transform.position = p;
            if (body != null) { body.position = p; body.linearVelocity = Vector2.zero; }
        }

        // ---------------------------------------------------------------- DormStreet

        static void DormStage0()
        {
            SeedSlot(2, "Phạm Gia Bảo", HometownId.QuangNgai, GameIds.SCENE_DORM_STREET);
            var canvas = FindHudCanvas("DormStreetHudCanvas");
            Assert(canvas != null, "Scene_DormStreet HUD canvas found");
            if (canvas == null) return;

            var hud = canvas.GetComponent<CharacterPlaygroundHud>();
            hud?.RefreshLabels();
            Assert(hud != null && hud.CompactHeader && hud.StudentTitleText.text.Contains("Quảng Ngãi"),
                $"Compact header shows the Quảng Ngãi hometown ({hud?.StudentTitleText?.text})");

            CheckLayout(canvas, expectMinimap: false);
            CheckIconButtonsAndPause(canvas);
            var phone = CheckPhoneHomeAndApps();
            if (phone == null) return;
            CheckPhoneModalBehaviour(phone, canvas.transform);
            phone.OpenApp(PhoneOverlayUI.PhoneScreen.Jobs);
            Assert(phone.JobsApp != null && phone.JobsApp.RowCount == 12, "Jobs app lists 12 quests in DormStreet too");
            Assert(phone.JobsApp != null && phone.JobsApp.GetRowStatusText(GameIds.RQ_06).Contains("Trường"),
                $"Campus quest notes the other area from DormStreet ({phone.JobsApp?.GetRowStatusText(GameIds.RQ_06)})");
            phone.Close();
        }

        static void DormStage1()
        {
            var guidance = QuestGuidance.EnsureInstance();
            var unresolved = new List<string>();
            foreach (var id in RepeatableQuestGuideTable.QuestIds)
            {
                guidance.StartGuidance(id);
                guidance.ResolveTarget();
                RepeatableQuestGuideTable.TryGet(id, out var entry);
                var t = guidance.CurrentTarget;
                bool ok;
                if (entry.IsCampus) ok = t != null && t.GetComponent<BusStop08Interactable>() != null && !guidance.TargetIsFinal;
                else ok = t != null && (t.GetComponent<WorldQuestBeacon>() != null || t.GetComponent<DormDoorPortalInteractable>() != null);
                if (!ok) unresolved.Add(id);
            }
            Assert(unresolved.Count == 0, $"All 12 quests resolve a target from DormStreet (campus quests → VinBus 08 stop) (bad=[{string.Join(", ", unresolved)}])");

            guidance.StartGuidance(GameIds.RQ_10);
            guidance.ResolveTarget();
            Assert(guidance.CurrentTarget != null && guidance.TargetIsFinal
                && guidance.CurrentTarget.GetComponent<WorldQuestBeacon>() != null, "RQ_10 leads straight to the trà đá beacon");

            guidance.StartGuidance(GameIds.RQ_08);
            guidance.ResolveTarget();
            bool playerOutside = !QuestGuidance.IsInterior(UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>().transform.position);
            Assert(guidance.CurrentTarget != null && (!playerOutside || guidance.CurrentTarget.GetComponent<DormDoorPortalInteractable>() != null),
                "Interior quest (RQ_08) leads to the dorm door first when the player is outside");
            guidance.Stop();
        }

        // ---------------------------------------------------------------- finish

        static void Finish()
        {
            if (stage == 3) return; // CampusStage2 hands off to ArriveTick
            FinishNow();
        }

        static void FinishNow()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SessionState.SetBool(ActiveKey, false);
            QuestGuidance.Instance?.Stop();
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            GameEventManager.ClearAllListeners();
            InputContextManager.ResetToExploration();

            if (!string.IsNullOrEmpty(saveRoot) && Directory.Exists(saveRoot))
            {
                try { Directory.Delete(saveRoot, true); }
                catch { /* best-effort temp cleanup */ }
            }

            Debug.Log($"HUD_PHONE_JOBS_VERIFY_SUMMARY ({SessionState.GetString(ModeKey, "Campus")}): passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
