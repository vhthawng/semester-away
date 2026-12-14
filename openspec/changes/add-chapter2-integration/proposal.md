# Proposal: Chương 2 — Hòa nhập (`add-chapter2-integration`)

## Mục tiêu

Triển khai trọn luồng **Chương 2 — Hòa nhập** trong dự án Unity (`src/Assets/Game/Chapter2/` và scene `Chapter2_Integration.unity`), nối tiếp ngay sau Chương 1 trên toàn khuôn viên Đông Hòa với khu nội thất **Quán nước / Khu sinh hoạt CLB (`AREA-06`)**, nhiệm vụ **`Q-06`**, minigame **`MG-04` (Pha nước theo đơn)**, trang Kỷ niệm **`MEM-03`**, hội thoại phụ **`DIA-01`** và cổng chuyển Chương 2 → Chương 3.

## Phạm vi

- Dựng `AREA-06` (Quán nước / Khu sinh hoạt CLB) theo chuẩn **32-bit Hi-Bit Pixel Art** (`PPU = 48`, `Point`, `Uncompressed`) gồm quầy pha nước, bàn sinh hoạt CLB, bảng thông báo CLB, dấu vết môi trường (tờ giới thiệu buổi sinh hoạt kèm ly nước sau khi hoàn thành `Q-06`) và cổng ra/vào khuôn viên Đông Hòa.
- Triển khai `MG-04` Pha nước theo đơn (uGUI Cozy Wood): phiếu 2 bước có cả biểu tượng lẫn chữ, 3 nguyên liệu chọn bằng chuột hoặc bàn phím, hình ly thay đổi sau từng bước, nút Gợi ý cố định mở ngay không mất bước đã chọn, không đồng hồ đếm ngược, chọn sai xóa đơn hiện tại và cho thử lại không phạt.
- Tuân thủ tuyệt đối luật tách biệt: **thắng `MG-04` (`carryingItem = Drink`, tự lưu)** ≠ **giao ly cho `NPC-01` Vy (khép `Q-06`, mở `MEM-03`, cộng `+1` quan hệ đúng 1 lần, bật dấu vết môi trường)**.
- Bổ sung hội thoại phụ `DIA-01` sau `MEM-03` (không cộng thêm trang hay quan hệ) và cổng chuyển Chương 2 → Chương 3 (gặp `NPC-02` Anh Tuấn ở sân, cộng quan hệ một lần nếu chọn đáp quan tâm, cập nhật Chương 3 và lưu).
- Nối chuyển cảnh từ Chương 1 / Menu chính vào `Chapter2_Integration` và kiểm chứng bằng Play Mode verifier tự động.
