# Design: Chương 2 — Hòa nhập (`add-chapter2-integration`)

## Kiến trúc tổng thể

- **Scene**: `src/Assets/Game/Scenes/Chapter2_Integration.unity` (đăng ký trong `EditorBuildSettings`), tái sử dụng toàn bộ khuôn viên Đông Hòa (`CampusSceneBuilder.PopulateDongHoaCampusWorld`) ở gốc tọa độ `(0, 0)` và bố trí nội thất `AREA-06` (Quán nước / Khu sinh hoạt CLB) ở vùng độc lập `(120, 0)` với nền viền tối ấm.
- **Hệ thống dùng chung tái sử dụng**: `GameSession`, `SaveSlotManager`, `InputContextManager`, `PlayerExplorer`, `InteractionDetector`, `DialogueRunner`, `MemoryJournalUI`, `MemoryToastUI`, `PhoneOverlayUI`, `CampusMinimapHud`, `PauseAndMapOverlayUI`, `MinigameHintController`.
- **Cập nhật `MinigameHintController`**: bảo toàn `InputContext.MinigameUI` khi mở/đóng Gợi ý ngay trong modal `MG-04` (không rơi về `Exploration` và `Esc` khi đang mở Gợi ý chỉ đóng Gợi ý, không đóng `MG-04`).

## Luồng trạng thái `Q-06` / `MG-04`

1. Chưa nhận `Q-06`: tương tác `NPC-01` Vy tại `AREA-06` → nhận đơn **Trà đào đá** (`FLAG_Q06_ACCEPTED`, thêm `Q-06` vào `activeQuests`).
2. Tương tác Quầy pha nước (`DrinkCounterInteractable`): mở `DrinkMixMinigameUI` (`MG-04`, khóa di chuyển nền bằng `InputContext.MinigameUI`).
   - Phiếu 2 bước cố định: `Bước 1: Trà đào` → `Bước 2: Đá viên`.
   - 3 nút nguyên liệu (`Trà đào`, `Sữa tươi`, `Đá viên`) hỗ trợ chuột và phím mũi tên + `E`/`Enter`.
   - Chọn sai: xóa lựa chọn đơn hiện tại, hiện thông báo chữ rõ bước chưa khớp, không phạt.
   - Rời khi chưa thắng: đặt lại từ bước 1 (không lưu bước dở).
   - Thắng đủ 2 bước: ghi `MG-04` vào `wonMinigames`, đặt `carryingItem = CarryingItemId.Drink`, tự lưu (`SaveCurrentSlot()`), hiện huy hiệu **Đang cầm ly Trà đào đá** trên HUD. Chưa hoàn thành `Q-06`, chưa mở `MEM-03`, chưa cộng quan hệ.
3. Thoát và tải lại lúc đang mang ly: khôi phục `carryingItem == Drink` ở điểm an toàn, không bắt pha lại, chưa tự giao.
4. Giao ly cho Vy (`ch2_vy_q06_deliver.json`): khép thoại → xóa `carryingItem = None`, đặt `Q-06_DONE`, mở `MEM-03` một lần, áp dụng `REL_NPC01_Q06` (`+1` `NPC-01`, idempotent), bật dấu vết môi trường `club-flyer-drink-trace` tại bàn CLB, tự lưu.
5. Sau `MEM-03`: trò chuyện lại với Vy tại `AREA-06` → chạy `DIA-01` (`ch2_vy_dia01_reminisce.json`, đặt `FLAG_DIA01_DONE`, không cộng trang/quan hệ).
6. Cổng Chương 2 → Chương 3: mở khi `Q-06_DONE`, cho gặp `NPC-02` Anh Tuấn ở sân, ghi `currentChapter = 3`, lưu và mở thông báo tin nhắn Mẹ trên Điện thoại.
