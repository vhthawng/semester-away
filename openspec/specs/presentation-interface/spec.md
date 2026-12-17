# presentation-interface

## Purpose

Đưa các hệ thống GĐ1–GĐ2 vào một bản Windows có giao diện, đầu vào và phản hồi hình/âm nhất quán, đọc được bằng tiếng Việt, chơi được ngoài Unity và không cần dịch vụ trực tuyến.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I–IV và [new-proposal.md](../../../new-proposal.md). Trạng thái: yêu cầu milestone GĐ1–GĐ2.

## Requirements

### Requirement: Bản Windows có luồng GĐ1–GĐ2 đầy đủ

Game SHALL cung cấp bản Windows chạy ngoài Unity, tích hợp menu chính, tạo/tải lượt trong 3 ô lưu, cảnh bến xe/Xóm trọ/khuôn viên, dẫn nhập GĐ1, vòng lặp 12 nhiệm vụ GĐ2, HUD 4 chỉ số, Điện thoại, minimap, bản đồ trường, sổ Kỷ niệm và cài đặt âm lượng.

#### Scenario: Chạy trên máy Windows kiểm thử

- **GIVEN** bản Windows và máy kiểm thử theo `D-01`/`D-12`
- **WHEN** chép bản đóng gói tới máy đó và mở không qua Unity Editor
- **THEN** game có đủ tài nguyên, đi hết được GĐ1 và vòng lặp GĐ2 bằng cả hai nhánh quê, lưu/tải không phụ thuộc đường dẫn máy phát triển.

### Requirement: Không cần dịch vụ trực tuyến trong game

Game SHALL cho chơi và lưu cục bộ mà không cần tài khoản, máy chủ, analytics hoặc kết nối mạng.

#### Scenario: Chơi khi ngắt mạng

- **WHEN** người chơi mở bản Windows đã tải và ngắt mạng
- **THEN** vẫn chơi, lưu và tải được ba ô; không bị yêu cầu đăng nhập.

### Requirement: Giao diện tiếng Việt rõ thông tin

Game SHALL hiển thị đúng dấu tiếng Việt, tên người nói, mục tiêu, nhãn nhiệm vụ và nút cần thao tác; thông tin quan trọng có chữ/biểu tượng, không dựa riêng màu hoặc tiếng.

#### Scenario: Tên dài và tắt tiếng

- **GIVEN** môi trường hiển thị theo `D-12` (`1280×720`–`1920×1080`, CanvasScaler tham chiếu `1440×900`)
- **WHEN** dùng tên tiếng Việt dài trong phạm vi nhập được và tắt tiếng
- **THEN** hội thoại/sổ/mục tiêu/nút không bị cắt mất thông tin cần chơi hoặc thiếu glyph tiếng Việt.

### Requirement: UI nhận đầu vào theo ngữ cảnh

Game SHALL dùng `InputContextManager` để không cho cùng thao tác UI tác động xuyên xuống cảnh chơi khi đang nhập tên, chọn thoại, xem sổ, tạm dừng, bản đồ, điện thoại, minigame hoặc tiêu đề/bay camera.

#### Scenario: Điều hướng giao diện

- **WHEN** người chơi nhập tên hoặc điều hướng bảng UI đang nhận điều khiển
- **THEN** cảnh phía dưới không di chuyển/tương tác do cùng lần bấm đó.

### Requirement: HUD bốn chỉ số và trạng thái bất lợi

HUD SHALL hiển thị thường trực **Xu**, thanh **Thể lực**, thanh **Tinh thần**, điểm **Kiến thức** (kèm mốc qua môn 300), **Ngày & Ca** (Sáng/Chiều/Đêm), trạng thái **Thẻ sinh viên** và huy hiệu vật đang mang (nếu có); cập nhật ngay khi chỉ số thay đổi qua `GameEventManager`.

#### Scenario: Chỉ số thay đổi

- **WHEN** người chơi ăn tại Căn-tin, ngủ trọ, uống trà đá, nhận thưởng nhiệm vụ hoặc bị trừ Thể lực
- **THEN** ô chỉ số tương ứng trên HUD cập nhật ngay, kèm cảnh báo chữ/biểu tượng khi vào Kiệt sức hoặc Overthinking.

### Requirement: Thẻ tiêu đề và độc thoại mốc chuyện

Game SHALL hiển thị thẻ tiêu đề 3–4 giây, bỏ qua được, khi lần đầu vào mốc chuyện đã định và MUST NOT hiện lại trong cùng ô lưu; độc thoại nội tâm SHALL hiển thị dạng lớp phủ ngắn, không khóa di chuyển, tự tắt và tự dọn khi đổi scene.

#### Scenario: Lần đầu vào mốc chuyện

- **WHEN** người chơi lần đầu vào một mốc chuyện trong ô lưu đang chơi
- **THEN** thẻ tiêu đề hiện 3–4 giây rồi tự tắt hoặc tắt khi bấm bỏ qua; nhân vật đứng yên trong lúc thẻ hiện và điều khiển trở lại sau đó.

