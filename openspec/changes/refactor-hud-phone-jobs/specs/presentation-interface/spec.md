## ADDED Requirements

### Requirement: Bố cục HUD khám phá theo bốn góc

Trong lúc khám phá ở Xóm trọ và khuôn viên, HUD SHALL đặt khối chỉ số gọn (chân dung tròn của nhân vật, tên, quê, thanh Thể lực, thanh Tinh thần, Xu, Kiến thức, Thẻ sinh viên) ở góc trái trên, đồng hồ Ngày & Ca và một hàng thông báo chung ở giữa trên, minimap tròn và ô mục tiêu ở góc phải trên, toast Kỷ niệm ở góc trái dưới, nhắc phím tương tác ở giữa dưới, và ba nút biểu tượng ở góc phải dưới; vùng giữa màn hình MUST để trống, không phần tử nào chồng lên nhau ở tỉ lệ 16:10 và 16:9.

#### Scenario: Cùng bố cục ở hai scene

- **WHEN** người chơi đi từ Xóm trọ sang khuôn viên bằng VinBus 08 rồi quay lại
- **THEN** khối chỉ số, đồng hồ, ô mục tiêu và ba nút biểu tượng ở cùng vị trí trong cả hai scene; ở Xóm trọ không có minimap và ô mục tiêu nằm sát góc phải trên.

#### Scenario: Chân dung theo ngoại hình

- **WHEN** người chơi vào game bằng một ô lưu đã tạo nhân vật
- **THEN** chân dung tròn trong khối chỉ số dùng đúng tóc, mắt và trang phục của nhân vật đó.

#### Scenario: Mục tiêu dài

- **WHEN** nội dung mục tiêu dài nhiều dòng
- **THEN** ô mục tiêu cao lên theo nội dung, tiêu đề và mô tả không chồng lên nhau và không tràn ra ngoài ô.

#### Scenario: Đổi độ phân giải

- **WHEN** chạy ở 1440×900, 1920×1080 và 1280×720
- **THEN** không phần tử HUD nào chồng lên nhau và vùng giữa màn hình không bị che.

#### Scenario: Thông báo dồn về một hàng

- **WHEN** người chơi nhận thưởng nhiệm vụ trong lúc một thông báo hệ thống đang hiện
- **THEN** thông báo hệ thống lần lượt hiện ở cùng một hàng dưới đồng hồ (thông báo sau chờ thông báo trước tắt), còn số cộng/trừ chỉ số bay ngay dưới khối chỉ số; không thông báo nào che đồng hồ, minimap hay ô mục tiêu.

### Requirement: Nút biểu tượng Điện thoại, Sổ và Menu

HUD khám phá SHALL có ba nút chỉ gồm biểu tượng, không có nền khung: Điện thoại (mở điện thoại, như `P`), Sổ (mở Sổ Kỷ niệm, như `Tab`) và Menu hình ba gạch (mở menu tạm dừng, như `Esc`); nút Điện thoại giữ chấm đỏ khi có tin chưa đọc.

#### Scenario: Bấm từng nút

- **WHEN** người chơi lần lượt bấm nút Điện thoại, Sổ và Menu
- **THEN** mở đúng điện thoại, Sổ Kỷ niệm và menu tạm dừng, giống bấm `P`, `Tab` và `Esc`; đóng bảng trả điều khiển về khám phá.

#### Scenario: Có tin nhắn mới

- **WHEN** điện thoại nhận tin nhắn chưa đọc
- **THEN** nút Điện thoại hiện chấm đỏ cho tới khi người chơi mở tin đó.

### Requirement: Bảng đang mở nằm trên cùng và đóng được như modal

Mọi bảng đang mở (Điện thoại, Sổ Kỷ niệm, menu tạm dừng, bản đồ, phím điều khiển, gợi ý, bảng tại địa điểm) SHALL vẽ trên toàn bộ HUD và đóng được bằng `Esc` hoặc bằng cách bấm vào vùng mờ bên ngoài; bấm vào chính bảng MUST NOT đóng nó.

#### Scenario: Điện thoại che HUD

- **WHEN** người chơi mở điện thoại trong khuôn viên
- **THEN** điện thoại nằm trên minimap và các ô HUD khác.

#### Scenario: Đóng bằng vùng mờ

- **WHEN** người chơi bấm vào vùng mờ bên ngoài điện thoại
- **THEN** điện thoại đóng và điều khiển trở về khám phá; bấm vào thân máy không đóng.

### Requirement: Danh sách phím trong menu tạm dừng

HUD khám phá MUST NOT có thanh phím cố định ở đáy màn hình; menu tạm dừng SHALL có mục liệt kê phím điều khiển (di chuyển, chạy nhanh, tương tác, Điện thoại, Sổ, tạm dừng).

#### Scenario: Tra phím điều khiển

- **WHEN** người chơi mở menu tạm dừng và chọn mục phím điều khiển
- **THEN** thấy đủ phím di chuyển, chạy nhanh, tương tác, Điện thoại, Sổ và tạm dừng; đóng mục trả về menu tạm dừng và gameplay vẫn dừng.

### Requirement: Nút Gợi ý minigame chỉ hiện trong minigame

Nút Gợi ý cố định của minigame SHALL chỉ hiện trong lúc một minigame đang chạy và MUST NOT hiện trên HUD khám phá.

#### Scenario: Khám phá rồi vào minigame tìm phòng

- **WHEN** người chơi đi trong khuôn viên rồi bắt đầu minigame tìm phòng `MG-03`
- **THEN** khi khám phá không có nút Gợi ý; khi `MG-03` bắt đầu nút Gợi ý hiện ngay và mở được nội dung đúng minigame.

## MODIFIED Requirements

### Requirement: HUD bốn chỉ số và trạng thái bất lợi

HUD SHALL hiển thị thường trực **Xu**, thanh **Thể lực**, thanh **Tinh thần**, điểm **Kiến thức** (kèm mốc qua môn 300), **Ngày & Ca** (Sáng/Chiều/Đêm), trạng thái **Thẻ sinh viên** và huy hiệu vật đang mang (nếu có); cập nhật ngay khi chỉ số thay đổi qua `GameEventManager`. Tên, quê và trạng thái Thẻ sinh viên SHALL nằm trong cùng khối chỉ số, không có thẻ riêng.

#### Scenario: Chỉ số thay đổi

- **WHEN** người chơi ăn tại Căn-tin, ngủ trọ, uống trà đá, nhận thưởng nhiệm vụ hoặc bị trừ Thể lực
- **THEN** ô chỉ số tương ứng trên HUD cập nhật ngay, kèm cảnh báo chữ/biểu tượng khi vào Kiệt sức hoặc Overthinking.

#### Scenario: Nhận Thẻ sinh viên

- **WHEN** người chơi nhận Thẻ sinh viên nhựa tại bàn thủ tục
- **THEN** biểu tượng Thẻ sinh viên trong khối chỉ số chuyển từ trạng thái chưa có sang đã có, không xuất hiện thêm thẻ HUD riêng.
