using System;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Minigame Gấp đồ vào Vali về quê (Phòng trọ P.204 — Nano Banana 32-bit Hi-Bit Pixel Art):
    /// - Điều khiển trực tiếp nhân vật người chơi (WASD / Mũi tên / Click sàn) đi lại trong phòng trọ P.204.
    /// - Đến gần từng món đồ (Quần áo, Laptop &amp; Sạc, Sách vở &amp; Kỷ niệm, Quà Sài Gòn) bấm [E] / [SPACE] để nhặt lên tay,
    ///   rồi mang lại chiếc Vali đang mở ở giữa phòng bấm [E] / [SPACE] để gấp gọn bỏ vào Vali!
    /// - Bỏ đủ 4/4 món đồ → Đóng khóa Vali hoàn tất, sẵn sàng ra Bến xe về quê đoàn tụ.
    /// </summary>
    public sealed class FinalExamPackingMinigame : MonoBehaviour
    {
        static readonly string[] ItemNames =
        {
            "Quần áo gấp gọn",
            "Laptop & Cục sạc",
            "Sách vở & Sổ Kỷ niệm",
            "Quà Sài Gòn cho Ba Mẹ"
        };

        // Normalized anchors (0..1) inside the sunlit P.204 room stage
        static readonly Vector2[] ItemRoomAnchors =
        {
            new Vector2(0.760f, 0.365f), // 0: Quần áo cạnh giường
            new Vector2(0.640f, 0.495f), // 1: Laptop & sạc cạnh bàn học / quạt
            new Vector2(0.115f, 0.485f), // 2: Sách vở cạnh kệ sách
            new Vector2(0.320f, 0.515f), // 3: Quà Sài Gòn trước tủ lạnh
        };

        // Packed slots neatly inside the open navy/leather Vali in center-bottom
        static readonly Vector2[] ValiSlotAnchors =
        {
            new Vector2(0.440f, 0.295f),
            new Vector2(0.472f, 0.258f),
            new Vector2(0.532f, 0.242f),
            new Vector2(0.562f, 0.205f),
        };

        static readonly Vector2 ValiCenterAnchor = new Vector2(0.498f, 0.258f);

        Canvas canvas;
        FinalExamModalOverlay modal;
        RectTransform stageRt;
        Image stageBgImg;
        LayeredPlayerUiVisual playerVis;
        Image carriedItemImg;
        TextMeshProUGUI promptBubbleTxt;
        TextMeshProUGUI floatPopupTxt;
        Image progressFill;
        TextMeshProUGUI progressText;
        TextMeshProUGUI statusText;
        Image closedValiShadow;
        Image closedValiOverlay;

        readonly Image[] roomItemImgs = new Image[4];
        readonly Image[] roomItemGlows = new Image[4];
        readonly Image[] valiPackedImgs = new Image[4];
        readonly Image[] checklistBgs = new Image[4];
        readonly bool[] packed = new bool[4];

        Vector2 playerNorm = new Vector2(0.26f, 0.30f);
        Vector2? clickMoveTarget;
        int carriedItemIdx = -1;
        int facing = 0; // 0=down, 1=up, 2=side
        bool flipX;
        float walkAnimTimer;
        float floatTimer;
        float completeCloseTimer;
        bool completed;
        bool running;
        Action<bool> onComplete;

        public bool IsRunning => running;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            completed = false;
            carriedItemIdx = -1;
            clickMoveTarget = null;
            playerNorm = new Vector2(0.25f, 0.30f);
            facing = 0;
            flipX = false;
            walkAnimTimer = 0f;
            floatTimer = 0f;
            for (int i = 0; i < 4; i++) packed[i] = false;

            InputContextManager.SetContext(InputContext.MinigameUI);
            BuildUi();
            RefreshVisuals();
            modal.ShowIntro(
                "PHÒNG TRỌ P.204 · GẤP ĐỒ BỎ VÀO VALI VỀ QUÊ",
                "• Dùng <b>[WASD / Mũi tên]</b> hoặc <b>Click chuột</b> điều khiển nhân vật đi quanh phòng trọ.\n" +
                "• Đến gần từng món đồ (<b>Quần áo · Laptop · Sách vở · Quà Ba Mẹ</b>) bấm <b>[E / SPACE]</b> để nhặt lên tay.\n" +
                "• Mang lại chiếc <b>Vali đang mở</b> ở giữa phòng, bấm <b>[E / SPACE]</b> để gấp gọn bỏ vào Vali (đủ 4/4 món)!",
                null);
        }

        public void DismissIntroForTest() => modal?.Hide();
        public void ShowResultForTest() => OpenWinCard();

        public void SnapStateForTest(Vector2 normPos, int carryIdx, int packedCount, bool showClosedCelebration = false)
        {
            modal?.Hide();
            playerNorm = normPos;
            carriedItemIdx = carryIdx;
            for (int i = 0; i < 4; i++)
                packed[i] = i < packedCount;

            if (showClosedCelebration)
            {
                completed = true;
                completeCloseTimer = 99f;
                carriedItemIdx = -1;
                if (stageBgImg != null && FinalExamAssets.PackingV2RoomStageClosed != null)
                    stageBgImg.sprite = FinalExamAssets.PackingV2RoomStageClosed;
                if (closedValiShadow != null) closedValiShadow.enabled = true;
                if (closedValiOverlay != null) closedValiOverlay.enabled = true;
                if (promptBubbleTxt != null) promptBubbleTxt.text = "";
                if (statusText != null) statusText.text = "<b>HOÀN TẤT (4/4)!</b> Vali đã đóng khóa gọn gàng — sẵn sàng ra Bến xe về quê đoàn tụ!";
            }
            UpdatePlayerPositionVisual();
            RefreshVisuals();
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamPackingCanvas", 31800);

            stageRt = FinalExamAssets.BuildFullBleedExamFrame(
                canvas.transform,
                FinalExamAssets.PackingV2RoomStage,
                out stageBgImg,
                out var topHudRt,
                out var bottomHudRt);

            // Clickable floor layer so player can ALSO click anywhere in room to walk & interact!
            var floorBtnGo = new GameObject("FloorClickArea");
            floorBtnGo.transform.SetParent(stageRt, false);
            var floorImg = floorBtnGo.AddComponent<Image>();
            floorImg.color = new Color(0f, 0f, 0f, 0f);
            FinalExamAssets.Stretch(floorImg.rectTransform);
            var floorBtn = floorBtnGo.AddComponent<Button>();
            floorBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            floorBtn.onClick.AddListener(HandleFloorClick);

            // --- TOP HUD ---
            var header = FinalExamAssets.CreateText("Header", topHudRt,
                "PHÒNG TRỌ P.204 · GẤP ĐỒ BỎ VÀO VALI VỀ QUÊ",
                19f, new Color(1f, 0.94f, 0.74f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(header.rectTransform, 0.02f, 0.54f, 0.98f, 0.96f);

            var barBorder = FinalExamAssets.CreatePixelSlicedImage("ProgressBorder", topHudRt, FinalExamAssets.PxBarFrame, Color.white, 0.65f);
            SetAnchors(barBorder.rectTransform, 0.015f, 0.10f, 0.44f, 0.52f);

            progressFill = FinalExamAssets.CreateImage("Fill", barBorder.transform, FinalExamAssets.PxBarFill ?? FinalExamAssets.IsoUiRectWhite, new Color(0.18f, 0.84f, 0.44f, 1f));
            progressFill.preserveAspect = false;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            FinalExamAssets.Stretch(progressFill.rectTransform, 5f);

            progressText = FinalExamAssets.CreateText("ProgTxt", barBorder.transform, "Đã xếp vào Vali: 0 / 4", 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(progressText.rectTransform);

            // 4 compact 32-bit pixel checklist badges on top-right
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.46f + i * 0.132f;
                var pill = FinalExamAssets.CreatePixelSlicedImage($"Check_{i}", topHudRt, FinalExamAssets.PxPillNavy, Color.white, 0.65f);
                SetAnchors(pill.rectTransform, x0, 0.10f, x0 + 0.124f, 0.52f);
                checklistBgs[i] = pill;

                var ic = FinalExamAssets.CreateImage("Ic", pill.transform, FinalExamAssets.PackingV2Item(i), Color.white);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                SetAnchors(ic.rectTransform, 0.06f, 0.14f, 0.28f, 0.86f);

                var lbl = FinalExamAssets.CreateText("Lbl", pill.transform, ShortName(i), 12.5f, new Color(0.95f, 0.97f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchors(lbl.rectTransform, 0.30f, 0.06f, 0.94f, 0.94f);
            }

            // --- VALI PACKED SLOTS (items appear neatly folded inside the open suitcase!) ---
            for (int i = 0; i < 4; i++)
            {
                Vector2 s = ValiSlotAnchors[i];
                var pImg = FinalExamAssets.CreateImage($"ValiSlot_{i}", stageRt, FinalExamAssets.PackingV2Item(i), Color.white);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                SetAnchors(pImg.rectTransform, s.x - 0.030f, s.y - 0.046f, s.x + 0.030f, s.y + 0.046f);
                pImg.enabled = false;
                valiPackedImgs[i] = pImg;
            }

            // --- 4 COLLECTIBLE ITEMS AROUND DORM P.204 ---
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Vector2 p = ItemRoomAnchors[i];

                var glow = FinalExamAssets.CreateImage($"ItemGlow_{i}", stageRt, FinalExamAssets.IsoUiCircleWhite, new Color(1f, 0.88f, 0.36f, 0.35f));
                glow.preserveAspect = true;
                glow.raycastTarget = false;
                SetAnchors(glow.rectTransform, p.x - 0.036f, p.y - 0.056f, p.x + 0.036f, p.y + 0.022f);
                roomItemGlows[i] = glow;

                var itemImg = FinalExamAssets.CreateImage($"RoomItem_{i}", stageRt, FinalExamAssets.PackingV2Item(i), Color.white);
                itemImg.preserveAspect = true;
                SetAnchors(itemImg.rectTransform, p.x - 0.036f, p.y - 0.042f, p.x + 0.036f, p.y + 0.058f);
                var btn = itemImg.gameObject.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() =>
                {
                    if (UnityEngine.EventSystems.EventSystem.current != null)
                        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    clickMoveTarget = ClampWalkable(ItemRoomAnchors[idx]);
                });
                roomItemImgs[i] = itemImg;
            }

            // Clickable Vali hitbox so clicking the suitcase walks straight to it to drop carried item!
            var valiHitGo = new GameObject("ValiClickHitbox");
            valiHitGo.transform.SetParent(stageRt, false);
            var valiHitImg = valiHitGo.AddComponent<Image>();
            valiHitImg.color = new Color(0f, 0f, 0f, 0f);
            SetAnchors(valiHitImg.rectTransform, 0.37f, 0.10f, 0.62f, 0.39f);
            var valiBtn = valiHitGo.AddComponent<Button>();
            valiBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            valiBtn.onClick.AddListener(() =>
            {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                clickMoveTarget = new Vector2(ValiCenterAnchor.x, ValiCenterAnchor.y + 0.06f);
            });

            // --- ACTUAL WALKABLE PLAYER CHARACTER (wearing player's equipped Gacha outfit!) ---
            playerVis = LayeredPlayerUiVisual.Create(stageRt, "PackingPlayer", new Vector2(174f, 232f));
            playerVis.SetSeatedOnBench(false);
            playerVis.SetPose(0, false, 0);

            // Carried item visibly held above player's head/hands!
            carriedItemImg = FinalExamAssets.CreateImage("CarriedItem", playerVis.transform, null, Color.white);
            carriedItemImg.preserveAspect = true;
            carriedItemImg.raycastTarget = false;
            carriedItemImg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            carriedItemImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            carriedItemImg.rectTransform.sizeDelta = new Vector2(80f, 80f);
            carriedItemImg.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            carriedItemImg.enabled = false;

            // Context prompt right above player ("[E] Nhặt ..." / "[E] Bỏ vào Vali!")
            promptBubbleTxt = FinalExamAssets.CreateText("PromptBubble", stageRt, "", 15.5f, new Color(1f, 0.95f, 0.66f), TextAlignmentOptions.Center, FontStyles.Bold);
            promptBubbleTxt.outlineWidth = 0.28f;
            promptBubbleTxt.outlineColor = new Color(0.14f, 0.08f, 0.04f, 0.98f);
            promptBubbleTxt.rectTransform.sizeDelta = new Vector2(310f, 38f);

            // Floating "+1 Đã gấp gọn vào Vali!" text
            floatPopupTxt = FinalExamAssets.CreateText("FloatPopup", stageRt, "", 20f, new Color(0.62f, 1f, 0.62f), TextAlignmentOptions.Center, FontStyles.Bold);
            floatPopupTxt.outlineWidth = 0.24f;
            floatPopupTxt.outlineColor = new Color(0.05f, 0.10f, 0.08f, 0.96f);
            SetAnchors(floatPopupTxt.rectTransform, 0.32f, 0.36f, 0.68f, 0.45f);
            floatPopupTxt.gameObject.SetActive(false);

            // Closed packed Vali celebration overlay (shown on clean tiled floor when 4/4 packed!)
            closedValiShadow = FinalExamAssets.CreateImage("ClosedValiShadow", stageRt, FinalExamAssets.IsoUiCircleWhite, new Color(0.06f, 0.10f, 0.16f, 0.42f));
            closedValiShadow.preserveAspect = false;
            closedValiShadow.raycastTarget = false;
            SetAnchors(closedValiShadow.rectTransform, 0.450f, 0.150f, 0.550f, 0.210f);
            closedValiShadow.enabled = false;

            closedValiOverlay = FinalExamAssets.CreateImage("ClosedValiCelebration", stageRt, FinalExamAssets.PackingV2ValiClosed, Color.white);
            closedValiOverlay.preserveAspect = true;
            closedValiOverlay.raycastTarget = false;
            SetAnchors(closedValiOverlay.rectTransform, 0.425f, 0.155f, 0.575f, 0.505f);
            closedValiOverlay.enabled = false;

            // --- BOTTOM HUD (clean concise live status only!) ---
            statusText = FinalExamAssets.CreateText("Status", bottomHudRt,
                "Còn 4 món đồ cần gấp vào Vali",
                16.5f, new Color(0.96f, 0.94f, 0.86f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(statusText.rectTransform, 0.02f, 0.08f, 0.89f, 0.92f);

            var quitBtn = FinalExamAssets.CreateCozyButton("QuitBtn", bottomHudRt, "THOÁT", FinalExamAssets.PxBtnGold ?? FinalExamAssets.UiBtnGold, Color.white, new Color(0.18f, 0.11f, 0.03f), () => Close(false), 16f);
            SetAnchors(quitBtn.GetComponent<RectTransform>(), 0.905f, 0.14f, 0.988f, 0.86f);

            modal = FinalExamModalOverlay.Create(canvas.transform);
            UpdatePlayerPositionVisual();
        }

        void HandleFloorClick()
        {
            if (completed || stageRt == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRt, Input.mousePosition, null, out var localPt))
            {
                Rect r = stageRt.rect;
                float nx = Mathf.InverseLerp(r.xMin, r.xMax, localPt.x);
                float ny = Mathf.InverseLerp(r.yMin, r.yMax, localPt.y);
                clickMoveTarget = ClampWalkable(new Vector2(nx, ny));
            }
        }

        static Vector2 ClampWalkable(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, 0.09f, 0.78f), Mathf.Clamp(p.y, 0.10f, 0.56f));
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRt == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;
            float dt = Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(false); return; }

            if (floatTimer > 0f)
            {
                floatTimer -= dt;
                floatPopupTxt.rectTransform.anchoredPosition += new Vector2(0f, 22f * dt);
                if (floatTimer <= 0f) floatPopupTxt.gameObject.SetActive(false);
            }

            if (completed)
            {
                if (promptBubbleTxt != null && !string.IsNullOrEmpty(promptBubbleTxt.text))
                    promptBubbleTxt.text = "";
                completeCloseTimer -= dt;
                if (completeCloseTimer <= 0f) OpenWinCard();
                return;
            }

            // Gentle bobbing on uncollected room items
            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 4f;
            for (int i = 0; i < 4; i++)
            {
                if (roomItemImgs[i] != null && roomItemImgs[i].enabled)
                    roomItemImgs[i].rectTransform.anchoredPosition = new Vector2(0f, bob);
            }

            // Player movement via WASD / Arrow keys (cancels click target)
            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;

            Vector2 moveDir = Vector2.zero;
            if (input.sqrMagnitude > 0.01f)
            {
                clickMoveTarget = null;
                moveDir = input.normalized;
            }
            else if (clickMoveTarget.HasValue)
            {
                Vector2 delta = clickMoveTarget.Value - playerNorm;
                if (delta.magnitude > 0.014f)
                    moveDir = delta.normalized;
                else
                    clickMoveTarget = null;
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
                const float speedX = 0.28f;
                const float speedY = 0.42f;
                playerNorm = ClampWalkable(playerNorm + new Vector2(moveDir.x * speedX, moveDir.y * speedY) * dt);

                if (Mathf.Abs(moveDir.x) > Mathf.Abs(moveDir.y))
                {
                    facing = 2;
                    flipX = moveDir.x < 0f;
                }
                else
                {
                    facing = moveDir.y > 0f ? 1 : 0;
                    flipX = false;
                }
                walkAnimTimer += dt * 8f;
                playerVis.SetPose(facing, flipX, Mathf.FloorToInt(walkAnimTimer) % 4);
                UpdatePlayerPositionVisual();
            }
            else
            {
                playerVis.SetPose(facing, flipX, 0);
            }

            // Check proximity to items or open Vali
            int nearItem = FindNearestCollectibleItem(0.145f);
            bool nearVali = Vector2.Distance(playerNorm, ValiCenterAnchor) <= 0.165f;

            if (carriedItemIdx < 0 && nearItem >= 0)
                promptBubbleTxt.text = $"[E / SPACE] Nhặt {ItemNames[nearItem]}";
            else if (carriedItemIdx >= 0 && nearVali)
                promptBubbleTxt.text = $"[E / SPACE] Gấp {ItemNames[carriedItemIdx]} vào Vali!";
            else if (carriedItemIdx >= 0)
                promptBubbleTxt.text = $"Đang cầm {ShortName(carriedItemIdx)} → Mang lại Vali!";
            else
                promptBubbleTxt.text = "";

            // Interact with [E] or [SPACE] (or auto-pickup/drop when arriving via click!)
            bool interactPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            bool arrivedClickInteract = !clickMoveTarget.HasValue && moveDir.sqrMagnitude <= 0.001f;

            if (interactPressed || (arrivedClickInteract && Input.GetMouseButtonUp(0)))
            {
                if (carriedItemIdx < 0 && nearItem >= 0)
                {
                    PickUpItem(nearItem);
                }
                else if (carriedItemIdx >= 0 && nearVali)
                {
                    DropCarriedIntoVali();
                }
            }
        }

        int FindNearestCollectibleItem(float maxDist)
        {
            int best = -1;
            float bestD = maxDist;
            for (int i = 0; i < 4; i++)
            {
                if (packed[i] || i == carriedItemIdx) continue;
                float d = Vector2.Distance(playerNorm, ItemRoomAnchors[i]);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void PickUpItem(int idx)
        {
            carriedItemIdx = idx;
            statusText.text = $"Đang cầm: <b>{ItemNames[idx]}</b>";
            RefreshVisuals();
        }

        void DropCarriedIntoVali()
        {
            if (carriedItemIdx < 0) return;
            int idx = carriedItemIdx;
            packed[idx] = true;
            carriedItemIdx = -1;

            ShowFloatPopup($"+1 Đã gấp {ShortName(idx)} vào Vali!");
            RefreshVisuals();

            int count = CountPacked();
            if (count >= 4)
            {
                completed = true;
                completeCloseTimer = 1.25f;
                if (stageBgImg != null && FinalExamAssets.PackingV2RoomStageClosed != null)
                    stageBgImg.sprite = FinalExamAssets.PackingV2RoomStageClosed;
                if (closedValiShadow != null) closedValiShadow.enabled = true;
                closedValiOverlay.enabled = true;
                promptBubbleTxt.text = "";
                statusText.text = "<b>HOÀN TẤT (4/4)!</b> Vali đã đóng khóa gọn gàng — sẵn sàng ra Bến xe về quê đoàn tụ!";
                GameEventManager.RaiseSystemToast("Gấp đồ vào Vali hoàn tất! Bạn đã sẵn sàng ra Bến xe về quê đoàn tụ cùng gia đình!", ToastSeverity.Positive);
            }
            else
            {
                statusText.text = $"Đã xếp {count}/4 món vào Vali — còn {4 - count} món nữa!";
            }
        }

        void OpenWinCard()
        {
            completeCloseTimer = 999f;
            modal.ShowResult(
                true,
                "HOÀN TẤT · 4 / 4 MÓN ĐỒ!",
                "VALI ĐÃ SẴN SÀNG VỀ QUÊ!",
                "• Bạn đã gấp gọn đủ <b>Quần áo · Laptop & Sạc · Sách vở · Quà Ba Mẹ</b> vào Vali.\n" +
                "• Chúc mừng bạn đã hoàn thành xuất sắc <b>Học kỳ Đầu Tiên</b> tại KHTN Cơ sở 2!\n" +
                "• Hành lý đã sẵn sàng — hãy ra <b>Bến xe</b> về quê đoàn tụ cùng gia đình!",
                () => Close(true));
        }

        void ShowFloatPopup(string msg)
        {
            if (floatPopupTxt == null) return;
            floatPopupTxt.text = msg;
            floatPopupTxt.rectTransform.anchoredPosition = Vector2.zero;
            floatPopupTxt.gameObject.SetActive(true);
            floatTimer = 1.3f;
        }

        void UpdatePlayerPositionVisual()
        {
            if (playerVis == null) return;
            playerVis.Rect.anchorMin = playerNorm;
            playerVis.Rect.anchorMax = playerNorm;
            playerVis.Rect.anchoredPosition = Vector2.zero;

            if (promptBubbleTxt != null)
            {
                promptBubbleTxt.rectTransform.anchorMin = playerNorm;
                promptBubbleTxt.rectTransform.anchorMax = playerNorm;
                promptBubbleTxt.rectTransform.anchoredPosition = new Vector2(0f, carriedItemIdx >= 0 ? 168f : 124f);
            }
        }

        void RefreshVisuals()
        {
            int count = CountPacked();
            if (progressFill != null) progressFill.fillAmount = count / 4f;
            if (progressText != null) progressText.text = $"Đã xếp vào Vali: {count} / 4";

            for (int i = 0; i < 4; i++)
            {
                bool onFloor = !packed[i] && i != carriedItemIdx;
                if (roomItemImgs[i] != null) roomItemImgs[i].enabled = onFloor;
                if (roomItemGlows[i] != null) roomItemGlows[i].enabled = onFloor;
                if (valiPackedImgs[i] != null) valiPackedImgs[i].enabled = packed[i] && !completed;
                if (checklistBgs[i] != null)
                {
                    checklistBgs[i].sprite = packed[i]
                        ? FinalExamAssets.PxPillGreen
                        : (i == carriedItemIdx ? FinalExamAssets.PxPillGold : FinalExamAssets.PxPillNavy);
                    checklistBgs[i].color = Color.white;
                }
            }

            if (carriedItemImg != null)
            {
                carriedItemImg.enabled = carriedItemIdx >= 0;
                if (carriedItemIdx >= 0)
                    carriedItemImg.sprite = FinalExamAssets.PackingV2Item(carriedItemIdx);
            }
        }

        int CountPacked()
        {
            int c = 0;
            for (int i = 0; i < 4; i++) if (packed[i]) c++;
            return c;
        }

        static string ShortName(int i) => i switch
        {
            0 => "Quần áo",
            1 => "Laptop",
            2 => "Sách vở",
            _ => "Quà Ba Mẹ"
        };

        void Close(bool won)
        {
            running = false;
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            InputContextManager.ResetToExploration();
            onComplete?.Invoke(won);
        }

        static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
