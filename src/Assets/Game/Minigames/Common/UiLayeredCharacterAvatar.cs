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

        RectTransform rootRt;
        RectTransform layersRoot;
        Image shadowImg;
        Image outfitImg;
        Image hairImg;
        Image eyesImg;

        GameObject speechRoot;
        Image speechBg;
        TextMeshProUGUI speechText;
        float speechHideTimer;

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

        public bool HasValidSprites => outfitImg != null && outfitImg.sprite != null;
        public int CurrentFacing => facing;
        public bool IsSeated => isSeated;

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

            var layersGo = new GameObject("LayersRoot", typeof(RectTransform));
            layersGo.transform.SetParent(rootRt, false);
            layersRoot = layersGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(layersRoot);

            outfitImg = CreateLayer("Outfit", layersRoot);
            hairImg = CreateLayer("Hair", layersRoot);
            eyesImg = CreateLayer("Eyes", layersRoot);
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

        public void ApplyPlayerOrDefaultProfile(CharacterAppearanceCatalog appearanceCatalog)
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            ApplyProfile(slot != null ? slot.profile : null, appearanceCatalog);
        }

        public void ApplyProfile(PlayerProfile profile, CharacterAppearanceCatalog appearanceCatalog)
        {
            catalog = appearanceCatalog != null ? appearanceCatalog : ResolveFallbackCatalog();
            activeProfile = profile != null ? profile.Clone() : CreateDefaultProfile();
            if (catalog == null)
            {
                if (outfitImg != null) outfitImg.enabled = false;
                if (hairImg != null) hairImg.enabled = false;
                if (eyesImg != null) eyesImg.enabled = false;
                return;
            }

            var skin = catalog.FindSkin(activeProfile.skinId);
            isTanSkin = skin != null && skin.isTan;
            activeHair = catalog.FindHair(activeProfile.hairId, activeProfile.gender);
            activeOutfit = catalog.FindOutfit(activeProfile.outfitId);
            activeEye = catalog.FindEye(activeProfile.eyeId);
            RefreshSprites();
        }

        public void SetFacing(int newFacing, bool newFlipX, int frameIndex = 0)
        {
            facing = Mathf.Clamp(newFacing, 0, 2);
            flipX = newFlipX;
            currentFrame = ((frameIndex % 4) + 4) % 4;
            ApplyTransformState(0f);
            RefreshSprites();
        }

        public void TickWalk(float dt, float fps = 8f)
        {
            walkTimer += dt * fps;
            int step = Mathf.FloorToInt(walkTimer) % WalkSequence.Length;
            int nextFrame = WalkSequence[step];
            if (nextFrame != currentFrame)
            {
                currentFrame = nextFrame;
                RefreshSprites();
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

        public void ShowSpeechTag(string text, TMP_FontAsset font, Color bgColor, float duration = 1.5f)
        {
            if (rootRt == null) return;
            if (speechRoot == null)
            {
                var bgImg = UiFactory.CreatePanel("SpeechTag", rootRt, bgColor, null, false);
                var rt = bgImg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 6f);
                rt.sizeDelta = new Vector2(180f, 34f);

                speechBg = bgImg;
                speechRoot = bgImg.gameObject;
                speechText = UiFactory.CreateText("Text", rt, text, font, 12.5f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(speechText.rectTransform, 6f, 2f, 6f, 2f);
            }
            else
            {
                if (speechBg != null) speechBg.color = bgColor;
                if (font != null && speechText != null) speechText.font = font;
            }

            if (speechText != null) speechText.text = text;
            speechRoot.SetActive(!string.IsNullOrEmpty(text));
            speechHideTimer = duration;
        }

        public void HideSpeechTag()
        {
            speechHideTimer = 0f;
            if (speechRoot != null) speechRoot.SetActive(false);
        }

        void Update()
        {
            if (speechRoot != null && speechRoot.activeSelf && speechHideTimer > 0f)
            {
                speechHideTimer -= Time.unscaledDeltaTime;
                if (speechHideTimer <= 0f)
                    speechRoot.SetActive(false);
            }
        }

        void ApplyTransformState(float walkBob)
        {
            if (layersRoot == null) return;
            float sx = flipX ? -1f : 1f;
            float sy = isSeated ? 0.88f : 1f;
            layersRoot.localScale = new Vector3(sx, sy, 1f);
            float yOffset = isSeated ? -rootRt.sizeDelta.y * 0.14f : walkBob;
            layersRoot.anchoredPosition = new Vector2(0f, yOffset);
        }

        void RefreshSprites()
        {
            if (catalog == null) return;
            if (outfitImg != null && activeOutfit != null)
            {
                outfitImg.sprite = activeOutfit.GetForSkin(isTanSkin)?.GetFrame(facing, currentFrame);
                outfitImg.enabled = outfitImg.sprite != null;
            }
            if (hairImg != null && activeHair != null)
            {
                hairImg.sprite = activeHair.GetForSkin(isTanSkin)?.GetFrame(facing, currentFrame);
                hairImg.enabled = hairImg.sprite != null;
            }
            if (eyesImg != null)
            {
                Sprite eyeSp = activeEye != null && activeEye.overlay != null
                    ? activeEye.overlay.GetFrame(facing, currentFrame)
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
