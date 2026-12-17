# **TÀI LIỆU THIẾT KẾ GAME (GDD): TÂN SINH VIÊN \- HÀNH TRÌNH VỀ QUÊ**

*Tài liệu đặc tả kỹ thuật và kịch bản thiết kế hoàn chỉnh phục vụ đồ án môn Lập trình Game.*

# **1\. Tổng Quan & Bối Cảnh (Concept & Lore)**

* **Tên dự án:** Tân Sinh Viên: Hành Trình Về Quê (Freshman Survival: Road to Tết)  
* **Thể loại:** Nhập vai (RPG) kết hợp Mô phỏng đời sống (Life Sim), Hành động lén lút (Stealth) và Mini-games giải đố/phản xạ.  
* **Nền tảng mục tiêu:** PC (Windows / WebGL trên nền tảng Unity/Godot).  
* **Phong cách đồ họa & Âm thanh:**  
  * *Đồ họa:* 2D Top-down Pixel Art (**32-bit Hi-Bit Pixel Art**) phong cách Retro hiện đại, bảng màu tươi sáng cho khu phố sinh viên và gam màu u tối, đổ bóng động cho các khu vực lén lút.  
  * *Âm thanh:* Nhạc nền Chiptune pha Lo-fi acoustic bình dị ban ngày; chuyển đổi sang âm hưởng căng thẳng, tiếng thở và nhịp tim dồn dập trong các phân đoạn trốn tìm và thi cử.  
* **Cốt truyện mở đầu (Prologue):**  
  Nhân vật chính là một tân sinh viên tỉnh lẻ vừa đặt chân đến bến xe Miền Đông với chiếc balo sờn rách, một thùng xốp đựng đặc sản mẹ gói và số tiền trợ cấp vỏn vẹn chỉ đủ trả cọc phòng trọ tháng đầu. Trước mắt cậu là Học kỳ 1 đầy cam go tại trường đại học: nỗi lo cơm áo gạo tiền, áp lực tín chỉ, và những truyền thuyết đô thị về các phòng thí nghiệm bỏ hoang.  
    
  Mục tiêu tối thượng của cậu trong 4 tháng tới không chỉ là không bị "đuổi học" vì nợ môn, mà còn phải cày cuốc tích lũy đủ ngân quỹ để sắm sửa chiếc **Vé Xe Tết**, chuẩn bị chu đáo phần **Quà Biếu Gia Đình**, và giữ trọn tấm **Bùa May Mắn** để kịp lên chuyến xe đò cuối năm đoàn tụ cùng gia đình trước giao thừa.

# **2\. Luồng Trải Nghiệm Tổng Thể (Full Game Flow / Progression)**

Vòng đời trải nghiệm của người chơi được thiết kế mạch lạc qua 5 giai đoạn tiến trình chính:

## **Giai đoạn 1: Nhập học & Làm quen (Tutorial \- Ngày đầu tiên)**

* Người chơi xuất hiện tại Bến xe thành phố, nhận túi đồ tân sinh viên và làm theo chuỗi chỉ dẫn tuyến tính: Bắt xe buýt tuyến 08 về xóm trọ, mở khóa Phòng trọ cá nhân (Save Point), di chuyển đến Cổng trường để làm thủ tục nhận Thẻ sinh viên nhựa cơ bản.  
* Thực hiện nhiệm vụ đầu tiên "Tìm phòng học & Buổi học đầu tiên" nhằm làm quen với cơ chế di chuyển 8 hướng, tương tác thoại NPC, và học cách đọc 4 thanh chỉ số sống còn hiển thị trên thanh HUD.

## **Giai đoạn 2: Vòng lặp Sinh tồn & Cày cuốc (Core Farm Loop)**

* Nhịp sống học kỳ bắt đầu: Mỗi ngày trong game kéo dài 12 phút thực tế (chia thành Ca Sáng, Ca Chiều và Ca Đêm).  
* Người chơi nhận các Nhiệm vụ lặp lại (Repeatable Quests) rải rác trong bản đồ Trường học và Khu phố trọ để kiếm Xu.  
* Phải liên tục tính toán tiêu hao và hồi phục giữa 3 chỉ số Thể lực, Tinh thần và Kiến thức để tránh rơi vào trạng thái suy kiệt, đồng thời tích lũy tài chính cho giai đoạn tiếp theo.

## **Giai đoạn 3: Hệ thống Gacha & Nâng cấp Trang bị**

* Sử dụng Xu kiếm được từ các công việc làm thêm để tiến hành quay thưởng tại "Máy bán hàng tự động ma thuật" đặt sau căng-tin.  
* Thu thập các bộ Trang phục học sinh, Thẻ sinh viên cấp cao, và vũ khí công nghệ trọng yếu (Công cụ AI) để tăng cường chỉ số nội tại, rút ngắn thời gian hồi chiêu của nhiệm vụ và mở quyền vượt qua các chốt kiểm soát an ninh của trường.

## **Giai đoạn 4: Thám hiểm Khu vực Cấm & Thu thập Mảnh ghép Về Quê (Mid-Game Stealth/Action)**

