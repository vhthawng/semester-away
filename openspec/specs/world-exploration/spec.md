# world-exploration

## Purpose

Tạo không gian trường và tuyến khám phá dễ định hướng, cho phép người chơi đi lại, tương tác và xem bản đồ mà không mở sai tiến trình câu chuyện.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 4.2–4.3, 5.4, 6.1–6.7, 9.5 (F-CAMPUS/F-MAP). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Giản lược toàn khuôn viên

Game SHALL thể hiện ngoại thất toàn khuôn viên KHTN cơ sở 2 theo khảo sát được xác nhận; chỉ dựng nội thất phục vụ gameplay/câu chuyện.

#### Scenario: Đối chiếu khuôn viên

- **GIVEN** danh sách khối nhà và lối đi đã được nhóm xác nhận theo D-03
- **WHEN** đối chiếu bản đồ chơi với danh sách đó
- **THEN** ngoại thất có đủ phạm vi; sáu điểm hoạt động không được dùng thay cho toàn bộ khối nhà.

### Requirement: Sáu địa điểm hoạt động

Game SHALL có cổng trường, sân/hành lang, giảng đường, thư viện, căng tin, quán nước/khu sinh hoạt làm sáu địa điểm hoạt động chính.

#### Scenario: Nhận ra điểm đến

- **WHEN** người chơi khám phá trường
- **THEN** có thể nhận diện sáu địa điểm bằng bối cảnh, biển hoặc chỉ dẫn; mỗi nơi phục vụ nội dung đã định cho nó.

### Requirement: Khám phá và tương tác tại địa điểm

Game SHALL cho người chơi di chuyển trong không gian 2D và tương tác với NPC, chỉ dẫn, điểm hoạt động và lối chuyển cảnh phục vụ câu chuyện.

#### Scenario: Tiếp cận hoạt động

- **GIVEN** hoạt động đã mở theo chương
- **WHEN** người chơi đến địa điểm và thực hiện thao tác tương tác hợp lệ
- **THEN** nội dung tương ứng có thể bắt đầu, không yêu cầu hành trang tự do hoặc tài nguyên tiền tệ.

### Requirement: Bản đồ trường tĩnh theo khu

Game SHALL cung cấp bản đồ tĩnh toàn trường từ menu tạm dừng, ghi tên khu, khu hiện tại và khu mục tiêu; không ghim chính xác cửa/kệ/NPC hoặc tự vẽ đường.

#### Scenario: Xem bản đồ tại ngoại thất hoặc nội thất trường

- **GIVEN** người chơi ở khuôn viên hoặc nội thất thuộc trường trong chương 1–4
- **WHEN** mở tạm dừng rồi chọn Bản đồ trường
- **THEN** sơ đồ hiện đúng khu hiện tại và khu mục tiêu, nhất quán với cảnh chơi.

#### Scenario: Mục tiêu chưa có khu duy nhất

- **WHEN** mục tiêu đang theo dõi chưa xác định một khu duy nhất
- **THEN** bản đồ ghi NPC/việc cần hỏi thay vì đặt dấu ở một khu suy đoán.

### Requirement: Đóng bản đồ về tạm dừng

Game SHALL trả về menu tạm dừng khi đóng bản đồ trường và giữ gameplay ở trạng thái dừng.

#### Scenario: Đóng bảng bản đồ

- **WHEN** người chơi đóng bản đồ đang mở từ menu tạm dừng
- **THEN** menu tạm dừng hiện lại; gameplay chưa tự tiếp tục.

### Requirement: Không mở bản đồ trường ở quê

Game SHALL ẩn mục Bản đồ trường trong chương 5 ở cả hai nhánh quê; P0 không có bản đồ quê, mini-map thường trực hoặc tự dẫn đường.

#### Scenario: Tạm dừng ở mỗi quê

- **WHEN** người chơi mở tạm dừng ở Bình Định hoặc Quảng Ngãi trong chương 5
- **THEN** không có mục Bản đồ trường và không hiển thị vị trí ở quê lên sơ đồ trường.

## Thiết kế đề xuất từ nguồn

Định danh địa điểm được giữ để truy vết; bố cục, lối vào/nội thất và ma trận hoạt động chi tiết cần chốt cùng [D-03/D-05](../../decisions.md).

| ID | Địa điểm | Chương có hoạt động theo ma trận đề xuất 6.2 |
| --- | --- | --- |
| AREA-01 | Cổng | 1 |
| AREA-02 | Sân/hành lang | 1, 2, 4 |
| AREA-03 | Giảng đường | 1, 4 |
| AREA-04 | Thư viện | 3, 4 |
| AREA-05 | Căng tin | 2–4; Q-08 tùy chọn |
| AREA-06 | Quán nước/khu sinh hoạt | 2 |
| AREA-07/08 | Bình Định/Quảng Ngãi | 5, chỉ nhánh đã chọn |

- Sáu khu trường có thể đi dạo trong chương 1–4 dù chưa có hoạt động mới; quest mở theo chương, không khóa cửa vô lý. Đây là chi tiết ma trận đề xuất.
- Sân làm nút giao nối các nhánh; 8–9 scene chỉ là inventory dự kiến. Không bắt buộc mọi nội thất là một Unity scene riêng.
- [D-15](../../decisions.md): WASD/mũi tên, tốc độ cố định, chuẩn hóa hướng chéo, va chạm vật cản/biên, khoảng cách và ưu tiên tương tác, camera bám/che khuất là thiết kế cần xác nhận trước khi khóa hành vi chi tiết. Ước lượng sân→địa điểm 30–60 giây chưa đo.
- Dấu vết môi trường sau quest và ánh sáng theo cảnh: D-14 và presentation-interface. Không thêm chạy, stamina, nhảy hoặc fast travel.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quyết định tiến trình; [presentation-interface](../presentation-interface/spec.md) quản lý ngữ cảnh đầu vào. Hai quê thuộc [homecoming-ending](../homecoming-ending/spec.md).
