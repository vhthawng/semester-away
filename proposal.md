# Học Kỳ Đầu Tiên — Proposal P0

## Mục tiêu

Game 2D góc nhìn từ trên xuống, chơi đơn trên PC Windows bằng Unity/C#. Người chơi là tân sinh viên miền Trung đến học tại KHTN cơ sở 2, làm quen trường và bạn bè, thu thập Kỷ niệm rồi về quê ăn Tết, kể lại học kỳ cho gia đình.

Vòng lặp: **khám phá → trò chuyện/hoạt động → nhận Kỷ niệm và thay đổi quan hệ → tiếp tục câu chuyện → chọn Kỷ niệm để kể ở quê**. Trải nghiệm hướng tới tò mò, kết nối và nhớ nhà ấm áp; không có chiến đấu, game over hoặc áp lực hạn giờ.

Nguồn: [GDD gốc](Nhom13-Proposal.md), ưu tiên phạm vi P0 tại mục 0.3 và 14.1 cùng các quyết định được ghi rõ là đã chốt. Đây là yêu cầu cho sản phẩm cần xây dựng, chưa phải tính năng đã triển khai. Chi tiết còn đề xuất được giữ riêng tại [các quyết định còn mở](openspec/decisions.md).

## Phạm vi bắt buộc P0

| Hạng mục | Cần triển khai |
| --- | --- |
| Nhân vật | Đặt tên, chọn tóc/mắt/da/trang phục, xem trước; chọn Bình Định hoặc Quảng Ngãi cho từng lượt. |
| Trường | Giản lược ngoại thất toàn khuôn viên KHTN cơ sở 2; 6 điểm hoạt động: cổng, sân/hành lang, giảng đường, thư viện, căng tin, quán nước/khu sinh hoạt. Chỉ dựng nội thất phục vụ gameplay/câu chuyện. |
| Cốt truyện | 5 chương: Ngày đầu → Hòa nhập → Giữa kỳ → Cuối kỳ → Về quê; có tuyến bắt buộc và nội dung phụ không chặn tiến trình. |
| NPC | Đúng 2 NPC chính: bạn cùng lớp (NPC-01), anh/chị khóa trên (NPC-02); hội thoại lựa chọn, quan hệ và nhờ vả riêng. Gia đình/NPC nền không có tuyến quan hệ riêng. |
| Minigame | 4 loại: tìm phòng, pha nước, tìm sách bắt buộc; bưng món tùy chọn. Không đếm ngược; có nút Gợi ý mở ngay, cho thử lại. |
| Kỷ niệm | 9 trang có hình và cảm xúc, theo nhóm học tập/bạn bè/ăn uống/khám phá; sổ mở bằng Tab, nhận trang không trùng. |
| Hai quê | Cả Bình Định và Quảng Ngãi đều hoàn chỉnh trong P0; mỗi lượt chỉ đi quê đã chọn. Đoạn cuối qua chợ, đường về nhà và gia đình; không thêm minigame/quest phụ ở quê. |
| Cảnh kết | Chọn/thay/xem trước 3 trang học kỳ khác nhau trong MEM-01..08 đã mở; không chọn MEM-09. Lời kể và phản hồi theo ID/thứ tự; một hướng kết đoàn tụ ở cả hai quê. |
| Lưu/tải | 3 ô lưu cục bộ độc lập về nhân vật, quê, tiến độ; tự lưu; xác nhận trước khi thay lượt cũ; bảo vệ dữ liệu giữa các ô. |
| Bản đồ | Bản đồ trường tĩnh từ menu tạm dừng ở chương 1–4, đánh dấu khu hiện tại/mục tiêu; ẩn ở quê, đóng về tạm dừng. |
| Trình bày | Khối nét mềm, màu ấm, hình đơn giản/màu phẳng; tiếng Việt có dấu; nhạc, âm nền, phản hồi; chỉnh tổng/nhạc/hiệu ứng, không lồng tiếng; ánh sáng theo chương/cảnh. |
| Bản chạy | Gói Windows chạy ngoài Unity, đầy đủ luồng menu → tạo/tải lượt → chơi → kể chuyện → danh đề. Không tài khoản, máy chủ hoặc analytics trong game. |

Sáu điểm hoạt động không giới hạn số khối nhà được thể hiện. Một hướng kết không có nghĩa hai quê dùng chung nội dung. Quan hệ P0 đổi thoại NPC; không quyết định hướng kết.

## Luồng nội dung

