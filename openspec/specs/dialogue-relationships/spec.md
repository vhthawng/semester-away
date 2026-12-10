# dialogue-relationships

## Purpose

Cho người chơi làm quen hai NPC chính qua lựa chọn trò chuyện và nhờ vả, thể hiện sự thân thiết bằng nội dung mà không phạt lựa chọn hoặc đổi hướng kết P0.

Nguồn: [GDD](../../../Nhom13-Proposal.md) 1.3, 4.5, 7.2–7.7, 9.1, 14.1 (F-NPC). Trạng thái: yêu cầu mục tiêu P0, chưa triển khai.

## Requirements

### Requirement: Đúng hai NPC có tuyến quan hệ

Game SHALL có đúng hai NPC chính có quan hệ/nhờ vả riêng: NPC-01 là bạn cùng lớp, NPC-02 là anh/chị khóa trên. NPC nền, nhân viên căng tin và FAM-01 không có tuyến quan hệ riêng.

#### Scenario: Gặp nhân vật trong game

- **WHEN** người chơi xem quan hệ và nhận nhờ vả chính
- **THEN** chỉ hai NPC chính có tuyến thân thiết riêng; không cần NPC thứ ba để hoàn thành P0.

### Requirement: Lựa chọn hội thoại có phản hồi

Game SHALL cho lựa chọn đáp lời và thể hiện phản hồi phù hợp trong hội thoại/nội dung tiếp theo, thay vì mọi lựa chọn cho cùng một kết quả không quan sát được.

#### Scenario: Đáp lời theo ý người chơi

- **GIVEN** điểm chọn có các phản hồi khác nhau đã được nhóm chốt
- **WHEN** người chơi xác nhận một lời đáp
- **THEN** nhận được phản hồi/nội dung tương ứng mà không cần chọn một đáp án duy nhất để được tiếp tục truyện.

### Requirement: Quan hệ chỉ thay đổi thoại trong P0

Game SHALL dùng quan hệ để thay đổi thoại NPC trong học kỳ; quan hệ không chọn hướng kết, không khóa chương hoặc buộc làm nội dung phụ trong P0.

#### Scenario: Hai lượt có mức thân khác nhau

- **WHEN** hai lượt hoàn thành đường chính với mức quan hệ khác nhau
- **THEN** thoại NPC phản ánh trạng thái tương ứng nhưng cả hai vẫn vào một hướng kết đoàn tụ.

### Requirement: Hiển thị quan hệ trong sổ

Game SHALL cho xem quan hệ với hai NPC chính trong sổ Kỷ niệm.

#### Scenario: Kiểm tra quan hệ

- **WHEN** người chơi xem thông tin NPC trong sổ
- **THEN** thấy trạng thái quan hệ của đúng NPC và đúng lượt, không lấy từ ô lưu khác.

### Requirement: Không nhận lại thay đổi của cùng sự kiện

Game SHALL áp dụng thay đổi quan hệ của một sự kiện đúng một lần; nói lại hoặc tải lại không tự cộng tiếp.

#### Scenario: Tải lại sau sự kiện quan hệ

- **GIVEN** một sự kiện đã áp dụng thay đổi quan hệ và lưu thành công
- **WHEN** người chơi tải lại hoặc trò chuyện lại cùng nội dung đã hoàn thành
- **THEN** trạng thái quan hệ giữ nguyên, không phát sinh lượt cộng mới từ cùng sự kiện.

## Thiết kế đề xuất từ nguồn

[D-04/D-06](../../decisions.md): chưa chốt tên/diện mạo/tiểu sử, văn bản thoại, số điểm chọn, số dòng và cách phản hồi cụ thể.

| Nội dung | Phương án nguồn 4.5, chưa phê duyệt |
| --- | --- |
| Thang quan hệ | 0 Mới quen → 1 Quen biết → 2 Thân; trần 2 |
| NPC-01 | +1 khi đáp quan tâm ở Q-02; +1 khi hoàn tất Q-06 |
| NPC-02 | +1 khi đáp quan tâm cuối LVL-02; +1 khi hoàn tất Q-07 |
| Chỉ giúp qua quest | Đạt mức 1 dù không chọn lời quan tâm; không giảm vì nhớ nhà |
| Đáp quan tâm Q-02 | Tăng quan hệ, không nhận ngay gợi ý căng tin/HOME_TALK |
| Đáp tò mò Q-02 | Nhấn dấu AREA-05, thêm chào ở Q-08; không mở sớm quest ở chương 1 |
| Đáp nhớ nhà Q-02 | Lưu HOME_TALK, đổi lời hỏi thăm NPC-01 ở LVL-03 |

Mọi đáp án Q-02 trong ví dụ vẫn cung cấp cùng vị trí phòng và giữ cơ hội giúp bạn. Ví dụ ba đáp án không phải bộ lời thoại đã duyệt cho mọi điểm chọn. Mục tiêu 6–8 điểm chọn có hệ quả, 1–2 dòng biến thể, biểu tượng trái tim/nốt nhạc đều cần xác nhận. Không tự thêm thanh điểm, tuyến NPC hay kết thúc theo quan hệ.

Luật nhận thưởng ở cuối thoại, cách tiếp tục đoạn bỏ dở và bỏ qua đoạn đã xem cần đồng bộ [D-02/D-05/D-10](../../decisions.md); không bỏ qua một lựa chọn quan trọng bằng giả định ngầm.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quản lý nhờ vả; [save-slots](../save-slots/spec.md) giữ quan hệ/lựa chọn; [memory-journal](../memory-journal/spec.md) hiển thị; [homecoming-ending](../homecoming-ending/spec.md) giữ một hướng kết P0.