* Khi đạt ngưỡng trang bị và mở khóa đủ chìa khóa chuyên dụng, người chơi xâm nhập vào 3 khu vực cấm: Tầng hầm Thư viện, Tầng thượng Hiệu bộ và Khu Ký Túc Xá Cũ.  
* Vượt qua các cơ chế lén lút né tránh tầm nhìn (Vision Cone), giải mã mạch điện và sinh tồn trong bóng tối để thu thập trọn vẹn 3 Mảnh ghép Về Quê cốt lõi:  
  * *Vé Xe Tết:* Vé nhà xe uy tín tuyến về quê không bị chặt chém.  
  * *Quà Biếu Gia Đình:* Giỏ quà Tết cao cấp đặc sản thành phố.  
  * *Bùa May Mắn:* Tấm bùa phong thủy giải hạn thi cử lưu truyền qua các thế hệ sinh viên.

## **Giai đoạn 5: Tuần lễ Thi Cuối Kỳ (Climax / Boss Battles) & Kết thúc (Endings)**

* Khi sở hữu đủ 3 vật phẩm trên và điểm Kiến Thức đạt mốc yêu cầu tối thiểu, Cổng Hội Đồng Thi sẽ kích hoạt.  
* Người chơi vượt qua 3 ải Boss liên tiếp với áp lực thời gian thực: Thi Thực Hành Code, Thi Vấn Đáp Nhóm và Thi Lý Thuyết Đại Cương.  
* Dựa trên kết quả thi đua và phương thức hoàn thành bài thi (trung thực bằng Kiến Thức hay gian lận bằng Công Cụ AI), hệ thống sẽ tính toán kết thúc tương ứng. Nếu vi phạm quy chế hoặc rớt môn, Ending 3 (Học Lại) lập tức kích hoạt.  
* **Cơ chế Tách biệt Điều kiện & Kích hoạt Ending:** Với các kết thúc thắng cuộc (Ending 1 & 2), khi vượt qua cả 3 môn và gom đủ 3 Mảnh ghép Về Quê, game **KHÔNG** tự động chuyển cảnh sang màn hình kết thúc ngay. Hệ thống bật cờ trạng thái `isReadyToGoHome = true` và hiển thị thông báo người chơi đã có thể đến Bến xe Miền Đông gặp tài xế để lên xe về quê bất cứ lúc nào.  
* **Chế độ Hậu Học Kỳ (Post-Exam Free Roam):** Nếu chưa muốn kết thúc màn chơi ngay, người chơi có thể thoải mái tiếp tục tự do di chuyển trong không khí những ngày giáp Tết rộn ràng (phố xá trang hoàng hoa mai, đèn lồng rực rỡ, nhạc xuân nhẹ nhàng) để tiếp tục làm các nhiệm vụ farm Xu, quay Gacha thu thập trọn bộ trang phục/công cụ AI quý hiếm, tối đa hóa các chỉ số hoặc khám phá nốt các bí mật ẩn giấu tại 3 Khu vực cấm.

# **3\. Hệ Thống Chỉ Số Nhân Vật (Core Stats)**

Trạng thái của người chơi được phản ánh qua 4 thông số hiển thị trực tiếp trên giao diện HUD:

* **Xu (Coins):** Đơn vị tiền tệ lưu thông chính trong game. Dùng để thanh toán chi phí sinh hoạt (tiền trọ, mua thức ăn hồi phục, vé xe buýt), mở hòm Gacha và mua các vật phẩm tiêu hao hỗ trợ lén lút (Bom khói, Pin đèn).  
* **Thể Lực (Stamina) \- Max 100:** Tiêu hao khi người chơi sử dụng phím chạy nhanh (Sprint \- giữ phím `Shift`), tham gia các công việc lao động chân tay (Bưng bê căng-tin, Pha chế). Hồi phục thông qua việc ăn các món ăn tại Căn-tin hoặc Ngủ đủ giấc tại Phòng trọ. Khi Stamina về 0, nhân vật bị kiệt sức (Exhausted), tốc độ di chuyển giảm 60% và không thể thực hiện các hành động chạy nước rút.  
* **Tinh Thần (Sanity) \- Max 100:** Đại diện cho độ vững vàng tâm lý của sinh viên. Bị bào mòn liên tục khi học bài thâu đêm, làm thêm quá sức hoặc khi bị Giám thị/Bảo vệ truy đuổi trong khu vực cấm. Khi Sanity chạm mức 0, người chơi rơi vào trạng thái "Overthinking": Màn hình game bị nhiễu sóng xám xịt, tốc độ di chuyển giảm 50%, nhân vật tự động lẩm bẩm các suy nghĩ tiêu cực và bị khóa hoàn toàn chức năng học tập/làm nhiệm vụ. Sanity được hồi phục hiệu quả bằng cách đi uống trà đá vỉa hè với bạn bè, chơi game giải trí hoặc dọn dẹp sạch sẽ phòng trọ.  
* **Kiến Thức (Knowledge) \- Không giới hạn trần (Mốc qua môn: 300 điểm):** Chỉ số tích lũy phản ánh năng lực học vấn của nhân vật. Được thu thập thông qua các buổi nghe giảng trên lớp, cày bài tập tại thư viện hoặc giải đố học thuật. Điểm Kiến Thức càng cao sẽ trực tiếp cung cấp các buff bị động trong Tuần lễ Thi Cuối Kỳ: Giảm thời gian giải mã đề thi, mở khóa các phương án loại trừ trong câu hỏi trắc nghiệm và giảm thiểu sự nghi ngờ từ giám thị phòng thi.

# **4\. Chi Tiết Hệ Thống Nhiệm Vụ Farm Xu (Repeatable Quests)**

