# homecoming-ending

## Purpose

Giữ khung kết thúc học kỳ cho **Giai đoạn 5 (Tuần lễ Thi Cuối Kỳ & Kết thúc)** với hai nhánh quê Bình Định/Quảng Ngãi, cảnh gia đình và việc chọn ba Kỷ niệm để kể; milestone GĐ1–GĐ2 chỉ triển khai phần quê khởi hành, chưa mở cảnh kết thúc.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục II.1–II.2 và [new-proposal.md](../../../new-proposal.md). Trạng thái: phạm vi giai đoạn sau (GĐ5); chưa triển khai trong milestone hiện tại.

## Requirements

### Requirement: Hai nhánh quê trong cùng bản build

Game SHALL có cả Bình Định và Quảng Ngãi; mỗi lượt chỉ đi nhánh quê đã chọn từ màn Tạo nhân vật, với bối cảnh và lời kể phù hợp từng quê. Trong GĐ1, quê đã chọn SHALL thể hiện ngay qua thùng xốp đặc sản ở Prologue, tin nhắn Mẹ và cảnh bến xe.

#### Scenario: Kiểm tra hai lượt riêng

- **WHEN** chơi một lượt Bình Định và một lượt Quảng Ngãi
- **THEN** mỗi lượt giữ đúng quê đã chọn và không lẫn địa danh/đạo cụ/thoại của nhánh kia.

### Requirement: Chọn ba Kỷ niệm hợp lệ khác nhau

Ở GĐ5, game SHALL chỉ cho xác nhận kể khi người chơi chọn đúng ba ID khác nhau đã mở trong `MEM-01..08`; `MEM-09` (chuyến về quê) xem được trong sổ nhưng không thuộc tập để kể học kỳ. Không có tổ hợp đúng/sai hay điểm xếp hạng.

#### Scenario: Chưa đủ ba trang

- **WHEN** người chơi mới chọn 0, 1 hoặc 2 trang
- **THEN** hành động xác nhận kể chưa được bật và trạng thái kết thúc chưa ghi.

#### Scenario: Chọn lại ID đã dùng

- **GIVEN** một trang đã có trong một ô
- **WHEN** người chơi chọn lại ID đó
- **THEN** tiêu điểm chuyển tới ô đã có trang, không nhân đôi ID.

### Requirement: Chọn và thay lựa chọn không mất ô khác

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
- **THEN** nháp còn nguyên và trạng thái xác nhận kể chưa được ghi.

### Requirement: Kể và đáp theo ID cùng thứ tự

Game SHALL ghi ba ID theo thứ tự đã xác nhận và kể theo đúng thứ tự đó; mỗi ID có lời kể/phản hồi riêng, kể cả khi ba trang cùng nhóm.

#### Scenario: Ba trang cùng nhóm

- **GIVEN** ba ID khác nhau đã mở, cùng thuộc nhóm Bạn bè
- **WHEN** người chơi xác nhận kể
- **THEN** gia đình phản hồi theo từng ID thay vì lặp một câu theo nhóm.

### Requirement: Khôi phục trước và sau xác nhận

Game SHALL tải lại về trước màn chọn tại nhà nếu người chơi thoát khi chỉ có nháp; nếu đã xác nhận nhưng chưa hết danh đề, SHALL tải lại cảnh gia đình từ đầu theo ba ID/thứ tự đã lưu, không bắt chọn lại hoặc trao thưởng lần nữa.

#### Scenario: Thoát khi đang chọn

- **WHEN** người chơi thoát rồi tải lượt trước khi xác nhận kể
- **THEN** trở về trước màn chọn tại nhà, không tự kể từ nháp của phiên đã thoát.

#### Scenario: Thoát giữa cảnh kể

- **WHEN** người chơi xác nhận ba trang rồi thoát/tải trước khi hết danh đề
- **THEN** cảnh gia đình đúng quê phát từ đầu với lựa chọn đã lưu.

### Requirement: Ba kết thúc GĐ5 và ghi nhận xem hết

Ở GĐ5, game SHALL hỗ trợ ba kết thúc theo kế hoạch (**Ending 1 Về Quê Ăn Tết**, **Ending 2 Thủ Khoa Tân Sinh Viên**, **Ending 3 Ở Lại Học Lại**), đặt `isReadyToGoHome` khi thắng để người chơi chủ động về quê qua Bến xe Miền Đông, và ghi `endingSeen` vào đúng ô khi xem hết.

#### Scenario: Hoàn tất cảnh cuối

- **WHEN** danh đề kết thúc
- **THEN** đúng lượt được đánh dấu `endingSeen`, hai ô khác không thay đổi và Kỷ niệm/quan hệ/lựa chọn giữ nguyên.

### Requirement: Chưa mở cảnh kết thúc trong GĐ1–GĐ2

Milestone GĐ1–GĐ2 MUST NOT mở màn thi boss, ba khu vực cấm, Gacha hay cảnh chọn ba trang cuối kỳ; người chơi kết thúc milestone ở vòng lặp nhiệm vụ GĐ2.

#### Scenario: Kiểm tra phạm vi kết thúc

- **WHEN** người chơi hoàn thành GĐ1–GĐ2
- **THEN** không có cảnh kết thúc nào tự kích hoạt và không có thông báo hoàn thành GĐ5.

## Thiết kế nguồn

- Ba giai đoạn sau và 3 kết thúc: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục II.2.
- Quy tắc chọn ba trang, nháp và phục hồi: [decisions.md](../../decisions.md) `D-09`, `D-11`; dữ liệu `selectedEndingMemories`, `endingConfirmed`, `endingSeen`, `isReadyToGoHome` đã có trong `SaveSlotData` nhưng chưa mở trong milestone này.
- Ba kết thúc là phạm vi GĐ5, không triển khai ở GĐ1–GĐ2.

## Phụ thuộc

[memory-journal](../memory-journal/spec.md) bảo đảm danh mục trang; [player-character](../player-character/spec.md) quyết định quê; [save-slots](../save-slots/spec.md) lưu lựa chọn/trạng thái đúng ô.
