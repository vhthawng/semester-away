# Các quyết định còn mở

Trạng thái tất cả mục dưới đây: **Cần xác nhận**. Nguồn: [GDD](../Nhom13-Proposal.md). Chỉ ghi lại phương án đã có, không chọn thay nhóm. Phần việc không phụ thuộc quyết định có thể tiếp tục; phần phụ thuộc phải được làm rõ trước khi khóa design/tasks hoặc implement.

## D-01 — Công cụ và môi trường

- Nguồn: 12.1/12.4. Unity/C# và Windows đã chốt; chưa có phiên bản Unity, gói, phiên bản Windows và máy tham chiếu.
- Cần chốt trước: tạo Unity project, chọn package, cấu hình build và nghiệm thu tương thích. Không tự chọn LTS hoặc middleware.

## D-02 — Điều khiển và quyền ưu tiên đầu vào

- Nguồn: 3.5, 4.2–4.3, 4.6, 9.3, 11.1. Tab mở sổ đã chốt; WASD/mũi tên, E/Enter và chuột là đề xuất.
- Chưa chốt: hành vi Esc từng ngữ cảnh; cách đóng sổ; quyền mở sổ trong minigame; phím/nút xem phiếu MG-01; phím tắt Gợi ý; tự tạm dừng khi mất focus; sổ có dừng mô phỏng không.
- Bảng đề xuất: khám phá cho đi; thoại/cắt cảnh/sổ/tạm dừng/bản đồ khóa; MG-01/02/03 cho đi trong phạm vi hoạt động; MG-04 khóa để chọn nguyên liệu. Không áp dụng khóa chung cho mọi minigame.
- Cần chốt trước: bảng trạng thái đầu vào và UI liên quan; bảo đảm Tab không mở cả phiếu và sổ.

## D-03 — Khảo sát trường và nội dung hai quê

- Nguồn: 5.4, 6.1–6.3, 8.1–8.2, 12.2. Toàn khuôn viên giản lược và cả hai quê là P0 đã chốt.
- Thiếu: danh sách khối nhà/lối đi/nội thất phục vụ hoạt động; mặt bằng, ảnh và chi tiết nhận diện; địa điểm, món ăn, cảnh quan, tư liệu được phép dùng cho từng quê.
- 8–9 scene và cách tách nội thất trong 5.4 là đề xuất; có thể dùng chung khung scene hai quê nhưng vẫn cần hai nội dung riêng. Sơ đồ chức năng không phải mặt bằng đúng tỉ lệ.
- Cần chốt trước: sản xuất bản đồ và tài nguyên chi tiết. Không tự gán đặc sản/địa danh hoặc giảm toàn trường thành sáu khối nhà.

## D-04 — Nhân vật và biên kịch

- Nguồn: 7.1–7.7. Hai vai NPC-01 bạn cùng lớp/NPC-02 anh chị khóa trên đã chốt; tên, giới tính, diện mạo, tiểu sử và lời thoại chưa chốt.
- FAM-01 là người đối thoại cuối; vai mẹ, tin đầu/cuối chương và câu thoại mẫu còn là đề xuất. Tình huống hiểu lầm vì hai bản slide và lời “muốn về nhà” ở Q-04 cũng là đề xuất.
- 150–200 dòng và 6–8 điểm chọn có hệ quả là ước lượng/mục tiêu, không phải hạn mức bắt buộc.
- Cần chốt trước: viết/tích hợp kịch bản cuối và ngân sách thoại. Không tự gán tên hoặc tạo NPC chính thứ ba.

## D-05 — Cổng chương và quest

- Nguồn: 5.1/5.5. Năm chương và tuyến chính không bị nội dung phụ chặn đã chốt. Bảng Q-01..08, trạng thái Chưa mở → Đang làm → Hoàn thành và các cổng cụ thể còn được ghi đề xuất.
- Cổng đề xuất: 1→2 sau Q-01+Q-02; 2→3 sau Q-06; 3→4 sau Q-03 (đòi Q-07); 4→5 sau Q-04. Q-05 xác nhận kể theo MEC-09 đã được mô tả lại là chấp thuận ở 9.9.
- Đề xuất Q-03/Q-07 khép cùng cuộc thoại giao sách, không phải hai lần giao/thưởng. Q-04 nghe HEARD_01/02 theo thứ tự bất kỳ rồi họp ở sân. Q-08 mở chương 2–4; không chặn chương.
- Cần chốt trước: logic quest/cổng cụ thể và thông báo mục tiêu. Không tự coi bảng đề xuất là kịch bản đã duyệt.

