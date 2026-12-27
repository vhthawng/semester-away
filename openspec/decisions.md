# Các quyết định còn mở

Trạng thái: các mục phục vụ milestone **GĐ1–GĐ2** đã được **Chốt tạm theo kế hoạch GĐ1–GĐ2** ([docs/ke-hoach-gd1-gd2-2-nguoi.md](../docs/ke-hoach-gd1-gd2-2-nguoi.md)); GĐ3–GĐ5 thuộc giai đoạn sau. Phần nội dung Chương 2 Hòa nhập cũ (`AREA-06`, `Q-06`, `MG-04`, `DIA-01`, cổng chương, `Chapter2_Integration`) đã bị loại khỏi phạm vi.

## D-01 — Công cụ và môi trường *(Đã chốt tạm)*

- Unity **6000.6.9f1** (project tại `src/`), C#, PC Windows 64-bit, Built-in 2D + `com.unity.ugui` (TextMeshPro Dynamic SDF tiếng Việt) + `com.unity.modules.tilemap`.

## D-02 — Điều khiển và quyền ưu tiên đầu vào *(Đã chốt tạm)*

- `WASD` / phím mũi tên: di chuyển nhân vật 8 hướng trên bản đồ khám phá; `Shift` chạy nhanh tiêu hao Thể lực; khóa di chuyển khi thoại, sổ, tạm dừng, bản đồ, nhập tên, thẻ tiêu đề/bay camera và UI minigame đang mở (`MinigameUI`/`MinigameMove`).
- `E` hoặc Click: tương tác đối tượng đang chọn; `Enter`/Click tiếp thoại (lần 1 hiện hết dòng, lần 2 sang dòng mới).
- `Tab`: mở/đóng Sổ Kỷ niệm khi đang khám phá.
- `Esc`: đóng bảng hiện tại hoặc bật/tắt menu Tạm dừng (không tự thoát minigame khi đang xem Gợi ý).
- Nút Gợi ý đặt cố định trong mọi minigame, mở ngay không phạt/không đặt lại lượt.

## D-03 — Khảo sát trường và nội dung hai quê *(Chốt tạm cho GĐ1–GĐ2)*

- Khuôn viên KHTN Cơ sở 2 Đông Hòa giản lược gồm Cổng trường kèm Tòa Điều Hành nhận Thẻ sinh viên, trạm buýt 08, Tòa B ba tầng với lớp `B204`, Căn-tin, Thư viện, Hồ trung tâm/Công viên và Bãi giữ xe; mã khu cũ còn dùng cho bản đồ/lưu là `AREA-01..05` (cổng, sân/hành lang, giảng đường, thư viện, căng tin). Các khu GĐ2 mới (phòng trọ, quán trà đá, các điểm nhiệm vụ lặp lại) dùng tên/điểm tương tác, không tự thêm mã ngoài kế hoạch; không còn `AREA-06` Quán nước/CLB hay `AREA-07/08` cũ.
- Bình Định và Quảng Ngãi đều thuộc GĐ1–GĐ2; mỗi lượt đi đúng một quê. Bình Định có chợ Tết Quy Nhơn/Bình Định, đường quê nắng gió biển, nhà gia đình; Quảng Ngãi có đặc trưng riêng (chợ quê, sông Trà, mạch nha/don), không lẫn với Bình Định.

## D-04 — Nhân vật và biên kịch *(Đã chốt — có thể sửa trong `Content/Npcs.json`)*

- Đúng 2 NPC chính: `NPC-01` = **Vy** (bạn cùng lớp ở `B204` — nữ, tóc dài, đeo kính gọng nhỏ, mặc đồng phục Polo Trắng KHTN `outfit_khtn_white`), `NPC-02` = **Anh Tuấn** (khóa trên FIT CNTT / hay ở Căn-tin — nam, mặc áo `outfit_fit_cntt`); `FAM-01` = **Mẹ** (người gửi tin ngày đầu và đón ở quê).
- **Mở rộng theo quyết định nhóm**: màn Tạo nhân vật cho phép người chơi chọn **Giới tính (`Nam` / `Nữ`)**, tên, tóc, trang phục và quê (màu da và kiểu mắt giữ mặc định thống nhất).

## D-05 — Milestone GĐ1–GĐ2 và nhiệm vụ *(Chốt tạm theo kế hoạch mới)*

