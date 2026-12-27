---
name: hibit-32bit-pixel-art
description: >-
  Generate, convert, and import 2D game assets (buildings, campus props, trees,
  seamless tiles, characters, uniforms, and NPCs) in the project's 32-bit Hi-Bit
  Pixel Art standard. Use whenever the user uploads a reference photo or asks to
  create, update, or convert any 2D world/character sprite asset for the game.
---

# Quy trình tạo Asset 32-bit Hi-Bit Pixel Art

Áp dụng cho toàn bộ tài nguyên đồ họa thế giới 2D và nhân vật trong game (*công trình, nội thất, cây cối, đồ trang trí, tilemap, nhân vật người chơi, đồng phục và NPC*).

## Nguyên tắc cốt lõi

1. **Sinh bản gốc sạch trước, chuyển sang 32-bit Hi-Bit bằng script chuẩn**:
   - Không sinh trực tiếp "fake pixel art" có hạt pixel không đều kích thước (mixels) hoặc làm mất chi tiết logo/kiến trúc.
   - Bước 1: Tạo hoặc nhận ảnh nguồn 2D minh họa nét mềm phẳng (cel-shaded) độ phân giải cao, tách nền trong suốt sạch (lưu bản nguồn xem trước trong `art/previews/`).
   - Bước 2: Chạy script [convert_to_hibit32.ps1](./scripts/convert_to_hibit32.ps1) để chuẩn hóa về đúng lưới **32-bit Hi-Bit Pixel Art**, áp cùng bảng màu nắng ấm, tách alpha cứng (`0` hoặc `255`) và viền tối đổi màu theo vùng (**Selective Tinted Outline**).
2. **Dùng chung một mật độ điểm ảnh 1:1 (No Mixels)**:
   - Toàn bộ đối tượng trong cùng cảnh chơi phải tuân theo bảng kích thước native dưới đây và dùng chung một giá trị `Pixels Per Unit (PPU)` trong Unity.
   - Không trộn sprite HD mượt với sprite pixel trong cùng không gian thế giới.
3. **Nền trong suốt cứng & viền tối hài hòa theo vật liệu**:
   - Không giữ viền bán trong suốt (semi-transparent halo).
   - Viền 1px bao ngoài lấy màu trung bình của các điểm ảnh kề nhân hệ số tối (`~0.36×`, kẹp trong vùng màu tối ấm), không dùng viền đen tuyệt đối `#000000` gây cứng hình.
4. **Phân tách rõ giữa thế giới 32-bit Hi-Bit và UI đọc chữ**:
   - Cảnh chơi 2D dùng chuẩn **32-bit Hi-Bit Pixel Art** (`Filter Mode = Point`).
   - Giao diện hộp thoại, Sổ Kỷ niệm, Menu chính và chữ tiếng Việt giữ chuẩn **HD UI (Cozy Wood + Dynamic SDF)** để dấu tiếng Việt luôn sắc nét ở mọi độ phân giải `1280×720` – `1920×1080`.

## Bảng thông số chuẩn theo loại Asset

Mọi asset trong thế giới chơi chia sẻ cùng tỉ lệ **`1 đơn vị thế giới = 48 px`** (gợi ý `Pixels Per Unit = 48` trong Unity, tương đương nhân vật cao ~1.5 đơn vị và mỗi ô gạch nền `48×48 px` = `1×1` đơn vị):

| Loại asset (`-Preset`) | Chế độ (`-Mode`) | Chiều cao / kích thước native | Số màu (`-Palette`) | Viền 1px | Độ ấm (`-Warm`) |
| --- | --- | --- | --- | --- | --- |
| Công trình lớn (`Building`) | `Sprite` | Cao `220–250 px` (tòa nhiều tầng) / `140–180 px` (căng tin, dãy thấp) | `48` | Có | `1.0` |
| Nhân vật / NPC đơn (`Character`) | `Sprite` | Cao `144–152 px` (`PPU = 96`, giữ đúng `1.6667` đơn vị thế giới) | `40` | Có | `0.7` |
| Spritesheet đi bộ 3×4 (`Character`) | `Sheet3x4` | Mỗi ô `160×160 px`, nhân vật cao `144 px`, căn chân dưới cách đáy `6 px` (`PPU = 96`) | `40` | Có | `0.7` |
| Cây lớn (`Tree`) | `Sprite` | Cao `100–116 px` | `28–30` | Có | `1.0` |
| Bụi cây / chậu cây (`Bush`) | `Sprite` | Cao `28–36 px` | `20` | Có | `1.0` |
| Đồ vật / ghế / bảng / barie (`Prop`) | `Sprite` | Cao `26–64 px` theo tỉ lệ thực so với nhân vật `72 px` | `20–24` | Có | `1.0` |
| Nền lát lặp liền mạch (`TileGrass` / `TilePaver`) | `Tile` | `48×48 px` (không viền ngoài) | `18–20` | Không | `1.0–1.2` |

