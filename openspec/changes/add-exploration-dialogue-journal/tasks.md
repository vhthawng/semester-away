## 1. Tài nguyên NPC (Vy & Tuấn), UI Cozy Wood & 9 tranh Kỷ niệm

- [x] 1.1 Sinh và tách nền sạch theo quy trình `art/previews/` → `src/Assets/Game/Art/`: chân dung + spritesheet 3×4 cho `NPC-01` Vy (tóc dài, kính gọng nhỏ, `ao-polo-trang-khtn`) và `NPC-02` Tuấn (nam, `ao-fit-cntt`), khung Hộp thoại & Sổ Kỷ niệm Cozy Wood, cùng 9 tranh bưu thiếp `MEM-01..09`.

## 2. Hệ thống Khám phá, Tương tác, Hội thoại/Quan hệ & Sổ Kỷ niệm

- [x] 2.1 Triển khai `InputContextManager`, `IInteractable`, `InteractionDetector`, `NpcInteractable`, `SignInteractable` và tích hợp khóa di chuyển vào `PlayerExplorer`.
- [x] 2.2 Triển khai `DialogueRunner` (JSON, `{playerName}`, chạy chữ 2 bước, nhánh lựa chọn, cờ cốt truyện, cộng quan hệ idempotent `0..2`, phát thưởng cuối thoại + tự lưu) cùng `DialogueCanvas` Cozy Wood.
- [x] 2.3 Triển khai `MemoryCatalog` (9 trang `MEM-01..09` + 2 NPC chính), `MemoryJournalUI` (`Tab` mở/đóng, tab Kỷ niệm có `???`/huy hiệu `Mới` tự tắt khi xem, tab Bạn bè đọc đúng ô lưu) và `MemoryToastUI`.

## 3. Tích hợp `GamePlayground` & Kiểm chứng Play Mode

- [x] 3.1 Cập nhật `CharacterCreateSceneBuilder.BuildPlaygroundScene` gắn đầy đủ `NPC-01` (Vy), `NPC-02` (Tuấn), bảng tin trường, HUD nút Sổ (`Tab`), Hộp thoại, Sổ Kỷ niệm và chạy `ExplorationDialogueJournalVerifier` xác nhận mọi kịch bản spec + rà soát ảnh chụp `1440×900` / `1280×720` / `1920×1080`.
