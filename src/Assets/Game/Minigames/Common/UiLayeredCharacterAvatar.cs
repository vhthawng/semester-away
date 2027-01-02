using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.Common
{
    /// <summary>
    /// Reusable UI widget that renders any 32-bit Hi-Bit layered character (player or NPC)
    /// inside minigame canvases using CharacterAppearanceCatalog sprites.
    /// </summary>
    public sealed class UiLayeredCharacterAvatar : MonoBehaviour
    {
        static readonly int[] WalkSequence = { 1, 2, 3, 0 };
        static Sprite defaultBubbleSprite;
        public static Sprite DefaultBubbleSprite => defaultBubbleSprite;

        public static void SetDefaultBubbleSprite(Sprite bubbleSprite)
        {
            if (bubbleSprite != null) defaultBubbleSprite = bubbleSprite;
        }

        [SerializeField] RectTransform rootRt;
        [SerializeField] RectTransform layersClipRt;
        [SerializeField] UnityEngine.UI.RectMask2D seatedClipMask;
        [SerializeField] RectTransform layersRoot;
        [SerializeField] RectTransform seatedLegsRoot;
        [SerializeField] Image shadowImg;
        [SerializeField] Image outfitImg;
        [SerializeField] Image hairImg;
        [SerializeField] Image eyesImg;
        [SerializeField] UiPixelSnapScale pixelSnap;

        GameObject speechRoot;
        RectTransform speechRect;
        Image speechBg;
        TextMeshProUGUI speechText;
        float speechHideTimer;
        float speechPopTimer;

        CharacterAppearanceCatalog catalog;
        PlayerProfile activeProfile;
        HairOption activeHair;
        OutfitOption activeOutfit;
        EyeOption activeEye;
        bool isTanSkin;

        int facing;
        bool flipX;
        int currentFrame;
        float walkTimer;
        bool isSeated;

        // Unified Master Spritesheet Mode for Protagonist UI Avatars (NPCs keep legacy layered mode)
        bool useMasterSheet;
        GenderId masterGender = GenderId.Male;
        CharacterActionState activeAction = CharacterActionState.Locomotion;
        float actionTimer;
        float actionFps = 6f;
        bool actionLoop = true;
        int actionFrame;

        public bool HasValidSprites => outfitImg != null && outfitImg.sprite != null;
        public Image OutfitImage => outfitImg;
        public Image HairImage => hairImg;
        public Image EyesImage => eyesImg;
        public int CurrentFacing => facing;
        public bool CurrentFlipX => flipX;
        public int CurrentFrame => currentFrame;
        public bool IsSeated => isSeated;
        public bool IsMasterSheetActive => useMasterSheet && MasterCharacterSheetRegistry.HasMasterSheet(masterGender);
        public CharacterActionState ActiveAction => activeAction;

        public static UiLayeredCharacterAvatar Create(
            Transform parent,
            string name,
            Vector2 size,
            Sprite shadowSprite = null)
        {
            var rootGo = new GameObject(name, typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rt = rootGo.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.localScale = Vector3.one;

            var avatar = rootGo.AddComponent<UiLayeredCharacterAvatar>();
            avatar.BuildHierarchy(rt, size, shadowSprite);
            return avatar;
        }

        void BuildHierarchy(RectTransform rt, Vector2 size, Sprite shadowSprite)
        {
            rootRt = rt;

            if (shadowSprite != null)
            {
                var shGo = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
                shGo.transform.SetParent(rootRt, false);
                var shRt = shGo.GetComponent<RectTransform>();
                shRt.anchorMin = shRt.anchorMax = new Vector2(0.5f, 0f);
                shRt.pivot = new Vector2(0.5f, 0.5f);
                shRt.anchoredPosition = new Vector2(0f, size.y * 0.05f);
                shRt.sizeDelta = new Vector2(size.x * 0.68f, size.y * 0.20f);
                shadowImg = shGo.GetComponent<Image>();
                shadowImg.sprite = shadowSprite;
                shadowImg.color = new Color(0.08f, 0.06f, 0.04f, 0.42f);
                shadowImg.raycastTarget = false;
            }

            var clipGo = new GameObject("SeatedClipMask", typeof(RectTransform));
            clipGo.transform.SetParent(rootRt, false);
            layersClipRt = clipGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(layersClipRt);
            seatedClipMask = clipGo.AddComponent<UnityEngine.UI.RectMask2D>();
            seatedClipMask.enabled = false;

            var layersGo = new GameObject("LayersRoot", typeof(RectTransform));
            layersGo.transform.SetParent(layersClipRt, false);
            layersRoot = layersGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(layersRoot);

            outfitImg = CreateLayer("Outfit", layersRoot);
            hairImg = CreateLayer("Hair", layersRoot);
            eyesImg = CreateLayer("Eyes", layersRoot);

            pixelSnap = rootRt.GetComponent<UiPixelSnapScale>() ?? rootRt.gameObject.AddComponent<UiPixelSnapScale>();
            pixelSnap.Configure(layersRoot, 160f);

            BuildSeatedLegsOverlay(rootRt, size);
        }

        void BuildSeatedLegsOverlay(RectTransform parent, Vector2 size)
        {
            var legsGo = new GameObject("SeatedLegs", typeof(RectTransform));
            legsGo.transform.SetParent(parent, false);
            seatedLegsRoot = legsGo.GetComponent<RectTransform>();
            seatedLegsRoot.anchorMin = seatedLegsRoot.anchorMax = new Vector2(0.5f, 0f);
            seatedLegsRoot.pivot = new Vector2(0.5f, 0f);
            seatedLegsRoot.anchoredPosition = new Vector2(0f, size.y * 0.04f);
            seatedLegsRoot.sizeDelta = new Vector2(size.x, size.y * 0.34f);

            Color pantDark = new Color(0.14f, 0.19f, 0.28f, 1f);
            Color pantMid = new Color(0.20f, 0.27f, 0.39f, 1f);
            Color shoeColor = new Color(0.90f, 0.90f, 0.88f, 1f);
            Color shoeSole = new Color(0.24f, 0.24f, 0.26f, 1f);

            // Back leg (slightly offset)
            var backThigh = UiFactory.CreatePanel("BackThigh", seatedLegsRoot, pantDark, null, false);
            backThigh.rectTransform.anchorMin = backThigh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            backThigh.rectTransform.anchoredPosition = new Vector2(5f, 10f);
            backThigh.rectTransform.sizeDelta = new Vector2(14f, 7f);

            var backShin = UiFactory.CreatePanel("BackShin", seatedLegsRoot, pantDark, null, false);
            backShin.rectTransform.anchorMin = backShin.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            backShin.rectTransform.anchoredPosition = new Vector2(10f, 5f);
            backShin.rectTransform.sizeDelta = new Vector2(6f, 10f);

            var backShoe = UiFactory.CreatePanel("BackShoe", seatedLegsRoot, shoeSole, null, false);
            backShoe.rectTransform.anchorMin = backShoe.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            backShoe.rectTransform.anchoredPosition = new Vector2(12f, 1f);
            backShoe.rectTransform.sizeDelta = new Vector2(8f, 4f);

            // Front leg (thigh extending forward + shin dropping to ground + sneaker)
            var frontThigh = UiFactory.CreatePanel("FrontThigh", seatedLegsRoot, pantMid, null, false);
            frontThigh.rectTransform.anchorMin = frontThigh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            frontThigh.rectTransform.anchoredPosition = new Vector2(3f, 11f);
            frontThigh.rectTransform.sizeDelta = new Vector2(15f, 8f);

            var frontShin = UiFactory.CreatePanel("FrontShin", seatedLegsRoot, pantMid, null, false);
            frontShin.rectTransform.anchorMin = frontShin.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            frontShin.rectTransform.anchoredPosition = new Vector2(8f, 5f);
            frontShin.rectTransform.sizeDelta = new Vector2(6.5f, 11f);

            var frontShoe = UiFactory.CreatePanel("FrontShoe", seatedLegsRoot, shoeColor, null, false);
            frontShoe.rectTransform.anchorMin = frontShoe.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            frontShoe.rectTransform.anchoredPosition = new Vector2(10f, 1f);
            frontShoe.rectTransform.sizeDelta = new Vector2(9f, 4.5f);

            seatedLegsRoot.gameObject.SetActive(false);
        }

        static Image CreateLayer(string layerName, RectTransform parent)
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            UiFactory.StretchFill(rt);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        void Awake()
        {
            EnsureHierarchyBound();
        }

        void EnsureHierarchyBound()
        {
            if (rootRt == null) rootRt = transform as RectTransform;
            if (rootRt == null) return;
            if (shadowImg == null) shadowImg = rootRt.Find("Shadow")?.GetComponent<Image>();
            if (layersClipRt == null) layersClipRt = rootRt.Find("SeatedClipMask") as RectTransform;
            if (seatedClipMask == null && layersClipRt != null)
                seatedClipMask = layersClipRt.GetComponent<UnityEngine.UI.RectMask2D>();
            if (layersRoot == null)
            {
                var lr = layersClipRt != null ? layersClipRt.Find("LayersRoot") : rootRt.Find("SeatedClipMask/LayersRoot");
                layersRoot = lr as RectTransform;
            }
            if (layersRoot != null)
            {
                if (outfitImg == null) outfitImg = layersRoot.Find("Outfit")?.GetComponent<Image>();
                if (hairImg == null) hairImg = layersRoot.Find("Hair")?.GetComponent<Image>();
                if (eyesImg == null) eyesImg = layersRoot.Find("Eyes")?.GetComponent<Image>();
            }
            if (seatedLegsRoot == null) seatedLegsRoot = rootRt.Find("SeatedLegs") as RectTransform;
            if (pixelSnap == null && rootRt != null)
            {
                pixelSnap = rootRt.GetComponent<UiPixelSnapScale>() ?? rootRt.gameObject.AddComponent<UiPixelSnapScale>();
                if (layersRoot != null) pixelSnap.Configure(layersRoot, 160f);
            }
        }

        public void EnableProtagonistMasterMode(bool enabled)
        {
            if (useMasterSheet == enabled) return;
            useMasterSheet = enabled;
            RefreshSprites();
        }

        public void PlayAction(CharacterActionState action, bool loop = true, float customFps = -1f)
        {
            activeAction = action;
            actionLoop = loop;
            actionFps = customFps > 0f ? customFps : MasterCharacterSheetRegistry.GetDefaultActionFps(action);
            actionTimer = 0f;
            actionFrame = 0;
            RefreshSprites();
            ApplyTransformState(0f);
        }

        public void ClearAction()
        {
            if (activeAction == CharacterActionState.Locomotion) return;
            activeAction = CharacterActionState.Locomotion;
            actionTimer = 0f;
            actionFrame = 0;
            RefreshSprites();
            ApplyTransformState(0f);
        }

        public void ApplyPlayerOrDefaultProfile(CharacterAppearanceCatalog appearanceCatalog)
        {
            useMasterSheet = true;
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            ApplyProfile(slot != null ? slot.profile : null, appearanceCatalog);
        }

        public void ApplyProfile(PlayerProfile profile, CharacterAppearanceCatalog appearanceCatalog)
        {
            EnsureHierarchyBound();
            catalog = appearanceCatalog != null ? appearanceCatalog : ResolveFallbackCatalog();
            activeProfile = profile != null ? profile.Clone() : CreateDefaultProfile();
            masterGender = activeProfile.gender;
            if (catalog == null && !IsMasterSheetActive)
            {
                if (outfitImg != null) outfitImg.enabled = false;
                if (hairImg != null) hairImg.enabled = false;
                if (eyesImg != null) eyesImg.enabled = false;
                return;
            }

            if (catalog != null)
            {
                var skin = catalog.FindSkin(activeProfile.skinId);
                isTanSkin = skin != null && skin.isTan;
                activeHair = catalog.FindHair(activeProfile.hairId, activeProfile.gender);
                activeOutfit = catalog.FindOutfit(activeProfile.outfitId);
                activeEye = catalog.FindEye(activeProfile.eyeId);
            }
            RefreshSprites();
            ApplyTransformState(0f);
        }

        public void SetFacing(int newFacing, bool newFlipX, int frameIndex = 0)
        {
            facing = Mathf.Clamp(newFacing, 0, 2);
            flipX = newFlipX;
            currentFrame = ((frameIndex % 4) + 4) % 4;
            ApplyTransformState(0f);
            RefreshSprites();
            ApplyTransformState(0f);
        }

        public void TickWalk(float dt, float fps = 8f)
        {
            if (activeAction != CharacterActionState.Locomotion)
                return;

            walkTimer += dt * fps;
            int step = Mathf.FloorToInt(walkTimer) % WalkSequence.Length;
            int nextFrame = WalkSequence[step];
            if (nextFrame != currentFrame)
            {
                currentFrame = nextFrame;
                RefreshSprites();
                MinigameAudioController.EnsureInstance()?.PlayStep();
            }

            float bob = Mathf.Abs(Mathf.Sin(walkTimer * Mathf.PI * 0.5f)) * 4f;
            ApplyTransformState(bob);
        }

        public void ResetIdle()
        {
            walkTimer = 0f;
            if (currentFrame != 0)
            {
                currentFrame = 0;
                RefreshSprites();
            }
            ApplyTransformState(0f);
        }

        public void SetSeated(bool seated)
        {
            isSeated = seated;
            if (seated)
            {
                walkTimer = 0f;
                currentFrame = 0;
                RefreshSprites();
            }
            ApplyTransformState(0f);
        }

        public void ShowSpeechTag(string text, TMP_FontAsset font, Color bgColor, float duration = 1.5f, float xOffset = 0f)
        {
            if (rootRt == null) return;
            bool isAlertRed = bgColor.r > 0.65f && bgColor.g < 0.30f;
            bool useCampusBubble = defaultBubbleSprite != null;
            Color inkColor = useCampusBubble
                ? (isAlertRed ? new Color(0.62f, 0.14f, 0.10f, 1f) : new Color(0.24f, 0.16f, 0.10f, 1f))
                : Color.white;

            if (speechRoot == null)
            {
                var bgImg = UiFactory.CreatePanel("SpeechTag", rootRt,
                    useCampusBubble ? Color.white : bgColor,
                    useCampusBubble ? defaultBubbleSprite : null, false);
                var rt = bgImg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(xOffset, 6f);
                rt.sizeDelta = useCampusBubble ? new Vector2(162f, 50f) : new Vector2(156f, 44f);

                speechRect = rt;
                speechBg = bgImg;
                speechRoot = bgImg.gameObject;
                speechText = UiFactory.CreateText("Text", rt, text, font, 12f,
                    inkColor, TextAlignmentOptions.Center, FontStyles.Bold);
                speechText.enableAutoSizing = true;
                speechText.fontSizeMin = 9.5f;
                speechText.fontSizeMax = 12.5f;
                if (useCampusBubble)
                {
                    speechText.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
                    speechText.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
                    speechText.rectTransform.offsetMin = Vector2.zero;
                    speechText.rectTransform.offsetMax = Vector2.zero;
                }
                else
                {
                    UiFactory.StretchFill(speechText.rectTransform, 12f, 12f, 12f, 5f);
                }
            }
            else
            {
                if (speechRect != null) speechRect.anchoredPosition = new Vector2(xOffset, 6f);
                if (speechBg != null)
                {
                    speechBg.sprite = useCampusBubble ? defaultBubbleSprite : null;
                    speechBg.color = useCampusBubble ? Color.white : bgColor;
                }
                if (font != null && speechText != null) speechText.font = font;
                if (speechText != null) speechText.color = inkColor;
            }

            if (speechText != null) speechText.text = text;
            speechRoot.SetActive(!string.IsNullOrEmpty(text));
            speechHideTimer = duration;
            speechPopTimer = 0.16f;
            if (!string.IsNullOrEmpty(text))
                MinigameAudioController.EnsureInstance()?.PlayNpcChatter();
        }

        public void HideSpeechTag()
        {
            speechHideTimer = 0f;
            if (speechRoot != null) speechRoot.SetActive(false);
        }

        void Update()
        {
            if (activeAction != CharacterActionState.Locomotion && IsMasterSheetActive)
            {
                int total = MasterCharacterSheetRegistry.GetActionFrameCount(activeAction);
                actionTimer += Time.unscaledDeltaTime * actionFps;
                int raw = Mathf.FloorToInt(actionTimer);
                int next = actionLoop ? ((raw % total) + total) % total : Mathf.Clamp(raw, 0, total - 1);
                if (next != actionFrame)
                {
                    actionFrame = next;
                    RefreshSprites();
                }
            }

            if (speechRoot != null && speechRoot.activeSelf)
            {
                if (speechPopTimer > 0f && speechRect != null)
                {
                    speechPopTimer -= Time.unscaledDeltaTime;
                    float t = 1f - Mathf.Clamp01(speechPopTimer / 0.16f);
                    float s = Mathf.Lerp(0.76f, 1f, Mathf.Sin(t * Mathf.PI * 0.5f));
                    speechRect.localScale = new Vector3(s, s, 1f);
                }
                else if (speechRect != null)
                {
                    speechRect.localScale = Vector3.one;
                }

                if (speechHideTimer > 0f)
                {
                    speechHideTimer -= Time.unscaledDeltaTime;
                    if (speechHideTimer <= 0f)
                        speechRoot.SetActive(false);
                }
            }
        }

        bool HasNativeSeatedSprite()
            => isSeated && (IsMasterSheetActive || (activeOutfit != null
                && activeOutfit.GetRidingForSkin(isTanSkin)?.GetFrame(facing, 0) != null));

        void ApplyTransformState(float walkBob)
        {
            EnsureHierarchyBound();
            if (layersRoot == null) return;
            bool nativeSeated = HasNativeSeatedSprite();
            float snapMul = pixelSnap != null ? pixelSnap.SnappedScaleMultiplier : 1f;
            float sx = (flipX ? -1f : 1f) * snapMul;
            float sy = (isSeated && !nativeSeated ? 0.94f : 1f) * snapMul;
            layersRoot.localScale = new Vector3(sx, sy, 1f);
            float yOffset = isSeated ? (nativeSeated ? 0f : -rootRt.sizeDelta.y * 0.16f) : walkBob;
            if (pixelSnap != null) yOffset = pixelSnap.SnapPositionOffset(yOffset);
            layersRoot.anchoredPosition = new Vector2(0f, yOffset);

            if (layersClipRt != null && seatedClipMask != null)
            {
                bool clipBottom = isSeated && !nativeSeated;
                seatedClipMask.enabled = clipBottom;
                layersClipRt.offsetMin = new Vector2(0f, clipBottom ? rootRt.sizeDelta.y * 0.22f : 0f);
                layersClipRt.offsetMax = Vector2.zero;
            }

            if (seatedLegsRoot != null)
            {
                bool showBent = isSeated && !nativeSeated && facing == 2;
                seatedLegsRoot.gameObject.SetActive(showBent);
                seatedLegsRoot.localScale = new Vector3(sx, 1f, 1f);
            }
        }

        void RefreshSprites()
        {
            EnsureHierarchyBound();

            if (IsMasterSheetActive)
            {
                if (outfitImg != null)
                {
                    Sprite sp = activeAction != CharacterActionState.Locomotion
                        ? MasterCharacterSheetRegistry.GetActionFrame(masterGender, activeAction, facing, actionFrame)
                        : MasterCharacterSheetRegistry.GetLocomotionFrame(masterGender, facing, isSeated ? 0 : currentFrame, false, isSeated);
                    outfitImg.sprite = sp;
                    outfitImg.enabled = sp != null;
                }
                if (hairImg != null) { hairImg.sprite = null; hairImg.enabled = false; }
                if (eyesImg != null) { eyesImg.sprite = null; eyesImg.enabled = false; }
                return;
            }

            if (catalog == null) return;
            bool nativeSeated = HasNativeSeatedSprite();
            int effectiveFrame = isSeated ? 0 : currentFrame;

            if (outfitImg != null && activeOutfit != null)
            {
                outfitImg.sprite = nativeSeated
                    ? activeOutfit.GetRidingForSkin(isTanSkin).GetFrame(facing, 0)
                    : activeOutfit.GetForSkin(isTanSkin)?.GetFrame(facing, effectiveFrame);
                outfitImg.enabled = outfitImg.sprite != null;
            }
            if (hairImg != null && activeHair != null)
            {
                hairImg.sprite = activeHair.GetForSkin(isTanSkin)?.GetFrame(facing, effectiveFrame);
                hairImg.enabled = hairImg.sprite != null;
            }
            if (eyesImg != null)
            {
                Sprite eyeSp = activeEye != null && activeEye.overlay != null
                    ? activeEye.overlay.GetFrame(facing, effectiveFrame)
                    : null;
                eyesImg.sprite = eyeSp;
                eyesImg.enabled = eyeSp != null;
            }
        }

        static CharacterAppearanceCatalog ResolveFallbackCatalog()
        {
            var visuals = FindObjectsByType<LayeredCharacterVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] != null && visuals[i].Catalog != null)
                    return visuals[i].Catalog;
            }
            return null;
        }

        static PlayerProfile CreateDefaultProfile() => new PlayerProfile
        {
            playerName = "Tân Sinh Viên",
            gender = GenderId.Male,
            hairId = GameIds.HAIR_MALE_BUZZ,
            eyeId = GameIds.EYE_ROUND,
            skinId = GameIds.SKIN_LIGHT,
            outfitId = GameIds.OUTFIT_KHTN
        };
    }
}
