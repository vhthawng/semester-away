# Design: Cảnh VinBus 08 qua Làng Đại học (`add-vinbus-ride-cutscene`)

## Kiến trúc

- `VinBusRideCutscene` (`src/Assets/Game/Story/`) là overlay tự dựng (Canvas `ScreenSpaceOverlay`, `sortingOrder = 32100`, `CanvasScaler` tham chiếu `1440×900`, `match = 0.5`). Gọi `VinBusRideCutscene.Play(direction, font, onFinished)`:
  - Đặt `InputContext.Cutscene` khi bắt đầu; trả `Exploration` ngay trước khi gọi `onFinished`.
  - Chỉ một cảnh chạy tại một thời điểm (`IsPlaying`); lời gọi thứ hai trả `false`.
  - Thiếu asset (`VinBusRideArtSet` null hoặc thiếu sprite) thì gọi `onFinished` ngay để chuyến xe không bị kẹt.
- `VinBusRideArtSet` (ScriptableObject) tại `Resources/Cutscenes/VinBusRide/VinBusRideArt.asset` giữ tham chiếu sprite; do `VinBusRideArtBuilder` (menu `Học Kỳ Đầu Tiên/14 - Build VinBus Ride Cutscene Art`) tạo/cập nhật. Cả hai scene nạp qua `Resources`, không cần nối thêm tham chiếu trong scene.
- `DormStreetController.HandleRideVinBusToCampus` và `CampusExpansionController.BoardBusToDorm` giữ nguyên trừ tiền vé, ghi `currentAreaId`/`safeSpawnId` và tự lưu **trước** khi phát cảnh; chỉ việc `SceneManager.LoadScene` được dời vào callback kết thúc cảnh. Thoát game giữa cảnh vẫn tải đúng điểm đến.

## Bố cục và nhịp thời gian

- Pixel art hiển thị ở tỉ lệ cố định 2 đơn vị canvas / 1 pixel native (không trộn mật độ điểm ảnh trong cảnh).
- Các lớp từ xa đến gần: dải trời 8 bậc màu theo ca → mây (parallax `0.06`) → dải phố xa (`0.22`) → hàng địa điểm (`0.55`) → hàng cây/đèn (`1.0`) → vỉa hè → đường nhựa → VinBus 08 (thân `vinbus-body`, hai bánh `vinbus-wheel` quay theo quãng đường, tâm trục `(59,95)` và `(162,95)` trên khung `237×112`).
- Mốc thời gian (giây): mở màn đen `0–0.35`; chạy đều tới `4.8`; giảm tốc và dừng lúc `6.2`; tắt dần `6.4–7.0` rồi gọi callback. Bỏ qua (Space/Enter/Esc/click) tắt dần `0.25` giây rồi gọi callback.
- Tâm mỗi tòa nhà đi qua giữa màn hình ở `0.65 / 1.6 / 2.55 / 3.5` giây (vị trí tính ngược từ hàm quãng đường nên đúng nhịp với mọi tỉ lệ màn hình). Chú thích tên hiện trong `±0.45` giây quanh mốc đó; từ `4.8` giây hiện tên điểm đến.
- Màu theo ca: Sáng giữ màu gốc; Chiều phủ ấm nhẹ; Đêm dùng trời hoàng hôn tím và phủ tím cho các lớp.

## Trạm VinBus 08 ở cổng trường

- Đường trước cổng nằm ở `y ≈ -22.2..-19.8`, cổng ở `(10.6, -20)`. Trạm chuyển từ `(0.2, -21.5)` (trên mặt đường) sang `(0.2, -24.0)` trên vỉa hè phía Nam (`CampusBusStopSouthY`), sprite `bus-shelter-hcmc-back.png` (nhìn từ phía sau: vách kính, bảng tuyến, bảng quảng cáo; mặt mở hướng lên trường).
- Xe giữ `(4.4, -22.1)`: làn sát trạm, giữa trạm và cổng, khoảng cách ngang tới trạm `4.2`. Thứ tự hiển thị theo `y` nên trạm vẽ trước xe.

## Tài nguyên

- Ảnh nguồn HD phẳng vẽ bằng `art/previews/vinbus-ride/generate-vinbus-ride-sources.ps1` (hình khối theo đặc điểm nhận diện từ ảnh tham chiếu: Nhà Văn hóa SV mặt trắng bo cong có lam dọc và băng biển xanh; Nhân văn tháp kem dải kính xanh lá, chân gạch đỏ, hai khối thấp xanh nhạt; Bách khoa tháp xanh dương, hai cánh trắng sọc xanh, bậc thềm đỏ; UIT tháp kính xanh ngọc với tháp cầu thang xoắn trắng). Biển chữ chỉ gợi khối, tên đọc qua chú thích.
- Chuyển sang 32-bit Hi-Bit bằng `convert_to_hibit32.ps1` (tòa nhà preset `Building`; dải nền lặp `-NoOutline`); import `Point`, `Uncompressed`, `PPU 48`, pivot đáy giữa qua `GameCharacterSpriteImporter`.
- Dùng lại: `vinbus-body`, `vinbus-wheel`, `dorm-building-hcmc` (Art/DormStreet), `cong-truong-v1` (CampusPrototype/Art).
- Hạn chế đã biết: ảnh nguồn vẽ bằng code (hình khối tô phẳng, mặt đứng chính diện) nên các asset mới của cảnh này và `bus-shelter-hcmc-back` lệch phong cách so với asset minh họa hiện có. Giữ nguyên trong build; không dùng làm mẫu cho asset khác. Khi thay thế, dùng ảnh nguồn minh họa kèm `.prompt.txt` theo [README](../../../art/previews/vinbus-ride/README.md), ghi đè đúng đường dẫn asset và chạy lại `Học Kỳ Đầu Tiên/14 - Build VinBus Ride Cutscene Art`.

## Rủi ro

- Overlay che toàn màn hình nên không ảnh hưởng camera/scene đang mở; scene đích tải sau khi overlay xong.
- Hàng cây phía trước có thể che phần chân tòa nhà; chấp nhận vì tên địa điểm hiển thị qua chú thích.
