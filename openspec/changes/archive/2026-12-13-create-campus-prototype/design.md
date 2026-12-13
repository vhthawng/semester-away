## Context

Kho có bộ sprite PNG môi trường và Unity 6000.6.9f1 đã cài trên máy. Bản mẫu chỉ kiểm tra tài nguyên trong một scene nhỏ; bố cục được thiết kế cho việc đi thử, không tái tạo toàn khuôn viên từ ảnh trên cao.

## Goals / Non-Goals

**Goals:** mở project trong Unity và vào Play Mode để xem sprite, điều khiển nhân vật, quan sát lớp trước sau, va chạm và camera. Các đối tượng có trong hierarchy để chỉnh bố cục.

**Non-Goals:** nội thất, các chương, quest, minigame, quan hệ, hai quê, sổ và lưu/tải của game hoàn chỉnh.

## Decisions

- Phiên bản prototype là Unity 6000.6.9f1, khớp Editor đang cài; project đặt trong `src/` và ghi phiên bản vào `src/ProjectSettings/ProjectVersion.txt` để Unity Hub nhận diện.
- Scene 2D orthographic trên mặt phẳng XY, dùng SpriteRenderer và Physics2D; không cần URP hoặc package mạng.
- Chép sprite từ `art/previews` vào thư mục riêng trong `src/Assets`. Editor importer căn hình theo vùng alpha, đặt điểm chân và chuẩn hóa kích thước theo đơn vị thế giới; không sửa ảnh nguồn.
- Lưu scene thật vào `src/Assets/Scenes/CampusPrototype.unity`. Một lệnh editor tái dựng scene từ các giá trị bố cục giúp tái tạo bản mẫu.
- Nhân vật dùng sprite mẫu tạo bằng imagegen; Rigidbody2D không trọng lực, khóa xoay, đọc WASD/mũi tên bằng Input Manager. Đây là điều khiển riêng của prototype.
- Collider theo chân/thân đối tượng: cây chặn tại thân, nhà chặn phần chân, hồ chặn vùng nước; đường đi chừa khoảng trống. Sắp thứ tự sprite theo vị trí chân trên trục Y.
- Camera theo nhân vật và giữ trong ranh giới sân. `F` chuyển toàn cảnh, `R` trở về vị trí xuất phát, `Esc` tạm dừng. HUD giải thích điều khiển trong Play Mode.
- Dùng kiểm tra editor tự động vào Play Mode để đo di chuyển, va chạm, camera và chụp cảnh. Các tham số chỉ thuộc prototype; không thay bảng điều khiển toàn game.

## Risks / Trade-offs

- Sprite nguồn có khoảng trong suốt khác nhau → tính vùng alpha trước khi căn chân và scale.
- Tán cây che người chơi → giảm alpha tán khi nhân vật đi phía sau trong phạm vi hình.
- Chênh lệch tỉ lệ ảnh sinh → chuẩn hóa kích thước trong scene và kiểm tra ảnh render.
- Khởi tạo Unity có thể cần license/cache của máy → kiểm tra log Editor và báo đúng giới hạn kiểm chứng.
