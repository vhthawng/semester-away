# Design: Sắp lại HUD khám phá, điện thoại kiểu smartphone và app Việc làm thêm (`refactor-hud-phone-jobs`)

## Context

Hiện trạng (tham chiếu CanvasScaler 1440×900 của `UiFactory`):

- HUD được dựng bởi nhiều builder chồng lớp:
  - `Chapter1SceneBuilder` dựng thẻ SV, ô mục tiêu, nút "Lưu & Về Menu", "Bản đồ (Esc)", điện thoại, minimap, nút Gợi ý, thanh phím.
  - `ExplorationUiBuilder` dựng nút Sổ, nhắc tương tác, toast Kỷ niệm, hộp thoại.
  - `SurvivalHudBuilder` dựng bảng chỉ số, đồng hồ, toast hệ thống.
  - `CampusExpansionSceneBuilder` và `DormStreetSceneBuilder` dời các phần tử bằng `transform.Find` với tọa độ riêng (ô mục tiêu ở y −264 và −270).
- Cột trái (thẻ SV, bảng chỉ số, ô mục tiêu) cao khoảng 360px. Đồng hồ giữa (515–925) chồng với nút Sổ (876–1004). Minimap 306×186 ở góc trái dưới. Thanh phím 720px ở đáy.
- Các điểm nhiệm vụ:
  - Khuôn viên (`CampusExpansionSceneBuilder`): `RQ-06` Căn-tin, `RQ-01`/`RQ-04` Thư viện, `RQ-03` giảng đường, `RQ-05` hành lang, `RQ-02` hồ, `RQ-12` bãi xe, `RQ-09` sân.
  - Xóm trọ (`DormStreetSceneBuilder`): `RQ-07` trạm buýt, `RQ-10` trà đá, `RQ-08` và `RQ-11` trong phòng trọ.
  - Mỗi điểm là `LocationHubInteractable` hoặc `RepeatableQuestInteractable`, kèm `WorldQuestBeacon` vàng.
- Minimap chỉ có ở khuôn viên. Dấu nhiệm vụ sẵn sàng màu xanh lá, đang hồi màu xám.
- `PhoneOverlayUI` có 2 tab (Tin nhắn, Lịch học). API `Open(tabIndex)`, `NotifyNewMomMessage`, `RefreshUnreadBadgeFromSlot` đang được `StoryDirector`, `Chapter1Controller`, `DormStreetController` gọi.
- `MinigameHintController` (nút Gợi ý cố định) phục vụ `RoomSearchMinigame` (`MG-03`).
- Menu tạm dừng (`PauseAndMapOverlayUI`) dùng chung cho hai scene, đã có Bản đồ trường và Lưu & Về Menu chính.
- `RepeatableQuestDataSO` có tên, nhóm, thưởng, hồi chiêu; chưa có nơi làm và cách chơi.

## Goals / Non-Goals

**Goals:**

- Một nguồn bố cục HUD duy nhất cho `Scene_Campus` và `Scene_DormStreet`.
- Điện thoại dạng smartphone có điều hướng màn hình chính ↔ app.
- App Việc làm thêm đọc trạng thái trực tiếp từ `RepeatableQuestManager` và dẫn đường bằng màu vàng.

**Non-Goals:**

- Không thêm minimap cho Xóm trọ, không thêm bản đồ toàn màn hình `[M]`.
- Không thêm ô "Hành trình về quê" hay nội dung GĐ3–GĐ5.
- Không đổi luật nhiệm vụ, phần thưởng, hồi chiêu, dữ liệu lưu, phím di chuyển.
- Không đổi HUD ở `Scene_HometownStation` và `MainMenu`/`CharacterCreate`.

## Wireframe đã duyệt

### HUD khám phá (bố cục A)

