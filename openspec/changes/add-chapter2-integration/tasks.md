# Tasks: Chương 2 — Hòa nhập (`add-chapter2-integration`)

## 1. OpenSpec & Tài nguyên 32-bit Hi-Bit

- [x] 1.1 Khởi tạo OpenSpec change `add-chapter2-integration` (`proposal.md`, `design.md`, `tasks.md`).
- [x] 1.2 Sinh và chuyển đổi sang 32-bit Hi-Bit (`PPU = 48`, `Point`, `Uncompressed`): quầy pha nước, bàn sinh hoạt CLB, bảng thông báo CLB, dấu vết tờ sinh hoạt + ly nước, 3 trạng thái ly nước + 3 nguyên liệu `MG-04`, tile sàn/tường `AREA-06`.
- [x] 1.3 Cập nhật `GameCharacterSpriteImporter.cs` cho `Assets/Game/Art/Chapter2/`.

## 2. Contracts, Hội thoại & Runtime Chương 2

- [x] 2.1 Cập nhật `GameIds.cs` (cờ Chương 2) và `MinigameHintController.cs` (bảo toàn ngữ cảnh `MinigameUI` khi mở Gợi ý trong `MG-04`).
- [x] 2.2 Tạo 6 file JSON hội thoại Chương 2 (`ch2_vy_q06_request`, `ch2_vy_q06_waiting`, `ch2_vy_q06_deliver`, `ch2_vy_dia01_reminisce`, `ch2_club_board`, `ch2_tuan_gate_intro`).
- [x] 2.3 Viết `DrinkMixMinigameUI.cs` (`MG-04`), `DrinkCounterInteractable.cs`, `Chapter2PortalInteractable.cs` và `Chapter2Controller.cs`.
- [x] 2.4 Nối chuyển cảnh Chương 1 → Chương 2 và `MainMenuController` tải `Chapter2_Integration` khi `currentChapter >= 2`.

## 3. Scene & Kiểm chứng Play Mode

- [x] 3.1 Viết `Chapter2SceneBuilder.cs` dựng `Chapter2_Integration.unity` và đăng ký vào `EditorBuildSettings`.
- [x] 3.2 Viết `Chapter2IntegrationVerifier.cs`, chạy rebuild và kiểm chứng đủ 5 bộ Play Mode verifier + `openspec validate`.
