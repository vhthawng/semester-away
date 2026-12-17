# Design: Dẫn chuyện & hướng dẫn xuyên suốt (`add-story-director-onboarding`)

## Context

Xem [proposal.md](proposal.md) — Why. Nguồn phạm vi hiện hành là [kế hoạch GĐ1–GĐ2](../../../docs/ke-hoach-gd1-gd2-2-nguoi.md). Hiện trạng kỹ thuật liên quan:

- `Scene_HometownStation` gồm cảnh bến xe (nói chuyện với Mẹ, ôm thùng xốp, biển nhắc, vùng lên xe) rồi mới sang cutscene xe khách ven biển 28 giây với 4 dòng suy nghĩ (`HometownStationController.UpdateStoryCaption`), fade vào/ra và chuyển sang `Scene_DormStreet`.
- `Scene_DormStreet` do `DormStreetController` điều phối, đã có banner mục tiêu riêng (`objectiveTitleText`/`objectiveDetailText`) và hai vùng `ExteriorStreet` / `DormRoomInterior`.
- `Scene_Campus` được dựng bằng cách mở `Chapter1_FirstDay` rồi bổ sung nội dung; scene chứa **cả** `Chapter1Controller` (đang bật, có `LateUpdate` kéo camera về nhân vật mỗi frame và `Start` dịch chuyển nhân vật về sân) **và** `CampusExpansionController`.
- `SaveSlotData.storyFlags` đã tồn tại trong schema lưu v2 và được `DialogueRunner` ghi khi hiệu ứng `setFlag` chạy; `GameSession.SaveCurrentSlot()` ghi ngay xuống ô đang chơi.
- `PhoneOverlayUI` dựng tin nhắn Mẹ; `SurvivalHudUI` giữ tham chiếu private tới từng ô chỉ số; `CampusMinimapHud` có `targetDot` dùng chung cho mục tiêu nhiệm vụ.
- Luồng Chương 2 Hòa nhập cũ (`Chapter2_Integration.unity`, `AREA-06`, `Q-06`, `MG-04`, `DIA-01`, cổng chuyển Chương 1→2 và tin mở Chương 2/3) đã bị gỡ hẳn khỏi game theo kế hoạch mới.

## Goals / Non-Goals

**Goals**

- Một nơi duy nhất quyết định "mốc dẫn chuyện nào đang mở" cho từng scene, đọc/ghi qua dữ liệu lưu hiện có.
- Thẻ tiêu đề, độc thoại, làm nổi bật HUD và đoạn bay camera dùng lại phong cách hình ảnh đã có, không thêm bộ UI thứ hai cho cùng mục đích.
- Ba controller đang cùng ghi banner mục tiêu (`Chapter1Controller`, `DormStreetController`, `CampusExpansionController`) không tranh chữ với dẫn nhập.
- Dẫn nhập khuôn viên kết thúc đúng tại buổi học đầu tiên ở `B204` rồi bàn giao cho vòng lặp 12 nhiệm vụ GĐ2, không còn cổng chương hay nội dung Chương 2 cũ.

**Non-Goals**

- Không đổi schema lưu, không thêm trường lưu mới.
- Không thêm trang Kỷ niệm, NPC, minigame hay nhiệm vụ ngoài việc giữ `Q-01`, `Q-02`, `MEM-01`, `MEM-02`, `MEM-04`, `MG-03`.
- Không triển khai GĐ3–GĐ5 (Gacha, ba khu vực cấm, thi boss, ba ending mới) trong change này.
- Không làm dẫn chuyện phản ứng theo đời sống (giới nghiêm, mưa, kiệt sức, overthinking) và mốc Kiến thức trong change này.
- Không viết lại cutscene 28 giây đã hoàn tất.

## Decisions

### 1. `StoryDirector` theo scene, không phải singleton xuyên scene

Mỗi scene dẫn nhập có một `StoryDirector` riêng, `Start()` đọc ô lưu, đối chiếu danh sách mốc của scene mình, phát mốc chưa xem, ghi cờ rồi `SaveCurrentSlot()`. Trạng thái "đang phát" chỉ sống trong scene.

