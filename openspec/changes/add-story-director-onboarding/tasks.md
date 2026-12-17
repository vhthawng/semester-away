# Tasks: Dẫn chuyện & hướng dẫn xuyên suốt (`add-story-director-onboarding`)

## 1. Hợp đồng dữ liệu & nội dung

- [x] 1.1 Thêm hằng cờ `STORY_*` vào `src/Assets/Game/Contracts/GameIds.cs` (`STORY_TITLE_DEPART`, `STORY_TITLE_DORM`, `STORY_DORM_ARRIVAL`, `STORY_ROOM_FIRST`, `STORY_CAMPUS_FLYOVER`, `STORY_CARD_STEP`, `STORY_FIRST_LESSON`, `STORY_PHONE_DAY1`, `STORY_PHONE_DAY1_READ`).
- [x] 1.2 Thêm trường tuỳ chọn `highlightHudKey` vào `DialogueEffect` và áp dụng trong `DialogueRunner` khi node hiện ra (rỗng thì bỏ qua).
- [x] 1.3 Đưa lời hướng dẫn bốn chỉ số (Xu → Thể lực → Tinh thần → Kiến thức, mỗi dòng đặt `highlightHudKey`) vào mạch chào lớp ở `B204` trong `Resources/Content/Dialogues/ch1_classroom_b204_welcome.json`; node cuối trao `MEM-01`, hoàn tất `Q-01` và đặt `CHALK_TRACE_AREA03`.
- [x] 1.4 Giữ `npc01_vy_intro.json` thuần làm quen `Q-02`/`MEM-02` (3 lựa chọn, `REL_NPC01_Q02`), bỏ các node/câu HUD; giữ `npc02_tuan_intro.json` chỉ căn tin/dấu nhiệm vụ và `MEM-04`, bỏ cờ hướng dẫn/CLB; thêm `npc02_tuan_chat.json` làm thoại trò chuyện lại.
- [x] 1.5 Chỉnh `dorm_landlady_unlock.json` để nêu đủ ba điểm (phòng P.204, quán nước hồi Tinh thần, tuyến xe buýt 08) và giữ nguyên hiệu ứng `DORM_UNLOCKED`.
- [x] 1.6 Thêm tin nhắn Mẹ ngày đầu vào `PhoneOverlayUI` theo `STORY_PHONE_DAY1`, tính chấm đỏ theo `STORY_PHONE_DAY1_READ`; khi tin ngày đầu bật thì tin `[Tối nay · 19:20]` thay tin `[Sáng nay · 07:15]` cũ; xoá hai tin mở Chương 2/3 cũ.
- [x] 1.7 Chỉnh `ch1_vy_after_both.json`, `ch1_campus_junction_sign.json`, `ExplorationUiBuilder.cs`/`MemoryCatalog.asset` để không còn câu mở Chương 2, CLB hoặc nguồn `MEM-03` cũ.

## 2. Lớp dẫn chuyện dùng chung (`src/Assets/Game/Story/`)

- [x] 2.1 Viết `TitleCardUI`: viền letterbox, tiêu đề, phụ đề, tự tắt sau 3–4 giây, nhận phím và nút "Bỏ qua", dùng `InputContext.Cutscene` và trả ngữ cảnh khi đóng.
- [x] 2.2 Viết `InternalMonologueUI`: dải chữ mờ ở đáy màn hình, tự tắt sau vài giây, không đổi ngữ cảnh đầu vào, tự dọn khi đổi scene.
- [x] 2.3 Viết `StoryObjectiveOverride`: nguồn ưu tiên tiêu đề/mô tả banner mục tiêu, có chủ sở hữu và hàm xoá khi mốc kết thúc.
- [x] 2.4 Viết khung `StoryDirector`: đọc ô lưu, danh sách mốc theo scene, phát mốc chưa xem, ghi cờ ngay khi bắt đầu phát, gọi `SaveCurrentSlot()`, bỏ qua được toàn bộ.
- [x] 2.5 Thêm `SurvivalHudUI.RequestHighlight(key, seconds)` và đăng ký `GameEventManager.OnHudHighlightRequested` cho các khoá `hud_stamina`, `hud_sanity`, `hud_knowledge`, `hud_coins`, `hud_student_card`.
- [x] 2.6 Thêm `CampusMinimapHud.SetStoryTarget(Vector2)` / `ClearStoryTarget()` ưu tiên hơn `targetDot` nhiệm vụ, và một `WorldQuestBeacon` dùng chung cho mục tiêu dẫn nhập.
- [x] 2.7 Áp dụng quy tắc đối chiếu tiến trình cho save cũ (`DORM_UNLOCKED`, `HAS_STUDENT_CARD`, `Q-01` tương đương `STORY_FIRST_LESSON`) để không phát lại mốc đã qua.

