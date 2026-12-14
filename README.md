# Học Kỳ Đầu Tiên

Game 2D top-down về một tân sinh viên miền Trung đến học tại KHTN cơ sở 2, làm quen trường và bạn bè, thu thập Kỷ niệm rồi về quê ăn Tết. Dự án sử dụng Unity/C#, hướng đến chơi đơn trên PC Windows.

Vòng lặp chính: **khám phá → trò chuyện hoặc làm hoạt động → nhận Kỷ niệm → tiếp tục học kỳ → kể chuyện cho gia đình**.

## Bắt đầu tham gia

1. Đọc [proposal.md](proposal.md) để nắm phạm vi P0 và luồng chơi.
2. Đọc [AGENTS.md](AGENTS.md) nếu làm việc qua AI hoặc coding agent.
3. Chọn nhóm chức năng trong bảng bên dưới, đọc spec của nhóm và các spec phụ thuộc.
4. Xem [openspec/changes/](openspec/changes/) để tìm change liên quan đến phần việc; đọc các artifact của change trước khi sửa.
5. Tra cứu [tài liệu game đầy đủ](Nhom13-Proposal.md) cho ngữ cảnh nội dung; dùng [openspec/decisions.md](openspec/decisions.md) để tra thông số và phụ thuộc thiết kế.

Thu thập ảnh để tạo sprite theo [checklist ảnh tham chiếu](art/checklist-anh-tham-chieu.md). Các sprite xem trước nằm trong [art/previews/](art/previews/).

Project Unity hiện nằm trong thư mục `src/` (`src/Assets/`, `src/Packages/`, `src/ProjectSettings/`), dùng phiên bản ghi trong [src/ProjectSettings/ProjectVersion.txt](src/ProjectSettings/ProjectVersion.txt) (`6000.6.9f1`). Chuẩn đồ họa 2D thống nhất cho toàn dự án là **32-bit Hi-Bit Pixel Art** (xem [.agents/rules/hibit-32bit-art-style.md](.agents/rules/hibit-32bit-art-style.md)).

### Tiến độ hiện tại và cách chạy thử bản game

Các phần đã triển khai và kiểm chứng Play Mode trên nhánh `main`:

- **Menu chính & 3 ô lưu độc lập** (`MainMenu.unity`): tạo mới / tiếp tục / ghi đè có xác nhận mặc định Hủy, xử lý ô lưu hỏng không tự xóa, cài đặt 3 kênh âm lượng (`SaveSystem`, `SettingsStorage`).
- **Tạo nhân vật** (`CharacterCreate.unity`): 96 tổ hợp ngoại hình (2 giới tính × 2 kiểu tóc × 2 kiểu mắt × 2 màu da × 6 đồng phục), nhập tên tiếng Việt và chọn quê (Bình Định / Quảng Ngãi).
- **Hội thoại, Quan hệ & Sổ Kỷ niệm 32-bit**: `DialogueRunner` (typewriter, lựa chọn, chân dung nhân vật), `MemoryJournalUI` (`Tab`, 9 trang `MEM-01..09`), `MemoryToastUI`, 2 NPC chính (`NPC-01` Vy và `NPC-02` Anh Tuấn).
- **Chương 1 — Ngày đầu trên toàn khuôn viên Đông Hòa** (`Chapter1_FirstDay.unity`):
  - Bản đồ khuôn viên KHTN cơ sở 2 (Đông Hòa) dựng bằng `CampusSceneBuilder.PopulateDongHoaCampusWorld`, đặt `NPC-01` Vy gần cổng và `NPC-02` Anh Tuấn tại Căn-tin.
  - **Điện thoại sinh viên (`[P]`)** góc dưới phải có chấm đỏ thông báo tin nhắn Mẹ (`FAM-01`) và tab **Lịch học KHTN** (`B204 — Tầng 2, Tòa B`).
  - **Minimap trực tiếp** góc dưới trái hiển thị vị trí người chơi, mục tiêu nhiệm vụ và tầng hiện tại.
  - **Tòa B 3 tầng** (`B101–B104`, `B201–B204`, `B301–B304`) nối bằng cầu thang lên/xuống, ban công nhìn ra khuôn viên và nút Gợi ý `MG-03`.
  - **Lớp B204**: Giảng viên đứng trên bục gỗ cạnh bảng xanh, Vy ngồi dãy bàn đầu, 4×3 (12) bàn học, máy lạnh, màn chiếu, hội thoại chào lớp mới và vết phấn `"Chào lớp mới!"`.
  - Cổng chuyển Chương 1 → Chương 2 (`Q-01` + `Q-02`) và lưu/tải đa ô lưu không lặp thưởng.
