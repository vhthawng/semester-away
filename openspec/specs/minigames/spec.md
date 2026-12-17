# minigames

## Purpose

Cung cấp hoạt động ngắn gắn với địa điểm và lặp lại được trong GĐ1–GĐ2: `MG-03` tìm phòng `B204` trong dẫn nhập và 12 nhiệm vụ lặp lại `RQ-01`..`RQ-12` thuộc ba nhóm cơ chế, có thưởng chỉ số và thời gian hồi chiêu theo ô lưu.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục III.A4, III.B1, III.B4. Trạng thái: yêu cầu milestone GĐ1–GĐ2.

## Requirements

### Requirement: MG-03 tìm phòng B204

Game SHALL có `MG-03` là hoạt động tìm đúng phòng trong Tòa B: người chơi biết phòng mục tiêu `B204` (Tầng 2) từ bảng/lịch học hoặc NPC, chọn cửa đúng để vào buổi học đầu tiên. Chọn sai cửa hoặc sai tầng SHALL hiện phản hồi bằng chữ và cho thử lại tại chỗ; không có game over.

#### Scenario: Mở gợi ý MG-03

- **WHEN** người chơi bấm nút Gợi ý khi đang ở Tòa B
- **THEN** gợi ý mở ngay không phạt, không đặt lại vị trí; đóng gợi ý giữ nguyên trạng thái và vị trí hiện tại.

#### Scenario: Chọn đúng cửa B204

- **WHEN** người chơi ở Tầng 2 Tòa B và chọn cửa `B204`
- **THEN** buổi học đầu tiên bắt đầu; hoàn tất hội thoại ghi `MG-03`, `Q-01`, `MEM-01`, `STORY_FIRST_LESSON` và bật vết phấn `"Chào lớp mới!"`.

### Requirement: Đủ 12 nhiệm vụ lặp lại theo ba nhóm cơ chế

Game SHALL có đủ 12 nhiệm vụ lặp lại `RQ-01`..`RQ-12` thuộc ba nhóm: **Timing & Rhythm** (`RQ-01`..`RQ-04`), **Physics & Movement** (`RQ-05`..`RQ-08`) và **Quản lý & Giải đố** (`RQ-09`..`RQ-12`). Mỗi nhiệm vụ SHALL có cấu hình `RepeatableQuestDataSO` gồm ID, tên, mô tả, nhóm cơ chế, chế độ đầu vào, chi phí Thể lực, cooldown và các phần thưởng chỉ số.

#### Scenario: Danh sách nhiệm vụ đầy đủ

- **WHEN** người chơi khám phá khuôn viên và Xóm trọ ở GĐ2
- **THEN** tìm thấy đủ 12 điểm nhận nhiệm vụ tương ứng 12 minigame đã triển khai, mỗi điểm hiển thị trạng thái Sẵn sàng, Đang hồi chiêu `mm:ss` hoặc Khóa do Overthinking/thiếu Thể lực.

#### Scenario: Chạy một nhiệm vụ nhóm Timing & Rhythm

- **WHEN** người chơi bắt đầu `RQ-01` Học bài Thư viện hoặc `RQ-02`..`RQ-04`
- **THEN** minigame mở đúng giao diện và cơ chế nhóm (thanh trượt/nhịp phím/nốt QTE/cửa sổ đăng ký); thắng lượt cộng phần thưởng theo cấu hình, đặt cooldown và trả ngữ cảnh khám phá.

#### Scenario: Chạy một nhiệm vụ nhóm Physics & Movement

- **WHEN** người chơi bắt đầu `RQ-05` Tìm phòng học, `RQ-06` Bưng khay cơm Căn-tin, `RQ-07` Đón xe buýt giờ chót hoặc `RQ-08` Dọn phòng & Đổ rác
- **THEN** minigame mô phỏng di chuyển/vật lý nhóm (mê cung né sinh viên, giữ thăng bằng khay, runner né chướng ngại/vũng nước, ném túi rác); thắng/đạt mục tiêu cộng thưởng, cooldown và trở về khám phá.

#### Scenario: Chạy một nhiệm vụ nhóm Quản lý & Giải đố

- **WHEN** người chơi bắt đầu `RQ-09` Làm quen bạn mới, `RQ-10` Trà đá vỉa hè, `RQ-11` Pha chế cà phê trọ hoặc `RQ-12` Xếp xe bãi giữ xe
- **THEN** minigame mở đúng cơ chế nhóm (chọn câu theo Tag, thẻ hội thoại kèm né tuần tra, ghi nhớ công thức pha chế, giải đố Klotski/Rush Hour); hoàn thành cộng thưởng và đặt cooldown.

### Requirement: Phần thưởng, chi phí và cooldown đúng cấu hình

