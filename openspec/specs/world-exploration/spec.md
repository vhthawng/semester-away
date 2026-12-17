# world-exploration

## Purpose

Tạo không gian đi lại và định hướng tại khuôn viên KHTN Cơ sở 2 Đông Hòa, Xóm trọ Làng Đại học và Bến xe Miền Đông, cho phép người chơi di chuyển 8 hướng, tương tác và xem bản đồ/minimap mà không mở sai tiến trình.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I–II.4 và [new-proposal.md](../../../new-proposal.md). Trạng thái: yêu cầu milestone GĐ1–GĐ2.

## Requirements

### Requirement: Các cảnh và khu vực GĐ1–GĐ2

Game SHALL có các cảnh `Scene_HometownStation` (bến xe/quê khởi hành), `Scene_DormStreet` (Bến xe Miền Đông, trạm buýt tuyến 08, Xóm trọ, phòng trọ cá nhân, quán trà đá vỉa hẻ) và `Scene_Campus` (khuôn viên KHTN Cơ sở 2 Đông Hòa). `Scene_Campus` SHALL gồm Cổng trường kèm bàn nhận Thẻ sinh viên và trạm buýt 08, Tòa B ba tầng với lớp `B204`, Căn-tin, Thư viện, Hồ trung tâm/Công viên và Bãi giữ xe. Không còn khu `AREA-06` Quán nước/CLB hay cổng chuyển Chương 2 cũ.

#### Scenario: Di chuyển giữa các khu vực

- **WHEN** người chơi đi qua trạm buýt tuyến 08 hoặc cổng trường/xóm trọ
- **THEN** game chuyển đúng cảnh và giữ nguyên nhân vật, quê, chỉ số, Kỷ niệm và tiến trình của ô lưu đang chơi.

#### Scenario: Nhận diện các địa điểm chính

- **WHEN** người chơi khám phá khuôn viên hoặc Xóm trọ
- **THEN** có thể nhận diện Cổng trường, trạm buýt 08, Tòa B/B204, Căn-tin, Thư viện, Hồ trung tâm/Công viên, Bãi giữ xe, Bến xe Miền Đông, phòng trọ và quán trà đá bằng bối cảnh, biển báo hoặc chỉ dẫn.

### Requirement: Di chuyển 8 hướng và chạy nhanh

Game SHALL cho người chơi di chuyển 8 hướng bằng `WASD`/phím mũi tên; giữ `Shift` để chạy nhanh và tiêu hao Thể lực theo thời gian. Khi Thể lực bằng 0, chạy nhanh bị khóa và tốc độ giảm theo trạng thái Kiệt sức.

#### Scenario: Chạy nhanh tiêu hao Thể lực

- **WHEN** người chơi giữ `Shift` để di chuyển khi còn Thể lực
- **THEN** nhân vật chạy nhanh hơn và thanh Thể lực giảm dần; thả `Shift` hoặc hết Thể lực thì trở lại tốc độ tương ứng trạng thái.

### Requirement: Tương tác tại địa điểm

Game SHALL cho người chơi tương tác bằng `E` hoặc Click với NPC, biển chỉ dẫn, điểm nhiệm vụ lặp lại, quầy ăn Căn-tin, giường ngủ, bàn nhận Thẻ sinh viên, trạm buýt và lối chuyển cảnh phục vụ câu chuyện.

#### Scenario: Tương tác đúng mục tiêu

- **WHEN** người chơi đứng gần một đối tượng tương tác hợp lệ và nhấn `E`
- **THEN** hành động tương ứng được kích hoạt một lần, không tác động xuyên sang đối tượng khác hoặc cảnh phía sau UI.

### Requirement: Minimap trực tiếp và bản đồ trường tĩnh

