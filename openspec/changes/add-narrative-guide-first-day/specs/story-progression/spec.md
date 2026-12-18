## ADDED Requirements

### Requirement: Nhân vật dẫn chuyện ngày đầu

Game SHALL dùng Vy làm nhân vật dẫn chuyện trong ngày đầu, nói bằng khung thoại có chân dung ở mỗi mốc, không qua điện thoại. Mỗi lời dẫn SHALL chỉ phát một lần cho mỗi ô lưu, không đổi quan hệ và không thay thế lời làm quen `Q-02`.

#### Scenario: Vy dẫn ở Xóm trọ

- **WHEN** ô lưu mới vào Xóm trọ lần đầu
- **THEN** khung thoại có chân dung Vy hiện ra, nêu việc cần làm trước khi đi trường, và tải lại không phát lại.

### Requirement: Chuỗi việc ngày đầu ở trường

Game SHALL đặt mục tiêu theo thứ tự: Thẻ sinh viên, sinh hoạt công dân, buổi học `B204`, đăng ký môn (`RQ-04`), học một môn đã đăng ký (`RQ-03`). Sau buổi `B204`, chuỗi MUST NOT khóa hoạt động khác.

#### Scenario: Đi hết chuỗi

- **WHEN** người chơi hoàn thành lần lượt từng bước
- **THEN** mục tiêu và dấu dẫn đường chuyển sang bước kế, hết bước cuối thì chuyển sang gợi ý chơi tự do.

#### Scenario: Ô lưu cũ

- **WHEN** tải ô lưu đã xong `Q-01` trước khi có chuỗi này
- **THEN** không phát lại bước nào và mục tiêu giữ ở chế độ chơi tự do.

### Requirement: Gợi ý việc nên làm hôm nay

Màn hình Việc làm thêm SHALL hiện mục "Nên làm hôm nay" trỏ tới bước dẫn nhập đang dở.

#### Scenario: Đang ở bước đăng ký môn

- **WHEN** người chơi mở màn hình Việc làm thêm khi chưa đăng ký môn
- **THEN** mục gợi ý nêu tên việc `RQ-04`, và dấu dẫn đường trỏ tới điểm làm việc đó.

## MODIFIED Requirements

### Requirement: Luồng dẫn nhập Giai đoạn 1

Game SHALL dẫn người chơi qua chuỗi nhập học: Bến xe Miền Đông/Xóm trọ → trạm xe buýt tuyến 08 → Cổng KHTN Cơ sở 2 nhận Thẻ sinh viên nhựa → sinh hoạt công dân tại tòa F → nhiệm vụ đầu tiên **"Tìm phòng học & Buổi học đầu tiên"** tại Tòa B / lớp `B204`. Tại buổi sinh hoạt công dân, game SHALL hướng dẫn người chơi đọc bốn chỉ số HUD (Xu, Thể lực, Tinh thần, Kiến thức). Không còn cổng chuyển chương hay mục tiêu mở Chương 2/3 cũ.

#### Scenario: Đi trọn ngày đầu từ bến xe tới lớp B204

- **WHEN** người chơi tạo nhân vật mới và đi qua bến xe, trạm buýt 08, Xóm trọ, nhận Thẻ sinh viên tại Tòa Điều Hành, dự sinh hoạt công dân ở tòa F rồi tới lớp `B204`
- **THEN** chuỗi nhập học hoàn tất liền mạch; hoàn thành buổi học đầu tiên ghi `MG-03`, `Q-01`, `MEM-01` và `STORY_FIRST_LESSON`, sau đó mục tiêu HUD chuyển sang lời nhắc nhận các nhiệm vụ lặp lại quanh trường.

#### Scenario: Không còn nội dung Chương 2 cũ

- **WHEN** người chơi hoàn thành `Q-01`, `Q-02` hoặc nhận nhiệm vụ lặp lại đầu tiên
- **THEN** không có cảnh, hội thoại, mục tiêu, tin nhắn Mẹ hay cổng chuyển chương nào dẫn sang Chương 2 Hòa nhập, `AREA-06`, `Q-06`, `MG-04` hoặc Chương 3.
