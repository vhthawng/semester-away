using System;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// Shared Cozy-Wood framed 16:9 Game Stage Shell for Person A's minigames.
    /// Renders an authentic 32-bit illustrated stage viewport (never a plain flat web box),
    /// compact wooden header bar, punch/shake feedback, brief intro banner, and an end-of-game
    /// Rank S/A/B summary ribbon with exact reward breakdown.
    /// </summary>
    public sealed class MinigameStageShell : MonoBehaviour
    {
        RectTransform rootRect;
        RectTransform cardRect;
        RectTransform stageRect;
        GameObject headerBarGo;
        Vector2 initialStageSize;
        Image stageBgImage;
        TextMeshProUGUI titleText;
        TextMeshProUGUI subtitleText;
        Button closeButton;

        GameObject introOverlay;
        TextMeshProUGUI introTitleText;
        TextMeshProUGUI introBodyText;
        Button introStartButton;

        GameObject resultOverlay;
        TextMeshProUGUI resultRankText;
        TextMeshProUGUI resultHeadlineText;
        TextMeshProUGUI resultDetailsText;
        Button resultContinueButton;

        Action onCloseClicked;
        Action onStartClicked;
        Action onContinueClicked;

        Vector2 cardHomePos;
        Vector2 cardBaseSize;
        Vector2 lastParentSize;
        float shakeTimer;
        float shakeIntensity;
        int resultShownFrame = -1;

        public RectTransform StageViewport => stageRect;
        public Image StageBackground => stageBgImage;
        public bool IsIntroVisible => introOverlay != null && introOverlay.activeSelf;
        public bool IsResultVisible => resultOverlay != null && resultOverlay.activeSelf;

        public static MinigameStageShell Create(
            Transform canvasRoot,
            string objectName,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyFont,
            TMP_FontAsset bodyBold,
            Sprite modalFrameSp,
            Sprite sectionBoxSp,
            Sprite woodBtnSp,
            Sprite greenBtnSp,
            Sprite stageBackdropSp,
            Vector2 stageSize)
        {
            var dim = UiFactory.CreatePanel(objectName, canvasRoot, new Color(0.11f, 0.07f, 0.04f, 1f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var shell = dim.gameObject.AddComponent<MinigameStageShell>();
            shell.rootRect = dim.rectTransform;

            // Fullscreen-scaled game cabinet frame preserving exact logical stageSize (e.g. 880x495) for all minigame coordinates
            float cardW = stageSize.x + 28f;
            float cardH = stageSize.y + 78f;
            var card = UiFactory.CreatePanel("GameCabinetFrame", dim.transform, new Color(0.16f, 0.10f, 0.06f, 1f), null, false);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(cardW, cardH);
            shell.cardRect = card.rectTransform;
            shell.cardBaseSize = new Vector2(cardW, cardH);
            shell.cardHomePos = Vector2.zero;

            // Sleek top header strip with subtle gold accent divider
            var headerBar = UiFactory.CreatePanel("HeaderBar", card.transform, new Color(0.13f, 0.08f, 0.05f, 1f), null, false);
            shell.headerBarGo = headerBar.gameObject;
            shell.initialStageSize = stageSize;
            headerBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            headerBar.rectTransform.anchoredPosition = Vector2.zero;
            headerBar.rectTransform.sizeDelta = new Vector2(0f, 64f);

            var headerLine = UiFactory.CreatePanel("HeaderAccentLine", headerBar.transform, new Color(0.78f, 0.58f, 0.26f, 0.60f), null, false);
            headerLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            headerLine.rectTransform.anchorMax = new Vector2(1f, 0f);
            headerLine.rectTransform.pivot = new Vector2(0.5f, 0f);
            headerLine.rectTransform.anchoredPosition = Vector2.zero;
            headerLine.rectTransform.sizeDelta = new Vector2(0f, 2f);

            // Top compact wooden header bar
            shell.titleText = UiFactory.CreateText("Title", headerBar.transform, "MINIGAME",
                displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.Left, FontStyles.Bold);
            shell.titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            shell.titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.titleText.rectTransform.pivot = new Vector2(0f, 1f);
            shell.titleText.rectTransform.anchoredPosition = new Vector2(18f, -8f);
            shell.titleText.rectTransform.sizeDelta = new Vector2(-180f, 28f);

            shell.subtitleText = UiFactory.CreateText("Subtitle", headerBar.transform, "",
                bodyBold, 12.5f, new Color(0.96f, 0.90f, 0.78f, 1f), TextAlignmentOptions.Left);
            shell.subtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            shell.subtitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.subtitleText.rectTransform.pivot = new Vector2(0f, 1f);
            shell.subtitleText.rectTransform.anchoredPosition = new Vector2(18f, -37f);
            shell.subtitleText.rectTransform.sizeDelta = new Vector2(-180f, 20f);

            shell.closeButton = UiFactory.CreateCozyButton("BtnExitMinigame", headerBar.transform, "Thoát (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.4f, true);
            var closeRt = shell.closeButton.GetComponent<RectTransform>();
            closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-16f, 1f);
            closeRt.sizeDelta = new Vector2(132f, 36f);
            shell.closeButton.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                shell.onCloseClicked?.Invoke();
            });

            // 16:9 Clipped Illustrated Stage Viewport (where the full diorama art & animated game objects live!)
            var stageGo = new GameObject("StageViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            stageGo.transform.SetParent(card.transform, false);
            var sRt = stageGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 10f);
            sRt.sizeDelta = stageSize;
            var sImg = stageGo.GetComponent<Image>();
            sImg.sprite = stageBackdropSp;
            sImg.color = stageBackdropSp != null ? Color.white : new Color(0.14f, 0.22f, 0.18f, 1f);
            sImg.type = Image.Type.Simple;
            sImg.preserveAspect = false;
            shell.stageRect = sRt;
            shell.stageBgImage = sImg;

            // Subtle dark bezel border around the stage viewport
            var bezel = stageGo.AddComponent<Outline>();
            bezel.effectColor = new Color(0.16f, 0.10f, 0.06f, 0.92f);
            bezel.effectDistance = new Vector2(3f, -3f);

            // Brief Intro Ribbon Overlay (sits cleanly over the stage so player sees the illustrated stage behind!)
            var introDim = UiFactory.CreatePanel("IntroOverlay", stageGo.transform, new Color(0.08f, 0.06f, 0.04f, 0.66f), null, true);
            UiFactory.StretchFill(introDim.rectTransform);
            var introBox = UiFactory.CreatePanel("IntroCard", introDim.transform, Color.white, sectionBoxSp, false, 1.3f);
            introBox.rectTransform.anchorMin = introBox.rectTransform.anchorMax = introBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            introBox.rectTransform.sizeDelta = new Vector2(610f, 274f);

            shell.introTitleText = UiFactory.CreateText("IntroTitle", introBox.transform, "",
                displayBold, 21f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            shell.introTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            shell.introTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.introTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            shell.introTitleText.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            shell.introTitleText.rectTransform.sizeDelta = new Vector2(-40f, 36f);

            shell.introBodyText = UiFactory.CreateText("IntroBody", introBox.transform, "",
                bodyFont, 15.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            shell.introBodyText.lineSpacing = 10f;
            shell.introBodyText.enableAutoSizing = true;
            shell.introBodyText.fontSizeMin = 13f;
            shell.introBodyText.fontSizeMax = 16f;
            shell.introBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            shell.introBodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.introBodyText.rectTransform.offsetMin = new Vector2(34f, 84f);
            shell.introBodyText.rectTransform.offsetMax = new Vector2(-34f, -64f);

            shell.introStartButton = UiFactory.CreateCozyButton("BtnStart", introBox.transform, "BẮT ĐẦU NGAY (Space / Click)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15.5f, 1.4f, true);
            var startRt = shell.introStartButton.GetComponent<RectTransform>();
            startRt.anchorMin = startRt.anchorMax = startRt.pivot = new Vector2(0.5f, 0f);
            startRt.anchoredPosition = new Vector2(0f, 20f);
            startRt.sizeDelta = new Vector2(300f, 44f);
            shell.introStartButton.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                shell.onStartClicked?.Invoke();
            });
            shell.introOverlay = introDim.gameObject;
            shell.introOverlay.SetActive(false);

            // End-of-Game Summary Card Overlay (Rank S/A/B + exact rewards)
            var resDim = UiFactory.CreatePanel("ResultOverlay", stageGo.transform, new Color(0.06f, 0.05f, 0.04f, 0.72f), null, true);
            UiFactory.StretchFill(resDim.rectTransform);
            var resBox = UiFactory.CreatePanel("ResultCard", resDim.transform, Color.white, sectionBoxSp, false, 1.3f);
            resBox.rectTransform.anchorMin = resBox.rectTransform.anchorMax = resBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            resBox.rectTransform.sizeDelta = new Vector2(540f, 275f);

            shell.resultRankText = UiFactory.CreateText("Rank", resBox.transform, "S",
                displayBold, 44f, new Color(0.84f, 0.52f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            shell.resultRankText.rectTransform.anchorMin = new Vector2(0f, 1f);
            shell.resultRankText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.resultRankText.rectTransform.pivot = new Vector2(0.5f, 1f);
            shell.resultRankText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            shell.resultRankText.rectTransform.sizeDelta = new Vector2(-32f, 54f);

            shell.resultHeadlineText = UiFactory.CreateText("Headline", resBox.transform, "",
                displayBold, 20f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            shell.resultHeadlineText.rectTransform.anchorMin = new Vector2(0f, 1f);
            shell.resultHeadlineText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.resultHeadlineText.rectTransform.pivot = new Vector2(0.5f, 1f);
            shell.resultHeadlineText.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            shell.resultHeadlineText.rectTransform.sizeDelta = new Vector2(-36f, 32f);

            shell.resultDetailsText = UiFactory.CreateText("Details", resBox.transform, "",
                bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            shell.resultDetailsText.rectTransform.anchorMin = new Vector2(0f, 0f);
            shell.resultDetailsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            shell.resultDetailsText.rectTransform.offsetMin = new Vector2(28f, 76f);
            shell.resultDetailsText.rectTransform.offsetMax = new Vector2(-28f, -108f);

            shell.resultContinueButton = UiFactory.CreateCozyButton("BtnContinue", resBox.transform, "NHẬN THƯỞNG & QUAY LẠI (Space)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15f, 1.4f, true);
            var contRt = shell.resultContinueButton.GetComponent<RectTransform>();
            contRt.anchorMin = contRt.anchorMax = contRt.pivot = new Vector2(0.5f, 0f);
            contRt.anchoredPosition = new Vector2(0f, 18f);
            contRt.sizeDelta = new Vector2(320f, 44f);
            shell.resultContinueButton.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                shell.onContinueClicked?.Invoke();
            });
            shell.resultOverlay = resDim.gameObject;
            shell.resultOverlay.SetActive(false);

            dim.gameObject.SetActive(false);
            shell.FitCardToViewport(force: true);
            return shell;
        }

        void OnEnable()
        {
            FitCardToViewport(force: true);
        }

        void OnRectTransformDimensionsChange()
        {
            FitCardToViewport(force: true);
        }

        void FitCardToViewport(bool force = false)
        {
            if (rootRect == null || cardRect == null || cardBaseSize.x <= 1f || cardBaseSize.y <= 1f) return;
            Vector2 parentSize = rootRect.rect.size;
            if (parentSize.x <= 1f || parentSize.y <= 1f)
            {
                var parentRt = rootRect.parent as RectTransform;
                if (parentRt != null) parentSize = parentRt.rect.size;
            }
            if (parentSize.x <= 1f || parentSize.y <= 1f)
            {
                var scaler = GetComponentInParent<CanvasScaler>();
                parentSize = scaler != null ? scaler.referenceResolution : new Vector2(1440f, 900f);
            }
            if (!force && Vector2.SqrMagnitude(parentSize - lastParentSize) < 0.25f) return;

            lastParentSize = parentSize;
            float scale = Mathf.Min(parentSize.x / cardBaseSize.x, parentSize.y / cardBaseSize.y);
            scale = Mathf.Clamp(scale, 0.5f, 3.0f);
            cardRect.localScale = new Vector3(scale, scale, 1f);
        }

        public void SetFullBleedMode(bool enabled)
        {
            if (headerBarGo != null) headerBarGo.SetActive(!enabled);
            if (cardRect == null || stageRect == null) return;
            if (enabled)
            {
                cardBaseSize = initialStageSize;
                cardRect.sizeDelta = initialStageSize;
                stageRect.anchorMin = Vector2.zero;
                stageRect.anchorMax = Vector2.one;
                stageRect.pivot = new Vector2(0.5f, 0.5f);
                stageRect.offsetMin = Vector2.zero;
                stageRect.offsetMax = Vector2.zero;
            }
            else
            {
                cardBaseSize = new Vector2(initialStageSize.x + 28f, initialStageSize.y + 78f);
                cardRect.sizeDelta = cardBaseSize;
                stageRect.anchorMin = stageRect.anchorMax = stageRect.pivot = new Vector2(0.5f, 0f);
                stageRect.anchoredPosition = new Vector2(0f, 10f);
                stageRect.sizeDelta = initialStageSize;
            }
            FitCardToViewport(force: true);
        }

        public void SetHeader(string title, string subtitle)
        {
            if (titleText != null) titleText.text = title;
            if (subtitleText != null) subtitleText.text = subtitle;
        }

        public void BindClose(Action callback) => onCloseClicked = callback;

        public void ShowIntro(string title, string body, Action onStart)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FitCardToViewport(force: true);
            if (resultOverlay != null) resultOverlay.SetActive(false);
            if (introTitleText != null) introTitleText.text = title;
            if (introBodyText != null) introBodyText.text = body;
            onStartClicked = onStart;
            if (introOverlay != null)
            {
                introOverlay.transform.SetAsLastSibling();
                introOverlay.SetActive(true);
            }
        }

        public void HideIntro()
        {
            if (introOverlay != null) introOverlay.SetActive(false);
        }

        public void ShowStageOnly()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FitCardToViewport(force: true);
            if (introOverlay != null) introOverlay.SetActive(false);
            if (resultOverlay != null) resultOverlay.SetActive(false);
        }

        public void ConfirmResultForTesting()
        {
            onContinueClicked?.Invoke();
        }

        public void ShowResult(string rank, Color rankColor, string headline, string details, Action onContinue)
        {
            if (introOverlay != null) introOverlay.SetActive(false);
            if (resultRankText != null) { resultRankText.text = rank; resultRankText.color = rankColor; }
            if (resultHeadlineText != null) resultHeadlineText.text = headline;
            if (resultDetailsText != null) resultDetailsText.text = details;
            onContinueClicked = onContinue;
            resultShownFrame = Time.frameCount;
            if (resultOverlay != null)
            {
                resultOverlay.transform.SetAsLastSibling();
                resultOverlay.SetActive(true);
            }
            bool isFail = !string.IsNullOrEmpty(rank) && (rank.Contains("BỊ") || rank.Contains("THUA") || rank.Contains("HẾT"));
            if (isFail) MinigameAudioController.EnsureInstance()?.PlayFail();
            else MinigameAudioController.EnsureInstance()?.PlaySuccess();
        }

        /// <summary>
        /// Test-only: presses "Tiếp tục" on the visible result card so automated verifiers
        /// reach the real completion callback (reward, cooldown, autosave) like a player would.
        /// </summary>
        public void ContinueResultForTesting()
        {
            if (IsResultVisible) onContinueClicked?.Invoke();
        }

        public void HideAll()
        {
            if (introOverlay != null) introOverlay.SetActive(false);
            if (resultOverlay != null) resultOverlay.SetActive(false);
            shakeTimer = 0f;
            if (cardRect != null) cardRect.anchoredPosition = cardHomePos;
            gameObject.SetActive(false);
        }

        public void TriggerShake(float intensity = 8f, float duration = 0.22f)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        void Update()
        {
            FitCardToViewport();

            if (shakeTimer > 0f && cardRect != null)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                if (shakeTimer <= 0f)
                {
                    cardRect.anchoredPosition = cardHomePos;
                    shakeIntensity = 0f;
                }
                else
                {
                    cardRect.anchoredPosition = cardHomePos + UnityEngine.Random.insideUnitCircle * shakeIntensity;
                }
            }

            if (IsIntroVisible && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                onStartClicked?.Invoke();
            else if (IsResultVisible && Time.frameCount != resultShownFrame
                && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                onContinueClicked?.Invoke();
        }
    }
}
