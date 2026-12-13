## MODIFIED Requirements

### Requirement: Tạo nhân vật có tên và ngoại hình

Game SHALL cho người chơi đặt tên tiếng Việt hợp lệ (1–24 ký tự sau khi loại khoảng trắng đầu/cuối) và chọn giới tính (`Nam` hoặc `Nữ`), tóc, mắt, màu da và trang phục từ danh sách cấu hình mở rộng động của nhân vật tân sinh viên.

#### Scenario: Tạo ngoại hình riêng

- **WHEN** người chơi tạo lượt mới và chọn giới tính hoặc các lớp ngoại hình (tóc, mắt, màu da, trang phục)
- **THEN** màn tạo nhân vật hiển thị đầy đủ các lựa chọn kèm nhãn tiếng Việt và cập nhật hình xem trước tương ứng ngay lập tức (hỗ trợ xoay 4 hướng và xem dáng đi).

#### Scenario: Chặn xác nhận khi tên rỗng

- **WHEN** người chơi để trống tên nhân vật hoặc chỉ nhập khoảng trắng
- **THEN** nút xác nhận bắt đầu lượt bị vô hiệu hóa và hiển thị lời nhắc rõ ràng, không tạo lượt với tên rỗng.

#### Scenario: Dùng nhân vật đã tạo

- **WHEN** người chơi nhập tên hợp lệ, chọn quê và xác nhận bắt đầu lượt
- **THEN** nhân vật trong cảnh chơi sử dụng đúng tên, giới tính, cấu hình ngoại hình ghép lớp 4 hướng và quê đã chọn.
