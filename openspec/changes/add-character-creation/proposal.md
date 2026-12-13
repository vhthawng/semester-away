## Why

Cần xây dựng màn **Tạo nhân vật và Chọn quê** hoàn chỉnh cho bản game chính (`src/Assets/Game/`) theo capability `player-character` (P0), đồng thời bổ sung lựa chọn **Giới tính (Nam / Nữ)** và kho trang phục mở rộng động theo quyết định nhóm để người chơi cá nhân hóa tân sinh viên trước khi bước vào học kỳ.

## What Changes

- Tạo hệ thống tài nguyên và hiển thị ghép lớp 4 hướng (`CharacterAppearanceCatalog`, `LayeredCharacterVisual`) hỗ trợ chọn **Giới tính (`Nam` / `Nữ`)**, kiểu tóc theo giới tính, mắt (*Mắt tròn* / *Đeo kính*), màu da (*Sáng ấm* / *Ngăm miền Trung*) và danh sách trang phục mở rộng động qua `outfitId` (khởi đầu với *Áo đồng phục KHTN* và *Áo khoác xanh*, sẵn sàng nạp thêm mẫu áo mới không cần sửa mã UI hay phá dữ liệu lưu), kèm hình ảnh trực quan cho từng mục chọn.
- Dựng màn `CharacterCreate.unity` bằng **uGUI (`com.unity.ugui`) + TextMeshPro** dạng **Modal phong cách game nổi trên nền tổng quan sân trường**, font tiếng Việt đủ dấu: nhập tên (1–24 ký tự), khung xem trước tương tác (xoay 4 hướng + đi thử), chọn ngoại hình bằng hình ảnh trực quan, chọn quê **Bình Định** hoặc **Quảng Ngãi**, nút Quay lại (bảo toàn ô lưu cũ) và nút Bắt đầu học kỳ.
- Dựng scene kiểm chứng `GamePlayground.unity` nạp đúng nhân vật, tên và quê vừa tạo từ `GameSession` để đi thử 4 hướng ngay sau xác nhận.
- Không triển khai phần Menu chính/ghi đĩa 3 ô lưu (`save-slots`, thuộc bước tiếp theo), hội thoại hay cốt truyện 5 chương trong change này.

## Capabilities

### New Capabilities

Không thêm capability mới.

### Modified Capabilities

- `player-character`: bổ sung yêu cầu chọn **Giới tính (`Nam` / `Nữ`)** và hiển thị động danh sách trang phục từ catalog mà vẫn giữ nguyên toàn bộ yêu cầu P0 gốc (tên, tóc/mắt/da/trang phục có xem trước, chọn Bình Định hoặc Quảng Ngãi, hủy không làm mất lượt cũ).

## Impact

- Thêm tài nguyên và mã nguồn trong `src/Assets/Game/Character/`, `src/Assets/Game/UI/CharacterCreate/`, `src/Assets/Game/Art/Character/`, `src/Assets/Game/Scenes/CharacterCreate.unity`, `src/Assets/Game/Scenes/GamePlayground.unity` và verifier tự động trong `src/Assets/Game/Editor/`.
- Đối chiếu các mục đã chốt tạm trong [openspec/decisions.md](../../decisions.md): `D-01` (Unity 6000.6.9f1 + uGUI/TMP), `D-02` (khóa phím gameplay khi nhập tên), `D-04`/`D-08` (giới tính + ghép lớp 4 hướng + catalog trang phục mở rộng), `D-12` (hỗ trợ `1280×720` đến `1920×1080`, tiếng Việt đủ dấu).
