# Tasks

Verifier chạy ở chế độ batch; hình ảnh do người dùng tự kiểm.

## 1. Tài nguyên

- [x] 1.1 Viết prompt cho năm ảnh trong `art/previews/freshman-*.prompt.txt`.
- [x] 1.2 Người dùng tạo ảnh; tách nền và nhập vào Unity.

## 2. Giao diện

- [x] 2.1 Khung chung và khung thoại mới (D4).
- [x] 2.2 Màn tạo nhân vật hai cột (D3, D5); kiểm chứng: `CharacterCreateVerifier`.
- [x] 2.3 Màn tiêu đề và ba ô lưu (D1, D2); kiểm chứng: `MainMenuSaveSlotsVerifier`.

## 3. Đổi tên

- [x] 3.1 Đổi tên hiển thị và chuyển ô lưu cũ (D6); kiểm chứng: verifier thử thư mục cũ có ô lưu.

## 4. Kiểm tra cuối

- [x] 4.1 Chạy toàn bộ verifier, 0 `[FAIL]`; `openspec validate --all --strict` đạt.
- [x] 4.2 Người dùng chơi thử.
