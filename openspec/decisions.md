# Các quyết định còn mở

Trạng thái: các mục P0 phục vụ triển khai đã được **Chốt tạm theo đề xuất GDD** (nhóm có thể tinh chỉnh lại sau trong file dữ liệu/config). Nguồn: [GDD](../Nhom13-Proposal.md).

## D-01 — Công cụ và môi trường *(Đã chốt tạm)*

- Unity **6000.6.9f1** (project tại `src/`), C#, PC Windows 64-bit, Built-in 2D + `com.unity.ugui` (TextMeshPro Dynamic SDF tiếng Việt) + `com.unity.modules.tilemap`.

## D-02 — Điều khiển và quyền ưu tiên đầu vào *(Đã chốt tạm)*

- `WASD` / phím mũi tên: di chuyển (hoạt động khi khám phá và trong `MG-01`/`MG-02`/`MG-03`; khóa khi thoại, sổ, tạm dừng, bản đồ, nhập tên và `MG-04`).
- `E` hoặc Click: tương tác đối tượng đang chọn; `Enter`/Click tiếp thoại (lần 1 hiện hết dòng, lần 2 sang dòng mới).
- `Tab`: mở/đóng Sổ Kỷ niệm khi đang khám phá (không dùng cho xem phiếu `MG-01`).
- `Esc`: đóng bảng hiện tại hoặc bật/tắt menu Tạm dừng (không tự thoát minigame khi đang xem Gợi ý).
- Nút Gợi ý đặt cố định ở góc HUD trong cả 4 minigame, mở ngay không phạt/không đặt lại lượt.

## D-03 — Khảo sát trường và nội dung hai quê *(Chốt tạm cho triển khai song song)*

- Ngoại thất toàn khuôn viên KHTN cơ sở 2 giản lược (`AREA-02`) nối 6 địa điểm hoạt động (`AREA-01..06`); chỉ dựng nội thất phục vụ gameplay.
- Bình Định (`AREA-07`): chợ Tết Quy Nhơn/Bình Định (hoa mai vàng, bánh ít lá gai, nem chợ Huyện, bún chả cá), đường quê nắng gió biển, nhà gia đình.
- Quảng Ngãi (`AREA-08`): do Người 2 hoàn thiện chi tiết đặc trưng riêng (chợ quê, sông Trà, mạch nha/don), không lẫn Bình Định.

## D-04 — Nhân vật và biên kịch *(Đã chốt — có thể sửa trong `Content/Npcs.json`)*

- Đúng 2 NPC chính: `NPC-01` = **Vy** (bạn cùng lớp — nữ, tóc dài, đeo kính gọng nhỏ, mặc đồng phục Polo Trắng KHTN `outfit_khtn_white`), `NPC-02` = **Tuấn** (anh khóa trên / hoạt động trường & căng tin — nam, mặc áo `outfit_fit_cntt`); `FAM-01` = **Mẹ** (người gửi tin giữa các chương và đón ở quê).
- **Mở rộng theo quyết định nhóm**: màn Tạo nhân vật cho phép người chơi chọn thêm **Giới tính (`Nam` / `Nữ`)** ngoài tên, tóc, mắt, màu da, trang phục và quê.

## D-05 — Cổng chương và quest *(Đã chốt tạm theo bảng đề xuất)*

- 5 chương theo thứ tự: `1→2` sau `Q-01 + Q-02`; `2→3` sau `Q-06`; `3→4` sau `Q-03` (khép cùng `Q-07`); `4→5` sau `Q-04`. `Q-08` mở ở Ch.2–4 và không chặn chương. `Q-05` khép khi xác nhận 3 trang theo `MEC-09`.

## D-06 — Giá trị và sự kiện quan hệ *(Đã chốt tạm theo đề xuất)*

- Thang 0 (*Mới quen*) → 1 (*Quen biết*) → 2 (*Thân*), trần 2; hiển thị bằng tên & mô tả trong Sổ, không đổi hướng kết P0.
- `NPC-01`: `+1` ở lời đáp quan tâm `Q-02`, `+1` khi hoàn tất giao ly `Q-06`. `NPC-02`: `+1` ở lời đáp quan tâm cuối Ch.2, `+1` khi hoàn tất giao sách `Q-07`. Mỗi sự kiện áp dụng tối đa 1 lần.

## D-07 — Tham số và phục hồi minigame *(Đã chốt tạm theo đề xuất)*

- `MG-01`: 2 phiếu/lượt, sai trả món về quầy, rời giữa lượt làm lại cả 2.
- `MG-02`: 3 kệ có biển chữ + biểu tượng, chọn 1 sách đúng cả mã và tên, sai không tráo đáp án, có ghi chú người học trước.
- `MG-03`: nhận phòng mục tiêu từ bảng ở cổng hoặc `NPC-01`, sai cửa thử lại ngay tại hành lang.
- `MG-04`: phiếu 2 bước chọn theo thứ tự trong 3 nguyên liệu, sai xóa lựa chọn đơn hiện tại, không áp dụng biến thể bấm nhịp 30% trong P0.
- Cả 4 minigame không đếm ngược, nút Gợi ý mở ngay không phạt/không mất bước.

## D-08 — Ngoại hình và chuẩn tài nguyên *(Đã chốt)*

