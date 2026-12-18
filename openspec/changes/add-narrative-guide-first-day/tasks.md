# Tasks

Verifier chạy ở chế độ batch; hình ảnh và cảm giác chơi do người dùng tự kiểm.

## 1. Xóm trọ

- [x] 1.1 Cổng VinBus lượt đầu (D3) và lời nhắc việc còn thiếu; kiểm chứng: verifier thử đủ/thiếu chìa khóa và thùng, ô cũ đi được ngay.
- [x] 1.2 Lời dẫn của Vy bằng khung thoại có chân dung (D7); kiểm chứng: verifier thấy đúng người nói, chân dung và tải lại không phát lại.

## 2. Trường

- [x] 2.1 Cờ và các bước mới trong `StoryDirector` (D1, D2); kiểm chứng: `StoryDirectorVerifier` đi hết chuỗi và thử ô cũ.
- [x] 2.2 Phòng tòa F và cổng ra vào (D4), lời giới thiệu, dấu minimap; kiểm chứng: verifier vào/ra phòng và mục tiêu chuyển sang `B204`.
- [x] 2.4 Chuyển hướng dẫn bốn chỉ số từ `ch1_classroom_b204_welcome.json` sang lời dẫn tòa F, `B204` yêu cầu đã dự sinh hoạt; kiểm chứng: `StoryDirectorVerifier` và `Chapter1FirstDayVerifier` 0 `[FAIL]`.
- [x] 2.3 Mục "Nên làm hôm nay" trong app; kiểm chứng: `HudPhoneJobsVerifier`.

## 3. Ghép nối sau merge

- [x] 3.1 Menu mở bản đồ tương tác (D6); kiểm chứng: verifier mở từ hai lối.
- [x] 3.2 App ghi thời gian hồi theo ngày cho `RQ-03`/`RQ-04`; kiểm chứng: `HudPhoneJobsVerifier`.

## 5. Sau lượt chơi thử

- [x] 5.1 Mũi tên tự dẫn từng chặng và mục tiêu nêu rõ thao tác (D8); kiểm chứng: `StoryDirectorVerifier`.
- [x] 5.2 Viết lại lời dẫn theo D9; kiểm chứng: toàn bộ verifier 0 `[FAIL]`.

## 4. Kiểm tra cuối

- [x] 4.1 Dựng lại scene, chạy toàn bộ verifier, 0 `[FAIL]`; `openspec validate --all --strict` đạt.
- [x] 4.2 Người dùng chơi thử ngày đầu với ô lưu mới.
