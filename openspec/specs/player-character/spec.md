# player-character

## Purpose

Cho phép người chơi tạo tân sinh viên của mình và chọn quê cho một lượt chơi, giữ lựa chọn nhất quán từ Prologue đến giai đoạn kết thúc.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I–II.1 và [decisions.md](../../decisions.md) `D-04`, `D-08`. Trạng thái: đã triển khai ở màn Tạo nhân vật; yêu cầu milestone GĐ1–GĐ2.

## Requirements

### Requirement: Tạo nhân vật có tên và ngoại hình

Game SHALL cho người chơi đặt tên và chọn giới tính (Nam/Nữ), kiểu tóc và trang phục ban đầu của nhân vật tân sinh viên (màu da và kiểu mắt dùng giá trị mặc định thống nhất), kèm hình xem trước tương ứng.

#### Scenario: Tạo ngoại hình riêng

- **WHEN** người chơi tạo lượt mới và chọn các lớp ngoại hình
- **THEN** màn tạo nhân vật hiển thị các lựa chọn và hình xem trước tương ứng; nhân vật trong cảnh chơi dùng đúng tên và cấu hình đã chọn.

#### Scenario: Dùng nhân vật đã tạo

- **WHEN** người chơi xác nhận bắt đầu lượt
- **THEN** nhân vật trong cảnh chơi sử dụng tên và cấu hình ngoại hình đã chọn.

### Requirement: Chọn một trong hai quê

Game SHALL cho chọn Bình Định hoặc Quảng Ngãi khi tạo nhân vật; mỗi lượt có đúng một quê, MUST NOT đổi quê giữa lượt.

#### Scenario: Chọn Bình Định hoặc Quảng Ngãi

- **WHEN** người chơi xác nhận nhân vật với quê Bình Định hoặc Quảng Ngãi
- **THEN** lượt đó dùng đúng nhánh quê đã chọn trong thùng xốp Prologue, lời thoại/bến xe và nội dung kết thúc ở giai đoạn sau.

### Requirement: Tạo lượt không làm mất lượt cũ khi hủy

Game SHALL chỉ thay lượt cũ sau xác nhận thay thế và hoàn tất tạo nhân vật; hủy giữa chừng MUST giữ nguyên dữ liệu trước đó.

#### Scenario: Hủy tạo nhân vật

- **GIVEN** ô đã có một lượt hợp lệ
- **WHEN** người chơi mở tạo lượt mới rồi hủy trước khi hoàn tất
- **THEN** nhân vật, quê và tiến độ cũ của ô còn nguyên; các ô khác không đổi.

### Requirement: Khôi phục đúng nhân vật của ô lưu

Game SHALL giữ và khôi phục tên, ngoại hình, quê đúng theo từng ô lưu độc lập.

#### Scenario: Tải hai nhân vật khác nhau

- **GIVEN** ô 1 và ô 2 có nhân vật và quê khác nhau
- **WHEN** người chơi lần lượt tải từng ô
- **THEN** mỗi lượt hiện đúng nhân vật và quê của ô được tải.

## Thiết kế nguồn

- Tổ hợp ngoại hình thực tế: 2 giới tính × 2 kiểu tóc × 6 đồng phục (24 tổ hợp, 1 màu da sáng ấm mặc định và 1 kiểu mắt tròn mặc định) qua `CharacterAppearanceCatalog`; ô lưu cũ có mã da ngăm/kính tự động fallback về mặc định.
- Phong cách 32-bit Hi-Bit Pixel Art và màn Tạo nhân vật dạng modal trên nền khuôn viên: [decisions.md](../../decisions.md) `D-08`, `D-12`.

## Phụ thuộc

[save-slots](../save-slots/spec.md) sở hữu dữ liệu lượt; [homecoming-ending](../homecoming-ending/spec.md) sở hữu nội dung nhánh quê ở giai đoạn sau. Thay quê chỉ bằng lượt mới theo xác nhận thay thế ở save-slots.
