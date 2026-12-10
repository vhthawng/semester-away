# OpenSpec — Học Kỳ Đầu Tiên

## Trạng thái và nguồn

Đã khởi tạo bằng CLI OpenSpec 2.3.0, schema `spec-driven`, tích hợp Codex ở phạm vi project (`.agents/skills/`). Nguồn là [Nhom13-Proposal.md](../Nhom13-Proposal.md); bản rút gọn là [proposal.md](../proposal.md). Tài liệu gốc được giữ nguyên.

`specs/` là **baseline yêu cầu mục tiêu P0**, được nhập từ thiết kế có sẵn trước khi có mã game. Sự tồn tại của spec không chứng minh tính năng đã được triển khai/kiểm thử. Không tạo change giả hoặc archive để đánh dấu game hoàn thành.

## Cách đọc trạng thái

- `## Requirements`: hành vi P0 đã chốt trong nguồn; SHALL/MUST biểu thị yêu cầu cần triển khai.
- `## Thiết kế đề xuất từ nguồn`: chi tiết hữu ích còn nhãn đề xuất, không phải yêu cầu bắt buộc; không tự triển khai như quyết định đã duyệt.
- [decisions.md](decisions.md): điểm cần xác nhận, đề xuất được giữ lại và phần việc phụ thuộc. Không dùng `TBD` làm giá trị mặc định trong game.
- WHEN/THEN là kịch bản kiểm chứng dự kiến, chưa phải kết quả chạy thử.

Ưu tiên phạm vi tại GDD 0.3/14.1 và các đoạn ghi rõ “Đã chốt/đã chấp thuận”. Một đoạn chi tiết được ghi đề xuất không tự trở thành đã chốt vì cùng tính năng nằm trong P0. Ví dụ: ba ô lưu đã chốt, định dạng file và lịch tự lưu cụ thể còn mở. Nếu nguồn mâu thuẫn, ghi nhận tại decisions thay vì tự chọn đoạn mới hơn.

## Bản đồ specs

| Capability | Phạm vi / mã tính năng nguồn | Nguồn GDD |
| --- | --- | --- |
| [player-character](specs/player-character/spec.md) | Tạo nhân vật, chọn quê — F-CHAR | 1.4, 7.1, 8.2, 9.2, 14.1 |
| [world-exploration](specs/world-exploration/spec.md) | Khuôn viên, đi lại, tương tác, bản đồ — F-CAMPUS/F-MAP | 4.2–4.3, 5.4, 6, 9.5 |
| [story-progression](specs/story-progression/spec.md) | 5 chương, quest, nội dung phụ — F-STORY | 3, 5, 7.5–7.7 |
| [dialogue-relationships](specs/dialogue-relationships/spec.md) | 2 NPC, lựa chọn và quan hệ — F-NPC | 4.5, 7.2–7.7 |
| [minigames](specs/minigames/spec.md) | 4 hoạt động và gợi ý — F-MINI | 4.6, 9.5, 11.1, 12.3 |
| [memory-journal](specs/memory-journal/spec.md) | 9 trang và sổ — F-MEM | 4.4, 8.2–8.3, 9.1/9.9 |
| [homecoming-ending](specs/homecoming-ending/spec.md) | 2 quê, chọn/kể 3 trang — F-BD/F-QNG/F-PICK | 1.3, 4.13, 6.2, 9.9 |
| [save-slots](specs/save-slots/spec.md) | 3 ô, tự lưu, toàn vẹn — F-SAVE | 4.12, 9.2/9.6, 11.1, 12.5 |
| [presentation-interface](specs/presentation-interface/spec.md) | Menu, đầu vào, hình/âm, ánh sáng, build — F-AUDIO/F-LIGHT/F-BUILD | 8–12, 14.1, 15.4–16.1 |

Liên kết nguồn trong mỗi spec trỏ về GDD; số mục giúp tìm lại quyết định mà không phụ thuộc số trang xuất PDF. Giữ nguyên mã Q/MG/MEM/DIA/AREA/NPC để tránh lệch giữa các hệ thống.

## Làm việc tiếp theo

1. Đọc capability liên quan và các quyết định đang mở trước khi lập kế hoạch.
2. Dùng skill `openspec-explore` để làm rõ phần chưa chốt; dùng `openspec-propose` cho một thay đổi có phạm vi cụ thể. CLI init đã cài các skill này cục bộ cho Codex.
3. Đặt proposal/spec deltas/design/tasks của thay đổi trong `openspec/changes/<ten-thay-doi>/` qua workflow. Giải quyết quyết định chặn phần việc trước khi viết tasks phụ thuộc; không tạo kế hoạch triển khai toàn game dựa trên giả định ngầm.
4. Khi đổi yêu cầu, cập nhật spec, decisions và các liên kết phụ thuộc; kiểm chứng trên build trước khi kết luận tính năng xong. Archive theo workflow khi thay đổi thực sự hoàn tất.

Kiểm tra tài liệu bằng CLI đã ghim phiên bản, không cần cài global:

```powershell
npx --yes --package @fission-ai/openspec@2.3.0 openspec list --specs
npx --yes --package @fission-ai/openspec@2.3.0 openspec validate --all --strict --no-interactive
```

Validation kiểm tra cấu trúc OpenSpec; không thay thế chơi thử, kiểm thử game hay xác nhận các quyết định thiết kế còn mở.
