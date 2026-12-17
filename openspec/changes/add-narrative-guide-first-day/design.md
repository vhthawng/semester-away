## Context

`StoryDirector` là nguồn mục tiêu duy nhất trong dẫn nhập và đã có các bước Thẻ SV → `B204`. Đăng ký môn (`RQ-04`) và đi học (`RQ-03`) đã có minigame riêng.

## Decisions

- **D1 – Bước lưu bằng cờ.** Mỗi bước mới có một cờ `STORY_*`; bước hiện tại suy từ cờ và dữ liệu sẵn có (`registeredCourseIds`, `courseStudyHistory`). Không thêm trường lưu.
- **D2 – Ô lưu cũ.** Ô đã có `Q-01`/`STORY_FIRST_LESSON` trước change này được đánh dấu xong toàn chuỗi.
- **D3 – Cổng VinBus.** Chỉ áp dụng cho ô có `STORY_DORM_ARRIVAL` và chưa xong buổi `B204`: cần `FLAG_DORM_UNLOCKED` và thùng đã cất. Các đợt tiếp tế sau không chặn đường.
- **D4 – Tòa F có phòng bên trong.** Dựng zone trong `Scene_Campus` theo cách dựng `B204`: nền, tường, cửa sổ, bảng, bục và dãy bàn từ tài nguyên lớp học sẵn có; cổng ra vào như cổng Tòa B. Không cần ảnh mới.
- **D7 – Lời dẫn dùng `DialogueRunner`.** Mỗi mốc là một tệp thoại JSON, người nói `NPC-01` để lấy chân dung Vy; lời dẫn không đổi quan hệ và không đánh dấu `Q-02`. Đóng hoặc bỏ qua lời dẫn đều ghi cờ, nên không phát lại.
- **D8 – Mũi tên dẫn từng chặng.** Điểm đến của bước dẫn nhập được giữ trong `StoryWaypoint` (chỉ trong phiên). Khi điểm đến ở khu khác, mũi tên và dấu chỉ đường trỏ vào cổng, cầu thang hoặc cửa kế tiếp; "Dẫn đường" trong điện thoại dùng chung cách tìm đường và được ưu tiên.
- **D9 – Giọng lời dẫn.** Ấm áp, khái quát; chỉ nêu tên địa điểm khi đang chỉ đường tới nơi làm việc.
- **D5 – Không khóa hoạt động khác.** Sau `B204`, chuỗi chỉ đặt mục tiêu và dấu dẫn đường; người chơi vẫn làm việc khác được.
- **D6 – Một bản đồ.** Mục trong menu gọi bản đồ tương tác của `CampusMinimapHud`; bỏ modal bản đồ cũ ở scene có minimap.

## Risks

- Trượt `RQ-04` giữa chuỗi: mục tiêu giữ nguyên, làm lại được.
- Thiếu Thể lực hoặc quá giờ giới nghiêm: mục tiêu chuyển sang ăn/ngủ rồi quay lại bước đang dở.
