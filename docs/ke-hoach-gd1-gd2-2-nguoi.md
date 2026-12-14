# Bản Tổng Quát Game & Kế Hoạch Chia Việc 2 Người (Milestone Giai Đoạn 1 & 2)

Tài liệu hợp nhất kiến trúc game dựa trên mã nguồn hiện có trên nhánh `main` và bộ thiết kế bổ sung (giữ nguyên bối cảnh **ĐH Khoa học Tự nhiên — KHTN Cơ sở 2 Đông Hòa** và hai nhánh quê **Bình Định** / **Quảng Ngãi**). Phân công chi tiết cho 2 người tập trung hoàn thiện **Giai đoạn 1 (Nhập học & Làm quen)** và **Giai đoạn 2 (Vòng lặp Sinh tồn & Cày cuốc)** cho cột mốc hiện tại (không ước lượng thời gian).

---

## I. Đối chiếu hiện trạng nhánh `main`

Những thành phần đã triển khai và tái sử dụng trực tiếp trên `main`:

- **Engine & Cấu trúc dự án**: Unity `6000.6.9f1` (`src/`), UI dùng `com.unity.ugui` + TextMeshPro tiếng Việt.
- **Menu chính & 3 ô lưu độc lập**:
  - [MainMenu.unity](../src/Assets/Game/Scenes/MainMenu.unity)
  - [SaveSlotManager.cs](../src/Assets/Game/Save/SaveSlotManager.cs), [GameSession.cs](../src/Assets/Game/Core/GameSession.cs), [SaveSlotData.cs](../src/Assets/Game/Contracts/SaveSlotData.cs)
- **Tạo nhân vật & 2 nhánh quê**:
  - [CharacterCreate.unity](../src/Assets/Game/Scenes/CharacterCreate.unity) — 96 tổ hợp ngoại hình, nhập tên tiếng Việt, chọn quê `BinhDinh` / `QuangNgai` trong [GameIds.cs](../src/Assets/Game/Contracts/GameIds.cs).
- **Hệ thống lõi & UI dùng chung**:
  - Ngữ cảnh đầu vào: [InputContextManager.cs](../src/Assets/Game/Core/InputContextManager.cs) (`Exploration`, `Dialogue`, `Journal`, `Pause`, `MinigameMove`, `MinigameUI`, `TextInput`).
  - Di chuyển & nhân vật: [PlayerExplorer.cs](../src/Assets/Game/Character/PlayerExplorer.cs).
  - Hội thoại & Sổ Kỷ niệm: [DialogueRunner.cs](../src/Assets/Game/Dialogue/DialogueRunner.cs), [MemoryJournalUI.cs](../src/Assets/Game/Journal/MemoryJournalUI.cs) (9 trang `MEM-01..09`).
  - Điện thoại & Minimap: [PhoneOverlayUI.cs](../src/Assets/Game/Chapter1/PhoneOverlayUI.cs) (tin nhắn Mẹ `FAM-01`, Lịch học), [CampusMinimapHud.cs](../src/Assets/Game/Chapter1/CampusMinimapHud.cs).
- **Khuôn viên KHTN CS2 (Đông Hòa) & Chương 1**:
  - [Chapter1_FirstDay.unity](../src/Assets/Game/Scenes/Chapter1_FirstDay.unity), [Chapter1Controller.cs](../src/Assets/Game/Chapter1/Chapter1Controller.cs), [Chapter1SceneBuilder.cs](../src/Assets/Game/Editor/Chapter1SceneBuilder.cs), [CampusSceneBuilder.cs](../src/Assets/CampusPrototype/Editor/CampusSceneBuilder.cs) (cổng trường, sân, hồ trung tâm, căn-tin, Tòa B 3 tầng, lớp B204, `NPC-01` Vy, `NPC-02` Anh Tuấn, `NPC-LECTURER`).
- **Quy chuẩn đồ họa**: **32-bit Hi-Bit Pixel Art** theo [.agents/rules/hibit-32bit-art-style.md](../.agents/rules/hibit-32bit-art-style.md) và [checklist ảnh tham chiếu](../art/checklist-anh-tham-chieu.md). Các asset ngoại cảnh/đồ vật mới còn thiếu sẽ tìm ảnh tham chiếu thực tế trên mạng về dựng sprite đồng bộ chuẩn này.

