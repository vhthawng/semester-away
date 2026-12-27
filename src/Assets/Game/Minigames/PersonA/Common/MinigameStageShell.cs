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
        UiModalKit.StandardModalView introModal;
        TextMeshProUGUI introTitleText;
        TextMeshProUGUI introBodyText;
        TMP_FontAsset introBodyFont;
        TMP_FontAsset introBodyBold;
        Button introStartButton;

        GameObject resultOverlay;
        UiModalKit.StandardModalView resultModal;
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

            // Standardized Cozy Parchment Intro Modal (reusable left-aligned card + keycap hints)
            float modalW = Mathf.Clamp(stageSize.x * 0.72f, 540f, 650f);
            float modalH = Mathf.Clamp(stageSize.y * 0.68f, 316f, 376f);
            shell.introBodyFont = bodyFont;
            shell.introBodyBold = bodyBold;
            shell.introModal = UiModalKit.CreateStandardModal(stageGo.transform, "IntroOverlay", "",
                new Vector2(modalW, modalH), displayBold, bodyBold, withDimBackdrop: true);
            shell.introOverlay = shell.introModal.overlayRoot;
            shell.introTitleText = shell.introModal.titleText;

            // Hidden legacy text backing so callers reading introBodyText still see current string
            shell.introBodyText = UiFactory.CreateText("IntroBodyLegacy", shell.introModal.cardRect, "",
                bodyFont, 14f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            shell.introBodyText.gameObject.SetActive(false);

            shell.introStartButton = UiFactory.CreateCozyButton("BtnStart", shell.introModal.footerRoot,
                "BẮT ĐẦU (Space)", bodyBold, greenBtnSp, UiTheme.TextLight,
                out _, 15.5f, 3.0f, true);
            var startLe = shell.introStartButton.gameObject.AddComponent<LayoutElement>();
            startLe.preferredWidth = 250f;
            startLe.preferredHeight = 42f;
            shell.introStartButton.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                shell.onStartClicked?.Invoke();
            });
            shell.introOverlay.SetActive(false);

            // Standardized Translucent Wood Result Modal (Rank S/A/B + left-aligned reward card)
            float resW = Mathf.Clamp(stageSize.x * 0.66f, 520f, 590f);
            float resH = Mathf.Clamp(stageSize.y * 0.68f, 310f, 370f);
            shell.resultModal = UiModalKit.CreateStandardModal(stageGo.transform, "ResultOverlay", "KẾT QUẢ",
                new Vector2(resW, resH), displayBold, bodyBold, withDimBackdrop: true);
            shell.resultOverlay = shell.resultModal.overlayRoot;

            // Cozy Wood Minimal (Hướng A): clean Rank wood-rimmed badge + headline + hairline divider + details
            var topSummary = UiFactory.CreateRect("RankSummaryRow", shell.resultModal.bodyRoot);
            var topHlg = topSummary.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.padding = new RectOffset(2, 4, 4, 6);
            topHlg.spacing = 16f;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topSummary.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

            var rankBadge = UiFactory.CreatePanel("RankBadge", topSummary,
                UiDesignTokens.PrimaryButtonTint, UiDesignTokens.ThinWoodPanel, false, 3.2f);
            var rbLe = rankBadge.gameObject.AddComponent<LayoutElement>();
            rbLe.preferredWidth = 124f;
            rbLe.minWidth = 110f;
            rbLe.preferredHeight = 42f;

            shell.resultRankText = UiFactory.CreateText("Rank", rankBadge.transform, "RANK S",
                displayBold, 18f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(shell.resultRankText.rectTransform, 8f, 2f, 8f, 2f);
            shell.resultRankText.enableAutoSizing = true;
            shell.resultRankText.fontSizeMin = 12f;
            shell.resultRankText.fontSizeMax = 19f;
            shell.resultRankText.textWrappingMode = TextWrappingModes.NoWrap;

            shell.resultHeadlineText = UiFactory.CreateText("Headline", topSummary, "",
                displayBold, 18.5f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            shell.resultHeadlineText.enableAutoSizing = true;
            shell.resultHeadlineText.fontSizeMin = 13f;
            shell.resultHeadlineText.fontSizeMax = 19.5f;
            shell.resultHeadlineText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var resDiv = UiFactory.CreatePanel("ResultDivider", shell.resultModal.bodyRoot,
                new Color(0.96f, 0.78f, 0.40f, 0.28f), null, false);
            var resDivLe = resDiv.gameObject.AddComponent<LayoutElement>();
            resDivLe.minHeight = 1.5f;
            resDivLe.preferredHeight = 1.5f;

            var detailsWrap = UiFactory.CreateRect("DetailsWrap", shell.resultModal.bodyRoot);
            detailsWrap.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            shell.resultDetailsText = UiFactory.CreateText("Details", detailsWrap, "",
                bodyFont, 14.5f, UiTheme.TextLight, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(shell.resultDetailsText.rectTransform, 4f, 6f, 4f, 8f);
            shell.resultDetailsText.lineSpacing = 6f;
            shell.resultDetailsText.enableAutoSizing = true;
            shell.resultDetailsText.fontSizeMin = 11.5f;
            shell.resultDetailsText.fontSizeMax = 15f;

            shell.resultContinueButton = UiFactory.CreateCozyButton("BtnContinue", shell.resultModal.footerRoot,
                "NHẬN THƯỞNG & QUAY LẠI (Space)", bodyBold, greenBtnSp, UiTheme.TextLight,
                out _, 15f, 3.0f, true);
            var contLe = shell.resultContinueButton.gameObject.AddComponent<LayoutElement>();
            contLe.preferredWidth = 310f;
            contLe.preferredHeight = 42f;
            shell.resultContinueButton.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                shell.onContinueClicked?.Invoke();
            });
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
            if (introModal != null && introModal.bodyRoot != null)
                UiModalKit.PopulateIntroLines(introModal.bodyRoot, body, introBodyBold, introBodyFont);
            onStartClicked = onStart;
            if (introOverlay != null)
            {
                introOverlay.transform.SetAsLastSibling();
                introOverlay.SetActive(true);
            }
        }

        public void ShowIntroStructured(string title, (string tag, string text)[] rows, Action onStart)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FitCardToViewport(force: true);
            if (resultOverlay != null) resultOverlay.SetActive(false);
            if (introTitleText != null) introTitleText.text = title;
            if (introModal != null && introModal.bodyRoot != null)
            {
                UiModalKit.ClearChildren(introModal.bodyRoot);
                if (rows != null)
                    for (int i = 0; i < rows.Length; i++)
                        UiModalKit.AddInfoRow(introModal.bodyRoot, rows[i].tag, rows[i].text, introBodyBold, introBodyFont, i == rows.Length - 1);
            }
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