```
┌────────────────────────────────────────────────────────────────────────────────┐
│ ┌────────────────────────┐    ┌───────────────────────┐     ┌──────────────┐   │
│ │[ảnh] Minh · Bình Định ▣│    │ 08:40 · Ngày 3 · Sáng │     │   MINIMAP    │   │
│ │ Xu 1.250    KT  85/300 │    └───────────────────────┘     │   232×150    │   │
│ │ TL ███████░░░  70      │     [ +80 Xu · +25 KT ]          │  (chỉ ở trường)  │
│ │ TT █████░░░░░  52      │      ↑ một hàng thông báo        └──────────────┘   │
│ └────────────────────────┘                                  ┌──────────────┐   │
│   ▣ = biểu tượng Thẻ SV (mờ khi chưa có)                    │ Mục tiêu     │   │
│                                                             │ (2 dòng)     │   │
│                                                             └──────────────┘   │
│                          (vùng chơi để trống)                                  │
│                                                                                │
│                         ┌────────────────────────┐                             │
│                         │ [E] Học bài thư viện   │          📱•    📓    ☰    │
│                         └────────────────────────┘                             │
└────────────────────────────────────────────────────────────────────────────────┘
```

- Ba nút góc phải dưới chỉ là biểu tượng, không nền: điện thoại (giữ hình `PhoneIcon`, bỏ nền gỗ vàng, chấm đỏ khi có tin), quyển sổ, hamburger.
- Toast Kỷ niệm trượt ra ngay dưới ô mục tiêu rồi ẩn.
- Ở Xóm trọ không có minimap; ô mục tiêu dịch lên sát góc phải trên.

### Điện thoại: màn hình chính

Khung điện thoại dọc khoảng 380×720, nằm bên phải màn hình, trượt lên từ vị trí nút điện thoại. Màng mờ phủ phần còn lại.

```
              ╭──────────────────────────╮
              │ 08:40          ▂▄▆ ▮▮▮▯ │  ← thanh trạng thái, giờ trong game
              │                          │
              │      Ngày 3 · Ca Sáng    │
              │         08:40            │  ← giờ lớn
              │                          │
              │                          │
              │   ┌────┐ ┌────┐ ┌────┐   │
              │   │ 💬•│ │ ✓  │ │ 📅 │   │
              │   └────┘ └────┘ └────┘   │
              │  Tin nhắn Việc làm Lịch học│
              │                          │
              │                          │
              │          ────            │  ← thanh vuốt (trang trí)
              ╰──────────────────────────╯
```

### App Việc làm thêm: danh sách → chi tiết

```
╭──────────────────────────╮      ╭──────────────────────────╮
│ 08:40          ▂▄▆ ▮▮▮▯ │      │ 08:40          ▂▄▆ ▮▮▮▯ │
│ ‹  Việc làm thêm         │      │ ‹  Học bài thư viện      │
│[Tất cả][Sẵn sàng][TL][TT]│      │ Thư viện KHTN · Trường   │
│[KT]                      │      │──────────────────────────│
│ Tinh thần thấp → thử     │      │ Thưởng  +80 Xu · +25 KT  │
│ "Trà đá vỉa hè"          │      │ Hồi chiêu  5 phút        │
│── NHỊP ĐIỆU ─────────────│      │ Trạng thái  Sẵn sàng     │
│● Học bài thư viện        │      │──────────────────────────│
│  Thư viện · Sẵn sàng     │      │ Cách chơi                │
│○ Nghe giảng              │      │ Canh thanh trượt, bấm    │
│  Giảng đường · 02:14     │      │ Space khi kim ở vùng     │
│── VẬN ĐỘNG ──────────────│      │ xanh. Hụt 3 lần là ngủ   │
│✕ Pha chế cà phê          │      │ gục.                     │
│  Khu trọ · Thiếu Thể lực │      │                          │
│── GIẢI ĐỐ ───────────────│      │   ┌──────────────────┐   │
│● Trà đá vỉa hè   ⇄       │      │   │    Dẫn đường     │   │
│  Khu trọ · Sẵn sàng      │      │   └──────────────────┘   │
╰──────────────────────────╯      ╰──────────────────────────╯
 ● sẵn sàng  ○ đang hồi  ✕ khóa  ⇄ ở scene khác
```

`‹` quay lại màn hình trước; ở màn hình chính, `‹`/`Esc`/`P` đóng điện thoại. Khi đang dẫn nhiệm vụ này, nút đổi thành "Đang dẫn đường" và bấm lần nữa để tắt.