---

## II. Bản tổng quát game hợp nhất

### 1. Cốt truyện mở đầu (Prologue) & Giữ nguyên 2 quê
- Nhân vật chính là tân sinh viên tỉnh lẻ (chọn quê **Bình Định** hoặc **Quảng Ngãi** ở màn Tạo nhân vật) vừa đặt chân đến **Bến xe Miền Đông** với chiếc balo sờn rách, thùng xốp đặc sản quê mẹ gói và số tiền trợ cấp vỏn vẹn đủ cọc phòng trọ tháng đầu.
- Trước mắt là Học kỳ 1 tại **KHTN Cơ sở 2 (Đông Hòa)** với nỗi lo cơm áo gạo tiền, áp lực tín chỉ và các lời đồn về khu vực bỏ hoang.
- **Vai trò của nhánh quê (`BinhDinh` / `QuangNgai`)**:
  - Mỗi ô lưu đi một quê riêng.
  - Quê đã chọn gắn trực tiếp với thùng xốp đặc sản ở Prologue, tin nhắn động viên của Mẹ (`FAM-01`) trên điện thoại `[P]`, thoại quê hương với NPC, tuyến **Vé Xe Tết** đúng quê và cảnh đoàn tụ cuối kỳ kèm chọn **3 trang Kỷ niệm** (`MEM-01..08`) kể cho gia đình.
- **Mục tiêu tối thượng**: Không bị đuổi học vì nợ môn, tích lũy tài chính, thu thập đủ **3 Mảnh ghép Về Quê** (*Vé Xe Tết*, *Quà Biếu Gia Đình*, *Bùa May Mắn*) và vượt qua **Tuần lễ Thi Cuối Kỳ** để lên chuyến xe cuối năm về quê trước giao thừa.

### 2. Luồng trải nghiệm tổng thể (5 Giai đoạn)

| Giai đoạn | Tên & Nội dung chính | Phạm vi kế hoạch |
| --- | --- | --- |
| **GĐ 1** | **Nhập học & Làm quen (Tutorial - Ngày đầu)**: Xuất hiện tại Bến xe Miền Đông nhận túi đồ tân sinh viên → bắt xe buýt tuyến 08 về Xóm trọ → mở khóa Phòng trọ cá nhân (Save Point) → đến Cổng KHTN CS2 làm thủ tục nhận Thẻ SV nhựa → làm nhiệm vụ *"Tìm phòng học & Buổi học đầu tiên"* (nối vào Tòa B / B204 hiện có), làm quen di chuyển 8 hướng, thoại NPC và đọc 4 chỉ số HUD. | **Milestone hiện tại** |
| **GĐ 2** | **Vòng lặp Sinh tồn & Cày cuốc (Core Farm Loop)**: Mỗi ngày kéo dài **12 phút thực** chia 3 ca (**Ca Sáng**, **Ca Chiều**, **Ca Đêm**). Làm **12 Nhiệm vụ lặp lại** (3 nhóm cơ chế) rải khắp KHTN CS2 và Xóm trọ để kiếm Xu; cân bằng **Thể lực – Tinh thần – Kiến thức** tránh *Kiệt sức* và *Overthinking*. | **Milestone hiện tại** |
| **GĐ 3** | **Hệ thống Gacha & Nâng cấp Trang bị**: Quay thưởng tại *"Máy bán hàng tự động ma thuật"* sau căn-tin KHTN bằng Xu (Common 60%, Rare 25%, Epic 12%, Legendary 3%) gồm 3 Banner: *Trang phục & Thẻ SV (Nhựa/Bạc/Vàng)*, *Công cụ AI*, *Vật phẩm hỗ trợ & Chìa khóa khu vực cấm*. | Giai đoạn sau |
| **GĐ 4** | **Thám hiểm Khu vực Cấm (Stealth & Puzzle)**: Dùng trang bị và chìa khóa xâm nhập 3 khu cấm để lấy 3 Mảnh ghép Về Quê: *Tầng hầm Thư viện* (Hội kín, Vision Cone → Vé Xe Tết), *Tầng thượng Hiệu bộ* (Camera & nối mạch điện 30s, Server → Quà Biếu Gia Đình), *Khu KTX Cũ bỏ hoang* (Đèn pin hết pin, cảm biến âm thanh mảnh kính, minigame Nín thở 8s → Bùa May Mắn). | Giai đoạn sau |
| **GĐ 5** | **Tuần lễ Thi Cuối Kỳ (3 Boss) & Kết thúc**: Đủ 3 mảnh ghép + đạt mốc Kiến thức mở Cổng Hội Đồng Thi với 3 màn Boss (*Thi Thực Hành Code*, *Thi Vấn Đáp Nhóm*, *Thi Lý Thuyết Đại Cương*). Hỗ trợ 3 kết thúc: *Ending 1 (Về Quê Ăn Tết)*, *Ending 2 (Thủ Khoa Tân Sinh Viên)*, *Ending 3 (Ở Lại Học Lại)*. Thắng cuộc bật `isReadyToGoHome = true`, cho phép **Post-Exam Free Roam** trước khi chủ động ra Bến xe Miền Đông nhấn `E` về quê (kèm chọn 3 trang Kỷ niệm kể cho gia đình) và mở khóa **New Game+**. | Giai đoạn sau |

