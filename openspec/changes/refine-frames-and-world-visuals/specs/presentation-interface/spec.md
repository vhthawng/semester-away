## ADDED Requirements

### Requirement: Khung tương tác gọn và không tràn chữ

Nhãn tương tác và hộp chọn hành động SHALL dùng chung kiểu khung gỗ mảnh, co giãn theo nội dung, và MUST NOT để chữ nằm ngoài khung.

#### Scenario: Tới trạm xe buýt

- **WHEN** người chơi đứng cạnh trạm VinBus ở độ phân giải 1280×720
- **THEN** nhãn chỉ gồm phím E và tên ngắn, nằm trọn trong khung.

### Requirement: Cảnh vật có chuyển động nhẹ

Cây ngoài trời SHALL lay tán nhẹ với gốc đứng yên và có lá hoặc cánh hoa rơi, không chặn đường đi.

#### Scenario: Đứng dưới cây phượng

- **WHEN** người chơi đứng gần cây phượng
- **THEN** tán lay nhẹ, cánh đỏ rơi và người chơi vẫn đi qua được như trước.

### Requirement: Mặt nền phân ranh rõ và liền mạch

Khuôn viên SHALL chỉ có bó vỉa ở ranh giữa mặt lát và cỏ, và MUST NOT đổi va chạm hay đường đi hiện có.

#### Scenario: Đi qua chỗ hai lối giao nhau

- **WHEN** người chơi đi tới nơi hai mặt lát gặp nhau
- **THEN** không có viền cắt ngang lối đi và hoa văn gạch liền nhau.
