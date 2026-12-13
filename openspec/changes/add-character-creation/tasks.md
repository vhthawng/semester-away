## 1. Tài nguyên ghép lớp nhân vật & Catalog

- [x] 1.1 Tạo bộ sprite ghép lớp 4 hướng (`BodySkin` Nam/Nữ × 2 tông da, 4 kiểu tóc Nam/Nữ, lớp kính `eye_glasses`, 2 trang phục khởi đầu `outfit_khtn_polo` & `outfit_blue_jacket` + icon) lưu trong `src/Assets/Game/Art/Character/`, căn chuẩn cùng khung `384×384` và cấu hình `CharacterAppearanceCatalog.asset`.

## 2. Màn Tạo nhân vật uGUI & Cảnh đi thử

- [x] 2.1 Triển khai `LayeredCharacterVisual`, `CharacterCreateController`, `CharacterPlaygroundController` và builder dựng `src/Assets/Game/Scenes/CharacterCreate.unity` + `src/Assets/Game/Scenes/GamePlayground.unity` bằng uGUI + TextMeshPro tiếng Việt (nhập tên, giới tính, tóc, mắt, da, kho trang phục động, chọn Bình Định/Quảng Ngãi, khung xem trước 4 hướng + đi thử, bảo toàn ô cũ khi Hủy).

## 3. Kiểm chứng tự động & Rà soát trực quan

- [x] 3.1 Chạy verifier Play Mode tự động (`Verify_Step2_CharacterCreate`) kiểm tra đổi Nam/Nữ, đủ tổ hợp ngoại hình, chặn tên rỗng, giữ nguyên ô cũ khi Hủy, tạo đúng nhân vật với cả Bình Định và Quảng Ngãi trong `GamePlayground`, và rà soát ảnh chụp màn hình ở `1280×720` và `1920×1080`.

## 4. Nâng cấp giao diện Modal phong cách game & thẻ hình ảnh trực quan

- [x] 4.1 Chốt mẫu giao diện Modal nổi trên nền tổng quan trường + thẻ hình ảnh trực quan cho Tóc/Mắt/Da/Trang phục/Quê quán (theo phong cách 2D minh họa ấm áp, không dùng pixel art và không giống web app) rồi triển khai vào `CharacterCreate.unity` và kiểm chứng Play Mode.