## Quy trình thực hiện từng bước

### Bước 1 — Chuẩn bị ảnh nguồn (từ ảnh tham chiếu của người dùng hoặc sinh mới)

> **Bắt buộc: ảnh nguồn phải là tranh minh họa 2D có chi tiết** (góc nhìn 3/4 Top-Down hoặc mặt đứng có chiều sâu, đổ bóng cel-shading ấm, chuyển sáng tối theo mảng, chất liệu tường/mái/kính, chi tiết lẻ), cùng phong cách với `art/previews/*-v1.png` đã có và kèm tệp `<ten-asset>-v1.prompt.txt` ghi công cụ, ảnh tham chiếu và prompt (xem mẫu `art/previews/hanh-lang-vom-xanh-v1.prompt.txt`).
>
> - **Không vẽ ảnh nguồn bằng code** (System.Drawing, hình chữ nhật/bo góc/tròn tô màu phẳng, lưới cửa sổ lặp đều). Script chuyển đổi chỉ chuẩn hóa kích thước, bảng màu, viền và alpha, **không thêm chi tiết**, nên nguồn phẳng cho ra asset kiểu icon vector, lệch phong cách với nhân vật, công trình và cảnh hiện có.
> - Nếu phiên làm việc không có công cụ sinh ảnh: dừng ở bước này, soạn sẵn `.prompt.txt` (theo mẫu trên, nêu ảnh tham chiếu trong `art/references/`) và nhờ người dùng tạo ảnh nguồn rồi đặt vào `art/previews/`; sau đó mới chạy Bước 2.
> - Ngoại lệ đã biết, **không dùng làm mẫu**: `art/previews/vinbus-ride/` (cảnh VinBus 08 qua Làng Đại học) có ảnh nguồn vẽ bằng code, được giữ tạm theo quyết định của người dùng; xem `art/previews/vinbus-ride/README.md`.

- Khi người dùng gửi ảnh chụp thực tế (đồng phục, tòa nhà, hành lang, vật thể):
  1. Lưu ảnh gốc (nếu cần giữ lại để đối chiếu) vào `art/references/` (đã gitignore).
  2. Dùng công cụ sinh ảnh tạo sprite minh họa 2D góc nhìn **3/4 Top-Down** (đối với công trình/vật thể/nhân vật) hoặc **phẳng trực diện liền mạch** (đối với tile), nền trắng phẳng `#FFFFFF` hoặc nền xanh tách phông sạch, giữ đúng đặc điểm nhận diện thật (logo khoa, màu áo, kiến trúc mái/cửa).
  3. Tách nền trong suốt sạch (dùng flood-fill từ mép ngoài đối với nền trắng để không làm thủng chi tiết màu trắng bên trong như áo trắng hoặc tường kem) và lưu bản nguồn tại `art/previews/<ten-asset>-v1.png`.

### Bước 2 — Chuyển sang chuẩn 32-bit Hi-Bit Pixel Art
Chạy [convert_to_hibit32.ps1](./scripts/convert_to_hibit32.ps1) bằng Windows PowerShell:

