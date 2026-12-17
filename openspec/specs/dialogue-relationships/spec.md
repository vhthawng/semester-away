# dialogue-relationships

## Purpose

Cho người chơi làm quen hai NPC chính qua lựa chọn trò chuyện và nhờ vả, thể hiện sự thân thiết bằng nội dung mà không phạt lựa chọn hay khóa tiến trình GĐ1–GĐ2.

Nguồn: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục II–III và [new-proposal.md](../../../new-proposal.md). Trạng thái: yêu cầu milestone GĐ1–GĐ2.

## Requirements

### Requirement: Đúng hai NPC có tuyến quan hệ

Game SHALL có đúng hai NPC chính có tuyến quan hệ: `NPC-01` là **Vy** (bạn cùng lớp, học cùng ở `B204`) và `NPC-02` là **Anh Tuấn** (khóa trên FIT CNTT, hay ở Căn-tin). Giảng viên (`NPC-LECTURER`), Cô chủ trọ, nhân viên Căn-tin và `FAM-01` Mẹ MUST NOT có tuyến quan hệ riêng.

#### Scenario: Gặp nhân vật trong game

- **WHEN** người chơi xem sổ quan hệ
- **THEN** chỉ có đúng `NPC-01` và `NPC-02` với mức quan hệ riêng của từng ô lưu.

### Requirement: Lựa chọn hội thoại có phản hồi

Game SHALL cho người chơi lựa chọn đáp lời trong hội thoại và thể hiện phản hồi phù hợp trong nội dung tiếp theo, không bắt buộc chọn một đáp án duy nhất để tiếp tục chơi.

#### Scenario: Đáp lời Vy ở lần trò chuyện đầu

- **WHEN** người chơi trò chuyện với Vy và chọn một trong các lời đáp ở `Q-02`
- **THEN** Vy phản hồi theo lựa chọn đó; lựa chọn cảm ơn tăng quan hệ `NPC-01` thêm 1, lựa chọn tò mò/căng tin hoặc nhớ nhà ghi cờ tương ứng mà không chặn hội thoại.

### Requirement: Quan hệ chỉ thay đổi thoại

Game SHALL dùng mức quan hệ để thay đổi lời thoại của NPC; quan hệ MUST NOT chọn kết thúc, khóa chương hay bắt buộc làm nội dung phụ trong GĐ1–GĐ2.

#### Scenario: Hai lượt có mức thân khác nhau

- **WHEN** hai lượt có mức quan hệ `NPC-01` khác nhau trò chuyện với Vy
- **THEN** lời thoại phù hợp trạng thái tương ứng nhưng cả hai vẫn tiếp tục được vòng lặp nhiệm vụ GĐ2.

### Requirement: Không nhận lại thay đổi của cùng sự kiện

Game SHALL áp dụng mỗi sự kiện quan hệ đúng một lần; nói lại hoặc tải lại MUST NOT cộng tiếp.

#### Scenario: Tải lại sau sự kiện quan hệ

- **GIVEN** sự kiện `REL_NPC01_Q02` đã áp dụng và lưu
- **WHEN** người chơi tải lại rồi trò chuyện lại với Vy
- **THEN** mức quan hệ `NPC-01` giữ nguyên, không cộng thêm lần nữa.

### Requirement: Hội thoại dẫn nhập gắn đúng nhiệm vụ

Game SHALL gắn lời hướng dẫn bốn chỉ số HUD vào buổi học đầu tiên tại `B204` (do Vy giải thích trong mạch thoại của lớp), MUST NOT chèn lại lời hướng dẫn HUD vào cuộc trò chuyện tự do với Vy hoặc Anh Tuấn, và SHALL giữ nguồn Kỷ niệm/quan hệ hiện có của các cuộc trò chuyện làm quen.

#### Scenario: Buổi học đầu tiên ở B204

- **WHEN** người chơi vào lớp `B204` lần đầu và đi hết hội thoại chào lớp
- **THEN** Giảng viên mở đầu, Vy chào và lần lượt giải thích Xu, Thể lực, Tinh thần, Kiến thức kèm làm nổi bật đúng ô HUD; kết thúc mạch ghi `MG-03`, `Q-01`, `MEM-01`, `STORY_FIRST_LESSON` và vết phấn `"Chào lớp mới!"`.

#### Scenario: Trò chuyện tự do với Vy

- **WHEN** người chơi trò chuyện với Vy ở khuôn viên
- **THEN** Vy chỉ hội thoại làm quen `Q-02`/`MEM-02` (hoặc thoại theo tiến độ `Q-02`) mà không nhắc “bốn chỉ số” hay đặt lại cờ dẫn nhập cũ.

#### Scenario: Trò chuyện với Anh Tuấn

- **WHEN** người chơi trò chuyện với Anh Tuấn lần đầu và sau đó
- **THEN** lần đầu Anh Tuấn chỉ căn tin/dấu nhiệm vụ và trao `MEM-04` theo lựa chọn; từ lần sau, khi ô lưu đã có `MEM-04`, Anh Tuấn dùng lời trò chuyện ngắn và không phát lại phần thưởng.

### Requirement: Tin nhắn Mẹ ngày đầu

Game SHALL gửi tin nhắn ngắn của Mẹ (`FAM-01`) trên Điện thoại khi người chơi tới Xóm trọ trong mốc ngày đầu, nhắc cất thùng đồ ăn vào tủ lạnh và soạn balo, MUST NOT gửi lặp trong cùng ô lưu, và MUST NOT có tin nhắn mở Chương 2/3 cũ. Chấm đỏ thông báo tin chưa đọc SHALL tắt sau khi người chơi mở tin.

#### Scenario: Tới Xóm trọ ngày đầu

- **WHEN** người chơi tới Xóm trọ lần đầu trong ô lưu
- **THEN** Điện thoại có chấm đỏ, mở bằng `P` thấy tin ngày đầu của Mẹ nhắc cất thùng đồ ăn và soạn balo; không có tin nào nhắc chuyển Chương 2/3.

#### Scenario: Đọc rồi tải lại

- **WHEN** người chơi đã đọc tin rồi tải lại ô lưu
- **THEN** chấm đỏ không bật lại và tin không được gửi thêm.

## Thiết kế nguồn

- Hai NPC, vai trò và lựa chọn quan hệ: [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) mục I, II.1; [decisions.md](../../decisions.md) `D-04`, `D-06`.
- Các tệp thoại hiện hành: `npc01_vy_intro`, `ch1_vy_after_q02*`, `npc02_tuan_intro`, `npc02_tuan_chat`, `ch1_classroom_b204_welcome`, `dorm_landlady_unlock/chat`, `dorm_prologue_bd/qng`, `ch1_lecturer_talk`, `ch1_schedule_board`, `ch1_classroom_b204_welcome`.
- Không thêm NPC chính, tuyến quan hệ hay nội dung CLB/Chương 2 cũ.

## Phụ thuộc

[story-progression](../story-progression/spec.md) quản lý tiến trình và nhiệm vụ; [save-slots](../save-slots/spec.md) giữ quan hệ/cờ thoại; [memory-journal](../memory-journal/spec.md) hiển thị trang và quan hệ; [presentation-interface](../presentation-interface/spec.md) quản lý hội thoại và Điện thoại.
