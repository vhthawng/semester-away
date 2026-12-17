# story-progression

## Purpose

Tổ chức milestone hiện hành gồm **Giai đoạn 1 (Nhập học & Làm quen)** và **Giai đoạn 2 (Vòng lặp Sinh tồn & Cày cuốc)** cho game 2D top-down tại KHTN Cơ sở 2 Đông Hòa và Xóm trọ Làng Đại học, đồng thời giữ khung phạm vi cho ba giai đoạn sau (GĐ3–GĐ5).

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) và [new-proposal.md](../../../new-proposal.md). Trạng thái: yêu cầu milestone GĐ1–GĐ2; GĐ3–GĐ5 nằm ngoài phạm vi triển khai hiện tại.

## Requirements

### Requirement: Luồng dẫn nhập Giai đoạn 1

Game SHALL dẫn người chơi qua chuỗi nhập học: Bến xe Miền Đông/Xóm trọ → trạm xe buýt tuyến 08 → Cổng KHTN Cơ sở 2 nhận Thẻ sinh viên nhựa → nhiệm vụ đầu tiên **"Tìm phòng học & Buổi học đầu tiên"** tại Tòa B / lớp `B204`. Trong buổi học đầu tiên, game SHALL hướng dẫn người chơi đọc bốn chỉ số HUD (Xu, Thể lực, Tinh thần, Kiến thức). Không còn cổng chuyển chương hay mục tiêu mở Chương 2/3 cũ.

#### Scenario: Đi trọn ngày đầu từ bến xe tới lớp B204

- **WHEN** người chơi tạo nhân vật mới và đi qua bến xe, trạm buýt 08, Xóm trọ, nhận Thẻ sinh viên tại Tòa Điều Hành rồi tới lớp `B204`
- **THEN** chuỗi nhập học hoàn tất liền mạch; hoàn thành buổi học đầu tiên ghi `MG-03`, `Q-01`, `MEM-01` và `STORY_FIRST_LESSON`, sau đó mục tiêu HUD chuyển sang lời nhắc nhận các nhiệm vụ lặp lại quanh trường.

#### Scenario: Không còn nội dung Chương 2 cũ

- **WHEN** người chơi hoàn thành `Q-01`, `Q-02` hoặc nhận nhiệm vụ lặp lại đầu tiên
- **THEN** không có cảnh, hội thoại, mục tiêu, tin nhắn Mẹ hay cổng chuyển chương nào dẫn sang Chương 2 Hòa nhập, `AREA-06`, `Q-06`, `MG-04` hoặc Chương 3.

### Requirement: Đúng hai quê và ba ô lưu

Game SHALL giữ hai nhánh quê Bình Định và Quảng Ngãi trong cùng một bản build; mỗi ô lưu trong ba ô lưu độc lập đi theo đúng quê đã chọn ở màn Tạo nhân vật.

#### Scenario: Hai ô lưu khác quê

- **WHEN** ô 1 chọn Bình Định và ô 2 chọn Quảng Ngãi
- **THEN** tiến trình, thẻ sinh viên, chỉ số, nhiệm vụ và Kỷ niệm của hai ô được lưu và khôi phục độc lập, không trộn nội dung quê.

### Requirement: Vòng lặp nhiệm vụ lặp lại Giai đoạn 2

Sau khi hoàn tất buổi học đầu tiên, game SHALL mở vòng lặp **12 nhiệm vụ lặp lại** (`RQ-01`..`RQ-12`) rải khắp khuôn viên KHTN Cơ sở 2 và Xóm trọ để kiếm Xu và các phần thưởng chỉ số. Mỗi nhiệm vụ SHALL có thời gian hồi chiêu được lưu theo ô lưu và không phát thưởng lặp khi chưa hết hồi chiêu hoặc khi tải lại.

#### Scenario: Nhận và hoàn thành một nhiệm vụ lặp lại

- **WHEN** người chơi tương tác điểm nhận nhiệm vụ lặp lại đang sẵn sàng, không bị khóa bởi Overthinking và có đủ Thể lực cho chi phí của nhiệm vụ
- **THEN** minigame tương ứng mở ra; thắng lượt ghi thưởng Xu/chỉ số vào đúng ô lưu, bắt đầu cooldown và trả điều khiển về khám phá.

#### Scenario: Chưa hết hồi chiêu hoặc thiếu điều kiện

- **WHEN** người chơi tới điểm nhận nhiệm vụ đang hồi chiêu, đang ở trạng thái Overthinking hoặc thiếu Thể lực
- **THEN** nhiệm vụ không mở; game hiển thị trạng thái còn lại (thời gian hồi chiêu, lý do khóa hoặc thiếu Thể lực) và không trừ tài nguyên.

#### Scenario: Giữ cooldown qua lưu/tải

- **WHEN** người chơi thắng một nhiệm vụ lặp lại rồi thoát và tải lại ô lưu
- **THEN** thời gian hồi chiêu còn lại được khôi phục, không reset về sẵn sàng và không phát thưởng lần hai cho cùng một lượt.

### Requirement: Bốn chỉ số lõi và trạng thái bất lợi

Game SHALL quản lý bốn chỉ số lõi gồm **Xu** (tiền tệ), **Thể lực** (tối đa 100, có thể tăng tối đa vĩnh viễn), **Tinh thần** (tối đa 100) và **Kiến thức** (mốc qua môn 300) và phản ánh ngay trên HUD. Khi Thể lực về 0, nhân vật rơi vào **Kiệt sức** (giảm 60% tốc độ, khóa chạy nhanh); khi Tinh thần về 0, nhân vật rơi vào **Overthinking** (giảm 50% tốc độ, khóa học tập và nhận nhiệm vụ) cho tới khi hồi phục.

