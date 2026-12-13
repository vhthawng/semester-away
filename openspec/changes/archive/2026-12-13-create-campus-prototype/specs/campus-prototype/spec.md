## Purpose

Cho người phát triển xem bộ sprite trong một phần khuôn viên nhỏ có thể đi lại bằng Play Mode để đánh giá mỹ thuật và bố cục trước khi làm gameplay đầy đủ.

## ADDED Requirements

### Requirement: Scene nhỏ dùng bộ sprite hiện có

Prototype SHALL có scene CampusPrototype chứa cổng, bảng hiệu, hồ, hai tòa nhà, cây, bụi và ghế từ bộ sprite đã tạo, bố trí trên sân với đường đi nối các điểm.

#### Scenario: Mở scene

- **WHEN** mở scene trong Unity rồi vào Play Mode
- **THEN** thấy khuôn viên nhỏ cùng các sprite có tỉ lệ và điểm chân phù hợp; không dùng một ảnh toàn khuôn viên làm toàn bộ cảnh chơi.

### Requirement: Điều khiển nhân vật mẫu

Prototype SHALL cho nhân vật mẫu di chuyển bằng WASD hoặc mũi tên với tốc độ chéo bằng tốc độ thẳng.

#### Scenario: Di chuyển và dừng

- **WHEN** giữ phím hướng rồi thả
- **THEN** nhân vật đi theo hướng đó và dừng khi thả, không trôi hoặc quay theo vật lý.

### Requirement: Va chạm và lớp hình

Prototype SHALL chặn nhân vật ở thân cây, ghế, chân nhà, hồ và ranh giới; hình trước sau thay theo vị trí chân, tán cây không che mất nhân vật kéo dài.

#### Scenario: Đi vòng vật cản

- **WHEN** đi vào một vật cản rồi vòng sang đường trống
- **THEN** không đi xuyên vùng chặn và vẫn di chuyển tiếp được trên lối đi.

### Requirement: Camera và điều khiển xem thử

Prototype SHALL có camera theo nhân vật, F chuyển góc toàn cảnh, R về vị trí xuất phát và Esc tạm dừng, cùng hướng dẫn trên màn hình.

#### Scenario: Chuyển góc nhìn và tạm dừng

- **WHEN** dùng F, R và Esc trong Play Mode
- **THEN** góc nhìn đổi được, R đưa nhân vật về điểm đầu hợp lệ, tạm dừng không làm nhân vật tự di chuyển.

### Requirement: Mở trực tiếp trong Unity

Prototype SHALL lưu scene và cấu hình Editor trong project, có hướng dẫn đường dẫn scene và phiên bản Unity.

#### Scenario: Mở lại project

- **WHEN** mở thư mục project bằng Unity 6000.6.9f1 và mở CampusPrototype
- **THEN** có thể vào Play Mode để đi thử mà không phải dựng cảnh bằng tay.
