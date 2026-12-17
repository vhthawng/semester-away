## ADDED Requirements

### Requirement: Chuẩn bị xong mới đi trường lượt đầu

Ở lượt đầu, game SHALL chỉ cho đi VinBus sang trường khi người chơi đã nhận chìa khóa phòng và cất thùng đồ ăn quê; nếu thiếu, trạm MUST nêu việc còn thiếu.

#### Scenario: Chưa cất thùng

- **WHEN** người chơi mới mở trạm VinBus khi thùng đồ ăn chưa vào tủ lạnh
- **THEN** nút lên xe không dùng được và trạm ghi rõ cần cất thùng ở phòng P.204.

### Requirement: Phòng sinh hoạt công dân ở tòa F

Game SHALL có phòng sinh hoạt công dân bên trong tòa F, vào và ra qua cửa tòa, chỉ dẫn được bằng mục tiêu HUD và minimap.

#### Scenario: Tham dự sinh hoạt

- **WHEN** người chơi có Thẻ sinh viên và vào phòng ở tòa F
- **THEN** game phát lời giới thiệu học kỳ và bốn chỉ số một lần rồi chuyển mục tiêu sang buổi học `B204`.

### Requirement: Mũi tên cho bước dẫn nhập

Khi bước dẫn nhập có nơi cần tới, game SHALL tự hiện mũi tên quanh nhân vật mà không cần bật "Dẫn đường" trong điện thoại. Nếu nơi đó ở khu khác, mũi tên MUST trỏ tới cổng, cầu thang hoặc cửa kế tiếp.

#### Scenario: Tới giảng đường từ ngoài sân

- **WHEN** bước hiện tại là học môn đầu tiên và người chơi đang ở sân trường
- **THEN** mũi tên lần lượt dẫn qua cổng Tòa B, cầu thang lên Tầng 2 và cửa `B204` tới bục giảng.

### Requirement: Một bản đồ trường

Ở scene có minimap, mục "Bản đồ trường" trong menu tạm dừng SHALL mở cùng bản đồ với thao tác bấm minimap.

#### Scenario: Mở từ hai lối

- **WHEN** người chơi mở bản đồ từ menu rồi từ minimap
- **THEN** cả hai lần hiện cùng một bản đồ có ghim nhiệm vụ.

#### Scenario: Tới B204 khi chưa dự sinh hoạt

- **WHEN** người chơi ô lưu mới vào `B204` trước khi dự sinh hoạt công dân
- **THEN** buổi học đầu tiên chưa bắt đầu và game chỉ người chơi tới tòa F.
