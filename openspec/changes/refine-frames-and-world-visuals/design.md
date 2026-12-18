## Decisions

- **D1 – Một bộ khung dùng chung.** `CozyFrameBuilder` dựng nhãn [E] và hộp chọn từ `ThinWoodPanel`; khung co giãn theo nội dung nên chữ không tràn. Chữ sáng trên nền xám.
- **D2 – Nhãn ngắn.** `InteractionDetector.DisplayLabel` bỏ gợi ý phím và mã khu; nhãn không liệt kê điểm đến hay mã nhiệm vụ.
- **D3 – Mũi tên là ảnh UI** thay cho sprite tam giác sinh bằng mã.
- **D4 – Cây lay bằng shader**, gốc đứng yên, mỗi cây lệch pha; lá và cánh phượng là hạt nhỏ. Không dùng bộ khung hình cho từng cây.
- **D5 – Nền chỉ đổi phần nhìn.** Giữ bố cục và va chạm hiện có.