- **Chương 2 — Hòa nhập (`Chapter2_Integration.unity`, `AREA-06`)**:
  - Công trình **Quán nước & Khu sinh hoạt CLB (`AREA-06`)** 32-bit Hi-Bit đặt ngay bên trái Căn-tin trên khuôn viên Đông Hòa, kèm nội thất CLB ấm cúng (quầy pha nước, 3 bàn CLB, bảng phấn menu, bảng thông báo CLB, Vy + 2 thành viên CLB Khoa & Thảo).
  - **Minigame `MG-04` (Pha nước theo đơn)**: 5 nguyên liệu × 2 ly nối tiếp (Trà đào đá cho Vy + Trà sữa đào cho CLB) + bước **Khuấy đều (3 nhịp)**, không đếm ngược, nút Gợi ý giữ nguyên tiến độ, tách biệt chặt **thắng `MG-04` (nhân vật cầm ly nước thật ngoài thế giới + huy hiệu HUD, tự lưu)** ↔ **giao ly cho Vy (`Q-06_DONE`, `MEM-03`, `+1` quan hệ, dấu vết môi trường tờ sinh hoạt + ly nước)**.
  - Hội thoại phụ **`DIA-01`** sau `MEM-03` và cổng chuyển Chương 2 → Chương 3 (gặp `NPC-02` Anh Tuấn ở sân).

#### Mở và chạy thử trong Unity

1. Kéo bản mới nhất từ `main` và mở thư mục `src/` bằng Unity **6000.6.9f1**:
   ```powershell
   git fetch origin
   git checkout main
   git pull origin main
   ```
2. Để đi trọn luồng từ đầu, mở [src/Assets/Game/Scenes/MainMenu.unity](src/Assets/Game/Scenes/MainMenu.unity) và nhấn **Play** (hoặc mở thẳng [src/Assets/Game/Scenes/Chapter1_FirstDay.unity](src/Assets/Game/Scenes/Chapter1_FirstDay.unity) để thử ngay Chương 1).
3. Menu Editor hỗ trợ rebuild scene và kiểm thử nhanh:
   - `Học Kỳ Đầu Tiên → 01 - Build Character Create & Playground`
   - `Học Kỳ Đầu Tiên → 02 - Build Main Menu Scene`
   - `Học Kỳ Đầu Tiên → 03 - Build Chapter 1 Scene`
   - `Học Kỳ Đầu Tiên → 04 - Build Chapter 2 Scene`
   - `Học Kỳ Đầu Tiên → Verify ...` (chạy từng bộ kiểm thử Play Mode tự động).

#### Hướng dẫn tiếp nối cho thành viên cùng nhóm

1. Tạo nhánh riêng từ `main` trước khi làm phần tiếp theo (ví dụ Chương 2–5, Thư viện `MG-01`, Căn-tin `MG-02`, nhánh quê Quảng Ngãi):
   ```powershell
   git checkout -b feat/<ten-phan-viec>
   ```
