# Design: Chương 1 — Ngày đầu (`Chapter1_FirstDay.unity`)

## Kiến trúc Scene & Chuyển khu

Scene `Chapter1_FirstDay.unity` đặt 3 khu gian cách trên cùng một không gian 2D để chuyển đổi tức thì qua `AreaPortalInteractable` mà không mất trạng thái UI/session:
- **`AREA-01` (Cổng & Sân trước, tâm `x = 0, y = 0`)**: nền gạch/cỏ/đường bê tông 32-bit, Cổng KHTN, Bảng hiệu trường, Bảng lịch học (`ch1_schedule_board`), `NPC-01` Vy (`npc01_vy_intro` / thoại sau `Q-02`) và Khối giảng đường kèm cổng vào Hành lang `AREA-03`. Điểm chuyển Chương 1 → Chương 2 (`ChapterGateInteractable`) từng đặt ở đây đã bị gỡ.
- **`AREA-03` Hành lang Tầng 2 (`x = +60, y = 0`)**: sàn gạch kem sáng, tường kem len đỏ đô, dãy cột cam đào, biển chỉ dẫn hành lang (`ch1_corridor_sign`), cửa về sân `AREA-01` và 4 cửa lớp (`B102`, `B201`, `B204`, `C101`) gắn `ClassroomDoorInteractable` + biển số phòng nền xanh chữ trắng.
- **`AREA-03` Giảng đường `B204` (`x = +60, y = +22`)**: sàn gạch kem, bục giảng, bảng xanh lớn với dòng chữ phấn `"Chào lớp mới"` bật theo `FLAG_CHALK_TRACE_AREA03` / `Q-01_DONE`, rèm cửa xanh lam, các dãy bàn ghế khung xám mặt gỗ và cửa ra hành lang.

## Luồng Quest, Minigame `MG-03` & Lưu/Tải

1. **Tin nhắn mở đầu `FAM-01` (Mẹ)**: nếu chưa có cờ `CH1_INTRO_SEEN`, mở `MomMessageOverlayUI` (*"Đến trường rồi thì báo mẹ nhé"*), khóa đi lại (`InputContext.Dialogue`), người chơi tự bấm `Tiếp tục` / `Enter` để đóng (lưu `CH1_INTRO_SEEN`).
2. **`Q-01` & `Q-02` độc lập thứ tự**:
   - `Q-02`: Thoại với `NPC-01` Vy tại `AREA-01` (3 lựa chọn: quan tâm `+1` quan hệ qua `REL_NPC01_Q02`, hỏi căng tin đặt `CANTEEN_HINT`, nhớ nhà đặt `HOME_TALK`; cả 3 nhánh đều báo phòng `B204` → đặt `KNOWS_ROOM_B204`, khép `Q-02_DONE`, mở `MEM-02`, tự lưu).
   - `Q-01` & `MG-03` (Tìm phòng): Bảng lịch học hoặc Vy đều cung cấp `Phòng B204 — Tầng 2` (`KNOWS_ROOM_B204`). Tại hành lang `AREA-03`, nút **Gợi ý** cố định ở góc trên phải mở ngay mọi lúc và đóng (`Esc`/nút Đóng) không làm đổi vị trí hay đặt lại trạng thái. Chọn cửa sai (`B102`, `B201`, `C101`) hiện thông báo chữ + làm nổi biển phòng tại chỗ; chọn đúng `B204` đưa nhân vật vào giảng đường chạy lời chào `ch1_classroom_b204_welcome`, khép thoại sẽ ghi đồng thời `MG-03_DONE`, `Q-01_DONE`, mở `MEM-01`, đặt `FLAG_CHALK_TRACE_AREA03`, và tự lưu tại điểm an toàn.
3. **Cổng Chương 1 → Chương 2 — đã gỡ**: cổng chương, tin nhắn chuyển chương của Mẹ, `currentChapter = 2` và `FLAG_CH1_MOM_TRANSITION_SEEN` không còn trong game. Hoàn tất buổi học đầu tiên ở `B204` (`Q-01`/`STORY_FIRST_LESSON`) chuyển mục tiêu sang vòng nhiệm vụ lặp lại GĐ2 theo `add-story-director-onboarding`; `Q-02` là nội dung tùy chọn, không chặn tiến trình.
4. **Menu Tạm dừng (`Esc`) & Bản đồ trường tĩnh**: chỉ mở khi ở ngữ cảnh `Exploration`; hiển thị khu hiện tại (`AREA-01` hoặc `AREA-03`) và khu mục tiêu từ tiến độ `Q-01`/`STORY_FIRST_LESSON`, đóng bản đồ trả về menu Tạm dừng và vẫn giữ gameplay ở trạng thái dừng.
