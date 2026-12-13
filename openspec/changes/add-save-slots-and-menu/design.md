## Context

Dự án Unity **6000.6.9f1** tại `src/` đã hoàn tất Bước 0 (`Contracts/`, `GameSession`, `UiTheme`, `UiFactory`, font tiếng Việt `Baloo 2` + `Be Vietnam Pro`, bộ sprite UI **Cozy Wood**) và Bước 2 (`CharacterCreate.unity` + `GamePlayground.unity` với 6 đồng phục KHTN).

## Goals / Non-Goals

- **Goals**: triển khai hệ thống lưu trữ 3 ô độc lập tin cậy (`SaveSlotManager`) và màn Menu chính (`MainMenu.unity`) đồng nhất phong cách Cozy Wood, đáp ứng đủ toàn bộ scenario P0 của `save-slots` (3 ô độc lập, xác nhận ghi đè, bảo toàn khi hủy tạo mới, cách ly tệp lỗi, không báo lưu giả, lưu 3 kênh âm lượng).
- **Non-Goals**: cốt truyện 5 chương, hội thoại NPC, Sổ Kỷ niệm và 4 minigame (thuộc các bước tiếp theo).

## Decisions

- **Định dạng & ghi atomic (`SaveSlotManager`)**:
  - Mỗi ô lưu nằm riêng tại `<SaveRoot>/slot_1.json`, `slot_2.json`, `slot_3.json` (UTF-8 JSON, `schemaVersion = 1`). `SaveRoot` mặc định là `Path.Combine(Application.persistentDataPath, "Saves")`, đồng thời cho phép verifier truyền thư mục tạm riêng để kiểm thử độc lập không đụng dữ liệu người chơi thật.
  - Ghi an toàn: ghi ra `slot_X.json.tmp` → kiểm chứng đọc lại JSON hợp lệ → thay thế `slot_X.json` (kèm giữ bản `.bak` nếu thay thế lỗi). Nếu có bất kỳ ngoại lệ I/O nào, trả về `SaveOperationResult(false, errorMessage)`, không xóa tệp cũ và không báo đã lưu.
  - Đọc an toàn (`InspectSlot(int slotIndex)`): phân biệt rõ `SaveSlotStatus.Empty` (không có tệp), `Valid` (JSON hợp lệ, `schemaVersion == 1`, `slotIndex` khớp và có `profile.playerName`), `Corrupted` (JSON hỏng / phiên bản không tương thích / thiếu dữ liệu bắt buộc). Không bao giờ tự xóa tệp `Corrupted`.
- **Cài đặt âm lượng dùng chung (`AudioSettingsData` + `AudioSettingsStore`)**:
  - Lưu tại `<SaveRoot>/settings.json` với 3 trường `masterVolume`, `musicVolume`, `sfxVolume` (`0..1`, mặc định `0.85`, `0.75`, `0.85`), áp dụng ngay `AudioListener.volume = masterVolume` và giữ nguyên sau khi khởi động lại.
- **Luồng chuyển cảnh & bảo toàn lượt cũ**:
  - `MainMenu` đặt ở index `0` trong `EditorBuildSettings`.
  - Bấm **Chơi mới** trên ô `Valid` hoặc `Corrupted` → mở hộp thoại xác nhận hiển thị rõ **Số ô + Tên nhân vật + Quê** (hoặc cảnh báo tệp lỗi), nút mặc định được focus là **Hủy** (không chọn hành động xóa mặc định).
  - Xác nhận thay thế → gọi `GameSession.BeginNewCharacterFlow(slotIndex, existingSlot, "MainMenu", "GamePlayground")` rồi mở `CharacterCreate`. Nếu người chơi bấm **Quay lại** trong `CharacterCreate`, `GameSession.CancelNewCharacterFlow()` trả về `MainMenu` mà tệp trên đĩa không hề bị đụng tới!
  - Chỉ khi bấm **Bắt đầu học kỳ** trong `CharacterCreate` thì `GameSession.CommitNewCharacter(draft)` mới gọi `SaveSlotManager.SaveSlot(...)` ghi nguyên tử xuống đĩa; nếu ghi thất bại sẽ báo lỗi tại chỗ và không chuyển cảnh.
  - Ô đã `ENDING_SEEN`: hiển thị trạng thái *"Đã hoàn thành học kỳ"*, bấm **Tiếp tục** tải lại lượt ở trạng thái chỉ xem/khám phá mà không reset tiến độ.

## Risks / Trade-offs

- **Rủi ro mất dữ liệu khi đang ghi đè**: khắc phục bằng ghi file `.tmp` trước khi thay thế và không ghi đè cho tới bước xác nhận cuối cùng ở màn Tạo nhân vật.
- **Xung đột focus / thao tác xuyên modal**: khi mở hộp thoại xác nhận ghi đè, Cài đặt hoặc Thông tin nhóm, lớp nền mờ `raycastTarget = true` chặn toàn bộ click xuống menu phía sau.