2. Tái sử dụng các hệ thống dùng chung hiện có trong `src/Assets/Game/` (`SaveSystem`, `GameSession`, `DialogueRunner`, `MemoryJournalUI`, `PhoneOverlayUI`, `CampusMinimapHud`, `ExplorationUiBuilder`, `CampusSceneBuilder.PopulateDongHoaCampusWorld`) và tổ chức scene/script mới trong thư mục riêng (ví dụ `src/Assets/Game/Chapter2/`) để hạn chế xung đột trực tiếp với `Chapter1_FirstDay.unity`.
3. Mọi sprite/UI 2D mới cần tuân thủ chuẩn **32-bit Hi-Bit Pixel Art** tại [.agents/rules/hibit-32bit-art-style.md](.agents/rules/hibit-32bit-art-style.md) và giữ đủ file `.meta` khi commit.

### Bản mẫu khuôn viên nhỏ (`CampusPrototype`)

Scene mẫu cũ vẫn được giữ tại [src/Assets/Scenes/CampusPrototype.unity](src/Assets/Scenes/CampusPrototype.unity) (menu **Campus Prototype → 01 - Rebuild scene** / **02 - Verify Play Mode**) để tham chiếu nhanh bố cục sprite và camera.

## Cấu trúc kho mã

```text
.
├── AGENTS.md                  Hướng dẫn làm việc cho AI
├── README.md                  Hướng dẫn tham gia dự án
├── proposal.md                Tổng quan game và phạm vi P0
├── Nhom13-Proposal.md          Tài liệu thiết kế game đầy đủ
├── .agents/skills/             Các workflow OpenSpec cho AI
├── art/                        Ảnh tham chiếu và sprite xem trước nguồn
├── src/                        Project Unity (Assets/, Packages/, ProjectSettings/)
└── openspec/
    ├── config.yaml            Schema, ngôn ngữ và quy tắc artifact
    ├── README.md              Chỉ mục và hướng dẫn tài liệu OpenSpec
    ├── decisions.md           Tham số và phụ thuộc thiết kế
    ├── specs/
    │   └── <capability>/
    │       └── spec.md        Yêu cầu và tình huống kiểm chứng
    └── changes/
        ├── create-campus-prototype/  Bản mẫu khuôn viên nhỏ trong Unity
        └── archive/           Lịch sử các change đã hoàn tất
```

## Phạm vi P0

- Năm chương từ Ngày đầu đến Về quê.
- Ngoại thất toàn khuôn viên được giản lược, sáu địa điểm hoạt động, nội thất phục vụ gameplay.
- Hai NPC chính; bốn minigame, gồm ba bắt buộc và một tùy chọn; chín trang Kỷ niệm.
- Hai nhánh quê Bình Định và Quảng Ngãi; mỗi lượt chọn một nhánh.
- Ba ô lưu độc lập, bản đồ trường tĩnh, âm thanh và ánh sáng theo cảnh.
- Một hướng kết đoàn tụ; ba Kỷ niệm học kỳ được chọn tạo nội dung kể cho gia đình.

Chi tiết luật và giới hạn phạm vi nằm trong [proposal.md](proposal.md) và các specs.

## Chọn tài liệu theo phần việc

| Phần việc | Spec |
| --- | --- |
| Tạo nhân vật, ngoại hình, chọn quê | [player-character](openspec/specs/player-character/spec.md) |
| Khuôn viên, đi lại, tương tác, bản đồ | [world-exploration](openspec/specs/world-exploration/spec.md) |
| Chương, nhiệm vụ, tiến trình | [story-progression](openspec/specs/story-progression/spec.md) |
| NPC, hội thoại, quan hệ | [dialogue-relationships](openspec/specs/dialogue-relationships/spec.md) |
| Bốn hoạt động và gợi ý | [minigames](openspec/specs/minigames/spec.md) |
| Trang Kỷ niệm và sổ | [memory-journal](openspec/specs/memory-journal/spec.md) |
| Hai quê và cảnh kể chuyện cuối | [homecoming-ending](openspec/specs/homecoming-ending/spec.md) |
| Ba ô lưu và khôi phục tiến độ | [save-slots](openspec/specs/save-slots/spec.md) |
| UI, đầu vào, hình/âm, ánh sáng, build | [presentation-interface](openspec/specs/presentation-interface/spec.md) |