### 3. Hệ thống 4 Chỉ số Lõi (HUD) & Trạng thái bất lợi

1. **Xu (Coins)**: Tiền tệ lưu thông (tiền trọ, mua đồ ăn hồi phục, vé xe buýt, quay Gacha, mua vật phẩm hỗ trợ ở các giai đoạn sau).
2. **Thể Lực (Stamina — Max 100, có thể tăng vĩnh viễn)**: Tiêu hao khi chạy nhanh (`Shift`) và làm thêm chân tay. Hồi qua ăn tại Căn-tin hoặc ngủ tại Phòng trọ. Khi về `0` → **Kiệt sức (Exhausted)**: tốc độ di chuyển giảm 60%, khóa Sprint.
3. **Tinh Thần (Sanity — Max 100)**: Bào mòn khi học thâu đêm, làm quá sức hoặc bị truy đuổi ở khu cấm. Hồi qua trà đá vỉa hè, giải trí, dọn phòng. Khi về `0` → **Overthinking**: màn hình nhiễu xám, tốc độ giảm 50%, tự động lẩm bẩm thoại tiêu cực, khóa học tập và nhận nhiệm vụ.
4. **Kiến Thức (Knowledge — không trần, mốc qua môn 300)**: Tăng qua nghe giảng, học thư viện, giải đố học thuật; cung cấp buff trực tiếp trong Tuần lễ Thi Cuối Kỳ.

### 4. Kiến trúc kỹ thuật & Cấu trúc Scene

- **4 Design Patterns cốt lõi** (áp dụng khung chuẩn ngay từ GĐ 1–2):
  - **Finite State Machine (FSM)**: Quản lý `PlayerExplorer` (`Idle`, `Walk`, `Sprint`, `Exhausted`, `Overthinking`, `Interacting`, `MinigameState`), làm nền mở rộng cho `PatrolGuardAI` ở GĐ 4.
  - **Observer Pattern**: Hệ thống `GameEventManager` tập trung (`C# Actions`) tách rời logic gameplay khỏi `SurvivalHudUI`, `RepeatableQuestManager`, `AudioManager`.
  - **Data-driven ScriptableObject**: `RepeatableQuestDataSO` cấu hình 12 nhiệm vụ (và mở đường cho `GachaItemSO`, `ExamQuestionSO`).
  - **Object Pooling Pattern**: `GenericObjectPool<T>` dùng chung cho nốt QTE, dòng sinh viên căn-tin/mê cung, chướng ngại vật xe buýt và hiệu ứng lặp lại.
