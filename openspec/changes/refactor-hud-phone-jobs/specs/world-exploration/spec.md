## ADDED Requirements

### Requirement: App Việc làm thêm liệt kê 12 nhiệm vụ

Điện thoại SHALL có app Việc làm thêm liệt kê đủ 12 nhiệm vụ lặp lại theo ba nhóm cơ chế; mỗi dòng ghi tên, nơi làm (địa điểm và Trường/Khu trọ) và trạng thái Sẵn sàng, Hồi `mm:ss` hoặc Khóa kèm lý do (Overthinking, thiếu Thể lực). Mở một dòng SHALL hiện thưởng, hồi chiêu, cách chơi và nút Dẫn đường; app MUST NOT bắt đầu minigame hay phát thưởng.

#### Scenario: Xem trạng thái nhiệm vụ

- **GIVEN** người chơi vừa xong Học bài thư viện và đang hồi chiêu
- **WHEN** mở app Việc làm thêm
- **THEN** Học bài thư viện hiện Hồi với thời gian còn lại giảm dần, các nhiệm vụ khác hiện đúng Sẵn sàng hoặc Khóa kèm lý do, đúng với biển `!` tại địa điểm.

#### Scenario: Lọc và gợi ý theo chỉ số

- **GIVEN** Tinh thần của người chơi đang thấp
- **WHEN** mở app và chọn bộ lọc Hồi Tinh thần
- **THEN** app hiện dòng gợi ý nhiệm vụ hồi Tinh thần ở đầu danh sách và chỉ còn các nhiệm vụ có thưởng Tinh thần.

#### Scenario: Xem chi tiết không làm đổi tiến trình

- **WHEN** người chơi mở chi tiết một nhiệm vụ rồi quay lại và đóng điện thoại
- **THEN** không minigame nào bắt đầu, không chỉ số hay hồi chiêu nào thay đổi.

### Requirement: Dẫn đường màu vàng tới nơi làm nhiệm vụ

Khi người chơi chọn Dẫn đường cho một nhiệm vụ, game SHALL tô vàng dấu điểm đích trên minimap, hiện mũi tên vàng cạnh nhân vật chỉ về điểm đích khi còn cách xa và làm biển `!` của điểm đích nhấp nháy, không hiện thẻ ghi tên đích; nhiệm vụ ở scene khác SHALL tô vàng trạm VinBus 08 trước rồi tự chuyển sang điểm đích sau khi xuống xe.

#### Scenario: Dẫn đường trong cùng scene

- **WHEN** người chơi ở khuôn viên chọn Dẫn đường cho Bưng khay cơm
- **THEN** điện thoại đóng, dấu minimap của Căn-tin chuyển vàng, biển `!` của Căn-tin nhấp nháy, mũi tên vàng xoay quanh nhân vật chỉ hướng Căn-tin, không bị ô HUD nào che; các dấu và biển nhiệm vụ khác giữ như cũ.

#### Scenario: Dẫn đường sang scene khác

- **WHEN** người chơi ở khuôn viên chọn Dẫn đường cho Trà đá vỉa hè
- **THEN** trạm VinBus 08 ở cổng trường được tô vàng; sau khi đi xe tới Xóm trọ, quán trà đá được tô vàng mà người chơi không cần chọn lại.

#### Scenario: Kết thúc dẫn đường

- **WHEN** người chơi tới sát điểm đích (trong tầm tương tác), chọn Dẫn đường cho nhiệm vụ khác, bấm Dẫn đường lần nữa ở nhiệm vụ đang dẫn, hoặc về Menu chính
- **THEN** đánh dấu vàng và nhấp nháy cũ tắt (và chuyển sang điểm mới nếu chọn nhiệm vụ khác).

## MODIFIED Requirements

### Requirement: Minimap trực tiếp và bản đồ trường tĩnh

Game SHALL hiển thị minimap tròn không tiêu đề ở góc trên phải khi khám phá khuôn viên, lấy nhân vật làm tâm, đánh dấu mục tiêu dẫn nhập, nhiệm vụ lặp lại (sẵn sàng/hồi chiêu) và điểm đang dẫn đường (vàng); tên tòa kèm tầng chỉ hiện bên dưới khi người chơi ở trong tòa. Menu tạm dừng (`Esc`) SHALL có **Bản đồ trường** tĩnh ghi khu hiện tại và khu mục tiêu, đóng bản đồ trả về menu tạm dừng, và mục này SHALL ẩn khi ở nhánh quê.

#### Scenario: Vào và ra khỏi tòa nhà

- **WHEN** người chơi vào tầng 2 Tòa B rồi đi ra sân
- **THEN** trong tòa, dưới minimap hiện "Tòa B · Tầng 2"; ra sân thì chú thích ẩn.

#### Scenario: Đích nằm ngoài vòng minimap

- **WHEN** điểm đích đang dẫn đường ở xa hơn phạm vi minimap
- **THEN** chấm vàng nằm ở viền vòng tròn theo hướng đích.

#### Scenario: Minimap chỉ mục tiêu dẫn nhập

- **WHEN** người chơi đang ở bước nhận Thẻ sinh viên hoặc bước tìm lớp B204
- **THEN** minimap và biển `!` vàng chỉ tới bàn Thẻ sinh viên ở Tòa Điều Hành hoặc tới Tòa B; khi buổi học đầu tiên hoàn tất, dấu dẫn nhập tắt và minimap trở lại đánh dấu nhiệm vụ lặp lại.

#### Scenario: Xem bản đồ tại khuôn viên hoặc nội thất trường

- **WHEN** người chơi mở tạm dừng rồi chọn Bản đồ trường
- **THEN** sơ đồ hiện đúng khu hiện tại và khu mục tiêu; đóng bản đồ quay lại menu tạm dừng và gameplay vẫn dừng.

#### Scenario: Tạm dừng ở nhánh quê

- **WHEN** người chơi mở tạm dừng khi đang ở cảnh quê
- **THEN** không có mục Bản đồ trường; minimap khuôn viên không hiện đè lên cảnh quê.

#### Scenario: Minimap không che đường đi

- **WHEN** người chơi đi về phía Nam khuôn viên (cổng trường, trạm VinBus 08)
- **THEN** minimap nằm ở góc trên phải và không che phần cảnh phía trước nhân vật.

### Requirement: Điện thoại và lịch học

Game SHALL có Điện thoại mở bằng `P` hoặc nút Điện thoại, hiển thị như một smartphone: thanh trạng thái có giờ trong game, màn hình chính có giờ lớn, Ngày & Ca và biểu tượng các app Tin nhắn (tin của Mẹ `FAM-01`), Việc làm thêm và Lịch học (ghi `B204 — Tầng 2, Tòa B`); app Tin nhắn và nút Điện thoại có chấm đỏ khi có tin chưa đọc. Trong app có nút quay về màn hình chính; `Esc` hoặc `P` đóng điện thoại.

#### Scenario: Xem lịch học và tin nhắn

- **WHEN** người chơi bấm `P` để mở Điện thoại
- **THEN** xem được tin nhắn ngày đầu của Mẹ và lịch học có `B204`; đóng Điện thoại trả điều khiển về khám phá.

#### Scenario: Điều hướng trong điện thoại

- **WHEN** người chơi mở điện thoại, chọn app Lịch học, bấm quay lại rồi chọn app Tin nhắn
- **THEN** mỗi lần chọn mở đúng app, quay lại về màn hình chính có giờ và Ngày & Ca khớp đồng hồ HUD; nhân vật không di chuyển trong lúc điện thoại mở.
