# Hướng dẫn làm việc cho AI

Áp dụng cho toàn bộ kho mã. Đọc hướng dẫn bổ sung trong thư mục đang làm việc nếu có.

## Đọc trước khi sửa

1. Đọc [README.md](README.md), [proposal.md](proposal.md), [openspec/config.yaml](openspec/config.yaml) và [openspec/README.md](openspec/README.md).
2. Đọc `spec.md` liên quan trong [openspec/specs/](openspec/specs/) và mục tương ứng trong [openspec/decisions.md](openspec/decisions.md).
3. Nếu công việc thuộc một change, đọc `proposal.md`, `specs/`, `design.md`, `tasks.md` trong `openspec/changes/<change-name>/` trước khi thao tác.
4. Tra [Nhom13-Proposal.md](Nhom13-Proposal.md) khi cần ngữ cảnh/luật chi tiết. Đọc thêm mã và tài liệu kiến trúc liên quan đến phần sửa.

`design.md` là tài liệu kiến trúc kỹ thuật của change. Không suy ra kiến trúc từ tên capability hoặc sơ đồ gameplay. Khi sửa hệ thống dùng chung, đọc cả spec phụ thuộc.

## Phạm vi sản phẩm (P0)

- Unity/C#, game 2D top-down, chơi đơn trên PC Windows.
- 5 chương; ngoại thất khuôn viên KHTN cơ sở 2 (giản lược), 6 địa điểm hoạt động, nội thất phục vụ gameplay.
- 2 NPC chính; 4 minigame (3 bắt buộc, 1 tùy chọn); 9 trang Kỷ niệm.
- Cả Bình Định và Quảng Ngãi thuộc P0; mỗi lượt đi một quê. 3 ô lưu độc lập; một hướng kết đoàn tụ với 3 Kỷ niệm học kỳ do người chơi chọn.
- Không có chiến đấu, game over hoặc đồng hồ đếm ngược trong minigame. Nội dung phụ không chặn đường chính.

Đối chiếu luật cụ thể với spec tương ứng; chỉ đổi phạm vi khi yêu cầu công việc bao gồm thay đổi đó. Giữ ổn định mã `Q`, `MG`, `MEM`, `DIA`, `AREA`, `NPC`, `MEC` giữa tài liệu, nội dung và dữ liệu lưu.

## OpenSpec

- Dùng skill [openspec](.agents/skills/openspec/SKILL.md) làm điểm bắt đầu; đọc skill chuyên biệt trước workflow tương ứng.
- `openspec/specs/<capability>/spec.md` là hợp đồng hành vi chung. `openspec/changes/<change-name>/` chứa phạm vi, delta spec (`ADDED`/`MODIFIED`/`REMOVED`), design và tasks của change.
- Khi cập nhật yêu cầu, giữ nguyên requirement/scenario liên quan theo schema. Khi triển khai, làm theo `design.md` và `tasks.md`; chỉ đánh dấu task hoàn thành sau khi thực hiện và kiểm chứng.
- Đồng bộ specs và archive theo workflow OpenSpec. Spec tồn tại không đồng nghĩa tính năng đã có trong build.
- Sửa câu chữ/liên kết/định dạng không ảnh hưởng hành vi có thể làm trực tiếp trong phạm vi yêu cầu.

## Cấu trúc và lệnh thực tế

- Project Unity nằm trong `src/` (`src/Assets/`, `src/Packages/`, `src/ProjectSettings/`). Mở `src/` bằng Unity **6000.6.9f1** (`src/ProjectSettings/ProjectVersion.txt`).
- Scene mẫu hiện có: `src/Assets/Scenes/CampusPrototype.unity`. Mã mẫu nằm ở `src/Assets/CampusPrototype/{Editor,Runtime}/`.
- Menu Editor (scene mẫu): `Campus Prototype → 01 - Rebuild scene`, `Campus Prototype → 02 - Verify Play Mode`.
- `src/` có thể sinh `.slnx`/`.csproj` và thư mục Unity (`Library/`, `Logs/`, `UserSettings/`...); các thứ này bị gitignore, không commit. `art/references/` cũng bị gitignore (ảnh tham chiếu local).
- Không có CI/workflow hay test runner CLI cho gameplay. Kiểm thử gameplay/UI/lưu-tải/build Windows thực hiện thủ công theo scenario trong Unity.

Lệnh OpenSpec (Node.js >= 22.20.0, chạy qua `npx`, lần đầu cần mạng tới npm):

```powershell
npx --yes --package @fission-ai/openspec@2.3.0 openspec list
npx --yes --package @fission-ai/openspec@2.3.0 openspec list --specs
npx --yes --package @fission-ai/openspec@2.3.0 openspec validate --all --strict --no-interactive
```

`openspec validate` chỉ kiểm tra cấu trúc tài liệu, không thay cho kiểm thử game hay xác nhận quyết định thiết kế đang mở.

## Nguyên tắc triển khai

- Đối chiếu yêu cầu với tài liệu và mã hiện có trước khi sửa. Thông tin ảnh hưởng hành vi mà tài liệu chưa xác định cần được trao đổi với người phụ trách.
- Phân biệt hoàn thành minigame, trạng thái đang mang sách/ly và khép nhiệm vụ. Dữ liệu phải đúng ô lưu; không phát thưởng lặp khi tải lại.
- Khi sửa quest/nguồn nhận trang, kiểm tra tác động đến cổng chương, sổ, quan hệ, dữ liệu lưu và cảnh chọn ba trang cuối.
- Khi sửa hệ thống dùng chung, kiểm tra ở cả hai nhánh quê và các ô lưu liên quan.
- Với Unity, đọc `src/ProjectSettings/ProjectVersion.txt`, `src/Packages/manifest.json` và cấu trúc mã thực tế trước khi sửa; giữ tệp `.meta` đi cùng tài nguyên. Không đổi engine/package ngoài phạm vi công việc.
- Khi tạo mới, cập nhật hoặc nhập tài nguyên đồ họa 2D cho thế giới game và nhân vật (công trình, nội thất, cây cối, đồ vật, tilemap, nhân vật, đồng phục, NPC), tuân thủ quy chuẩn **32-bit Hi-Bit Pixel Art** tại [.agents/rules/hibit-32bit-art-style.md](.agents/rules/hibit-32bit-art-style.md) và dùng skill [hibit-32bit-pixel-art](.agents/skills/hibit-32bit-pixel-art/SKILL.md).
- Giữ thay đổi tập trung; không ghi đè công việc khác hoặc tự tổ chức lại kho mã ngoài phạm vi.

## Viết tài liệu và báo cáo

- Viết tiếng Việt có dấu, giọng trung lập, mô tả trực tiếp hành vi/cấu trúc/thao tác. Không đưa lịch sử hội thoại hay nhận xét quá trình vào tài liệu dự án.
- Giữ heading cấu trúc OpenSpec và từ khóa `SHALL`/`MUST`, `WHEN`/`THEN`. Mỗi requirement có scenario kiểm chứng quan sát được.
- Khi thay yêu cầu, cập nhật tài liệu phụ thuộc và liên kết. Khi bổ sung tài liệu kiến trúc, thêm đường dẫn vào README hoặc change.
- Khi báo cáo: nêu tệp đã sửa, nội dung thay đổi và kiểm tra thực tế đã chạy; phân biệt validation tài liệu với kết quả kiểm thử game.
