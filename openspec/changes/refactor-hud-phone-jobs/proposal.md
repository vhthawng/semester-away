# Proposal: Sắp lại HUD khám phá, điện thoại kiểu smartphone và app Việc làm thêm (`refactor-hud-phone-jobs`)

## Why

Sau buổi học đầu tiên ở `B204`, người chơi bước vào vòng lặp 12 nhiệm vụ lặp lại rải ở `Scene_Campus` và `Scene_DormStreet` nhưng không có chỗ nào liệt kê nhiệm vụ, trạng thái hồi chiêu và nơi làm. Đồng thời HUD khám phá đang chiếm cột trái gần 40% chiều cao màn hình, đồng hồ chồng lên nút Sổ, minimap và thanh phím ở đáy che cảnh, mỗi scene tự đặt tọa độ HUD riêng.

Phạm vi thuộc milestone GĐ1–GĐ2 theo [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) (mục II.3 HUD bốn chỉ số, III.A2 HUD, III.B1 UI trạng thái nhiệm vụ). Capability bị ảnh hưởng: `presentation-interface`, `world-exploration`. Không có quyết định mở trong [decisions.md](../../decisions.md) liên quan.

## What Changes

- **Bố cục HUD khám phá theo bốn góc** (bố cục A đã duyệt), dùng chung cho `Scene_Campus` và `Scene_DormStreet`:
  - Trái trên: một khối chỉ số gồm tên, quê, Thẻ SV, Xu, Kiến thức `/300`, thanh Thể lực và Tinh thần.
  - Giữa trên: đồng hồ Ngày & Ca, bên dưới là một hàng thông báo chung.
  - Phải trên: minimap (chỉ ở khuôn viên) và ô mục tiêu thu gọn.
  - Giữa dưới: chỉ nhắc phím tương tác.
  - Phải dưới: ba nút biểu tượng Điện thoại, Sổ và Menu (hamburger), không có nền gỗ.
  - Gỡ thanh phím ở đáy; danh sách phím chuyển vào menu tạm dừng.
- **Gộp nút**: nút hamburger mở menu tạm dừng (như `Esc`). Menu tạm dừng chứa Bản đồ trường, danh sách phím và Lưu & Về Menu. Nút "Lưu & Về Menu" và "Bản đồ (Esc)" riêng trên HUD bị gỡ. Nút Gợi ý cố định chỉ hiện trong lúc chơi minigame tìm phòng `MG-03`.
- **Điện thoại kiểu smartphone** thay khung gỗ:
  - Khung điện thoại dọc, thanh trạng thái có giờ trong game.
  - Màn hình chính có giờ lớn, Ngày & Ca, và biểu tượng các app: Tin nhắn, Việc làm thêm, Lịch học.
  - Mở app, nút quay lại về màn hình chính, `Esc`/`P` đóng điện thoại.
- **App Việc làm thêm** liệt kê 12 nhiệm vụ lặp lại theo 3 nhóm cơ chế, kèm nơi làm, thưởng, trạng thái (Sẵn sàng / Hồi `mm:ss` / Khóa kèm lý do), bộ lọc, gợi ý theo chỉ số thấp và cách chơi, cùng nút **Dẫn đường**.
- **Dẫn đường bằng màu vàng**, không thêm thẻ ghi chú đích:
  - Dấu minimap của điểm đích chuyển từ xanh sang vàng, biển `!` (vốn đã vàng) của điểm đích nhấp nháy, mũi tên vàng ở mép màn hình khi điểm đích nằm ngoài khung hình.
  - Nhiệm vụ ở scene khác thì tô vàng trạm VinBus 08 trước, xuống xe thì tự chuyển sang điểm đích.
- Không thêm ô "Hành trình về quê", không thêm nội dung GĐ3–GĐ5, không đổi phần thưởng, hồi chiêu, phím di chuyển hay dữ liệu lưu.

## Capabilities

### New Capabilities

(không có)

### Modified Capabilities

- `presentation-interface`: thêm yêu cầu bố cục HUD khám phá bốn góc và nút biểu tượng; thanh phím chuyển vào menu tạm dừng.
- `world-exploration`: minimap dời lên góc trên phải; Điện thoại thành giao diện smartphone có màn hình chính và ba app; thêm app Việc làm thêm và dẫn đường màu vàng.

## Impact

- Mã: `Editor/SurvivalHudBuilder.cs`, `Editor/ExplorationUiBuilder.cs`, `Editor/Chapter1SceneBuilder.cs` (điện thoại, minimap, thẻ SV, mục tiêu, nút), `Editor/CampusExpansionSceneBuilder.cs`, `Editor/DormStreetSceneBuilder.cs`; `Chapter1/PhoneOverlayUI.cs`, `Chapter1/CampusMinimapHud.cs`, `Chapter1/PauseAndMapOverlayUI.cs`, `Chapter1/MinigameHintController.cs`, `Quests/WorldQuestBeacon.cs`, `Quests/RepeatableQuestCatalog.cs`; mã mới cho app Việc làm thêm và dẫn đường.
- Tài nguyên UI: icon Sổ, icon hamburger, icon ba app (glyph UI phẳng, người dùng đã duyệt; hamburger từ ảnh người dùng cung cấp, các icon còn lại do script trong `art/previews/ui-icons/` vẽ); nút Điện thoại dùng `PhoneIcon` trên nền trong suốt.
- Scene: dựng lại `Scene_Campus.unity`, `Scene_DormStreet.unity`.
- Verifier: cập nhật các verifier đang tìm theo tên đối tượng HUD cũ (`StudentCard`, `BottomControlsBar`, `BtnSaveAndMenu`, `BtnPauseMenu`, tab điện thoại).
