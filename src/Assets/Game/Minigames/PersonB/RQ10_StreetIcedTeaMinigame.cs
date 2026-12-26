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
    /// RQ-10: Quán Trà Đá Vỉa Hè — Cutscene điện ảnh tự chạy (~20s, Full-Bleed Minimal 1120x700).
    /// Luồng: Nhân vật đi bộ vào góc quán chiều tà → cô chủ quán chào hỏi → ngồi ghế nhựa đỏ →
    /// luân phiên ngồi nghỉ ↔ nhấp ngụm trà (player-seated / player-sipping khớp ngoại hình) kèm
    /// 4 thinking bubble suy tư ngẫu nhiên trong 5 kịch bản → đứng dậy nhẹ nhõm rời quán hồi Tinh thần.
    /// </summary>
    public sealed class RQ10_StreetIcedTeaMinigame : MinigameBase
    {
        const float StageW = 1120f;
        const float StageH = 700f;

        const float WalkLeftX = -515f;
        const float CartStopX = -115f;
        const float StoolSitX = 82f;
        const float ExitRightX = 530f;
        const float SidewalkY = -212f;
        const float RoadLaneY = -306f;

        // Cutscene timeline milestones
        const float Act1WalkEndTime = 2.35f;
        const float Act1ArriveCartTime = 3.15f;
        const float Act2ReachStoolTime = 4.55f;
        const float Act3EndSitTime = 17.35f;
        const float Act4EndExitTime = 20.65f;

        static readonly string[][] MonologueSets =
        {
            new[]
            {
                "Giải tích tuần này trượt dốc quá...",
                "Thôi, thở một ngụm trà đá đã.",
                "Chắc ai mới lên đại học cũng từng ngợp vậy.",
                "Làm lại từ từ, kiểu gì cũng qua!"
            },
            new[]
            {
                "Chiều nay trời mát giống ngoài quê ghê.",
                "Tự dưng thèm tô bún mẹ nấu...",
                "Uống hết ly này rồi gọi điện về nhà.",
                "Cố gắng vì ba mẹ tin mình mà!"
            },
            new[]
            {
                "Tháng này tiền trọ vừa tới hạn...",
                "May còn kiếm thêm được chút ở KHTN.",
                "Ngồi vỉa hè năm ngàn mà thấy bình yên lạ.",
                "Ổn áp hơn rồi, đi tiếp thôi!"
            },
            new[]
            {
                "Lên đây tưởng một mình sẽ buồn lắm.",
                "Hóa ra bạn cùng lớp với cô trọ dễ thương ghê.",
                "Mỗi ngày quen thêm một góc ở Thủ Đức.",
                "Sài Gòn cũng dần thành nhà rồi!"
            },
            new[]
            {
                "Đầu óc nãy giờ căng như dây đàn...",
                "Vị trà tắc chua ngọt giải nhiệt thiệt chứ.",
                "Không cần chạy nhanh, miễn đừng bỏ cuộc.",
                "Nạp lại tinh thần rồi!"
            }
        };

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        RectTransform stageRoot;
        RectTransform walkingPlayerRt;
        Image walkingPlayerImg;

        Image backdropImg;
        Image warmOverlayImg;
        Sprite backdropNightSp;
        Sprite backdropDaySp;

        Image seatedPlayerImg;
        RectTransform seatedPlayerRt;
        Image ambientGuestImg;
        Image ownerImg;
        RectTransform ownerRt;

        // Centered pixel bubbles
        GameObject ownerBubbleGo;
        TextMeshProUGUI ownerBubbleTxt;
        GameObject thinkBubbleGo;
        RectTransform thinkBubbleRt;
        TextMeshProUGUI thinkBubbleTxt;

        readonly Sprite[] playerSeatedVariants = new Sprite[4];
        readonly Sprite[] playerSippingVariants = new Sprite[4];
        readonly Sprite[,] playerWalkFrames = new Sprite[4, 4];

        int activeVariantIdx;
        int activeScriptIdx = -1;
        int lastScriptIdx = -1;

        float elapsed;
        bool playing;
        bool playerSeated;
        bool waitingDone;
        int shownStepIndex = -1;

        public bool IsPatrolAlertActive => false;
        public bool IsPlayerSeated => playerSeated;
        public bool HasVisiblePeople =>
            walkingPlayerImg != null && ownerImg != null && ownerImg.sprite != null
            && playerSeatedVariants[0] != null && playerWalkFrames[0, 0] != null;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite icedTeaSp,
            CharacterAppearanceCatalog catalog = null,
            Sprite busShelterSp = null, Sprite busVehicleSp = null, Sprite drinkCartSp = null,
            Sprite cafeTableSp = null, Sprite dormBuildingSp = null, Sprite sidewalkTileSp = null,
            Sprite streetBackdropSp = null, Sprite kumquatTeaSp = null, Sprite sunflowerSeedsSp = null,
            Sprite slotNormalSp = null, Sprite slotSelectedSp = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            for (int i = 0; i < 4; i++)
            {
                playerSeatedVariants[i] = Resources.Load<Sprite>($"Minigames/SidewalkCafe/player-seated-{i}");
                playerSippingVariants[i] = Resources.Load<Sprite>($"Minigames/SidewalkCafe/player-sipping-{i}");
                for (int f = 0; f < 4; f++)
                    playerWalkFrames[i, f] = Resources.Load<Sprite>($"Minigames/SidewalkCafe/player-walk-{i}-f{f}");
            }
            backdropNightSp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-backdrop") ?? streetBackdropSp;
            backdropDaySp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-backdrop-day");

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ10_StreetIcedTea",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.StageBackground.color = new Color(0.06f, 0.05f, 0.08f, 1f);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            var rootGo = new GameObject("CafeCutsceneRoot", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            stageRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            // 1. Scenic Saigon sidewalk backdrop (auto switches Day vs Dusk/Night by SaveSlotData.CurrentShift)
            backdropImg = UiFactory.CreatePanel("CafeBackdrop", stageRoot, Color.white, backdropNightSp, false);
            backdropImg.preserveAspect = false;
            backdropImg.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            backdropImg.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            backdropImg.rectTransform.offsetMin = Vector2.zero;
            backdropImg.rectTransform.offsetMax = Vector2.zero;

            // Subtle atmosphere tint (warm golden-hour for night/dusk, clear for daytime)
            warmOverlayImg = UiFactory.CreatePanel("WarmAtmosphere", stageRoot, new Color(1f, 0.72f, 0.36f, 0.06f), null, false);
            UiFactory.StretchFill(warmOverlayImg.rectTransform);

            // 2. Drink Cart & Friendly Owner on left sidewalk
            var cartSp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-cart") ?? drinkCartSp;
            if (cartSp != null)
            {
                var cartImg = UiFactory.CreatePanel("CafeCart", stageRoot, Color.white, cartSp, false);
                cartImg.preserveAspect = true;
                var rt = cartImg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(-335f, SidewalkY);
                rt.sizeDelta = new Vector2(164f, 178f);
            }

            var ownerSp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-owner");
            ownerImg = UiFactory.CreatePanel("CafeOwner", stageRoot, ownerSp != null ? Color.white : Color.clear, ownerSp, false);
            ownerImg.preserveAspect = true;
            ownerRt = ownerImg.rectTransform;
            ownerRt.anchorMin = ownerRt.anchorMax = new Vector2(0.5f, 0.5f);
            ownerRt.pivot = new Vector2(0.5f, 0f);
            ownerRt.anchoredPosition = new Vector2(-230f, SidewalkY);
            ownerRt.sizeDelta = new Vector2(114f, 140f);

            // 3. Center & Right Seating Sets (low Saigon plastic stool proportioned to match thigh height so shoes plant flat on sidewalk!)
            var stoolSp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-stool");
            var tableSp = Resources.Load<Sprite>("Minigames/SidewalkCafe/cafe-table") ?? cafeTableSp;

            if (stoolSp != null)
            {
                var centerStool = UiFactory.CreatePanel("CenterStool", stageRoot, Color.white, stoolSp, false);
                centerStool.preserveAspect = true;
                var rt = centerStool.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(StoolSitX - 18f, SidewalkY - 2f);
                rt.sizeDelta = new Vector2(56f, 46f);
            }

            // Right ambient customer table + guest
            if (stoolSp != null)
            {
                var rightStool = UiFactory.CreatePanel("RightStool", stageRoot, Color.white, stoolSp, false);
                rightStool.preserveAspect = true;
                var rt = rightStool.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(302f, SidewalkY - 2f);
                rt.sizeDelta = new Vector2(56f, 46f);
            }

            ambientGuestImg = UiFactory.CreatePanel("AmbientCustomer", stageRoot, Color.white, playerSeatedVariants[2], false);
            ambientGuestImg.preserveAspect = true;
            var agRt = ambientGuestImg.rectTransform;
            agRt.anchorMin = agRt.anchorMax = new Vector2(0.5f, 0.5f);
            agRt.pivot = new Vector2(0.5f, 0f);
            agRt.anchoredPosition = new Vector2(320f, SidewalkY - 4f);
            agRt.sizeDelta = new Vector2(134f, 150f);
            if (playerSeatedVariants[2] == null) ambientGuestImg.gameObject.SetActive(false);

            if (tableSp != null)
            {
                var rightTable = UiFactory.CreatePanel("RightTable", stageRoot, Color.white, tableSp, false);
                rightTable.preserveAspect = true;
                var rt = rightTable.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(416f, SidewalkY - 6f);
                rt.sizeDelta = new Vector2(130f, 104f);
            }

            // Center table placed cleanly beside sitter's knees so shoes & stool sit naturally on the sidewalk
            if (tableSp != null)
            {
                var centerTable = UiFactory.CreatePanel("CenterTable", stageRoot, Color.white, tableSp, false);
                centerTable.preserveAspect = true;
                var rt = centerTable.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(StoolSitX + 96f, SidewalkY - 6f);
                rt.sizeDelta = new Vector2(130f, 104f);
            }

            // 4. Player Actors (Matching hi-bit side-view walk cycle + Seated/Sipping hero aligned cleanly on CenterStool)
            walkingPlayerImg = UiFactory.CreatePanel("CutsceneWalkPlayer", stageRoot, Color.white, playerWalkFrames[0, 0], false);
            walkingPlayerImg.preserveAspect = true;
            walkingPlayerRt = walkingPlayerImg.rectTransform;
            walkingPlayerRt.anchorMin = walkingPlayerRt.anchorMax = new Vector2(0.5f, 0.5f);
            walkingPlayerRt.pivot = new Vector2(0.5f, 0f);
            walkingPlayerRt.anchoredPosition = new Vector2(WalkLeftX, SidewalkY - 4f);
            walkingPlayerRt.sizeDelta = new Vector2(136f, 152f);

            seatedPlayerImg = UiFactory.CreatePanel("SeatedCutscenePlayer", stageRoot, Color.white, null, false);
            seatedPlayerImg.preserveAspect = true;
            seatedPlayerRt = seatedPlayerImg.rectTransform;
            seatedPlayerRt.anchorMin = seatedPlayerRt.anchorMax = new Vector2(0.5f, 0.5f);
            seatedPlayerRt.pivot = new Vector2(0.5f, 0f);
            seatedPlayerRt.anchoredPosition = new Vector2(StoolSitX, SidewalkY - 4f);
            seatedPlayerRt.sizeDelta = new Vector2(136f, 152f);
            seatedPlayerImg.gameObject.SetActive(false);

            // 6. Cinema Letterbox Bars + Subtle Bottom Skip / Esc Controls
            var topBar = UiFactory.CreatePanel("CinemaBarTop", stageRoot, new Color(0.05f, 0.04f, 0.06f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.94f);
            topBar.rectTransform.anchorMax = Vector2.one;
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            var botBar = UiFactory.CreatePanel("CinemaBarBot", stageRoot, new Color(0.05f, 0.04f, 0.06f, 1f), null, false);
            botBar.rectTransform.anchorMin = Vector2.zero;
            botBar.rectTransform.anchorMax = new Vector2(1f, 0.06f);
            botBar.rectTransform.offsetMin = Vector2.zero;
            botBar.rectTransform.offsetMax = Vector2.zero;

            var titleTag = UiFactory.CreateText("SceneCaption", botBar.transform, "Góc trà đá vỉa hè · Thủ Đức",
                bodyFont, 13f, new Color(0.84f, 0.78f, 0.70f, 0.88f), TextAlignmentOptions.MidlineLeft);
            titleTag.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            titleTag.rectTransform.anchorMax = new Vector2(0.60f, 1f);
            titleTag.rectTransform.offsetMin = Vector2.zero;
            titleTag.rectTransform.offsetMax = Vector2.zero;

            var skipBtn = UiFactory.CreateCozyButton("BtnSkipCutscene", stageRoot, "[Space] Bỏ qua",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 12.5f, 1.3f, true);
            var skRt = skipBtn.GetComponent<RectTransform>();
            skRt.anchorMin = skRt.anchorMax = skRt.pivot = new Vector2(1f, 0f);
            skRt.anchoredPosition = new Vector2(-84f, 6f);
            skRt.sizeDelta = new Vector2(148f, 30f);
            skipBtn.onClick.AddListener(FinishCutscene);

            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 12.5f, 1.3f, true);
            var eRt = escBtn.GetComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = eRt.pivot = new Vector2(1f, 0f);
            eRt.anchoredPosition = new Vector2(-12f, 6f);
            eRt.sizeDelta = new Vector2(62f, 30f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });

            // 7. Centered Pixel Speech / Thinking Bubbles (rendered last on stageRoot above bars/actors)
            CreateCenteredBubble(stageRoot, "OwnerBubble", new Vector2(238f, 62f), bodyBold, out ownerBubbleGo, out _, out ownerBubbleTxt);
            ownerBubbleGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-230f, SidewalkY + 144f);

            CreateCenteredBubble(stageRoot, "ThinkBubble", new Vector2(268f, 68f), bodyBold, out thinkBubbleGo, out thinkBubbleRt, out thinkBubbleTxt);
        }

        static void CreateCenteredBubble(Transform parent, string name, Vector2 size, TMP_FontAsset font,
            out GameObject rootGo, out RectTransform rt, out TextMeshProUGUI txt)
        {
            var img = UiFactory.CreatePanel(name, parent, Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite, false);
            rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = size;

            txt = UiFactory.CreateText("BubbleTxt", img.transform, "", font, 12.5f,
                UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            txt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            txt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 9.5f;
            txt.fontSizeMax = 13f;

            rootGo = img.gameObject;
            rootGo.SetActive(false);
        }

        int ResolvePlayerVariantIndex()
        {
            var profile = GameSession.HasInstance ? GameSession.Instance.CurrentSlot?.profile : null;
            if (profile == null) return 0;
            if (profile.gender == GenderId.Female)
                return profile.hairId == GameIds.HAIR_FEMALE_BOB ? 3 : 2;
            return profile.hairId == GameIds.HAIR_MALE_BUZZ ? 1 : 0;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            shell?.HideIntro();
            shell?.gameObject.SetActive(true);
            shell?.transform.SetAsLastSibling();

            activeVariantIdx = ResolvePlayerVariantIndex();
            int nextScript = UnityEngine.Random.Range(0, MonologueSets.Length);
            if (MonologueSets.Length > 1 && nextScript == lastScriptIdx)
                nextScript = (nextScript + 1) % MonologueSets.Length;
            activeScriptIdx = nextScript;
            lastScriptIdx = activeScriptIdx;

            if (walkingPlayerImg != null)
                walkingPlayerImg.sprite = playerWalkFrames[activeVariantIdx, 0] ?? playerSeatedVariants[activeVariantIdx];

            // Select Day vs Night backdrop based on current game shift
            bool isNight = GameSession.HasInstance && GameSession.Instance.CurrentSlot != null
                           && GameSession.Instance.CurrentSlot.CurrentShift == DayShiftId.Night;
            if (backdropImg != null)
                backdropImg.sprite = (!isNight && backdropDaySp != null) ? backdropDaySp : backdropNightSp;
            if (warmOverlayImg != null)
                warmOverlayImg.color = (!isNight && backdropDaySp != null)
                    ? new Color(1f, 0.98f, 0.90f, 0.02f)
                    : new Color(1f, 0.72f, 0.36f, 0.06f);

            if (ambientGuestImg != null)
            {
                int guestIdx = (activeVariantIdx + 2) % 4;
                if (playerSeatedVariants[guestIdx] != null)
                    ambientGuestImg.sprite = playerSeatedVariants[guestIdx];
            }

            elapsed = 0f;
            playing = true;
            waitingDone = false;
            playerSeated = false;
            shownStepIndex = -1;

            if (walkingPlayerRt != null) walkingPlayerRt.anchoredPosition = new Vector2(WalkLeftX, SidewalkY - 4f);
            if (walkingPlayerImg != null) walkingPlayerImg.gameObject.SetActive(true);
            if (seatedPlayerImg != null) seatedPlayerImg.gameObject.SetActive(false);
            if (ownerBubbleGo != null) ownerBubbleGo.SetActive(false);
            if (thinkBubbleGo != null) thinkBubbleGo.SetActive(false);
        }

        /// <summary>Phục vụ verifier và chụp ảnh cutscene (hỗ trợ ép Ca Sáng / Ca Tối để kiểm chứng cả 2 backdrop).</summary>
        public void PrepareShowcaseForTesting(bool? forceNight = null)
        {
            if (!IsRunning) return;
            if (forceNight.HasValue)
            {
                bool night = forceNight.Value;
                if (backdropImg != null)
                    backdropImg.sprite = (!night && backdropDaySp != null) ? backdropDaySp : backdropNightSp;
                if (warmOverlayImg != null)
                    warmOverlayImg.color = (!night && backdropDaySp != null)
                        ? new Color(1f, 0.98f, 0.90f, 0.02f)
                        : new Color(1f, 0.72f, 0.36f, 0.06f);
            }
            elapsed = 8.4f; // mid Act 3 sipping moment
            shownStepIndex = -1;
            UpdateTimelineVisuals(0f);
            if (ownerBubbleGo != null && ownerBubbleTxt != null)
            {
                ownerBubbleTxt.text = "Cứ ngồi nghỉ thong thả nhé!";
                ownerBubbleGo.SetActive(true);
            }
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            FinishCutscene();
        }

        void Update()
        {
            if (!IsRunning || !playing || waitingDone) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                FinishCutscene();
                return;
            }

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            elapsed += dt;

            UpdateTimelineVisuals(dt);

            if (elapsed >= Act4EndExitTime)
                FinishCutscene();
        }

        void UpdateTimelineVisuals(float dt)
        {
            string[] lines = MonologueSets[Mathf.Clamp(activeScriptIdx, 0, MonologueSets.Length - 1)];

            if (elapsed < Act1ArriveCartTime)
            {
                // Act 1: Player strolls cleanly past the foreground to stand to the right of CafeOwner, then turns to greet her
                playerSeated = false;
                if (walkingPlayerImg != null) walkingPlayerImg.gameObject.SetActive(true);
                if (seatedPlayerImg != null) seatedPlayerImg.gameObject.SetActive(false);

                if (elapsed < Act1WalkEndTime)
                {
                    float t = Mathf.Clamp01(elapsed / Act1WalkEndTime);
                    float x = Mathf.Lerp(WalkLeftX, CartStopX, Mathf.SmoothStep(0f, 1f, t));
                    if (walkingPlayerRt != null)
                    {
                        walkingPlayerRt.anchoredPosition = new Vector2(x, SidewalkY - 20f);
                        walkingPlayerRt.localScale = Vector3.one;
                    }
                    UpdateWalkFrame(elapsed);
                    if (ownerBubbleGo != null) ownerBubbleGo.SetActive(false);
                }
                else
                {
                    // Standing clearly to the right of CafeOwner (-115 vs -230) facing left toward her — zero overlap!
                    if (walkingPlayerRt != null)
                    {
                        walkingPlayerRt.anchoredPosition = new Vector2(CartStopX, SidewalkY - 12f);
                        walkingPlayerRt.localScale = new Vector3(-1f, 1f, 1f);
                    }
                    if (walkingPlayerImg != null)
                        walkingPlayerImg.sprite = playerWalkFrames[activeVariantIdx, 1] ?? playerWalkFrames[0, 1] ?? playerSeatedVariants[activeVariantIdx];

                    if (ownerBubbleGo != null && ownerBubbleTxt != null)
                    {
                        ownerBubbleTxt.text = "Trà tắc ít đường nha con?";
                        ownerBubbleGo.SetActive(true);
                    }
                }
                if (thinkBubbleGo != null) thinkBubbleGo.SetActive(false);
            }
            else if (elapsed < Act2ReachStoolTime)
            {
                // Act 2: Turns right and walks smoothly from cart stop to the red plastic stool
                playerSeated = false;
                if (walkingPlayerImg != null) walkingPlayerImg.gameObject.SetActive(true);
                if (seatedPlayerImg != null) seatedPlayerImg.gameObject.SetActive(false);

                float t = Mathf.Clamp01((elapsed - Act1ArriveCartTime) / (Act2ReachStoolTime - Act1ArriveCartTime));
                float sm = Mathf.SmoothStep(0f, 1f, t);
                float x = Mathf.Lerp(CartStopX, StoolSitX, sm);
                float y = Mathf.Lerp(SidewalkY - 12f, SidewalkY - 4f, sm);
                if (walkingPlayerRt != null)
                {
                    walkingPlayerRt.anchoredPosition = new Vector2(x, y);
                    walkingPlayerRt.localScale = Vector3.one;
                }
                UpdateWalkFrame(elapsed);

                if (ownerBubbleGo != null && ownerBubbleTxt != null)
                {
                    ownerBubbleTxt.text = "Cứ ngồi nghỉ thong thả nhé!";
                    ownerBubbleGo.SetActive(true);
                }
                if (thinkBubbleGo != null) thinkBubbleGo.SetActive(false);
            }
            else if (elapsed < Act3EndSitTime)
            {
                // Act 3: Seated on red stool, cycling peacefully between resting & sipping with 4 inner-thought bubbles
                playerSeated = true;
                if (walkingPlayerImg != null) walkingPlayerImg.gameObject.SetActive(false);
                if (seatedPlayerImg != null) seatedPlayerImg.gameObject.SetActive(true);
                if (ownerBubbleGo != null && elapsed > 6.5f) ownerBubbleGo.SetActive(false);

                float sitElapsed = elapsed - Act2ReachStoolTime;
                float stepDur = (Act3EndSitTime - Act2ReachStoolTime) / lines.Length;
                int stepIdx = Mathf.Clamp(Mathf.FloorToInt(sitElapsed / stepDur), 0, lines.Length - 1);
                float localStepTime = sitElapsed - stepIdx * stepDur;

                // Each ~3.2s thought beat starts with a calm 1.3s sip pose, then settles back to resting pose
                bool isSipping = localStepTime < 1.35f;
                Sprite targetSp = isSipping
                    ? (playerSippingVariants[activeVariantIdx] ?? playerSeatedVariants[activeVariantIdx])
                    : playerSeatedVariants[activeVariantIdx];
                if (seatedPlayerImg != null && targetSp != null)
                    seatedPlayerImg.sprite = targetSp;

                if (stepIdx != shownStepIndex)
                {
                    shownStepIndex = stepIdx;
                    if (thinkBubbleTxt != null) thinkBubbleTxt.text = lines[stepIdx];
                    MinigameAudioController.EnsureInstance()?.PlayNpcChatter();
                }

                if (thinkBubbleGo != null && thinkBubbleRt != null)
                {
                    thinkBubbleGo.SetActive(true);
                    thinkBubbleRt.anchoredPosition = new Vector2(StoolSitX + 6f, SidewalkY + 148f);
                }
            }
            else
            {
                // Act 4: Stands up refreshed and strolls out to continue the day
                playerSeated = false;
                if (ownerBubbleGo != null) ownerBubbleGo.SetActive(false);
                if (seatedPlayerImg != null) seatedPlayerImg.gameObject.SetActive(false);
                if (walkingPlayerImg != null) walkingPlayerImg.gameObject.SetActive(true);

                float walkT = Mathf.Clamp01((elapsed - Act3EndSitTime) / (Act4EndExitTime - Act3EndSitTime));
                float x = Mathf.Lerp(StoolSitX, ExitRightX, walkT);
                if (walkingPlayerRt != null) walkingPlayerRt.anchoredPosition = new Vector2(x, SidewalkY - 4f);
                UpdateWalkFrame(elapsed);

                if (thinkBubbleGo != null && thinkBubbleRt != null && thinkBubbleTxt != null)
                {
                    thinkBubbleTxt.text = "Nhẹ đầu hẳn... đi tiếp thôi!";
                    thinkBubbleGo.SetActive(true);
                    thinkBubbleRt.anchoredPosition = new Vector2(Mathf.Min(x, 380f), SidewalkY + 142f);
                }
            }
        }

        void UpdateWalkFrame(float timeSec)
        {
            if (walkingPlayerImg == null) return;
            int f = Mathf.FloorToInt(timeSec * 6.5f) % 4;
            if (f < 0) f = 0;
            Sprite sp = playerWalkFrames[activeVariantIdx, f] ?? playerWalkFrames[0, f] ?? playerSeatedVariants[activeVariantIdx];
            if (sp != null) walkingPlayerImg.sprite = sp;
        }

        void FinishCutscene()
        {
            if (waitingDone) return;
            waitingDone = true;
            playing = false;
            playerSeated = false;

            var q = ActiveQuest;
            var result = MinigameResult.Success(q.questId,
                $"Ngồi trà đá vỉa hè thư giãn! +{q.rewardCoins} Xu · +{q.rewardSanity:0} Tinh thần");
            CompleteMinigame(result);
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingDone = false;
            playerSeated = false;
            if (ownerBubbleGo != null) ownerBubbleGo.SetActive(false);
            if (thinkBubbleGo != null) thinkBubbleGo.SetActive(false);
            if (shell != null) shell.HideAll();
        }
    }
}