### Khi đang dẫn đường

```
┌────────────────────────────────────────────────────────────────────────────────┐
│ [khối chỉ số]             [đồng hồ]                     ┌──────────────┐       │
│                                                         │ MINIMAP  ●   │ ● vàng│
│                                                         └──────────────┘       │
│                                                         [ô mục tiêu như cũ]    │
│                                                                                │
│                     (biển ! của điểm đích nhấp nháy)                        ➤  │
│                                                          ➤ mũi tên vàng ở mép │
└────────────────────────────────────────────────────────────────────────────────┘
```

Không thêm thẻ ghi tên đích. Ô mục tiêu vẫn hiện mục tiêu cốt truyện như cũ.

## Decisions

### D1. Một bảng bố cục HUD và một bước áp dụng chung

Lớp editor `ExplorationHudLayout` giữ hằng số bố cục (lề 16, minimap 232×150 giữ tỉ lệ sơ đồ trường, khối chỉ số 340×162, đồng hồ 264×56, ô mục tiêu 232×84, nút biểu tượng 60) và bước `Apply(canvas, hasMinimap)`. Bước này được gọi sau khi dựng HUD trong `Chapter1SceneBuilder` (scene nền mà `Scene_Campus` mở ra rồi bổ sung), `CampusExpansionSceneBuilder` (sau `SurvivalHudBuilder`) và `DormStreetSceneBuilder`, thay cho các đoạn `transform.Find` dời tọa độ riêng. `Apply` chạy lại được nhiều lần trên cùng canvas. Phần tử bị gỡ (thẻ SV riêng, thanh phím, nút Lưu & Về Menu) được xóa ở cùng bước; nút "Bản đồ (Esc)" trở thành nút Menu (hamburger) và được gắn `OpenPause` bằng persistent listener để lưu vào scene. Menu editor `Học Kỳ Đầu Tiên/18 - Rebuild exploration scenes (HUD layout)` dựng lại ba scene theo thứ tự.

- Phương án loại: viết lại toàn bộ builder HUD từ đầu. Cách này sửa nhiều mã đang được verifier dựa vào và có rủi ro làm hỏng dẫn nhập.
- `Chapter1_FirstDay.unity` chỉ có minimap và thẻ tên (chưa có khối chỉ số); `Apply` để thẻ tên gọn ở góc trái trên, rồi khi `Scene_Campus` thêm khối chỉ số thì `Apply` lần hai gộp thẻ vào khối chỉ số.

### D2. Khối chỉ số gộp thẻ SV

Gỡ thẻ `StudentCard` (tên, quê) ở góc trái trên; tên và quê thành dòng đầu của `SurvivalStatsPanel`. Huy hiệu `StudentCardBadge` (trạng thái Thẻ SV, đang nằm trong đồng hồ) chuyển vào cuối dòng đầu đó (viên 124×22 có icon và chữ ngắn), để đồng hồ chỉ còn giờ và Ngày & Ca. `CharacterPlaygroundHud` có cờ `compactHeader`: bật thì dòng tên là "Tên · Quê" và dòng chi tiết để trống. Các hàng chỉ số xếp: Xu | Kiến thức (mỗi bên nửa hàng), Thể lực, Tinh thần.

Spotlight HUD trỏ tới `SurvivalHudUI.studentCardBadgeBg`; đối tượng này chỉ đổi cha và kích thước nên tham chiếu giữ nguyên, nhưng cần chạy lại verifier dẫn nhập.

### D3. Điện thoại = các màn hình trong một khung

`PhoneOverlayUI` giữ nguyên API công khai. `Open(tabIndex)` ánh xạ: 0 = app Tin nhắn, 1 = app Lịch học, 2 = app Việc làm thêm; không truyền chỉ số thì mở màn hình chính. Phím `P` và nút Điện thoại mở màn hình chính (hiện đang mở thẳng tab 0); `NotifyNewMomMessage(autoOpenPhone: true)` vẫn mở thẳng app Tin nhắn. Bên trong thay tab bằng ngăn xếp màn hình: `Home`, `Messages`, `Schedule`, `Jobs`, `JobDetail`; `‹` thì pop.