- **GĐ1 — Nhập học & Làm quen**: Bến xe Miền Đông/Xóm trọ → xe buýt tuyến 08 → Cổng KHTN Cơ sở 2 nhận Thẻ sinh viên nhựa tại Tòa Điều Hành → nhiệm vụ đầu tiên **"Tìm phòng học & Buổi học đầu tiên"** tại Tòa B / lớp `B204` (`MG-03`, `Q-01`, `MEM-01`), học bốn chỉ số HUD ngay trong buổi học đầu tiên. Làm quen Vy (`Q-02`/`MEM-02`) và Anh Tuấn (`MEM-04`) là nội dung tùy chọn, không chặn tiến trình.
- **GĐ2 — Vòng lặp Sinh tồn & Cày cuốc**: chu kỳ ngày 12 phút thực chia ba ca Sáng/Chiều/Đêm, 4 chỉ số lõi (Xu, Thể lực, Tinh thần, Kiến thức), trạng thái Kiệt sức/Overthinking, 12 nhiệm vụ lặp lại `RQ-01..RQ-12` thuộc ba nhóm cơ chế (Timing & Rhythm, Physics & Movement, Management & Puzzle), cooldown lưu theo ô lưu.
- **Không còn cổng chương, 5 chương cũ, `Q-03..Q-08`, `MG-01/02/04`, `DIA-01` hay `AREA-06/07/08` cũ.** GĐ3–GĐ5 (Gacha, ba khu vực cấm, thi boss, ba ending mới với ba Kỷ niệm người chơi chọn) để giai đoạn sau.

## D-06 — Giá trị và sự kiện quan hệ *(Đã chốt tạm cho GĐ1–GĐ2)*

- Thang 0 (*Mới quen*) → 1 (*Quen biết*) → 2 (*Thân*), trần 2; hiển thị bằng tên & mô tả trong Sổ, không đổi kết thúc hay chặn tiến trình.
- Sự kiện hiện hành: `NPC-01` `+1` ở lựa chọn cảm ơn của `Q-02` (`REL_NPC01_Q02`); `NPC-02` `+1` ở lựa chọn hào hứng của cuộc trò chuyện làm quen (`REL_NPC02_LVL02`). Mỗi sự kiện áp dụng tối đa 1 lần; không còn sự kiện gắn `Q-06`/`Q-07`/Chương 2 cũ.

## D-07 — Minigame và nhiệm vụ lặp lại *(Chốt tạm theo kế hoạch GĐ1–GĐ2)*

- `MG-03` Tìm phòng học: nhận phòng mục tiêu `B204` (Tầng 2, Tòa B) từ bảng/lịch học hoặc NPC, chọn đúng cửa để vào buổi học đầu tiên, chọn sai hiện phản hồi và thử lại ngay ở hành lang; không game over.
- 12 nhiệm vụ lặp lại `RQ-01..RQ-12` chia ba nhóm: Timing & Rhythm (`RQ-01..04`), Physics & Movement (`RQ-05..08`), Management & Puzzle (`RQ-09..12`); mỗi nhiệm vụ có `RepeatableQuestDataSO` với nhóm, đầu vào, chi phí Thể lực, cooldown và phần thưởng.
- Mọi minigame không game over, có nút Gợi ý mở ngay không phạt/không mất bước đã làm. Một số nhiệm vụ có giới hạn thời gian nội bộ của lượt theo kế hoạch nhưng không tạo đồng hồ đếm ngược phạt hay khóa tiến trình.
- Không còn `MG-01`, `MG-02`, `MG-04` trong milestone này.

## D-08 — Ngoại hình và chuẩn tài nguyên *(Đã chốt)*

- Phong cách mỹ thuật thống nhất toàn game (cảnh thế giới 2D, công trình, cây cối, tile nền, nhân vật, đồng phục, NPC, chân dung, tranh Kỷ niệm và khung/nút UI **Cozy Wood**): **3/4 Top-Down 32-bit Hi-Bit Pixel Art** theo [.agents/rules/hibit-32bit-art-style.md](../.agents/rules/hibit-32bit-art-style.md) (`Filter Mode = Point`, `Uncompressed` kể cả `Standalone RGBA32`, `PPU = 48` cho thế giới, `PPU = 96` cho nhân vật/NPC `160×160`, `33.333f` cho UI 9-slice, bảng màu nắng ấm, alpha cứng `0`/`255`, viền 1px tối đổi màu theo vùng); kết hợp **TextMeshPro Dynamic SDF (`Baloo 2` + `Be Vietnam Pro`)** để hiển thị chữ tiếng Việt sắc nét.
- Ghép lớp 4 hướng trên khung chuẩn `160×160 px` (`PPU = 96`, chiều cao nhân vật `~144 px`, điểm chân cố định `(0.5, 6/160)` tương đương `1.6667` đơn vị thế giới): **Giới tính (`Nam` / `Nữ`)** × Tóc theo giới tính × **Trang phục mở rộng động** qua `CharacterAppearanceCatalog` (`outfitId` dạng chuỗi, hiện gồm 6 đồng phục khởi đầu + trang phục Gacha; màu da và mắt dùng mặc định thống nhất, tương thích ngược ô lưu cũ).
- Mọi nhóm tùy chỉnh ngoại hình (tóc, trang phục) và quê quán đều đi kèm **hình ảnh minh họa 32-bit Hi-Bit trực quan (`96×96 px`)** bên cạnh nhãn chữ.

