# Icon UI của HUD và điện thoại

Thư mục chứa nguồn của các icon UI dùng cho change `refactor-hud-phone-jobs`. Kết quả nằm trong `src/Assets/Game/UI/Common/Sprites/HudIcons/`.

| Tệp kết quả | Nguồn |
| --- | --- |
| `icon-hamburger.png` | `hamburger-source.png`: ảnh do người dùng cung cấp. Độ sáng được đổi thành alpha, mực tô `#2B211C`, cắt sát viền. |
| `icon-journal.png` | Vẽ bằng `generate-ui-icons.ps1`. |
| `app-messages.png` | Vẽ bằng `generate-ui-icons.ps1`. |
| `app-jobs.png` | Vẽ bằng `generate-ui-icons.ps1`. |
| `app-schedule.png` | Vẽ bằng `generate-ui-icons.ps1`. |
| `ui-circle.png` | Hình tròn trắng cho minimap và chân dung, vẽ bằng `generate-ui-icons.ps1`. |

## Phạm vi

- Đây là glyph UI phẳng (nút HUD, icon app trong điện thoại), không phải đồ họa thế giới game. Người dùng đã duyệt cách tự tạo cho riêng nhóm icon này.
- Quy chuẩn ảnh nguồn minh họa (`.prompt.txt`, không vẽ bằng mã) của skill `hibit-32bit-pixel-art` vẫn áp dụng cho công trình, nội thất, đồ vật, nhân vật và NPC. Không lấy các icon ở đây làm tham chiếu phong cách cho đồ họa thế giới game.
- Muốn thay icon: đặt ảnh PNG nền trong suốt cùng tên vào `HudIcons/`, rồi dựng lại scene (`Học Kỳ Đầu Tiên/18 - Rebuild exploration scenes (HUD layout)`). Mã không cần sửa.

## Tạo lại

```powershell
powershell -ExecutionPolicy Bypass -File art/previews/ui-icons/generate-ui-icons.ps1
```

Script vẽ ở 512 px rồi thu về 128 px. Unity import các icon dạng Sprite, lọc Bilinear, không nén (`HudIconAssets.EnsureImport`).
