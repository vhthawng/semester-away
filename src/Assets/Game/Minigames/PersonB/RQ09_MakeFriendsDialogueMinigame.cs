using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-09: Kết Bạn Mới — Cờ Ca-rô trên Ghế Đá dưới Gốc Điều (Vườn Điều KHTN).
    /// Góc nhìn ngồi đối diện nhau: bạn mới ngồi đặt tay lên mép bàn đá granite lát tile liền mạch,
    /// bàn cờ 11x11 kẻ phấn trắng ở giữa, quân X phấn đỏ & O phấn xanh, AI chặn/tấn công thông minh
    /// kèm bong bóng thoại phản ứng theo thế cờ.
    /// </summary>
    public sealed class RQ09_MakeFriendsDialogueMinigame : MinigameBase
    {
        struct FriendSpec
        {
            public string name;
            public string major;
            public string resourcePath;
            public string greeting;
        }

        static readonly FriendSpec[] Friends =
        {
            new FriendSpec { name = "Minh",  major = "CNTT",       resourcePath = "Minigames/Friends/caro-npc-0", greeting = "Làm ván cờ ca-rô làm quen nha!" },
            new FriendSpec { name = "Thảo",  major = "Hóa học",    resourcePath = "Minigames/Friends/caro-npc-1", greeting = "Ngồi gốc điều mát ghê, đánh thử ván nha!" },
            new FriendSpec { name = "Khánh", major = "Toán – Tin", resourcePath = "Minigames/Friends/caro-npc-2", greeting = "Mình cầm sẵn phấn xanh rồi nè, bạn đi trước!" },
            new FriendSpec { name = "Linh",  major = "Sinh học",   resourcePath = "Minigames/Friends/caro-npc-3", greeting = "Đợi vào tiết buồn quá, làm ván ca-rô nhé!" },
        };

        static readonly string[] NormalChatter =
        {
            "Ngồi dưới gốc điều mát ghê ha!",
            "Bạn học khoa nào ở KHTN vậy?",
            "Chiều xong tiết đi căn-tin không?",
            "Nước này thú vị đó nha!",
            "Hồi cấp 3 mình cũng hay vẽ bàn cờ trên bàn gỗ!",
            "Đánh cẩn thận nha, mình không nhường đâu!"
        };

        static readonly string[] BlockUrgentChatter =
        {
            "Á khoan đã, chặn gấp!!",
            "Ê nước đó hiểm quá nha!",
            "Suýt nữa thì dính bẫy rồi!",
            "Chặn kịp rồi haha!"
        };

        static readonly string[] AttackChatter =
        {
            "Coi chừng hàng này nè!",
            "Thử xem bạn chặn được không!",
            "Tới lượt mình phản công nha!"
        };

        enum Phase { Intro, PlayerTurn, AiThinking, WinHighlight, Result }
        Phase phase = Phase.Intro;

        const int GridSize = 11;
        const int WinCount = 5;

        MinigameStageShell shell;

        RectTransform stageRoot;
        Image npcBustImg;
        RectTransform npcBustRt;
        Vector2 npcBaseAnchor = new Vector2(0.50f, 0.625f);

        GameObject bubbleRoot;
        TextMeshProUGUI bubbleText;

        Image turnDotImg;
        TextMeshProUGUI turnLabelText;

        Sprite markXSp;
        Sprite markOSp;

        readonly int[,] board = new int[GridSize, GridSize]; // 0=empty, 1=Player(X), 2=NPC(O)
        readonly Image[,] cellMarkImgs = new Image[GridSize, GridSize];
        readonly Image[,] cellBgImgs = new Image[GridSize, GridSize];
        readonly RectTransform[,] cellMarkRts = new RectTransform[GridSize, GridSize];
        readonly float[,] cellPopTimers = new float[GridSize, GridSize];

        readonly List<Vector2Int> winningCells = new List<Vector2Int>(5);

        System.Random rng;
        int activeFriendIdx;
        int lastFriendIdx = -1;
        Vector2Int lastMove = new Vector2Int(-1, -1);
        Vector2Int hoverCell = new Vector2Int(-1, -1);
        int moveCount;
        int matchOutcome; // 1=PlayerWin, 2=NpcWin, 3=Draw
        float aiThinkTimer;
        float winHighlightTimer;

        public bool HasVisiblePeople =>
            npcBustImg != null && shell != null && shell.StageViewport != null;

        public void BuildStage(
            Transform canvasTransform,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp,
            CharacterAppearanceCatalog cat)
        {
            markXSp = Resources.Load<Sprite>("Minigames/Friends/caro-mark-x");
            markOSp = Resources.Load<Sprite>("Minigames/Friends/caro-mark-o");

            shell = MinigameStageShell.Create(
                canvasTransform, "RQ09_MakeFriendsStage",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp,
                new Vector2(1120f, 700f));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            var rootGo = new GameObject("CaroVuonDieuStage", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            stageRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            // 1. LAYER 1: Vườn Điều Eye-Level Courtyard Background (Cashew trees + dappled bricks + HCMUS halls)
            var bgSp = Resources.Load<Sprite>("Minigames/Friends/caro-vuon-dieu-bg");
            var bgImg = UiFactory.CreatePanel("VuonDieuBackdrop", stageRoot, Color.white, bgSp, false);
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            UiFactory.StretchFill(bgImg.rectTransform);

            // 2. LAYER 2: Soft Ground Shadow cast by the heavy foreground Stone Table onto the courtyard bricks
            var tableDropSh = UiFactory.CreatePanel("StoneTableDropShadow", stageRoot, new Color(0.10f, 0.08f, 0.05f, 0.38f), null, false);
            tableDropSh.rectTransform.anchorMin = new Vector2(0.015f, 0.640f);
            tableDropSh.rectTransform.anchorMax = new Vector2(0.985f, 0.678f);
            tableDropSh.rectTransform.offsetMin = Vector2.zero;
            tableDropSh.rectTransform.offsetMax = Vector2.zero;
            tableDropSh.raycastTarget = false;

            // 3. LAYER 3: Seamless Tile-Built Granite Terrazzo Stone Table + 3D Beveled Stone Rim
            var tableOuterBorder = UiFactory.CreatePanel("StoneSlabOuterRim", stageRoot, new Color(0.37f, 0.29f, 0.19f, 1f), null, false);
            tableOuterBorder.rectTransform.anchorMin = new Vector2(0.020f, 0.000f);
            tableOuterBorder.rectTransform.anchorMax = new Vector2(0.980f, 0.660f);
            tableOuterBorder.rectTransform.offsetMin = Vector2.zero;
            tableOuterBorder.rectTransform.offsetMax = Vector2.zero;
            tableOuterBorder.raycastTarget = false;

            // Tiled seamless granite terrazzo surface built as a clean 8x3 Image tile grid (never stretches even if texture wrapMode is Clamp!)
            var stoneTileSp = Resources.Load<Sprite>("Minigames/Friends/caro-stone-tile");
            if (stoneTileSp != null && stoneTileSp.texture != null)
                stoneTileSp.texture.wrapMode = TextureWrapMode.Repeat;

            var slabGo = new GameObject("StoneSlabTiled", typeof(RectTransform), typeof(RectMask2D));
            slabGo.transform.SetParent(tableOuterBorder.transform, false);
            var slabRt = slabGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(slabRt, 6f, 0f, 6f, 6f);

            const int tileCols = 8;
            const int tileRows = 3;
            for (int r = 0; r < tileRows; r++)
            {
                for (int c = 0; c < tileCols; c++)
                {
                    var tGo = new GameObject($"StoneTile_{r}_{c}", typeof(RectTransform), typeof(Image));
                    tGo.transform.SetParent(slabRt, false);
                    var tRt = tGo.GetComponent<RectTransform>();
                    tRt.anchorMin = new Vector2(c / (float)tileCols, r / (float)tileRows);
                    tRt.anchorMax = new Vector2((c + 1) / (float)tileCols, (r + 1) / (float)tileRows);
                    tRt.offsetMin = Vector2.zero;
                    tRt.offsetMax = Vector2.zero;
                    var tImg = tGo.GetComponent<Image>();
                    tImg.sprite = stoneTileSp;
                    tImg.color = stoneTileSp != null ? new Color(0.95f, 0.93f, 0.89f, 1f) : new Color(0.80f, 0.72f, 0.56f, 1f);
                    tImg.preserveAspect = false;
                    tImg.raycastTarget = false;
                }
            }

            // Sunlit top beveled granite highlight + subtle inner top rim depth
            var bevelHi = UiFactory.CreatePanel("StoneTopBevelHi", tableOuterBorder.transform, new Color(0.98f, 0.92f, 0.76f, 0.76f), null, false);
            bevelHi.rectTransform.anchorMin = new Vector2(0.005f, 0.982f);
            bevelHi.rectTransform.anchorMax = new Vector2(0.995f, 0.993f);
            bevelHi.rectTransform.offsetMin = Vector2.zero;
            bevelHi.rectTransform.offsetMax = Vector2.zero;
            bevelHi.raycastTarget = false;

            var bevelLo = UiFactory.CreatePanel("StoneTopBevelLo", tableOuterBorder.transform, new Color(0.28f, 0.21f, 0.13f, 0.22f), null, false);
            bevelLo.rectTransform.anchorMin = new Vector2(0.005f, 0.958f);
            bevelLo.rectTransform.anchorMax = new Vector2(0.995f, 0.982f);
            bevelLo.rectTransform.offsetMin = Vector2.zero;
            bevelLo.rectTransform.offsetMax = Vector2.zero;
            bevelLo.raycastTarget = false;

            // 4. LAYER 4: Opposite-Seat Student NPC (Forearms resting directly ON TOP of stone rim + Contact Shadow!)
            var armShadow = UiFactory.CreatePanel("NpcArmsContactShadow", stageRoot, new Color(0.12f, 0.09f, 0.05f, 0.34f), roundedSp, false);
            armShadow.rectTransform.anchorMin = armShadow.rectTransform.anchorMax = new Vector2(0.50f, 0.624f);
            armShadow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            armShadow.rectTransform.sizeDelta = new Vector2(198f, 16f);
            armShadow.raycastTarget = false;

            var npcGo = new GameObject("SeatedFriendNpc", typeof(RectTransform), typeof(Image));
            npcGo.transform.SetParent(stageRoot, false);
            npcBustRt = npcGo.GetComponent<RectTransform>();
            npcBustRt.anchorMin = npcBustRt.anchorMax = npcBaseAnchor;
            npcBustRt.pivot = new Vector2(0.5f, 0f);
            npcBustRt.sizeDelta = new Vector2(184f, 258f);
            npcBustImg = npcGo.GetComponent<Image>();
            npcBustImg.preserveAspect = true;
            npcBustImg.raycastTarget = false;

            // Pixel Speech Bubble right beside the NPC's face
            bubbleRoot = new GameObject("NpcSpeechBubble", typeof(RectTransform), typeof(Image));
            bubbleRoot.transform.SetParent(stageRoot, false);
            var bRt = bubbleRoot.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(0.715f, 0.785f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(290f, 76f);
            var bImg = bubbleRoot.GetComponent<Image>();
            bImg.sprite = UiLayeredCharacterAvatar.DefaultBubbleSprite ?? sectionBoxSp ?? roundedSp;
            bImg.color = Color.white;
            bImg.raycastTarget = false;

            bubbleText = UiFactory.CreateText("BubbleTxt", bubbleRoot.transform, "",
                bodyBold, 14f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            // Center strictly inside the white cloud body above the bottom bubble tail (~bottom 28% is tail)
            bubbleText.rectTransform.anchorMin = new Vector2(0.07f, 0.30f);
            bubbleText.rectTransform.anchorMax = new Vector2(0.93f, 0.90f);
            bubbleText.rectTransform.offsetMin = Vector2.zero;
            bubbleText.rectTransform.offsetMax = Vector2.zero;
            bubbleText.alignment = TextAlignmentOptions.Center;
            bubbleText.raycastTarget = false;

            // 5. LAYER 5: Tabletop Student Props (Iced Tea Left, Notebook + Chalk Box Right — each with grounded contact shadow!)
            PlaceTablePropWithShadow(stageRoot, "TableTeaCup", "Minigames/Friends/caro-prop-tea",
                new Vector2(0.145f, 0.175f), new Vector2(102f, 174f), new Vector2(94f, 22f), roundedSp);
            PlaceTablePropWithShadow(stageRoot, "TableNotebookChalk", "Minigames/Friends/caro-prop-notebook",
                new Vector2(0.855f, 0.195f), new Vector2(204f, 162f), new Vector2(178f, 30f), roundedSp);

            // 6. LAYER 6: Chalk-Drawn 11x11 Caro Grid centered cleanly on the Granite Stone Table
            BuildCaroBoard(stageRoot, roundedSp);

            // 7. LAYER 7: Minimal Top HUD (Turn Pill top-left + Exit button top-right)
            var turnPill = UiFactory.CreatePanel("TurnPill", stageRoot, new Color(0.10f, 0.14f, 0.19f, 0.86f), roundedSp, false);
            turnPill.rectTransform.anchorMin = new Vector2(0.02f, 0.915f);
            turnPill.rectTransform.anchorMax = new Vector2(0.28f, 0.975f);
            turnPill.rectTransform.offsetMin = Vector2.zero;
            turnPill.rectTransform.offsetMax = Vector2.zero;

            var dotGo = new GameObject("TurnDot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(turnPill.transform, false);
            var dRt = dotGo.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(0.08f, 0.5f);
            dRt.pivot = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(14f, 14f);
            turnDotImg = dotGo.GetComponent<Image>();
            turnDotImg.sprite = roundedSp;
            turnDotImg.color = new Color(0.92f, 0.30f, 0.24f, 1f);

            turnLabelText = UiFactory.CreateText("TurnLabel", turnPill.transform, "Lượt Bạn (X)",
                displayBold, 15f, Color.white, TextAlignmentOptions.Left);
            turnLabelText.rectTransform.anchorMin = new Vector2(0.16f, 0f);
            turnLabelText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            turnLabelText.rectTransform.offsetMin = Vector2.zero;
            turnLabelText.rectTransform.offsetMax = Vector2.zero;

            var closeBtn = UiFactory.CreateCozyButton("BtnExitCaro", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.1f, true);
            var clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.91f, 0.92f);
            clRt.anchorMax = new Vector2(0.985f, 0.975f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;
            closeBtn.onClick.AddListener(CancelMinigame);

            shell.HideAll();
        }

        void BuildCaroBoard(Transform parent, Sprite roundedSp)
        {
            const float boardPx = 418f; // 11 x 38px cells -> crisp, generous, easy to click!
            const float cellPx = boardPx / GridSize;

            var boardGo = new GameObject("CaroBoardFrame", typeof(RectTransform), typeof(Image));
            boardGo.transform.SetParent(parent, false);
            var bRt = boardGo.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(0.50f, 0.312f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(boardPx + 12f, boardPx + 12f);

            // Crisp flat square chalk-dusted surface matching the exact 11x11 board (no fuzzy circular blur!)
            var boardTint = boardGo.GetComponent<Image>();
            boardTint.sprite = null;
            boardTint.color = new Color(0.99f, 0.96f, 0.90f, 0.46f);
            boardTint.raycastTarget = false;

            var gridRoot = new GameObject("GridContainer", typeof(RectTransform));
            gridRoot.transform.SetParent(boardGo.transform, false);
            var gRt = gridRoot.GetComponent<RectTransform>();
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.5f, 0.5f);
            gRt.pivot = new Vector2(0.5f, 0.5f);
            gRt.sizeDelta = new Vector2(boardPx, boardPx);

            // Chalk grid lines (12 vertical + 12 horizontal crisp warm-white chalk lines)
            Color chalkLineCol = new Color(0.28f, 0.20f, 0.12f, 0.52f);
            for (int i = 0; i <= GridSize; i++)
            {
                float pos = -boardPx * 0.5f + i * cellPx;
                bool isOuter = i == 0 || i == GridSize;
                float thick = isOuter ? 3f : 1.8f;

                var vLine = UiFactory.CreatePanel($"VLine_{i}", gridRoot.transform, chalkLineCol, null, false);
                vLine.rectTransform.anchorMin = vLine.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                vLine.rectTransform.anchoredPosition = new Vector2(pos, 0f);
                vLine.rectTransform.sizeDelta = new Vector2(thick, boardPx + 2f);
                vLine.raycastTarget = false;

                var hLine = UiFactory.CreatePanel($"HLine_{i}", gridRoot.transform, chalkLineCol, null, false);
                hLine.rectTransform.anchorMin = hLine.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                hLine.rectTransform.anchoredPosition = new Vector2(0f, pos);
                hLine.rectTransform.sizeDelta = new Vector2(boardPx + 2f, thick);
                hLine.raycastTarget = false;
            }

            // 11x11 Interactive Cells
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    int cr = r, cc = c;
                    float cx = -boardPx * 0.5f + (c + 0.5f) * cellPx;
                    float cy = boardPx * 0.5f - (r + 0.5f) * cellPx;

                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(Image), typeof(Button));
                    cellGo.transform.SetParent(gridRoot.transform, false);
                    var cRt = cellGo.GetComponent<RectTransform>();
                    cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
                    cRt.anchoredPosition = new Vector2(cx, cy);
                    cRt.sizeDelta = new Vector2(cellPx - 2f, cellPx - 2f);

                    var bgImg = cellGo.GetComponent<Image>();
                    bgImg.color = new Color(1f, 1f, 1f, 0f);
                    cellBgImgs[r, c] = bgImg;

                    var btn = cellGo.GetComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => OnPlayerClickCell(cr, cc));

                    // Hover preview trigger
                    var trigger = cellGo.AddComponent<EventTrigger>();
                    var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                    enterEntry.callback.AddListener(_ => OnCellHover(cr, cc, true));
                    trigger.triggers.Add(enterEntry);
                    var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                    exitEntry.callback.AddListener(_ => OnCellHover(cr, cc, false));
                    trigger.triggers.Add(exitEntry);

                    var markGo = new GameObject("Mark", typeof(RectTransform), typeof(Image));
                    markGo.transform.SetParent(cellGo.transform, false);
                    var mRt = markGo.GetComponent<RectTransform>();
                    UiFactory.StretchFill(mRt, 4f, 4f, 4f, 4f);
                    var mImg = markGo.GetComponent<Image>();
                    mImg.preserveAspect = true;
                    mImg.raycastTarget = false;
                    mImg.enabled = false;

                    cellMarkImgs[r, c] = mImg;
                    cellMarkRts[r, c] = mRt;
                }
            }
        }

        static void PlaceTablePropWithShadow(Transform parent, string name, string resPath, Vector2 anchor, Vector2 size, Vector2 shadowSize, Sprite roundedSp)
        {
            var sh = UiFactory.CreatePanel(name + "_Shadow", parent, new Color(0.10f, 0.08f, 0.04f, 0.34f), roundedSp, false);
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(anchor.x, anchor.y + 0.008f);
            sh.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            sh.rectTransform.sizeDelta = shadowSize;
            sh.raycastTarget = false;

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(resPath);
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        public void BeginMemorizeForTesting()
        {
            if (!IsRunning) return;
            BeginMatch();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            shell.HideIntro();
            BeginMatch();
            matchOutcome = 1;
            FinishMatch();
            shell.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            rng = new System.Random(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
            int picked = rng.Next(0, Friends.Length);
            if (Friends.Length > 1 && picked == lastFriendIdx)
                picked = (picked + 1 + rng.Next(0, Friends.Length - 1)) % Friends.Length;
            activeFriendIdx = picked;
            lastFriendIdx = activeFriendIdx;
            var friend = Friends[activeFriendIdx];

            if (npcBustImg != null)
                npcBustImg.sprite = Resources.Load<Sprite>(friend.resourcePath);

            ResetBoard();
            phase = Phase.Intro;
            SetNpcSpeech(friend.greeting);

            shell.ShowIntro(
                $"CỜ CA-RÔ GỐC ĐIỀU · {friend.name.ToUpper()} ({friend.major})",
                "• Bạn cầm phấn <b>Đỏ (X)</b>, đối thủ cầm phấn <b>Xanh (O)</b>\n" +
                "• Xếp đủ <b>5 quân liên tiếp</b> (ngang, dọc hoặc chéo) để chiến thắng\n" +
                "• Thắng hoặc hòa nhận trọn <b>+60 Xu & +10 Điểm Thân Thiện</b>!",
                BeginMatch);
        }

        void ResetBoard()
        {
            winningCells.Clear();
            lastMove = new Vector2Int(-1, -1);
            hoverCell = new Vector2Int(-1, -1);
            moveCount = 0;
            matchOutcome = 0;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    board[r, c] = 0;
                    cellPopTimers[r, c] = 0f;
                    if (cellMarkImgs[r, c] != null)
                    {
                        cellMarkImgs[r, c].enabled = false;
                        cellMarkImgs[r, c].color = Color.white;
                    }
                    if (cellMarkRts[r, c] != null) cellMarkRts[r, c].localScale = Vector3.one;
                    if (cellBgImgs[r, c] != null) cellBgImgs[r, c].color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        void BeginMatch()
        {
            shell.HideIntro();
            phase = Phase.PlayerTurn;
            UpdateTurnHud();
            SetNpcSpeech(Friends[activeFriendIdx].greeting);
        }

        void UpdateTurnHud()
        {
            var friend = Friends[activeFriendIdx];
            if (phase == Phase.PlayerTurn)
            {
                if (turnDotImg != null) turnDotImg.color = new Color(0.92f, 0.28f, 0.24f, 1f);
                if (turnLabelText != null) turnLabelText.text = "Lượt của Bạn (X)";
            }
            else if (phase == Phase.AiThinking)
            {
                if (turnDotImg != null) turnDotImg.color = new Color(0.24f, 0.62f, 0.96f, 1f);
                if (turnLabelText != null) turnLabelText.text = $"{friend.name} đang nghĩ (O)...";
            }
            else if (phase == Phase.WinHighlight)
            {
                if (turnDotImg != null) turnDotImg.color = new Color(0.96f, 0.80f, 0.22f, 1f);
                if (turnLabelText != null) turnLabelText.text = matchOutcome == 1 ? "CHIẾN THẮNG!" : (matchOutcome == 3 ? "HÒA CỜ!" : $"{friend.name} THẮNG!");
            }
        }

        void SetNpcSpeech(string msg)
        {
            if (bubbleText != null) bubbleText.text = $"\"{msg}\"";
        }

        void OnCellHover(int r, int c, bool entered)
        {
            if (entered)
                hoverCell = new Vector2Int(r, c);
            else if (hoverCell.x == r && hoverCell.y == c)
                hoverCell = new Vector2Int(-1, -1);

            RefreshHoverVisual(r, c, entered);
        }

        void RefreshHoverVisual(int r, int c, bool showPreview)
        {
            if (board[r, c] != 0) return;
            var img = cellMarkImgs[r, c];
            if (img == null) return;
            if (showPreview && phase == Phase.PlayerTurn)
            {
                img.sprite = markXSp;
                img.color = new Color(1f, 1f, 1f, 0.30f);
                img.enabled = true;
            }
            else
            {
                img.enabled = false;
                img.color = Color.white;
            }
        }

        void OnPlayerClickCell(int r, int c)
        {
            if (phase != Phase.PlayerTurn || board[r, c] != 0) return;

            PlaceMark(r, c, 1);
            MinigameAudioController.EnsureInstance()?.PlayClick();

            if (CheckWinFrom(r, c, 1))
            {
                matchOutcome = 1;
                EnterWinHighlight("Đỉnh quá! Kết bạn liền nha!");
                return;
            }
            if (moveCount >= GridSize * GridSize)
            {
                matchOutcome = 3;
                EnterWinHighlight("Bất phân thắng bại! Kết bạn nha!");
                return;
            }

            phase = Phase.AiThinking;
            aiThinkTimer = 0.38f + (float)rng.NextDouble() * 0.24f;
            UpdateTurnHud();
        }

        void PlaceMark(int r, int c, int player)
        {
            // Clear previous last-move cell highlight
            if (lastMove.x >= 0 && lastMove.y >= 0 && cellBgImgs[lastMove.x, lastMove.y] != null)
                cellBgImgs[lastMove.x, lastMove.y].color = new Color(1f, 1f, 1f, 0f);

            board[r, c] = player;
            moveCount++;
            lastMove = new Vector2Int(r, c);
            cellPopTimers[r, c] = 0.18f;

            var mImg = cellMarkImgs[r, c];
            if (mImg != null)
            {
                mImg.sprite = player == 1 ? markXSp : markOSp;
                mImg.color = Color.white;
                mImg.enabled = true;
            }
            if (cellBgImgs[r, c] != null)
                cellBgImgs[r, c].color = new Color(1f, 0.88f, 0.34f, 0.28f);
        }

        void PerformAiMove()
        {
            var pick = ChooseBestAiMove(out bool blockedUrgent, out bool createdAttack);
            if (pick.x < 0)
            {
                matchOutcome = 3;
                EnterWinHighlight("Hết ô rồi — hòa vui vẻ nha!");
                return;
            }

            PlaceMark(pick.x, pick.y, 2);
            MinigameAudioController.EnsureInstance()?.PlayPop();

            if (CheckWinFrom(pick.x, pick.y, 2))
            {
                matchOutcome = 2;
                EnterWinHighlight("Haha mình thắng rồi, ván sau phục thù nha!");
                return;
            }
            if (moveCount >= GridSize * GridSize)
            {
                matchOutcome = 3;
                EnterWinHighlight("Hòa cờ rồi! Kết bạn liền nha!");
                return;
            }

            // Contextual lively dialogue!
            if (blockedUrgent)
                SetNpcSpeech(BlockUrgentChatter[rng.Next(BlockUrgentChatter.Length)]);
            else if (createdAttack)
                SetNpcSpeech(AttackChatter[rng.Next(AttackChatter.Length)]);
            else if (moveCount % 2 == 0)
                SetNpcSpeech(NormalChatter[rng.Next(NormalChatter.Length)]);

            phase = Phase.PlayerTurn;
            UpdateTurnHud();
        }

        Vector2Int ChooseBestAiMove(out bool blockedUrgent, out bool createdAttack)
        {
            blockedUrgent = false;
            createdAttack = false;

            int bestScore = int.MinValue;
            Vector2Int bestCell = new Vector2Int(-1, -1);
            int bestDef = 0, bestAtk = 0;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (board[r, c] != 0) continue;
                    if (moveCount > 0 && !HasNeighborWithin(r, c, 2)) continue;

                    int atk = EvaluatePoint(r, c, 2);
                    int def = EvaluatePoint(r, c, 1);

                    // Prioritize winning immediately, then blocking player's 4/open-3, then building own threats
                    int total = atk + (int)(def * 1.12f);
                    // Slight center preference + subtle human variety on quiet moves
                    int centerDist = Mathf.Abs(r - GridSize / 2) + Mathf.Abs(c - GridSize / 2);
                    total += (12 - centerDist) * 8;
                    if (total < 4000) total += rng.Next(0, 65);

                    if (total > bestScore)
                    {
                        bestScore = total;
                        bestCell = new Vector2Int(r, c);
                        bestDef = def;
                        bestAtk = atk;
                    }
                }
            }

            blockedUrgent = bestDef >= 8000;
            createdAttack = bestAtk >= 5500 && !blockedUrgent;
            return bestCell;
        }

        bool HasNeighborWithin(int r, int c, int radius)
        {
            for (int dr = -radius; dr <= radius; dr++)
            {
                for (int dc = -radius; dc <= radius; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = r + dr, nc = c + dc;
                    if (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] != 0)
                        return true;
                }
            }
            return false;
        }

        int EvaluatePoint(int r, int c, int player)
        {
            int score = 0;
            int[,] dirs = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };
            for (int d = 0; d < 4; d++)
            {
                int dr = dirs[d, 0], dc = dirs[d, 1];
                int count = 1;
                int openEnds = 0;

                // Forward
                int nr = r + dr, nc = c + dc;
                while (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == player)
                {
                    count++; nr += dr; nc += dc;
                }
                if (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == 0) openEnds++;

                // Backward
                nr = r - dr; nc = c - dc;
                while (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == player)
                {
                    count++; nr -= dr; nc -= dc;
                }
                if (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == 0) openEnds++;

                if (count >= 5) score += 100000;
                else if (count == 4 && openEnds == 2) score += 26000;
                else if (count == 4 && openEnds == 1) score += 9000;
                else if (count == 3 && openEnds == 2) score += 8500;
                else if (count == 3 && openEnds == 1) score += 1100;
                else if (count == 2 && openEnds == 2) score += 750;
                else if (count == 2 && openEnds == 1) score += 140;
                else if (count == 1 && openEnds == 2) score += 35;
            }
            return score;
        }

        bool CheckWinFrom(int r, int c, int player)
        {
            int[,] dirs = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };
            for (int d = 0; d < 4; d++)
            {
                winningCells.Clear();
                winningCells.Add(new Vector2Int(r, c));
                int dr = dirs[d, 0], dc = dirs[d, 1];

                int nr = r + dr, nc = c + dc;
                while (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == player)
                {
                    winningCells.Add(new Vector2Int(nr, nc));
                    nr += dr; nc += dc;
                }
                nr = r - dr; nc = c - dc;
                while (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize && board[nr, nc] == player)
                {
                    winningCells.Add(new Vector2Int(nr, nc));
                    nr -= dr; nc -= dc;
                }

                if (winningCells.Count >= WinCount)
                    return true;
            }
            winningCells.Clear();
            return false;
        }

        void EnterWinHighlight(string speech)
        {
            phase = Phase.WinHighlight;
            winHighlightTimer = 1.25f;
            SetNpcSpeech(speech);
            UpdateTurnHud();
            if (matchOutcome == 1 || matchOutcome == 3)
            {
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                shell?.TriggerShake(4f, 0.16f);
            }
            else
            {
                MinigameAudioController.EnsureInstance()?.PlayFail();
            }
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            // Gentle alive breathing motion on seated NPC
            if (npcBustRt != null)
            {
                float breath = Mathf.Sin(Time.unscaledTime * 2.2f) * 2.2f;
                float thinkLean = phase == Phase.AiThinking ? -3.5f : 0f;
                npcBustRt.anchoredPosition = new Vector2(0f, breath + thinkLean);
            }

            // Chalk pop-in animation on newly placed pieces
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (cellPopTimers[r, c] > 0f)
                    {
                        cellPopTimers[r, c] = Mathf.Max(0f, cellPopTimers[r, c] - dt);
                        float t = cellPopTimers[r, c] / 0.18f;
                        if (cellMarkRts[r, c] != null)
                            cellMarkRts[r, c].localScale = Vector3.one * (1f + t * 0.28f);
                    }
                }
            }

            if (phase == Phase.AiThinking)
            {
                aiThinkTimer -= dt;
                if (aiThinkTimer <= 0f)
                    PerformAiMove();
            }
            else if (phase == Phase.WinHighlight)
            {
                float pulse = 0.45f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) * 0.45f;
                Color winCol = matchOutcome == 1
                    ? new Color(1f, 0.86f, 0.24f, pulse)
                    : new Color(0.32f, 0.72f, 1f, pulse);
                for (int i = 0; i < winningCells.Count; i++)
                {
                    var p = winningCells[i];
                    if (cellBgImgs[p.x, p.y] != null) cellBgImgs[p.x, p.y].color = winCol;
                }

                winHighlightTimer -= dt;
                if (winHighlightTimer <= 0f)
                    FinishMatch();
            }
        }

        void FinishMatch()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            var friend = Friends[activeFriendIdx];

            if (matchOutcome == 1 || matchOutcome == 3)
            {
                string badge = matchOutcome == 1 ? "CHIẾN THẮNG!" : "HÒA CỜ!";
                string title = matchOutcome == 1 ? $"KẾT BẠN VỚI {friend.name.ToUpper()} THÀNH CÔNG!" : $"GIAO LƯU CỰC CĂNG VỚI {friend.name.ToUpper()}!";
                var result = MinigameResult.Success(q.questId, $"Đánh cờ ca-rô kết bạn với {friend.name} ({friend.major})!");
                shell.ShowResult(badge, new Color(0.16f, 0.58f, 0.28f, 1f), title,
                    $"Bạn đã kết bạn thành công cùng <b>{friend.name} ({friend.major})</b> dưới Gốc Điều.\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardFriendlyPoints} Điểm Thân Thiện</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Success(q.questId,
                    $"Giao lưu cờ ca-rô vui vẻ với {friend.name} (+30 Xu, +{q.rewardFriendlyPoints} Điểm Thân Thiện)!",
                    bonusCoins: -Mathf.Max(0, q.rewardCoins - 30));
                shell.ShowResult("GIAO LƯU", new Color(0.64f, 0.42f, 0.14f, 1f),
                    $"{friend.name.ToUpper()} THẮNG VÁN NÀY!",
                    $"Ván cờ rất vui! Hẹn {friend.name} ván sau phục thù nhé.\n" +
                    $"Thưởng giao lưu: <b>+30 Xu</b> · <b>+{q.rewardFriendlyPoints} Điểm Thân Thiện</b>",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            winningCells.Clear();
            if (shell != null) shell.HideAll();
        }
    }
}