- Lý do: mốc gắn với scene và vùng; singleton `DontDestroyOnLoad` phải chờ sự kiện tải scene và dễ phát nhầm khi chuyển cảnh nhanh.
- Đã cân nhắc: một `StoryDirector` xuyên scene đặt trong `GameBootstrap` — loại vì khó xác định thời điểm scene sẵn sàng và khó tách lỗi theo scene.

### 2. Cờ dẫn nhập dùng `storyFlags` với tiền tố `STORY_`

Thêm hằng vào `GameIds`: `STORY_TITLE_DEPART`, `STORY_TITLE_DORM`, `STORY_DORM_ARRIVAL`, `STORY_ROOM_FIRST`, `STORY_CAMPUS_FLYOVER`, `STORY_CARD_STEP`, `STORY_FIRST_LESSON`, `STORY_PHONE_DAY1`, `STORY_PHONE_DAY1_READ`. Không thêm trường vào `SaveSlotData`.

- Lý do: `storyFlags` đã được lưu/tải theo từng ô, đã được `DialogueRunner` dùng, nên không cần migration dữ liệu và ba ô lưu tự độc lập.
- Đã cân nhắc: trường `storyProgress` riêng — loại vì phải tăng `CurrentSchemaVersion` và viết mã chuyển đổi cho save cũ.
- Các cờ hướng dẫn NPC cũ (`STORY_VY_GUIDE`, `STORY_TUAN_GUIDE`) đã bị xoá khỏi `GameIds` cùng luồng Chương 2 cũ.

### 3. Một nguồn ưu tiên banner mục tiêu

`StoryDirector` đăng ký một override ngắn hạn (`StoryObjectiveOverride`) gồm tiêu đề và mô tả. `Chapter1Controller.RefreshObjectiveHud()` và `DormStreetController.RefreshObjectiveBanner()` đọc override trước, nếu có thì dùng chữ của dẫn nhập, nếu không thì giữ logic cũ. Khi mốc kết thúc, `StoryDirector` xoá override và gọi lại hàm refresh của controller.

- Lý do: các controller hiện ghi banner theo sự kiện (đổi ca, hoàn tất thoại, đổi vùng). Nếu `StoryDirector` ghi trực tiếp mỗi frame sẽ đè lẫn nhau và nhấp nháy chữ.
- Đã cân nhắc: cho `StoryDirector` tự sở hữu một banner riêng — loại vì trùng UI và che banner mục tiêu thật.

### 4. Làm nổi bật HUD qua sự kiện, không qua tham chiếu trực tiếp

`SurvivalHudUI` đăng ký nhận `GameEventManager.OnHudHighlightRequested` cho pulse ngắn (`RequestHighlight`) và `GameEventManager.OnHudSpotlightChanged` cho spotlight hướng dẫn (`RequestSpotlight`). Khoá dùng mã ổn định: `hud_stamina`, `hud_sanity`, `hud_knowledge`, `hud_coins`, `hud_student_card`. Thêm trường tuỳ chọn `highlightHudKey` vào `DialogueEffect` để JSON thoại yêu cầu làm nổi bật đúng ô khi tới dòng tương ứng.

Spotlight dùng `HudSpotlightOverlay`: một màng tối phủ các phần HUD còn lại, chừa một ô cắt đúng hình chữ nhật của ô chỉ số đang nhắc và vẽ khung vàng quanh ô đó. `DialogueRunner` bật spotlight theo `highlightHudKey` khi hiện node, tắt khi thoại kết thúc hoặc bị bỏ qua. Lớp `DialogueOverlayRoot` được đưa lên trên lớp tối để dòng hướng dẫn phía dưới vẫn đọc được. Pulse nhẹ cũ (`HudHighlightPulse`) vẫn dùng cho gợi ý chạy nhanh ở Xóm trọ và nhắc Thẻ SV.

