## Why

Ba scene mở đầu (`Scene_HometownStation`, `Scene_DormStreet`, `Scene_Campus`) đã có nội dung chơi nhưng chưa có lớp dẫn chuyện: người chơi vào thẳng cảnh, không biết mình đang ở mốc nào, chưa được giới thiệu bốn chỉ số sinh tồn và không được chỉ chỗ nhận Thẻ sinh viên hay tìm lớp `B204`. Người chơi lần đầu dễ đứng giữa sân trường mà không biết bước tiếp theo.

Change này thêm lớp dẫn nhập theo **Giai đoạn 1** của kế hoạch GĐ1–GĐ2 (`docs/ke-hoach-gd1-gd2-2-nguoi.md`): Bến xe → về Xóm trọ → Cổng KHTN Cơ sở 2 nhận Thẻ sinh viên → nhiệm vụ **"Tìm phòng học & Buổi học đầu tiên"** tại Tòa B / lớp `B204` (học bốn chỉ số HUD ngay trong buổi học đầu tiên) → mở vòng lặp 12 nhiệm vụ lặp lại của GĐ2. Mọi mốc phát một lần cho mỗi ô lưu, bỏ qua được, và không phát thưởng trùng. Change cũng gỡ hẳn lớp nội dung Chương 2 Hòa nhập cũ (cổng chương, `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, tin nhắn Mẹ mở Chương 2/3, scene `Chapter2_Integration`) để dẫn nhập chỉ còn đúng kế hoạch GĐ1–GĐ2.

## What Changes

- Thêm thẻ tiêu đề (title card) 3–4 giây, bỏ qua được, cho ba mốc lớn: bến xe rồi lên xe rời quê, sáng hôm sau ở Xóm trọ Làng Đại học Thủ Đức, ngày đầu ở KHTN Cơ sở 2 Đông Hòa. Mỗi mốc chỉ hiện một lần cho mỗi ô lưu.
- Thêm đoạn bay camera giới thiệu khuôn viên khoảng 15 giây khi lần đầu vào `Scene_Campus`, bao quát Tòa Điều Hành → cổng trường → Vườn Điều/Hồ trung tâm → các tòa học → Tòa B, bỏ qua được bằng phím hoặc nút trên màn hình, và không ảnh hưởng điều khiển sau khi kết thúc.
- Dựng chuỗi dẫn nhập khuôn viên hai bước: (1) nhận Thẻ sinh viên nhựa tại Tòa Điều Hành cạnh cổng trường (chuyến VinBus 08 đầu chỉ miễn phí vé, không tự cấp thẻ); (2) tới Tòa B, lên Tầng 2 vào đúng lớp `B204` làm nhiệm vụ **"Tìm phòng học & Buổi học đầu tiên"**. Hoàn tất buổi học ghi `Q-01`, `MEM-01`, `STORY_FIRST_LESSON` và chuyển mục tiêu HUD sang vòng lặp nhiệm vụ lặp lại GĐ2.
- Gộp lời hướng dẫn bốn chỉ số HUD (Xu → Thể lực → Tinh thần → Kiến thức, mỗi dòng spotlight đúng ô chỉ số) vào mạch thoại chào lớp ở `B204` (`ch1_classroom_b204_welcome.json`); `npc01_vy_intro.json` chỉ còn làm quen `Q-02`/`MEM-02`, `npc02_tuan_intro.json` chỉ còn chỉ căn tin/dấu nhiệm vụ và `MEM-04`, không còn cờ hướng dẫn riêng; sau khi có `MEM-04`, Anh Tuấn chuyển sang `npc02_tuan_chat.json`.
- Giữ tin nhắn Mẹ ngày đầu ở Xóm trọ (mở Điện thoại bằng `P`), độc thoại nhập cảnh và nhắc chạy nhanh `Shift`; bỏ hoàn toàn hai tin nhắn Mẹ mở Chương 2/3 cũ và mọi mục tiêu/cổng chuyển Chương 2.
- Ghi mọi mốc dẫn nhập vào `SaveSlotData.storyFlags` của ô đang chơi để không phát lại khi tải lại; ô lưu cũ đã có `Q-01` được coi tương đương `STORY_FIRST_LESSON`. Không thêm trang Kỷ niệm, không đổi mức quan hệ, không thêm NPC hay nhiệm vụ ngoài kế hoạch.
- Gỡ hẳn khỏi game và repo: scene `Chapter2_Integration` cùng script/scene/build asset Chương 2 cũ, cổng Chương 1→2, `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, `MEM-03` nguồn CLB cũ; giữ thư mục `Assets/Game/Art/Chapter2/` cho tài nguyên căn tin/trà đá GĐ2 đang tái sử dụng.
- Ngoài phạm vi của change này: dẫn chuyện phản ứng theo đời sống sinh viên (giới nghiêm, mưa, overthinking) và toàn bộ GĐ3–GĐ5 (Gacha, ba khu vực cấm, thi boss, ba ending mới).

## Capabilities

### New Capabilities

Không thêm capability mới.

### Modified Capabilities

- `presentation-interface`: thêm thẻ tiêu đề, độc thoại nội tâm không khóa di chuyển, làm nổi bật ô chỉ số được nhắc, và quy tắc tin nhắn điện thoại đến một lần.
- `story-progression`: thêm các mốc dẫn nhập một lần theo scene, tách biệt theo ô lưu, chuyển tiếp sang vòng lặp nhiệm vụ GĐ2 sau buổi học đầu tiên, không còn cổng chương Chương 2/3.
- `dialogue-relationships`: đưa lời hướng dẫn bốn chỉ số vào buổi học đầu tiên ở `B204`, giữ lời giới thiệu của Cô chủ trọ, và gắn hội thoại tự do của hai NPC với nguồn Kỷ niệm/quan hệ hiện có.
- `world-exploration`: thêm đoạn bay camera lần đầu vào khuôn viên, chỉ dẫn vị trí tạm cho bước nhận Thẻ sinh viên và bước Tòa B / `B204`, và bỏ toàn bộ khu/cổng Chương 2 cũ.

## Impact

- Mã và tài nguyên trong `src/Assets/Game/Story/` (điều phối dẫn chuyện, thẻ tiêu đề, độc thoại, làm nổi bật HUD, bay camera), nội dung thoại trong `src/Assets/Game/Resources/Content/Dialogues/` và tin nhắn điện thoại.
- Điểm chạm vào hệ thống dùng chung: `GameIds` (cờ dẫn nhập; xoá mã Chương 2 cũ), `SaveSlotData.storyFlags` (không đổi schema lưu), `SurvivalHudUI` (làm nổi bật ô chỉ số), `PhoneOverlayUI` (tin nhắn theo cờ), `DormStreetController` (ưu tiên banner mục tiêu của dẫn nhập), `Chapter1Controller` (tạm nhường điều khiển camera khi bay giới thiệu; mục tiêu "Tìm phòng học & Buổi học đầu tiên"), `CampusMinimapHud`/`WorldQuestBeacon` (dấu chỉ dẫn tạm; bỏ nhánh Chương 2), `PauseAndMapOverlayUI`, `MainMenuController`, `DormStreetSceneBuilder` và `CampusExpansionSceneBuilder`/`Chapter1SceneBuilder` (gắn thành phần dẫn chuyện, bỏ cổng chương).
- Xoá `src/Assets/Game/Chapter2/`, `ChapterGateInteractable.cs`, `Editor/Chapter2SceneBuilder.cs`, `Editor/Verifiers/Chapter2IntegrationVerifier.cs`, `Scenes/Chapter2_Integration.unity` cùng `.meta`, 6 material `Ch1_Ch2_*`, 10 file thoại `ch2_*`; cập nhật `EditorBuildSettings.asset`.
- Verifier Play Mode trong `src/Assets/Game/Editor/Verifiers/` (`StoryDirectorVerifier`, `Chapter1FirstDayVerifier`, `MainMenuSaveSlotsVerifier`) kiểm tra mốc chỉ phát một lần, tải lại không phát lại, bỏ qua được, trả điều khiển về khám phá và chuỗi Thẻ SV → `B204` với đủ bốn khoá HUD.
- Đối chiếu [openspec/decisions.md](../../decisions.md): `D-05`, `D-14`, `D-12`; nguồn chuẩn GĐ1–GĐ2 là [docs/ke-hoach-gd1-gd2-2-nguoi.md](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md).
- Không đổi engine, gói phụ thuộc, số NPC chính, hai quê, 9 trang Kỷ niệm hay 3 ô lưu.