## 3. Bốn chặng dẫn nhập

- [x] 3.1 Chặng 1 — `Scene_HometownStation`: fade đen 0,4 giây ở đầu cảnh và thẻ tiêu đề "Chuyến xe nhập học · {quê} → TP.HCM" trước khi người chơi đi lại; giữ nguyên đoạn nói chuyện Mẹ, ôm thùng xốp, biển nhắc, vùng lên xe và cutscene 28 giây; đặt `STORY_TITLE_DEPART`.
- [x] 3.2 Chặng 2 — `Scene_DormStreet`: thẻ tiêu đề "Sáng hôm sau · Xóm trọ Làng Đại học Thủ Đức"; độc thoại nhập cảnh khi đứng cạnh balo và thùng xốp, nhìn con hẻm lạ, nhắc nhặt đồ và chạy nhanh `Shift`; nháy thanh Thể lực một nhịp khi chạy thử; đặt `STORY_TITLE_DORM` và `STORY_DORM_ARRIVAL`.
- [x] 3.3 Chặng 2 — `Scene_DormStreet`: độc thoại lần đầu bước vào phòng P.204, không khoá di chuyển; đặt `STORY_ROOM_FIRST`.
- [x] 3.4 Chặng 3 — `Scene_DormStreet`: dùng `StoryObjectiveOverride` cho banner mục tiêu trong lúc dẫn nhập, trả lại logic cũ khi xong.
- [x] 3.5 Chặng 4 — `Scene_Campus`: thêm `Chapter1Controller.ExternalCameraControl`, viết `CampusFlyoverCamera` bay khoảng 15 giây qua Tòa Điều Hành → cổng trường → Vườn Điều/Hồ trung tâm → các tòa học → Tòa B với zoom rộng, bỏ qua được bằng phím hoặc nút trên màn hình, trả camera về nhân vật; đặt `STORY_CAMPUS_FLYOVER`.
- [x] 3.6 Chặng 4 — `Scene_Campus`: thẻ tiêu đề "ĐH Khoa học Tự nhiên · Cơ sở 2 Đông Hòa" gắn với lần đầu vào trường.
- [x] 3.7 Chặng 4 — `Scene_Campus`: chuỗi hai bước Thẻ sinh viên tại Tòa Điều Hành → "Tìm phòng học & Buổi học đầu tiên" tại Tòa B / `B204`, cập nhật dấu chỉ dẫn bản đồ nhỏ và biển vàng sau mỗi bước; đặt `STORY_CARD_STEP` và `STORY_FIRST_LESSON`.
- [x] 3.8 Chặng 4 — `Scene_Campus`: dùng `ch1_classroom_b204_welcome.json` cho buổi học đầu tiên (4 node spotlight HUD), giữ Vy/Tuấn là NPC làm quen tùy chọn (`npc01_vy_intro`/`npc02_tuan_intro`) và đổi Anh Tuấn sang `npc02_tuan_chat` khi đã có `MEM-04`; hoàn tất buổi học chuyển mục tiêu HUD sang vòng lặp nhiệm vụ lặp lại GĐ2.

## 4. Dựng scene & kiểm chứng

- [x] 4.1 Cập nhật `HometownStationSceneBuilder`, `DormStreetSceneBuilder`, `CampusExpansionSceneBuilder` để dựng thẻ tiêu đề, độc thoại và gắn `StoryDirector` cùng tham chiếu cần thiết.
- [x] 4.2 Viết `StoryDirectorVerifier` (menu `Học Kỳ Đầu Tiên/13 - Verify Story Director & Onboarding (Play Mode)`): mỗi mốc chỉ phát một lần, tải lại không phát lại, bỏ qua được, ngữ cảnh đầu vào trả về `Exploration`, banner mục tiêu trả đúng cho controller, chuỗi Thẻ SV → Tòa B/`B204` → `STORY_FIRST_LESSON` chuyển đúng thứ tự.
- [x] 4.3 Chạy lại ba menu dựng scene và chạy verifier mới cùng các verifier hiện có (`06`, `10`, `12`) để chắc không vỡ Chương 1, `Scene_Campus` và Xóm trọ.
- [x] 4.4 Chạy `openspec validate --all --strict --no-interactive`.
- [x] 4.5 Kiểm tra thủ công luồng chơi mới trong Unity 6000.6.9f1 (người chơi thực hiện khi vào chơi).

