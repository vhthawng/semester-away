# OpenSpec — Học Kỳ Đầu Tiên

## Trạng thái và nguồn

Đã khởi tạo bằng CLI OpenSpec 2.3.0, schema `spec-driven`, tích hợp Codex ở phạm vi project (`.agents/skills/`).

Nguồn phạm vi hiện hành cho milestone đang làm là [kế hoạch GĐ1–GĐ2](ke-hoach-gd1-gd2-2-nguoi.md) (`docs/ke-hoach-gd1-gd2-2-nguoi.md`) — bản hợp nhất GĐ1 (Nhập học & Làm quen) và GĐ2 (Vòng lặp Sinh tồn & Cày cuốc). Bối cảnh 5 giai đoạn nằm trong [new-proposal.md](../new-proposal.md); GĐ3–GĐ5 (Gacha, ba khu vực cấm, thi boss, ba ending mới) thuộc giai đoạn sau.

`specs/` mô tả yêu cầu hành vi cho milestone GĐ1–GĐ2 (và khung phạm vi cho GĐ3–GĐ5). Sự tồn tại của spec không chứng minh tính năng đã được triển khai/kiểm thử. Không tạo change giả hoặc archive để đánh dấu game hoàn thành.

Nội dung Chương 2 Hòa nhập cũ (`Chapter2_Integration`, `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, cổng chương, tin mở Chương 2/3) đã bị loại khỏi game, spec và change; change `add-chapter2-integration` đã xoá khỏi `changes/`.

## Cách đọc trạng thái

- `## Requirements`: hành vi đã chốt trong nguồn/kế hoạch GĐ1–GĐ2; SHALL/MUST biểu thị yêu cầu cần triển khai hoặc giữ đúng.
- `## Thiết kế nguồn`: nguồn tham chiếu và ghi chú kỹ thuật hỗ trợ, không thay thế requirement.
- [decisions.md](decisions.md): quyết định đã chốt tạm và phần việc phụ thuộc giai đoạn sau.
- WHEN/THEN là kịch bản kiểm chứng dự kiến; kết quả kiểm thử thực tế được báo cáo riêng (validation tài liệu không thay thế kiểm thử game).

## Bản đồ specs

| Capability | Phạm vi / mã tính năng nguồn | Nguồn chính |
| --- | --- | --- |
| [player-character](specs/player-character/spec.md) | Tạo nhân vật, chọn quê Bình Định/Quảng Ngãi | Kế hoạch GĐ1–GĐ2 I–II.1; `D-04`, `D-08` |
| [world-exploration](specs/world-exploration/spec.md) | Bến xe, Xóm trọ, khuôn viên KHTN CS2, Tòa B/`B204`, minimap, bản đồ trường, điện thoại | Kế hoạch GĐ1–GĐ2 I–II.4; `D-03`, `D-15` |
| [story-progression](specs/story-progression/spec.md) | Dẫn nhập GĐ1 (Thẻ SV → `B204` + HUD 4 chỉ số), vòng 12 RQ GĐ2, 4 chỉ số, chu kỳ 12 phút/3 ca; khung GĐ3–GĐ5 | Kế hoạch GĐ1–GĐ2 II–IV; `D-05`, `D-14` |
| [dialogue-relationships](specs/dialogue-relationships/spec.md) | 2 NPC chính Vy/Anh Tuấn, Cô chủ trọ, hướng dẫn HUD ở `B204`, tin Mẹ ngày đầu | Kế hoạch GĐ1–GĐ2 I–III; `D-04`, `D-06` |
| [minigames](specs/minigames/spec.md) | `MG-03` tìm phòng `B204` + 12 nhiệm vụ lặp lại `RQ-01..12` (3 nhóm cơ chế), Gợi ý | Kế hoạch GĐ1–GĐ2 III.A4, III.B1/B4; `D-07` |
| [memory-journal](specs/memory-journal/spec.md) | 9 trang `MEM-01..09` (GĐ1–2: `MEM-01/02/04`; còn lại chờ giai đoạn sau) | Kế hoạch GĐ1–GĐ2; `D-09` |
| [homecoming-ending](specs/homecoming-ending/spec.md) | 2 nhánh quê; khung chọn ba Kỷ niệm và 3 ending GĐ5 (chưa triển khai) | Kế hoạch GĐ1–GĐ2 II.2; `D-11` |
| [save-slots](specs/save-slots/spec.md) | 3 ô độc lập, tự lưu, schema v2, toàn vẹn, Tiếp tục đúng cảnh | Kế hoạch GĐ1–GĐ2; `D-10` |
| [presentation-interface](specs/presentation-interface/spec.md) | Menu, đầu vào, HUD 4 chỉ số, thẻ tiêu đề, spotlight HUD, hình/âm, build Windows | Kế hoạch GĐ1–GĐ2 I–IV; `D-08`, `D-12` |

## Changes hiện hành

- `changes/add-story-director-onboarding/`: dẫn nhập theo mốc (thẻ tiêu đề, bay camera, phản hồi HUD, `B204` + bốn chỉ số, gỡ Chương 2 cũ).
- `changes/add-chapter1-first-day/`, `changes/add-character-creation/`, `changes/add-exploration-dialogue-journal/`, `changes/add-save-slots-and-menu/`: các change nền đã triển khai (xem `archive/` khi hoàn tất workflow).

## Tài liệu cũ / không còn là nguồn chuẩn

Các tài liệu sau vẫn được giữ để tra cứu lịch sử và bối cảnh, **không dùng làm hợp đồng triển khai** cho GĐ1–GĐ2 hiện tại vì mô tả mô hình 5 chương, cổng chương, `Q-03..Q-08`, `MG-01/02/04`, `DIA-01`, `AREA-06/07/08` hoặc Chương 2 Hòa nhập đã bị thay thế/tháo bỏ:

- [proposal.md](../proposal.md) và [Nhom13-Proposal.md](../Nhom13-Proposal.md): baseline P0 ban đầu (5 chương, 4 minigame, cổng chương cũ).
- [docs/ke-hoach-chia-viec-2-nguoi.md](../docs/ke-hoach-chia-viec-2-nguoi.md): kế hoạch chia việc trước khi hợp nhất thành `docs/ke-hoach-gd1-gd2-2-nguoi.md`.
- Nội dung Chương 2 Hòa nhập trong lịch sử git/change `add-chapter2-integration` (đã xoá): `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, `MEM-03` nguồn CLB cũ, tin Mẹ mở Chương 2/3.
- [new-proposal.md](../new-proposal.md): GDD 5 giai đoạn đầy đủ — dùng cho bối cảnh GĐ3–GĐ5, không phải hợp đồng milestone GĐ1–GĐ2 (đối chiếu `docs/ke-hoach-gd1-gd2-2-nguoi.md`).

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
