# memory-journal

## Purpose

Ghi lại trải nghiệm học kỳ và chuyến về quê bằng chín trang có hình và cảm xúc, cho người chơi xem lại và chọn chất liệu kể cho gia đình.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 4.1/4.4, 8.2–8.3, 9.1/9.9, 14.1 (F-MEM). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Chín trang theo bốn nhóm

Game SHALL có chín trang Kỷ niệm MEM-01..09, mỗi trang có minh họa và đoạn cảm xúc, thuộc học tập, bạn bè, ăn uống hoặc khám phá.

#### Scenario: Xem trang đã nhận

- **WHEN** người chơi chọn một trang đã mở trong sổ
- **THEN** thấy hình, nội dung cảm xúc và nhóm của trang tương ứng; bộ P0 có đúng chín ID trang.

### Requirement: Mở sổ bằng Tab

Game SHALL cho mở sổ bằng Tab khi đang khám phá bản đồ trường hoặc quê; Tab không đồng thời mở phiếu MG-01.

#### Scenario: Mở sổ từ cảnh khám phá

- **WHEN** người chơi nhấn Tab khi đang khám phá ngoài hoạt động/UI khác
- **THEN** sổ Kỷ niệm mở; không kích hoạt thêm thao tác xem phiếu.

### Requirement: Nhận một trang đúng một lần

Game SHALL lưu trang theo ID duy nhất, giữ trang qua chương và không tạo bản sao khi lặp sự kiện nhận hoặc tải lại.

#### Scenario: Lặp nguồn nhận trang

- **GIVEN** một ID trang đã được nhận và lưu thành công
- **WHEN** người chơi tương tác lại nguồn nhận hoặc tải lượt
- **THEN** vẫn chỉ có một trang cùng ID và không phát thưởng lần hai.

### Requirement: Đủ trang học kỳ cho cảnh kể

Game SHALL bảo đảm có MEM-01/02/03/05/07 trước cảnh chọn kể, kể cả khi bỏ trang tùy chọn; MEM-09 ghi chuyến về quê và không thuộc tập trang để kể về học kỳ.

#### Scenario: Chỉ có trang bắt buộc

- **WHEN** người chơi hoàn thành đường chính mà không lấy MEM-04/06/08
- **THEN** vẫn có năm trang học kỳ hợp lệ để chọn ba trang khác nhau ở cảnh cuối.

### Requirement: Sổ phản ánh đúng lượt

Game SHALL hiển thị các trang đã mở và quan hệ thuộc ô đang chơi, không trộn trang của các lượt khác nhau.

#### Scenario: Đổi ô lưu

- **GIVEN** hai ô có tập Kỷ niệm khác nhau
- **WHEN** người chơi tải từng ô và mở sổ
- **THEN** mỗi ô chỉ hiện trạng thái trang và quan hệ của chính lượt đó.

## Thiết kế đề xuất từ nguồn

Bảng 4.4 dưới đây là danh mục đề xuất cần xác nhận [D-09](../../decisions.md#d-09--danh-mục-trang-và-hội-thoại-phụ). Số chín trang, năm trang bắt buộc và tập trang được kể đã được chốt lại ở 9.9; tên/hình/cảm xúc và các trigger chi tiết chưa được nâng thành yêu cầu.

| ID | Nhóm | Nguồn nhận đề xuất | Nội dung dự kiến / tính chất |
| --- | --- | --- | --- |
| MEM-01 | Học tập | Q-01/MG-03 | Cửa lớp ngày đầu; bắt buộc |
| MEM-02 | Bạn bè | Khép Q-02 | Gặp bạn ở sân; bắt buộc |
| MEM-03 | Ăn uống | Giao ly/khép Q-06 sau MG-04 | Ly nước sinh hoạt; bắt buộc |
| MEM-04 | Ăn uống | Q-08/MG-01 | Bữa căng tin; tùy chọn chương 2–4 |
| MEM-05 | Học tập | Giao sách/khép Q-03/Q-07 sau MG-02 | Cuốn sách; bắt buộc |
| MEM-06 | Bạn bè | Nghe thêm NPC-02 sau Q-03, trước chuyển chương 3 | Góc ôn bài; tùy chọn |
| MEM-07 | Bạn bè | Khép Q-04 | Dự án nhóm; bắt buộc |
| MEM-08 | Khám phá | Góc sân sau Q-04, trước về quê | Nơi cũ, cảm giác mới; tùy chọn |
| MEM-09 | Khám phá | Cảnh chợ mở đầu LVL-05 | Chuyến về quê; bắt buộc, không kể học kỳ |

| Hội thoại phụ | Điều kiện đề xuất | Nội dung / cửa sổ xuất hiện |
| --- | --- | --- |
| DIA-01 | MEM-03, NPC-01 ở AREA-06 | Buổi sinh hoạt/ly nước; chương 2 |
| DIA-02 | MEM-05, NPC-02 ở AREA-04 | Kinh nghiệm học tập; chương 3 |
| DIA-03 | MEM-08, tương tác góc sân lần thứ hai ở AREA-02 | Độc thoại mới; chương 4 |

- DIA không là quest, không cho thêm trang/quan hệ; cờ DIA_DONE và xem lại nội dung trong trang là đề xuất. Lấy MEM-08 lần đầu khác kích hoạt DIA-03 lần tiếp theo.
- Trang khóa có ???/gợi ý chung, cuộn danh sách và giữ vị trí tab; hiệu ứng nhận khoảng hai giây có thể bỏ qua; dấu Mới xóa khi xem: các chi tiết đề xuất cần chốt D-09/D-12.
- Cách đóng sổ, quyền mở giữa minigame và việc dừng mô phỏng còn mở D-02. Không tự chọn Esc/Tab để đóng.
- P0 không có tab ảnh chụp, xuất ảnh hoặc khung/nhãn dán.

## Phụ thuộc

[homecoming-ending](../homecoming-ending/spec.md) sở hữu ba ô chọn và thứ tự kể; [save-slots](../save-slots/spec.md) sở hữu dữ liệu trang. Sửa catalog phải đối chiếu quest, cảnh kể và dữ liệu lưu cùng nhau.