- Phong cách mỹ thuật thống nhất toàn game (cảnh thế giới 2D, công trình, cây cối, tile nền, nhân vật, đồng phục, NPC, chân dung, tranh Kỷ niệm và khung/nút UI **Cozy Wood**): **3/4 Top-Down 32-bit Hi-Bit Pixel Art** theo [.agents/rules/hibit-32bit-art-style.md](../.agents/rules/hibit-32bit-art-style.md) (`Filter Mode = Point`, `Uncompressed`, `PPU = 48` cho thế giới/nhân vật, `33.333f` cho UI 9-slice, bảng màu nắng ấm, alpha cứng `0`/`255`, viền 1px tối đổi màu theo vùng); kết hợp **TextMeshPro Dynamic SDF (`Baloo 2` + `Be Vietnam Pro`)** để hiển thị chữ tiếng Việt sắc nét.
- Ghép lớp 4 hướng trên khung chuẩn `80×80 px` (chiều cao nhân vật `~72 px`, điểm chân cố định `(0.5, 3/80)`): **Giới tính (`Nam` / `Nữ`)** × Tóc theo giới tính × Mắt (*Mắt tròn* / *Đeo kính*) × Màu da (*Sáng ấm* / *Ngăm miền Trung*) × **Trang phục mở rộng động** qua `CharacterAppearanceCatalog` (`outfitId` dạng chuỗi, hiện gồm 6 đồng phục KHTN & các khoa: *Polo KHTN*, *Polo Trắng KHTN*, *Áo FIT CNTT*, *Polo Đỏ HSV*, *Áo Khoa Sinh học*, *Áo khoác xanh*; nạp thêm mẫu áo mới không cần sửa code).
- Mọi nhóm tùy chỉnh ngoại hình (tóc, mắt, tông da, trang phục) và quê quán đều đi kèm **hình ảnh minh họa 32-bit Hi-Bit trực quan** bên cạnh nhãn chữ.

## D-09 — Danh mục trang và hội thoại phụ *(Đã chốt tạm theo đề xuất)*

- 9 trang `MEM-01..09` theo 4 nhóm (Học tập, Bạn bè, Ăn uống, Khám phá); 5 trang học kỳ bắt buộc `MEM-01/02/03/05/07`; `MEM-09` mở sau cảnh chợ Ch.5 và không chọn để kể học kỳ.
- `DIA-01/02/03` mở lần lượt sau `MEM-03/05/08`, không cộng trang hay quan hệ.

## D-10 — Lưu/tải và vòng đời phiên *(Đã chốt tạm)*

- 3 ô độc lập lưu dạng JSON UTF-8 (`schemaVersion = 1`) tại `Application.persistentDataPath/Saves/slot_1..3.json`; cài đặt âm lượng dùng chung tại `settings.json`.
- Ghi atomic (`.tmp` → thay thế), tách rõ trạng thái `Empty / Valid / Corrupted`, không tự xóa file lỗi và không báo lưu thành công giả.
- Tự lưu sau xác nhận tạo nhân vật, thắng trọn minigame (giữ `carryingItem` cho `MG-02`/`MG-04`), khép quest/nhận trang/chuyển chương và thoát qua menu; rời minigame chưa thắng đặt lại lượt.

## D-11 — Tiếp tục sau kết thúc *(Đã chốt tạm)*

- Ô đã `ENDING_SEEN` giữ nguyên Kỷ niệm/quan hệ/lựa chọn; bấm Tiếp tục cho phép xem lại cảnh gia đình đã lưu mà không reset lượt hay mở lại màn chọn 3 trang.

## D-12 — UI, trợ năng và hiệu năng *(Đã chốt tạm)*

- Độ phân giải hỗ trợ: `1280×720` đến `1920×1080` (`CanvasScaler` tham chiếu `1440×900`, `match = 0.5`), font Dynamic SDF tiếng Việt đủ dấu, màn Tạo nhân vật hiển thị dạng **Modal phong cách game nổi trên nền tổng quan khuôn viên trường**, thông tin quan trọng luôn có chữ và biểu tượng đi kèm (không phụ thuộc riêng màu hoặc âm thanh).

## D-13 — Phát hành và bàn giao *(Chờ chốt kênh nộp bài cuối kỳ)*

- Đóng gói bản Windows chạy độc lập ngoài Unity, offline, không giao dịch trong game.

## D-14 — Cảnh chuyển chương và dấu vết môi trường *(Đã chốt tạm)*

- Giữ tin nhắn ngắn của `FAM-01` ở các điểm chuyển chương và 4 dấu vết môi trường (`Q-01` phấn `"Chào lớp mới"`, `Q-06` tờ sinh hoạt + ly nước, `Q-07` sách trên bàn, `Q-04` slide nhóm) suy ra từ cờ quest đã lưu.

## D-15 — Ưu tiên đối tượng và camera *(Đã chốt tạm)*

- Tốc độ đi bộ cố định chuẩn hóa hướng chéo, bán kính tương tác `1.6` đơn vị chọn 1 mục tiêu ưu tiên gần nhất theo hướng mặt, camera bám nhân vật giữ trong ranh giới bản đồ và làm mờ tán cây/vật che phía trước.