Khung điện thoại, thanh trạng thái và nền màn hình là panel bo góc (`UiRoundedPanel`) tô màu theo `UiTheme`, không dùng khung gỗ. Ảnh nền màn hình chính để màu phẳng; ảnh minh họa có thể bổ sung sau theo quy trình ảnh nguồn.

### D4. Dữ liệu app Việc làm thêm

Thêm bảng tĩnh `RepeatableQuestGuideTable` (thư mục `Quests/`). Với mỗi `questId`, bảng ghi tên địa điểm hiển thị và scene (`Scene_Campus`/`Scene_DormStreet`). Điểm đích không lưu trong bảng mà tìm lúc chạy (D5). Đoạn "Cách chơi" lấy từ `description` của `RepeatableQuestDataSO`.

Trạng thái lấy trực tiếp từ `RepeatableQuestManager.CanStartQuest` (lý do khóa) và `GetRemainingCooldown`. Danh sách làm mới mỗi 0,5 giây khi app mở. Bộ lọc TL/TT/KT dựa vào `rewardStamina`/`rewardSanity`/`rewardKnowledge` > 0. Gợi ý: Tinh thần < 30 thì ưu tiên nhiệm vụ hồi Tinh thần đang sẵn sàng; Thể lực < 30 thì ưu tiên nhiệm vụ hồi Thể lực.

Phương án loại: thêm trường vào `RepeatableQuestDataSO`. Cách này phải chạy lại 12 asset và đổi hợp đồng `Contracts/`, trong khi các thông tin này chỉ phục vụ UI.

### D5. Dẫn đường

Thêm `QuestGuidance` (singleton `DontDestroyOnLoad`, không lưu vào ô lưu) giữ `guidedQuestId`. Điểm đích được tìm lúc chạy, không cần bảng đăng ký: mỗi nhiệm vụ đã có một `WorldQuestBeacon` mang `questIds` (thêm getter `QuestIds`), còn trạm VinBus 08 là `CampusBus08Interactable` (khuôn viên) hoặc `BusStop08Interactable` (Xóm trọ, chọn trạm gần nhất).

- Cùng scene: `CampusMinimapHud` tô vàng dấu điểm đích (trạng thái `Guided` ưu tiên hơn xanh/xám). `WorldQuestBeacon` của điểm đích luôn hiện và nhấp nháy (phóng to/thu nhỏ). `GuidanceEdgeArrow` (UI) hiện mũi tên vàng ở mép màn hình khi điểm đích ra ngoài viewport.
- Nội thất: điểm có x > 100 là nội thất (phòng trọ P.204, hành lang Tòa B). Nếu người chơi và điểm đích ở khác phía, đích tạm là `DormDoorPortalInteractable` gần nhất ở phía người chơi. Ở khuôn viên, khi người chơi đang trong Tòa B thì ẩn mũi tên.
- Khác scene: đích tạm là trạm VinBus 08 của scene hiện tại. Khi scene mới load (`SceneManager.sceneLoaded`), guidance tìm lại đích và tự chuyển sang điểm thật.
- Tắt khi: người chơi tới cách điểm đích ≤ 2 đơn vị, chọn nhiệm vụ khác, bấm lại nút Dẫn đường, hoặc load `MainMenu`.

Phương án loại:
- Bảng đăng ký điểm đích riêng mỗi scene: trùng dữ liệu với các beacon sẵn có.
- `StoryObjectiveOverride`/ô mục tiêu: người dùng không muốn ghi chú đích, và ô mục tiêu đang thuộc dẫn nhập.

### D6. Nút Gợi ý minigame

`MinigameHintController` ẩn nút khi `RoomSearchMinigame` không chạy và hiện khi `MG-03` bắt đầu. Hành vi trong `MG-03` không đổi.

### D7. Danh sách phím trong menu tạm dừng

Thêm nút "Phím điều khiển" vào menu tạm dừng, mở một panel con. Phím Sổ là `Tab` (theo `MemoryJournalUI`). Đóng panel con thì về menu tạm dừng.

