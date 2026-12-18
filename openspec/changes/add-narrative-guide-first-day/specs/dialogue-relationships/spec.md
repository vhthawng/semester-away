## MODIFIED Requirements

### Requirement: Hội thoại dẫn nhập gắn đúng nhiệm vụ

Game SHALL gắn lời hướng dẫn bốn chỉ số HUD vào buổi sinh hoạt công dân ở tòa F (do Vy giải thích), MUST NOT chèn lại lời hướng dẫn HUD vào cuộc trò chuyện tự do với Vy hoặc Anh Tuấn, và SHALL giữ nguồn Kỷ niệm/quan hệ hiện có của các cuộc trò chuyện làm quen.

#### Scenario: Sinh hoạt công dân ở tòa F

- **WHEN** người chơi vào phòng sinh hoạt công dân lần đầu và đi hết lời dẫn
- **THEN** Vy lần lượt giải thích Xu, Thể lực, Tinh thần, Kiến thức kèm làm nổi bật đúng ô HUD.

#### Scenario: Buổi học đầu tiên ở B204

- **WHEN** người chơi đã dự sinh hoạt công dân vào lớp `B204` và đi hết hội thoại chào lớp
- **THEN** lớp học không giải thích lại bốn chỉ số; kết thúc mạch ghi `MG-03`, `Q-01`, `MEM-01`, `STORY_FIRST_LESSON` và vết phấn `"Chào lớp mới!"`.

#### Scenario: Trò chuyện tự do với Vy

- **WHEN** người chơi trò chuyện với Vy ở khuôn viên
- **THEN** Vy chỉ hội thoại làm quen `Q-02`/`MEM-02` (hoặc thoại theo tiến độ `Q-02`) mà không nhắc “bốn chỉ số” hay đặt lại cờ dẫn nhập cũ.

#### Scenario: Trò chuyện với Anh Tuấn

- **WHEN** người chơi trò chuyện với Anh Tuấn lần đầu và sau đó
- **THEN** lần đầu Anh Tuấn chỉ căn tin/dấu nhiệm vụ và trao `MEM-04` theo lựa chọn; từ lần sau, khi ô lưu đã có `MEM-04`, Anh Tuấn dùng lời trò chuyện ngắn và không phát lại phần thưởng.