Hệ thống nhiệm vụ lặp lại được chia thành 3 nhóm cơ chế lập trình độc lập (Modular Mechanics), tạo sự đa dạng trong trải nghiệm và dễ dàng phân bổ việc lập trình cho các thành viên trong nhóm đồ án:

| Tên Nhiệm Vụ | Nhóm Cơ Chế | Mô Tả Gameplay | Cơ Chế Kỹ Thuật Lập Trình | Phần Thưởng | Thời Gian Hồi (Cooldown) |
| :---- | :---- | :---- | :---- | :---- | :---- |
| **1\. Học bài thư viện** | Timing & Rhythm | Ngồi vào bàn học, canh thanh trượt dao động để bấm trúng "Vùng Xanh Tập Trung". Bấm hụt 3 lần sẽ ngủ gục trên bàn. | Sliders UI dao động theo hàm `Mathf.PingPong`, bắt sự kiện `Input.GetKeyDown(Space)` kiểm tra tọa độ RectTransform. | \+80 Xu+25 Kiến Thức | 5 Phút |
| **2\. Tập thể dục công viên** | Timing & Rhythm | Chạy bộ quanh hồ sinh thái, bấm luân phiên 2 phím A và D theo nhịp tim đập để duy trì tốc độ và nhịp thở ổn định. | State Machine nhịp gõ (Alternate Key Press), tính toán độ lệch nhịp (Delta Time threshold) để xác định Perfect/Good/Miss. | \+70 Xu+5 Max Stamina vĩnh viễn | 5 Phút |
| **3\. Nghe giảng trên lớp** | Timing & Rhythm | Ngồi bàn đầu nghe thầy giảng, các nốt nơ-ron kiến thức bay ngẫu nhiên, người chơi bấm đúng tổ hợp mũi tên để tiếp thu và chống lại cơn buồn ngủ. | Hệ thống Quick-Time Event (QTE) xuất hiện ngẫu nhiên theo nhịp điệu (Rhythm Track), kiểm tra chuỗi Array Keycode. | \+80 Xu+30 Kiến Thức | 5 Phút |
| **4\. Đăng ký tín chỉ** | Timing & Rhythm | Đồng hồ máy chủ đếm ngược đến 00:00:00, người chơi phải căn đúng khung mili-giây để bấm nút F5 và "Đăng Ký Nhanh" trước khi sập web. | Countdown Timer chính xác, Raycast Click 2D với cửa sổ kích hoạt cực hẹp (Action Frame window: 150ms). | \+120 Xu | 10 Phút |
| **5\. Tìm phòng học** | Physics & Movement | Chuông báo còn 60 giây, người chơi phải định vị và chạy qua mê cung các dãy nhà A, B, C né tránh các nhóm sinh viên đi ngược chiều. | Top-down Character Controller, thuật toán sinh mê cung đường đi, va chạm vật lý `Rigidbody2D` và đẩy lùi (Pushback). | \+50 Xu | 3 Phút |
| **6\. Bưng khay cơm căn-tin** | Physics & Movement | Làm thêm bưng bê khay đồ ăn vượt qua dòng sinh viên chen chúc mà không làm đổ đĩa sườn trứng. | Con lắc vật lý ảo (Virtual Inverted Pendulum), dùng phím Mũi Tên Trái/Phải để triệt tiêu gia tốc nghiêng của con lắc. | \+70 Xu+20 Hồi Stamina | 4 Phút |
| **7\. Đón xe buýt giờ chót** | Physics & Movement | Xe buýt số 08 sắp rời trạm, người chơi phải chạy nước rút né các vũng nước mưa, chướng ngại vật và cột biển báo trên vỉa hè trong 10 giây. | Runner Controller cuộn cảnh màn hình ngang, kiểm tra trigger va chạm chướng ngại vật gây choáng (Stun state). | \+90 XuMở Fast-Travel về trọ | 4 Phút |
| **8\. Dọn phòng & Đổ rác** | Physics & Movement | Đứng từ ban công căn phòng trọ, canh lực và góc ném để vứt túi rác chuẩn xác vào thùng xe thu gom rác bên dưới đường. | Trajectory Prediction (Vẽ quỹ đạo Parabol), xử lý lực ném dạng `AddForce(Vector2)` có tích hợp vector cản của gió quạt máy. | \+60 Xu+30 Hồi Sanity | 4 Phút |
| **9\. Làm quen bạn mới** | Quản lý & Giải đố | Tiếp cận các NPC sinh viên lạ mặt, đọc biểu cảm và chọn câu mở đầu phù hợp với từng hệ (Mọt sách, Game thủ, Hướng nội). | Node Canvas Dialogue System đa nhánh, so khớp Tag sở thích của NPC để tính điểm cộng hưởng cảm xúc. | \+60 Xu+10 Điểm Thân Thiện | 4 Phút |
| **10\. Trà đá vỉa hè** | Quản lý & Giải đố | Ngồi tụ tập đàm đạo, chọn các chủ đề bàn luận "bắt trend" chính xác, đồng thời bấm còi báo hiệu né lực lượng tuần tra trật tự đô thị. | Minigame lựa chọn thẻ bài hội thoại (Dialogue Card) kèm cảnh báo nguy hiểm bằng còi hú yêu cầu rời chỗ ngay. | \+90 Xu+50 Hồi Sanity | 6 Phút |
| **11\. Pha chế cà phê trọ** | Quản lý & Giải đố | Khách gọi đồ uống phức tạp, người chơi phải ghi nhớ công thức và kéo thả chuẩn xác 3 đến 5 loại nguyên liệu trong 5 giây. | Bộ đếm thời gian giới hạn, so khớp chuỗi String Array công thức đồ uống (Ingredient Recipe matching). | \+150 Xu-30 Stamina | 6 Phút |
| **12\. Xếp xe bãi giữ xe** | Quản lý & Giải đố | Giờ tan tầm, bãi xe kẹt cứng. Người chơi phải kéo đẩy các chiếc xe máy theo trục ngang/dọc để mở lối thoát cho xe mình. | Logic giải đố dạng Klotski / Rush Hour trên lưới ma trận 2D Grid (Tilemap Cell Matrix). | \+85 Xu | 5 Phút |

