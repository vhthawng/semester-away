# presentation-interface

## Purpose

Đưa các hệ thống P0 vào một bản Windows có giao diện, đầu vào và phản hồi hình/âm nhất quán, đọc được bằng tiếng Việt và chơi được ngoài Unity.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 8–12, 14.1, 15.4–16.1 (F-AUDIO/F-LIGHT/F-BUILD). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Bản Windows có luồng P0 đầy đủ

Game SHALL cung cấp bản Windows chạy ngoài Unity, tích hợp menu, tạo/tải lượt, năm chương, hoạt động, sổ, bản đồ, cảnh kể và danh đề cho cả hai quê.

#### Scenario: Chạy trên máy Windows kiểm thử

- **GIVEN** phiên bản Windows và máy kiểm thử đã được chốt ở D-01/D-12
- **WHEN** chép bản đóng gói tới máy đó và mở không qua Unity Editor
- **THEN** game có đủ tài nguyên, đi hết được từng nhánh quê bằng các lượt riêng, lưu/tải không phụ thuộc đường dẫn máy phát triển.

### Requirement: Không cần dịch vụ trực tuyến trong game

Game SHALL cho chơi và lưu cục bộ mà không cần tài khoản, máy chủ, analytics hoặc kết nối mạng trong phiên P0.

#### Scenario: Chơi khi ngắt mạng

- **WHEN** người chơi mở bản Windows đã tải và ngắt mạng
- **THEN** vẫn chơi, lưu và tải được ba ô; không bị yêu cầu đăng nhập.

### Requirement: Giao diện tiếng Việt rõ thông tin

Game SHALL hiển thị đúng dấu tiếng Việt, tên người nói, mục tiêu và nút cần thao tác; thông tin quan trọng có chữ/biểu tượng, không dựa riêng màu hoặc tiếng.

#### Scenario: Tên dài và tắt tiếng

- **GIVEN** môi trường hiển thị được chốt ở D-12
- **WHEN** dùng tên tiếng Việt dài trong phạm vi nhập được chốt và tắt tiếng
- **THEN** hội thoại/sổ/mục tiêu/nút không bị cắt mất thông tin cần chơi hoặc thiếu glyph tiếng Việt.

### Requirement: UI nhận đầu vào theo ngữ cảnh

Game SHALL không cho cùng thao tác UI tác động xuyên xuống cảnh chơi, kể cả khi nhập tên, chọn thoại, xem sổ, tạm dừng, bản đồ hoặc chọn nguyên liệu.

#### Scenario: Điều hướng giao diện

- **WHEN** người chơi nhập tên hoặc điều hướng bảng UI đang nhận điều khiển
- **THEN** cảnh phía dưới không di chuyển/tương tác do cùng lần bấm đó.

### Requirement: Tạm dừng giữ trạng thái gameplay

Game SHALL dừng thao tác gameplay khi tạm dừng, không tự hoàn thành bước/quest hoặc phát thưởng; tiếp tục giữ đúng trạng thái trước khi dừng.

#### Scenario: Chờ ở menu tạm dừng

- **WHEN** người chơi tạm dừng, chờ và thử thao tác rồi tiếp tục
- **THEN** không có thay đổi gameplay ngoài ý muốn hoặc phần thưởng tự phát sinh.

### Requirement: Mỹ thuật thống nhất

Game SHALL dùng hình khối đơn giản, nét mềm, màu ấm và màu phẳng, cách điệu trường/hai quê từ tư liệu đã xác nhận, giữ nhân vật và đối tượng cần đọc dễ nhận ra.

#### Scenario: Đối chiếu cảnh trường và hai quê

- **GIVEN** tư liệu và chuẩn tài nguyên đã chốt theo D-03/D-08
- **WHEN** xem các cảnh tích hợp
- **THEN** hình ảnh cùng phong cách, có dấu hiệu nhận diện địa điểm và hai quê khác nhau.

### Requirement: Ánh sáng theo chương hoặc cảnh

Game SHALL đặt sáng/chiều/tối theo chương/cảnh; không chạy chu kỳ liên tục theo giờ máy hoặc khiến NPC/nhiệm vụ biến mất vì người chơi chờ.

#### Scenario: Đứng chờ trong một cảnh

- **WHEN** người chơi đứng chờ hoặc thay đổi giờ hệ thống
- **THEN** không làm mất nhiệm vụ/NPC bắt buộc hoặc tự chuyển thời điểm kịch bản; đường và chữ vẫn đọc được.

### Requirement: Nhạc và phản hồi âm thanh cơ bản

Game SHALL có nhạc nhẹ, âm nền theo vùng và hiệu ứng tương tác/nhận Kỷ niệm; không có lồng tiếng trong P0.

#### Scenario: Chuyển vùng và nhận trang

- **WHEN** người chơi đổi bối cảnh rồi nhận Kỷ niệm
- **THEN** âm nền phù hợp cảnh và có phản hồi nhận trang, không yêu cầu nghe giọng nói để hiểu nội dung.

### Requirement: Ba kênh âm lượng được giữ lại

Game SHALL cho chỉnh riêng tổng, nhạc và hiệu ứng; âm môi trường thuộc kênh hiệu ứng, cài đặt được giữ sau khi đóng/mở game.

#### Scenario: Chỉnh rồi khởi động lại

- **WHEN** người chơi chỉnh ba kênh, đóng rồi mở game
- **THEN** các mức đã chỉnh còn giữ; tắt tiếng không làm thiếu thông tin cần hoàn thành hoạt động.

## Thiết kế đề xuất từ nguồn

- [D-01](../../decisions.md): chưa có phiên bản Unity/package/Windows/máy tham chiếu; không tự dựng project bằng phiên bản tùy chọn.
- [D-02](../../decisions.md): WASD/mũi tên, E/Enter, chuột, Esc và quyền mở/đóng sổ theo ngữ cảnh chưa chốt; chỉ Tab mở sổ là đã chốt. Không khóa di chuyển chung mọi minigame.
- Menu 9.2 đề xuất: Tiếp tục/Chơi mới/Cài đặt/Thông tin nhóm/Thoát; tạm dừng có Tiếp tục/Bản đồ trường/Cài đặt/Điều khiển/Về menu. Bản đồ ẩn ở quê đã là yêu cầu trong world-exploration; tên/bố cục các nút còn lại cần chốt.
- [D-08/D-12](../../decisions.md): sprite/khung hoạt ảnh/bảng màu cụ thể, hai mức chữ, độ phân giải 1280×720 và 1920×1080, mục tiêu 60 FPS/chơi ổn từ 30 FPS và thời gian tải chưa là cam kết nghiệm thu.
- Nhạc chuyển êm, số track, âm tại chỗ, thời gian fade và metadata âm thanh là đề xuất; cần chọn tệp/nguồn thực. Không có kênh giọng nói khi không lồng tiếng.
- Quy trình first playable/vertical slice, mốc ba tháng và điều kiện 4/5 người thử là kế hoạch đề xuất, chưa phải kết quả kiểm thử hoặc lịch đã cam kết.
- [D-13](../../decisions.md): nơi phát hành/nộp bài còn mâu thuẫn; không tự thêm itch.io/Donate/thanh toán vào implementation.

## Phụ thuộc

Kiểm chứng luồng tích hợp theo cả chín specs; kiểm tra build, UI, âm thanh và lưu/tải ở cả hai quê. Validation tài liệu không thay thế kiểm thử trên bản Windows.