- **Cấu trúc Scene**:
  - `MainMenu.unity` & `CharacterCreate.unity` *(đã có trên `main`)*.
  - `Scene_DormStreet.unity` *(mới)*: Bến xe Miền Đông, trạm buýt tuyến 08, xóm trọ, phòng trọ cá nhân (Save Point & Giường ngủ), quán trà đá vỉa hè.
  - `Scene_Campus.unity` *(nâng cấp từ `Chapter1_FirstDay.unity`)*: Toàn cảnh KHTN CS2 (Đông Hòa), cổng trường nhận Thẻ SV & trạm buýt 08, Tòa B 3 tầng, Lớp B204, Căn-tin, Thư viện, Hồ trung tâm/Công viên, Bãi giữ xe.
  - `Scene_ExamBoss.unity` *(triển khai ở GĐ 5)*.

---

## III. Phân chia task chi tiết cho 2 người (Giai đoạn 1 & Giai đoạn 2)

### Quy ước làm việc & tránh xung đột Git
- Mỗi người tạo nhánh riêng từ `main`: `git checkout -b feat/<ten-phan-viec>`.
- Tách rạch ròi theo Scene và thư mục:
  - **Người A** làm chính trên `Scene_DormStreet.unity`, `Core/` (Stats, DayCycle, EventManager), `Character/`, `HUD/`, và 6 Minigame nhóm Timing + Buýt/Trọ.
  - **Người B** làm chính trên `Scene_Campus.unity` (nâng cấp từ `Chapter1_FirstDay.unity`), `Quests/`, `Core/Pooling/`, tìm ảnh tham chiếu + `Art/` 32-bit, và 6 Minigame còn lại.
- Không sửa chéo Scene của người còn lại nếu chưa ghép nhánh; mọi giao tiếp giữa Scene và hệ thống đi qua `Contracts/`, `GameSession` và `GameEventManager`. Mọi file asset/script mới đều phải commit kèm `.meta`.

### Bước 0: Đồng bộ hợp đồng chung (làm & merge lên `main` trước khi tách nhánh)

- [ ] **Nâng cấp [SaveSlotData.cs](../src/Assets/Game/Contracts/SaveSlotData.cs)** (`schemaVersion = 2`, tương thích ngược save v1):
  - Bổ sung trường chỉ số: `coins`, `stamina`, `maxStamina`, `sanity`, `maxSanity`, `knowledge`, `friendlyPoints`.
  - Bổ sung trường tiến trình GĐ 1–2: `dayIndex`, `dayElapsedSeconds`, `hasStudentCard`, `fastTravelDormUnlocked`, `questCooldowns` (danh sách `{ questId, remainingSeconds }`), `isReadyToGoHome`.
- [ ] **Cập nhật [GameIds.cs](../src/Assets/Game/Contracts/GameIds.cs)**:
  - Thêm mã `RQ_01..RQ_12` cho 12 nhiệm vụ lặp lại.
  - Thêm hằng số tên scene (`Scene_MainMenu`, `Scene_CharacterCreate`, `Scene_DormStreet`, `Scene_Campus`) và mã cờ GĐ 1 (`FLAG_PROLOGUE_DONE`, `FLAG_DORM_UNLOCKED`, `FLAG_HAS_STUDENT_CARD`).
- [ ] **Chốt Interface chung cho Minigame (`IMinigame` / `MinigameBase`)** trong `src/Assets/Game/Minigames/Common/`:
  - Định nghĩa `MinigameResult` (thành công/thất bại, bonus delta nếu có) và `StartMinigame(RepeatableQuestDataSO data, Action<MinigameResult> onComplete)`.
  - Tích hợp sẵn khóa/trả `InputContextManager` (`MinigameUI` / `MinigameMove`) để 12 minigame cắm vào cùng một bộ điều phối.

---

### NGƯỜI A — Core Survival Loop, `Scene_DormStreet`, Giai đoạn 1 & 6 Minigame

#### A1. Hệ thống Lõi (Observer, Stats, Chu kỳ Ngày/Ca, Player FSM)
- [ ] **Tạo `GameEventManager.cs`** (`src/Assets/Game/Core/`):
  - Khai báo các `event Action` trung tâm: `OnStatChanged`, `OnShiftChanged`, `OnDayAdvanced`, `OnExhaustedChanged`, `OnOverthinkingChanged`, `OnQuestCompleted`, `OnQuestCooldownUpdated`.
