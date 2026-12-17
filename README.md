# Học Kỳ Đầu Tiên

Game 2D top-down về một tân sinh viên miền Trung đến học tại KHTN Cơ sở 2 Đông Hòa, làm quen trường và bạn bè, xoay xở qua học kỳ rồi về quê. Dự án sử dụng Unity/C#, hướng đến chơi đơn trên PC Windows.

Milestone hiện hành gồm **Giai đoạn 1 — Nhập học & Làm quen** và **Giai đoạn 2 — Vòng lặp Sinh tồn & Cày cuốc** theo [kế hoạch GĐ1–GĐ2](docs/ke-hoach-gd1-gd2-2-nguoi.md). GĐ3–GĐ5 (Gacha, ba khu vực cấm, thi boss, ba ending mới) thuộc giai đoạn sau.

Vòng lặp chính: **khám phá → trò chuyện hoặc làm nhiệm vụ → nhận Kỷ niệm/chỉ số → tiếp tục học kỳ**.

## Bắt đầu tham gia

1. Đọc [kế hoạch GĐ1–GĐ2](docs/ke-hoach-gd1-gd2-2-nguoi.md) để nắm phạm vi milestone đang làm.
2. Đọc [AGENTS.md](AGENTS.md) nếu làm việc qua AI hoặc coding agent.
3. Đọc [openspec/README.md](openspec/README.md), chọn capability trong bảng bên dưới và đọc spec liên quan cùng các spec phụ thuộc.
4. Xem [openspec/changes/](openspec/changes/) để tìm change liên quan; đọc `proposal.md`, `design.md`, `tasks.md` và delta spec trước khi sửa.
5. Tra [new-proposal.md](new-proposal.md) cho bối cảnh 5 giai đoạn và [openspec/decisions.md](openspec/decisions.md) cho thông số đã chốt tạm.

Thu thập ảnh để tạo sprite theo [checklist ảnh tham chiếu](art/checklist-anh-tham-chieu.md). Các sprite xem trước nằm trong [art/previews/](art/previews/).

Project Unity nằm trong thư mục `src/` (`src/Assets/`, `src/Packages/`, `src/ProjectSettings/`), dùng phiên bản ghi trong [src/ProjectSettings/ProjectVersion.txt](src/ProjectSettings/ProjectVersion.txt) (`6000.6.9f1`). Chuẩn đồ họa 2D thống nhất là **32-bit Hi-Bit Pixel Art** (xem [.agents/rules/hibit-32bit-art-style.md](.agents/rules/hibit-32bit-art-style.md)).

### Tiến độ hiện tại và cách chạy thử

Các phần đã triển khai và kiểm chứng Play Mode:

- **Menu chính & 3 ô lưu độc lập** (`MainMenu.unity`): tạo mới / tiếp tục / ghi đè có xác nhận mặc định Hủy, xử lý ô lưu hỏng không tự xóa, cài đặt 3 kênh âm lượng (`SaveSystem`, `SettingsStorage`).
- **Tạo nhân vật** (`CharacterCreate.unity`): 96 tổ hợp ngoại hình (2 giới tính × 2 kiểu tóc × 2 kiểu mắt × 2 màu da × 6 đồng phục), nhập tên tiếng Việt và chọn quê (Bình Định / Quảng Ngãi).
- **Hội thoại, Quan hệ & Sổ Kỷ niệm 32-bit**: `DialogueRunner` (typewriter, lựa chọn, chân dung), `MemoryJournalUI` (`Tab`, 9 trang `MEM-01..09`), `MemoryToastUI`, 2 NPC chính (`NPC-01` Vy, `NPC-02` Anh Tuấn).
- **Giai đoạn 1 — Nhập học & Làm quen**:
  - Bến xe Miền Đông → chuyến xe ven biển → Xóm trọ Làng Đại học Thủ Đức (P.204) → VinBus tuyến 08 → Cổng KHTN Cơ sở 2.
  - Nhận **Thẻ sinh viên nhựa** tại Tòa Điều Hành cạnh cổng trường; sau đó làm nhiệm vụ **"Tìm phòng học & Buổi học đầu tiên"**: vào Tòa B, lên Tầng 2, chọn đúng lớp `B204` (`MG-03`).
  - Trong buổi học đầu tiên, Vy giới thiệu lần lượt **bốn chỉ số HUD** (Xu, Thể lực, Tinh thần, Kiến thức) bằng spotlight; hoàn tất ghi `Q-01`, `MEM-01`, `STORY_FIRST_LESSON`.
  - Làm quen tùy chọn: Vy (`Q-02`/`MEM-02`), Anh Tuấn (`MEM-04`); Cô chủ trọ mở phòng P.204.
  - **Điện thoại sinh viên (`P`)** có tin nhắn Mẹ (`FAM-01`) ngày đầu và tab **Lịch học KHTN** (`B204 — Tầng 2, Tòa B`); **minimap** góc dưới trái chỉ vị trí, tầng và mục tiêu dẫn nhập/nhiệm vụ.
  - Thẻ tiêu đề, độc thoại nội tâm, bay camera giới thiệu khuôn viên và dấu chỉ dẫn tạm (`StoryDirector`); mọi mốc lưu theo ô và không phát lại.
