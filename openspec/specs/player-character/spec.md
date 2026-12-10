# player-character

## Purpose

Cho phép người chơi tạo tân sinh viên của mình và chọn quê cho một lượt chơi, giữ lựa chọn nhất quán từ trường đến cảnh gia đình.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 1.4, 7.1, 8.2, 9.2, 14.1 (F-CHAR). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Tạo nhân vật có tên và ngoại hình

Game SHALL cho người chơi đặt tên và chọn tóc, mắt, màu da, trang phục của nhân vật tân sinh viên.

#### Scenario: Tạo ngoại hình riêng

- **WHEN** người chơi tạo lượt mới và chọn các lớp ngoại hình
- **THEN** màn tạo nhân vật hiển thị các lựa chọn và hình xem trước tương ứng.

#### Scenario: Dùng nhân vật đã tạo

- **WHEN** người chơi xác nhận bắt đầu lượt
- **THEN** nhân vật trong cảnh chơi sử dụng tên và cấu hình ngoại hình đã chọn.

### Requirement: Chọn một trong hai quê

Game SHALL cho chọn Bình Định hoặc Quảng Ngãi khi tạo nhân vật; mỗi lượt có đúng một quê, không đổi quê giữa lượt.

#### Scenario: Chọn Bình Định

- **WHEN** người chơi xác nhận nhân vật với quê Bình Định
- **THEN** lượt đó đi nhánh Bình Định khi đến chương Về quê.

#### Scenario: Chọn Quảng Ngãi

- **WHEN** người chơi xác nhận nhân vật với quê Quảng Ngãi
- **THEN** lượt đó đi nhánh Quảng Ngãi khi đến chương Về quê.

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

## Thiết kế đề xuất từ nguồn

- [D-08](../../decisions.md#d-08--ngoại-hình-và-chuẩn-tài-nguyên): 2 tóc × 2 mắt × 2 da × 2 trang phục, 16 tổ hợp chỉ là mục tiêu thử; chưa chốt số asset, kích thước/điểm neo, ghép lớp lúc chạy hay xuất trước.
- [D-02](../../decisions.md#d-02--điều-khiển-và-quyền-ưu-tiên-đầu-vào): phím/nút thao tác ngoài Tab cần thống nhất. Không chọn thay quy tắc nhập tên hoặc số ký tự.
- [D-04](../../decisions.md#d-04--nhân-vật-và-biên-kịch): không gán thêm giới tính, tính cách hoặc gia cảnh cố định cho người chơi.

## Phụ thuộc

[save-slots](../save-slots/spec.md) sở hữu dữ liệu lượt; [homecoming-ending](../homecoming-ending/spec.md) sở hữu nội dung nhánh quê. Thay quê chỉ bằng lượt mới theo xác nhận thay thế ở save-slots.