# **5\. Hệ Thống Gacha & Trang Bị (Gacha & Inventory System)**

Tại máy bán hàng tự động ma thuật, người chơi sử dụng Xu để quay các hòm tiếp tế. Tỷ lệ cơ bản được cấu hình như sau:

* **Common (Trắng):** 60%  
* **Rare (Xanh Lam):** 25%  
* **Epic (Tím):** 12%  
* **Legendary (Vàng Ánh Kim):** 3%

## **Banner 1: Trang Phục & Thẻ Sinh Viên**

* **Áo Trường Đồng Phục (Common):** Tăng 10% tốc độ đi bộ trong khuôn viên trường, giảm 15% tầm chú ý của các bác bảo vệ trực cổng.  
* **Áo Khoa CNTT (Rare):** Tăng 15% tốc độ giải các câu đố logic, giảm 10% tiêu hao Sanity khi ngồi học thư viện.  
* **Áo Bóng Đá MU \- Quỷ Đỏ (Epic):** Tăng 30% giới hạn Thể lực (Max Stamina) và tốc độ chạy nước rút. Trang bị này sở hữu nội tại đặc biệt mang tên *"Tinh Thần Bất Khuất"*: Tự động kích hoạt khi Thể lực rớt xuống dưới 20%, giúp tăng 50% tốc độ di chuyển trong 5 giây để thoát hiểm (Cooldown: 60 giây).  
* **Áo Đấu T1 Tuyển Thủ Esport (Legendary):** Tăng tốc độ phản xạ thần kinh của người chơi: Giảm 30% tốc độ dao động của các thanh trượt QTE/Timing trong toàn bộ trò chơi, tăng gấp đôi tốc độ gõ code trong bài thi thực hành.  
* **Thẻ Đeo Sinh Viên (Các bậc Nhựa \-\> Bạc \-\> Vàng):**  
  * *Thẻ Nhựa (Mặc định):* Không có hiệu ứng.  
  * *Thẻ Bạc (Rare):* Giảm 15% thời gian hồi chiêu của các nhiệm vụ kiếm Xu thuộc nhóm A và B. Mở cửa khu tự học tầng 2\.  
  * *Thẻ Vàng VIP (Legendary):* Giảm 25% thời gian hồi chiêu của toàn bộ 12 nhiệm vụ trong game. Cho phép đi qua toàn bộ cổng an ninh quét thẻ từ mà không gây chuông báo động.

## **Banner 2: Công Cụ AI (Vũ Khí Gian Lận Tối Thượng)**

* **ChatGPT Bản Free / Copilot Free (Common):** Tốc độ giải bài tập và hỗ trợ thi cử ở mức cơ bản (Tốc độ x1.0). Có 20% tỷ lệ bị "Ảo giác dữ liệu" (Hallucination) dẫn đến việc xuất ra đáp án sai, làm sụt giảm thanh điểm bài thi nếu người chơi không chú ý phát hiện.  
* **Gemini Pro / Claude Pro (Epic):** Tốc độ giải đề bài cực nhanh (Tốc độ x2.0). Giao diện hiển thị được tích hợp chế độ nền tối (Dark Mode), giúp thu nhỏ góc phản xạ ánh sáng trên màn hình máy tính, giảm 40% bán kính phát hiện của Giám thị đi tuần từ phía sau.  
* **Claude Max Super AI Bundle (Legendary):** Tốc độ giải toán và phân tích đề bài thần tốc (Tốc độ x3.5), độ chính xác tuyệt đối 100%. Sở hữu kỹ năng bị động độc bản mang tên *"Auto-Minimize"*: Khi Giám thị di chuyển vào bán kính nguy hiểm 2 mét quanh bàn thi, phần mềm tự động thu nhỏ cửa sổ tab trình duyệt xuống thanh Taskbar trong 0.1 giây, loại bỏ 50% nguy cơ bị bắt quả tang gian lận.

## **Banner 3: Vật Phẩm Hỗ Trợ & Chìa Khóa Khu Vực Cấm**

* **Thẻ Từ Hội Kín (Epic):** Chìa khóa duy nhất để quét mở cánh cửa sắt han gỉ dẫn xuống Tầng hầm Thư viện.  
* **Chìa Khóa Vạn Năng Tầng Thượng (Epic):** Dùng để bẻ khóa then cài cửa thoát hiểm dẫn lên Phòng Server & Kho Đề Thi.  
* **Đèn Pin Siêu Sáng (Rare):** Thiết bị chiếu sáng góc rộng, tăng gấp 3 tầm nhìn trong các bản đồ tối đen của Khu Ký Túc Xá Cũ.  
* **Bom Khói Tự Chế (Common \- Tiêu hao):** Khi ném ra sẽ tạo làn khói mù trong 6 giây, khóa hoàn toàn tầm nhìn (Vision Cone) của bảo vệ và NPC tuần tra, giúp người chơi nhanh chóng đổi vị trí nấp.  
* **Hộp Carton Ngụy Trang (Rare):** Cho phép người chơi chui vào ngồi bất động (`Space`), bảo vệ đi ngang qua sẽ không thể phát hiện trừ khi đâm trực diện vào hộp.  
* **Tai Nghe Bluetooth Siêu Nhỏ (Legendary):** Thiết bị kết nối ngầm, cho phép nhận tín hiệu đọc lời giải từ AI hoặc bạn bè trong phòng thi vấn đáp mà không phát ra âm thanh.

