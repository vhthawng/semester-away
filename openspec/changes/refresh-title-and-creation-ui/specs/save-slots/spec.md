## ADDED Requirements

### Requirement: Giữ ô lưu khi đổi tên game

Sau khi game đổi tên thành `Freshman Survival`, các ô lưu tạo bằng tên cũ SHALL vẫn dùng được, và bản cũ MUST NOT bị xóa.

#### Scenario: Chạy lần đầu sau khi đổi tên

- **WHEN** máy có ô lưu ở thư mục tên cũ và thư mục mới chưa có ô nào
- **THEN** ba ô lưu hiện đúng tiến độ cũ.