| Chương | Nội dung cần có | Mã truy vết nguồn |
| --- | --- | --- |
| 1 — Ngày đầu | Tìm lớp, gặp bạn, học tương tác và mở sổ. | Q-01/Q-02, MG-03, MEM-01/02 |
| 2 — Hòa nhập | Giúp bạn chuẩn bị sinh hoạt, pha/giao ly nước; gặp anh/chị khóa trên. | Q-06, MG-04, MEM-03 |
| 3 — Giữa kỳ | Áp lực học tập, tìm/giao sách, trao và nhận trợ giúp. | Q-03/Q-07, MG-02, MEM-05 |
| 4 — Cuối kỳ | Nghe hai phía, giải quyết hiểu lầm trong dự án nhóm. | Q-04, MEM-07 |
| 5 — Về quê | Đúng quê đã chọn, cảnh chợ nhận MEM-09, về nhà chọn 3 trang và kể. | Q-05, MEC-09 |

Q-08/MG-01/MEM-04, MEM-06/08 và DIA-01..03 là nội dung phụ của P0. **Các mã, cổng chuyển chương và điều kiện thưởng chi tiết trong bảng thiết kế nguồn còn mang trạng thái đề xuất**; xem D-05/D-06/D-07/D-09 trước khi khóa logic.

## Quy tắc cần giữ khi triển khai

- Không lựa chọn thoại, lỗi minigame hay thiếu trang tùy chọn nào khiến đường chính không thể hoàn thành.
- Phân biệt thắng minigame, đang mang sách/ly và hoàn thành quest; không gộp lấy sách/pha xong thành đã giao vật.
- Không phát trùng trang hoặc thay đổi quan hệ của cùng sự kiện khi nói lại/tải lại.
- Năm trang học kỳ bắt buộc MEM-01/02/03/05/07 bảo đảm luôn đủ chọn 3; MEM-09 ghi chuyến về quê và chỉ xem trong sổ.
- Chọn trang cuối: xem toàn trang không mất lựa chọn; chọn trùng chuyển tiêu điểm; thay một ô giữ hai ô còn lại; chỉ xác nhận khi đủ 3 ID hợp lệ.
- Tạm dừng/UI không nhận thao tác xuyên xuống gameplay. MG cần đi lại phải vẫn cho đi; bảng điều khiển cụ thể chưa chốt.
- Lưu lỗi không được báo thành công hoặc làm hỏng ô khác. Lịch tự lưu, phục hồi lượt dở và định dạng dữ liệu phải đối chiếu D-10 trước khi implement.

## Ngoài P0

Chụp/xuất ảnh, khung/nhãn dán, nhiệm vụ ảnh, nhiều sắc thái kết, thành tựu, NPC chính thứ ba, minigame/khu vực bổ sung. Không triển khai multiplayer, kinh tế/tiền tệ, cây kỹ năng, chu kỳ ngày đêm liên tục, mini-map thường trực, tự dẫn đường, bản đồ quê, bản web/mobile/Linux hoặc tay cầm trong P0.

## Tổ chức yêu cầu và nghiệm thu

9 specs trong [OpenSpec](openspec/README.md): `player-character`, `world-exploration`, `story-progression`, `dialogue-relationships`, `minigames`, `memory-journal`, `homecoming-ending`, `save-slots`, `presentation-interface`. Mỗi yêu cầu đã chốt có tình huống WHEN/THEN; phương án chưa chốt không nằm trong phần yêu cầu bắt buộc.

P0 cần được kiểm chứng trên bản Windows: đi hết cả hai nhánh quê bằng các lượt riêng; chơi được 4 minigame kể cả tuyến phụ; đúng 9 trang và 3 ô độc lập; lưu/tải không mất/ghi chéo/nhân đôi; chọn/kể đúng 3 trang; bản đồ và đầu vào đúng ngữ cảnh. Không còn lỗi chặn tiến trình hoặc mất dữ liệu đã biết. Chưa có kết quả kiểm thử.

Thời lượng 30–60 phút/lượt, đường chính 35–45 phút và minigame khoảng 1–2 phút là **mục tiêu để đo**, không phải hạn giờ. Kế hoạch 3 tháng trong nguồn là dự kiến, không phải lịch đã cam kết.

## Cần chốt trước các phần việc phụ thuộc

Xem [D-01..D-15](openspec/decisions.md): Unity/gói và máy mục tiêu; điều khiển theo ngữ cảnh; khảo sát trường và hai quê; NPC/kịch bản; luật quest, quan hệ và tham số minigame; lịch/phương thức lưu và sau kết; chuẩn tài nguyên; UI/hiệu năng; yêu cầu bàn giao và mâu thuẫn về kênh phát hành. Không tự chọn phương án còn mở khi viết design hoặc tasks.
