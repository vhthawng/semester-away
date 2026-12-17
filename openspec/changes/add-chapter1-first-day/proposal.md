# Proposal: Chương 1 — Ngày đầu (`AREA-01`, `AREA-03`, `Q-01`, `Q-02`, `MG-03`)

## Why

Sau khi đã có nền tảng Menu 3 ô lưu, Tạo nhân vật, Hệ thống Khám phá/Hội thoại và Sổ Kỷ niệm ở Bước 0–3, dự án cần hiện thực hóa **Chương 1: Ngày đầu** hoàn chỉnh theo [story-progression](../../specs/story-progression/spec.md), [minigames](../../specs/minigames/spec.md) và [world-exploration](../../specs/world-exploration/spec.md) — tạo vòng chơi đầu tiên trọn vẹn từ tin nhắn mở đầu của Mẹ (`FAM-01`) tại cổng trường đến khi tìm đúng phòng `B204` và kết bạn với `NPC-01` (Vy).

> **Ghi chú phạm vi hiện hành:** change này được viết theo mô hình 5 chương cũ. Cổng Chương 1 → Chương 2 (`ChapterGateInteractable`), tin nhắn chuyển chương của Mẹ và `currentChapter = 2` đã bị gỡ khỏi game. Luồng hiện hành đi theo [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) và change `add-story-director-onboarding`: Thẻ sinh viên → buổi học đầu tiên ở `B204` cùng bốn chỉ số HUD → vòng 12 nhiệm vụ lặp lại.

## What Changes

- Tạo nguồn tài nguyên **32-bit Hi-Bit Pixel Art** cho Chương 1 bám sát ảnh thực tế KHTN Cơ sở 2: chân dung **Mẹ (`FAM-01`)** hiền hậu, cửa lớp `F.106`/`B204`, bảng xanh giảng đường, bộ bàn ghế gỗ khung xám, cột hành lang cam đào và tile sàn/tường nội thất (`48×48`).
- Xây dựng hệ thống runtime trong `src/Assets/Game/Chapter1/`:
  - `MomMessageOverlayUI` (mẩu tin nhắn đầu ngày của `FAM-01`, đọc theo nhịp người chơi, không timer; tin nhắn chuyển chương cũ đã gỡ).
  - `MinigameHintController` & `RoomSearchMinigame` (`MG-03` Tìm phòng trong hành lang `AREA-03`, không đồng hồ đếm ngược, gợi ý mở ngay mọi lúc và đóng giữ nguyên vị trí, phản hồi chữ + nổi biển khi chọn sai cửa, hoàn tất ở `B204` mở `MEM-01` + `Q-01_DONE` + dấu phấn `"Chào lớp mới"` trên bảng).
  - `ClassroomDoorInteractable`, `AreaPortalInteractable` (hỗ trợ hoàn thành `Q-01` và `Q-02` theo mọi thứ tự). `ChapterGateInteractable` từng có trong change này đã bị xóa cùng cổng Chương 2.
  - `PauseAndMapOverlayUI` (`Esc` mở menu tạm dừng + **Bản đồ trường tĩnh** hiển thị khu hiện tại và khu mục tiêu, đóng trả về menu tạm dừng).
- Bổ sung dữ liệu thoại JSON Chương 1 (`ch1_schedule_board.json`, `ch1_corridor_sign.json`, `ch1_classroom_b204_welcome.json`, `ch1_vy_after_q02.json`, `ch1_vy_after_q02_hometalk.json`).
- Dựng scene `src/Assets/Game/Scenes/Chapter1_FirstDay.unity` gồm 3 khu nối liền logic (`AREA-01` Cổng & Sân trước, `AREA-03` Hành lang Tầng 2, `AREA-03` Giảng đường `B204`) và nối luồng `MainMenu` / `CharacterCreate` → `Chapter1_FirstDay`.
- Bổ sung kiểm thử Play Mode tự động (`Chapter1FirstDayVerifier`) kiểm chứng đủ 2 thứ tự làm quest, Gợi ý `MG-03`, thử cửa sai, dấu vết môi trường, lưu/tải không phát thưởng lặp và Pause/Bản đồ trường.

## Impact

- Giữ nguyên mọi spec P0 hiện hành (`story-progression`, `minigames`, `world-exploration`, `dialogue-relationships`, `memory-journal`, `save-slots`, `presentation-interface`).
- Giữ ổn định `GameIds` (`Q-01`, `Q-02`, `MG-03`, `MEM-01`, `MEM-02`, `AREA-01`, `AREA-03`, `NPC-01`, `FAM-01`) và định dạng `SaveSlotData` (`schemaVersion = 1`).