- Lý do: `SurvivalHudUI` được dựng trong scene builder, có thể vắng mặt ở scene không có sinh tồn; sự kiện tránh NullReference và tránh buộc `StoryDirector` biết cấu trúc HUD. Overlay riêng giúp người chơi chỉ thấy đúng chỉ số đang được giải thích mà không khóa di chuyển hay đổi giá trị chỉ số.
- Đã cân nhắc: `StoryDirector` giữ `SurvivalHudUI` và gọi trực tiếp — loại vì wiring theo scene dễ gãy khi rebuild scene.
- Đã cân nhắc: dùng pulse đổi màu/scale như cũ cho lời nhắc — loại vì không đủ tách chỉ số khỏi các HUD khác khi người chơi mới đọc hướng dẫn.

### 5. Bay camera bằng cách mượn quyền điều khiển camera của `Chapter1Controller`

`Chapter1Controller` thêm thuộc tính `ExternalCameraControl`. Khi bật, `LateUpdate` bỏ qua `SnapCameraToPlayer`. `CampusFlyoverCamera` bay khoảng 15 giây qua 8 điểm ngắm (Tòa Điều Hành → cổng trường → Vườn Điều/Hồ trung tâm → Tòa F/G → Tòa E/B4.2 → Căn-tin → Tòa C → Tòa B), zoom rộng lên `orthographicSize` 17 để bao quát cả dãy tòa học, cho phép bỏ qua bằng phím hoặc nút trên màn hình, rồi trả camera về nhân vật và tắt cờ.

- Lý do: `Scene_Campus` có `Chapter1Controller` đang bật; không có cờ này camera sẽ bị kéo về nhân vật mỗi frame và đoạn bay không nhìn thấy. Thời lượng và khung hình rộng đủ để người chơi soi hết các cảnh quan từ Nhà Điều Hành tới các tòa học.
- Thứ tự thực thi: `StoryDirector` bật cờ trong `Awake()` để `Start()` của `Chapter1Controller` (dịch chuyển nhân vật về sân) không kéo camera theo.
- Đã cân nhắc: tắt hẳn `Chapter1Controller` trong `Scene_Campus` — loại vì scene đang phụ thuộc controller này cho nhiệm vụ đầu tiên và HUD mục tiêu.
- Đã cân nhắc: giữ đoạn bay 3,5 giây chỉ qua cổng → sân → Tòa B — loại vì quá ngắn và bỏ sót Nhà Điều Hành, Vườn Điều/Hồ trung tâm, căn tin và các tòa học.

### 6. Thẻ tiêu đề và độc thoại là hai lớp khác nhau

`TitleCardUI` (viền letterbox, tiêu đề, phụ đề, nút "Bỏ qua") dùng `InputContext.Cutscene`, tự tắt sau 3–4 giây hoặc khi bấm phím/nút. `InternalMonologueUI` chỉ là dải chữ mờ ở đáy màn hình, không đổi ngữ cảnh đầu vào, tự tắt sau vài giây. Độc thoại nhập cảnh Xóm trọ có hai nhịp: nhìn con hẻm lạ bên cạnh balo và thùng xốp, rồi nhắc nhặt đồ và chạy nhanh bằng Shift; nhịp chạy nhanh kèm nháy thanh Thể lực qua khoá `hud_stamina`.

- Lý do: yêu cầu "không khoá di chuyển cho độc thoại/tin nhắn" chỉ áp cho độc thoại; thẻ tiêu đề cần dừng nhân vật để người chơi đọc mốc chuyện.
- Đã cân nhắc: dùng chung một lớp phủ cho cả hai — loại vì sẽ khoá di chuyển nhầm.

### 7. Hướng dẫn bốn chỉ số HUD nằm trong buổi học đầu tiên ở `B204`

