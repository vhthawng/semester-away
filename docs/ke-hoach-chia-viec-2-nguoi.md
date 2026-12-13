# Kế hoạch chia việc 2 người — Học Kỳ Đầu Tiên (P0)

Tài liệu phân công công việc song song theo **luồng dọc (end-to-end)** cho nhóm 2 người, bám đủ 9 capability P0 trong [openspec/README.md](../openspec/README.md) và [proposal.md](../proposal.md).

- **Engine**: Unity **6000.6.9f1** (`src/`).
- **UI Framework**: **uGUI (`com.unity.ugui`) + TextMeshPro** tiếng Việt Dynamic SDF.
- **Bản nháp tham khảo**: `src/Assets/CampusPrototype/` (chỉ để xem lại bố cục/tỉ lệ; toàn bộ mã chính nằm trong `src/Assets/Game/`).
- **Tầng hợp đồng dùng chung**: `src/Assets/Game/Contracts/` (`GameIds.cs`, `PlayerProfile.cs`, `SaveSlotData.cs`, `IGameSession.cs`). Cả hai người giữ nguyên bộ mã ID chuẩn `Q-01..08`, `MG-01..04`, `MEM-01..09`, `DIA-01..03`, `AREA-01..08`, `NPC-01..02`, `FAM-01`, `ENDING_SEEN`.

## 1. Phân chia 50 / 50 toàn bộ phạm vi P0

| Hạng mục P0 | **Người 1 — Nửa đầu học kỳ + Quê Bình Định** | **Người 2 — Nửa sau học kỳ + Quê Quảng Ngãi** |
| --- | --- | --- |
| **Chương** | Ch.1 (Ngày đầu) + Ch.2 (Hòa nhập) + Ch.5 (Bình Định) | Ch.3 (Giữa kỳ) + Ch.4 (Cuối kỳ) + Ch.5 (Quảng Ngãi) |
| **NPC chính** | `NPC-01` (Minh — bạn cùng lớp) | `NPC-02` (Chị Lan — khóa trên) |
| **4 Minigame** | `MG-03` (Tìm phòng) + `MG-04` (Pha nước) | `MG-02` (Tìm sách) + `MG-01` (Bưng món — tùy chọn) |
| **Quest** | `Q-01`, `Q-02`, `Q-06` | `Q-03`/`Q-07`, `Q-04`, `Q-08` (phụ) |
| **6 Địa điểm trường** | `AREA-01` (Cổng), `AREA-03` (Giảng đường), `AREA-06` (Quán nước/Khu sinh hoạt) | `AREA-02` (Ngoại thất toàn khuôn viên), `AREA-04` (Thư viện), `AREA-05` (Căng tin) |
| **2 Nhánh quê** | `AREA-07` — **Bình Định** | `AREA-08` — **Quảng Ngãi** |
| **9 Kỷ niệm & thoại phụ** | `MEM-01`, `MEM-02`, `MEM-03`, `DIA-01`, `MEM-09` (Bình Định) + 8 lời kể gia đình Bình Định (`MEM-01..08`) | `MEM-04`, `MEM-05`, `MEM-06`, `MEM-07`, `MEM-08`, `DIA-02`, `DIA-03`, `MEM-09` (Quảng Ngãi) + 8 lời kể gia đình Quảng Ngãi (`MEM-01..08`) |
| **Hệ thống nền** | Tạo nhân vật (Giới tính + ngoại hình + quê) + Menu chính & 3 ô lưu độc lập + Hội thoại/Quan hệ + Sổ Kỷ niệm (`Tab`) | Cổng chương/Mục tiêu + Tạm dừng & Bản đồ trường tĩnh + Màn chọn 3 trang cuối (`MEC-09`) & Danh đề (`ENDING_SEEN`) + Ánh sáng theo cảnh & Âm thanh 3 kênh + Build Windows |

## 2. Danh sách nhiệm vụ — Người 1 (theo thứ tự thực hiện)

