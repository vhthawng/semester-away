## REMOVED Requirements

### Requirement: Làm nổi bật ô chỉ số được nhắc

**Reason**: Hướng dẫn bốn chỉ số chuyển từ buổi học B204 sang buổi sinh hoạt công dân.

**Migration**: Thay bằng yêu cầu "Làm nổi bật chỉ số trong lời dẫn".

## ADDED Requirements

### Requirement: Làm nổi bật chỉ số trong lời dẫn

Khi lời hướng dẫn nhắc tới một chỉ số, HUD SHALL phủ màng mờ tối lên phần HUD còn lại, chừa sáng đúng ô chỉ số tương ứng (Xu, Thể lực, Tinh thần, Kiến thức hoặc Thẻ sinh viên) và vẽ khung vàng quanh ô đó trong lúc câu thoại hiển thị, giữ hộp thoại đọc được, rồi trở lại trạng thái thường khi câu thoại kết thúc hoặc bị bỏ qua.

#### Scenario: Nhắc lần lượt bốn chỉ số trong buổi sinh hoạt công dân

- **WHEN** lời dẫn ở buổi sinh hoạt công dân tại tòa F nhắc lần lượt Xu, Thể lực, Tinh thần và Kiến thức
- **THEN** mỗi ô được đưa vào đúng khung vàng giữa màng tối ở lượt của nó, không làm nổi bật đồng thời nhiều ô, và dòng thoại vẫn đọc được phía dưới.

#### Scenario: Kết thúc lời nhắc

- **WHEN** đoạn nhắc kết thúc hoặc bị bỏ qua
- **THEN** màng tối và khung vàng tắt, mọi ô chỉ số trở lại trạng thái thường, và người chơi đi lại bình thường.
