## Decisions

- **D1 – Màn tiêu đề nằm trong scene `MainMenu`.** Là lớp phủ trước ba ô lưu, không thêm scene. Quay về menu từ trong game vào thẳng ba ô lưu.
- **D2 – Tranh tiêu đề theo nét hoạt hình.** Nền và nhân vật trên xe là hai ảnh tách lớp để chuyển động nhẹ. Đây là ngoại lệ của quy chuẩn Hi-Bit Pixel Art, chỉ cho màn tiêu đề. Nhân vật, phố và logo vẽ mới.
- **D3 – Nền tạo nhân vật là pixel art** phong cảnh Làng Đại học, đồng bộ với trong game.
- **D4 – Một khung 9-slice** viền gỗ mỏng; ruột xám đậm mờ khoảng 75%, chữ màu kem. Khi chưa có ảnh khung mới, dùng ảnh tạm để không chặn phần mã.
- **D5 – Ô chọn hình.** Tóc, mắt, da, áo dùng lại biểu tượng hiện có; giới tính là hai nút; quê là `◀ ▶`.
- **D6 – Đổi tên nhưng không mất ô lưu.** Đổi `productName` làm đổi thư mục `persistentDataPath`; lần chạy đầu sao chép ô lưu từ thư mục `Hoc Ky Dau Tien` sang nếu thư mục mới chưa có ô nào, không xóa bản cũ. Tên trong mã (`HocKyDauTien`) giữ nguyên.

## Risks

- Ảnh sinh ra không có nền trong suốt thật → yêu cầu nền một màu rồi tách.
