# Proposal: Hệ thống Khám phá, Tương tác, Hội thoại/Quan hệ & Sổ Kỷ niệm

## Why

Để làm nền tảng dùng chung cho cả 5 chương cốt truyện (từ Chương 1 đến cảnh chọn 3 Kỷ niệm cuối kỳ), dự án cần bộ máy gameplay & UI cốt lõi gồm: quản lý ngữ cảnh đầu vào, phát hiện và tương tác vật thể/NPC bằng `E`, hệ thống hội thoại phân nhánh đọc từ JSON gắn quan hệ 2 NPC chính (`NPC-01` Vy, `NPC-02` Tuấn), và Sổ Kỷ niệm mở bằng `Tab` lưu tách biệt theo từng ô lưu.

## What Changes

- Cập nhật `D-04` trong `openspec/decisions.md` chốt tạo hình 2 NPC chính: `NPC-01` **Vy** (bạn cùng lớp — nữ, tóc dài, đeo kính gọng nhỏ, mặc `ao-polo-trang-khtn`) và `NPC-02` **Tuấn** (anh khóa trên / hoạt động trường & căng tin — nam, mặc `ao-fit-cntt`).
- Sinh tài nguyên hình ảnh theo đúng quy trình `art/previews/` → `src/Assets/Game/Art/`: chân dung và spritesheet 3×4 của Vy và Tuấn, khung UI Cozy Wood cho Hộp thoại & Sổ Kỷ niệm, cùng 9 tranh bưu thiếp Kỷ niệm `MEM-01..09`.
- Triển khai `InputContextManager`, `IInteractable`, `InteractionDetector`, `DialogueRunner`, `MemoryCatalog`, `MemoryJournalUI`, và `MemoryToastUI` dùng chung trong `src/Assets/Game/`.
- Gắn chạy thử đầy đủ trên `GamePlayground.unity` với `NPC-01` (Vy), `NPC-02` (Tuấn) và bảng tin trường; viết kiểm thử Play Mode tự động (`ExplorationDialogueJournalVerifier`).

## Impact

- Không đổi các capability spec P0 (`dialogue-relationships`, `memory-journal`, `presentation-interface`).
- Giữ ổn định toàn bộ mã `NPC-01`, `NPC-02`, `MEM-01..09`, `Q-*`, `DIA-*` và định dạng lưu `SaveSlotData` (`schemaVersion = 1`).