- **Giai đoạn 2 — Vòng lặp Sinh tồn & Cày cuốc**:
  - Ngày game 12 phút thực chia ba ca **Sáng / Chiều / Đêm**; HUD hiển thị Xu, Thể lực, Tinh thần, Kiến thức, ngày/ca và Thẻ sinh viên.
  - Trạng thái **Kiệt sức** (hết Thể lực) và **Overthinking** (hết Tinh thần); ăn Căn-tin, uống trà đá, ngủ trọ để hồi phục.
  - **12 nhiệm vụ lặp lại** `RQ-01..RQ-12` thuộc ba nhóm cơ chế (Timing & Rhythm, Physics & Movement, Management & Puzzle), có cooldown và thưởng chỉ số theo ô lưu.
  - Địa điểm hoạt động: Căn-tin, Thư viện, Hồ trung tâm/Công viên, Bãi giữ xe, phòng trọ và quán trà đá.

#### Mở và chạy thử trong Unity

1. Kéo bản mới nhất và mở thư mục `src/` bằng Unity **6000.6.9f1**:
   ```powershell
   git fetch origin
   git checkout main
   git pull origin main
   ```
2. Để đi trọn luồng từ đầu, mở [src/Assets/Game/Scenes/MainMenu.unity](src/Assets/Game/Scenes/MainMenu.unity) và nhấn **Play** (hoặc mở thẳng [src/Assets/Game/Scenes/Chapter1_FirstDay.unity](src/Assets/Game/Scenes/Chapter1_FirstDay.unity) để thử nhanh phần trường).
3. Menu Editor hỗ trợ rebuild scene và kiểm thử nhanh:
   - `Học Kỳ Đầu Tiên → 01 - Build Character Create & Playground`
   - `Học Kỳ Đầu Tiên → 02 - Build Main Menu Scene`
   - `Học Kỳ Đầu Tiên → 03 - Build Chapter 1 Scene`
   - `Học Kỳ Đầu Tiên → Verify ...` (chạy từng bộ kiểm thử Play Mode tự động, gồm `13 - Verify Story Director & Onboarding`).

#### Hướng dẫn tiếp nối cho thành viên cùng nhóm

1. Tạo nhánh riêng từ `main` trước khi làm phần tiếp theo (ví dụ GĐ3 Gacha/trang bị, GĐ4 ba khu vực cấm, GĐ5 thi boss và ba ending):
   ```powershell
   git checkout -b feat/<ten-phan-viec>
   ```
2. Tái sử dụng các hệ thống dùng chung trong `src/Assets/Game/` (`SaveSystem`, `GameSession`, `DialogueRunner`, `MemoryJournalUI`, `PhoneOverlayUI`, `CampusMinimapHud`, `ExplorationUiBuilder`, `CampusSceneBuilder.PopulateDongHoaCampusWorld`, `RepeatableQuestManager`) và tổ chức scene/script mới trong thư mục riêng để hạn chế xung đột với `Chapter1_FirstDay.unity`.
3. Mọi sprite/UI 2D mới cần tuân thủ chuẩn **32-bit Hi-Bit Pixel Art** tại [.agents/rules/hibit-32bit-art-style.md](.agents/rules/hibit-32bit-art-style.md) và giữ đủ file `.meta` khi commit.
4. Không dựng lại nội dung Chương 2 Hòa nhập cũ (`AREA-06`, `Q-06`, `MG-04`, `DIA-01`, `Chapter2_Integration`, cổng chương). Thư mục `src/Assets/Game/Art/Chapter2/` chỉ còn dùng cho tài nguyên căn tin/trà đá GĐ2.

### Bản mẫu khuôn viên nhỏ (`CampusPrototype`)

Scene mẫu cũ vẫn được giữ tại [src/Assets/Scenes/CampusPrototype.unity](src/Assets/Scenes/CampusPrototype.unity) (menu **Campus Prototype → 01 - Rebuild scene** / **02 - Verify Play Mode**) để tham chiếu nhanh bố cục sprite và camera.

## Cấu trúc kho mã

```text
.
├── AGENTS.md                  Hướng dẫn làm việc cho AI
├── README.md                  Hướng dẫn tham gia dự án
├── new-proposal.md            GDD 5 giai đoạn (bối cảnh đầy đủ)
├── docs/
│   └── ke-hoach-gd1-gd2-2-nguoi.md   Kế hoạch hiện hành GĐ1–GĐ2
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
        ├── add-story-director-onboarding/  Dẫn nhập GĐ1 + gỡ Chương 2 cũ
        ├── add-chapter1-first-day/         Nền Chương 1/Ngày đầu
        ├── add-character-creation/         Tạo nhân vật
        ├── add-exploration-dialogue-journal/  Khám phá, thoại, sổ
        ├── add-save-slots-and-menu/        Menu và 3 ô lưu
        └── archive/           Lịch sử các change đã hoàn tất
```