### D9. Modal trên cùng và đóng bằng vùng mờ

`UiModal` (runtime) cung cấp `BringToFront` (gọi mỗi lần mở bảng) và `CloseOnBackdrop` (gắn lên lớp nền mờ). Thứ tự dựng HUD không còn quyết định bảng nào bị che. Cú bấm trên nội dung nổi bọt lên lớp nền bị bỏ qua vì đối tượng được bấm không phải lớp nền, hoặc điểm bấm nằm trong một panel con. `Esc` do từng controller xử lý như trước.

### D10. Khối chỉ số gọn, minimap tròn, mũi tên cạnh nhân vật (vòng phản hồi chơi thử)

Thay các quyết định tương ứng ở D1, D2 và D5:
- Khối chỉ số 340×96 nền tối: chân dung tròn 80 px (`HudAvatar` ghép lớp trang phục, tóc, mắt của khung đứng mặt trước, cắt ô 36×36 px quanh đầu), tên · quê, hai thanh có số nằm giữa, dòng cuối Xu · Kiến thức · Thẻ SV.
- Minimap tròn 168 px: `Mask` hình tròn, sơ đồ 440×233 cuộn để nhân vật ở tâm, chấm đích ngoài vòng được ghim vào viền; chú thích tên tòa chỉ hiện trong Tòa B (và khu Căn-tin).
- Ô mục tiêu rộng 304, cao theo nội dung (`ContentSizeFitter`). Toast Kỷ niệm chuyển xuống góc trái dưới.
- `GuidanceArrow` thay mũi tên ở mép màn hình: xoay quanh nhân vật ở bán kính 96 px, ẩn khi cách đích dưới 2.5 đơn vị.

### D8. Icon UI

Các icon là glyph UI phẳng, không phải đồ họa thế giới game, nên không đi qua quy trình ảnh nguồn của skill `hibit-32bit-pixel-art`; người dùng đã duyệt cách làm này cho nhóm icon UI. Hamburger lấy từ ảnh người dùng cung cấp (`art/previews/ui-icons/hamburger-source.png`, độ sáng → alpha, mực #2B211C). Quyển sổ và 3 icon app (Tin nhắn, Việc làm thêm, Lịch học) do script `art/previews/ui-icons/generate-ui-icons.ps1` vẽ ở 512 px rồi thu về 128 px. Kết quả nằm trong `src/Assets/Game/UI/Common/Sprites/HudIcons/`, import Sprite, lọc Bilinear, không nén (`HudIconAssets.EnsureImport`). Nút Điện thoại dùng `PhoneIcon` hiện có trên nền trong suốt. Icon trên HUD có viền kem mỏng để nổi trên cảnh.

## Risks / Trade-offs

- [Verifier tìm theo tên đối tượng cũ] → Cập nhật `Chapter1FirstDayVerifier`, `ExplorationDialogueJournalVerifier`, `MemberBB2Verifier` trong cùng nhóm task với phần đổi tên. Chạy batch, chỉ đọc dòng tổng kết và `[FAIL]`.
- [Spotlight dẫn nhập trỏ sai ô sau khi gộp thẻ SV] → Spotlight lấy `RectTransform` theo tên mới. Chạy lại verifier dẫn nhập (`StoryDirectorVerifier`).
- [Dẫn đường sang scene khác khi chuyến xe có cutscene] → Guidance chỉ đọc registry sau khi scene đích load xong, nên không phụ thuộc cutscene.
- [Điện thoại dọc che một phần cảnh bên phải] → Có màng mờ và gameplay đã dừng (điện thoại vẫn đặt ngữ cảnh `Dialogue` như hiện tại), chấp nhận được.
- [Icon tự vẽ khác phong cách pixel của thế giới game] → Chỉ dùng cho glyph UI phẳng; người dùng có thể thay ảnh trong `HudIcons/` bằng bản khác cùng tên mà không cần sửa mã.

## Migration Plan

Dựng lại `Scene_Campus` và `Scene_DormStreet` bằng builder. Không đổi dữ liệu lưu, nên ô lưu cũ dùng được ngay. Muốn quay lại thì revert commit và dựng lại scene.