# **6\. Chi Tiết Các Khu Vực Cấm (Restricted Zones \- Stealth & Puzzle)**

Các khu vực cấm là những hầm ngục lén lút (Stealth Dungeons) đòi hỏi sự tính toán cẩn thận của người chơi để thu thập các vật phẩm điều kiện:

## **Khu 1: Khu Hội Kín (Tầng hầm Thư viện)**

* **Mục tiêu:** Thu thập "Tài liệu cơ chế thi" và mảnh ghép **Vé Xe Tết**.  
* **Bối cảnh & Thiết kế màn chơi:** Khu vực lưu trữ sách cũ ẩm thấp, ánh đèn huỳnh quang chập chờn. Bản đồ được thiết kế dạng mê cung các giá sách cao ngất ngưởng che khuất góc nhìn.  
* **Cơ chế Stealth & AI:** Các thành viên Hội Kín mặc áo choàng đen cầm đèn tuần tra theo lộ trình định sẵn. Mỗi NPC có một vùng tầm nhìn hình nón (Vision Cone) vẽ bằng kỹ thuật Raycast 2D dạng Mesh. Nếu người chơi bước vào vùng nón, thanh cảnh báo chuyển từ Vàng sang Đỏ. Người chơi phải tính toán thời gian tuần tra, sử dụng Bom khói hoặc nấp vào các tủ hồ sơ rỗng dọc hành lang để lẻn qua. Bị bắt sẽ bị trục xuất ngay về phòng trọ và mất 50% Sanity.

## **Khu 2: Phòng Server & Kho Đề Thi (Tầng thượng Hiệu bộ)**

* **Mục tiêu:** Tải dữ liệu "Bản đồ phòng thi" và mở tủ bảo mật lấy **Quà Biếu Gia Đình**.  
* **Bối cảnh & Thiết kế màn chơi:** Khu vực văn phòng hiện đại với sàn đá hoa cương trơn bóng, hệ thống camera an ninh xoay 90 độ liên tục quét các hành lang chính.  
* **Cơ chế Puzzle & Hacking:** Người chơi phải tiếp cận tủ điện phụ để giải minigame nối dây mạch điện (Circuit Connector Puzzle): Xoay các khớp nối logic trong vòng 30 giây để cắt điện toàn bộ hệ thống camera an ninh. Sau đó, nhanh chóng di chuyển vào phòng Server trung tâm, cắm USB và giữ phím tương tác để hack máy tính dữ liệu trước khi Thầy Trưởng phòng Khảo thí kết thúc vòng tuần tra hành lang quay trở lại.

## **Khu 3: Khu Ký Túc Xá Cũ Bỏ Hoang**

* **Mục tiêu:** Tìm kiếm và giải mã phong ấn của **Bùa May Mắn**.  
* **Bối cảnh & Thiết kế màn chơi:** Dãy nhà 4 tầng xây từ thập niên 90 đã bỏ hoang, vách tường bong tróc, sàn nhà rải rác mảnh kính vỡ và rác thải. Ánh sáng duy nhất đến từ chiếc Đèn pin điện thoại của người chơi.  
* **Cơ chế Sinh tồn & Âm thanh:** Điện thoại có dung lượng pin sụt giảm liên tục theo thời gian thực (cần tìm pin con thỏ nhặt trên bàn để nạp). Màn chơi áp dụng cơ chế cảm biến âm thanh (Audio Detection): Nếu người chơi chạy nhanh đạp phải mảnh chai vỡ, tiếng động sẽ thu hút "Bóng ma Rớt môn" (thực chất là một sinh viên năm thứ 8 bị ám ảnh việc nợ môn chưa chịu ra trường). Khi bóng ma xuất hiện gần, màn hình xuất hiện hiệu ứng nhiễu từ trường (Static Noise) và tiếng thở dồn dập. Người chơi bắt buộc phải lập tức Tắt đèn pin (`F`) và thực hiện minigame "Nín thở": Giữ con trỏ thăng bằng ở giữa thanh hiển thị nhịp thở trong 8 giây cho đến khi bóng ma bỏ đi.

# **7\. Cao Trào: Kịch Bản Chi Tiết 3 Màn Thi Cuối Kỳ (Boss Battles)**

Tuần lễ thi diễn ra dồn dập với 3 cơ chế đối kháng hoàn toàn khác nhau:

## **Màn 1: Thi Thực Hành Code (Stealth \+ Timing)**

