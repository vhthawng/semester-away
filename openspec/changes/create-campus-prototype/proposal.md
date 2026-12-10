## Why

Cần xem bộ sprite đã tạo trong một không gian Unity có nhân vật di chuyển để đánh giá tỉ lệ, bố cục, lớp trước sau và khả năng đi lại.

## What Changes

- Tạo project Unity trong thư mục `src/` bằng Editor 6000.6.9f1 đang có trên máy.
- Tạo scene nhỏ `CampusPrototype` dùng trực tiếp các PNG trong `art/previews`, có sân, đường đi, hồ, hai tòa nhà, cổng, bảng hiệu, cây và ghế.
- Thêm một nhân vật mẫu, WASD/mũi tên, camera theo nhân vật, va chạm và chuyển sang góc nhìn toàn cảnh.
- Cung cấp hướng dẫn mở scene và bằng chứng kiểm tra Play Mode.
- Phạm vi là bản mẫu mỹ thuật và đi lại; không thay yêu cầu P0 toàn game, không thêm nhiệm vụ, hội thoại, tạo nhân vật, quê hoặc lưu/tải.

## Capabilities

### New Capabilities

- `campus-prototype`: scene xem thử bộ sprite và đi lại trong một phần khuôn viên nhỏ.

### Modified Capabilities

Không thay hợp đồng hành vi của các capability P0 hiện có.

## Impact

Thêm project Unity trong `src/` (`src/Assets/`, `src/Packages/`, `src/ProjectSettings/`), mã C# runtime/editor, scene và hướng dẫn chạy. Dùng Unity 2D built-in, không thêm dịch vụ hoặc plugin gameplay. Giữ nguyên ảnh nguồn trong `art/`; dữ liệu import và `.meta` được lưu trong project.