- [ ] **Tạo `PlayerStatsManager.cs`** (`src/Assets/Game/Core/`):
  - Quản lý đọc/ghi `Coins`, `Stamina` (`0..MaxStamina`), `Sanity` (`0..100`), `Knowledge`, `FriendlyPoints` đồng bộ thẳng với `GameSession.Instance.CurrentSlot`.
  - Tự động bật/tắt cờ trạng thái **Kiệt sức** (`Stamina <= 0`) và **Overthinking** (`Sanity <= 0`), phát sự kiện qua `GameEventManager`.
  - Chặn hành động tiêu xu/tiêu thể lực/nhận nhiệm vụ khi không đủ điều kiện hoặc đang bị khóa bởi Overthinking.
- [ ] **Tạo `DayCycleManager.cs`** (`src/Assets/Game/Core/`):
  - Chu kỳ **12 phút thực = 1 ngày game**, chia 3 ca: **Ca Sáng** (0–4p), **Ca Chiều** (4–8p), **Ca Đêm** (8–12p).
  - Cập nhật ánh sáng/màu môi trường theo từng ca; trừ nhẹ Sanity khi học/thức quá ca đêm; hỗ trợ hành động ngủ tại phòng trọ để sang ca mới / ngày mới và tự lưu.
- [ ] **Nâng cấp [PlayerExplorer.cs](../src/Assets/Game/Character/PlayerExplorer.cs) sang mô hình FSM**:
  - Hỗ trợ di chuyển **8 hướng** mượt (`Input.GetAxisRaw`) + **chạy nhanh (`Shift`)** tiêu hao Stamina theo giây.
  - Triển khai các State rõ ràng: `Idle`, `Walk`, `Sprint`, `Exhausted` (tốc độ giảm 60%, khóa Sprint), `Overthinking` (tốc độ giảm 50%), `Interacting`, `MinigameState`.

#### A2. Giao diện HUD Sinh tồn & Hiệu ứng Overthinking
- [ ] **Xây dựng `SurvivalHudUI.cs`** (đồng bộ phong cách UI trong [ExplorationUiBuilder.cs](../src/Assets/Game/Editor/ExplorationUiBuilder.cs)):
  - Hiển thị 4 chỉ số sống còn: **Xu**, thanh **Thể lực**, thanh **Tinh thần**, điểm **Kiến thức** (hiển thị mốc qua môn `300`), đồng hồ **Ngày & Ca (Sáng/Chiều/Đêm)** và trạng thái **Thẻ SV**.
  - Lắng nghe thuần túy từ `GameEventManager` để cập nhật UI (không poll trong `Update`).
- [ ] **Xây dựng `OverthinkingEffectUI.cs`**:
  - Khi `Sanity <= 0`: bật lớp phủ nhiễu xám xịt trên màn hình và hiển thị bong bóng suy nghĩ tiêu cực định kỳ trên đầu nhân vật; tự tắt khi hồi Sanity > 0.

#### A3. Scene Xóm Trọ & Luồng Nhập học Giai đoạn 1 (`Scene_DormStreet.unity`)
- [ ] **Dựng `Scene_DormStreet.unity`** (kèm Editor Builder tương tự [Chapter1SceneBuilder.cs](../src/Assets/Game/Editor/Chapter1SceneBuilder.cs)):
  - **Bến xe Miền Đông**: Điểm spawn đầu game, hộp thoại Prologue nhận túi đồ tân sinh viên + thùng xốp đặc sản đúng quê (`BinhDinh` / `QuangNgai`).
  - **Trạm xe buýt tuyến 08**: Điểm tương tác chuyển cảnh qua lại giữa Bến xe ↔ Xóm trọ ↔ Cổng KHTN CS2 (`Scene_Campus`); tích hợp Fast-Travel về trọ sau khi mở khóa từ Q7.
  - **Xóm trọ & Phòng trọ cá nhân**: Cơ chế mở khóa phòng trọ lần đầu, điểm tương tác **Giường ngủ** (Save Point + hồi Stamina + chuyển ca), điểm kích hoạt Q8 (ban công/thùng rác) & Q11 (quầy pha chế trọ) để gắn minigame.
  - **Quán trà đá vỉa hè**: Đặt sẵn vùng tương tác để Người B gắn minigame Q10.
