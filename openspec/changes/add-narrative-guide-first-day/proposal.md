## Why

Sau khi xuống bến, người chơi chưa biết thứ tự việc cần làm: có thể nhặt thùng đồ ăn rồi lên thẳng VinBus mà chưa nhận phòng hay cất thùng; sau buổi học ở `B204` mục tiêu chỉ còn lời nhắc chung quanh 12 việc làm thêm, chuỗi đăng ký môn → đi học không được giới thiệu. Game cũng chưa có nhân vật dẫn chuyện xuyên suốt ngày đầu.

## What Changes

- **Vy là nhân vật dẫn chuyện.** Vy nói chuyện trực tiếp bằng khung thoại có chân dung ở mọi mốc (Xóm trọ, trường, trong lớp), không cần lý do Vy có mặt tại đó và không dẫn qua điện thoại. NPC Vy ở `B204` và lời làm quen `Q-02` giữ nguyên.
- **Xong việc ở trọ mới đi trường:** lượt đầu chỉ lên được VinBus khi đã nhận chìa khóa và cất thùng đồ ăn vào tủ lạnh; khi chưa đủ, trạm nêu rõ còn thiếu gì.
- **Tòa F làm phòng sinh hoạt công dân:** cửa tòa F dẫn vào phòng đi lại được, dựng cùng kiểu với phòng học `B204` và dùng lại tài nguyên lớp học đã có; bên trong có thẻ tiêu đề, lời giới thiệu học kỳ và hướng dẫn bốn chỉ số HUD.
- **Hướng dẫn bốn chỉ số chuyển sang buổi sinh hoạt công dân;** buổi học `B204` chỉ còn chào lớp và cần dự sinh hoạt trước.
- **Chuỗi ngày đầu:** Thẻ sinh viên → sinh hoạt công dân (tòa F) → buổi học `B204` → đăng ký môn (`RQ-04`) → buổi học đầu tiên của môn đã đăng ký (`RQ-03`) → chơi tự do.
- Màn hình **Việc làm thêm** hiện mục "Nên làm hôm nay" theo bước đang dở.
- Hai chỗ ghép sau khi merge: **Bản đồ trường** trong menu mở cùng bản đồ với minimap; `RQ-03`/`RQ-04` ghi đúng thời gian hồi theo ngày.

Ngoài phạm vi: mục tiêu học kỳ 14 ngày và tiền trọ (change `add-semester-goals-loop`), cân lại phần thưởng, cơ chế minigame.

## Capabilities

### Modified Capabilities

- `dialogue-relationships`, `presentation-interface`: hướng dẫn bốn chỉ số và làm nổi bật HUD chuyển sang buổi sinh hoạt công dân.
- `story-progression`: thêm bước sinh hoạt công dân, đăng ký môn, đi học và nhân vật dẫn chuyện.
- `world-exploration`: điều kiện đi VinBus lượt đầu, phòng sinh hoạt công dân ở tòa F, một bản đồ trường.

## Impact

`Story/StoryDirector.cs`, `DormStreet/DormStreetController.cs`, `Quests/PhoneJobsAppUI.cs`, `Dialogue/DialogueRunner.cs` và thoại JSON mới, `Chapter1/{PauseAndMapOverlayUI,CampusMinimapHud}.cs`, scene builder, `GameIds` (cờ mới, không đổi schema lưu), verifier. Ô lưu đã qua `B204` không phát lại chuỗi mới.
