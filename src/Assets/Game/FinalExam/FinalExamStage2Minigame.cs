using System;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Chặng 2 — Truyền Phao Cứu Bạn (Phòng học Tòa B góc rộng 3/4 theo Ảnh 2 mới):
    /// - Cả người chơi (áo đỏ) và bạn nhận phao (áo xám đậm) đều ngồi đúng hướng trên bộ bàn gỗ đôi & ghế băng đồng nhất với cả lớp!
    /// - Khi giữ [SPACE] / [E]: nhân vật vươn tay phải truyền phao sang tay trái bạn kề bên, tờ phao bay theo đường cong + đồng hồ tròn "ĐANG TRUYỀN: XX%" + cận cảnh "TRUYỀN PHAO NGẦM".
    /// - Khi thả phím / Giám thị quay xuống tuần tra: cả hai thu tay về bàn giả vờ làm bài. Có nút [C] "HO CHIẾN THUẬT".
    /// </summary>
    public sealed class FinalExamStage2Minigame : MonoBehaviour
    {
        enum ProctorPhase { WritingSafe, TurningWarn, PatrollingDanger }

        const int TargetPasses = 6;

        // Exact hand-to-hand anchors on the 1016x450 Stage 2 viewport
        static readonly Vector2 HandFrom = new Vector2(0.405f, 0.214f);
        static readonly Vector2 HandTo = new Vector2(0.472f, 0.278f);
        static readonly Vector2 ProctorBoardAnchor = new Vector2(0.352f, 0.655f);

        Canvas canvas;
        FinalExamModalOverlay modal;
        RectTransform stageRt;
        Image stageBgImg;

        Image proctorImg;
        RectTransform statusPillRt;
        TextMeshProUGUI proctorStatusTxt;
        Image playerArrowImg;
        Image flyingPaperImg;
        Image plusOneImg;
        Image warningPopImg;
        Image coughBubbleImg;
        Image passInsetImg;
        Image stampImg;

        RectTransform passMeterBox;
        Image passDialFill;
        TextMeshProUGUI passPercentTxt;

        Image barFill;
        TextMeshProUGUI progressText;
        TextMeshProUGUI timerText;
        TextMeshProUGUI stateText;
        Button coughBtn;
        TextMeshProUGUI coughBtnTxt;

        int passesDone;
        float currentPassPct;
        float passSpeedMult = 1f;
        float plusOneTimer;

        ProctorPhase phase = ProctorPhase.WritingSafe;
        float phaseTimer;
        int consecutiveQuickChecks;
        float patrolT;
        float distractedTimer;
        int coughLeft = 2;

        float timeLeft = 105f;
        bool running;
        bool caught;
        bool previewForcePass;
        bool testHoldInput;
        float caughtCloseTimer;
        Action<bool> onComplete;

        public void Launch(bool useDocBuff, int friendlyPoints, Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            caught = false;
            previewForcePass = false;
            timeLeft = 105f;
            passesDone = 0;
            currentPassPct = 0f;
            plusOneTimer = 0f;
            distractedTimer = 0f;
            coughLeft = friendlyPoints >= 20 ? 3 : 2;
            passSpeedMult = useDocBuff ? 1.32f : 1.0f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            BuildUi();
            SwitchPhase(ProctorPhase.WritingSafe);
            UpdatePassingVisuals(false, 0f);
            string buffNote = useDocBuff ? "\n• <b>Đã kích hoạt Tài liệu Tiệm Photo (+32% tốc độ truyền phao)!</b>" : "";
            modal.ShowIntro(
                "CHẶNG 2 · TRUYỀN PHAO CỨU BẠN (TÒA B)",
                "• Khi thầy Giám thị quay lưng viết bảng: <b>GIỮ [SPACE]</b> hoặc <b>[E]</b> để truyền phao cho bạn bên cạnh.\n" +
                "• Khi thầy cảnh báo / đi tuần tra: <b>THẢ PHÍM NGAY</b> để cả hai thu tay giả vờ viết bài!\n" +
                $"• Bấm <b>[C] HO CHIẾN THUẬT</b> ({coughLeft} lượt) để bạn cùng lớp đánh lạc hướng thầy trong 2.5 giây.\n" +
                "• Truyền đủ <b>6 / 6 tờ phao</b> trước khi hết giờ để qua Môn 2!" + buffNote,
                null);
        }

        public bool IsRunning => running;
        public bool IsProctorSafe => phase == ProctorPhase.WritingSafe;
        public bool IsProctorWarning => phase == ProctorPhase.TurningWarn;
        public bool IsProctorPatrol => phase == ProctorPhase.PatrollingDanger;
        public int PassesDone => passesDone;
        public void SetTestHoldPass(bool hold) => testHoldInput = hold;
        public void SetPassSpeedMultForTest(float mult) => passSpeedMult = mult;
        public void TriggerCoughForTest() => TriggerCough();
        public void ForceProctorPhaseForTest(int p, float holdSeconds = -1f)
        {
            SwitchPhase((ProctorPhase)Mathf.Clamp(p, 0, 2));
            if (holdSeconds > 0f) phaseTimer = holdSeconds;
        }

        public void SelectSeatForTest(int deskIndex) { }

        public void DismissIntroForTest() => modal?.Hide();

        public void SnapPreviewForTest(int deskIndex, int doneCount, float passPct, bool passingActive)
        {
            modal?.Hide();
            passesDone = Mathf.Clamp(doneCount, 0, TargetPasses - 1);
            currentPassPct = Mathf.Clamp(passPct, 0f, 99f);
            previewForcePass = passingActive;
            SwitchPhase(ProctorPhase.WritingSafe);
            phaseTimer = 99f;
            RefreshTopBar();
            UpdatePassingVisuals(passingActive, currentPassPct / 100f);
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStage2Canvas", 1450);

            stageRt = FinalExamAssets.BuildFullBleedExamFrame(
                canvas.transform,
                FinalExamAssets.S2V4StageIdle,
                out stageBgImg,
                out var topHudRt,
                out var bottomHudRt);

            // --- TOP HUD (matching new Image 2) ---
            var header = FinalExamAssets.CreateText("Header", topHudRt,
                "CHẶNG 2 · TRUYỀN PHAO CỨU BẠN (TÒA B)",
                19f, new Color(1f, 0.94f, 0.68f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(header.rectTransform, 0.02f, 0.54f, 0.98f, 0.96f);

            var barBorder = FinalExamAssets.CreatePixelSlicedImage("ProgressBorder", topHudRt, FinalExamAssets.PxBarFrame, Color.white, 0.65f);
            SetAnchors(barBorder.rectTransform, 0.015f, 0.10f, 0.665f, 0.52f);

            barFill = FinalExamAssets.CreateImage("Fill", barBorder.transform, FinalExamAssets.PxBarFill ?? FinalExamAssets.IsoUiRectWhite, new Color(0.18f, 0.70f, 0.98f, 1f));
            barFill.preserveAspect = false;
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            FinalExamAssets.Stretch(barFill.rectTransform, 5f);

            progressText = FinalExamAssets.CreateText("ProgTxt", barBorder.transform, "Số phao đã truyền: 0 / 6", 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(progressText.rectTransform);

            timerText = FinalExamAssets.CreateText("TimerTxt", topHudRt, "Thời gian: 01:45", 19f, new Color(1f, 0.87f, 0.45f), TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(timerText.rectTransform, 0.72f, 0.12f, 0.985f, 0.54f);

            // --- LIVE STAGE ACTORS (exact 3/4 alignment on 1016x450 stage, ALL 16 wooden desks & long benches intact!) ---
            // 1. Proctor on wooden stage in front of chalkboard
            proctorImg = FinalExamAssets.CreateImage("Proctor", stageRt, FinalExamAssets.IsoS1Proctor(0), Color.white);
            proctorImg.preserveAspect = true;
            proctorImg.raycastTarget = false;
            SetAnchors(proctorImg.rectTransform, ProctorBoardAnchor.x - 0.032f, ProctorBoardAnchor.y - 0.112f, ProctorBoardAnchor.x + 0.032f, ProctorBoardAnchor.y + 0.112f);

            // Status text right over chalkboard next to Proctor (matching new Image 2!)
            var pillImg = FinalExamAssets.CreateImage("ProctorStatusBg", stageRt, null, new Color(0.06f, 0.12f, 0.14f, 0.56f));
            pillImg.raycastTarget = false;
            statusPillRt = pillImg.rectTransform;
            SetAnchors(statusPillRt, 0.376f, 0.692f, 0.516f, 0.778f);
            proctorStatusTxt = FinalExamAssets.CreateText("ProctorStatus", statusPillRt,
                "Giám thị đang viết bảng\n(An toàn)", 13f, new Color(0.94f, 1f, 0.94f), TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(proctorStatusTxt.rectTransform, 3f);

            // 2. Golden bobbing pointer arrow above red-shirt player (matching new Image 2!)
            playerArrowImg = FinalExamAssets.CreateImage("PlayerArrow", stageRt, FinalExamAssets.PlayerPointerArrow, Color.white);
            playerArrowImg.preserveAspect = true;
            playerArrowImg.raycastTarget = false;
            SetAnchors(playerArrowImg.rectTransform, 0.330f, 0.320f, 0.364f, 0.402f);

            // 3. Flying cheat sheet + wind lines arcing hand-to-hand between player & receiving friend
            flyingPaperImg = FinalExamAssets.CreateImage("FlyingCheatSheet", stageRt, FinalExamAssets.IsoS2Item(2), Color.white);
            flyingPaperImg.preserveAspect = true;
            flyingPaperImg.raycastTarget = false;
            flyingPaperImg.enabled = false;

            // 4. Live circular pie-dial "ĐANG TRUYỀN: XX%" right above receiving friend's desk (matching new Image 2!)
            var meterGo = new GameObject("PassMeterBox");
            meterGo.transform.SetParent(stageRt, false);
            passMeterBox = meterGo.AddComponent<RectTransform>();
            SetAnchors(passMeterBox, 0.510f, 0.358f, 0.642f, 0.448f);

            var dialBg = FinalExamAssets.CreateImage("DialBg", passMeterBox, FinalExamAssets.IsoUiDialBg, Color.white);
            dialBg.preserveAspect = true;
            dialBg.raycastTarget = false;
            SetAnchors(dialBg.rectTransform, 0.01f, 0.12f, 0.28f, 0.88f);
            passDialFill = FinalExamAssets.CreateImage("DialFill", dialBg.transform, FinalExamAssets.IsoUiCircleWhite, new Color(0.95f, 0.82f, 0.30f, 1f));
            passDialFill.preserveAspect = true;
            passDialFill.type = Image.Type.Filled;
            passDialFill.fillMethod = Image.FillMethod.Radial360;
            passDialFill.fillOrigin = (int)Image.Origin360.Top;
            passDialFill.fillClockwise = true;
            FinalExamAssets.Stretch(passDialFill.rectTransform, 4f);

            passPercentTxt = FinalExamAssets.CreateText("PassPctTxt", passMeterBox,
                "ĐANG TRUYỀN:\n<size=17><b>0%</b></size>", 11.5f, new Color(0.14f, 0.18f, 0.24f), TextAlignmentOptions.Left, FontStyles.Bold);
            passPercentTxt.outlineWidth = 0.18f;
            passPercentTxt.outlineColor = new Color(0.98f, 0.95f, 0.88f, 0.95f);
            SetAnchors(passPercentTxt.rectTransform, 0.31f, 0.02f, 0.99f, 0.98f);
            passMeterBox.gameObject.SetActive(false);

            // 5. "+1 Phao" celebration popup above receiving friend
            plusOneImg = FinalExamAssets.CreateImage("PlusOnePhao", stageRt, FinalExamAssets.IsoS2Item(3), Color.white);
            plusOneImg.preserveAspect = true;
            plusOneImg.raycastTarget = false;
            SetAnchors(plusOneImg.rectTransform, 0.485f, 0.360f, 0.595f, 0.465f);
            plusOneImg.enabled = false;

            // 6. "! Warning" panic popup above player on caught
            warningPopImg = FinalExamAssets.CreateImage("WarningPop", stageRt, FinalExamAssets.IsoS2Item(4), Color.white);
            warningPopImg.preserveAspect = true;
            warningPopImg.raycastTarget = false;
            SetAnchors(warningPopImg.rectTransform, 0.295f, 0.360f, 0.405f, 0.465f);
            warningPopImg.enabled = false;

            // 7. Cough bubble on distraction
            coughBubbleImg = FinalExamAssets.CreateImage("CoughBubble", stageRt, FinalExamAssets.PropCoughBubble, Color.white);
            coughBubbleImg.preserveAspect = true;
            coughBubbleImg.raycastTarget = false;
            SetAnchors(coughBubbleImg.rectTransform, 0.68f, 0.66f, 0.82f, 0.84f);
            coughBubbleImg.enabled = false;

            // 8. Bottom-right "TRUYỀN PHAO NGẦM" inset (matching new Image 2!)
            passInsetImg = FinalExamAssets.CreateImage("PassUnderDeskInset", stageRt, FinalExamAssets.S2V4PassInset, Color.white);
            passInsetImg.preserveAspect = false;
            passInsetImg.raycastTarget = false;
            SetAnchors(passInsetImg.rectTransform, 0.824f, 0.002f, 0.996f, 0.312f);

            // 9. Red suspended stamp on caught
            stampImg = FinalExamAssets.CreateImage("SuspendedStamp", canvas.transform, FinalExamAssets.PropStampSuspended, Color.white);
            stampImg.preserveAspect = true;
            stampImg.raycastTarget = false;
            SetAnchors(stampImg.rectTransform, 0.34f, 0.30f, 0.66f, 0.68f);
            stampImg.enabled = false;

            // --- BOTTOM HUD ---
            coughBtn = FinalExamAssets.CreateCozyButton("CoughBtn", bottomHudRt,
                $"HO CHIẾN THUẬT ({coughLeft}) [C]", FinalExamAssets.PxBtnBlue ?? FinalExamAssets.UiBtnBlue, Color.white, Color.white, TriggerCough, 14.5f);
            SetAnchors(coughBtn.GetComponent<RectTransform>(), 0.012f, 0.14f, 0.215f, 0.86f);
            coughBtnTxt = coughBtn.GetComponentInChildren<TextMeshProUGUI>();

            stateText = FinalExamAssets.CreateText("StateTxt", bottomHudRt,
                "Giám thị đang viết bảng",
                17f, new Color(0.92f, 0.96f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(stateText.rectTransform, 0.225f, 0.08f, 0.895f, 0.92f);

            var quitBtn = FinalExamAssets.CreateCozyButton("QuitBtn", bottomHudRt, "THOÁT", FinalExamAssets.PxBtnGold ?? FinalExamAssets.UiBtnGold, Color.white, new Color(0.18f, 0.11f, 0.03f), () => Close(false), 16f);
            SetAnchors(quitBtn.GetComponent<RectTransform>(), 0.905f, 0.14f, 0.988f, 0.86f);

            modal = FinalExamModalOverlay.Create(canvas.transform);
            RefreshTopBar();
        }

        void SwitchPhase(ProctorPhase next)
        {
            ProctorPhase prev = phase;
            phase = next;
            float tension = Mathf.Clamp01((float)passesDone / TargetPasses);
            switch (next)
            {
                case ProctorPhase.WritingSafe:
                {
                    bool quickDoubleCheck = prev == ProctorPhase.PatrollingDanger && consecutiveQuickChecks < 2 && UnityEngine.Random.value < (0.38f + tension * 0.22f);
                    if (quickDoubleCheck)
                    {
                        consecutiveQuickChecks++;
                        phaseTimer = UnityEngine.Random.Range(0.45f, 0.95f);
                    }
                    else
                    {
                        consecutiveQuickChecks = 0;
                        phaseTimer = UnityEngine.Random.Range(Mathf.Lerp(1.00f, 0.65f, tension), Mathf.Lerp(2.65f, 1.80f, tension));
                    }
                    SetAnchors(proctorImg.rectTransform, ProctorBoardAnchor.x - 0.032f, ProctorBoardAnchor.y - 0.112f, ProctorBoardAnchor.x + 0.032f, ProctorBoardAnchor.y + 0.112f);
                    SetAnchors(statusPillRt, 0.376f, 0.692f, 0.516f, 0.778f);
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(0);
                    proctorStatusTxt.text = "Giám thị đang viết bảng\n(An toàn)";
                    proctorStatusTxt.color = new Color(0.92f, 1f, 0.90f);
                    stateText.text = "Giám thị đang viết bảng";
                    stateText.color = new Color(0.86f, 0.96f, 0.88f);
                    break;
                }
                case ProctorPhase.TurningWarn:
                    phaseTimer = UnityEngine.Random.Range(Mathf.Lerp(0.44f, 0.34f, tension), Mathf.Lerp(0.66f, 0.50f, tension));
                    SetAnchors(proctorImg.rectTransform, ProctorBoardAnchor.x - 0.032f, ProctorBoardAnchor.y - 0.112f, ProctorBoardAnchor.x + 0.032f, ProctorBoardAnchor.y + 0.112f);
                    SetAnchors(statusPillRt, 0.376f, 0.692f, 0.516f, 0.778f);
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(1);
                    proctorStatusTxt.text = "Cẩn thận!\nSắp quay lại!";
                    proctorStatusTxt.color = new Color(1f, 0.86f, 0.35f);
                    stateText.text = "CẢNH BÁO! Thầy đang quay đầu lại!";
                    stateText.color = new Color(1f, 0.86f, 0.35f);
                    break;
                case ProctorPhase.PatrollingDanger:
                    phaseTimer = UnityEngine.Random.Range(1.05f, 2.55f);
                    patrolT = 0f;
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(3);
                    proctorStatusTxt.text = "NGUY HIỂM!\nĐang đi tuần!";
                    proctorStatusTxt.color = new Color(1f, 0.42f, 0.42f);
                    stateText.text = "NGUY HIỂM! Thầy đang đi tuần tra!";
                    stateText.color = new Color(1f, 0.48f, 0.48f);
                    break;
            }
        }

        void TriggerCough()
        {
            if (caught || coughLeft <= 0 || distractedTimer > 0f) return;
            coughLeft--;
            distractedTimer = 2.8f;
            coughBubbleImg.enabled = true;
            coughBtnTxt.text = $"HO CHIẾN THUẬT ({coughLeft}) [C]";
            coughBtn.interactable = coughLeft > 0;
            SwitchPhase(ProctorPhase.WritingSafe);
            phaseTimer = 2.9f;
            proctorStatusTxt.text = "Bị đánh lạc hướng!\n(An toàn 2.8s)";
            stateText.text = "Khụ! Khụ! Bạn cùng lớp giả vờ ho — <b>GIỮ [SPACE]</b> truyền phao ngay!";
        }

        void RefreshTopBar()
        {
            float frac = (passesDone + currentPassPct / 100f) / TargetPasses;
            barFill.fillAmount = Mathf.Clamp01(frac);
            string pips = "";
            for (int i = 0; i < TargetPasses; i++) pips += i < passesDone ? "■" : "□";
            progressText.text = $"Số phao đã truyền: {passesDone} / {TargetPasses}   [{pips}]";
        }

        void UpdatePassingVisuals(bool holding, float normT)
        {
            // Swap seamlessly between arms-outstretched (active) and arms-tucked (idle) on the EXACT wooden benches!
            if (stageBgImg != null)
            {
                stageBgImg.sprite = holding
                    ? (FinalExamAssets.S2V4StageActive ?? FinalExamAssets.S2V4StageIdle)
                    : (FinalExamAssets.S2V4StageIdle ?? FinalExamAssets.S2V4StageActive);
            }

            if (holding)
            {
                flyingPaperImg.enabled = true;
                float arcT = Mathf.Clamp01(normT);
                Vector2 fp = Vector2.Lerp(HandFrom, HandTo, arcT);
                fp.y += Mathf.Sin(arcT * Mathf.PI) * 0.042f;
                SetAnchors(flyingPaperImg.rectTransform, fp.x - 0.028f, fp.y - 0.028f, fp.x + 0.028f, fp.y + 0.028f);

                passMeterBox.gameObject.SetActive(true);
                passDialFill.fillAmount = Mathf.Clamp01(normT);
                passPercentTxt.text = $"ĐANG TRUYỀN:\n<size=17><b>{Mathf.FloorToInt(normT * 100f)}%</b></size>";
                passInsetImg.color = Color.white;
            }
            else
            {
                flyingPaperImg.enabled = false;
                passMeterBox.gameObject.SetActive(currentPassPct > 1f);
                if (currentPassPct > 1f)
                {
                    passDialFill.fillAmount = currentPassPct / 100f;
                    passPercentTxt.text = $"TẠM DỪNG:\n<size=17><b>{Mathf.FloorToInt(currentPassPct)}%</b></size>";
                }
                passInsetImg.color = new Color(0.80f, 0.85f, 0.92f, 0.78f);
            }
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRt == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;
            float dt = Time.unscaledDeltaTime;

            if (caught)
            {
                caughtCloseTimer -= dt;
                if (caughtCloseTimer <= 0f)
                {
                    caughtCloseTimer = 999f;
                    modal.ShowResult(false, "BỊ PHÁT HIỆN / HẾT GIỜ", "CHƯA VƯỢT QUA CHẶNG 2!",
                        $"• {stateText.text}\n• Đã truyền: <b>{passesDone} / {TargetPasses}</b> tờ phao (-15 Tinh thần).\n• Hãy về Phòng trọ P.204 ngủ qua ngày mới để thi lại Chặng 2!",
                        () => Close(false));
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(false); return; }
            if (Input.GetKeyDown(KeyCode.C)) TriggerCough();

            if (playerArrowImg != null)
                playerArrowImg.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 5f) * 5f);

            if (plusOneTimer > 0f)
            {
                plusOneTimer -= dt;
                plusOneImg.enabled = plusOneTimer > 0f;
                plusOneImg.rectTransform.anchoredPosition = new Vector2(0f, (1.1f - plusOneTimer) * 20f);
            }

            if (distractedTimer > 0f)
            {
                distractedTimer -= dt;
                if (distractedTimer <= 0f) coughBubbleImg.enabled = false;
            }

            timeLeft = Mathf.Max(0f, timeLeft - dt);
            timerText.text = $"Thời gian: {Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";
            if (timeLeft <= 0f)
            {
                TriggerFail("Hết giờ làm bài! Chưa kịp truyền đủ 6 tờ phao cứu bạn.");
                return;
            }

            phaseTimer -= dt;
            if (phase == ProctorPhase.PatrollingDanger)
            {
                patrolT += dt * 0.95f;
                float s = Mathf.PingPong(patrolT, 1f);
                Vector2 cur = Vector2.Lerp(new Vector2(0.352f, 0.635f), new Vector2(0.460f, 0.575f), s);
                SetAnchors(proctorImg.rectTransform, cur.x - 0.032f, cur.y - 0.112f, cur.x + 0.032f, cur.y + 0.112f);
                SetAnchors(statusPillRt, cur.x + 0.028f, cur.y + 0.025f, cur.x + 0.168f, cur.y + 0.112f);
                proctorImg.sprite = (Mathf.FloorToInt(Time.unscaledTime * 3.5f) % 2 == 0)
                    ? FinalExamAssets.IsoS1Proctor(2)
                    : FinalExamAssets.IsoS1Proctor(3);
            }
            else if (phase == ProctorPhase.WritingSafe)
            {
                proctorImg.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 4.5f) * 2.5f, 0f);
            }

            if (phaseTimer <= 0f)
            {
                if (phase == ProctorPhase.WritingSafe) SwitchPhase(ProctorPhase.TurningWarn);
                else if (phase == ProctorPhase.TurningWarn)
                {
                    bool fakeOut = UnityEngine.Random.value < 0.24f;
                    SwitchPhase(fakeOut ? ProctorPhase.WritingSafe : ProctorPhase.PatrollingDanger);
                }
                else SwitchPhase(ProctorPhase.WritingSafe);
            }

            bool holding = previewForcePass || testHoldInput || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);

            if (holding && !previewForcePass)
            {
                if (phase == ProctorPhase.PatrollingDanger && distractedTimer <= 0f)
                {
                    TriggerFail("BẮT QUẢ TANG! Thầy Giám thị phát hiện bạn đang truyền phao cho bạn!");
                    return;
                }

                float heistMult = (GameSession.Instance?.CurrentSlot?.examHeistSpeedBuff == true) ? 1.20f : 1.0f;
                currentPassPct += 38f * passSpeedMult * heistMult * dt;
                if (currentPassPct >= 100f)
                {
                    currentPassPct = 0f;
                    passesDone++;
                    plusOneTimer = 1.1f;
                    plusOneImg.enabled = true;
                    RefreshTopBar();

                    if (passesDone >= TargetPasses)
                    {
                        GameEventManager.RaiseSystemToast("XUẤT SẮC! Bạn đã truyền đủ 6 tờ phao cứu bạn — Qua Chặng 2!", ToastSeverity.Positive);
                        modal.ShowResult(
                            true,
                            "HOÀN THÀNH CHẶNG 2 / 3!",
                            "QUA MÔN 2 — TRUYỀN PHAO THÀNH CÔNG!",
                            $"• Đã chuyền gọn <b>{TargetPasses} / {TargetPasses} tờ phao</b> cứu bạn an toàn!\n" +
                            "• Tiến độ Tuần thi cuối kỳ: <b>2 / 3 môn</b>.\n" +
                            "• Bước cuối: Ngủ qua ngày mới, ra <b>Nhà Thể Dục KHTN</b> (dấu <b>[!]</b> vàng) đạt <b>điểm tối đa 1 môn bất kỳ</b> (Penalty / Bóng rổ / Aerobic)!",
                            () => Close(true));
                        return;
                    }
                    else
                    {
                        stateText.text = $"Đã truyền thành công {passesDone}/{TargetPasses} tờ phao! Tiếp tục canh Thầy!";
                    }
                }
            }

            UpdatePassingVisuals(holding, currentPassPct / 100f);
            RefreshTopBar();
        }

        void TriggerFail(string reason)
        {
            caught = true;
            caughtCloseTimer = 2.0f;
            proctorImg.sprite = FinalExamAssets.IsoS1Proctor(3);
            proctorStatusTxt.text = "BẮT QUẢ TANG!";
            proctorStatusTxt.color = new Color(1f, 0.30f, 0.30f);
            warningPopImg.enabled = true;
            stampImg.enabled = true;
            stateText.text = reason;
            stateText.color = new Color(1f, 0.35f, 0.35f);
            GameEventManager.RaiseSystemToast(reason, ToastSeverity.Critical);
        }

        void Close(bool won)
        {
            running = false;
            previewForcePass = false;
            testHoldInput = false;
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
