# story-progression

## Purpose

Tổ chức hành trình một học kỳ thành năm chương có tuyến chính hoàn chỉnh, cho người chơi tự chọn nhịp khám phá mà không bị hoạt động phụ khóa kết thúc.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 1.3, 3, 5.1–5.7, 7.5–7.7, 14.1 (F-STORY). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Năm chương theo thứ tự

Game SHALL có Ngày đầu, Hòa nhập, Giữa kỳ, Cuối kỳ và Về quê theo thứ tự; chương 1–4 dùng trường, chương 5 dùng quê đã chọn.

#### Scenario: Hoàn thành đường chính

- **WHEN** người chơi hoàn thành các mốc bắt buộc đã xác nhận của từng chương
- **THEN** hành trình đi qua đủ năm chương và tới cảnh gia đình đúng nhánh quê.

### Requirement: Hai tuyến NPC bắt buộc

Game SHALL đưa cả NPC-01 và NPC-02 cùng nhờ vả riêng của mỗi người vào đường chính P0; người chơi không bỏ hẳn một NPC để hoàn thành truyện.

#### Scenario: Trải nghiệm cả hai tuyến

- **WHEN** người chơi đi theo đường truyện chính
- **THEN** họ gặp, tương tác và giúp cả bạn cùng lớp lẫn anh/chị khóa trên.

### Requirement: Nội dung phụ không khóa chương

Game SHALL cho hoàn thành đường chính khi bỏ Q-08/MG-01, MEM-04/06/08 và các DIA tùy chọn; thiếu nội dung này không tạo kết thúc bị phạt.

#### Scenario: Chỉ làm đường chính

- **WHEN** người chơi bỏ mọi nội dung phụ và hoàn thành các hoạt động bắt buộc
- **THEN** vẫn sang chương tiếp theo và chọn được ba Kỷ niệm để kể ở cuối.

### Requirement: Tiến trình không có ngõ cụt vĩnh viễn

Game SHALL giữ đường chính có thể hoàn thành sau mọi lựa chọn thoại hợp lệ và lỗi minigame; không có trạng thái game over hoặc điều kiện tiền/quan hệ chặn chương.

#### Scenario: Không chọn lời đáp thân thiết

- **WHEN** người chơi chọn lời đáp không tăng quan hệ rồi tiếp tục làm nhiệm vụ chính
- **THEN** vẫn có đường đến chương Về quê và cùng hướng kết đoàn tụ.

#### Scenario: Làm sai hoạt động bắt buộc

- **WHEN** người chơi thao tác sai trong minigame bắt buộc
- **THEN** có thể sửa/thử lại để tiếp tục, không mất những Kỷ niệm đã nhận trước đó.

### Requirement: Mục tiêu giúp tìm bước tiếp

Game SHALL cung cấp thông tin mục tiêu và chỉ dẫn đủ để người chưa biết sơ đồ trường tìm được NPC/địa điểm cần cho đường chính.

#### Scenario: Tiếp tục nhiệm vụ

- **WHEN** người chơi cần tìm việc tiếp theo
- **THEN** có thể xem mục tiêu và dùng biển/lời NPC/bản đồ theo khu để định hướng, không phải biết trước trường thật.

## Thiết kế đề xuất từ nguồn

Các bảng dưới là đầu vào [D-05](../../decisions.md#d-05--cổng-chương-và-quest), chưa là yêu cầu cổng/quest đã duyệt. Giữ nguyên mã nguồn để bàn giao cho thiết kế kỹ thuật sau xác nhận.

| ID | Chương | Điều kiện khép đề xuất | Kết quả đề xuất |
| --- | --- | --- | --- |
| Q-01 | 1 | Thông tin phòng từ bảng hoặc NPC-01 → đúng cửa MG-03 | Q-01_DONE, MEM-01 |
| Q-02 | 1 | Gặp NPC-01, chọn đáp lời, xác nhận dòng kết | Q-02_DONE, MEM-02 |
| Q-06 | 2 | Nhận nhờ vả NPC-01 → thắng MG-04 → giao ly/khép thoại | Q-06_DONE, MEM-03, quan hệ một lần |
| Q-03/Q-07 | 3 | Nhận lời nhờ tìm tài liệu → thắng MG-02 → giao sách/khép thoại NPC-02 | Cả Q-03_DONE/Q-07_DONE, MEM-05 và quan hệ cùng một lần thưởng |
| Q-04 | 4 | Nghe NPC-01 tại AREA-03 và NPC-02 tại AREA-04 theo thứ tự bất kỳ → họp tại sân | HEARD_01/02 rồi Q-04_DONE, MEM-07 |
| Q-05 | 5 | Về nhà, xác nhận ba trang theo MEC-09 | Q-05_DONE; luật chọn/kể đã chấp thuận ở spec homecoming-ending |
| Q-08 (phụ) | 2–4 | Thắng MG-01: giao đúng mọi phiếu trong lượt | Q-08_DONE, MEM-04; không cộng quan hệ |

| Chuyển chương | Cổng đề xuất |
| --- | --- |
| LVL-01 → LVL-02 | Q-01_DONE và Q-02_DONE |
| LVL-02 → LVL-03 | Q-06_DONE; gặp NPC-02 ở sân khi xác nhận chuyển |
| LVL-03 → LVL-04 | Q-03_DONE, khép cùng Q-07 |
| LVL-04 → LVL-05 | Q-04_DONE, xác nhận rời trường |

- Trạng thái quest đề xuất: Chưa mở → Đang làm → Hoàn thành; không có thất bại vĩnh viễn. Không hoàn thành Q-02 chỉ vì mở hộp thoại.
- Điểm chuyển chương đề xuất cho dạo thêm, liệt kê việc thiếu khi đến sớm. Gặp bạn và tìm phòng ở chương 1 có thể làm theo hai thứ tự.
- Tin từ nhà, title card theo tháng, tình huống hai phiên bản slide và dấu vết sau quest: [D-04/D-14](../../decisions.md). Không tự thêm cốt truyện, vật phẩm điện thoại hoặc quest mới.
- 30–60 phút/lượt, đích đường chính 35–45 phút và ước lượng từng chương 6–8/12–15 phút là mục tiêu chưa đo (D-12).

## Phụ thuộc

Cổng quest, nguồn nhận trang và lưu/tải cần đồng bộ với [minigames](../minigames/spec.md), [memory-journal](../memory-journal/spec.md), [dialogue-relationships](../dialogue-relationships/spec.md), [save-slots](../save-slots/spec.md). Sửa một điều kiện phải kiểm tra đủ trang học kỳ để chọn ba ở cuối.