## D-09 — Danh mục trang và hội thoại phụ *(Đã chốt tạm cho GĐ1–GĐ2)*

- 9 trang `MEM-01..09` theo 4 nhóm (Học tập, Bạn bè, Ăn uống, Khám phá). Nguồn đã gán trong GĐ1–GĐ2: `MEM-01` (buổi học đầu tiên ở `B204`), `MEM-02` (làm quen Vy), `MEM-04` (làm quen Anh Tuấn). `MEM-03` và `MEM-05..09` giữ ID ổn định nhưng chưa gán nguồn trong GĐ1–GĐ2, hiển thị trạng thái khóa trung tính "Sẽ mở khóa ở giai đoạn sau." và không còn câu CLB/Chương 2/3 cũ.
- Không còn `DIA-01` (Chương 2 cũ đã tháo bỏ). `DIA-02`/`DIA-03` giữ mã ổn định cho giai đoạn sau, không cộng trang hay quan hệ.

## D-10 — Lưu/tải và vòng đời phiên *(Đã chốt tạm)*

- 3 ô độc lập lưu dạng JSON UTF-8 (`schemaVersion = 2`, tương thích ngược `schemaVersion = 1`) tại `Application.persistentDataPath/Saves/slot_1..3.json`; cài đặt âm lượng dùng chung tại `settings.json`.
- Ghi atomic (`.tmp` → thay thế), tách rõ trạng thái `Empty / Valid / Corrupted`, không tự xóa file lỗi và không báo lưu thành công giả.
- Tự lưu sau xác nhận tạo nhân vật, hoàn tất hội thoại/nhận trang, thắng nhiệm vụ/đặt cooldown, hoàn tất mốc dẫn nhập (`STORY_*`), ngủ trọ, chuyển cảnh và thoát qua menu; rời minigame chưa thắng đặt lại lượt. Giữ `carryingItem` cho luật chơi còn dùng (nếu có) nhưng không còn phụ thuộc `MG-02`/`MG-04`.

## D-11 — Tiếp tục sau kết thúc *(Đã chốt tạm cho giai đoạn sau)*

- Ô đã `endingSeen` giữ nguyên Kỷ niệm/quan hệ/lựa chọn; bấm Tiếp tục cho phép xem lại cảnh gia đình đã lưu mà không reset lượt hay mở lại màn chọn 3 trang. Trong GĐ1–GĐ2, chưa mở cảnh kết thúc/chọn ba trang; `endingSeen` chỉ được bảo toàn nếu có trong dữ liệu lưu.

## D-12 — UI, trợ năng và hiệu năng *(Đã chốt tạm)*

- Độ phân giải hỗ trợ: `1280×720` đến `1920×1080` (`CanvasScaler` tham chiếu `1440×900`, `match = 0.5`), font Dynamic SDF tiếng Việt đủ dấu, màn Tạo nhân vật hiển thị dạng **Modal phong cách game nổi trên nền tổng quan khuôn viên trường**, thông tin quan trọng luôn có chữ và biểu tượng đi kèm (không phụ thuộc riêng màu hoặc âm thanh).

## D-13 — Phát hành và bàn giao *(Chờ chốt kênh nộp bài cuối kỳ)*

- Đóng gói bản Windows chạy độc lập ngoài Unity, offline, không giao dịch trong game.

## D-14 — Cảnh chuyển mốc và dấu vết môi trường *(Đã chốt tạm cho GĐ1–GĐ2)*

- Tin nhắn ngắn của `FAM-01` dùng cho mốc ngày đầu ở Xóm trọ (một lần theo `STORY_PHONE_DAY1_READ`); không còn tin mở Chương 2/3 cũ.
- Dấu vết môi trường còn dùng trong GĐ1–GĐ2: dòng phấn `"Chào lớp mới"` ở `B204` suy ra từ `Q-01`/`CHALK_TRACE_AREA03`. Các dấu vết gắn `Q-06`, `Q-07`, `Q-04` cũ đã bị loại cùng Chương 2–4 cũ.
- Các mốc dẫn nhập dùng cờ `STORY_*` trong `storyFlags` (thẻ tiêu đề, độc thoại, bay camera, `STORY_CARD_STEP`, `STORY_FIRST_LESSON`); `Q-01` được coi tương đương `STORY_FIRST_LESSON` cho ô lưu cũ.

## D-15 — Ưu tiên đối tượng và camera *(Đã chốt tạm)*

- Tốc độ đi bộ cố định chuẩn hóa hướng chéo, bán kính tương tác `1.6` đơn vị chọn 1 mục tiêu ưu tiên gần nhất theo hướng mặt, camera bám nhân vật giữ trong ranh giới bản đồ và làm mờ tán cây/vật che phía trước.