## Phạm vi milestone GĐ1–GĐ2

- **GĐ1**: Bến xe → Xóm trọ → tuyến buýt 08 → Cổng KHTN Cơ sở 2 nhận Thẻ sinh viên → Tòa B/`B204` "Tìm phòng học & Buổi học đầu tiên" + bốn chỉ số HUD.
- **GĐ2**: ngày 12 phút/3 ca, 4 chỉ số lõi, Kiệt sức/Overthinking, 12 nhiệm vụ lặp lại `RQ-01..12`, Căn-tin/Thư viện/Hồ trung tâm/Bãi giữ xe/phòng trọ/trà đá.
- Hai nhánh quê Bình Định và Quảng Ngãi; mỗi lượt chọn một nhánh.
- Ba ô lưu độc lập, minimap, bản đồ trường tĩnh, âm thanh và ánh sáng theo cảnh.
- Chín trang Kỷ niệm `MEM-01..09`; trong GĐ1–GĐ2 đã gán `MEM-01`, `MEM-02`, `MEM-04`; các trang còn lại chờ giai đoạn sau.
- **GĐ3–GĐ5** (Gacha, ba khu vực cấm, thi boss, ba ending mới với ba Kỷ niệm người chơi chọn) chưa triển khai.

Chi tiết luật và giới hạn phạm vi nằm trong [openspec/specs/](openspec/specs/) và [openspec/decisions.md](openspec/decisions.md).

## Tài liệu cũ / không còn là nguồn chuẩn

Các tài liệu sau được giữ để tra cứu lịch sử, **không dùng làm hợp đồng triển khai** cho milestone GĐ1–GĐ2 vì mô tả mô hình 5 chương, cổng chương, `Q-03..Q-08`, `MG-01/02/04`, `DIA-01`, `AREA-06/07/08` hoặc Chương 2 Hòa nhập đã bị thay thế/tháo bỏ:

- [proposal.md](proposal.md) và [Nhom13-Proposal.md](Nhom13-Proposal.md): baseline P0 ban đầu.
- [docs/ke-hoach-chia-viec-2-nguoi.md](docs/ke-hoach-chia-viec-2-nguoi.md): kế hoạch chia việc trước khi hợp nhất.
- Nội dung Chương 2 Hòa nhập trong lịch sử git (change `add-chapter2-integration` đã xoá): `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, `MEM-03` nguồn CLB cũ, tin Mẹ mở Chương 2/3.

Khi tài liệu cũ mâu thuẫn với [kế hoạch GĐ1–GĐ2](docs/ke-hoach-gd1-gd2-2-nguoi.md) hoặc spec hiện hành, ưu tiên kế hoạch/spec hiện hành và ghi nhận thay vì tự chọn theo tài liệu cũ.

## Chọn tài liệu theo phần việc

| Phần việc | Spec |
| --- | --- |
| Tạo nhân vật, ngoại hình, chọn quê | [player-character](openspec/specs/player-character/spec.md) |
| Bến xe, Xóm trọ, khuôn viên, Tòa B/`B204`, bản đồ | [world-exploration](openspec/specs/world-exploration/spec.md) |
| Tiến trình GĐ1–GĐ2, 12 nhiệm vụ, 4 chỉ số, chu kỳ ngày | [story-progression](openspec/specs/story-progression/spec.md) |
| NPC, hội thoại, quan hệ, hướng dẫn HUD ở `B204` | [dialogue-relationships](openspec/specs/dialogue-relationships/spec.md) |
| `MG-03` và 12 nhiệm vụ lặp lại, gợi ý | [minigames](openspec/specs/minigames/spec.md) |
| Trang Kỷ niệm và sổ | [memory-journal](openspec/specs/memory-journal/spec.md) |
| Hai quê và khung kết thúc GĐ5 | [homecoming-ending](openspec/specs/homecoming-ending/spec.md) |
| Ba ô lưu và khôi phục tiến độ | [save-slots](openspec/specs/save-slots/spec.md) |
| UI, đầu vào, HUD, hình/âm, build | [presentation-interface](openspec/specs/presentation-interface/spec.md) |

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

`proposal.md` ở gốc là tài liệu cũ; `proposal.md` trong một change mô tả riêng phần việc đó. `design.md` chứa cách triển khai kỹ thuật; `spec.md` chứa hành vi cần đạt. Trong spec, mỗi `Requirement` có các `Scenario` theo `WHEN`/`THEN` để kiểm chứng.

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
