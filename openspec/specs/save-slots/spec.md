# save-slots

## Purpose

Cho người chơi lưu và tiếp tục ba lượt độc lập, bảo vệ nhân vật, quê và tiến độ trước việc tải nhầm, ghi đè hoặc nhận lại phần thưởng.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 4.12, 9.2/9.6, 11.1, 12.3/12.5, 14.1 (F-SAVE). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Ba ô lưu cục bộ độc lập

Game SHALL có đúng ba ô lưu cục bộ; mỗi ô chứa một nhân vật, một quê và tiến độ của một lượt, không phải ba thời điểm lưu cùng lượt.

#### Scenario: Hai lượt khác quê

- **GIVEN** ô 1 là Bình Định, ô 2 là Quảng Ngãi, ô 3 trống
- **WHEN** tiến triển và lưu ô 1 rồi tải ô 2
- **THEN** ô 2 giữ đúng nhân vật/quê/tiến độ riêng và ô 3 vẫn trống.

### Requirement: Tự lưu vào đúng ô đang chơi

Game SHALL tự lưu tiến độ vào ô đang chơi, không dùng ô khác làm bản tự lưu của lượt hiện tại.

#### Scenario: Tự lưu một lượt

- **GIVEN** người chơi đang ở ô 2 và đến thời điểm tự lưu đã được chốt theo D-10
- **WHEN** tự lưu thành công
- **THEN** chỉ dữ liệu ô 2 được cập nhật; ô 1 và ô 3 không đổi.

### Requirement: Giữ trạng thái cần để tiếp tục

Game SHALL giữ đúng nhân vật/quê, chương, quest, cờ thắng minigame, sách/ly đang mang, trang, quan hệ, lựa chọn thoại quan trọng và trạng thái kể/kết của từng lượt.

#### Scenario: Tải trạng thái đã lưu

- **GIVEN** một lượt đã được lưu thành công
- **WHEN** tải lại lượt đó
- **THEN** các trạng thái khôi phục nhất quán; thắng MG-02/MG-04 không bị đổi thành đã giao vật hoặc phát thưởng quest sớm.

### Requirement: Xác nhận trước khi thay lượt cũ

Game SHALL yêu cầu xác nhận rõ ô, tên nhân vật và quê trước khi thay lượt có dữ liệu; hành động hủy dữ liệu không được chọn mặc định.

#### Scenario: Hủy ghi đè

- **WHEN** người chơi chọn Chơi mới trên ô có dữ liệu rồi hủy xác nhận
- **THEN** dữ liệu cũ và hai ô còn lại giữ nguyên.

#### Scenario: Chưa hoàn tất tạo nhân vật

- **WHEN** người chơi đã đi qua xác nhận thay thế nhưng hủy màn tạo nhân vật trước khi hoàn tất
- **THEN** lượt cũ vẫn giữ; chỉ thay sau khi bắt đầu lượt mới được xác nhận đầy đủ.

### Requirement: Không tải ô trống như lượt có sẵn

Game SHALL phân biệt ô trống, ô hợp lệ và ô lỗi; không cho Tiếp tục tải một lượt không tồn tại.

#### Scenario: Máy chưa có lượt chơi

- **WHEN** mở game với cả ba ô trống
- **THEN** có thể tạo lượt mới nhưng không tải một lượt giả qua Tiếp tục.

### Requirement: Lỗi một ô không phá ô khác

Game SHALL thông báo đúng ô bị lỗi/không tương thích và không tự xóa, ghi đè hoặc biến dữ liệu lỗi thành ô trống; ô hợp lệ khác vẫn sử dụng được.

#### Scenario: Một ô không đọc được

- **GIVEN** ô 1 có dữ liệu lỗi, ô 2 hợp lệ
- **WHEN** người chơi thử tải ô 1 rồi chọn ô 2
- **THEN** lỗi chỉ được báo ở ô 1, ô 2 vẫn tải được và dữ liệu cũ không tự bị thay.

### Requirement: Không báo lưu thành công giả

Game SHALL chỉ thông báo thành công khi lưu nhất quán; lỗi ghi phải báo tiến độ mới chưa được lưu, bảo vệ dữ liệu hợp lệ trước đó và cho thử lại.