- `ch1_classroom_b204_welcome.json` (`DIA_CH1_B204_WELCOME`) là mạch duy nhất dạy bốn chỉ số: Giảng viên mở đầu → Vy chào và giới thiệu bốn chỉ số → bốn node lần lượt Xu (`hud_coins`) → Thể lực (`hud_stamina`) → Tinh thần (`hud_sanity`) → Kiến thức (`hud_knowledge`), mỗi node đặt `highlightHudKey` trong `onFinishEffect`; node cuối trao `MEM-01`, hoàn tất `Q-01` và đặt cờ `CHALK_TRACE_AREA03`.
- `Chapter1Controller.HandleDialogueCompleted` ghi thêm `FLAG_KNOWS_ROOM_B204` và `STORY_FIRST_LESSON` khi hoàn tất mạch chào lớp; `DialogueRunner`/`DialogueEffect` chỉ có một `setFlag` nên không nhồi thêm cờ thứ hai vào node cuối.
- `npc01_vy_intro.json` (`DIA_VY_Q02_INTRO`) chỉ còn mạch làm quen 3 lựa chọn với `MEM-02`, `Q-02`, cờ lựa chọn và `REL_NPC01_Q02`; bỏ bốn node HUD và câu "bốn chỉ số".
- `npc02_tuan_intro.json` (`DIA_TUAN_INTRO`) chỉ còn chỉ căn tin/dấu nhiệm vụ, 2 lựa chọn, `MEM-04` và `REL_NPC02_LVL02`; bỏ cờ hướng dẫn và câu về CLB. Sau khi hoàn tất, `StoryDirector.RefreshCompanionDialoguePaths` đổi đường dẫn Anh Tuấn sang `npc02_tuan_chat.json` khi ô lưu đã có `MEM-04`.
- `dorm_landlady_unlock.json` nêu đủ ba điểm (P.204, quán nước, tuyến 08) và giữ nguyên hiệu ứng `DORM_UNLOCKED`.
- `dorm_prologue_bd.json`/`dorm_prologue_qng.json` mở đầu bằng "Sáng hôm sau ở Thủ Đức"; `dorm_desk_guide.json` rút gọn chỉ còn mẹo bàn học/thùng xốp; `ch1_vy_after_both.json` và `ch1_campus_junction_sign.json` không còn nhắc cổng Chương 2.
- `DormStreetController` ghi cờ `PROLOGUE_BONUS` trong `storyFlags` đúng lần đầu cấp 50 Xu cho balo (save cũ đã có `PROLOGUE_DONE` vẫn được coi là đã nhận) để tải lại giữa chừng không cộng lặp; `PROLOGUE_DONE` tiếp tục do hiệu ứng `setFlag` của thoại thùng xốp hoặc thao tác cất đồ vào tủ lạnh đặt.

- Lý do: người chơi mới được dạy bốn chỉ số đúng lúc ngồi trong lớp `B204` theo kế hoạch GĐ1 ("học 4 chỉ số trong buổi học đầu tiên"), còn hai NPC chính chỉ đóng vai trò làm quen/tùy chọn nên trò chuyện lại không phát lại hướng dẫn.
- Đã cân nhắc: để Vy dạy bốn chỉ số ở khuôn viên như bản gộp cũ — loại vì lặp nội dung với buổi học đầu tiên và trùng lặp hai nơi hướng dẫn.
- Hiệu ứng chỉ commit khi người chơi đi hết mạch (hoặc chọn lựa chọn); bấm bỏ qua giữa chừng không cấp thưởng nhưng cho phép phát lại mạch ở lần tương tác sau.

### 8. Tin nhắn Mẹ ngày đầu: mở rộng tối thiểu `PhoneOverlayUI`

Thêm đoạn tin nhắn ngày đầu khi cờ `STORY_PHONE_DAY1` bật (đặt khi tới Xóm trọ trong mốc "Sáng hôm sau"): chuỗi tin nhắn hiển thị tin `[Tối nay · 19:20] Mẹ (FAM-01)` thay cho tin `[Sáng nay · 07:15]` cũ để không có hai tin "ngày đầu" chồng chéo. Chấm đỏ tính thêm trạng thái chưa đọc của tin này (`STORY_PHONE_DAY1_READ`). Hai tin mở Chương 2/3 cũ và biến `ch2Sent`/`ch3Sent` đã bị xoá; không thay hệ thống tin nhắn bằng catalog mới.

- Lý do: `PhoneOverlayUI` đang dựng chuỗi cứng; thay bằng catalog là thay đổi lớn ngoài phạm vi.
- Đã cân nhắc: thêm tin Mẹ ngày đầu thành tin thứ hai nối sau tin sáng cũ — loại vì hai tin một sáng một tối cùng nói về "ngày đầu" gây rối mốc chuyện.