* **Bối cảnh:** Phòng máy Lab 402 với 40 sinh viên đang gõ phím. Giảng viên phụ trách phòng máy đi tuần liên tục giữa các dãy máy theo hình chữ Z.  
* **Gameplay:**  
  * Người chơi ngồi trước máy tính với 2 cửa sổ: Màn hình IDE chấm code (Hợp lệ) và Tab trình duyệt ẩn danh bật Công Cụ AI (Bất hợp pháp).  
  * Giữ phím `Space` để mở tab AI và đẩy nhanh thanh tiến độ code bài thi. Tốc độ đầy của thanh tiến độ phụ thuộc vào loại AI đang trang bị (Bản Free, Pro, hay Claude Max).  
  * Khi Giảng viên chuẩn bị ngoái đầu hoặc rẽ vào dãy máy của người chơi, hệ thống phát tín hiệu cảnh báo: Tiếng bước chân nện gót giày to dần và một biểu tượng dấu chấm than `!` màu vàng nhấp nháy trên đỉnh đầu giảng viên.  
  * Người chơi phải lập tức nhả phím `Space` (hoặc nhấn phím `Tab`) để chuyển nhanh về màn hình IDE trắng và bấm các phím chữ cái bất kỳ để "gõ phím giả vờ chăm chỉ".  
  * Nếu bị Giảng viên bắt gặp đang mở tab AI: Người chơi bị lập biên bản kỷ luật đình chỉ thi ngay lập tức ("COOK \- Game Over").

## **Màn 2: Thi Vấn Đáp / Thuyết Trình Nhóm (Dialogue \+ QTE)**

* **Bối cảnh:** Phòng bảo vệ đồ án trước Hội đồng gồm 3 vị Giảng viên phản biện khó tính với các phong cách chất vấn khác nhau.  
* **Gameplay:**  
  * Giảng viên lần lượt tung ra các câu hỏi hóc búa hiển thị dưới dạng các quả cầu lập luận bay về phía thanh phòng thủ của người chơi.  
  * Trong khoảng thời gian giới hạn 5 giây cho mỗi lượt chất vấn, người chơi phải lựa chọn câu trả lời chính xác trong số 4 phương án được đưa ra.  
  * *Hỗ trợ từ trang bị:* Nếu người chơi sở hữu "Tai nghe Bluetooth siêu nhỏ" kết hợp cùng Công cụ AI cao cấp, hệ thống sẽ tự động gạch bỏ bớt 2 đáp án sai và tô sáng từ khóa trọng tâm của đáp án đúng.  
  * Người chơi phải đồng thời thực hiện chuỗi QTE (nhấn các phím mũi tên `W-A-S-D` theo đúng thứ tự hiển thị) để diễn đạt câu trả lời một cách trôi chảy, tự tin, không bị vấp váp để làm đầy thanh "Điểm Thuyết Phục Hội Đồng".

## **Màn 3: Thi Lý Thuyết Đại Cương (Vision Cone \+ Resource Management)**

* **Bối cảnh:** Giảng đường bậc thang rộng lớn với 200 sinh viên. Hai Giám thị gác thi đứng ở hai góc chéo trên bục giảng và cuối phòng, liên tục quét ánh mắt qua lại.  
* **Gameplay:**  
  * Đề thi gồm 50 câu trắc nghiệm trên giấy thi. Điểm Kiến Thức tích lũy được trong suốt quá trình cày cuốc ở thư viện sẽ trực tiếp tự động điền sẵn một số lượng câu hỏi nhất định (Ví dụ: 300 điểm Kiến Thức \= Tự làm đúng chắc chắn 60% bài thi).  
  * Đối với các câu hỏi chưa biết đáp án, người chơi có 2 cách xử lý:  
    1. Mở "Phao thi bỏ túi" (Vật phẩm lấy từ Khu Hội Kín).  
    2. Nghiêng đầu "Liếc bài bạn thân" (Chỉ khả dụng nếu người chơi đã đạt mốc Thân Thiện tối đa với NPC bạn ngồi cạnh từ Nhiệm vụ 9).  
  * *Cơ chế rủi ro:* Khi thực hiện hành vi gian lận (giữ phím `E` để chép bài), thanh "Nghi Ngờ" của phòng thi sẽ tăng dần theo từng giây. Người chơi phải canh lúc cả 2 hình nón tầm nhìn của 2 Giám thị đều quay đi hướng khác (điểm mù giao thoa tầm nhìn).  
  * Nếu thanh Nghi Ngờ đạt đỉnh 100%, Giám thị sẽ bước xuống tận bàn kiểm tra và thu giữ toàn bộ tài liệu, đánh dấu kết thúc học phần với điểm 0\.

# **8\. Hệ Thống Kết Thúc (Multiple Endings)**

Trò chơi sở hữu 3 kết cục khác nhau tùy thuộc vào năng lực học vấn, trang bị và tính trung thực của người chơi trong suốt kỳ học:

* **Cơ chế Kích hoạt & Lưu trữ Tiến trình (Trigger & Post-Ending Persistence):** Đối với Ending 1 và Ending 2, người chơi chủ động bước đến cửa chiếc xe khách giường nằm đỗ tại Bến Xe Miền Đông và nhấn phím tương tác (`E`) để xác nhận "Lên xe về quê" và bắt đầu đoạn Cutscene kết thúc. Sau khi xem xong màn kết và danh đề (Credits), người chơi có thể linh hoạt chọn quay trở lại chế độ Free Roam ở mốc trước khi lên xe hoặc chuyển thẳng sang New Game+ mà vẫn giữ nguyên (persist) toàn bộ vật phẩm Gacha, trang phục sưu tầm và chỉ số đã đạt được.

## **Ending 1: Về Quê Ăn Tết (True Ending)**

