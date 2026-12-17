# Tasks: Chương 1 — Ngày đầu (`add-chapter1-first-day`)

## 1. Tài nguyên 32-bit Hi-Bit & OpenSpec

- [x] 1.1 Khởi tạo OpenSpec change `add-chapter1-first-day` (`proposal.md`, `design.md`, `tasks.md`).
- [x] 1.2 Sinh và chuyển đổi sang 32-bit Hi-Bit: chân dung `FAM-01` (Mẹ), cửa lớp KHTN, bảng xanh, bàn ghế giảng đường, cột hành lang cam đào và tile sàn/tường nội thất (`48×48`).
- [x] 1.3 Cập nhật `GameCharacterSpriteImporter.cs` cho `Assets/Game/Art/Chapter1/` và `NPC/Me/`.

## 2. Contracts, Hội thoại & Runtime Chương 1

- [x] 2.1 Cập nhật `GameIds.cs`, `MemoryCatalog.cs` (`momPortrait`), `DialogueRunner.cs` (`FAM-01`) và bổ sung 5 file JSON thoại Chương 1.
- [x] 2.2 Viết `MomMessageOverlayUI.cs`, `MinigameHintController.cs`, `RoomSearchMinigame.cs` (`MG-03`), `ClassroomDoorInteractable.cs`, `AreaPortalInteractable.cs`, `ChapterGateInteractable.cs`, `PauseAndMapOverlayUI.cs` và `Chapter1Controller.cs`. *(`ChapterGateInteractable.cs` sau đó đã bị xóa cùng cổng Chương 2 cũ.)*
- [x] 2.3 Nối luồng `MainMenuController.cs` / `CharacterCreateSceneBuilder.cs` sang `Chapter1_FirstDay` và giữ tương thích các verifier cũ.

## 3. Scene & Kiểm chứng Play Mode

- [x] 3.1 Viết `Chapter1SceneBuilder.cs` dựng `Chapter1_FirstDay.unity` và đăng ký vào `EditorBuildSettings`.
- [x] 3.2 Viết `Chapter1FirstDayVerifier.cs`, chạy rebuild tất cả scene, chạy đủ 4 bộ Play Mode verifier + `openspec validate` và kiểm tra trực quan ảnh chụp thực tế.

## 4. Nâng cấp khuôn viên Đông Hòa, Điện thoại, Minimap, Tòa B 3 tầng & Lớp B204

- [x] 4.1 Nối toàn bộ khuôn viên Đông Hòa (`CampusSceneBuilder.PopulateDongHoaCampusWorld`) vào `Chapter1_FirstDay.unity`, đưa `NPC-01` Vy và `NPC-02` Anh Tuấn về đúng vị trí, loại bỏ bảng thông báo giả và trụ cam hành lang.
- [x] 4.2 Thay popup Mẹ & bảng lịch học bằng `PhoneOverlayUI` (`[P]`, chấm đỏ thông báo chưa đọc, 2 tab Tin nhắn Mẹ / Lịch học KHTN) và bổ sung `CampusMinimapHud` trực tiếp ở góc dưới trái.
- [x] 4.3 Nâng cấp hành lang Tòa B lên 3 tầng (`B101–B104`, `B201–B204`, `B301–B304`) với cầu thang lên/xuống và ban công nhìn ra khuôn viên.
- [x] 4.4 Nâng cấp lớp `B204` với Giảng viên (`NPC-LECTURER`, chân dung + sprite 32-bit trên bục gỗ), Vy ngồi bàn đầu, 4×3 (12) bàn, máy lạnh, màn chiếu và chạy lại toàn bộ 4 bộ Play Mode verifier (80/80 PASS).