### 9. Chỉ dẫn vị trí tạm dùng lại bản đồ nhỏ và biển chỉ dẫn

`CampusMinimapHud` thêm `SetStoryTarget(Vector2 worldPos)` / `ClearStoryTarget()`; mục tiêu dẫn nhập được ưu tiên hơn `targetDot` của nhiệm vụ. Trong thế giới, `StoryDirector` di chuyển một `WorldQuestBeacon` dùng chung (`ConfigureAlwaysVisible`) tới mục tiêu của bước đang mở: bước 0 chỉ bàn Thẻ sinh viên ở Tòa Điều Hành cạnh cổng trường, bước 1 chỉ Tòa B (`campusToaBPos`) để tìm lớp `B204`. Khi buổi học đầu tiên hoàn tất, dấu tạm tắt và bản đồ nhỏ trở lại đánh dấu nhiệm vụ lặp lại.

- Lý do: người chơi mới cần chỉ đường ngay trong thế giới, không phải mở bản đồ lớn.
- Đã cân nhắc: thêm marker riêng cho từng bước — loại vì trùng cơ chế và dễ sót khi dọn.

### 10. Quy tắc cho ô lưu đã đi qua mốc

Khi `StoryDirector` khởi động, nó đối chiếu tiến trình đã có để đánh dấu các mốc trước đó là đã xem: save cũ ở Xóm trọ (có `DORM_UNLOCKED` hoặc `PROLOGUE_DONE` nhưng chưa từng có `STORY_TITLE_DORM`) sẽ bỏ qua thẻ tiêu đề Xóm trọ và độc thoại nhập cảnh; save mới đi qua dẫn nhập vẫn có thể có `PROLOGUE_DONE` từ thoại thùng xốp giữa chừng nên không bị nhận nhầm là save cũ. Ở khuôn viên, nếu có tiến trình cũ (`Q-01`, `Q-02` hoặc `KNOWS_ROOM_B204`) và không có bất kỳ dấu hiệu luồng mới nào (`STORY_TITLE_DEPART`, `STORY_TITLE_DORM`, `STORY_DORM_ARRIVAL`, `STORY_CAMPUS_FLYOVER`, `STORY_CARD_STEP`, `STORY_FIRST_LESSON`) thì bỏ qua toàn bộ dẫn nhập campus. Save mới dù đã xong `Q-01`/`Q-02` vẫn tiếp tục đúng các bước còn thiếu. Save có Thẻ SV nhưng chưa có tiến trình campus cũ vẫn phát thẻ tiêu đề và flyover nhưng bỏ qua bước nhận Thẻ SV để đi thẳng tới `B204`.

- Lý do: tránh việc save đang ở giữa GĐ1 đột nhiên bị phát lại thẻ tiêu đề Xóm trọ hoặc bắt người chơi đã có thẻ quay lại Tòa Điều Hành, đồng thời không bỏ sót bước dẫn nhập của save mới.
- Đã cân nhắc: chỉ dựa vào cờ `STORY_*` — loại vì save cũ không có cờ đó.
- Tương thích `Q-01`: `Chapter1Controller`, `StoryDirector`, `PauseAndMapOverlayUI` và `CampusMinimapHud` coi ô lưu đã hoàn thành `Q-01` là tương đương `STORY_FIRST_LESSON` để save cũ không bị kẹt lại ở bước tìm lớp hoặc phát lại dẫn nhập.

### 11. Mốc 1 gắn với cảnh bến xe, không gắn với cutscene ven biển

Thẻ "Chuyến xe nhập học · {quê} → TP.HCM" hiện ngay khi vào `Scene_HometownStation`, trên một nhịp fade đen ngắn 0,4 giây và trước khi người chơi đi lại. Toàn bộ đoạn bến xe (nói chuyện Mẹ, ôm thùng xốp, biển nhắc, vùng lên xe) và cutscene 28 giây giữ nguyên; thẻ không chờ tới lúc lên xe.

