# save-slots

## Purpose

Cho người chơi lưu và tiếp tục ba lượt độc lập tại bất kỳ mốc nào của GĐ1–GĐ2, bảo vệ nhân vật, quê, chỉ số, cooldown nhiệm vụ và Kỷ niệm trước việc tải nhầm, ghi đè hoặc nhận lại phần thưởng.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I, III.Bước 0 và [decisions.md](../../decisions.md) `D-10`, `D-11`. Trạng thái: yêu cầu milestone GĐ1–GĐ2 (`schemaVersion = 2`, tương thích ngược v1).

## Requirements

### Requirement: Ba ô lưu cục bộ độc lập

Game SHALL có đúng ba ô lưu cục bộ (`slot_1..3.json`, UTF-8) tại thư mục dữ liệu người dùng; mỗi ô chứa một nhân vật, một quê và tiến độ của một lượt, không phải ba thời điểm lưu cùng lượt.

#### Scenario: Hai lượt khác quê

- **GIVEN** ô 1 là Bình Định, ô 2 là Quảng Ngãi, ô 3 trống
- **WHEN** tiến triển và lưu ô 1 rồi tải ô 2
- **THEN** ô 2 giữ đúng nhân vật/quê/tiến độ riêng và ô 3 vẫn trống.

### Requirement: Tự lưu vào đúng ô đang chơi

Game SHALL tự lưu tiến độ vào ô đang chơi tại các mốc tin cậy (sau xác nhận tạo nhân vật, hoàn tất hội thoại/nhận trang, thắng nhiệm vụ/đặt cooldown, hoàn tất mốc dẫn nhập, ngủ trọ, chuyển cảnh/đóng qua menu), MUST NOT dùng ô khác làm bản tự lưu của lượt hiện tại.

#### Scenario: Tự lưu một lượt

- **GIVEN** người chơi đang ở ô 2
- **WHEN** một mốc tự lưu thành công
- **THEN** chỉ dữ liệu ô 2 được cập nhật; ô 1 và ô 3 không đổi.

### Requirement: Giữ trạng thái cần để tiếp tục

Game SHALL giữ đúng nhân vật/quê, vị trí/khu an toàn, `currentChapter`/`currentAreaId` tương thích, bốn chỉ số (`coins`, `stamina`, `maxStamina`, `sanity`, `maxSanity`, `knowledge`, `friendlyPoints`), chu kỳ ngày (`dayIndex`, `dayElapsedSeconds`), `hasStudentCard`, `fastTravelDormUnlocked`, `questCooldowns`, cờ dẫn nhập `storyFlags`, trạng thái nhiệm vụ/`wonMinigames`/`carryingItem`, trang Kỷ niệm, quan hệ/sự kiện quan hệ và trạng thái kết thúc của từng lượt.

#### Scenario: Tải trạng thái đã lưu

- **GIVEN** một lượt đã được lưu thành công
- **WHEN** tải lại lượt đó
- **THEN** các trường chỉ số, chu kỳ ngày, thẻ sinh viên, cờ dẫn nhập, cooldown, trang và quan hệ khôi phục nhất quán; không cộng lặp thưởng hay đặt lại cooldown.

#### Scenario: Tương thích ô lưu v1

- **WHEN** game đọc một tệp lưu `schemaVersion = 1` hợp lệ
- **THEN** dữ liệu được nâng cấp với giá trị mặc định cho các trường mới và vẫn tải được, không làm hỏng ô khác.

### Requirement: Xác nhận trước khi thay lượt cũ

Game SHALL yêu cầu xác nhận rõ ô, tên nhân vật và quê trước khi thay lượt có dữ liệu; hành động hủy dữ liệu MUST NOT được chọn mặc định.

#### Scenario: Hủy ghi đè

- **WHEN** người chơi chọn Chơi mới trên ô có dữ liệu rồi hủy xác nhận
- **THEN** dữ liệu cũ và hai ô còn lại giữ nguyên.

#### Scenario: Chưa hoàn tất tạo nhân vật

- **WHEN** người chơi đã đi qua xác nhận thay thế nhưng hủy màn tạo nhân vật trước khi hoàn tất
- **THEN** lượt cũ vẫn giữ; chỉ thay sau khi bắt đầu lượt mới được xác nhận đầy đủ.

### Requirement: Không tải ô trống như lượt có sẵn

