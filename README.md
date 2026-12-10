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

Project Unity hiện nằm trong thư mục `src/` (`src/Assets/`, `src/Packages/`, `src/ProjectSettings/`), dùng phiên bản ghi trong [src/ProjectSettings/ProjectVersion.txt](src/ProjectSettings/ProjectVersion.txt) (`6000.6.9f1`). Hiện tại dự án đã có bản mẫu khuôn viên nhỏ (`CampusPrototype`) để kiểm tra bộ sprite, tỉ lệ, lớp trước sau, va chạm và camera trong Play Mode; gameplay P0 đầy đủ chưa được triển khai.

### Mở và chạy thử bản mẫu khuôn viên (`CampusPrototype`)

1. Mở Unity Hub → chọn **Add project from disk** và trỏ vào thư mục `src/` bằng Unity **6000.6.9f1**.
2. Trong Project window, mở scene `Assets/Scenes/CampusPrototype.unity` (đường dẫn kho mã: [src/Assets/Scenes/CampusPrototype.unity](src/Assets/Scenes/CampusPrototype.unity)).
3. Nhấn **Play** để đi thử trong khuôn viên nhỏ:
   - `WASD` hoặc phím mũi tên: di chuyển nhân vật (tốc độ chéo bằng tốc độ thẳng, dừng ngay khi thả phím).
   - `F`: chuyển qua lại giữa camera đi theo nhân vật và góc nhìn toàn cảnh.
   - `R`: đưa nhân vật về vị trí xuất phát trước cổng.
   - `Esc`: tạm dừng / tiếp tục di chuyển.
4. Nếu cần dựng lại bố cục mặc định từ mã hoặc chạy bộ kiểm tra tự động trong Editor, dùng menu **Campus Prototype → 01 - Rebuild scene** hoặc **Campus Prototype → 02 - Verify Play Mode**.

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
