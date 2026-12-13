## 1. Hệ thống lưu trữ cục bộ 3 ô & Cài đặt âm lượng

- [x] 1.1 Triển khai `SaveSlotManager` (JSON UTF-8, ghi atomic `.tmp`, phân biệt `Empty`/`Valid`/`Corrupted`, không tự xóa tệp lỗi, không báo lưu thành công giả) và `AudioSettingsStore` (`settings.json` cho 3 kênh Tổng/Nhạc/Hiệu ứng) tại `src/Assets/Game/Save/`, tích hợp vào `GameSession`.

## 2. Giao diện Menu chính (Cozy Wood) & Liên kết luồng

- [x] 2.1 Triển khai `MainMenuController`, cập nhật `CharacterPlaygroundHud` (thêm Lưu & Về Menu chính) và dựng scene `src/Assets/Game/Scenes/MainMenu.unity` (đặt đầu `EditorBuildSettings`) bằng bộ UI Cozy Wood: 3 thẻ ô lưu độc lập, xác nhận ghi đè (mặc định Hủy), hộp thoại Cài đặt 3 kênh âm lượng, Thông tin nhóm, Thoát và luồng liền mạch `MainMenu ↔ CharacterCreate → GamePlayground`.

## 3. Kiểm chứng tự động Play Mode & Rà soát trực quan

- [x] 3.1 Chạy `MainMenuSaveSlotsVerifier` kiểm chứng đầy đủ: 3 ô độc lập khác quê (Bình Định & Quảng Ngãi), chặn Tiếp tục trên ô trống/lỗi, xác nhận ghi đè + hủy không mất lượt cũ, hủy ở màn Tạo nhân vật giữ nguyên tệp đĩa, cách ly ô bị hỏng JSON (không tự xóa, ô khác vẫn tải được), lưu/tải giữ nguyên `carryingItem` & `ENDING_SEEN`, bền vững 3 kênh âm lượng, và rà soát ảnh chụp `1280×720`, `1440×900`, `1920×1080`.