- [ ] **Nối mạch Tutorial Giai đoạn 1**:
  - Chỉnh luồng sau [CharacterCreate.unity](../src/Assets/Game/Scenes/CharacterCreate.unity) ([GameSession.cs](../src/Assets/Game/Core/GameSession.cs)) đi vào `Scene_DormStreet` → hoàn tất bước Bến xe & Trọ → đi xe buýt sang Cổng KHTN CS2 (`Scene_Campus`) nhận **Thẻ SV nhựa** → nối vào nhiệm vụ *"Tìm phòng học & Buổi học đầu tiên"* tại Tòa B / lớp B204 hiện có.
  - Thêm đoạn hướng dẫn người chơi đọc 4 thanh chỉ số HUD trong buổi học đầu tiên.

#### A4. 6 Minigame Giai đoạn 2 (đặt trong `src/Assets/Game/Minigames/RQ01..04,RQ07..08/`)
1. **Q1 — Học bài thư viện** (*Timing & Rhythm*):
   - Thanh trượt UI dao động theo `Mathf.PingPong`, bắt `Space` kiểm tra tọa độ `RectTransform` trúng vùng xanh; hụt 3 lần sẽ ngủ gục.
   - Thưởng: `+80 Xu`, `+25 Kiến thức` | Cooldown: `5 phút`.
2. **Q2 — Tập thể dục công viên** (*Timing & Rhythm*):
   - State Machine gõ luân phiên phím `A` và `D` theo nhịp tim, tính độ lệch `DeltaTime` phân loại `Perfect / Good / Miss`.
   - Thưởng: `+70 Xu`, `+5 Max Stamina vĩnh viễn` | Cooldown: `5 phút`.
3. **Q3 — Nghe giảng trên lớp** (*Timing & Rhythm*):
   - Hệ thống QTE nốt mũi tên xuất hiện theo Rhythm Track (tái sử dụng `GenericObjectPool<T>` của Người B), đối chiếu mảng `KeyCode`.
   - Thưởng: `+80 Xu`, `+30 Kiến thức` | Cooldown: `5 phút`.
4. **Q4 — Đăng ký tín chỉ** (*Timing & Rhythm*):
   - Đồng hồ đếm ngược đến `00:00:00`, bấm `F5` và click 2D nút *"Đăng Ký Nhanh"* trong cửa sổ kích hoạt `150ms`.
   - Thưởng: `+120 Xu` | Cooldown: `10 phút`.
5. **Q7 — Đón xe buýt giờ chót** (*Physics & Movement*):
   - Runner cuộn ngang 10 giây né vũng nước mưa, chướng ngại vật gây Stun (dùng `GenericObjectPool<T>`).
   - Thưởng: `+90 Xu`, mở khóa **Fast-Travel về trọ** | Cooldown: `4 phút`.
6. **Q8 — Dọn phòng & Đổ rác** (*Physics & Movement*):
   - Đứng từ ban công phòng trọ ngắm góc và lực ném túi rác vào xe rác bên dưới: vẽ quỹ đạo parabol dự đoán, dùng `AddForce(Vector2)` có vector gió quạt máy.
   - Thưởng: `+60 Xu`, `+30 Hồi Sanity` | Cooldown: `4 phút`.

---

### NGƯỜI B — Quest Framework, Mở Rộng KHTN CS2, Tìm Asset & 6 Minigame Còn Lại

#### B1. Hệ thống Nhiệm vụ Lặp lại & Object Pooling
- [ ] **Tạo `RepeatableQuestDataSO.cs`** (`ScriptableObject`) và **12 file `.asset`** (`RQ_01` → `RQ_12`) chứa đầy đủ thông số: ID, tên, mô tả, nhóm cơ chế, phần thưởng (`Coins`, `Stamina`, `MaxStamina`, `Sanity`, `Knowledge`, `Friendly`), chi phí Stamina, thời gian Cooldown.
- [ ] **Tạo `RepeatableQuestManager.cs`**:
  - Kiểm tra điều kiện nhận quest (chặn nếu đang Overthinking, kiểm tra Stamina đủ nếu quest tiêu hao thể lực, kiểm tra hết Cooldown).
  - Đếm lùi cooldown theo thời gian chơi và đồng bộ vào `SaveSlotData.questCooldowns` để lưu/tải không reset cooldown.
  - Phát thưởng qua `PlayerStatsManager`, bắn `GameEventManager.OnQuestCompleted`, đảm bảo không phát thưởng lặp.