## D-06 — Giá trị và sự kiện quan hệ

- Nguồn: 4.5 và 9.1. Hai tuyến quan hệ và tác động thoại đã chốt; thang 0/1/2, trần 2 và bốn sự kiện +1 là đề xuất.
- Đề xuất: NPC-01 +1 ở lời đáp quan tâm Q-02 và +1 khi xong Q-06; NPC-02 +1 ở lời đáp quan tâm cuối chương 2 và +1 khi xong Q-07; mỗi sự kiện một lần. Không chọn lời quan tâm vẫn hoàn thành truyện.
- Các biến thể Q-02 (quan tâm, nhấn dấu căng tin, HOME_TALK) và phản hồi biểu tượng là đề xuất, chưa phải ba lựa chọn bắt buộc.
- Cần chốt trước: công thức quan hệ, dữ liệu lời đáp và phản hồi cụ thể. Không tự dùng quan hệ để đổi kết P0.

## D-07 — Tham số và phục hồi minigame

- Nguồn: 4.6. Bốn loại, ba bắt buộc/một tùy chọn, không đồng hồ và Gợi ý mở ngay đã chốt.
- Đề xuất MG-01: hai phiếu trong một lượt; giao sai trả món về quầy; phiếu tự gấp khi mang món, mở lại ngay qua đầu vào còn chờ D-02.
- Đề xuất MG-02: ba kệ, một sách đúng theo cả mã và tên; sai để sách tại kệ, không tráo đáp án; thấy ghi chú của người học trước.
- Đề xuất MG-03: lấy cùng thông tin phòng từ bảng ở cổng hoặc NPC-01, xem lại trong mục tiêu; sai cửa tiếp tục tại hành lang.
- Đề xuất MG-04: chọn hai bước theo thứ tự trong ba nguyên liệu; sai đặt lại lựa chọn của đơn hiện. Biến thể bấm nhịp/vùng rót 30% chỉ là thử nghiệm, **không phải luật P0**.
- Đề xuất: rời minigame chưa thắng đặt lại toàn lượt, không giữ bước/phiếu dở; xem Gợi ý không rời lượt. Cần xác nhận cùng lịch lưu ở D-10.
- Cần chốt trước: đáp án, số bước/kệ/phiếu, nội dung gợi ý và các nhánh sai/thoát. Không thêm hạn giờ khi cân bằng.

## D-08 — Ngoại hình và chuẩn tài nguyên

- Nguồn: 5.7, 7.8, 8.2/8.6. Tùy biến tóc/mắt/da/trang phục đã chốt; 2×2×2×2 (16 tổ hợp) chỉ là mục tiêu ban đầu.
- Cần chốt: kích thước sprite/tile, khung hoạt ảnh, điểm neo, thứ tự lớp, bảng màu cụ thể, ghép lúc chạy hay xuất trước; nguồn/quyền dùng font, ảnh, nhạc và hình.
- Cần chốt trước: sản xuất hàng loạt. Không coi danh mục asset dự kiến là tài nguyên đã có.

## D-09 — Danh mục trang và hội thoại phụ

- Nguồn: 4.4. Chín trang, bốn nhóm, không trùng đã chốt; danh mục nội dung/nguồn nhận chi tiết vẫn có nhãn đề xuất. Riêng tập năm trang bắt buộc và MEM-09 không được kể đã được xác nhận lại ở 9.9.
- Giữ bảng MEM và DIA tại specs để làm đầu vào rà soát; chưa tự chốt tên trang, hình, đoạn cảm xúc, lời gợi ý hoặc thời lượng hiệu ứng.
- Đề xuất DIA-01/02/03 mở lần lượt bởi MEM-03/05/08, không thêm trang/quan hệ; MEM-08 nhận ở lần tương tác đầu, DIA-03 ở lần tiếp theo. Cờ DIA_DONE và xem lại trong trang cần được chốt cùng dữ liệu lưu.
- Cần chốt trước: tác giả nội dung, sự kiện cấp trang và hội thoại phụ chi tiết.

## D-10 — Lưu/tải và vòng đời phiên

