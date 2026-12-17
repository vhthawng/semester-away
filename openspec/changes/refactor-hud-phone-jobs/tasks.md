# Tasks

Kiểm tra tự động chạy verifier ở chế độ batch, chỉ đọc dòng tổng kết và dòng `[FAIL]`; kiểm tra hình ảnh/cảm giác do người dùng tự chơi.

## 1. Bố cục HUD dùng chung

- [x] 1.1 Tạo `ExplorationHudLayout` (hằng số bố cục + `Apply(canvas, hasMinimap)`) theo D1, gọi trong `Chapter1SceneBuilder`, `CampusExpansionSceneBuilder` và `DormStreetSceneBuilder`, xóa các đoạn dời tọa độ riêng; kiểm chứng: batch `ExplorationHudLayout.RebuildExplorationScenesBatch` dựng lại ba scene thoát 0, không có `error CS`.
- [x] 1.2 Gộp tên/quê vào dòng đầu `SurvivalStatsPanel`, gỡ `StudentCard`, chuyển `StudentCardBadge` từ đồng hồ vào khối chỉ số (D2); kiểm chứng: `StoryDirectorVerifier`, `Chapter1FirstDayVerifier`, `MainMenuSaveSlotsVerifier` 0 `[FAIL]`; `HudPhoneJobsVerifier` xác nhận dòng đầu có tên + Thẻ SV và hiện "Tên · Quê" cho cả Bình Định và Quảng Ngãi.
- [x] 1.3 Dời minimap lên góc phải trên 232×150 (giữ tỉ lệ sơ đồ trường), ô mục tiêu ngay dưới (ở Xóm trọ sát góc phải trên), toast hệ thống xếp hàng đợi một hàng dưới đồng hồ, số cộng/trừ chỉ số bay dưới khối chỉ số, toast Kỷ niệm dưới ô mục tiêu; kiểm chứng: `HudPhoneJobsVerifier` tính khung các phần tử HUD theo `CanvasScaler` và xác nhận không giao nhau, không tràn màn hình ở 1440×900, 1920×1080, 1280×720 (cả hai scene).
- [x] 1.4 Thay nút Sổ, "Bản đồ (Esc)", "Lưu & Về Menu" bằng ba nút biểu tượng Điện thoại/Sổ/Menu ở góc phải dưới; bỏ nền gỗ của nút Điện thoại, giữ chấm đỏ; Menu mở menu tạm dừng (persistent listener); kiểm chứng: `HudPhoneJobsVerifier` bấm từng nút và xác nhận mở đúng điện thoại, Sổ, menu tạm dừng.
- [x] 1.5 Gỡ `BottomControlsBar`, thêm mục "Phím điều khiển" trong menu tạm dừng (D7, Sổ là `Tab`); kiểm chứng: `HudPhoneJobsVerifier` mở mục này, thấy đủ danh sách phím, đóng về menu tạm dừng.
- [x] 1.6 `MinigameHintController` chỉ hiện nút Gợi ý khi `MG-03` chạy (D6), nút dời lên trên hàng nút biểu tượng; kiểm chứng: `Chapter1FirstDayVerifier` 0 `[FAIL]` và `HudPhoneJobsVerifier` xác nhận nút ẩn khi khám phá.
- [x] 1.7 Cập nhật verifier theo tên đối tượng mới (`MemberBB2Verifier` kiểm tra chồng lấn theo bố cục mới, `MainMenuSaveSlotsVerifier` đọc dòng tên gọn); kiểm chứng: batch 10, 12, 13, `Chapter1FirstDayVerifier`, `ExplorationDialogueJournalVerifier`, `MainMenuSaveSlotsVerifier` đều 0 `[FAIL]`.

## 2. Điện thoại kiểu smartphone

- [x] 2.1 Dựng khung điện thoại dọc (thanh trạng thái giờ trong game, màn hình chính có giờ lớn và Ngày & Ca, lưới icon Tin nhắn/Việc làm thêm/Lịch học) thay khung gỗ (`SmartphoneUiBuilder`); kiểm chứng: batch dựng lại ba scene thoát 0.
- [x] 2.2 Đổi `PhoneOverlayUI` sang ngăn xếp màn hình (D3), giữ API `Open`, `NotifyNewMomMessage`, `RefreshUnreadBadgeFromSlot`; `P` mở màn hình chính, `<` quay lại, `Esc`/`P` đóng; chấm đỏ ở icon Tin nhắn và nút HUD; kiểm chứng: `HudPhoneJobsVerifier` mở màn hình chính → Lịch học → quay lại → Tin nhắn, kiểm tra `B204`, luồng tin nhắn và giờ khớp đồng hồ HUD; `Chapter1FirstDayVerifier` 0 `[FAIL]` với `Open(0)`/`SwitchTab(1)`.
- [x] 2.3 Kiểm tra luồng tin nhắn Mẹ của dẫn nhập (`StoryDirector`) vẫn hoạt động; kiểm chứng: `StoryDirectorVerifier` 0 `[FAIL]`.

## 3. App Việc làm thêm