Game SHALL hiển thị minimap góc dưới trái trong lúc khám phá khuôn viên, thể hiện vị trí người chơi, tầng hiện tại (khi ở Tòa B), mục tiêu dẫn nhập và các dấu nhiệm vụ lặp lại kèm trạng thái sẵn sàng/hồi chiêu. Menu tạm dừng (`Esc`) SHALL có **Bản đồ trường** tĩnh ghi khu hiện tại và khu mục tiêu, đóng bản đồ trả về menu tạm dừng, và mục này SHALL ẩn khi ở nhánh quê.

#### Scenario: Minimap chỉ mục tiêu dẫn nhập

- **WHEN** người chơi đang ở bước nhận Thẻ sinh viên hoặc bước tìm lớp B204
- **THEN** minimap và biển `!` vàng chỉ tới bàn Thẻ sinh viên ở Tòa Điều Hành hoặc tới Tòa B; khi buổi học đầu tiên hoàn tất, dấu dẫn nhập tắt và minimap trở lại đánh dấu nhiệm vụ lặp lại.

#### Scenario: Xem bản đồ tại khuôn viên hoặc nội thất trường

- **WHEN** người chơi mở tạm dừng rồi chọn Bản đồ trường
- **THEN** sơ đồ hiện đúng khu hiện tại và khu mục tiêu; đóng bản đồ quay lại menu tạm dừng và gameplay vẫn dừng.

#### Scenario: Tạm dừng ở nhánh quê

- **WHEN** người chơi mở tạm dừng khi đang ở cảnh quê
- **THEN** không có mục Bản đồ trường; minimap khuôn viên không hiện đè lên cảnh quê.

### Requirement: Tòa B ba tầng và lớp B204

Game SHALL dựng Tòa B gồm ba tầng hành lang (`B101–B104`, `B201–B204`, `B301–B304`) nối bằng cầu thang lên/xuống, có ban công nhìn ra khuôn viên; lớp `B204` ở Tầng 2 là nơi diễn ra buổi học đầu tiên với Giảng viên (`NPC-LECTURER`), Vy (`NPC-01`) và vết phấn `"Chào lớp mới!"` sau khi hoàn thành `Q-01`.

#### Scenario: Tìm đúng lớp B204

- **WHEN** người chơi vào Tòa B và đi cầu thang lên Tầng 2 tới cửa `B204`
- **THEN** chọn đúng phòng mở buổi học đầu tiên; chọn sai phòng hoặc sai tầng hiện phản hồi hướng dẫn và cho thử lại ngay tại hành lang.

### Requirement: Điện thoại và lịch học

Game SHALL có Điện thoại mở bằng `P` gồm tab Tin nhắn của Mẹ (`FAM-01`) và tab Lịch học KHTN (ghi `B204 — Tầng 2, Tòa B`), kèm chấm đỏ khi có tin chưa đọc.

#### Scenario: Xem lịch học và tin nhắn

- **WHEN** người chơi bấm `P` để mở Điện thoại
- **THEN** xem được tin nhắn ngày đầu của Mẹ và lịch học có `B204`; đóng Điện thoại trả điều khiển về khám phá.

## Thiết kế nguồn

- Cảnh, khu vực và nhiệm vụ theo từng địa điểm: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục II.4, III.A3, III.B2.
- Quy tắc camera, ưu tiên tương tác, tốc độ và va chạm: [decisions.md](../../decisions.md) `D-15`.
- Mã khu vực ổn định `AREA-01..05` (cổng, sân/hành lang, giảng đường, thư viện, căng tin) vẫn dùng cho lưu/tải và nhãn bản đồ; các khu mới GĐ2 dùng tên và điểm tương tác, không tự thêm mã ngoài kế hoạch.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quyết định tiến trình; [presentation-interface](../presentation-interface/spec.md) quản lý ngữ cảnh đầu vào; [save-slots](../save-slots/spec.md) lưu vị trí/khu an toàn; [dialogue-relationships](../dialogue-relationships/spec.md) quản lý NPC tại địa điểm.
