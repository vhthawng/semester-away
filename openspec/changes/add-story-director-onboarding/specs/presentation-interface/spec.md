## ADDED Requirements

### Requirement: Thẻ tiêu đề mốc chuyện

Hệ thống SHALL hiển thị thẻ tiêu đề 3–4 giây khi người chơi lần đầu bước vào một mốc chuyện đã định, cho phép bỏ qua, và MUST NOT hiện lại mốc đó trong cùng ô lưu.

#### Scenario: Lần đầu vào mốc chuyện

- **WHEN** người chơi bước vào một mốc chuyện lần đầu trong ô lưu đang chơi
- **THEN** thẻ tiêu đề hiện 3–4 giây rồi tự tắt; trong lúc thẻ hiện nhân vật đứng yên, sau khi thẻ tắt điều khiển trở lại bình thường.

#### Scenario: Bỏ qua thẻ tiêu đề

- **WHEN** người chơi nhấn phím bỏ qua hoặc bấm nút Skip khi thẻ đang hiện
- **THEN** thẻ tắt ngay, điều khiển trở lại và mốc đó vẫn được ghi là đã xem.

#### Scenario: Tải lại sau khi đã xem

- **WHEN** người chơi tải ô lưu đã xem mốc chuyện đó
- **THEN** thẻ tiêu đề không hiện lại.

### Requirement: Độc thoại nội tâm không khóa di chuyển

Hệ thống SHALL hiển thị độc thoại nội tâm dưới dạng lớp phủ ngắn và MUST NOT khóa di chuyển, mở điện thoại hay tương tác của người chơi.

#### Scenario: Vừa đi vừa đọc độc thoại

- **WHEN** độc thoại nội tâm đang hiện
- **THEN** nhân vật vẫn đi lại và tương tác được; độc thoại tự tắt sau vài giây.

#### Scenario: Rời scene khi đang có độc thoại

- **WHEN** người chơi chuyển scene trong lúc độc thoại còn hiện
- **THEN** lớp phủ tắt và không còn chữ treo trên màn hình của scene mới.

#### Scenario: Hướng dẫn nhập cảnh ở Xóm trọ

- **WHEN** người chơi lần đầu vào Xóm trọ và đứng cạnh balo cùng thùng xốp
- **THEN** độc thoại nhắc nhặt đồ và chạy nhanh bằng Shift, trong khi người chơi vẫn đi lại và nhặt đồ được.

### Requirement: Tin nhắn điện thoại đến một lần

Hệ thống SHALL đánh dấu chấm đỏ khi có tin nhắn cốt truyện mới và MUST NOT lặp lại tin đã đọc trong cùng ô lưu.

#### Scenario: Nhận tin mới

- **WHEN** một mốc dẫn nhập gửi tin nhắn
- **THEN** biểu tượng điện thoại có chấm đỏ, mở điện thoại bằng `P` thấy đúng tin đó.

#### Scenario: Tải lại sau khi đã đọc

- **WHEN** người chơi tải ô lưu đã đọc tin nhắn đó
- **THEN** không còn chấm đỏ và tin không được gửi lại.

#### Scenario: Tin Mẹ ngày đầu thay tin sáng cũ

- **WHEN** người chơi mở tab Tin nhắn khi đã tới Xóm trọ trong mốc ngày đầu
- **THEN** chuỗi tin chỉ có tin `[Tối nay · 19:20]` của Mẹ cho ngày đầu, không chèn tin `[Sáng nay · 07:15]` cũ trước đó, và không còn tin mở Chương 2/3 cũ.

## MODIFIED Requirements

### Requirement: Làm nổi bật ô chỉ số được nhắc

Khi lời hướng dẫn nhắc tới một chỉ số, HUD SHALL phủ một màng mờ tối lên toàn màn hình, chừa sáng đúng ô chỉ số tương ứng (Thể lực, Tinh thần, Kiến thức, Xu hoặc Thẻ sinh viên) và vẽ khung vàng quanh ô đó trong lúc câu thoại đang hiển thị, giữ hộp thoại phía dưới đọc được, rồi trở lại trạng thái thường khi câu thoại kết thúc hoặc bị bỏ qua.

#### Scenario: Nhắc lần lượt bốn chỉ số trong buổi học đầu tiên

- **WHEN** lời thoại buổi học đầu tiên ở `B204` nhắc lần lượt Xu, Thể lực, Tinh thần và Kiến thức
- **THEN** mỗi ô được đưa vào đúng khung vàng giữa màng tối ở lượt của nó, không làm nổi bật đồng thời nhiều ô, và dòng thoại của Vy vẫn đọc được phía dưới.

#### Scenario: Kết thúc lời nhắc

- **WHEN** đoạn nhắc kết thúc hoặc bị bỏ qua
- **THEN** màng tối và khung vàng tắt, mọi ô chỉ số trở lại trạng thái thường, và người chơi đi lại bình thường.

#### Scenario: Thử chạy nhanh lần đầu

- **WHEN** người chơi chạy nhanh bằng Shift lần đầu ở Xóm trọ
- **THEN** thanh Thể lực nháy nhẹ đúng một nhịp rồi tắt, không khóa di chuyển.