* **Điều kiện kích hoạt:** Vượt qua cả 3 môn thi cuối kỳ với điểm số từ Trung Bình đến Khá; sở hữu đầy đủ Vé Xe Tết và Quà Biếu Gia Đình trong hành trang; không bị ghi biên bản vi phạm quy chế thi.  
* **Diễn biến Cutscene:**  
  Nhân vật chính bước ra khỏi cổng trường đại học trong ánh hoàng hôn rực rỡ, hít một hơi thật sâu xua tan đi bao mệt mỏi của một học kỳ sinh tồn khắc nghiệt. Tiếng chuông điện thoại reo lên, là cuộc gọi của mẹ dặn dò đường đi nước bước.  
    
  Cảnh chuyển dần về bến xe tấp nập ngày 28 Tết: Cậu sinh viên tay xách nách mang giỏ quà đặc sản bước lên chuyến xe khách giường nằm quen thuộc. Xe lăn bánh rời khỏi thành phố nhộn nhịp, trên nền nhạc xuân rộn ràng ấm áp.  
    
  *Phần thưởng mở khóa:* Danh hiệu "Sinh Viên Sống Sót", mở khóa chế độ chơi New Game+ mang tên "Học Kỳ 2: Đồ Án Chuyên Ngành & Đi Thực Tập" với độ khó tăng cường.

## **Ending 2: Thủ Khoa Tân Sinh Viên (Secret / Prestige Ending)**

* **Điều kiện kích hoạt:** Vượt qua cả 3 môn thi cuối kỳ với mức điểm Xuất Sắc tuyệt đối (Loại A+); điểm Kiến Thức tích lũy vượt mốc 500 điểm; **hoàn toàn KHÔNG sử dụng bất kỳ công cụ AI hay phao thi gian lận nào** trong suốt cả 3 màn Boss; sở hữu trọn vẹn 3 Mảnh ghép Về Quê.  
* **Diễn biến Cutscene:**  
  Hội trường lớn của trường đại học vang dội tiếng vỗ tay chúc mừng. Tên của nhân vật chính được xướng lên trang trọng ở vị trí Thủ khoa toàn khóa Học kỳ 1\. Cậu được đích thân Thầy Hiệu trưởng trao tặng tấm Giấy khen danh dự kèm suất Học bổng toàn phần giá trị cao.  
    
  Hình ảnh cậu sinh viên rạng rỡ mang theo tấm bằng khen cùng giỏ quà Tết bước lên chuyến xe khách hạng thương gia trở về làng quê trong sự đón mừng hân hoan, tự hào của gia đình và bà con lối xóm. Mẹ cậu rơi nước mắt hạnh phúc khi thấy con mình trưởng thành vượt bậc sau chuỗi ngày tự lập nơi đất khách quê người.

## **Ending 3: Ở Lại Học Lại (Bad Ending)**

* **Điều kiện kích hoạt:** Bị Giám thị lập biên bản đình chỉ thi ở bất kỳ màn thi nào, HOẶC không đạt đủ điểm qua môn ở ít nhất 1 môn học, HOẶC không gom đủ tiền mua Vé Xe Tết trước thời hạn đóng cổng học kỳ.  
* **Diễn biến Cutscene:**  
  Bầu trời thành phố sầm sập đổ cơn mưa rào buốt giá chiều cuối năm. Nhân vật chính đứng lặng lẽ một mình dưới mái hiên trạm chờ xe buýt trống vắng, nhìn theo bóng chiếc xe khách cuối cùng rời bến chạy về quê hương.  
    
  Màn hình điện thoại sáng lên dòng tin nhắn ngắn ngủi từ gia đình: *"Tết này con bận trực làm thêm không về được hả con? Giữ gìn sức khỏe nhé con ơi... Mẹ có gửi ít bánh chưng lên trọ cho con rồi đấy"*. Nhân vật chính ngồi thụp xuống vỉa hè trong sự cô đơn và nuối tiếc, màn hình từ từ chuyển sang tông màu đen xám ảm đạm cùng dòng chữ: "Kỳ sau cố gắng nhé, Tân sinh viên\!".

# **9\. Kiến Trúc Kỹ Thuật & Phân Chia Công Việc Đồ Án (Chiếm 60% Điểm Môn Học)**

