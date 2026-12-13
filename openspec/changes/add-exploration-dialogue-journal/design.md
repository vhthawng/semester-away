# Design: Hệ thống Khám phá, Tương tác, Hội thoại/Quan hệ & Sổ Kỷ niệm

## Kiến trúc kỹ thuật

### 1. Ngữ cảnh đầu vào (`InputContextManager`)
- Định nghĩa enum `InputContext`: `Exploration`, `Dialogue`, `Journal`, `Pause`, `MinigameMove`, `MinigameUI`, `TextInput`.
- Cung cấp `CanMove`, `CanInteract`, `CanToggleJournal` và sự kiện `OnContextChanged`.
- `PlayerExplorer` kiểm tra `InputContextManager.CanMove` mỗi khung hình; khi chuyển khỏi `Exploration` (hoặc `MinigameMove`), vận tốc nhân vật lập tức về `Vector2.zero` và dừng hoạt ảnh bước đi.
- `InteractionDetector` chỉ cho bấm `E` khi `InputContext == Exploration`.
- `MemoryJournalUI` chỉ cho bật/tắt bằng `Tab` khi `InputContext` là `Exploration` hoặc `Journal` (và `Esc` để đóng khi đang ở `Journal`). Không bao giờ kích hoạt đồng thời thao tác minigame hay xuyên input xuống cảnh chơi.

### 2. Phát hiện & Tương tác (`IInteractable` + `InteractionDetector`)
- Giao diện `IInteractable`: `InteractableId`, `PromptLabel`, `InteractionAnchor`, `CanInteract`, `Interact(PlayerExplorer player)`.
- `InteractionDetector` quét các `IInteractable` trong bán kính `1.6f` (theo `D-15`), tính điểm ưu tiên theo khoảng cách và hướng mặt hiện tại của nhân vật, chọn **đúng 1 mục tiêu duy nhất**, hiển thị nhãn gợi ý Cozy Wood (`[E] <PromptLabel>`).
- Thành phần dựng sẵn: `NpcInteractable` (gắn cho `NPC-01` Vy & `NPC-02` Tuấn với sprite 4 hướng, tự xoay mặt về phía người chơi khi nói chuyện) và `SignInteractable` (bảng tin trường).

### 3. Hệ thống Hội thoại & Quan hệ (`DialogueRunner` + `DialogueCanvas` uGUI)
- Dữ liệu kịch bản nằm trong `src/Assets/Game/Resources/Content/Dialogues/*.json` (`DialogueGraph`, `DialogueNode`, `DialogueChoice`, `DialogueEffects`).
- Hỗ trợ thay thế `{playerName}`, `{hometown}` theo `GameSession.CurrentSlot.profile`.
- **Hiệu ứng chạy chữ (GDD 9.3 / D-02)**: nhấn `Enter` / `Space` / Click lần 1 hoàn thành tức thì dòng chữ hiện tại; nhấn lần 2 mới chuyển sang dòng kế tiếp (hoặc hiển thị danh sách nút lựa chọn).
- **Lựa chọn & Hiệu ứng cuối thoại**:
  - Mỗi lựa chọn có thể chuyển đến nhánh phản hồi riêng và/hoặc đăng ký hiệu ứng (đặt cờ cốt truyện `storyFlags`, cộng quan hệ qua `relationshipEventId` + `npcId` + `delta`).
  - Mọi phần thưởng (`unlockMemoryId`, `completeQuestId`, `relationshipEventId`) được áp dụng qua các hàm **idempotent** trên `GameSession` và **chỉ ghi nhận khi người chơi đi tới nút kết thúc thoại** (hủy/thoát giữa chừng không phát thưởng).
  - Sau khi hoàn tất thoại có thay đổi trạng thái, tự động gọi `GameSession.Instance.SaveCurrentSlot()`.

### 4. Sổ Kỷ niệm (`MemoryCatalog` + `MemoryJournalUI` + `MemoryToastUI`)
- `MemoryCatalog` (ScriptableObject) giữ cố định đúng 9 mục `MEM-01..09` theo 4 nhóm (*Học tập*, *Bạn bè*, *Ăn uống*, *Khám phá*) kèm `sprite` minh họa, `title`, `category`, `lockedHint`, `reflectionText`, `isSemesterMemory` (`MEM-09` có `isSemesterMemory = false`), cùng hồ sơ 2 NPC chính (`NPC-01` Vy, `NPC-02` Tuấn) với chân dung và mô tả theo 3 mức quan hệ (`0 = Mới quen`, `1 = Quen biết`, `2 = Thân`).
- `MemoryJournalUI` đọc trực tiếp từ `GameSession.CurrentSlot` mỗi khi mở hoặc đổi ô lưu:
  - **Tab Kỷ niệm**: lưới 9 ô `MEM-01..09` + khung chi tiết bên phải. Ô chưa mở hiện `???` + gợi ý chung; ô đã mở hiện tranh minh họa, tiêu đề, nhóm, đoạn cảm xúc; dấu `Mới` (`viewedMemoryIds` trong `SaveSlotData`) tự xóa khi người chơi bấm xem trang.
  - **Tab Bạn bè**: hiển thị đúng 2 thẻ `NPC-01` (Vy) và `NPC-02` (Tuấn) với chân dung, vai trò, nhãn mức quan hệ và mô tả tương ứng.
- `MemoryToastUI`: thẻ thông báo nhỏ góc trên phải (~2 giây, không chặn raycast UI khác, bấm để đóng sớm) hiện khi nhận trang Kỷ niệm mới.

### 5. Quy trình tài nguyên (`art/previews/` → `src/Assets/Game/Art/`)
- Chân dung & spritesheet 3×4 của **Vy** (`npc-vy-portrait-v1.png`, `npc-vy-sheet-v1.png`) và **Tuấn** (`npc-tuan-portrait-v1.png`, `npc-tuan-sheet-v1.png`) sinh từ bộ áo đồng phục đã có (`ao-polo-trang-khtn-v1.png`, `ao-fit-cntt-v1.png`).
- Khung Hộp thoại & Sổ Kỷ niệm Cozy Wood (`ui-dialogue-journal-cozy-v1.png`) và 9 bưu thiếp Kỷ niệm (`memory-postcards-grid-v1.png`) sinh trước vào `art/previews/`, tách nền/cắt ô sạch rồi chép vào `src/Assets/Game/`.
