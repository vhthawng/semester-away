# Hướng dẫn làm việc cho AI

Áp dụng cho toàn bộ kho mã. Đọc hướng dẫn bổ sung trong thư mục đang làm việc nếu có.

## Tài liệu cần đọc

Trước khi sửa nội dung hoặc mã nguồn:

1. Đọc [README.md](README.md) để nắm cấu trúc kho mã và quy trình tham gia dự án.
2. Đọc [proposal.md](proposal.md) để nắm trải nghiệm game, phạm vi P0 và các ràng buộc chung.
3. Đọc [openspec/config.yaml](openspec/config.yaml) và [hướng dẫn OpenSpec](openspec/README.md) để nắm quy tắc tạo artifact.
4. Đọc các `spec.md` liên quan trong [openspec/specs/](openspec/specs/) và các mục tương ứng trong [openspec/decisions.md](openspec/decisions.md).
5. Nếu công việc thuộc một change, đọc `proposal.md`, `specs/`, `design.md` và `tasks.md` có trong change đó trước khi thao tác.
6. Tra cứu [Nhom13-Proposal.md](Nhom13-Proposal.md) khi cần ngữ cảnh hoặc quy tắc chi tiết của cơ chế. Đọc thêm mã nguồn và tài liệu kiến trúc liên quan đến phần sửa.

Tài liệu kiến trúc kỹ thuật của một change nằm trong `design.md`. Không suy ra kiến trúc từ tên capability hoặc coi sơ đồ gameplay là cấu trúc lớp. Khi sửa một hệ thống dùng chung, đọc cả các spec phụ thuộc.

## Phạm vi sản phẩm

- Unity/C#, game 2D top-down, chơi đơn trên PC Windows.
- Năm chương; ngoại thất toàn khuôn viên KHTN cơ sở 2, sáu địa điểm hoạt động và nội thất phục vụ gameplay.
- Hai NPC chính; bốn minigame, gồm ba bắt buộc và một tùy chọn; chín trang Kỷ niệm.
- Cả Bình Định và Quảng Ngãi thuộc P0; mỗi lượt đi một quê.
- Ba ô lưu độc lập; một hướng kết đoàn tụ với ba Kỷ niệm học kỳ do người chơi chọn.
- Không có chiến đấu, game over hoặc đồng hồ đếm ngược trong minigame. Nội dung phụ không chặn đường chính.

Đối chiếu luật cụ thể với spec tương ứng. Chỉ thay phạm vi khi yêu cầu công việc bao gồm thay đổi đó. Giữ ổn định các mã `Q`, `MG`, `MEM`, `DIA`, `AREA`, `NPC`, `MEC` giữa tài liệu, nội dung và dữ liệu lưu.

## Quy trình OpenSpec

- Dùng skill [openspec](.agents/skills/openspec/SKILL.md) làm điểm bắt đầu cho công việc OpenSpec; đọc skill chuyên biệt trước khi dùng workflow tương ứng.
- `openspec/specs/<capability>/spec.md` chứa hợp đồng hành vi chung của từng hệ thống.
- `openspec/changes/<change-name>/` chứa phạm vi thay đổi, cập nhật yêu cầu, thiết kế kỹ thuật và danh sách công việc của một change.
- Đặt thay đổi hành vi vào change tương ứng; dùng các mục `ADDED`, `MODIFIED`, `REMOVED` theo schema. Giữ nguyên các yêu cầu và scenario liên quan khi cập nhật.
- Khi triển khai một change, làm theo `design.md` và `tasks.md` của change đó. Chỉ đánh dấu task hoàn thành sau khi thực hiện và kiểm chứng.
- Đồng bộ specs và archive theo workflow của OpenSpec. Việc có tài liệu spec không đồng nghĩa tính năng đã có trong bản build.
- Sửa câu chữ, liên kết hoặc định dạng không ảnh hưởng hành vi có thể thực hiện trực tiếp trong phạm vi yêu cầu.

## Nguyên tắc triển khai

- Đối chiếu yêu cầu công việc với tài liệu và mã hiện có trước khi chọn cách sửa. Thông tin ảnh hưởng hành vi mà tài liệu không xác định cần được trao đổi với người phụ trách phần việc.
- Phân biệt hoàn thành minigame, trạng thái đang mang sách/ly và khép nhiệm vụ. Giữ dữ liệu đúng ô lưu, không phát thưởng lặp khi tải lại.
- Khi sửa quest hoặc nguồn nhận trang, kiểm tra tác động đến cổng chương, sổ, quan hệ, dữ liệu lưu và cảnh chọn ba trang cuối.
- Khi sửa hệ thống dùng chung, kiểm tra ở cả hai nhánh quê và các ô lưu liên quan.
- Với Unity, đọc `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json` và cấu trúc mã thực tế trước khi sửa; giữ các tệp `.meta` đi cùng tài nguyên. Thay engine/package phải nằm trong phạm vi công việc.
- Giữ thay đổi tập trung; không ghi đè công việc khác hoặc tự tổ chức lại kho mã ngoài phạm vi yêu cầu.

## Viết tài liệu và kiểm chứng

- Viết tiếng Việt có dấu, giọng trung lập, mô tả trực tiếp hành vi, cấu trúc và thao tác. Không đưa lịch sử hội thoại hoặc nhận xét về quá trình trao đổi vào tài liệu dự án.
- Giữ heading cấu trúc OpenSpec và từ khóa `SHALL`/`MUST`, `WHEN`/`THEN` theo schema. Mỗi requirement có scenario kiểm chứng quan sát được.
- Khi thay yêu cầu, cập nhật tài liệu phụ thuộc và liên kết tương ứng. Khi bổ sung tài liệu kiến trúc, thêm đường dẫn vào README hoặc change để người đọc tìm được.
- Với tài liệu, kiểm tra liên kết và cấu trúc OpenSpec khi có chỉnh sửa spec. Với mã game, kiểm tra hành vi bị tác động và luồng tích hợp liên quan trên môi trường được dự án sử dụng.
- Báo cáo tệp đã sửa, nội dung thay đổi và kiểm tra thực tế đã chạy. Phân biệt validation tài liệu với kết quả kiểm thử game.

<!-- postman-cli:installation:start -->
Postman CLI is installed on this device, and can be used for API Engineering work.
<!-- postman-cli:installation:end -->
