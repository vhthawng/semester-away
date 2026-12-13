## Context

Project Unity **6000.6.9f1** tại `src/` đã cài `com.unity.ugui` (TextMeshPro), tạo font Dynamic SDF tiếng Việt đủ dấu (`VietnameseFont.asset` / `VietnameseFontBold.asset`) và có tầng hợp đồng `src/Assets/Game/Contracts/` (`GameIds`, `PlayerProfile`, `SaveSlotData`, `IGameSession`, `GameSession`).

## Goals / Non-Goals

- **Goals**: cung cấp màn `CharacterCreate.unity` chất lượng cao bằng uGUI + TMP, ghép lớp ngoại hình 4 hướng sắc nét hỗ trợ **Nam / Nữ** và **kho trang phục mở rộng động** (sẵn sàng nạp thêm các mẫu áo người dùng gửi), cùng scene đi thử `GamePlayground.unity` chứng minh nhân vật tạo xong dùng ngay được trong gameplay.
- **Non-Goals**: lưu/đọc 3 file JSON và Menu chính (thuộc change `add-save-slots-and-menu` ngay sau đây), hội thoại NPC, Sổ Kỷ niệm hay các chương cốt truyện.

## Decisions

- **Kiến trúc ghép lớp 4 hướng (`LayeredCharacterVisual`)**: mỗi nhân vật trong cảnh chơi và trong khung xem trước được ghép từ các lớp `SpriteRenderer` đồng bộ nhịp 4 hướng (`Down`, `Up`, `Side` + `flipX`) trên cùng khung chuẩn `384×384` (nét mềm, màu ấm đúng tinh thần `presentation-interface`):
  1. `BodyOutfit` (`sortingOffset = 0`): thân/chân/áo theo trang phục (`outfitId` động trong `CharacterAppearanceCatalog`) và tông da (`skin_light` / `skin_tan`).
  2. `HairHead` (`sortingOffset = +1`): đầu/mặt/kiểu tóc theo giới tính (`hair_male_buzz`, `hair_male_soft`, `hair_female_bob`, `hair_female_long`) và tông da.
  3. `EyesGlasses` (`sortingOffset = +2`): lớp gọng kính (`eye_glasses`, ẩn khi quay lưng `Up`).
- **Màn Tạo nhân vật dạng Modal phong cách game trên nền tổng quan sân trường**: hiển thị cửa sổ Modal ấm áp (được chốt mẫu hình trước khi áp dụng) nổi trên nền tổng quan khuôn viên trường, kèm hình ảnh trực quan cho từng lựa chọn Tóc, Đôi mắt, Màu da, Trang phục và Quê quán.
- **Kho trang phục mở rộng động (`CharacterAppearanceCatalog`)**: lưu dưới dạng `ScriptableObject` tại `Assets/Game/Character/CharacterAppearanceCatalog.asset`. Khi người dùng gửi thêm mẫu áo mới, chỉ cần thêm sprite và 1 mục `OutfitOption` vào catalog.
- **Bảo toàn ô lưu cũ khi hủy**: mọi thay đổi trên màn Tạo nhân vật nằm trong `PlayerProfile draft`; bấm **Quay lại** gọi `GameSession.CancelNewCharacterFlow()` (giữ nguyên `PendingExistingSlot`), chỉ khi bấm **Bắt đầu học kỳ** mới gọi `GameSession.CommitNewCharacter(draft)`.

## Risks / Trade-offs

- **Lệch vị trí giữa các lớp sprite nếu tạo từ nhiều lần sinh ảnh rời** → Chuẩn hóa 100% các lớp trên cùng khung nền cơ thể (`384×384`, cùng tọa độ đầu/vai/thân/chân), căn theo bounding box chuẩn và kiểm tra trực quan qua ảnh render nhiều tổ hợp ở Play Mode.
- **Cắt chữ hoặc chồng layout trên tỉ lệ màn hình khác nhau** → Dùng `CanvasScaler` `ScaleWithScreenSize` (`1440×900`, `match = 0.5`), layout nhóm `HorizontalLayoutGroup`/`VerticalLayoutGroup` có ràng buộc kích thước rõ ràng, kiểm tra ảnh render ở cả `1280×720` và `1920×1080`.