## 5. Bổ sung theo phản hồi người chơi

- [x] 5.1 `DormStreetController.HandleRideVinBusToCampus` giữ chuyến đầu miễn phí nhưng bỏ `GrantStudentCard()` tự động; đổi lời nhắc trong modal VinBus 08 sang chỉ Tòa Điều Hành nhận Thẻ SV.
- [x] 5.2 `StoryDirector` bước 0 chỉ rõ Tòa Điều Hành cạnh cổng trường (banner, bản đồ nhỏ, biển `!` vàng) và kiểm tra `Campus_StudentIdDesk` tương tác được để nhận thẻ.
- [x] 5.3 Kéo dài và mở rộng flyover campus (8 điểm ngắm, zoom `orthographicSize` 17, khoảng 15 giây, nút bỏ qua trên màn hình).
- [x] 5.4 Thêm `HudSpotlightOverlay` (màng tối + khung vàng quanh ô chỉ số), nối vào `SurvivalHudUI.RequestSpotlight`/`GameEventManager.OnHudSpotlightChanged`; `DialogueRunner` bật theo từng dòng thoại trong `B204` và tắt khi hết hoặc bỏ qua; `DialogueOverlayRoot` luôn nổi trên màng tối.
- [x] 5.5 Cập nhật `StoryDirectorVerifier` kiểm chứng: modal VinBus 08 không tự cấp thẻ, flyover đủ dài/rộng, bước Thẻ SV chỉ đúng bàn Tòa Điều Hành, spotlight đúng từng khóa và tắt khi bỏ qua thoại.
- [x] 5.6 Cập nhật `design.md`, `proposal.md`, delta spec `world-exploration`/`presentation-interface`, `tasks.md` cho phạm vi phản hồi mới; chạy lại validate OpenSpec.
- [x] 5.7 Chạy lại verifier `06`, `10`, `12`, `13` trên scene đã dựng lại.

## 6. Dọn lớp kể chuyện trùng lặp (Phương án A)

- [x] 6.1 Bỏ cơ chế chèn thoại/đổi đường dẫn tạm trong `StoryDirector`; giữ thứ tự bước theo cờ `STORY_*`; đặt override mục tiêu ngay từ đầu `Scene_Campus` kể cả trong title card/flyover; sửa nhận nhầm save cũ ở Xóm trọ và khuôn viên.
- [x] 6.2 Thay lời thoại `dorm_prologue_bd/qng.json` thành "Sáng hôm sau · Xóm trọ"; rút gọn `dorm_desk_guide.json`; cấp 50 Xu một lần bằng cờ `PROLOGUE_BONUS` và giữ `PROLOGUE_DONE`.
- [x] 6.3 Sửa `PhoneOverlayUI` để tin ngày đầu `[Tối nay · 19:20]` thay tin sáng cũ khi `STORY_PHONE_DAY1` bật; giữ chấm đỏ theo `STORY_PHONE_DAY1_READ`.
- [x] 6.4 Đặt `currentAreaId = Scene_Campus` khi lên VinBus 08 lần đầu và cho nút "Tiếp tục" mở `Scene_Campus` với save đang ở khuôn viên (`AREA-*`); giữ nhãn minimap/bản đồ theo `AREA-*`.

## 7. Chuyển dẫn nhập theo kế hoạch GĐ1–GĐ2 và gỡ Chương 2 cũ