1. **Bước 0**: Chốt tạm [openspec/decisions.md](../openspec/decisions.md), cài `com.unity.ugui` + TMP tiếng Việt, dựng `src/Assets/Game/Contracts/` và `src/Assets/Game/UI/Common/`.
2. **Bước 2 (làm trước)**: `add-character-creation` — Màn tạo nhân vật uGUI (`CharacterCreate.unity`): tên tiếng Việt, **Giới tính (Nam/Nữ)**, tóc, mắt/kính, màu da, **kho trang phục mở rộng động** (`CharacterAppearanceCatalog`), chọn quê Bình Định/Quảng Ngãi, khung xem trước 4 hướng + đi thử, bảo toàn dữ liệu khi hủy.
3. **Bước 1**: `add-save-slots-and-menu` — `SaveService` 3 ô lưu JSON độc lập (ghi atomic, tách Empty/Valid/Corrupted, không báo lưu giả, không nhân đôi thưởng) + `MainMenu.unity` nối sang `CharacterCreate.unity`.
4. **Bước 3**: `add-exploration-dialogue-journal` — `InputContextManager`, di chuyển 4 hướng + tương tác, `DialogueRunner` + quan hệ 1 lần/sự kiện, Sổ Kỷ niệm mở bằng `Tab` (9 trang + mục xem quan hệ 2 NPC).
5. **Bước 4**: `add-chapter1-first-day` — `AREA-01` Cổng, `AREA-03` Giảng đường, `NPC-01`, `Q-01` + `MG-03` (Tìm phòng, không timer, có Gợi ý), `Q-02`, `MEM-01/02`, dấu phấn bảng `"Chào lớp mới"`.
6. **Bước 5**: `add-chapter2-integration` — `AREA-06` Quán nước/Khu sinh hoạt, `Q-06` + `MG-04` (Pha nước 2 bước, tách rạch ròi thắng MG ↔ đang mang ly ↔ giao ly khép quest), `MEM-03`, `DIA-01`, dấu tờ sinh hoạt.
7. **Bước 6**: `add-hometown-binh-dinh` — `AREA-07` Chợ Tết Bình Định (mở `MEM-09` 1 lần) → đường về nhà tùy chọn → nhà gặp `FAM-01` + 8 cặp lời kể/phản hồi riêng cho `MEM-01..08`.

## 3. Danh sách nhiệm vụ — Người 2 (bàn giao song song)

1. **Task 2.1**: Ngoại thất toàn khuôn viên KHTN cơ sở 2 giản lược (`AREA-02`), hệ thống cổng chương (`LVL-01..05`), menu Tạm dừng và **Bản đồ trường tĩnh** (mở từ Tạm dừng ở Ch.1–4, đóng về Tạm dừng, ẩn hoàn toàn ở Ch.5 quê).
2. **Task 2.2**: Chương 3 — `AREA-04` Thư viện, `NPC-02`, `Q-03`/`Q-07` + `MG-02` (Tìm sách 3 kệ đối chiếu mã+tên, tách thắng ↔ đang mang sách ↔ giao sách khép đồng thời `Q-03`/`Q-07`), `MEM-05`, `MEM-06`, `DIA-02`, dấu sách trên bàn.
3. **Task 2.3**: Tuyến phụ `AREA-05` Căng tin (`Q-08` + `MG-01` Bưng món mở ở Ch.2–4, `MEM-04`, bỏ qua không chặn đường chính) & Chương 4 (`Q-04` nghe `HEARD_01`/`HEARD_02` bất kỳ thứ tự → họp ở sân → `MEM-07`, `MEM-08`, `DIA-03`, dấu slide nhóm).
4. **Task 2.4**: `AREA-08` Quê Quảng Ngãi (Chợ mở `MEM-09` → đường về nhà → nhà gặp `FAM-01` + 8 lời kể riêng Quảng Ngãi) + **Màn chọn 3 Kỷ niệm cuối (`MEC-09`)** dùng chung cho cả 2 quê + Danh đề (`ENDING_SEEN`).
5. **Task 2.5**: Ánh sáng cố định theo chương/cảnh, `AudioManager` 3 kênh (Tổng/Nhạc/Hiệu ứng, không lồng tiếng) và đóng gói bản build Windows chạy ngoài Unity.

## 4. Điểm ghép & nghiệm thu cuối

- Khi ghép 2 nhánh: nối cổng chuyển `LVL-02 → LVL-03`, gắn `Ending_BinhDinh.json` (`IHometownEndingProvider`) vào màn `MEC-09` của Người 2, và đăng ký đầy đủ các scene vào `EditorBuildSettings`.
- Nghiệm thu bản Windows trên 3 ô lưu: Ô 1 đi hết đường chính nhánh **Bình Định** (bỏ `Q-08/MG-01`); Ô 2 đi hết cả tuyến phụ nhánh **Quảng Ngãi**; kiểm thử thoát/tải lại khi mang sách/ly và trước/sau xác nhận 3 trang kể.