#### Scenario: Tải lại sau khi đã xem

- **WHEN** người chơi tải ô lưu đã xem mốc chuyện đó
- **THEN** thẻ tiêu đề không hiện lại.

#### Scenario: Vừa đi vừa đọc độc thoại

- **WHEN** độc thoại nội tâm đang hiện
- **THEN** nhân vật vẫn đi lại và tương tác được; độc thoại tự tắt sau vài giây.

### Requirement: Làm nổi bật ô chỉ số được nhắc

Khi lời hướng dẫn nhắc tới một chỉ số, HUD SHALL phủ màng mờ tối lên phần HUD còn lại, chừa sáng đúng ô chỉ số tương ứng (Xu, Thể lực, Tinh thần, Kiến thức hoặc Thẻ sinh viên) và vẽ khung vàng quanh ô đó trong lúc câu thoại hiển thị, giữ hộp thoại đọc được, rồi trở lại trạng thái thường khi câu thoại kết thúc hoặc bị bỏ qua.

#### Scenario: Nhắc lần lượt bốn chỉ số trong buổi học đầu tiên

- **WHEN** lời thoại buổi học đầu tiên ở `B204` nhắc lần lượt Xu, Thể lực, Tinh thần và Kiến thức
- **THEN** mỗi ô được đưa vào đúng khung vàng giữa màng tối ở lượt của nó, không làm nổi bật đồng thời nhiều ô, và dòng thoại vẫn đọc được phía dưới.

#### Scenario: Kết thúc lời nhắc

- **WHEN** đoạn nhắc kết thúc hoặc bị bỏ qua
- **THEN** màng tối và khung vàng tắt, mọi ô chỉ số trở lại trạng thái thường, và người chơi đi lại bình thường.

### Requirement: Tạm dừng giữ trạng thái gameplay

Game SHALL dừng thao tác gameplay khi tạm dừng hoặc mở bảng UI modal, không tự hoàn thành bước/quest hoặc phát thưởng; tiếp tục giữ đúng trạng thái trước khi dừng.

#### Scenario: Chờ ở menu tạm dừng

- **WHEN** người chơi tạm dừng, chờ và thử thao tác rồi tiếp tục
- **THEN** không có thay đổi gameplay ngoài ý muốn hoặc phần thưởng tự phát sinh.

### Requirement: Mỹ thuật thống nhất 32-bit Hi-Bit

Game SHALL dùng phong cách **32-bit Hi-Bit Pixel Art** (`Filter Mode = Point`, `Uncompressed`, PPU phù hợp) và UI **Cozy Wood** với font TextMeshPro Dynamic SDF tiếng Việt (`Baloo 2` + `Be Vietnam Pro`), giữ nhân vật và đối tượng cần đọc dễ nhận ra; tuân thủ [quy chuẩn art](../../../.agents/rules/hibit-32bit-art-style.md).

#### Scenario: Đối chiếu cảnh trường và Xóm trọ

- **GIVEN** chuẩn tài nguyên theo `D-08`
- **WHEN** xem các cảnh tích hợp
- **THEN** hình ảnh cùng phong cách, có dấu hiệu nhận diện địa điểm và hai quê khác nhau, không còn tài nguyên của khu Chương 2 cũ ngoài phần tái sử dụng hợp lệ (căn tin/trà đá).

### Requirement: Nhạc và phản hồi âm thanh cơ bản

Game SHALL có nhạc nhẹ, âm nền theo vùng và hiệu ứng tương tác/nhận Kỷ niệm; không có lồng tiếng. Ba kênh âm lượng (tổng, nhạc, hiệu ứng) SHALL chỉnh riêng được và giữ sau khi đóng/mở game.

#### Scenario: Chỉnh rồi khởi động lại

- **WHEN** người chơi chỉnh ba kênh âm lượng, đóng rồi mở game
- **THEN** các mức đã chỉnh còn giữ; tắt tiếng không làm thiếu thông tin cần hoàn thành hoạt động.

## Thiết kế nguồn

- Phong cách hình ảnh, font và UI: `D-08`, `D-12` trong [decisions.md](../../decisions.md) và [.agents/rules/hibit-32bit-art-style.md](../../../.agents/rules/hibit-32bit-art-style.md).
- Menu chính, tạo nhân vật, Điện thoại (`P`), Tạm dừng (`Esc`), Sổ (`Tab`), Bản đồ trường GĐ1–GĐ2 đã triển khai trong `src/Assets/Game/`.
- Không có lồng tiếng, không giao dịch trong game, không dịch vụ trực tuyến.

## Phụ thuộc

Kiểm chứng luồng tích hợp theo các spec GĐ1–GĐ2; kiểm tra build Windows, UI, âm thanh và lưu/tải ở cả hai quê. Validation tài liệu không thay thế kiểm thử trên bản Windows.