Specs mô tả hành vi và điều kiện kiểm chứng. Để xác định một tính năng đã hoạt động, đối chiếu thêm mã nguồn, tasks của change và kết quả kiểm thử trên build.

## OpenSpec dùng để làm gì?

OpenSpec tổ chức yêu cầu và công việc theo từng **change**: một đơn vị thay đổi có phạm vi cụ thể. Tài liệu yêu cầu dùng chung nằm trong `openspec/specs/`; phần thêm, sửa hoặc xóa yêu cầu của một change nằm trong `openspec/changes/<change-name>/specs/`.

Cấu trúc một change theo schema `spec-driven`:

```text
openspec/changes/<change-name>/
├── .openspec.yaml              Metadata của change
├── proposal.md                 Mục tiêu và phạm vi thay đổi
├── design.md                   Kiến trúc và cách triển khai, khi cần
├── tasks.md                    Danh sách công việc và kiểm chứng
└── specs/
    └── <capability>/
        └── spec.md             Yêu cầu thêm/sửa/xóa so với specs chung
```

`proposal.md` ở gốc mô tả toàn game; `proposal.md` trong một change mô tả riêng phần việc đó. `design.md` chứa cách triển khai kỹ thuật; `spec.md` chứa hành vi cần đạt. Trong spec, mỗi `Requirement` có các `Scenario` theo `WHEN`/`THEN` để kiểm chứng.

Luồng làm việc: làm rõ phạm vi → lập artifact → rà soát → triển khai tasks → kiểm chứng → archive. Archive hợp nhất cập nhật yêu cầu vào specs chung và lưu change vào `openspec/changes/archive/`.

## Dùng với AI

Các skill nằm trong [.agents/skills/](.agents/skills/). Có thể yêu cầu công việc bằng ngôn ngữ tự nhiên hoặc gọi skill theo tên:

| Skill | Công dụng |
| --- | --- |
| `openspec` | Điểm bắt đầu, hướng dẫn chọn workflow |
| `openspec-explore` | Phân tích cơ chế, yêu cầu và cách tiếp cận |
| `openspec-propose` | Tạo bộ artifact cho một change |
| `openspec-update-change` | Cập nhật các artifact của change |
| `openspec-apply-change` | Triển khai các tasks của change |
| `openspec-sync-specs` | Đồng bộ cập nhật vào specs chung |
| `openspec-archive-change` | Lưu trữ change sau khi hoàn tất |

Ví dụ yêu cầu: “Đọc AGENTS.md và spec memory-journal, phân tích phần việc mở sổ Kỷ niệm bằng Tab.” Khi giao triển khai, nêu rõ change và phần việc cần thực hiện.

## Lệnh tra cứu và kiểm tra

Dùng Node.js từ 22.20.0 trở lên và npm. Các lệnh sau chạy OpenSpec 2.3.0 qua `npx`, không yêu cầu cài CLI toàn cục; lần đầu cần kết nối tới npm.

```powershell
# Xem các change đang hoạt động
npx --yes --package @fission-ai/openspec@2.3.0 openspec list

# Xem danh sách specs
npx --yes --package @fission-ai/openspec@2.3.0 openspec list --specs

# Kiểm tra cấu trúc tài liệu
npx --yes --package @fission-ai/openspec@2.3.0 openspec validate --all --strict --no-interactive
```

Validation kiểm tra định dạng tài liệu. Kiểm thử gameplay, lưu/tải, UI và build Windows được thực hiện theo phần việc và các scenario liên quan.

Tài liệu công cụ: [OpenSpec](https://github.com/Fission-AI/OpenSpec), [workflow spec-driven](https://github.com/Fission-AI/OpenSpec/blob/main/docs-lab/reference/schemas/spec-driven/index.md).
