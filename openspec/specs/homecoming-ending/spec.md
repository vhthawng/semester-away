# homecoming-ending

## Purpose

Hoàn tất học kỳ bằng đoạn về quê và cảnh gia đình riêng cho Bình Định/Quảng Ngãi, để ba Kỷ niệm được chọn quyết định chuyện kể mà vẫn giữ một hướng kết đoàn tụ.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 1.3, 3.1, 4.13 (MEC-09), 6.2, **9.9 UI-PICK đã chấp thuận**, 14.1 (F-BD/F-QNG/F-PICK). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Hai nhánh quê hoàn chỉnh

Game SHALL có cả Bình Định và Quảng Ngãi trong P0, mỗi lượt chỉ đi nhánh đã chọn, với bối cảnh và lời kể phù hợp từng quê.

#### Scenario: Kiểm tra hai lượt riêng

- **WHEN** chơi hết một lượt Bình Định và một lượt Quảng Ngãi
- **THEN** mỗi lượt đến đúng nhánh và có cảnh gia đình hoàn chỉnh, không lẫn địa danh/đạo cụ/thoại của nhánh kia.

### Requirement: Đoạn quê không thêm cổng hoạt động phụ

Game SHALL cho đi qua chợ và đường về nhà tới gia đình; tương tác món ăn/địa danh không là cổng bắt buộc. Không có minigame, quest phụ hoặc thử thách hạn giờ mới ở quê.

#### Scenario: Đi thẳng về nhà

- **WHEN** người chơi bỏ tương tác tại điểm ngắm cảnh/món ăn và đi về nhà
- **THEN** vẫn gặp gia đình và bắt đầu chọn Kỷ niệm để kể.

### Requirement: Nhận MEM-09 trước màn kể

Game SHALL mở MEM-09 một lần sau cảnh chợ mở đầu chương 5, trước khi về nhà chọn trang; MEM-09 xem được trong sổ nhưng không được chọn để kể học kỳ.

#### Scenario: Vào quê rồi xem danh sách kể

- **WHEN** người chơi qua cảnh chợ và tới màn kể tại nhà
- **THEN** đã có MEM-09 trong sổ nhưng danh sách chọn chỉ gồm trang học kỳ hợp lệ.

### Requirement: Chọn ba trang hợp lệ khác nhau

Game SHALL chỉ bật xác nhận kể khi có đúng ba ID khác nhau đã mở trong MEM-01..08; không có tổ hợp đúng/sai hoặc điểm xếp hạng.

#### Scenario: Chưa đủ ba trang

- **WHEN** người chơi mới chọn 0, 1 hoặc 2 trang
- **THEN** nút kể chưa được bật và Q-05 chưa hoàn thành.

#### Scenario: Chọn lại ID đã dùng

- **GIVEN** một trang đã có trong một ô
- **WHEN** người chơi chọn lại ID đó
- **THEN** tiêu điểm chuyển tới ô đã có trang, không nhân đôi ID.

### Requirement: Xem và thay lựa chọn không mất ô khác

Game SHALL hiện ba ô, ảnh thu nhỏ, tiêu đề và dòng cảm xúc; cho xem toàn trang rồi trở về giữ nháp, thay một ô mà không xóa hai ô còn lại.

#### Scenario: Xem toàn trang và thay một ô

- **GIVEN** đã chọn các trang vào ô
- **WHEN** xem toàn trang rồi quay lại, sau đó thay một ô bằng trang hợp lệ khác
- **THEN** các ô không được thay giữ nguyên, danh sách và xem trước phản ánh lựa chọn mới.

### Requirement: Quay lại giữ nháp trong phiên

Game SHALL cho quay về nhà trước xác nhận kể và giữ lựa chọn nháp khi mở lại màn kể trong cùng phiên.

#### Scenario: Rời màn chọn rồi quay lại

- **GIVEN** chưa xác nhận kể
- **WHEN** dùng hành động Quay lại rồi mở lại màn chọn trong phiên
- **THEN** nháp còn nguyên, Q-05_DONE chưa được ghi; không suy ra phím Esc từ hành động này.

### Requirement: Kể và đáp theo ID cùng thứ tự

Game SHALL ghi ba ID theo thứ tự đã xác nhận, đặt Q-05_DONE và kể theo thứ tự đó; mỗi ID có lời kể/phản hồi riêng, kể cả khi ba trang cùng nhóm.

#### Scenario: Ba trang cùng nhóm

- **GIVEN** ba ID khác nhau đã mở, cùng thuộc nhóm Bạn bè
- **WHEN** người chơi xác nhận kể
- **THEN** gia đình phản hồi theo từng ID thay vì lặp một câu theo nhóm; vẫn cùng hướng kết đoàn tụ.

### Requirement: Khôi phục trước xác nhận

Game SHALL tải lại về trước màn chọn tại nhà nếu người chơi thoát khi chỉ có nháp, chưa xác nhận kể; không tự ghi Q-05_DONE.

#### Scenario: Thoát khi đang chọn

- **WHEN** người chơi thoát rồi tải lượt trước khi xác nhận kể
- **THEN** trở về trước màn chọn tại nhà, không tự kể từ nháp của phiên đã thoát.

### Requirement: Khôi phục sau xác nhận

Game SHALL tải lại cảnh gia đình từ đầu theo ba ID/thứ tự đã lưu khi đã xác nhận nhưng chưa hết danh đề; không bắt chọn lại hoặc trao thưởng lần nữa.

#### Scenario: Thoát giữa cảnh kể

- **WHEN** người chơi xác nhận ba trang rồi thoát/tải trước khi hết danh đề
- **THEN** cảnh gia đình đúng quê phát từ đầu với lựa chọn đã lưu, Q-05_DONE vẫn giữ.

### Requirement: Ghi nhận xem hết kết thúc

Game SHALL hiện danh đề sau cảnh kể, ghi ENDING_SEEN vào đúng ô khi xem hết và giữ nguyên Kỷ niệm/quan hệ/lựa chọn.

#### Scenario: Hoàn tất cảnh cuối

- **WHEN** danh đề kết thúc
- **THEN** đúng lượt được đánh dấu ENDING_SEEN, hai ô khác không thay đổi.

## Thiết kế đề xuất từ nguồn

- [D-03/D-04](../../decisions.md): chưa chọn địa danh, món ăn, ảnh, lời kể và câu đáp của từng ID cho mỗi quê; FAM-01 là mẹ vẫn là đề xuất. Không tự viết thay thành nội dung đã duyệt.
- [D-02](../../decisions.md): điều hướng bằng chuột/mũi tên, E/Enter xác nhận và Esc quay lại chưa chốt đủ ngữ cảnh; yêu cầu trên mô tả hành động, không chốt phím.
- [D-11](../../decisions.md): hành vi Tiếp tục với ô đã ENDING_SEEN chưa chọn; không tự cam kết đi dạo sau kết hoặc chọn lại ba trang.
- Luật chọn/kể và phục hồi trước/sau xác nhận được chốt lại ở 9.9, dù 4.13 ban đầu ghi đề xuất. Nhiều sắc thái kết, bạn nhắn/gọi ở kết và ảnh thuộc P1, không có trong spec P0.

## Phụ thuộc

[memory-journal](../memory-journal/spec.md) bảo đảm năm trang trường bắt buộc; [player-character](../player-character/spec.md) quyết định quê; [save-slots](../save-slots/spec.md) lưu lựa chọn/trạng thái đúng ô.