- Lý do: mốc "rời quê" bắt đầu từ bến xe chứ không phải từ lúc xe chạy; đặt ở đầu cảnh để người chơi biết mình đang ở đâu trước khi đi lại.
- Đã cân nhắc: gắn thẻ vào lúc bấm lên xe — loại vì phải sửa luồng lên xe và dễ chen vào nhịp fade chuyển cảnh 0,55 giây.

### 12. Thẻ sinh viên chỉ cấp tại Tòa Điều Hành, kết thúc dẫn nhập tại `B204`

`DormStreetController.HandleRideVinBusToCampus` giữ chuyến VinBus 08 đầu miễn phí nhưng MUST NOT tự gọi `GrantStudentCard()`. Thẻ SV nhựa chỉ được cấp khi người chơi tương tác `StudentIdDeskInteractable` (`Campus_StudentIdDesk`, Tòa Điều Hành cạnh cổng trường, toạ độ `(28.5, -18.4)`). Banner mục tiêu, dấu trên bản đồ nhỏ và biển `!` vàng dẫn tới bàn này ở bước 0; modal VinBus 08 ở Xóm trọ đổi lời nhắc sang chỉ Tòa Điều Hành.

Sau khi có Thẻ SV, bước 1 là nhiệm vụ **"Tìm phòng học & Buổi học đầu tiên"**: `StoryObjectiveOverride` trỏ Tòa B, `CampusMinimapHud`/biển vàng trỏ `campusToaBPos`, người chơi vào Tòa B, lên Tầng 2 chọn đúng cửa `B204` (`MG-03`), đi hết mạch chào lớp có bốn node spotlight HUD. `Chapter1Controller.HandleDialogueCompleted` ghi `FLAG_KNOWS_ROOM_B204`, `STORY_FIRST_LESSON`; `StoryDirector.Sync`/`TickCampus` gọi `FinishCampusOnboarding`, xoá override, tắt dấu dẫn nhập và `Chapter1Controller.RefreshObjectiveHud()` hiển thị "Nhận nhiệm vụ lặp lại…". Không còn cổng Chương 1→2, `AREA-06`, `Q-06`, `MG-04` hay `Chapter2_Integration`.

- Lý do: trước đây cấp thẻ ngay khi lên xe làm bước "nhận Thẻ SV" bị bỏ qua; đồng thời kế hoạch GĐ1 kết thúc dẫn nhập bằng buổi học đầu tiên tại `B204` chứ không bằng Chương 2 cũ.
- Đã cân nhắc: giữ cấp tự động và chỉ thêm lời nhắc — loại vì người chơi đã có thẻ sẽ không cần ghé Tòa Điều Hành.
- Save cũ đã có `HAS_STUDENT_CARD` vẫn đi thẳng tới bước `B204` theo mục 10; không cần chuyển đổi dữ liệu lưu.

## Risks / Trade-offs