- [ ] **Tạo `GenericObjectPool<T>.cs`** (`src/Assets/Game/Core/Pooling/`):
  - Pool dùng chung cho toàn dự án (nốt QTE của Q3, sinh viên đi ngược chiều Q5/Q6, chướng ngại vật xe buýt Q7, hiệu ứng UI/particle).
- [ ] **Tạo `RepeatableQuestInteractable.cs` & UI trạng thái nhiệm vụ**:
  - Hiển thị trạng thái tại điểm nhận (Sẵn sàng / Đang hồi chiêu `mm:ss` / Khóa do Overthinking) và đồng bộ marker mục tiêu lên [CampusMinimapHud.cs](../src/Assets/Game/Chapter1/CampusMinimapHud.cs).

#### B2. Mở rộng khuôn viên KHTN CS2 (`Scene_Campus.unity`)
- [ ] **Nâng cấp [Chapter1_FirstDay.unity](../src/Assets/Game/Scenes/Chapter1_FirstDay.unity) thành `Scene_Campus.unity`** (giữ toàn bộ công trình Đông Hòa, Tòa B 3 tầng, B204, Vy, Anh Tuấn):
  - **Cổng KHTN CS2**: Bổ sung bàn thủ tục cấp **Thẻ SV nhựa** (GĐ 1) và trạm **Xe buýt 08** chuyển sang `Scene_DormStreet`.
  - **Căn-tin KHTN**: Thêm quầy mua đồ ăn bằng Xu để hồi **Stamina** + điểm nhận minigame Q6 (Bưng khay cơm).
  - **Thư viện KHTN**: Điểm bàn học nhận Q1 (Học bài) và khu máy/bảng thông báo nhận Q4 (Đăng ký tín chỉ).
  - **Hồ trung tâm / Công viên**: Tuyến chạy quanh hồ gắn Q2 (Tập thể dục công viên).
  - **Bãi giữ xe KHTN**: Bổ sung khu vực xe máy gắn Q12 (Xếp xe bãi giữ xe).
  - **Hành lang / Sân trường**: Điểm nhận Q5 (Tìm phòng học lặp lại) và bố trí nhóm NPC sinh viên nền phục vụ Q9 (Làm quen bạn mới).

#### B3. Tìm ảnh tham chiếu trên mạng & Dựng Asset 32-bit Hi-Bit Pixel Art
- [ ] **Tìm ảnh tham chiếu thực tế trên mạng** cho các hạng mục chưa có trong kho (lưu ảnh thô vào `art/references/` — đã gitignore) và cập nhật [art/checklist-anh-tham-chieu.md](../art/checklist-anh-tham-chieu.md):
  - *Bối cảnh & công trình mới*: Bến xe Miền Đông, xe buýt tuyến 08 TP.HCM, dãy phòng trọ Làng Đại học, quán trà đá vỉa hè, quầy ăn căn-tin KHTN, bãi giữ xe sinh viên.
  - *Đồ vật & icon HUD*: Thùng xốp đặc sản (Bình Định / Quảng Ngãi), Thẻ SV nhựa KHTN, icon 4 chỉ số (Xu, Thể lực, Tinh thần, Kiến thức), icon Ca Sáng/Chiều/Đêm, khay cơm sườn trứng, nguyên liệu cà phê, xe máy top-down cho puzzle bãi xe.
- [ ] **Chuyển đổi & import sprite vào Unity** (`src/Assets/Game/Art/`):
  - Tuân thủ nghiêm ngặt [.agents/rules/hibit-32bit-art-style.md](../.agents/rules/hibit-32bit-art-style.md) (Point filter, không nén, đồng bộ PPU, giữ đủ file `.meta`) để cả hai người sử dụng ngay trên scene và UI.

