# memory-journal

## Purpose

Ghi lại trải nghiệm học kỳ bằng chín trang `MEM-01..09` có hình và cảm xúc, cho người chơi xem lại trong Sổ Kỷ niệm và chuẩn bị chất liệu kể cho gia đình ở giai đoạn sau.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I–II và [new-proposal.md](../../../new-proposal.md). Trạng thái: yêu cầu milestone GĐ1–GĐ2; nguồn của một số trang thuộc GĐ3–GĐ5 chưa gán.

## Requirements

### Requirement: Chín trang theo bốn nhóm

Game SHALL có chín trang Kỷ niệm `MEM-01`..`MEM-09`, mỗi trang có minh họa và đoạn cảm xúc, thuộc bốn nhóm Học tập, Bạn bè, Ăn uống hoặc Khám phá. Trang chưa có nguồn trong GĐ1–GĐ2 SHALL hiển thị trạng thái khóa trung tính (gợi ý "Sẽ mở khóa ở giai đoạn sau.") thay vì nội dung Chương 2/3 cũ.

#### Scenario: Xem trang đã nhận

- **WHEN** người chơi chọn một trang đã mở trong sổ
- **THEN** thấy hình, nội dung cảm xúc và nhóm của trang tương ứng; bộ đầy đủ có đúng chín ID trang.

#### Scenario: Xem trang chưa mở khóa

- **WHEN** người chơi xem `MEM-03` hoặc `MEM-05`..`MEM-09` khi chưa có nguồn trong GĐ1–GĐ2
- **THEN** trang hiển thị trạng thái khóa và gợi ý mở khóa ở giai đoạn sau, không nhắc Chương 2/3 hay CLB.

### Requirement: Mở sổ bằng Tab

Game SHALL cho mở/đóng Sổ Kỷ niệm bằng `Tab` khi đang ở ngữ cảnh khám phá; `Tab` MUST NOT đồng thời kích hoạt minigame hay UI khác.

#### Scenario: Mở sổ từ cảnh khám phá

- **WHEN** người chơi nhấn `Tab` khi đang khám phá ngoài hoạt động/UI khác
- **THEN** sổ Kỷ niệm mở; thao tác khác không bị kích hoạt; đóng sổ trả về khám phá.

### Requirement: Nguồn nhận trang trong GĐ1–GĐ2

Trong milestone GĐ1–GĐ2, game SHALL có các nguồn nhận trang đã gán: `MEM-01` khi hoàn thành buổi học đầu tiên ở `B204` (`Q-01`/`MG-03`), `MEM-02` khi hoàn tất hội thoại làm quen với Vy (`Q-02`), `MEM-04` khi hoàn tất cuộc trò chuyện làm quen với Anh Tuấn. `MEM-03` và `MEM-05`..`MEM-09` MUST NOT được trao từ nguồn CLB, Chương 2 cũ hay bất kỳ nguồn bịa đặt nào ngoài kế hoạch.

#### Scenario: Hoàn thành buổi học đầu tiên

- **WHEN** người chơi hoàn tất hội thoại lớp học ở `B204`
- **THEN** `MEM-01` được mở một lần và hiện thông báo nhận trang.

#### Scenario: Làm quen hai NPC

- **WHEN** người chơi hoàn tất hội thoại làm quen với Vy hoặc Anh Tuấn
- **THEN** `MEM-02` hoặc `MEM-04` được mở đúng một lần theo hiệu ứng của cuộc trò chuyện tương ứng.

### Requirement: Nhận một trang đúng một lần

Game SHALL lưu trang theo ID duy nhất trong ô lưu, giữ trang qua các cảnh và không tạo bản sao khi lặp sự kiện nhận hoặc tải lại.

#### Scenario: Lặp nguồn nhận trang

- **GIVEN** một ID trang đã được nhận và lưu thành công
- **WHEN** người chơi tương tác lại nguồn nhận hoặc tải lượt
- **THEN** vẫn chỉ có một trang cùng ID và không phát thưởng lần hai.

### Requirement: Sổ phản ánh đúng lượt

Game SHALL hiển thị các trang đã mở và quan hệ thuộc ô đang chơi, không trộn trang của các lượt khác nhau.

#### Scenario: Đổi ô lưu

- **GIVEN** hai ô có tập Kỷ niệm khác nhau
- **WHEN** người chơi tải từng ô và mở sổ
- **THEN** mỗi ô chỉ hiện trạng thái trang và quan hệ của chính lượt đó.

### Requirement: Giữ khung chọn ba trang cho giai đoạn sau

Sổ SHALL giữ đủ khung trang để giai đoạn chọn ba Kỷ niệm kể cho gia đình (thuộc GĐ5) hoạt động khi được triển khai; milestone GĐ1–GĐ2 MUST NOT mở cảnh chọn kể hay tuyên bố đã hoàn thành kết thúc.

#### Scenario: Chưa tới giai đoạn kết thúc

- **WHEN** người chơi hoàn thành GĐ1–GĐ2
- **THEN** vẫn có thể xem các trang đã mở trong sổ nhưng chưa vào cảnh chọn ba trang cuối kỳ.

## Thiết kế nguồn

- Danh mục 9 trang thực tế: `src/Assets/Game/Journal/MemoryCatalog.asset`.
- `MEM-03` và `MEM-05`..`MEM-09` giữ ID ổn định nhưng nguồn nhận chưa gán trong GĐ1–GĐ2; nội dung trung tính không nhắc nội dung đã tháo bỏ.
- `DIA-02`/`DIA-03` giữ mã ổn định cho giai đoạn sau; không có `DIA-01` (Chương 2 cũ đã tháo bỏ).

## Phụ thuộc

[story-progression](../story-progression/spec.md) quản lý tiến trình; [dialogue-relationships](../dialogue-relationships/spec.md) quản lý hội thoại trao `MEM-02`/`MEM-04`; [save-slots](../save-slots/spec.md) sở hữu dữ liệu trang; [homecoming-ending](../homecoming-ending/spec.md) sở hữu cảnh chọn ba trang GĐ5.
