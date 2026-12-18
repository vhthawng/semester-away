using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-09: Kết Bạn Mới — Làm quen bạn cùng trường (2 pha: Ghi nhớ Tên/Quê/Ngành học qua speech bubble -> Hỏi lại để kết bạn).
    /// </summary>
    public sealed class RQ09_MakeFriendsDialogueMinigame : MinigameBase
    {
        struct StudentProfile
        {
            public string name;
            public string hometown;
            public string major;
            public GenderId gender;
            public string hairId;
            public string eyeId;
            public string skinId;
            public string outfitId;
        }

        struct QuizQuestion
        {
            public string prompt;
            public string[] options;
            public int correctIndex;
            public string friendName;
        }

        static readonly string[] MaleNames = { "Minh", "Huy", "Khánh", "Phúc", "Quân", "Dũng", "Bảo", "Tuấn" };
        static readonly string[] FemaleNames = { "Lan", "Thảo", "Vy", "Nhi", "Trang", "Linh", "Ngọc", "Hân" };
        static readonly string[] HometownPool =
        {
            "Bình Định", "Quảng Ngãi", "TP.HCM", "Đà Nẵng", "Huế", "Cần Thơ",
            "Lâm Đồng", "Nghệ An", "Khánh Hòa", "Đồng Nai", "Bình Dương", "Long An"
        };
        static readonly string[] MajorPool =
        {
            "Công nghệ Thông tin", "Khoa học Dữ liệu", "Trí tuệ Nhân tạo", "Kỹ thuật Phần mềm",
            "Toán – Tin học", "Công nghệ Sinh học", "Vật lý Học", "Hóa học",
            "An toàn Thông tin", "Mạng Máy tính"
        };
        static readonly string[] OutfitPool =
        {
            GameIds.OUTFIT_KHTN, GameIds.OUTFIT_KHTN_WHITE, GameIds.OUTFIT_FIT_CNTT,
            GameIds.OUTFIT_BIO_POLO, GameIds.OUTFIT_JACKET, GameIds.OUTFIT_RED_POLO
        };
        static readonly string[] MaleHairs = { GameIds.HAIR_MALE_SOFT, GameIds.HAIR_MALE_BUZZ };
        static readonly string[] FemaleHairs = { GameIds.HAIR_FEMALE_LONG, GameIds.HAIR_FEMALE_BOB };

        enum Phase { Intro, Memorize, Quiz, Result }
        Phase phase = Phase.Intro;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        TextMeshProUGUI phaseHudText;
        UiLayeredCharacterAvatar playerAvatar;
        readonly UiLayeredCharacterAvatar[] friendAvatars = new UiLayeredCharacterAvatar[3];
        readonly RectTransform[] friendRts = new RectTransform[3];

        // Speech bubble + "Đã nhớ! Tiếp tục >"
        GameObject introBubbleRoot;
        RectTransform introBubbleRt;
        TextMeshProUGUI introBubbleText;
        Button confirmMemoryButton;

        // Bottom-left tracker ("BẠN MỚI CẦN GHI NHỚ")
        readonly Image[] trackerSlotBgs = new Image[3];
        readonly TextMeshProUGUI[] trackerSlotTexts = new TextMeshProUGUI[3];

        // Phase 2 quiz card
        GameObject quizPanel;
        TextMeshProUGUI quizQuestionText;
        TextMeshProUGUI quizFeedbackText;
        readonly Button[] quizButtons = new Button[4];
        readonly TextMeshProUGUI[] quizBtnTexts = new TextMeshProUGUI[4];

        readonly StudentProfile[] activeFriends = new StudentProfile[3];
        readonly List<QuizQuestion> quizQuestions = new List<QuizQuestion>(3);
        int currentIntroIndex;
        int currentQuizIndex;
        int correctCount;
        bool waitingAdvance;
        float advanceAt;

        public bool HasVisiblePeople =>
            playerAvatar != null && friendAvatars[0] != null && shell != null && shell.StageViewport != null;

        public void BuildStage(
            Transform canvasTransform,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp,
            CharacterAppearanceCatalog cat)
        {
            appearanceCatalog = cat;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(
                canvasTransform, "RQ09_MakeFriendsStage",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp,
                new Vector2(900f, 560f));
            shell.SetHeader("KẾT BẠN MỚI — LÀM QUEN BẠN CÙNG TRƯỜNG",
                "Lắng nghe tên, quê quán & ngành học của 3 bạn mới, sau đó trả lời đúng để kết bạn!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Campus courtyard backdrop (sky + grass + brick plaza + real existing campus buildings & trees)
            var bgSp = Resources.Load<Sprite>("Minigames/Friends/campus-courtyard-bg");
            var courtyardBg = UiFactory.CreatePanel("CourtyardBackdrop", stage,
                bgSp != null ? Color.white : new Color(0.56f, 0.78f, 0.94f, 1f), bgSp, false);
            courtyardBg.preserveAspect = false;
            UiFactory.StretchFill(courtyardBg.rectTransform, 14f, 10f, 14f, 10f);

            // Real existing campus buildings grounded on the grass horizon (y = 0.49)
            PlaceBackdropSprite(stage, "BldgCenterB42", "Minigames/Friends/toa-b42-v1",
                new Vector2(0.35f, 0.47f), new Vector2(0.65f, 0.81f));
            PlaceBackdropSprite(stage, "BldgLeftBlock", "Minigames/Friends/khoi-giang-duong-v1",
                new Vector2(0.03f, 0.38f), new Vector2(0.36f, 0.72f));
            PlaceBackdropSprite(stage, "BldgRightBlock", "Minigames/Friends/khoi-giang-duong-v1",
                new Vector2(0.64f, 0.38f), new Vector2(0.97f, 0.72f));

            // Real existing campus trees & bushes framing the courtyard
            PlaceBackdropSprite(stage, "TreeLeftFlamboyant", "Minigames/Friends/cay-hoa-do-v1",
                new Vector2(0.01f, 0.24f), new Vector2(0.24f, 0.84f));
            PlaceBackdropSprite(stage, "TreeRightShade", "Minigames/Friends/cay-tan-rong-v1",
                new Vector2(0.76f, 0.24f), new Vector2(0.99f, 0.84f));
            PlaceBackdropSprite(stage, "BushBottomLeft", "Minigames/Friends/bui-cay-tron-v1",
                new Vector2(0.03f, 0.10f), new Vector2(0.13f, 0.24f));
            PlaceBackdropSprite(stage, "BushBottomRight", "Minigames/Friends/bui-cay-tron-v1",
                new Vector2(0.86f, 0.10f), new Vector2(0.96f, 0.24f));

            // Top-center phase badge
            var phasePill = UiFactory.CreatePanel("PhaseHudPill", stage, new Color(0.11f, 0.14f, 0.18f, 0.90f), roundedSp, false);
            phasePill.rectTransform.anchorMin = new Vector2(0.28f, 0.895f);
            phasePill.rectTransform.anchorMax = new Vector2(0.72f, 0.965f);
            phasePill.rectTransform.offsetMin = Vector2.zero;
            phasePill.rectTransform.offsetMax = Vector2.zero;
            phaseHudText = UiFactory.CreateText("PhaseHudText", phasePill.transform,
                "Pha 1/2 · Ghi nhớ thông tin (Bạn 1/3)", bodyBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(phaseHudText.rectTransform, 8f, 2f, 8f, 2f);

            // 4 students standing in a circular huddle on the courtyard
            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "PlayerGreeter", new Vector2(96f, 112f));
            var pRt = playerAvatar.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.30f, 0.13f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = Vector2.zero;

            // 3 new friends forming the circle around the center of the courtyard
            Vector2[] friendCircleAnchors =
            {
                new Vector2(0.42f, 0.28f), // top-left of circle
                new Vector2(0.58f, 0.28f), // top-right of circle
                new Vector2(0.70f, 0.13f)  // bottom-right of circle
            };
            for (int i = 0; i < 3; i++)
            {
                friendAvatars[i] = UiLayeredCharacterAvatar.Create(stage, $"NewFriend_{i}", new Vector2(96f, 112f));
                friendRts[i] = friendAvatars[i].GetComponent<RectTransform>();
                friendRts[i].anchorMin = friendRts[i].anchorMax = friendCircleAnchors[i];
                friendRts[i].pivot = new Vector2(0.5f, 0f);
                friendRts[i].anchoredPosition = Vector2.zero;
            }

            // Cream-paper speech bubble + "Đã nhớ! Tiếp tục >" button
            introBubbleRoot = new GameObject("IntroSpeechBubble", typeof(RectTransform));
            introBubbleRoot.transform.SetParent(stage, false);
            introBubbleRt = introBubbleRoot.GetComponent<RectTransform>();
            introBubbleRt.anchorMin = introBubbleRt.anchorMax = new Vector2(0.50f, 0.46f);
            introBubbleRt.pivot = new Vector2(0.5f, 0f);
            introBubbleRt.sizeDelta = new Vector2(410f, 136f);

            var bubbleCard = UiFactory.CreatePanel("BubbleCard", introBubbleRoot.transform,
                new Color(1f, 0.97f, 0.88f, 0.98f), sectionBoxSp ?? roundedSp, true, 1.3f);
            UiFactory.StretchFill(bubbleCard.rectTransform);

            introBubbleText = UiFactory.CreateText("IntroBubbleText", introBubbleRoot.transform, "",
                bodyBold, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            introBubbleText.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
            introBubbleText.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            introBubbleText.rectTransform.offsetMin = Vector2.zero;
            introBubbleText.rectTransform.offsetMax = Vector2.zero;

            confirmMemoryButton = UiFactory.CreateCozyButton("BtnConfirmMemory", introBubbleRoot.transform,
                "Đã nhớ! Tiếp tục >", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 14f, 1.3f, true);
            var cmRt = confirmMemoryButton.GetComponent<RectTransform>();
            cmRt.anchorMin = new Vector2(0.24f, 0.08f);
            cmRt.anchorMax = new Vector2(0.76f, 0.34f);
            cmRt.offsetMin = Vector2.zero;
            cmRt.offsetMax = Vector2.zero;
            confirmMemoryButton.onClick.AddListener(HandleConfirmMemorized);

            // Bottom-left tracker card: "BẠN MỚI CẦN GHI NHỚ"
            var trackerCard = UiFactory.CreatePanel("MemoryTrackerCard", stage,
                new Color(0.12f, 0.16f, 0.22f, 0.92f), roundedSp, false);
            trackerCard.rectTransform.anchorMin = new Vector2(0.025f, 0.03f);
            trackerCard.rectTransform.anchorMax = new Vector2(0.36f, 0.19f);
            trackerCard.rectTransform.offsetMin = Vector2.zero;
            trackerCard.rectTransform.offsetMax = Vector2.zero;

            var trackerTitle = UiFactory.CreateText("TrackerTitle", trackerCard.transform,
                "BẠN MỚI CẦN GHI NHỚ", bodyBold, 10.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            trackerTitle.rectTransform.anchorMin = new Vector2(0.04f, 0.68f);
            trackerTitle.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            trackerTitle.rectTransform.offsetMin = Vector2.zero;
            trackerTitle.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.04f + i * 0.315f;
                var slotBg = UiFactory.CreatePanel($"TrackerSlot_{i}", trackerCard.transform,
                    new Color(0.20f, 0.26f, 0.34f, 0.95f), roundedSp, false);
                slotBg.rectTransform.anchorMin = new Vector2(x0, 0.08f);
                slotBg.rectTransform.anchorMax = new Vector2(x0 + 0.295f, 0.64f);
                slotBg.rectTransform.offsetMin = Vector2.zero;
                slotBg.rectTransform.offsetMax = Vector2.zero;
                trackerSlotBgs[i] = slotBg;

                var slotTxt = UiFactory.CreateText($"TrackerSlotTxt_{i}", slotBg.transform, "?",
                    bodyBold, 10.5f, Color.white, TextAlignmentOptions.Center);
                UiFactory.StretchFill(slotTxt.rectTransform, 3f, 2f, 3f, 2f);
                trackerSlotTexts[i] = slotTxt;
            }

            // Phase 2 Quiz Panel (Cozy Wood card)
            quizPanel = new GameObject("QuizPanel", typeof(RectTransform));
            quizPanel.transform.SetParent(stage, false);
            var qRt = quizPanel.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0.38f, 0.03f);
            qRt.anchorMax = new Vector2(0.975f, 0.44f);
            qRt.offsetMin = Vector2.zero;
            qRt.offsetMax = Vector2.zero;

            var qCard = UiFactory.CreatePanel("QuizCardBg", quizPanel.transform,
                new Color(1f, 0.97f, 0.90f, 0.97f), sectionBoxSp ?? roundedSp, true, 1.3f);
            UiFactory.StretchFill(qCard.rectTransform);

            quizQuestionText = UiFactory.CreateText("QuizQuestion", quizPanel.transform, "",
                bodyBold, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            quizQuestionText.rectTransform.anchorMin = new Vector2(0.04f, 0.72f);
            quizQuestionText.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
            quizQuestionText.rectTransform.offsetMin = Vector2.zero;
            quizQuestionText.rectTransform.offsetMax = Vector2.zero;

            quizFeedbackText = UiFactory.CreateText("QuizFeedback", quizPanel.transform, "",
                bodyBold, 12.5f, new Color(0.14f, 0.48f, 0.24f, 1f), TextAlignmentOptions.Center);
            quizFeedbackText.rectTransform.anchorMin = new Vector2(0.04f, 0.57f);
            quizFeedbackText.rectTransform.anchorMax = new Vector2(0.96f, 0.71f);
            quizFeedbackText.rectTransform.offsetMin = Vector2.zero;
            quizFeedbackText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.04f : 0.51f;
                float xMax = col == 0 ? 0.49f : 0.96f;
                float yTop = row == 0 ? 0.54f : 0.27f;
                float yBot = yTop - 0.23f;

                var btn = UiFactory.CreateCozyButton($"BtnQuizOpt_{i}", quizPanel.transform, "",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var bTxt, 13f, 1.3f, true);
                var bRt = btn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(xMin, yBot);
                bRt.anchorMax = new Vector2(xMax, yTop);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                int captured = i;
                btn.onClick.AddListener(() => SubmitQuizAnswer(captured));
                quizButtons[i] = btn;
                quizBtnTexts[i] = bTxt;
            }

            quizPanel.SetActive(false);
            introBubbleRoot.SetActive(false);
            shell.HideAll();
        }

        public void BeginMemorizeForTesting()
        {
            if (!IsRunning) return;
            BeginMemorizePhase();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            shell.HideIntro();
            BeginMemorizePhase();
            while (phase == Phase.Memorize)
                HandleConfirmMemorized();
            while (phase == Phase.Quiz && currentQuizIndex < quizQuestions.Count)
            {
                waitingAdvance = false;
                SubmitQuizAnswer(quizQuestions[currentQuizIndex].correctIndex);
                if (waitingAdvance)
                {
                    waitingAdvance = false;
                    AdvanceQuizOrFinish();
                }
            }
            shell.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            PickThreeStudents();
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(2, false, 0);
            playerAvatar?.ResetIdle();

            for (int i = 0; i < 3; i++)
            {
                var s = activeFriends[i];
                friendAvatars[i]?.ApplyProfile(new PlayerProfile
                {
                    playerName = s.name,
                    gender = s.gender,
                    hairId = s.hairId,
                    eyeId = s.eyeId,
                    skinId = s.skinId,
                    outfitId = s.outfitId
                }, appearanceCatalog);
                // Top 2 friends face down-inward; bottom-right friend faces left-inward toward circle center
                if (i == 2)
                    friendAvatars[i]?.SetFacing(2, true, 0);
                else
                    friendAvatars[i]?.SetFacing(0, false, 0);
                friendAvatars[i]?.ResetIdle();
            }

            currentIntroIndex = 0;
            currentQuizIndex = 0;
            correctCount = 0;
            waitingAdvance = false;
            phase = Phase.Intro;

            introBubbleRoot.SetActive(false);
            quizPanel.SetActive(false);
            RefreshTrackerSlots(-1);

            shell.ShowIntro(
                "KẾT BẠN MỚI — LÀM QUEN BẠN CÙNG TRƯỜNG",
                "• <b>Pha 1 (Ghi nhớ):</b> 3 bạn mới lần lượt giới thiệu <b>Tên</b>, <b>Quê quán</b> và <b>Ngành học</b> qua bong bóng thoại.\n" +
                "• <b>Pha 2 (Hỏi lại):</b> Trả lời đúng các câu hỏi về thông tin vừa nghe để kết bạn thành công (+Xu & +Điểm Thân Thiện)!",
                BeginMemorizePhase);
        }

        static void PlaceBackdropSprite(Transform parent, string name, string resourcePath, Vector2 anchorMin, Vector2 anchorMax)
        {
            var sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null) return;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        void PickThreeStudents()
        {
            var usedNames = new HashSet<string>();
            var usedTowns = new HashSet<string>();
            var usedMajors = new HashSet<string>();

            for (int i = 0; i < 3; i++)
            {
                bool isFemale = Random.value > 0.5f;
                GenderId g = isFemale ? GenderId.Female : GenderId.Male;
                string[] nameSrc = isFemale ? FemaleNames : MaleNames;
                string pickedName;
                int guard = 0;
                do { pickedName = nameSrc[Random.Range(0, nameSrc.Length)]; }
                while (usedNames.Contains(pickedName) && ++guard < 20);
                usedNames.Add(pickedName);

                string pickedTown;
                guard = 0;
                do { pickedTown = HometownPool[Random.Range(0, HometownPool.Length)]; }
                while (usedTowns.Contains(pickedTown) && ++guard < 20);
                usedTowns.Add(pickedTown);

                string pickedMajor;
                guard = 0;
                do { pickedMajor = MajorPool[Random.Range(0, MajorPool.Length)]; }
                while (usedMajors.Contains(pickedMajor) && ++guard < 20);
                usedMajors.Add(pickedMajor);

                string[] hairSrc = isFemale ? FemaleHairs : MaleHairs;
                activeFriends[i] = new StudentProfile
                {
                    name = pickedName,
                    hometown = pickedTown,
                    major = pickedMajor,
                    gender = g,
                    hairId = hairSrc[Random.Range(0, hairSrc.Length)],
                    eyeId = Random.value > 0.65f ? GameIds.EYE_GLASSES : GameIds.EYE_ROUND,
                    skinId = Random.value > 0.5f ? GameIds.SKIN_TAN : GameIds.SKIN_LIGHT,
                    outfitId = OutfitPool[Random.Range(0, OutfitPool.Length)]
                };
            }
        }

        void BeginMemorizePhase()
        {
            shell.HideIntro();
            phase = Phase.Memorize;
            currentIntroIndex = 0;
            quizPanel.SetActive(false);
            introBubbleRoot.SetActive(true);
            ShowCurrentStudentIntro();
        }

        void ShowCurrentStudentIntro()
        {
            var s = activeFriends[currentIntroIndex];
            if (phaseHudText != null)
                phaseHudText.text = $"Pha 1/2 · Ghi nhớ thông tin (Bạn {currentIntroIndex + 1}/3)";

            float[] bubbleXs = { 0.40f, 0.58f, 0.68f };
            float[] bubbleYs = { 0.56f, 0.56f, 0.44f };
            introBubbleRt.anchorMin = introBubbleRt.anchorMax = new Vector2(bubbleXs[currentIntroIndex], bubbleYs[currentIntroIndex]);
            introBubbleRt.anchoredPosition = Vector2.zero;

            introBubbleText.text = $"\"Chào bạn! Mình tên <b>{s.name}</b>, quê ở <b>{s.hometown}</b>, học ngành <b>{s.major}</b>!\"";
            RefreshTrackerSlots(currentIntroIndex);
            MinigameAudioController.EnsureInstance()?.PlayNpcChatter();
        }

        void RefreshTrackerSlots(int activeIdx)
        {
            for (int i = 0; i < 3; i++)
            {
                bool unlocked = i <= activeIdx || phase == Phase.Quiz || phase == Phase.Result;
                if (unlocked)
                {
                    var s = activeFriends[i];
                    trackerSlotBgs[i].color = i == activeIdx
                        ? new Color(0.18f, 0.52f, 0.28f, 1f)
                        : new Color(0.24f, 0.34f, 0.46f, 1f);
                    trackerSlotTexts[i].text = $"<b>{s.name}</b>\n{s.hometown}";
                }
                else
                {
                    trackerSlotBgs[i].color = new Color(0.20f, 0.26f, 0.34f, 0.95f);
                    trackerSlotTexts[i].text = "?";
                }
            }
        }

        void HandleConfirmMemorized()
        {
            if (phase != Phase.Memorize) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            currentIntroIndex++;
            if (currentIntroIndex >= 3)
                BeginQuizPhase();
            else
                ShowCurrentStudentIntro();
        }

        void BeginQuizPhase()
        {
            phase = Phase.Quiz;
            currentQuizIndex = 0;
            correctCount = 0;
            introBubbleRoot.SetActive(false);
            quizPanel.SetActive(true);
            RefreshTrackerSlots(2);
            BuildQuizQuestions();
            ShowCurrentQuizQuestion();
        }

        void BuildQuizQuestions()
        {
            quizQuestions.Clear();
            // Q1: Ask hometown of Friend 0
            quizQuestions.Add(MakeQuestion(
                $"Bạn <b>{activeFriends[0].name}</b> quê ở đâu?",
                activeFriends[0].hometown,
                CollectDistractors(activeFriends[0].hometown, 1),
                activeFriends[0].name));

            // Q2: Ask major of Friend 1
            quizQuestions.Add(MakeQuestion(
                $"Bạn <b>{activeFriends[1].name}</b> (quê {activeFriends[1].hometown}) học ngành gì?",
                activeFriends[1].major,
                CollectDistractors(activeFriends[1].major, 2),
                activeFriends[1].name));

            // Q3: Ask name of Friend 2
            quizQuestions.Add(MakeQuestion(
                $"Ai quê ở <b>{activeFriends[2].hometown}</b> và học ngành <b>{activeFriends[2].major}</b>?",
                activeFriends[2].name,
                CollectDistractors(activeFriends[2].name, 0),
                activeFriends[2].name));
        }

        static string[] CollectDistractors(string correct, int fieldKind)
        {
            var pool = fieldKind == 1 ? HometownPool : (fieldKind == 2 ? MajorPool : new[] { "Minh", "Lan", "Huy", "Thảo", "Khánh", "Vy", "Phúc", "Nhi" });
            var list = new List<string>(pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != correct) list.Add(pool[i]);
            }
            for (int i = list.Count - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (list[i], list[swap]) = (list[swap], list[i]);
            }
            return list.ToArray();
        }

        static QuizQuestion MakeQuestion(string prompt, string correct, string[] distractors, string friendName)
        {
            var opts = new List<string>(4) { correct };
            for (int i = 0; i < distractors.Length && opts.Count < 4; i++)
                opts.Add(distractors[i]);

            for (int i = opts.Count - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (opts[i], opts[swap]) = (opts[swap], opts[i]);
            }

            return new QuizQuestion
            {
                prompt = prompt,
                options = opts.ToArray(),
                correctIndex = opts.IndexOf(correct),
                friendName = friendName
            };
        }

        void ShowCurrentQuizQuestion()
        {
            var q = quizQuestions[currentQuizIndex];
            if (phaseHudText != null)
                phaseHudText.text = $"Pha 2/2 · Hỏi lại để kết bạn (Câu {currentQuizIndex + 1}/{quizQuestions.Count})";

            quizQuestionText.text = q.prompt;
            quizFeedbackText.text = "Chọn đáp án chính xác [1–4 hoặc Click]:";
            quizFeedbackText.color = UiSkin.TextColor(quizFeedbackText.transform, UiTheme.InkPrimary);

            for (int i = 0; i < 4; i++)
            {
                bool has = i < q.options.Length;
                quizButtons[i].gameObject.SetActive(has);
                quizButtons[i].interactable = true;
                if (has) quizBtnTexts[i].text = $"{i + 1}. {q.options[i]}";
            }
        }

        void SubmitQuizAnswer(int chosenIdx)
        {
            if (phase != Phase.Quiz || waitingAdvance) return;
            var q = quizQuestions[currentQuizIndex];
            for (int i = 0; i < 4; i++) quizButtons[i].interactable = false;

            bool ok = chosenIdx == q.correctIndex;
            if (ok)
            {
                correctCount++;
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                quizFeedbackText.text = $"Chính xác! Đã kết bạn thành công với {q.friendName}!";
                quizFeedbackText.color = new Color(0.12f, 0.50f, 0.22f, 1f);
            }
            else
            {
                MinigameAudioController.EnsureInstance()?.PlayFail();
                quizFeedbackText.text = $"Chưa đúng! Đáp án đúng là: {q.options[q.correctIndex]}";
                quizFeedbackText.color = new Color(0.68f, 0.18f, 0.14f, 1f);
            }

            waitingAdvance = true;
            advanceAt = Time.unscaledTime + 0.95f;
        }

        void AdvanceQuizOrFinish()
        {
            currentQuizIndex++;
            if (currentQuizIndex >= quizQuestions.Count)
                FinishMinigame();
            else
                ShowCurrentQuizQuestion();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            if (phase == Phase.Memorize && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)))
            {
                HandleConfirmMemorized();
                return;
            }

            if (phase == Phase.Quiz)
            {
                if (waitingAdvance && Time.unscaledTime >= advanceAt)
                {
                    waitingAdvance = false;
                    AdvanceQuizOrFinish();
                    return;
                }
                if (!waitingAdvance)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SubmitQuizAnswer(0);
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SubmitQuizAnswer(1);
                    else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SubmitQuizAnswer(2);
                    else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SubmitQuizAnswer(3);
                }
            }
        }

        void FinishMinigame()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            bool won = correctCount >= 2;

            if (won)
            {
                string rank = correctCount == 3 ? "RANK S" : "RANK A";
                Color col = correctCount == 3 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId, $"Kết bạn thành công ({correctCount}/3 câu đúng)!");
                shell.ShowResult(rank, col, "KẾT BẠN MỚI THÀNH CÔNG!",
                    $"Bạn đã nhớ chính xác thông tin <b>{correctCount}/{quizQuestions.Count}</b> bạn mới.\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardFriendlyPoints} Điểm Thân Thiện</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, $"Chỉ nhớ đúng {correctCount}/3 thông tin bạn mới.");
                shell.ShowResult("CHƯA NHỚ KỸ", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA KẾT BẠN ĐƯỢC!",
                    $"Bạn mới trả lời đúng {correctCount}/{quizQuestions.Count} câu.\nChú ý ghi nhớ Tên, Quê quán và Ngành học ở Pha 1 nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            waitingAdvance = false;
            if (shell != null) shell.HideAll();
        }
    }
}
