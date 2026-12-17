# Proposal: Cảnh VinBus 08 qua Làng Đại học & trạm buýt cổng trường (`add-vinbus-ride-cutscene`)

## Why

Chuyến xe từ quê lên TP.HCM đã có cảnh xe chạy ven biển, nhưng các chuyến VinBus 08 giữa Xóm trọ và KHTN Cơ sở 2 vẫn chuyển cảnh tức thì. Trong vòng lặp GĐ2 người chơi đi buýt nhiều lần mỗi ngày, nên cần một cảnh ngắn cho thấy hành trình qua Làng Đại học. Ngoài ra trạm VinBus 08 ở cổng trường đang đặt ngay trên mặt đường và quay lưng vào trường.

Phạm vi thuộc milestone GĐ1–GĐ2 theo [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md) (tuyến buýt 08 nối Xóm trọ ↔ Cổng KHTN CS2). Capability bị ảnh hưởng: `world-exploration`.

## What Changes

- Thêm cảnh xe buýt khoảng 7 giây, phát ở **mọi** chuyến VinBus 08 (Xóm trọ → KHTN và KHTN → Xóm trọ), bỏ qua được bất kỳ lúc nào:
  - Nền cuộn ngang 32-bit Hi-Bit: trời theo ca (Sáng/Chiều/Đêm), mây, dải phố xa, hàng cây và đèn đường, vỉa hè, đường nhựa; VinBus 08 chạy với bánh xe quay.
  - Chiều đi lần lượt qua tòa chính của Nhà Văn hóa Sinh viên → ĐH Khoa học Xã hội & Nhân văn → ĐH Bách khoa → ĐH Công nghệ Thông tin, rồi dừng trước cổng KHTN Cơ sở 2. Chiều về đi theo thứ tự ngược lại và dừng trước dãy nhà trọ.
  - Tên từng địa điểm hiện bằng chú thích chữ tiếng Việt khi tòa nhà đi qua.
- Dời trạm VinBus 08 ở cổng trường sang vỉa hè phía Nam (bên kia đường), dùng sprite trạm nhìn từ phía sau để mặt trạm hướng vào trường; xe buýt đậu ở làn giữa trạm và cổng, giữ nguyên khoảng cách ngang 4,2 đơn vị với trạm.
- Thêm verifier Play Mode cho cảnh xe buýt và bố cục trạm.

Không đổi giá vé, Fast-Travel, lưu `currentAreaId`/`safeSpawnId` hay luồng dẫn nhập; không thêm điểm dừng hay tương tác mới trên đường đi.

## Impact

- Mã: `Story/VinBusRideCutscene.cs`, `Story/VinBusRideArtSet.cs`, `DormStreet/DormStreetController.cs`, `Campus/CampusExpansionController.cs`, `Editor/CampusExpansionSceneBuilder.cs`, `Editor/VinBusRideArtBuilder.cs`, `Editor/GameCharacterSpriteImporter.cs`, `Editor/Verifiers/VinBusRideCutsceneVerifier.cs`.
- Tài nguyên: `Resources/Cutscenes/VinBusRide/*` (lớp nền và 4 tòa nhà), `Art/Campus/bus-shelter-hcmc-back.png`; ảnh nguồn và script vẽ tại `art/previews/vinbus-ride/`.
- Scene: dựng lại `Scene_Campus.unity`.
