# Ảnh nguồn cảnh VinBus 08 qua Làng Đại học — ngoại lệ, không dùng làm mẫu

Các ảnh `*-v1.png` trong thư mục này được **vẽ bằng code** (`generate-vinbus-ride-sources.ps1`, System.Drawing: hình khối tô màu phẳng, mặt đứng chính diện, cửa sổ lặp đều), không phải tranh minh họa như các ảnh nguồn khác trong `art/previews/`. Sau khi chạy `convert_to_hibit32.ps1`, asset vẫn phẳng và lệch phong cách so với nhân vật, công trình khuôn viên và cảnh xe ven biển.

Trạng thái: giữ nguyên trong game theo quyết định của người dùng (2026-12-17). Asset liên quan:

- `src/Assets/Game/Resources/Cutscenes/VinBusRide/` — `nvh-sinh-vien`, `dh-nhan-van`, `dh-bach-khoa`, `dh-uit`, `skyline-far`, `clouds`, `roadside-trees`, `sidewalk`, `road`.
- `src/Assets/Game/Art/Campus/bus-shelter-hcmc-back.png` — trạm VinBus 08 nhìn từ phía sau.

Quy tắc:

- Không sao chép cách vẽ bằng code này cho asset mới; làm theo Bước 1 của skill [hibit-32bit-pixel-art](../../../.agents/skills/hibit-32bit-pixel-art/SKILL.md) (ảnh nguồn minh họa có chi tiết + `.prompt.txt`).
- Khi có ảnh nguồn minh họa thay thế, đặt tên `<ten-asset>-v2.png` kèm `.prompt.txt`, chạy lại `convert_to_hibit32.ps1` ghi đè đúng đường dẫn asset ở trên (giữ nguyên `.meta`), rồi chạy menu `Học Kỳ Đầu Tiên/14 - Build VinBus Ride Cutscene Art`.