#### Scenario: Không ghi được dữ liệu

- **WHEN** một lần tự lưu hoặc lưu khi thoát thất bại
- **THEN** không hiện đã lưu, không hỏng ô khác và người chơi được biết tiến độ mới chưa được xác nhận.

### Requirement: Không nhân đôi phần thưởng sau tải

Game SHALL khôi phục cờ hoàn thành cùng phần thưởng đã ghi để tải lại không nhận thêm Kỷ niệm/quan hệ từ sự kiện đã hoàn thành.

#### Scenario: Tải lại quest đã khép

- **GIVEN** quest và phần thưởng của nó đã lưu thành công
- **WHEN** tải lại rồi tương tác NPC/vật của quest đó
- **THEN** quest giữ hoàn thành, không nhận trang hoặc thay đổi quan hệ lần hai.

### Requirement: Giữ trạng thái xác nhận cảnh kể

Game SHALL lưu ba ID/thứ tự kể, Q-05_DONE và ENDING_SEEN đúng ô, khôi phục theo luật trước/sau xác nhận ở homecoming-ending.

#### Scenario: Lưu giữa kể chuyện và danh đề

- **WHEN** lượt đã xác nhận ba trang được tải lại trước danh đề
- **THEN** dùng lựa chọn đã lưu để phát lại gia đình đúng quê, chưa tự ghi ENDING_SEEN và không tác động ô khác.

## Thiết kế đề xuất từ nguồn

[D-10](../../decisions.md#d-10--lưutải-và-vòng-đời-phiên) giữ các chi tiết còn cần xác nhận; bảng 11.1 được trình bày là đề xuất, không tự phê duyệt toàn bộ bằng việc viết spec.

| Mốc đề xuất | Ghi/khôi phục dự kiến |
| --- | --- |
| Xác nhận nhân vật | Tên, ngoại hình, quê, bắt đầu chương 1 vào ô chọn |
| Thắng MG-01/MG-03 | Cờ thắng, quest và MEM-04/MEM-01 cùng sự kiện |
| Thắng MG-02/MG-04 | Cờ thắng và sách/ly đang mang; tải về điểm an toàn, không bắt chơi lại |
| Giao sách/ly, khép thoại | Ghi quest, MEM và quan hệ cùng nhau; Q-03/Q-07 khép cùng lúc |
| Nhận trang/thoại đổi tiến độ/chuyển chương-vùng | Ghi trạng thái nhất quán và điểm tiếp tục hợp lệ |
| Thoát qua menu | Lưu trạng thái ổn định; nếu lỗi hỏi người chơi trước khi rời dù chưa lưu |
| Rời minigame chưa thắng | Lượt bắt đầu lại, không giữ phiếu/bước dở, giữ tiến độ trước hoạt động |
| Đóng đột ngột | Về lần tự lưu thành công gần nhất, không giữ lượt dở |

- Cần chốt định dạng/đường dẫn file, version dữ liệu, điểm tiếp tục từng scene, cách ghi an toàn và xử lý không tương thích; không tự quyết JSON/PlayerPrefs/ScriptableObject.
- Bản dự phòng mỗi ô là đề xuất, chưa được cam kết. Không coi giữ dữ liệu hợp lệ đồng nghĩa đã chọn một thuật toán backup.
- Metadata tên/quê/chương/thời điểm, xác nhận tải, tự chọn ô gần nhất và lưu cài đặt chung cho ứng dụng là đề xuất.
- Cờ DIA_DONE phụ thuộc D-09; các cờ thoại/quest và điểm quan hệ cụ thể phụ thuộc D-05/D-06.
- Tiếp tục với ô đã ENDING_SEEN còn mở [D-11](../../decisions.md#d-11--tiếp-tục-sau-kết-thúc); không tự chọn post-game.

## Phụ thuộc

[player-character](../player-character/spec.md), [story-progression](../story-progression/spec.md), [minigames](../minigames/spec.md), [memory-journal](../memory-journal/spec.md), [homecoming-ending](../homecoming-ending/spec.md) cùng dùng dữ liệu lượt. Các scenario ở đây cần chạy cho cả hai quê, lỗi ghi/đọc và dữ liệu giữa ba ô khi có build.