Tài liệu kỹ thuật định hướng mô hình lập trình tối ưu cho nhóm sinh viên phát triển trên nền tảng Unity Engine (C\#):

## **Design Patterns Cốt Lõi Áp Dụng**

* **Finite State Machine (FSM):**  
  * Áp dụng quản lý trạng thái Nhân vật chính (`PlayerController`: Idle, Walk, Run, Exhausted, Interacting, MinigameState).  
  * Áp dụng điều khiển AI Tuần tra trong các khu vực cấm (`PatrolGuardAI`: PatrolState, SuspiciousState, ChaseState, ReturnState). Giúp code phân tách rõ ràng, tránh lồng ghép quá nhiều lệnh `if-else` lộn xộn.  
* **Observer Pattern (C\# Actions / UnityEvents):**  
  * Xây dựng hệ thống `EventManager` tập trung.  
  * Khi các sự kiện xảy ra (ví dụ: `OnQuestCompleted`, `OnStatChanged`, `OnExamDetected`), các hệ thống liên quan như UI Manager, Quest Tracker, Audio Manager sẽ tự động cập nhật phản hồi mà không cần tham chiếu trực tiếp (Tight Coupling) lẫn nhau.  
* **Data-driven Design với ScriptableObject:**  
  * Tách biệt toàn bộ dữ liệu cấu hình game ra khỏi mã nguồn logic: Tạo các `QuestDataSO` (lưu tên, mô tả, phần thưởng, cooldown của 12 nhiệm vụ), `GachaItemSO` (lưu tỷ lệ rơi, hình ảnh, chỉ số buff của vật phẩm), và `ExamQuestionSO` (lưu ngân hàng câu hỏi, đáp án đúng sai).  
  * Cho phép các thành viên làm Game Design cân bằng lại chỉ số game một cách trực quan trên Unity Inspector mà không sợ gây lỗi mã nguồn.  
* **Object Pooling Pattern:**  
  * Áp dụng cho các đối tượng xuất hiện liên tục với số lượng lớn trong các minigame như: Dòng người đi bộ trong căn-tin, chướng ngại vật trên đường xe buýt, hiệu ứng nốt nhạc QTE, và hệ thống tia đạn chữ trong màn thi vấn đáp.  
  * Tránh việc liên tục gọi hàm `Instantiate()` và `Destroy()` gây phân mảnh bộ nhớ và giật lag khung hình (Garbage Collection Spikes).

## **Cấu Trúc Scene Hệ Thống**

* `Scene_MainMenu`: Màn hình giới thiệu, cài đặt đồ họa/âm thanh, chọn Save slot.  
* `Scene_DormStreet`: Bản đồ phòng trọ nhân vật, hành lang xóm trọ, quán nước vỉa hè, trạm chờ xe buýt số 08 và Bến xe thành phố. Tại Bến xe, bố trí một vùng `Trigger Collider` kết hợp kiểm tra cờ trạng thái `isReadyToGoHome` để cho phép người chơi chủ động nhấn `E` kích hoạt Ending Cutscene, đồng thời kích hoạt hàm lưu dữ liệu tiến trình Free Roam / New Game+ vào JSON/PlayerPrefs.  
* `Scene_Campus`: Toàn cảnh khuôn viên trường đại học, khu vực Căn-tin, Thư viện, Hội trường, và các chốt dẫn vào 3 Khu vực cấm.  
* `Scene_ExamBoss`: Khối phòng học đóng kín phục vụ riêng cho 3 màn thi cuối kỳ với đầy đủ logic Giám thị và hệ thống giao diện HUD làm bài thi chuyên dụng.

## **Kế Hoạch Phân Chia Tiến Độ 6 Tuần (Milestones)**

Nhóm đồ án gồm 3 \- 4 thành viên có thể theo dõi tiến độ chi tiết theo bảng kế hoạch sau để đảm bảo chất lượng và tiến độ nộp bài:

| Tuần | Mục Tiêu Chính (Milestone) | Nội Dung Công Việc Kỹ Thuật Chi Tiết | Phân Công Đề Xuất |
| :---- | :---- | :---- | :---- |
| **Tuần 1** | Khởi tạo dự án & Core Movement | Khởi tạo Git repository. Thiết lập Project Settings, Import bộ Tilemap Pixel Art. Lập trình bộ điều khiển `PlayerController` di chuyển 8 hướng, tương tác va chạm vật lý và quản lý 4 chỉ số sinh tồn (Stats System HUD). | Lập trình viên chính (Lead Dev) |
| **Tuần 2** | Triển khai Nhóm Nhiệm vụ A & B | Lập trình khung logic Minigame. Triển khai 4 nhiệm vụ Timing (Thư viện, Thể dục, Nghe giảng, Đăng ký tín chỉ) và 4 nhiệm vụ Physics (Mê cung phòng học, Bưng khay cơm, Đón xe buýt, Ném rác). | Lập trình viên 1 & 2 |
| **Tuần 3** | Triển khai Nhóm Nhiệm vụ C & Gacha | Lập trình 4 nhiệm vụ Quản lý/Logic (Làm quen thoại NPC, Trà đá vỉa hè, Pha chế cà phê, Giải đố xếp xe). Xây dựng hệ thống hòm quay Gacha, lưu trữ dữ liệu Trang bị vào Inventory bằng ScriptableObject. | Lập trình viên 2 & UI Designer |
| **Tuần 4** | Xây dựng 3 Khu vực Cấm (Stealth) | Thiết lập hệ thống AI Tuần tra (FSM), dựng vùng tầm nhìn hình nón (Vision Cone Raycast). Lập trình cơ chế giải đố nối dây mạch điện phòng Server và cơ chế cảm biến âm thanh/nín thở tại KTX Cũ. | Lập trình viên chính (Lead Dev) |
| **Tuần 5** | Hoàn thiện 3 Màn Boss Thi Cuối Kỳ | Dựng logic 3 ải thi cử: Cơ chế lén lút mở tab AI trong phòng máy tính, hệ thống QTE đối đáp vấn đáp nhóm, và cơ chế tính toán điểm thi/nghi ngờ trong giảng đường lý thuyết. | Toàn bộ nhóm tập trung |
| **Tuần 6** | Tích hợp Endings, Âm thanh & Polish | Ráp nối hệ thống lưu game (Save/Load Json), lồng ghép hiệu ứng âm thanh SFX, nhạc nền BGM, dựng 3 đoạn Cutscene kết thúc game. Kiểm thử toàn diện (Playtesting), sửa lỗi vặt và đóng gói bản Build nộp đồ án. | Toàn bộ nhóm |

