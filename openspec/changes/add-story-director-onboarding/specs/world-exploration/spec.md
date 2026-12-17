## ADDED Requirements

### Requirement: Bay camera giới thiệu khuôn viên lần đầu

Khi người chơi lần đầu vào `Scene_Campus`, game SHALL chạy đoạn bay camera giới thiệu khuôn viên khoảng 15 giây, bao quát lần lượt Tòa Điều Hành, cổng trường, Vườn Điều/Hồ trung tâm, các tòa học và Tòa B, cho phép bỏ qua, và MUST NOT chạy lại trong cùng ô lưu.

#### Scenario: Lần đầu vào trường

- **WHEN** người chơi vào `Scene_Campus` lần đầu trong ô lưu
- **THEN** camera bay khoảng 15 giây qua Tòa Điều Hành → cổng trường → Vườn Điều/Hồ trung tâm → các tòa học → Tòa B, zoom đủ rộng để soi hết cảnh quan, rồi trở về nhân vật và người chơi đi lại bình thường.

#### Scenario: Bỏ qua đoạn bay camera

- **WHEN** người chơi nhấn phím bỏ qua hoặc bấm nút "Bỏ qua giới thiệu" khi camera đang bay
- **THEN** camera trở về nhân vật ngay và điều khiển có lại tức thì.

#### Scenario: Rời trường rồi quay lại

- **WHEN** người chơi rời `Scene_Campus` rồi vào lại, kể cả sau khi tải ô lưu
- **THEN** đoạn bay camera không chạy lại.

### Requirement: Chỉ dẫn vị trí tạm cho bước dẫn nhập

Game SHALL hiển thị dấu chỉ dẫn tạm cho mục tiêu của bước dẫn nhập đang mở (bàn Thẻ sinh viên tại Tòa Điều Hành rồi tới Tòa B / lớp `B204`) và MUST xóa dấu đó khi buổi học đầu tiên hoàn tất.

#### Scenario: Bước nhận Thẻ sinh viên

- **WHEN** người chơi bắt đầu ngày đầu ở trường mà chưa có Thẻ sinh viên (chuyến VinBus 08 đầu từ Xóm trọ chỉ miễn phí vé, không tự cấp thẻ)
- **THEN** có dấu chỉ dẫn và banner mục tiêu tới bàn Thẻ sinh viên ở Tòa Điều Hành cạnh cổng trường; bấm tương tác tại bàn mới nhận Thẻ sinh viên.

#### Scenario: Chuyển sang bước tìm phòng học & buổi học đầu tiên

- **WHEN** người chơi nhận Thẻ sinh viên
- **THEN** dấu chỉ dẫn và mục tiêu chuyển sang Tòa B để vào Tầng 2 tìm đúng lớp `B204`, không còn chỉ Tòa Điều Hành; Vy và Anh Tuấn vẫn là NPC trò chuyện tùy chọn, không bắt buộc ghé trước.

#### Scenario: Kết thúc chuỗi dẫn nhập

- **WHEN** người chơi vào đúng lớp `B204` và hoàn tất buổi học đầu tiên
- **THEN** không còn dấu chỉ dẫn tạm; bản đồ nhỏ trở lại đánh dấu các nhiệm vụ lặp lại và không còn khu/cổng Chương 2 cũ.

#### Scenario: Tiếp tục ô lưu đang ở khuôn viên

- **WHEN** người chơi đang ở `Scene_Campus` (kể cả chưa có Thẻ sinh viên) rồi lưu và bấm "Tiếp tục" ở màn hình chính
- **THEN** game mở lại `Scene_Campus` với đúng khu vực và trạng thái dẫn nhập đã lưu, không đưa về Xóm trọ, `Chapter1_FirstDay` cũ hay `Chapter2_Integration` đã xoá; khi lên VinBus 08 lần đầu từ Xóm trọ, save cũng ghi nhận đang ở `Scene_Campus`.