#### Scenario: Kiệt sức và hồi phục

- **WHEN** Thể lực giảm về 0 do chạy nhanh hoặc chi phí nhiệm vụ
- **THEN** nhân vật đi chậm hơn và không chạy nhanh được; ăn tại Căn-tin hoặc ngủ tại phòng trọ hồi Thể lực và thoát trạng thái Kiệt sức.

#### Scenario: Overthinking và hồi phục

- **WHEN** Tinh thần giảm về 0 do học ca đêm hoặc hoạt động tiêu hao
- **THEN** nhân vật bị khóa học tập và nhận nhiệm vụ lặp lại; uống trà đá vỉa hè hoặc nghỉ ngơi hồi Tinh thần và mở khóa lại.

#### Scenario: Tăng Thể lực tối đa vĩnh viễn

- **WHEN** người chơi hoàn thành `RQ-02` lần đầu
- **THEN** Thể lực tối đa tăng thêm 5 và mức tăng được giữ qua lưu/tải.

### Requirement: Chu kỳ ngày 12 phút và ba ca

Game SHALL chia mỗi ngày game dài 12 phút thực thành ba ca **Ca Sáng** (0–4 phút), **Ca Chiều** (4–8 phút) và **Ca Đêm** (8–12 phút), cập nhật HUD/ánh sáng theo ca và hỗ trợ ngủ tại phòng trọ để sang ngày mới kèm tự lưu.

#### Scenario: Chuyển ca trong ngày

- **WHEN** thời gian chơi trong ngày đi qua mốc 4 phút hoặc 8 phút
- **THEN** HUD và ánh sáng chuyển sang Ca Chiều hoặc Ca Đêm tương ứng; hành vi ca không phụ thuộc giờ hệ thống.

#### Scenario: Ngủ tại phòng trọ

- **WHEN** người chơi tương tác giường ngủ tại phòng trọ
- **THEN** Thể lực được hồi, tiến sang ngày mới tại Ca Sáng, trạng thái được lưu vào ô đang chơi và không phát thưởng trùng.

### Requirement: Không có ngõ cụt vĩnh viễn

Game SHALL giữ đường chính và vòng lặp GĐ1–GĐ2 có thể tiếp tục sau mọi lựa chọn thoại hợp lệ và lượt thua minigame; không có chiến đấu, game over hoặc điều kiện tiền/quan hệ chặn tiến trình.

#### Scenario: Thua hoặc rời nhiệm vụ lặp lại

- **WHEN** người chơi thua nhiệm vụ lặp lại hoặc rời minigame giữa chừng
- **THEN** không mất Kỷ niệm, chỉ số đã có hay tiến trình dẫn nhập; người chơi có thể thử lại theo luật hồi chiêu.

### Requirement: Mục tiêu và chỉ dẫn giúp tìm bước tiếp

Game SHALL cung cấp mục tiêu HUD, minimap và biển/lời NPC đủ để người chưa biết sơ đồ trường tìm được địa điểm hoặc nhiệm vụ cần làm, kể cả trong lúc dẫn nhập và vòng lặp 12 nhiệm vụ.

#### Scenario: Tìm bước tiếp theo

- **WHEN** người chơi chưa hoàn tất buổi học đầu tiên hoặc đang tìm nhiệm vụ lặp lại
- **THEN** mục tiêu HUD và minimap chỉ tới Tòa B/B204 hoặc tới các điểm nhiệm vụ đang sẵn sàng/dấu `!` vàng trên bản đồ.

### Requirement: Phạm vi GĐ3–GĐ5 để giai đoạn sau

Các hệ thống **Gacha & trang bị (GĐ3)**, **ba khu vực cấm (GĐ4)** và **ba màn thi boss + ba kết thúc (GĐ5)** MUST NOT được tính là hoàn thành trong milestone GĐ1–GĐ2; dữ liệu `isReadyToGoHome`, trang bị và khu cấm chỉ được chuẩn bị khung khi có triển khai riêng.

#### Scenario: Kiểm tra phạm vi milestone

- **WHEN** rà soát bản build GĐ1–GĐ2
- **THEN** người chơi trải nghiệm trọn GĐ1 và vòng lặp GĐ2; không có màn hình Gacha, khu vực cấm hay màn thi boss nào được quảng cáo là đã hoàn tất.

## Thiết kế nguồn

- Luồng 5 giai đoạn, bảng nhiệm vụ GĐ2, thông số 4 chỉ số và tiêu chí nghiệm thu: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục II–IV.
- Chi tiết Bến xe/Xóm trọ/Trường và hai quê: [new-proposal.md](../../../new-proposal.md) mục 1–5.
- Mã ổn định: `Q-01`, `Q-02`, `MG-03`, `MEM-01..09`, `RQ-01..12`, `NPC-01`, `NPC-02`, `FAM-01`, `AREA-01..05`.

## Phụ thuộc

[world-exploration](../world-exploration/spec.md) quản lý địa điểm và bản đồ; [minigames](../minigames/spec.md) quản lý `MG-03` và 12 nhiệm vụ lặp lại; [save-slots](../save-slots/spec.md) quản lý lưu/tải chỉ số, cooldown và cờ dẫn nhập; [memory-journal](../memory-journal/spec.md) quản lý trang Kỷ niệm; [homecoming-ending](../homecoming-ending/spec.md) quản lý phạm vi kết thúc GĐ5.
