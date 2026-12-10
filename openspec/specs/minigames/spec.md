# minigames

## Purpose

Cung cấp bốn hoạt động ngắn gắn với nơi chốn, hỗ trợ tiến trình và Kỷ niệm bằng quan sát, đối chiếu và thao tác nhẹ, không tạo áp lực thời gian.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 0.3, 4.6, 9.5–9.6, 11.1, 12.3, 14.1 (F-MINI). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Bốn hoạt động đúng phạm vi

Game SHALL có MG-03 tìm phòng, MG-04 pha nước, MG-02 tìm sách trên đường chính; MG-01 bưng món là nội dung tùy chọn P0.

#### Scenario: Đường chính và nội dung phụ

- **WHEN** người chơi đi hết đường chính rồi kiểm tra tuyến căng tin tùy chọn
- **THEN** có đủ bốn loại hoạt động; bỏ bưng món không chặn hoàn thành truyện.

### Requirement: Không có hạn giờ

Game SHALL không hiển thị đồng hồ đếm ngược, trạng thái đến muộn hoặc thất bại vì hết giờ trong cả bốn minigame.

#### Scenario: Đọc chậm hoặc đứng chờ

- **WHEN** người chơi dành hơn thời lượng dự kiến để quan sát/đọc trong một minigame bất kỳ
- **THEN** hoạt động vẫn tiếp tục, không mất lượt/phần thưởng vì chậm.

### Requirement: Gợi ý chủ động không làm đổi lượt

Game SHALL có nút Gợi ý mở ngay trong mỗi minigame, cho đọc lại mục tiêu/thao tác và quay về hoạt động mà không phạt, mất tiến độ hoặc tự giải đáp án.

#### Scenario: Mở gợi ý ngay từ đầu

- **WHEN** người chơi bấm Gợi ý ngay khi bắt đầu một trong bốn hoạt động
- **THEN** nội dung đúng minigame hiện ngay, không yêu cầu chờ hoặc làm sai trước.

#### Scenario: Đóng gợi ý giữa lượt

- **GIVEN** người chơi đã làm một phần hoạt động
- **WHEN** mở rồi đóng Gợi ý
- **THEN** tiếp tục từ trạng thái trước đó, không tự hoàn thành hay đặt lại lượt.

### Requirement: Thử lại không mất tiến độ trước hoạt động

Game SHALL phản hồi thao tác sai và cho sửa/thử lại mà không game over, mất quan hệ hoặc xóa Kỷ niệm đã nhận trước minigame.

#### Scenario: Thao tác sai nhiều lần

- **WHEN** người chơi chọn sai phòng/sách/nguyên liệu hoặc giao sai món
- **THEN** được phản hồi để thử lại; đường chính và các Kỷ niệm đã có vẫn giữ.

### Requirement: Phân biệt thắng và giao vật

Game SHALL phân biệt cờ thắng MG-02/MG-04, sách/ly đang mang và quest đã khép; lấy sách/pha xong không đồng nghĩa đã giao cho NPC hoặc nhận thưởng quest.

#### Scenario: Tìm đúng sách nhưng chưa giao

- **WHEN** người chơi thắng MG-02 và chưa đưa sách cho NPC-02
- **THEN** đang mang sách; chưa được đánh dấu đã giao hoặc trao MEM-05/quan hệ của quest.

#### Scenario: Pha xong nhưng chưa giao

- **WHEN** người chơi thắng MG-04 và chưa đưa ly cho NPC-01
- **THEN** đang mang ly; chưa được đánh dấu đã giao hoặc trao MEM-03/quan hệ của quest.

### Requirement: Thông tin thao tác không phụ thuộc âm thanh hoặc màu

Game SHALL cho hiểu yêu cầu và phản hồi minigame bằng chữ/biểu tượng có thể đọc được khi tắt tiếng, không dùng màu làm dấu hiệu duy nhất.

#### Scenario: Chơi khi tắt tiếng

- **WHEN** người chơi tắt âm thanh và thực hiện hoạt động
- **THEN** vẫn xác định được mục tiêu, thao tác và kết quả đúng/sai từ giao diện.

## Thiết kế đề xuất từ nguồn

Các luật chi tiết sau giữ nguyên đề xuất 4.6 để nhóm chốt [D-07](../../decisions.md#d-07--tham-số-và-phục-hồi-minigame); không dùng số lượng làm giá trị đã duyệt.

| Minigame / quest | Luồng đề xuất | Sai / rời lượt / thưởng đề xuất |
| --- | --- | --- |
| MG-01 / Q-08, AREA-05 | Hai phiếu món+bàn, nhận món tại quầy rồi đi giao; có cách xem lại phiếu đã gấp | Sai trả món về quầy; thắng khi cả hai đúng trong cùng lượt, khép Q-08/MEM-04. Rời sau một phiếu thì làm lại cả hai. |
| MG-02 / Q-07, AREA-04 | Đối chiếu mã và tên với ba kệ/nhãn, chọn một sách đúng; thấy ghi chú trong sách | Sai sách ở kệ, đáp án không tráo. Đúng chuyển sang giao NPC-02; khép thoại ghi Q-03/Q-07 cùng MEM-05 và quan hệ một lần. |
| MG-03 / Q-01, AREA-03 | Bảng ở cổng hoặc NPC-01 cung cấp cùng phòng vào mục tiêu; theo biển và chọn cửa | Sai tiếp tục tại hành lang; đúng khép Q-01/MEM-01, không có bước giao vật. |
| MG-04 / Q-06, AREA-06 | Phiếu hai bước, chọn thứ tự trong ba nguyên liệu; ly thay đổi qua từng bước | Sai xóa lựa chọn của đơn hiện; rời trước thắng làm lại hai bước. Thắng chuyển sang giao ly; giao/khép thoại mới nhận MEM-03 và quan hệ. |

- Mục tiêu 1–2 phút chỉ để đo nhịp. MG-04 không yêu cầu biến thể bấm nhịp hay vùng rót 30% trong P0.
- Phục hồi lượt dở, thời điểm ghi cờ thắng/vật mang, tính nhất quán với thưởng quest cần xác nhận D-10. Không lưu bước dở theo phương án nguồn; chưa chuyển phương án này thành yêu cầu tự quyết.
- Gợi ý đề xuất: nhắc món–bàn/MG-01; cả mã và tên/MG-02; nguồn phòng và biển/MG-03; thứ tự phiếu/MG-04. Chưa chốt câu chữ và số tầng gợi ý.
- Đầu vào và bảng khóa/cho đi ở D-02. MG-01/02/03 cần đi lại, không khóa chung mọi minigame. Phím xem phiếu chưa chốt, không dùng Tab thay sổ.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quản lý cổng quest; [memory-journal](../memory-journal/spec.md) quản lý trang; [save-slots](../save-slots/spec.md) quản lý trạng thái bền vững. Không tự tạo vật phẩm hành trang chung hoặc minigame thứ năm.