- Nguồn: 4.12, 9.2/9.6, 11.1, 12.3/12.5. Ba ô độc lập, tự lưu, xác nhận thay lượt và phân biệt thắng/mang vật/khép quest đã chốt; bảng vận hành chi tiết ở 11.1 vẫn mở đầu là đề xuất.
- Lịch đề xuất: sau xác nhận nhân vật, thắng trọn minigame, khép quest/nhận trang/thoại đổi tiến độ, chuyển chương/vùng và thoát qua menu. Không có điểm lưu giữa phiếu/bước minigame.
- Phục hồi đề xuất: lượt dở bắt đầu lại; thắng MG-02/04 giữ sách/ly ở điểm an toàn; giao và khép thoại mới nhận thưởng; Q-03/Q-07 ghi cùng nhau. Xác nhận cả lịch ghi và xử lý đóng đột ngột/lỗi ghi trước implementation.
- Cần chốt: định dạng/đường dẫn/schema/version bản lưu; điểm an toàn từng scene; cách ghi nhất quán; phương án bản dự phòng (chưa cam kết); metadata ô và cách chọn ô tiếp tục mặc định; phạm vi cài đặt dùng chung hay từng ô.
- Luật khôi phục trước/sau xác nhận ba trang đã chấp thuận tại 9.9, được giữ thành Requirements trong homecoming-ending; không cần quyết định lại luật đó.

## D-11 — Tiếp tục sau kết thúc

- Nguồn: 4.12/4.13, 5.7, 11.1. Ghi ENDING_SEEN sau danh đề và giữ dữ liệu đã chốt qua luật cảnh kể.
- Chưa chọn hành vi Tiếp tục với ô đã hoàn thành: xem lại cảnh gia đình hay trạng thái sau danh đề; đi dạo sau kết chưa cam kết.
- Cần chốt trước: menu và điểm vào của ô đã hoàn thành. Không tự mở lại chọn ba trang hoặc reset lượt.

## D-12 — UI, trợ năng và hiệu năng

- Nguồn: 9.7/9.8, 12.4, 15.2–15.3. Chữ/nút không cắt, tiếng Việt đủ dấu và thông tin không phụ thuộc riêng âm thanh/màu là yêu cầu sử dụng.
- Chưa chốt: hai mức chữ; độ phân giải tối thiểu; các đích 1280×720/1920×1080, hướng tới 60 FPS/chơi ổn từ 30 FPS trên máy tham chiếu đều là đề xuất. Chưa có ngưỡng thời gian tải.
- 30–60 phút/lượt, đường chính 35–45 phút và minigame 1–2 phút là mục tiêu đo. Tổng ước lượng từng chương 36–47 phút chưa khớp hẳn đích 35–45, phải đo/chỉnh nhịp; không biến thành timer.
- Cỡ mẫu 5 người, ngưỡng 4/5 và lịch huy động chưa được xác nhận; chưa có kết quả playtest.
- Cần chốt trước: nghiệm thu định lượng, phạm vi tương thích và tùy chọn trợ năng.

## D-13 — Phát hành và bàn giao

- Mâu thuẫn nguồn: 2.4/16.1 còn chưa xác nhận nơi phát hành; 13.1/13.2 lại chọn itch.io Windows và đề xuất tải miễn phí/trả tùy tâm.
- Không tự kết luận kênh phát hành/giá hoặc thêm tích hợp thanh toán. Dù phát hành ở đâu, game P0 không có giao dịch trong game.
- 14.3 dự kiến ba tháng, chưa có lịch môn/deadline và ước lượng công sức đã chốt. 14.7 chưa xác nhận video, nơi nộp và quy cách mã nguồn.
- Cần chốt trước: kế hoạch release/nộp bài; các mục này không chặn viết specs gameplay.

## D-14 — Cảnh chuyển chương và dấu vết môi trường

- Nguồn: 5.1/5.2, 6.7, 7.5. Title card tháng 9/10/12/1/Tết, tin FAM-01 xuyên học kỳ và dấu vết sau quest là phương án nội dung cần rà soát cùng kịch bản.
- Dấu vết được mô tả: phấn “Chào lớp mới” sau Q-01; tờ buổi sinh hoạt sau Q-06; sách trên bàn sau Q-07; slide nhóm sau Q-04. Chúng không mở quest mới.
- Cần chốt trước: câu chữ, thời điểm xuất hiện và phạm vi cảnh/asset; không tự phát sinh hệ thống điện thoại hoặc quest nhận tin.

## D-15 — Ưu tiên đối tượng và camera

- Nguồn: 4.2/4.3, 9.4. Cách ưu tiên đối tượng gần nhất/đang hướng tới, bán kính tương tác, tốc độ đi, thời gian đi giữa khu và độ trễ camera còn là đề xuất/chưa đo.
- Chưa chốt: thông số di chuyển, ranh giới camera/che khuất cụ thể và lựa chọn xử lý khi nhiều mục tiêu gần nhau.
- Cần chốt trước: khóa hành vi tương tác và thông số cảnh; không tự thêm chạy, stamina, nhảy hoặc dịch chuyển nhanh vào P0.