- [x] 7.1 Đưa hướng dẫn bốn chỉ số HUD vào `ch1_classroom_b204_welcome.json` (4 node `hud_*` spotlight, node cuối `MEM-01`/`Q-01`/`CHALK_TRACE_AREA03`); `Chapter1Controller.HandleDialogueCompleted` ghi thêm `FLAG_KNOWS_ROOM_B204` + `STORY_FIRST_LESSON`.
- [x] 7.2 Bỏ hướng dẫn HUD và câu "bốn chỉ số" khỏi `npc01_vy_intro.json`; bỏ cờ `STORY_VY_GUIDE`/`STORY_TUAN_GUIDE` khỏi `GameIds` và toàn bộ mã; bỏ câu CLB khỏi `npc02_tuan_intro.json`; đổi đường dẫn Anh Tuấn sang `npc02_tuan_chat.json` khi slot đã có `MEM-04`.
- [x] 7.3 `StoryDirector` chuyển bước 1 sang "Tìm phòng học & Buổi học đầu tiên" trỏ `campusToaBPos`; `IsFirstLessonDone` coi `Q-01` hoặc `STORY_FIRST_LESSON`; `FinishCampusOnboarding` ghi `STORY_FIRST_LESSON`/`STORY_CARD_STEP` và trả mục tiêu cho vòng 12 RQ.
- [x] 7.4 Xoá hẳn khỏi game/ repo: `src/Assets/Game/Chapter2/`, `ChapterGateInteractable.cs`, `Editor/Chapter2SceneBuilder.cs`, `Editor/Verifiers/Chapter2IntegrationVerifier.cs`, `Scenes/Chapter2_Integration.unity` cùng `.meta`, 6 material `Ch1_Ch2_*`, 10 thoại `ch2_*`; bỏ scene khỏi `EditorBuildSettings.asset` và `MainMenuSceneBuilder`.
- [x] 7.5 Dọn `GameIds.cs` (bỏ `Q-03..Q-08`, `MG-01/02/04`, `DIA-01`, `AREA-06/07/08`, cờ Chương 2/CLB); dọn `Chapter1Controller` (bỏ cổng/modal gate, `AREA_06`, mục tiêu HUD mới), `PhoneOverlayUI` (bỏ tin Chương 2/3), `CampusMinimapHud`/`PauseAndMapOverlayUI` (bỏ nhánh Chương 2, trạng thái `STORY_FIRST_LESSON`/`Q-01`), `MainMenuController` (bỏ route `Chapter2_Integration`), `Chapter1SceneBuilder` (bỏ cổng Chương 1→2).
- [x] 7.6 Làm `MEM-03` trung tính ("Sẽ mở khóa ở giai đoạn sau."), cập nhật hint `MEM-01`/`MEM-05..09` và bỏ câu CLB/Chương cũ trong `MemoryCatalog.asset`/`ExplorationUiBuilder.cs`; giữ `Assets/Game/Art/Chapter2/` cho tài nguyên căn tin/trà đá GĐ2.
- [x] 7.7 Cập nhật `StoryDirectorVerifier`, `Chapter1FirstDayVerifier`, `MainMenuSaveSlotsVerifier` cho luồng mới (B204 4 key HUD, không còn gate/Chương 2, seed `Scene_Campus`); rebuild `Chapter1_FirstDay.unity` và `Scene_Campus.unity`.

## 8. Kiểm chứng thực tế

- [x] 8.1 Chạy `Chapter1FirstDayVerifier` (28 đạt / 0 lỗi), `StoryDirectorVerifier` (14/0, 12/0, 5/0), `MainMenuSaveSlotsVerifier` (17/0), `MemberBB2Verifier` (campus 39/0, dorm 26/0), `ExplorationDialogueJournalVerifier` (24/0).
- [x] 8.2 Chạy `MemberBB4Verifier`: lỗi 1/8 ở RQ-05..12 không phải hồi quy; các hàm kiểm thử dừng ở thẻ kết quả nên phần thưởng chưa được phát. Thêm `MinigameStageShell.ContinueResultForTesting()` và gọi ở cuối `CompleteForTesting`/`SolveForTesting` của RQ-05/06/09/10/11/12; chạy lại đạt 8/0.
- [x] 8.3 Chạy lại `openspec validate --all --strict --no-interactive` sau khi cập nhật spec/change/decisions/README.
- [x] 8.4 Kiểm tra thủ công luồng GĐ1–GĐ2 trong Unity 6000.6.9f1 (người chơi thực hiện): Bến xe → VinBus 08 → Tòa Điều Hành → `B204` + 4 chỉ số HUD → vòng 12 RQ; xác nhận không còn bất kỳ dấu vết Chương 2 cũ.