Game SHALL trừ chi phí Thể lực khi nhận nhiệm vụ (nếu có), cộng Xu/Thể lực/Tinh thần/Kiến thức/Thể lực tối đa/Điểm Thân thiện đúng cấu hình `RQ-01..RQ-12`, và ghi cooldown theo thời gian chơi. Thắng `RQ-07` SHALL mở khóa fast-travel về trọ. Game MUST NOT phát thưởng lặp khi chưa hết cooldown hoặc khi tải lại.

#### Scenario: Nhận thưởng RQ-02 tăng Thể lực tối đa

- **WHEN** người chơi thắng `RQ-02` Tập thể dục Công viên
- **THEN** cộng `+70 Xu` và `+5` Thể lực tối đa vĩnh viễn, bắt đầu cooldown 5 phút và tự lưu.

#### Scenario: RQ-11 tiêu hao Thể lực đầu vào

- **WHEN** người chơi nhận `RQ-11` Pha chế cà phê trọ
- **THEN** game kiểm tra và trừ `30` Thể lực theo cấu hình trước khi vào lượt; thắng lượt cộng `+150 Xu`, đặt cooldown 6 phút.

#### Scenario: Thao tác sai hoặc thất bại trong lượt

- **WHEN** người chơi làm sai/không đạt mục tiêu trong một minigame `RQ` hoặc `MG-03`
- **THEN** có phản hồi rõ ràng bằng chữ/biểu tượng và được thử lại; không game over, không mất Kỷ niệm hay tiến trình đã có, không phát thưởng khi chưa thắng.

### Requirement: Gợi ý chủ động không làm đổi lượt

Mỗi minigame SHALL có nút **Gợi ý** cố định mở ngay khi bắt đầu, cho đọc mục tiêu/thao tác và quay lại hoạt động mà không phạt, mất tiến độ hay tự giải đáp án.

#### Scenario: Mở gợi ý ngay từ đầu

- **WHEN** người chơi bấm Gợi ý ngay khi bắt đầu một minigame bất kỳ
- **THEN** nội dung đúng minigame hiện ngay, không yêu cầu chờ hoặc làm sai trước.

#### Scenario: Đóng gợi ý giữa lượt

- **GIVEN** người chơi đã làm một phần hoạt động
- **WHEN** mở rồi đóng Gợi ý
- **THEN** tiếp tục từ trạng thái trước đó, không tự hoàn thành hay đặt lại lượt.

### Requirement: Ngữ cảnh đầu vào sạch khi vào/thoát minigame

Game SHALL khóa di chuyển nền bằng ngữ cảnh phù hợp (`MinigameUI` hoặc `MinigameMove`) khi minigame đang mở và trả về `Exploration` khi hoàn tất, thất bại hoặc đóng đúng cách; thao tác UI MUST NOT tác động xuyên xuống cảnh chơi.

#### Scenario: Thoát minigame về khám phá

- **WHEN** người chơi kết thúc hoặc đóng một minigame
- **THEN** bàn phím/chuột không còn điều khiển UI minigame, nhân vật đứng yên tại điểm an toàn và có thể di chuyển lại ngay.

### Requirement: Thông tin thao tác không phụ thuộc âm thanh hoặc màu

Game SHALL cho hiểu yêu cầu và phản hồi minigame bằng chữ/biểu tượng đọc được khi tắt tiếng, không dùng màu làm dấu hiệu duy nhất.

#### Scenario: Chơi khi tắt tiếng

- **WHEN** người chơi tắt âm thanh và thực hiện hoạt động
- **THEN** vẫn xác định được mục tiêu, thao tác và kết quả đúng/sai từ giao diện.

## Thiết kế nguồn

- Danh sách 12 nhiệm vụ, cơ chế đề xuất, thưởng và cooldown: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) III.A4, III.B4; giá trị thực tế hiện có trong `src/Assets/Game/Resources/Quests/RQ-01..12.asset`.
- RQ-05/RQ-07/RQ-11 có giới hạn thời gian nội bộ của lượt theo kế hoạch (60 giây, 10 giây, 5 giây), nhưng không tạo game over hay khóa tiến trình; luật chi tiết và mức thưởng có thể tinh chỉnh trong asset mà không đổi yêu cầu.
- Không còn `MG-01`, `MG-02`, `MG-04` hay nhiệm vụ Chương 2 cũ trong milestone này.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quản lý cooldown và vòng lặp GĐ2; [memory-journal](../memory-journal/spec.md) quản lý trang `MEM-01`/`MEM-02`/`MEM-04`; [save-slots](../save-slots/spec.md) lưu cooldown và cờ thắng; [presentation-interface](../presentation-interface/spec.md) quản lý ngữ cảnh đầu vào và nút Gợi ý.