Game SHALL phân biệt ô trống, ô hợp lệ và ô lỗi; MUST NOT cho Tiếp tục tải một lượt không tồn tại.

#### Scenario: Máy chưa có lượt chơi

- **WHEN** mở game với cả ba ô trống
- **THEN** có thể tạo lượt mới nhưng không tải một lượt giả qua Tiếp tục.

### Requirement: Lỗi một ô không phá ô khác

Game SHALL thông báo đúng ô bị lỗi/không tương thích và MUST NOT tự xóa, ghi đè hoặc biến dữ liệu lỗi thành ô trống; ô hợp lệ khác vẫn sử dụng được.

#### Scenario: Một ô không đọc được

- **GIVEN** ô 1 có dữ liệu lỗi, ô 2 hợp lệ
- **WHEN** người chơi thử tải ô 1 rồi chọn ô 2
- **THEN** lỗi chỉ được báo ở ô 1, ô 2 vẫn tải được và dữ liệu cũ không tự bị thay.

### Requirement: Không báo lưu thành công giả

Game SHALL ghi an toàn kiểu atomic (`.tmp` rồi thay thế) và chỉ thông báo thành công khi ghi nhất quán; lỗi ghi phải báo tiến độ mới chưa được lưu, bảo vệ dữ liệu hợp lệ trước đó và cho thử lại.

#### Scenario: Không ghi được dữ liệu

- **WHEN** một lần tự lưu hoặc lưu khi thoát thất bại
- **THEN** không hiện đã lưu, không hỏng ô khác và người chơi được biết tiến độ mới chưa được xác nhận.

### Requirement: Không nhân đôi phần thưởng sau tải

Game SHALL khôi phục cờ hoàn thành/đã nhận cùng phần thưởng đã ghi để tải lại không nhận thêm Kỷ niệm, quan hệ hay chỉ số từ sự kiện đã hoàn thành.

#### Scenario: Tải lại sau khi nhận thưởng

- **GIVEN** một nhiệm vụ/hội thoại và phần thưởng đã lưu thành công
- **WHEN** tải lại rồi tương tác lại NPC/vật của sự kiện đó
- **THEN** trạng thái hoàn thành giữ nguyên, không nhận trang, Xu, chỉ số hay thay đổi quan hệ lần hai.

### Requirement: Tiếp tục đúng cảnh theo ô lưu

Game SHALL đưa nút **Tiếp tục** tới đúng cảnh theo dữ liệu ô lưu: cảnh quê/Xóm trọ/trường tương ứng; ô đang ở khuôn viên (`Scene_Campus`, kể cả có `AREA-*` hoặc chưa có Thẻ sinh viên) SHALL mở lại `Scene_Campus`, không đưa về nhầm cảnh cũ hay cảnh Chương 2 đã tháo bỏ. Ô đã ghi nhận kết thúc (`endingSeen`) SHALL giữ nguyên Kỷ niệm/quan hệ/lựa chọn.

#### Scenario: Tiếp tục ô đang ở khuôn viên

- **WHEN** người chơi đang ở `Scene_Campus` rồi lưu và bấm Tiếp tục ở màn hình chính
- **THEN** game mở lại `Scene_Campus` với đúng khu vực và trạng thái dẫn nhập đã lưu.

#### Scenario: Ô đã xem kết thúc

- **WHEN** người chơi bấm Tiếp tục trên ô đã có `endingSeen`
- **THEN** game giữ nguyên Kỷ niệm, quan hệ và lựa chọn đã lưu, không reset lượt.

## Thiết kế nguồn

- Cấu trúc trường lưu thực tế: `src/Assets/Game/Contracts/SaveSlotData.cs` (`schemaVersion = 2`, hỗ trợ tối thiểu v1).
- Định dạng, đường dẫn và mốc tự lưu: [decisions.md](../../decisions.md) `D-10`; cài đặt âm lượng 3 kênh dùng chung tại `settings.json`.
- Không còn chuyển cảnh sang `Chapter2_Integration` hay cổng chương cũ.

## Phụ thuộc

[player-character](../player-character/spec.md), [story-progression](../story-progression/spec.md), [minigames](../minigames/spec.md), [memory-journal](../memory-journal/spec.md), [homecoming-ending](../homecoming-ending/spec.md) cùng dùng dữ liệu lượt. Các scenario cần chạy cho cả hai quê, lỗi ghi/đọc và dữ liệu giữa ba ô khi có build.
