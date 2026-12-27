---
description: Quy chuẩn mỹ thuật 32-bit Hi-Bit Pixel Art cho toàn bộ tài nguyên thế giới 2D và nhân vật trong game Học Kỳ Đầu Tiên.
---

# Quy chuẩn thiết kế mỹ thuật — 32-bit Hi-Bit Pixel Art

Áp dụng mỗi khi tạo mới, cập nhật hoặc chuyển đổi bất kỳ tài nguyên hình ảnh 2D nào cho cảnh chơi (*công trình, nội thất, cây cối, đồ vật, tilemap, nhân vật người chơi, đồng phục và NPC*).

## Quy tắc bắt buộc

1. **Phong cách & mật độ điểm ảnh thống nhất (32-bit Hi-Bit, không mixels)**:
   - Thế giới 2D sử dụng phong cách **3/4 Top-Down 32-bit Hi-Bit Pixel Art** với tỉ lệ chuẩn thế giới `48 px = 1 đơn vị thế giới` (`Pixels Per Unit = 48`).
   - Kích thước native chuẩn: **nhân vật người chơi và NPC (`Art/Character/`, `Art/NPC/`)** dùng chuẩn Hi-Bit 2× **`160×160 px` tại `PPU = 96`** (thân cao `144–152 px`, chân cách đáy `6 px`, `pivot = (0.5, 6/160)` — giữ đúng `1.6667` đơn vị thế giới); icon ngoại hình `96×96 px`; tile nền liền mạch `48×48 px`, cây lớn `100–116 px`, bụi cây/đồ vật `26–64 px`, công trình lớn `220–250 px` (tòa nhiều tầng) hoặc `140–180 px` (dãy thấp).
   - Không trộn sprite HD nét trơn với sprite pixel art trong cùng cảnh thế giới.

2. **Quy trình 2 bước bắt buộc (Nguồn HD sạch → Script 32-bit Hi-Bit)**:
   - Đọc và thực hiện đúng quy trình trong skill [hibit-32bit-pixel-art](../skills/hibit-32bit-pixel-art/SKILL.md).
   - Luôn tạo/giữ ảnh nguồn 2D minh họa cel-shaded có chi tiết (khối 3/4, đổ bóng theo mảng, chất liệu), tách nền sạch, tại `art/previews/` kèm `<ten-asset>-v1.prompt.txt`; ảnh nguồn đến từ công cụ sinh ảnh hoặc do người dùng cung cấp, **không vẽ bằng code/hình khối tô phẳng** (System.Drawing, primitive). Sau đó chạy `.agents/skills/hibit-32bit-pixel-art/scripts/convert_to_hibit32.ps1` để xuất asset 32-bit Hi-Bit đưa vào `src/Assets/`.
   - Mọi asset thế giới phải dùng chung bảng màu nắng ấm (Warm Color Grading), alpha cứng (`0` hoặc `255`), bảng màu lượng tử gọn theo loại asset và **viền 1px tối đổi màu theo vùng** (không dùng viền đen `#000000` cứng và không để viền mờ bán trong suốt).

3. **Thiết lập Unity TextureImporter & Bố cục cảnh**:
   - Toàn bộ sprite/tile thế giới trong `src/Assets/` đặt `Filter Mode = Point`, `Compression = None (Uncompressed)` (kèm override nền tảng `Standalone` với `RGBA32`), `Mip Maps = false`, `Pixels Per Unit = 48` cho môi trường/công trình/prop, **`Pixels Per Unit = 96`** cho nhân vật/NPC chuẩn `160×160 px` (riêng bộ khung 9-slice Cozy Wood UI đặt `PPU = 33.3333` để phóng sắc nét trên màn `1440×900`).
   - Nhân vật, cây và công trình đặt pivot ở chân đáy giữa để sắp xếp độ sâu theo trục `Y`.
   - Cảnh chơi luôn có viền bó vỉa gạch ngăn cách giữa cỏ và lối đi, kèm bóng đổ tiếp xúc dưới chân công trình, gốc cây, đồ vật và nhân vật.

4. **Thống nhất 32-bit Hi-Bit cho cả UI & Thế giới, giữ chữ tiếng Việt Dynamic SDF**:
   - Toàn bộ khung bảng gỗ Cozy Wood, nút bấm, thẻ chọn, biểu tượng, chân dung NPC và tranh Kỷ niệm đồng bộ chuẩn **32-bit Hi-Bit Pixel Art** (`Filter Mode = Point`, `Uncompressed`, viền 9-slice sắc nét).
   - Văn bản tiếng Việt (Menu chính, Tạo nhân vật, Hộp thoại, Sổ Kỷ niệm, HUD) giữ chuẩn **TextMeshPro Dynamic SDF (`Baloo 2` + `Be Vietnam Pro`)** để dấu tiếng Việt luôn đọc sắc nét ở `1280×720` – `1920×1080`.
