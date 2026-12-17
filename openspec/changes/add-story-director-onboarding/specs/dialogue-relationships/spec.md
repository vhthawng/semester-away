## ADDED Requirements

### Requirement: Hướng dẫn HUD trong buổi học đầu tiên và trò chuyện tự do

Game SHALL đặt lời giải thích bốn chỉ số HUD (Xu, Thể lực, Tinh thần, Kiến thức) trong mạch chào lớp ở `B204` do Vy nói, với bốn node spotlight tương ứng; MUST NOT lặp lại lời hướng dẫn HUD hay câu "bốn chỉ số" trong cuộc trò chuyện tự do với Vy hoặc Anh Tuấn. Hai NPC chính SHALL giữ đúng hiệu ứng làm quen hiện có (`Q-02`/`MEM-02` và `MEM-04`) và chỉ commit một lần khi đi hết mạch.

#### Scenario: Buổi học đầu tiên ở B204

- **WHEN** người chơi vào lớp `B204` lần đầu và đi hết hội thoại chào lớp
- **THEN** Giảng viên mở đầu, Vy chào và lần lượt giải thích Xu, Thể lực, Tinh thần, Kiến thức kèm làm nổi bật đúng ô HUD; kết thúc mạch ghi `MEM-01`, `Q-01`, `STORY_FIRST_LESSON` và vết phấn `"Chào lớp mới!"`.

#### Scenario: Trò chuyện tự do với Vy

- **WHEN** người chơi trò chuyện với Vy ở khuôn viên
- **THEN** Vy chỉ hội thoại làm quen `Q-02`/`MEM-02` (hoặc thoại theo tiến độ `Q-02`) với 3 lựa chọn và quan hệ `NPC-01` như cũ, không nhắc "bốn chỉ số" hay đặt lại cờ dẫn nhập.

#### Scenario: Trò chuyện với Anh Tuấn

- **WHEN** người chơi trò chuyện với Anh Tuấn lần đầu và sau đó
- **THEN** lần đầu Anh Tuấn chỉ căn tin/dấu nhiệm vụ và trao `MEM-04` theo lựa chọn, không còn cờ hướng dẫn hay lời CLB; từ lần sau, khi ô lưu đã có `MEM-04`, Anh Tuấn dùng `npc02_tuan_chat.json` và không phát lại phần thưởng.

#### Scenario: Tải lại hoặc trò chuyện lại

- **WHEN** người chơi trò chuyện lại với Vy hoặc Anh Tuấn sau khi đã đi hết mạch, kể cả sau khi tải ô lưu
- **THEN** lời hướng dẫn HUD không phát lại và phần thưởng Kỷ niệm/quan hệ không cộng lặp.

### Requirement: Cô chủ trọ giới thiệu ba điểm cần biết

Hội thoại mở khóa phòng của Cô chủ trọ SHALL giới thiệu ba điểm cần biết (phòng P.204, quán nước hồi Tinh thần, tuyến xe buýt 08) và MUST NOT tạo tuyến quan hệ riêng cho nhân vật này.

#### Scenario: Nghe Cô chủ trọ giới thiệu

- **WHEN** người chơi nói chuyện với Cô chủ trọ ở Xóm trọ
- **THEN** người chơi nghe đủ ba điểm và mở khóa được vào phòng P.204.

#### Scenario: Không thành NPC quan hệ

- **WHEN** người chơi mở sổ quan hệ sau khi nói chuyện với Cô chủ trọ
- **THEN** Cô chủ trọ không xuất hiện như một NPC có tuyến quan hệ.

### Requirement: Tin nhắn Mẹ mở đầu ngày đầu

Game SHALL gửi tin nhắn ngắn của Mẹ khi người chơi tới Xóm trọ trong mốc ngày đầu ("Sáng hôm sau"), nhắc cất thùng đồ ăn vào tủ lạnh và soạn balo, và MUST NOT gửi lặp trong cùng ô lưu. Khi tin ngày đầu đang bật, chuỗi tin nhắn MUST NOT hiển thị thêm tin "Sáng nay" cũ trước tin ngày đầu, và MUST NOT có tin mở Chương 2/3 cũ.

#### Scenario: Tới Xóm trọ ngày đầu

- **WHEN** người chơi tới Xóm trọ lần đầu trong ô lưu
- **THEN** điện thoại có chấm đỏ, mở bằng `P` thấy tin `[Tối nay · 19:20]` của Mẹ nhắc cất thùng đồ ăn vào tủ lạnh và soạn balo, không thấy tin `[Sáng nay · 07:15]` cũ chen trước và không có tin mở Chương 2/3.

#### Scenario: Đọc rồi tải lại

- **WHEN** người chơi đã đọc tin rồi tải lại ô lưu
- **THEN** chấm đỏ không bật lại và tin không được gửi thêm.