- [x] 3.1 Tạo `RepeatableQuestGuideTable` (D4) cho đủ 12 nhiệm vụ `RQ-01..RQ-12`: địa điểm và scene; "Cách chơi" lấy từ `description` của asset; kiểm chứng: `HudPhoneJobsVerifier` xác nhận 12 dòng, dòng phụ ghi đúng địa điểm/khu, và cả 12 nhiệm vụ đều tìm được điểm đích trong từng scene.
- [x] 3.2 Dựng màn hình danh sách (nhóm theo 3 cơ chế, trạng thái Sẵn sàng/Hồi `mm:ss`/Khóa kèm lý do, bộ lọc, dòng gợi ý theo chỉ số thấp) và màn hình chi tiết (thưởng, tốn, hồi chiêu, trạng thái, cách chơi, nút Dẫn đường); kiểm chứng: `HudPhoneJobsVerifier` đặt hồi chiêu cho `RQ-06`, đặt Tinh thần thấp, rồi xác nhận trạng thái "Hồi", bộ lọc "Sẵn sàng"/"Hồi Tinh thần", gợi ý và trang chi tiết đúng.
- [x] 3.3 Xác nhận app không bắt đầu minigame hay đổi chỉ số; kiểm chứng: `HudPhoneJobsVerifier` so sánh Thể lực, Tinh thần, Xu, Kiến thức trước/sau khi duyệt danh sách, mở chi tiết và bật dẫn đường.

## 4. Dẫn đường màu vàng

- [x] 4.1 Tạo `QuestGuidance` (D5) tìm điểm đích qua `WorldQuestBeacon`, trạm VinBus 08 và cửa phòng trọ; kiểm chứng: `HudPhoneJobsVerifier` xác nhận ở mỗi scene, nhiệm vụ cùng scene trỏ tới beacon (hoặc cửa phòng trọ khi đích ở trong phòng), nhiệm vụ của scene kia trỏ về trạm VinBus 08.
- [x] 4.2 Thêm trạng thái `Guided` (vàng) cho dấu minimap, nhấp nháy cho `WorldQuestBeacon` của điểm đích, và `GuidanceEdgeArrow` vàng ở mép màn hình khi điểm đích ngoài viewport (ẩn khi người chơi ở trong nhà còn đích ở ngoài); kiểm chứng: `HudPhoneJobsVerifier` bật dẫn đường cho `RQ-06` và xác nhận màu dấu, beacon hiện dù đang hồi chiêu, mũi tên hiện đúng khi đích ngoài khung hình.
- [x] 4.3 Dẫn đường khác scene: tô vàng trạm VinBus 08, sau khi tới scene kia tự chuyển sang điểm đích; kiểm chứng: `HudPhoneJobsVerifier` xác nhận `RQ-10` ở khuôn viên trỏ trạm VinBus 08 (đích tạm, đứng tại trạm không tắt dẫn đường) và ở `Scene_DormStreet` trỏ thẳng beacon quán trà đá. Bước chuyển scene thật nằm trong lượt chơi thử 6.2.
- [x] 4.4 Tắt dẫn đường khi tới sát điểm đích, chọn nhiệm vụ khác, bấm lại nút, hoặc về Menu chính; kiểm chứng: `HudPhoneJobsVerifier` xác nhận tắt khi tới sát beacon `RQ-12`, khi bấm lại cùng nhiệm vụ, và chọn nhiệm vụ khác thay đích. Trường hợp về Menu chính nằm trong lượt chơi thử 6.2.

## 5. Icon UI

- [x] 5.1 Tạo icon UI phẳng (người dùng đã duyệt): hamburger từ ảnh người dùng gửi, quyển sổ và 3 icon app do `art/previews/ui-icons/generate-ui-icons.ps1` vẽ; ghi chú nguồn trong `art/previews/ui-icons/README.md`; kiểm chứng: script chạy xong, 5 PNG có trong `HudIcons/`.
- [x] 5.2 Import icon (Sprite, Bilinear, không nén) kèm `.meta`, builder dùng icon cho nút Sổ/Menu và màn hình chính; kiểm chứng: dựng lại ba scene, `.meta` có `textureCompression: 0`, `HudPhoneJobsVerifier` xác nhận ba nút chỉ còn biểu tượng.

## 6. Tích hợp

- [x] 6.1 Chạy `openspec validate --all --strict` và batch các verifier 10, 12, 13, 15 cùng verifier mới của change (`HudPhoneJobsVerifier.RunCampus`/`RunDorm`); kiểm chứng: 0 lỗi validate, 0 `[FAIL]`.
- [ ] 6.2 Người dùng chơi thử với một ô lưu Bình Định và một ô lưu Quảng Ngãi: bố cục HUD ở Xóm trọ và khuôn viên, điện thoại, app Việc làm thêm, dẫn đường cùng scene và khác scene (đi VinBus 08 thật), dẫn đường tắt khi về Menu chính.

## 7. Phản hồi chơi thử lần 1

- [ ] 7.1 Bảng đang mở nằm trên toàn bộ HUD; điện thoại, Sổ, tạm dừng và các bảng địa điểm đóng được khi bấm vùng mờ (D9); kiểm chứng: `HudPhoneJobsVerifier` kiểm tra thứ tự vẽ, bấm vùng mờ và bấm thân máy.
- [ ] 7.2 Minimap tròn không tiêu đề, bản đồ theo nhân vật, chú thích tên tòa chỉ khi ở trong (D10); kiểm chứng: verifier kiểm tra mặt nạ tròn, chú thích ở sân/trong tòa và chấm đích ở viền.
- [ ] 7.3 Khối chỉ số gọn có chân dung nhân vật (D10); kiểm chứng: verifier kiểm tra kích thước, chân dung có lớp sprite, không chồng lấn ở ba độ phân giải.
- [x] 7.4 Ô mục tiêu rộng và tự giãn theo nội dung; kiểm chứng: verifier đặt mục tiêu dài và xác nhận chữ nằm trong ô, không chồng nhau.
- [ ] 7.5 Mũi tên dẫn đường xoay quanh nhân vật; kiểm chứng: verifier đo khoảng cách mũi tên tới nhân vật khi đích ở xa.
- [ ] 7.6 Người dùng chơi thử lại các điểm 7.1–7.5 (hình ảnh, cảm giác, phím `Esc`).

## Workflow follow-up

- Sau khi người dùng duyệt bản chơi thử: sync specs và archive change.
