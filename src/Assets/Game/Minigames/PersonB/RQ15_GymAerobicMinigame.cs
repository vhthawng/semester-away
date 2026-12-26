using System;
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
    /// RQ-15: Nhà Thể Dục KHTN — Aerobic Dancing (Audition Style, Minimal UI).
    /// Đội hình cận cảnh 3 hàng x 5 sinh viên (= 15 người) hướng mặt về màn hình:
    /// - Nhân vật chính ở giữa hàng đầu dùng đúng 1 trong 4 bộ 9 tư thế (8 vũ đạo mới + 1 tư thế hụt nhịp giữ nguyên)
    ///   khớp kiểu tóc/giới tính người chơi đã tạo (Nam tóc cua · Nam tóc mềm · Nữ tóc bob · Nữ tóc dài).
    /// - 14 bạn nhảy xung quanh trộn ngẫu nhiên 16 biến thể từ cả 4 khuôn mặt/kiểu tóc khác nhau.
    /// - Giao diện mũi tên & Beat Bar tối giản, phát trực tiếp Audio/aerobic-bgm.
    /// </summary>
    public sealed class RQ15_GymAerobicMinigame : MinigameBase
    {
        enum Phase { Intro, Dancing, Result }
        Phase phase = Phase.Intro;

        enum Dir { Up = 0, Down = 1, Left = 2, Right = 3 }

        MinigameStageShell shell;

        RectTransform stageRoot;
        RectTransform speakerLeftRt;
        RectTransform speakerRightRt;

        const int Rows = 3;
        const int Cols = 5;
        const int StudentCount = Rows * Cols;
        const int PlayerSlotIndex = 12; // Front row (row 2), center column (col 2)
        const int TotalRounds = 9;
        const int MaxArrows = 7;

        const int PoseCount = 9;
        const int PoseJog = 0;
        const int PoseSquatDown = 1;
        const int PoseFlexCheer = 2;
        const int PosePointUp = 3;
        const int PoseWaveLeft = 4;
        const int PoseSaluteRight = 5;
        const int PoseJazzOpen = 6;
        const int PoseOohFlourish = 7;
        const int PoseMiss = 8; // Preserved off-beat stumble pose

        // 0..3 are the 4 canonical player hairstyle/gender bases; 4..15 are diverse classmate variants across all 4 faces!
        static readonly string[] VariantPrefixes =
        {
            "dance-male",   // 0: HAIR_MALE_SOFT
            "dance-mbuzz",  // 1: HAIR_MALE_BUZZ
            "dance-female", // 2: HAIR_FEMALE_LONG
            "dance-fbob",   // 3: HAIR_FEMALE_BOB
            "dance-m1", "dance-m2", "dance-m3", "dance-m4",
            "dance-mb1", "dance-mb2",
            "dance-f1", "dance-f2", "dance-f3", "dance-f4",
            "dance-fb1", "dance-fb2"
        };

        readonly Sprite[][] variantPoses = new Sprite[16][];
        readonly Image[] dancerImgs = new Image[StudentCount];
        readonly RectTransform[] dancerRts = new RectTransform[StudentCount];
        readonly int[] dancerVariantIdx = new int[StudentCount];

        // Pixel Speech Bubble above player slot
        GameObject playerBubbleGo;
        TextMeshProUGUI playerBubbleTxt;
        float playerBubbleTimer;

        // Minimal clean rhythm UI
        readonly Sprite[] arrowSps = new Sprite[4];
        readonly Image[] arrowSlotBgs = new Image[MaxArrows];
        readonly Image[] arrowGlyphImgs = new Image[MaxArrows];
        readonly RectTransform[] arrowSlotRts = new RectTransform[MaxArrows];

        RectTransform beatPipRt;
        TextMeshProUGUI scoreText;
        TextMeshProUGUI comboText;
        TextMeshProUGUI judgeText;

        const float Bpm = 124f;
        const float BeatSec = 60f / Bpm;
        const float RoundBarDuration = BeatSec * 8f;
        const float SweetSpotNorm = 0.76f;

        AudioSource musicSource;
        AudioClip bgmClip;

        readonly Dir[] currentSeq = new Dir[MaxArrows];
        int currentSeqLen;
        int arrowCursor;
        int roundIndex;
        int totalScore;
        int combo;
        int successRounds;

        float roundTimer;
        bool roundJudged;
        bool playerMissedThisRound;
        int playerFinishPose = PoseJazzOpen;
        float burstTimer;
        float judgeFadeTimer;
        int lastBeatTick = -1;

        System.Random rng;

        public void BuildStage(
            Transform canvasTransform,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyFont,
            TMP_FontAsset bodyBold,
            Sprite modalFrameSp,
            Sprite sectionBoxSp,
            Sprite woodBtnSp,
            Sprite greenBtnSp,
            Sprite roundedSp,
            CharacterAppearanceCatalog catalog,
            Sprite arrowUp = null, Sprite arrowDown = null, Sprite arrowLeft = null, Sprite arrowRight = null)
        {
            for (int v = 0; v < VariantPrefixes.Length; v++)
            {
                variantPoses[v] = new Sprite[PoseCount];
                for (int p = 0; p < PoseCount; p++)
                    variantPoses[v][p] = Resources.Load<Sprite>($"Minigames/Gym/{VariantPrefixes[v]}-{p}");
            }

            arrowSps[0] = arrowUp ?? Resources.Load<Sprite>("Minigames/Gym/aud-arrow-up");
            arrowSps[1] = arrowDown ?? Resources.Load<Sprite>("Minigames/Gym/aud-arrow-down");
            arrowSps[2] = arrowLeft ?? Resources.Load<Sprite>("Minigames/Gym/aud-arrow-left");
            arrowSps[3] = arrowRight ?? Resources.Load<Sprite>("Minigames/Gym/aud-arrow-right");

            shell = MinigameStageShell.Create(
                canvasTransform, "RQ15_GymAerobicStage",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp,
                new Vector2(1120f, 700f));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            var rootGo = new GameObject("AerobicDanceStage", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            stageRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            // 1. TILE-BUILT AEROBIC STUDIO
            var wallSp = Resources.Load<Sprite>("Minigames/Gym/gym-wall-section");
            CreateTiledBand(stageRoot, "StudioWall", wallSp, new Vector2(0f, 0.72f), new Vector2(1f, 1f), new Rect(0f, 0f, 2.2f, 1f), new Color(0.84f, 0.91f, 0.96f, 1f));

            var tealSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-teal");
            CreateTiledBand(stageRoot, "StudioTealBorder", tealSp, new Vector2(0f, 0.65f), new Vector2(1f, 0.725f), new Rect(0f, 0f, 8.5f, 0.8f), new Color(0.11f, 0.61f, 0.50f, 1f));

            var blueSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-blue");
            CreateTiledBand(stageRoot, "StudioBlueFloor", blueSp, new Vector2(0f, 0f), new Vector2(1f, 0.655f), new Rect(0f, 0f, 8.5f, 4.8f), new Color(0.18f, 0.58f, 0.86f, 1f));

            DrawLine(stageRoot, "DanceLineTop", new Vector2(0.05f, 0.648f), new Vector2(0.95f, 0.654f));
            DrawLine(stageRoot, "DanceLineBot", new Vector2(0.05f, 0.215f), new Vector2(0.95f, 0.221f));
            DrawLine(stageRoot, "DanceLineLeft", new Vector2(0.05f, 0.215f), new Vector2(0.055f, 0.654f));
            DrawLine(stageRoot, "DanceLineRight", new Vector2(0.945f, 0.215f), new Vector2(0.95f, 0.654f));

            PlaceProp(stageRoot, "MirrorLeft", "Minigames/Gym/prop-mirror", new Vector2(0.28f, 0.725f), new Vector2(168f, 144f));
            PlaceProp(stageRoot, "MirrorRight", "Minigames/Gym/prop-mirror", new Vector2(0.72f, 0.725f), new Vector2(168f, 144f));
            PlaceProp(stageRoot, "WallScoreboard", "Minigames/Gym/prop-scoreboard", new Vector2(0.50f, 0.76f), new Vector2(114f, 102f));
            speakerLeftRt = PlaceProp(stageRoot, "SpeakerLeft", "Minigames/Gym/prop-speaker-mats", new Vector2(0.10f, 0.66f), new Vector2(106f, 124f));
            speakerRightRt = PlaceProp(stageRoot, "SpeakerRight", "Minigames/Gym/prop-speaker-mats", new Vector2(0.90f, 0.66f), new Vector2(106f, 124f));

            // 2. CLOSE-UP 3x5 DANCING FORMATION (All 15 dancers including Player perform real 8-pose choreography + preserved miss stumble!)
            float[] rowYs = { 0.525f, 0.388f, 0.240f };
            float[] colXs = { 0.17f, 0.335f, 0.50f, 0.665f, 0.83f };
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    Vector2 anchor = new Vector2(colXs[c], rowYs[r]);
                    float sc = r == 0 ? 0.94f : (r == 1 ? 1.00f : 1.08f);

                    var shImg = UiFactory.CreatePanel($"Shadow_{idx}", stageRoot,
                        idx == PlayerSlotIndex ? new Color(1f, 0.90f, 0.34f, 0.68f) : new Color(0.04f, 0.10f, 0.18f, 0.34f),
                        roundedSp, false);
                    shImg.rectTransform.anchorMin = shImg.rectTransform.anchorMax = new Vector2(anchor.x, anchor.y + 0.008f);
                    shImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    shImg.rectTransform.sizeDelta = idx == PlayerSlotIndex ? new Vector2(96f, 24f) : new Vector2(72f, 18f);
                    shImg.raycastTarget = false;

                    var dGo = new GameObject($"Dancer_{idx}", typeof(RectTransform), typeof(Image));
                    dGo.transform.SetParent(stageRoot, false);
                    var dRt = dGo.GetComponent<RectTransform>();
                    dRt.anchorMin = dRt.anchorMax = anchor;
                    dRt.pivot = new Vector2(0.5f, 0f);
                    dRt.sizeDelta = new Vector2(134f * sc, 142f * sc);
                    var dImg = dGo.GetComponent<Image>();
                    dImg.preserveAspect = true;
                    dImg.raycastTarget = false;

                    dancerImgs[idx] = dImg;
                    dancerRts[idx] = dRt;
                }
            }

            // Pixel Speech Bubble above player slot
            playerBubbleGo = new GameObject("PlayerDanceBubble", typeof(RectTransform), typeof(Image));
            playerBubbleGo.transform.SetParent(dancerRts[PlayerSlotIndex], false);
            var pbRt = playerBubbleGo.GetComponent<RectTransform>();
            pbRt.anchorMin = pbRt.anchorMax = new Vector2(0.5f, 1.01f);
            pbRt.pivot = new Vector2(0.5f, 0f);
            pbRt.sizeDelta = new Vector2(148f, 44f);
            var pbImg = playerBubbleGo.GetComponent<Image>();
            pbImg.sprite = UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp;
            pbImg.color = Color.white;
            playerBubbleTxt = UiFactory.CreateText("BubbleTxt", playerBubbleGo.transform, "",
                bodyBold, 13f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            playerBubbleTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.30f);
            playerBubbleTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.90f);
            playerBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            playerBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            playerBubbleGo.SetActive(false);

            // 3. Minimal Top Score & Combo Pill
            var topPill = UiFactory.CreatePanel("TopScorePill", stageRoot, new Color(0.08f, 0.13f, 0.20f, 0.82f), roundedSp, false);
            topPill.rectTransform.anchorMin = new Vector2(0.36f, 0.92f);
            topPill.rectTransform.anchorMax = new Vector2(0.64f, 0.975f);
            topPill.rectTransform.offsetMin = Vector2.zero;
            topPill.rectTransform.offsetMax = Vector2.zero;

            scoreText = UiFactory.CreateText("ScoreText", topPill.transform, "0 Đ · 1/9",
                displayBold, 15.5f, UiTheme.BannerGold, TextAlignmentOptions.Left);
            scoreText.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            scoreText.rectTransform.anchorMax = new Vector2(0.65f, 1f);
            scoreText.rectTransform.offsetMin = Vector2.zero;
            scoreText.rectTransform.offsetMax = Vector2.zero;

            comboText = UiFactory.CreateText("ComboText", topPill.transform, "",
                displayBold, 15.5f, new Color(0.44f, 0.96f, 0.62f, 1f), TextAlignmentOptions.Right);
            comboText.rectTransform.anchorMin = new Vector2(0.65f, 0f);
            comboText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            comboText.rectTransform.offsetMin = Vector2.zero;
            comboText.rectTransform.offsetMax = Vector2.zero;

            judgeText = UiFactory.CreateText("JudgeText", stageRoot, "",
                displayBold, 30f, Color.white, TextAlignmentOptions.Center);
            judgeText.rectTransform.anchorMin = new Vector2(0.28f, 0.81f);
            judgeText.rectTransform.anchorMax = new Vector2(0.72f, 0.895f);
            judgeText.rectTransform.offsetMin = Vector2.zero;
            judgeText.rectTransform.offsetMax = Vector2.zero;
            judgeText.raycastTarget = false;

            // 4. MINIMAL CLEAN RHYTHM DOCK
            var dock = UiFactory.CreatePanel("MinimalRhythmDock", stageRoot, new Color(0.07f, 0.11f, 0.17f, 0.86f), roundedSp, false);
            dock.rectTransform.anchorMin = new Vector2(0.18f, 0.02f);
            dock.rectTransform.anchorMax = new Vector2(0.82f, 0.19f);
            dock.rectTransform.offsetMin = Vector2.zero;
            dock.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < MaxArrows; i++)
            {
                var slotBg = UiFactory.CreatePanel($"ArrowTile_{i}", dock.transform, new Color(0.15f, 0.21f, 0.30f, 0.95f), roundedSp, false);
                var sRt = slotBg.rectTransform;
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.sizeDelta = new Vector2(46f, 46f);
                slotBg.raycastTarget = false;

                var gGo = new GameObject($"ArrowGlyph_{i}", typeof(RectTransform), typeof(Image));
                gGo.transform.SetParent(slotBg.transform, false);
                var gRt = gGo.GetComponent<RectTransform>();
                UiFactory.StretchFill(gRt, 7f, 7f, 7f, 7f);
                var gImg = gGo.GetComponent<Image>();
                gImg.preserveAspect = true;
                gImg.raycastTarget = false;

                arrowSlotBgs[i] = slotBg;
                arrowGlyphImgs[i] = gImg;
                arrowSlotRts[i] = sRt;
            }

            var track = UiFactory.CreatePanel("MinimalBeatTrack", dock.transform, new Color(0.16f, 0.22f, 0.30f, 0.95f), roundedSp, false);
            track.rectTransform.anchorMin = new Vector2(0.08f, 0.14f);
            track.rectTransform.anchorMax = new Vector2(0.92f, 0.32f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            var hitZone = UiFactory.CreatePanel("HitZone", track.transform, new Color(0.24f, 0.80f, 0.44f, 0.90f), roundedSp, false);
            hitZone.rectTransform.anchorMin = new Vector2(SweetSpotNorm - 0.048f, 0.08f);
            hitZone.rectTransform.anchorMax = new Vector2(SweetSpotNorm + 0.048f, 0.92f);
            hitZone.rectTransform.offsetMin = Vector2.zero;
            hitZone.rectTransform.offsetMax = Vector2.zero;

            var spTxt = UiFactory.CreateText("SpaceHint", hitZone.transform, "SPACE",
                bodyBold, 10f, new Color(0.04f, 0.12f, 0.06f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(spTxt.rectTransform);

            var pipGo = new GameObject("BeatPip", typeof(RectTransform), typeof(Image));
            pipGo.transform.SetParent(track.transform, false);
            beatPipRt = pipGo.GetComponent<RectTransform>();
            beatPipRt.anchorMin = beatPipRt.anchorMax = new Vector2(0.02f, 0.5f);
            beatPipRt.pivot = new Vector2(0.5f, 0.5f);
            beatPipRt.sizeDelta = new Vector2(20f, 20f);
            var pipImg = pipGo.GetComponent<Image>();
            pipImg.sprite = roundedSp;
            pipImg.color = new Color(1f, 0.96f, 0.82f, 1f);

            var closeBtn = UiFactory.CreateCozyButton("BtnExitAerobic", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.1f, true);
            var clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.91f, 0.92f);
            clRt.anchorMax = new Vector2(0.985f, 0.975f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;
            closeBtn.onClick.AddListener(CancelMinigame);

            bgmClip = Resources.Load<AudioClip>("Audio/aerobic-bgm") ?? BuildFallbackBeatClip();
            shell.HideAll();
        }

        static void CreateTiledBand(Transform parent, string name, Sprite sp, Vector2 aMin, Vector2 aMax, Rect uvRect, Color fallbackCol)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var raw = go.GetComponent<RawImage>();
            if (sp != null) { raw.texture = sp.texture; raw.uvRect = uvRect; raw.color = Color.white; }
            else { raw.color = fallbackCol; }
            raw.raycastTarget = false;
        }

        static void DrawLine(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            var img = UiFactory.CreatePanel(name, parent, new Color(0.97f, 0.99f, 1f, 0.78f), null, false);
            img.rectTransform.anchorMin = aMin;
            img.rectTransform.anchorMax = aMax;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            img.raycastTarget = false;
        }

        static RectTransform PlaceProp(Transform parent, string name, string resPath, Vector2 anchor, Vector2 size)
        {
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
            return rt;
        }

        AudioClip BuildFallbackBeatClip()
        {
            const int sr = 22050;
            int totalSamples = Mathf.RoundToInt(sr * BeatSec * 4f);
            float[] data = new float[totalSamples];
            int beatSamples = totalSamples / 4;
            float[] notes = { 261.63f, 329.63f, 392.00f, 523.25f };
            for (int i = 0; i < totalSamples; i++)
            {
                int beatIdx = Mathf.Min(3, i / beatSamples);
                float bt = (i % beatSamples) / (float)sr;
                float kick = Mathf.Sin(2f * Mathf.PI * (135f * Mathf.Exp(-bt * 16f) + 46f) * bt) * Mathf.Exp(-bt * 24f) * 0.42f;
                float synth = Mathf.Sin(2f * Mathf.PI * notes[beatIdx] * bt) * Mathf.Exp(-bt * 7.5f) * 0.16f;
                data[i] = Mathf.Clamp(kick + synth, -0.85f, 0.85f);
            }
            var clip = AudioClip.Create("AerobicFallbackBeat", totalSamples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static int ResolvePlayerDanceVariant()
        {
            var profile = GameSession.Instance?.CurrentSlot?.profile;
            if (profile == null) return 1; // Default buzz-cut KHTN
            if (profile.gender == GenderId.Female)
                return profile.hairId == GameIds.HAIR_FEMALE_BOB ? 3 : 2;
            return profile.hairId == GameIds.HAIR_MALE_BUZZ ? 1 : 0;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            rng = new System.Random(Guid.NewGuid().GetHashCode());

            // Player gets exact matching 9-pose (8 dance + 1 miss) character for their hairstyle & gender!
            int playerVar = ResolvePlayerDanceVariant();
            dancerVariantIdx[PlayerSlotIndex] = playerVar;

            // Shuffle all 15 other diverse variants (spanning all 4 faces/hairstyles) for the 14 classmates
            int[] pool = new int[VariantPrefixes.Length - 1];
            int pIdx = 0;
            for (int v = 0; v < VariantPrefixes.Length; v++)
                if (v != playerVar) pool[pIdx++] = v;
            for (int i = pool.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            int cursor = 0;
            for (int i = 0; i < StudentCount; i++)
            {
                if (i != PlayerSlotIndex)
                    dancerVariantIdx[i] = pool[cursor++];
                SetDancerPose(i, 0);
                if (dancerRts[i] != null) dancerRts[i].anchoredPosition = Vector2.zero;
            }

            roundIndex = 0;
            totalScore = 0;
            combo = 0;
            successRounds = 0;
            lastBeatTick = -1;
            if (playerBubbleGo != null) playerBubbleGo.SetActive(false);
            phase = Phase.Intro;

            shell.ShowIntro(
                "AEROBIC DANCING · 9 TỔ HỢP",
                "• Bấm hết <b>chuỗi mũi tên</b> (WASD hoặc phím Mũi tên)\n" +
                "• Nhấn <b>Space</b> đúng lúc bi chạm vùng xanh lá\n" +
                "• Đạt từ <b>650 điểm</b> để hoàn thành bài nhảy",
                BeginDancing);
        }

        void SetDancerPose(int idx, int poseIdx)
        {
            if (dancerImgs[idx] == null) return;
            var bank = variantPoses[Mathf.Clamp(dancerVariantIdx[idx], 0, VariantPrefixes.Length - 1)];
            var sp = bank != null ? bank[Mathf.Clamp(poseIdx, 0, PoseCount - 1)] : null;
            if (sp != null) dancerImgs[idx].sprite = sp;
        }

        static int PoseForDir(Dir dir)
        {
            switch (dir)
            {
                case Dir.Up: return PosePointUp;
                case Dir.Down: return PoseSquatDown;
                case Dir.Left: return PoseWaveLeft;
                case Dir.Right: return PoseSaluteRight;
                default: return PoseJog;
            }
        }

        void ShowPlayerBubble(string text, Color textColor, float duration)
        {
            if (playerBubbleGo == null || playerBubbleTxt == null) return;
            playerBubbleTxt.text = text;
            playerBubbleTxt.color = textColor;
            playerBubbleGo.SetActive(true);
            playerBubbleTimer = duration;
        }

        void BeginDancing()
        {
            shell.HideIntro();
            phase = Phase.Dancing;
            StartMusicLoop();
            BeginNextRound();
        }

        void StartMusicLoop()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.volume = 0.65f;
            }
            if (bgmClip != null)
            {
                musicSource.clip = bgmClip;
                musicSource.Play();
            }
        }

        void StopMusicLoop()
        {
            if (musicSource != null && musicSource.isPlaying)
                musicSource.Stop();
        }

        void BeginNextRound()
        {
            currentSeqLen = Mathf.Clamp(3 + (roundIndex / 2), 3, MaxArrows);
            for (int i = 0; i < currentSeqLen; i++)
                currentSeq[i] = (Dir)rng.Next(0, 4);

            arrowCursor = 0;
            roundTimer = 0f;
            roundJudged = false;
            playerMissedThisRound = false;
            RefreshHud();
            LayoutArrows();
        }

        void LayoutArrows()
        {
            float spacing = 0.11f;
            float startX = 0.5f - (currentSeqLen - 1) * spacing * 0.5f;
            for (int i = 0; i < MaxArrows; i++)
            {
                bool active = i < currentSeqLen;
                arrowSlotBgs[i].gameObject.SetActive(active);
                if (!active) continue;

                arrowSlotRts[i].anchorMin = arrowSlotRts[i].anchorMax = new Vector2(startX + i * spacing, 0.68f);
                arrowSlotRts[i].anchoredPosition = Vector2.zero;
                int d = (int)currentSeq[i];
                if (arrowSps[d] != null) arrowGlyphImgs[i].sprite = arrowSps[d];

                if (i < arrowCursor)
                {
                    arrowSlotBgs[i].color = new Color(0.16f, 0.58f, 0.30f, 0.96f);
                    arrowGlyphImgs[i].color = new Color(0.86f, 1f, 0.90f, 1f);
                    arrowSlotRts[i].localScale = Vector3.one * 0.94f;
                }
                else if (i == arrowCursor)
                {
                    arrowSlotBgs[i].color = new Color(0.88f, 0.68f, 0.18f, 0.98f);
                    arrowGlyphImgs[i].color = Color.white;
                    arrowSlotRts[i].localScale = Vector3.one * 1.12f;
                }
                else
                {
                    arrowSlotBgs[i].color = new Color(0.18f, 0.25f, 0.34f, 0.92f);
                    arrowGlyphImgs[i].color = new Color(0.88f, 0.93f, 0.98f, 0.90f);
                    arrowSlotRts[i].localScale = Vector3.one * 0.95f;
                }
            }
        }

        void RefreshHud()
        {
            if (scoreText != null)
                scoreText.text = $"{totalScore} Đ · {Mathf.Min(roundIndex + 1, TotalRounds)}/{TotalRounds}";
            if (comboText != null)
                comboText.text = combo >= 2 ? $"COMBO x{combo}" : "";
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (phase != Phase.Dancing) return;

            float dt = Time.unscaledDeltaTime;
            roundTimer += dt;
            float norm = Mathf.Clamp01(roundTimer / RoundBarDuration);

            if (beatPipRt != null)
                beatPipRt.anchorMin = beatPipRt.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, norm), 0.5f);

            int beatTick = Mathf.FloorToInt(roundTimer / BeatSec);
            if (beatTick != lastBeatTick)
            {
                lastBeatTick = beatTick;
                AnimateDanceFormationOnBeat(beatTick);
            }

            float beatFrac = (roundTimer % BeatSec) / BeatSec;
            float beatImpulse = Mathf.Exp(-beatFrac * 8.5f);
            float spkScale = 1f + beatImpulse * 0.08f;
            if (speakerLeftRt != null) speakerLeftRt.localScale = Vector3.one * spkScale;
            if (speakerRightRt != null) speakerRightRt.localScale = Vector3.one * spkScale;

            for (int i = 0; i < StudentCount; i++)
            {
                if (dancerRts[i] == null) continue;
                if (i == PlayerSlotIndex && playerMissedThisRound)
                    dancerRts[i].anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 28f) * 3f, 0f);
                else
                    dancerRts[i].anchoredPosition = new Vector2(0f, (burstTimer > 0f ? 22f : 11f) * beatImpulse);
            }

            if (burstTimer > 0f) burstTimer = Mathf.Max(0f, burstTimer - dt);
            if (playerBubbleTimer > 0f)
            {
                playerBubbleTimer -= dt;
                if (playerBubbleTimer <= 0f && playerBubbleGo != null) playerBubbleGo.SetActive(false);
            }
            if (judgeFadeTimer > 0f)
            {
                judgeFadeTimer = Mathf.Max(0f, judgeFadeTimer - dt);
                if (judgeText != null)
                {
                    var c = judgeText.color;
                    c.a = Mathf.Clamp01(judgeFadeTimer * 2.5f);
                    judgeText.color = c;
                }
            }

            if (!roundJudged)
            {
                HandleDanceInput(norm);
                if (norm > SweetSpotNorm + 0.11f)
                    JudgeRound("MISS!", new Color(1f, 0.42f, 0.38f, 1f), 0, false);
            }

            if (roundTimer >= RoundBarDuration)
            {
                roundIndex++;
                if (roundIndex >= TotalRounds) FinishAerobic();
                else BeginNextRound();
            }
        }

        void HandleDanceInput(float norm)
        {
            if (arrowCursor < currentSeqLen)
            {
                Dir? pressed = null;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) pressed = Dir.Up;
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) pressed = Dir.Down;
                else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) pressed = Dir.Left;
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) pressed = Dir.Right;

                if (pressed.HasValue)
                {
                    if (pressed.Value == currentSeq[arrowCursor])
                    {
                        arrowCursor++;
                        MinigameAudioController.EnsureInstance()?.PlayClick();
                        SetDancerPose(PlayerSlotIndex, PoseForDir(pressed.Value));
                        LayoutArrows();
                    }
                    else
                    {
                        arrowCursor = 0;
                        MinigameAudioController.EnsureInstance()?.PlayFail();
                        SetDancerPose(PlayerSlotIndex, PoseMiss);
                        LayoutArrows();
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (arrowCursor < currentSeqLen)
                {
                    JudgeRound("CHƯA ĐỦ MŨI TÊN!", new Color(1f, 0.56f, 0.38f, 1f), 0, false);
                    return;
                }

                float errSec = Mathf.Abs(norm - SweetSpotNorm) * RoundBarDuration;
                if (errSec <= 0.11f)
                    JudgeRound("PERFECT!!", new Color(1f, 0.90f, 0.24f, 1f), 150, true);
                else if (errSec <= 0.21f)
                    JudgeRound("GREAT!", new Color(0.36f, 1f, 0.56f, 1f), 110, true);
                else if (errSec <= 0.34f)
                    JudgeRound("COOL", new Color(0.45f, 0.86f, 1f, 1f), 75, true);
                else
                    JudgeRound("MISS!", new Color(1f, 0.42f, 0.38f, 1f), 0, false);
            }
        }

        static readonly int[] ChoreoCycle =
        {
            PoseJog, PoseWaveLeft, PoseSaluteRight, PoseSquatDown,
            PoseFlexCheer, PosePointUp, PoseOohFlourish, PoseJazzOpen
        };

        void AnimateDanceFormationOnBeat(int beatTick)
        {
            int choreoPose = ChoreoCycle[(beatTick + roundIndex) % ChoreoCycle.Length];
            for (int i = 0; i < StudentCount; i++)
            {
                if (i == PlayerSlotIndex)
                {
                    if (playerMissedThisRound) SetDancerPose(i, PoseMiss);
                    else if (roundJudged) SetDancerPose(i, burstTimer > 0f ? playerFinishPose : choreoPose);
                    else if (arrowCursor == 0) SetDancerPose(i, (beatTick % 2 == 0) ? PoseJog : choreoPose);
                }
                else
                {
                    SetDancerPose(i, choreoPose);
                }
            }
        }

        void JudgeRound(string label, Color col, int basePts, bool ok)
        {
            roundJudged = true;
            playerMissedThisRound = !ok;
            judgeFadeTimer = 0.95f;

            if (judgeText != null)
            {
                judgeText.text = label;
                judgeText.color = col;
            }

            if (ok)
            {
                combo++;
                successRounds++;
                totalScore += basePts + Mathf.Min(60, (combo - 1) * 15);
                burstTimer = 0.55f;
                playerFinishPose = basePts >= 150 ? PoseJazzOpen : (basePts >= 110 ? PoseFlexCheer : PoseOohFlourish);
                SetDancerPose(PlayerSlotIndex, playerFinishPose);
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                if (combo >= 3)
                    ShowPlayerBubble($"Combo x{combo}!", new Color(0.12f, 0.50f, 0.22f, 1f), 0.90f);
            }
            else
            {
                combo = 0;
                SetDancerPose(PlayerSlotIndex, PoseMiss);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowPlayerBubble("Ối lệch nhịp!", new Color(0.75f, 0.16f, 0.14f, 1f), 1.0f);
            }
            RefreshHud();
        }

        void FinishAerobic()
        {
            StopMusicLoop();
            phase = Phase.Result;
            var q = ActiveQuest;
            bool won = totalScore >= 650;
            HocKyDauTien.Game.FinalExam.FinalExamManager.ReportGymScore(q.questId, totalScore >= 1100, $"{totalScore} điểm (Rank S) Aerobic");

            if (won)
            {
                int bonusCoins = totalScore >= 1100 ? 25 : 0;
                var result = MinigameResult.Success(q.questId,
                    $"Hoàn thành Aerobic ({totalScore} điểm · {successRounds}/{TotalRounds} tổ hợp)! +{q.rewardCoins + bonusCoins} Xu",
                    bonusCoins: bonusCoins);

                shell.ShowResult(totalScore >= 1100 ? "RANK S" : "THẮNG!", new Color(0.16f, 0.58f, 0.28f, 1f),
                    $"AEROBIC · {totalScore} ĐIỂM",
                    $"Đúng nhịp: <b>{successRounds}/{TotalRounds}</b> tổ hợp\nThưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · <b>+{q.rewardSanity:0} Tinh thần</b> · <b>+{q.rewardStamina:0} Thể lực</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Success(q.questId,
                    $"Tập Aerobic ({totalScore} điểm) — Khởi động (+25 Xu, +6 Tinh thần)",
                    bonusCoins: -Mathf.Max(0, q.rewardCoins - 25),
                    bonusSanity: -Mathf.Max(0f, q.rewardSanity - 6f));

                shell.ShowResult("HOÀN THÀNH", new Color(0.64f, 0.42f, 0.14f, 1f),
                    $"ĐẠT {totalScore} / 650 ĐIỂM",
                    $"Cần từ <b>650 điểm</b> để nhận trọn thưởng.\nKhởi động: <b>+25 Xu</b> · <b>+6 Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            StopMusicLoop();
            phase = Phase.Intro;
            if (playerBubbleGo != null) playerBubbleGo.SetActive(false);
            if (shell != null) shell.HideAll();
        }
    }
}