#### B4. 6 Minigame Giai đoạn 2 (đặt trong `src/Assets/Game/Minigames/RQ05..06,RQ09..12/`)
1. **Q5 — Tìm phòng học (lặp lại)** (*Physics & Movement*):
   - Đồng hồ 60 giây, điều khiển top-down chạy qua mê cung dãy A/B/C né nhóm sinh viên đi ngược chiều có va chạm vật lý `Rigidbody2D` đẩy lùi (dùng `GenericObjectPool<T>`).
   - Thưởng: `+50 Xu` | Cooldown: `3 phút`.
2. **Q6 — Bưng khay cơm căn-tin** (*Physics & Movement*):
   - Mô phỏng con lắc ngược ảo (Virtual Inverted Pendulum), giữ thăng bằng khay đồ ăn bằng phím Mũi tên Trái/Phải trong khi vượt qua dòng sinh viên căn-tin.
   - Thưởng: `+70 Xu`, `+20 Hồi Stamina` | Cooldown: `4 phút`.
3. **Q9 — Làm quen bạn mới** (*Quản lý & Giải đố*):
   - Hệ thống thoại đa nhánh đọc biểu cảm và khớp Tag sở thích NPC (*Mọt sách / Game thủ / Hướng nội*) để chọn câu mở đầu phù hợp.
   - Thưởng: `+60 Xu`, `+10 Điểm Thân Thiện` | Cooldown: `4 phút`.
4. **Q10 — Trà đá vỉa hè** (*Quản lý & Giải đố*):
   - Chọn thẻ bài hội thoại *"bắt trend"* đúng chủ đề, kèm cơ chế còi hú cảnh báo phải rời chỗ kịp lúc né lực lượng tuần tra trật tự đô thị.
   - Thưởng: `+90 Xu`, `+50 Hồi Sanity` | Cooldown: `6 phút`.
5. **Q11 — Pha chế cà phê trọ** (*Quản lý & Giải đố*):
   - Ghi nhớ công thức khách gọi và kéo thả chính xác 3–5 nguyên liệu trong giới hạn 5 giây (so khớp chuỗi `string[]` công thức).
   - Thưởng: `+150 Xu`, tiêu hao `-30 Stamina` | Cooldown: `6 phút`.
6. **Q12 — Xếp xe bãi giữ xe** (*Quản lý & Giải đố*):
   - Giải đố dạng Klotski / Rush Hour trên lưới ma trận 2D Grid kéo đẩy xe máy theo trục ngang/dọc mở lối thoát cho xe của mình.
   - Thưởng: `+85 Xu` | Cooldown: `5 phút`.

---

## IV. Tiêu chí nghiệm thu Milestone (Giai đoạn 1 & Giai đoạn 2)

1. **Thông luồng Giai đoạn 1**: `MainMenu` → `CharacterCreate` (chọn Bình Định hoặc Quảng Ngãi) → `Scene_DormStreet` (Bến xe Miền Đông → Xe buýt 08 → Phòng trọ Save Point) → `Scene_Campus` (Cổng KHTN CS2 nhận Thẻ SV nhựa → Tìm lớp B204 & Buổi học đầu tiên) chạy liền mạch, không lỗi input hay chuyển scene.
2. **Vòng lặp Sinh tồn Giai đoạn 2**: Chu kỳ 12 phút (Sáng/Chiều/Đêm) chạy đúng; 4 chỉ số HUD cập nhật tức thì qua Observer; kích hoạt và phục hồi đúng cơ chế **Kiệt sức** (`Stamina = 0`) và **Overthinking** (`Sanity = 0`); ăn căn-tin / ngủ trọ / trà đá hồi chỉ số chính xác.
3. **Đủ 12 Minigame & Lưu/Tải an toàn**: Toàn bộ 12 minigame vào/thoát `InputContextManager` sạch sẽ, cộng/trừ đúng phần thưởng, đếm cooldown chính xác và bảo toàn trạng thái qua Lưu/Tải trên cả 3 ô lưu độc lập (không thưởng lặp, không reset cooldown).
4. **Chuẩn hóa đồ họa & kỹ thuật**: Asset mới dựng từ ảnh tham chiếu tuân thủ 32-bit Hi-Bit Pixel Art, không thiếu `.meta`, không lỗi compile hoặc Play Mode verifier trên Unity `6000.6.9f1`.
