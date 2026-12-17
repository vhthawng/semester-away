# Tasks: Cảnh VinBus 08 qua Làng Đại học (`add-vinbus-ride-cutscene`)

## 1. Tài nguyên 32-bit Hi-Bit

- [x] 1.1 Vẽ ảnh nguồn HD phẳng cho Nhà Văn hóa SV, ĐH KHXH&NV, ĐH Bách khoa, ĐH CNTT, dải phố xa, mây, hàng cây/đèn, vỉa hè, đường nhựa và trạm buýt nhìn từ phía sau (`art/previews/vinbus-ride/generate-vinbus-ride-sources.ps1`).
- [x] 1.2 Chuyển sang 32-bit Hi-Bit bằng `convert_to_hibit32.ps1`, xuất vào `Resources/Cutscenes/VinBusRide/` và `Art/Campus/bus-shelter-hcmc-back.png`; kiểm tra ảnh preview.
- [x] 1.3 Thêm quy tắc import (`Point`, `Uncompressed`, `PPU 48`, pivot đáy giữa) cho `Resources/Cutscenes/VinBusRide/` trong `GameCharacterSpriteImporter`.
- [x] 1.4 Chạy `14 - Build VinBus Ride Cutscene Art` (batch) tạo `VinBusRideArt.asset`; import đúng `Point`, `Uncompressed`, `PPU 48`.

## 2. Cảnh xe buýt

- [x] 2.1 Viết `VinBusRideArtSet` và `VinBusRideCutscene` (7 giây, parallax, bánh xe quay, chú thích địa điểm, màu theo ca, bỏ qua, `InputContext.Cutscene`).
- [x] 2.2 Gọi cảnh từ `DormStreetController.HandleRideVinBusToCampus` và `CampusExpansionController.BoardBusToDorm`; tải scene đích trong callback, giữ nguyên tiền vé và tự lưu trước khi phát.

## 3. Trạm VinBus 08 ở cổng trường

- [x] 3.1 `CampusExpansionSceneBuilder`: dời trạm sang vỉa hè phía Nam (`y = -24.0`), dùng sprite nhìn từ phía sau, giữ xe ở `(4.4, -22.1)`.
- [x] 3.2 Dựng lại `Scene_Campus.unity` (batch, `CAMPUS_EXPANSION_SCENE_BUILD_OK`).

## 4. Kiểm chứng

- [x] 4.1 Viết `VinBusRideCutsceneVerifier` (menu `15 - Verify VinBus Ride Cutscene & Campus Stop`).
- [x] 4.2 Chạy (batch) verifier `15` (19/0), `10` (39/0), `12` (26/0), `13` (5/0).
- [x] 4.3 Chạy `openspec validate --all --strict --no-interactive`.
- [ ] 4.4 Người chơi kiểm tra thủ công hai chiều xe buýt trong Unity 6000.6.9f1.
