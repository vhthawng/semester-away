## Why

Cần hoàn thiện **Bước 1 — Menu chính & 3 ô lưu cục bộ độc lập** theo capability `save-slots` (P0) và `presentation-interface` (3 kênh âm lượng lưu bền vững), tạo điểm vào chuẩn cho toàn bộ game để người chơi chọn Tiếp tục / Chơi mới trên 3 ô độc lập, bảo vệ lượt cũ trước thao tác ghi đè hoặc tệp hỏng, và kết nối liền mạch với màn Tạo nhân vật (`CharacterCreate.unity`) cùng cảnh chơi (`GamePlayground.unity`).

## What Changes

- Triển khai tầng lưu trữ cục bộ JSON UTF-8 (`SaveSlotManager` + `AudioSettingsStore`) tại `Application.persistentDataPath/Saves/slot_1..3.json` và `settings.json`:
  - Ghi an toàn kiểu atomic (`.tmp` → thay thế), không báo lưu thành công giả khi lỗi ghi.
  - Phân tách rõ 3 trạng thái ô lưu (`Empty`, `Valid`, `Corrupted`), không tự xóa hoặc biến tệp lỗi thành ô trống; lỗi ở một ô không ảnh hưởng hai ô còn lại.
  - Lưu bền vững 3 kênh âm lượng dùng chung (Tổng, Nhạc, Hiệu ứng).
- Kết nối `GameSession` với `SaveSlotManager` để tự lưu đúng ô đang chơi sau khi xác nhận Tạo nhân vật và khi thoát về Menu chính.
- Dựng scene `src/Assets/Game/Scenes/MainMenu.unity` (đặt ở index 0 trong `EditorBuildSettings`) bằng bộ UI **Cozy Wood (Mẫu 2)** đồng bộ với `CharacterCreate.unity`:
  - Nền tổng quan sân trường KHTN + tiêu đề *"HỌC KỲ ĐẦU TIÊN"*.
  - 3 thẻ ô lưu độc lập hiển thị trạng thái (`Trống`, `Đang chơi — Tên / Quê / Chương / Đồng phục`, `Đã hoàn thành`, `Tệp lưu bị lỗi`), nút **Tiếp tục** (khóa khi ô trống/lỗi), **Chơi mới** (hiện hộp thoại xác nhận rõ ô + tên + quê khi ô đã có dữ liệu, nút Hủy chọn mặc định; nếu hủy ở màn Tạo nhân vật vẫn giữ nguyên lượt cũ).
  - Hộp thoại **Cài đặt** (3 thanh âm lượng Tổng/Nhạc/Hiệu ứng giữ sau khi đóng mở), **Thông tin nhóm**, và nút **Thoát**.
- Nâng cấp `CharacterPlaygroundHud` bổ sung nút **Lưu & Về Menu chính** và thông báo trạng thái lưu nhất quán.

## Capabilities

### New Capabilities

Không thêm capability mới.

### Modified Capabilities

Không sửa đổi yêu cầu chuẩn; triển khai trực tiếp theo hợp đồng P0 đã có trong `save-slots` và `presentation-interface`.

## Impact

- Thêm mã nguồn và scene trong `src/Assets/Game/Save/`, `src/Assets/Game/UI/MainMenu/`, `src/Assets/Game/Scenes/MainMenu.unity`, `src/Assets/Game/Editor/MainMenuSceneBuilder.cs`, `src/Assets/Game/Editor/Verifiers/MainMenuSaveSlotsVerifier.cs`.
- Cập nhật `GameSession.cs`, `CharacterCreateController.cs`, `CharacterPlaygroundHud.cs` và `EditorBuildSettings.scenes` (`MainMenu` là scene đầu tiên).
- Đối chiếu `D-10` (JSON atomic 3 ô + `settings.json`), `D-11` (tiếp tục sau `ENDING_SEEN`), `D-12` (UI 1280×720–1920×1080 tiếng Việt đủ dấu).
