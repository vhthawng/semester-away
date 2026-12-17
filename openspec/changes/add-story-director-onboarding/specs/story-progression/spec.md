## ADDED Requirements

### Requirement: Mốc dẫn nhập một lần theo ô lưu

Game SHALL phát bốn mốc dẫn nhập GĐ1 (bến xe rồi lên xe rời quê, tới Xóm trọ Làng Đại học Thủ Đức, lần đầu vào phòng P.204, ngày đầu ở KHTN Cơ sở 2 Đông Hòa) đúng một lần cho mỗi ô lưu và ghi nhận mốc đã phát vào `storyFlags` của ô đó.

#### Scenario: Chơi liên tục từ đầu

- **WHEN** người chơi đi từ bến xe, nói chuyện với Mẹ, ôm thùng xốp, lên xe khách ven biển tới Xóm trọ rồi vào trường
- **THEN** mỗi trong bốn mốc xuất hiện đúng một lần, đúng scene tương ứng; đoạn bến xe và chuyến xe ven biển giữ nguyên như trước.

#### Scenario: Tải lại giữa chừng

- **WHEN** người chơi tải ô lưu đã xem một mốc
- **THEN** mốc đã xem không phát lại, còn mốc chưa xem vẫn phát khi tới đúng chỗ.

#### Scenario: Ba ô lưu độc lập

- **WHEN** người chơi mở một ô lưu khác
- **THEN** các mốc dẫn nhập phát theo dữ liệu riêng của ô lưu đó, không dùng chung với ô đã chơi.

### Requirement: Kết thúc dẫn nhập vào vòng lặp GĐ2

Sau khi người chơi nhận Thẻ sinh viên tại Tòa Điều Hành và hoàn tất buổi học đầu tiên tại lớp `B204` (học bốn chỉ số HUD), game SHALL ghi `Q-01`, `MEM-01` và `STORY_FIRST_LESSON`, tắt dấu dẫn nhập tạm và chuyển mục tiêu HUD sang vòng lặp 12 nhiệm vụ lặp lại GĐ2. Dẫn nhập MUST NOT thay đổi mức quan hệ, thêm trang Kỷ niệm hay phát thưởng ngoài hiệu ứng vốn có của `Q-01`/`Q-02`/`MEM-01`/`MEM-02`/`MEM-04`.

#### Scenario: Hoàn tất buổi học đầu tiên

- **WHEN** người chơi vào đúng lớp `B204` và đi hết mạch chào lớp có bốn node spotlight HUD
- **THEN** `Q-01`, `MEM-01`, `STORY_FIRST_LESSON` và vết phấn `"Chào lớp mới!"` được ghi; mục tiêu HUD hiển thị lời nhắc nhận nhiệm vụ lặp lại quanh trường; không có bước Chương 2 hay cổng chương nào xuất hiện.

#### Scenario: Bỏ qua hội thoại giữa chừng

- **WHEN** người chơi bỏ qua mạch thoại `B204` hoặc mạch làm quen trước khi hoàn tất
- **THEN** không có trang Kỷ niệm, quan hệ hay cờ dẫn nhập nào được cộng; người chơi có thể tương tác lại để phát lại mạch.

#### Scenario: Không phát thưởng ngoài kế hoạch

- **WHEN** người chơi hoàn tất một mốc dẫn nhập
- **THEN** không có trang Kỷ niệm, Xu hay mức quan hệ nào được cộng thêm ngoài hiệu ứng đã quy định của nhiệm vụ/hội thoại tương ứng.

### Requirement: Không còn cổng chương và nội dung Chương 2 cũ

Game MUST NOT còn cổng chuyển chương, scene `Chapter2_Integration`, khu `AREA-06`, nhiệm vụ `Q-06`, minigame `MG-04`, hội thoại `DIA-01`, tin nhắn Mẹ mở Chương 2/3 cũ hay mục tiêu mở Chương 2/3 trong bất kỳ ô lưu nào.

#### Scenario: Sau buổi học đầu tiên

- **WHEN** người chơi hoàn thành `Q-01`, `Q-02` hoặc bắt đầu vòng lặp nhiệm vụ lặp lại
- **THEN** không có cảnh, hội thoại, mục tiêu hay tin nhắn nào dẫn sang Chương 2 Hòa nhập, Quán nước/CLB hoặc Chương 3 cũ.

#### Scenario: Tải ô lưu cũ có dấu vết Chương 2

- **WHEN** game đọc ô lưu cũ có `Q-01` hoặc `currentAreaId` từng ở khu Chương 2
- **THEN** nút "Tiếp tục" đưa về đúng cảnh hiện hành (`Scene_Campus`/Xóm trọ/cảnh quê) và coi `Q-01` tương đương `STORY_FIRST_LESSON`; không mở scene `Chapter2_Integration` đã xoá.
