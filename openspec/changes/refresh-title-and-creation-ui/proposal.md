## Why

Game chưa có màn tiêu đề; khung thoại và màn tạo nhân vật nhiều trang trí, khó đọc và khó nhìn tập trung. Tên game đổi thành `Freshman Survival`.

## What Changes

- Thêm màn tiêu đề trước ba ô lưu: tranh hoạt hình, logo, nút `BẮT ĐẦU`, nút Cài đặt và Thoát.
- Một kiểu khung chung cho thoại, ba ô lưu và tạo nhân vật: viền gỗ mỏng, ruột xám mờ, chữ màu kem.
- Màn tạo nhân vật hai cột: xem trước bên trái, lựa chọn bên phải; tóc, mắt, da, áo chọn bằng ô hình.
- Đổi tên hiển thị thành `Freshman Survival`, giữ nguyên ô lưu đã có.

Ngoài phạm vi: cửa hàng, Điện thoại, sổ, minigame, HUD.

## Capabilities

### Modified Capabilities

- `presentation-interface`
- `player-character`
- `save-slots`

## Impact

`MainMenuSceneBuilder`, `CharacterCreateSceneBuilder`, `ExplorationUiBuilder` (khung thoại), khung thoại tiễn ở bến quê, `ProjectSettings` (`productName`), đường dẫn ô lưu, verifier menu và tạo nhân vật.