```powershell
# 1) Công trình / đồ vật đơn lẻ
powershell -ExecutionPolicy Bypass -File ".agents/skills/hibit-32bit-pixel-art/scripts/convert_to_hibit32.ps1" `
  -InputPath "art/previews/toa-nha-dieu-hanh-v1.png" `
  -OutputPath "src/Assets/Game/Art/Environment/toa-nha-dieu-hanh-32bit.png" `
  -Mode Sprite -Preset Building `
  -PreviewOut "art/previews/toa-nha-dieu-hanh-32bit-preview.png"

# 2) Nhân vật đơn hoặc từng khung
powershell -ExecutionPolicy Bypass -File ".agents/skills/hibit-32bit-pixel-art/scripts/convert_to_hibit32.ps1" `
  -InputPath "art/previews/student-khtn-v1.png" `
  -OutputPath "src/Assets/Game/Art/Character/student-khtn-32bit.png" `
  -Mode Sprite -Preset Character

# 3) Spritesheet đi bộ 3 hàng x 4 cột (xuất từng khung down/up/side-0..3.png)
powershell -ExecutionPolicy Bypass -File ".agents/skills/hibit-32bit-pixel-art/scripts/convert_to_hibit32.ps1" `
  -InputPath "art/previews/npc-vy-sheet-v1.png" `
  -OutputPath "src/Assets/Game/Art/NPC/Vy" `
  -Mode Sheet3x4 -Preset Character

# 4) Tile nền liền mạch 48x48 px
powershell -ExecutionPolicy Bypass -File ".agents/skills/hibit-32bit-pixel-art/scripts/convert_to_hibit32.ps1" `
  -InputPath "art/previews/tile-gach-san-v1.png" `
  -OutputPath "src/Assets/Game/Art/Tiles/tile-gach-32bit.png" `
  -Mode Tile -Preset TilePaver
```

Khi cần kích thước đặc biệt ngoài preset, truyền thêm `-TargetHeight <px>`, `-Palette <n>`, `-Saturation <f>`, `-Warm <f>`.

### Bước 3 — Cấu hình Import trong Unity (bắt buộc)
Mọi texture 32-bit Hi-Bit đưa vào `src/Assets/` phải thiết lập trong `TextureImporter`:
- `textureType = TextureImporterType.Sprite`
- `filterMode = FilterMode.Point` *(tuyệt đối không để Bilinear/Trilinear làm nhòe hạt pixel)*
- `textureCompression = TextureImporterCompression.Uncompressed` *(kèm override `Standalone` dạng `RGBA32` để bản build Windows không nén DXT/BC7)*
- `mipmapEnabled = false`
- `spritePixelsPerUnit = 48f` cho gạch nền/công trình/cây/prop; **`spritePixelsPerUnit = 96f`** cho nhân vật/NPC chuẩn Hi-Bit 2× `160×160 px` *(giữ đúng chiều cao thế giới `1.6667` đơn vị)*
- Điểm neo (`spritePivot`): nhân vật và cây/công trình đặt ở **chân đáy giữa** (ví dụ `(0.5, 6f / 160f)` cho khung nhân vật `160×160 px`) để sắp thứ tự hiển thị theo trục `Y` (`sortingOrder = RoundToInt(-y * 100) * 10`).

### Bước 4 — Bố cục cảnh & bóng đổ tiếp xúc
Khi dựng cảnh chơi với asset 32-bit Hi-Bit:
- Đặt **viền bó vỉa gạch (curb trim)** tách ranh giới giữa thảm cỏ và đường/sân lát gạch.
- Đặt **bóng đổ tiếp xúc (contact shadow)** nhẹ dưới chân công trình, gốc cây, ghế đá và chân nhân vật.
- Giữ tỉ lệ vật thể hợp lý so với chiều cao nhân vật (`72 px` native).

## Kiểm chứng trực quan trước khi bàn giao

1. Đọc ảnh preview (`-PreviewOut`, phóng nguyên lần bằng `NearestNeighbor`) để xác nhận:
   - Không có pixel mờ/bán trong suốt ở mép ảnh.
   - Chi tiết nhận diện chính (mặt/mắt/kính nhân vật, màu & logo đồng phục, cửa/cột/tên công trình) vẫn rõ ràng.
   - Không có lỗi lệch mật độ điểm ảnh khi đặt nhân vật cạnh công trình và tile nền.
2. Bảo toàn tệp `.meta` tương ứng trong `src/Assets/` nếu cập nhật đè lên asset đã tồn tại.