- [Camera giật về nhân vật trong lúc bay] → `ExternalCameraControl` bật từ `Awake()`, và `CampusFlyoverCamera` giữ camera ở vị trí riêng cho tới khi kết thúc hoặc bị bỏ qua.
- [`Chapter1Controller.Start()` dịch chuyển nhân vật về sân, lệch điểm bắt đầu flyover] → camera bay theo toạ độ tuyệt đối, không theo nhân vật; sau khi bay mới kéo về nhân vật.
- [Ba controller cùng ghi banner mục tiêu] → chỉ `StoryObjectiveOverride` được ưu tiên; controller khác vẫn gọi hàm refresh của mình nhưng đọc override trước.
- [Thêm `InputContext.Cutscene` làm mã cũ hiểu sai trạng thái] → chỉ dùng cho thẻ tiêu đề/bay camera; khi kết thúc luôn trả về `Exploration`, verifier kiểm tra lại ngữ cảnh sau mỗi mốc.
- [Thẻ tiêu đề mốc 1 chen vào đoạn bến xe] → thẻ hiện ngay khi vào cảnh trên nhịp fade đen 0,4 giây, trước khi người chơi đi lại; không đụng đoạn nói chuyện Mẹ, ôm thùng xốp, vùng lên xe hay `rideElapsedSec`.
- [Nháy thanh Thể lực bị hiểu là tụt chỉ số] → nháy chỉ đổi viền và độ sáng, không đổi giá trị Thể lực, tự tắt sau một nhịp.
- [Màng tối spotlight che mất dòng hướng dẫn ở `B204`] → `DialogueOverlayRoot` được đưa lên trên lớp overlay khi bật spotlight; overlay không nhận raycast và không đổi `InputContext`.
- [Flyover dài gây sốt ruột] → có nút "Bỏ qua giới thiệu" trên màn hình cùng phím Space/Enter/Esc; bỏ qua trả camera và điều khiển ngay.
- [Người chơi đã có Thẻ SV từ save cũ] → bỏ qua bước 0 theo bảng đối chiếu tiến trình; ghi rõ khi báo cáo để người chơi thử ô lưu mới.
- [Save cũ đột nhiên thấy dẫn nhập] → quy tắc đối chiếu tiến trình ở mục 10.
- [Bấm bỏ qua giữa mạch thoại `B204` hoặc của Vy/Tuấn rồi tải lại vẫn thấy hướng dẫn] → `DialogueRunner.CancelDialogue` không cộng dồn hiệu ứng, nên cờ `STORY_FIRST_LESSON`/`MEM-*` và phần thưởng chưa được ghi; lần sau người chơi tương tác lại từ đầu mạch. Đây là hành vi chủ ý để không mất nội dung hướng dẫn khi bỏ qua giữa chừng.
- [Nút "Tiếp tục" ở màn hình chính đưa nhầm về Xóm trọ/Chapter1_FirstDay cũ] → khi lên VinBus 08 lần đầu, `currentAreaId` được đặt `Scene_Campus`; nếu người chơi đã ở khuôn viên và file lưu chứa `AREA-*` (do minimap/bản đồ đọc mã khu vực), nút "Tiếp tục" nhận diện `AREA-*` và vẫn mở `Scene_Campus`, không bao giờ mở `Chapter2_Integration` (đã xoá). Nhãn minimap/bản đồ tiếp tục đọc `AREA-*` nên không hỏng.
- [Người chơi bấm Skip liên tục làm mất mốc chưa kịp ghi] → ghi cờ ngay khi bắt đầu phát mốc, trước khi hiện hình.
- [Tài nguyên `Assets/Game/Art/Chapter2/` còn sót gây hiểu nhầm Chương 2 cũ] → thư mục chỉ còn được dùng cho căn tin/trà đá GĐ2 (`CampusExpansionSceneBuilder`, `DormStreetSceneBuilder`, `GameCharacterSpriteImporter`); không còn script/scene/build asset Chương 2 cũ.

## Migration Plan

1. Thêm hằng cờ và trường `highlightHudKey` (mặc định rỗng) — save cũ đọc được vì JSON thiếu trường thì nhận giá trị mặc định.
2. Thêm `StoryDirector`, `HudSpotlightOverlay` (tạo lúc chạy bởi `SurvivalHudUI`, không cần serialize vào scene) và UI vào scene builder; chạy lại menu dựng scene (`Chapter1_FirstDay.unity`, `Scene_Campus.unity`) để scene có tham chiếu mới và không còn cổng Chương 2.
3. Xoá thư mục/sản phẩm Chương 2 cũ khỏi `src/` và `EditorBuildSettings`; giữ `Assets/Game/Art/Chapter2/` cho tài nguyên GĐ2.
4. Không cần chuyển đổi dữ liệu lưu; ô lưu cũ nhận quy tắc đối chiếu tiến trình ở mục 10 (`Q-01` tương đương `STORY_FIRST_LESSON`).
5. Rollback: xoá thành phần `StoryDirector` khỏi scene và trả `Chapter1Controller`/`DormStreetController` về nguyên trạng; cờ `STORY_*` còn lại trong save không ảnh hưởng gameplay.

## Open Questions

- Câu chữ cuối cùng của ba thẻ tiêu đề và các dòng độc thoại có thể chỉnh khi duyệt nội dung; không đổi kiến trúc hay phạm vi.
- Có nên gom toàn bộ tin nhắn điện thoại thành catalog data-driven ở change sau hay không; hiện chỉ mở rộng tối thiểu `PhoneOverlayUI`.
