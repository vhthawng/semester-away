## ADDED Requirements

### Requirement: Nhạc nền theo khu vực

Game SHALL phát nhạc nền theo khu vực (tiêu đề và tạo nhân vật; trường và xóm trọ), không phát nhạc nền ở bến xe quê, chuyển êm và MUST NOT phát chồng hai bản nền.

#### Scenario: Từ bến quê vào xóm trọ

- **WHEN** người chơi chuyển từ scene bến quê sang xóm trọ
- **THEN** bến xe quê không có nhạc nền và nhạc đời sống lớn dần khi vào xóm trọ.

### Requirement: Tiếng phản hồi và âm lượng

Game SHALL phát tiếng khi bước đi, bấm nút, hoàn thành hoạt động và nhận Kỷ niệm. Ba mức âm lượng tổng, nhạc, hiệu ứng SHALL chỉnh được ở menu chính và menu tạm dừng.

#### Scenario: Tắt nhạc khi tạm dừng

- **WHEN** người chơi kéo mức nhạc về 0 trong menu tạm dừng
- **THEN** nhạc nền im, tiếng hiệu ứng vẫn còn và mức này được giữ ở lần mở game sau.
