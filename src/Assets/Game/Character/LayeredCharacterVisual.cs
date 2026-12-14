using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Character
{
    public sealed class LayeredCharacterVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer outfitRenderer;
        [SerializeField] SpriteRenderer hairRenderer;
        [SerializeField] SpriteRenderer eyesRenderer;
        [SerializeField] Transform layersRoot;
        [SerializeField] float walkFps = 8f;
        [SerializeField] float walkBobHeight = 0.025f;

        static readonly int[] WalkSequence = { 1, 2, 3, 0 };

        CharacterAppearanceCatalog catalog;
        PlayerProfile activeProfile;
        HairOption activeHair;
        OutfitOption activeOutfit;
        EyeOption activeEye;
        bool isTanSkin;

        int facing;
        bool flipX;
        int currentFrame;
        float animTimer;
        Vector3 layersHome;
        bool homeCaptured;
        SpriteRenderer heldItemRenderer;
        int lastBaseOrder;

        public SpriteRenderer OutfitRenderer => outfitRenderer;
        public SpriteRenderer HairRenderer => hairRenderer;
        public SpriteRenderer EyesRenderer => eyesRenderer;
        public int CurrentFacing => facing;
        public bool CurrentFlipX => flipX;
        public int CurrentFrame => currentFrame;

        public void ConfigureRenderers(Transform root, SpriteRenderer outfit, SpriteRenderer hair, SpriteRenderer eyes)
        {
            layersRoot = root;
            outfitRenderer = outfit;
            hairRenderer = hair;
            eyesRenderer = eyes;
            if (layersRoot != null)
            {
                layersHome = layersRoot.localPosition;
                homeCaptured = true;
            }
        }

        void Awake()
        {
            if (layersRoot != null && !homeCaptured)
            {
                layersHome = layersRoot.localPosition;
                homeCaptured = true;
            }
        }

        public void ApplyProfile(PlayerProfile profile, CharacterAppearanceCatalog appearanceCatalog)
        {
            catalog = appearanceCatalog;
            activeProfile = profile != null ? profile.Clone() : new PlayerProfile();
            if (catalog == null) return;

            var skin = catalog.FindSkin(activeProfile.skinId);
            isTanSkin = skin != null && skin.isTan;
            activeHair = catalog.FindHair(activeProfile.hairId, activeProfile.gender);
            activeOutfit = catalog.FindOutfit(activeProfile.outfitId);
            activeEye = catalog.FindEye(activeProfile.eyeId);
            RefreshSprites();
        }

        public void SetPose(int newFacing, bool newFlipX, int frameIndex)
        {
            facing = Mathf.Clamp(newFacing, 0, 2);
            flipX = newFlipX;
            currentFrame = ((frameIndex % 4) + 4) % 4;
            RefreshSprites();
        }

        public void SetBaseSortingOrder(int baseOrder)
        {
            lastBaseOrder = baseOrder;
            if (outfitRenderer != null) outfitRenderer.sortingOrder = baseOrder;
            if (hairRenderer != null) hairRenderer.sortingOrder = baseOrder + 1;
            if (eyesRenderer != null) eyesRenderer.sortingOrder = baseOrder + 2;
            UpdateHeldItemPose();
        }

        public void SetHeldItemSprite(Sprite itemSprite)
        {
            if (itemSprite == null)
            {
                if (heldItemRenderer != null) heldItemRenderer.gameObject.SetActive(false);
                return;
            }

            if (heldItemRenderer == null)
            {
                var go = new GameObject("HeldItemSprite");
                go.transform.SetParent(layersRoot != null ? layersRoot : transform, false);
                go.transform.localScale = Vector3.one * 0.95f;
                heldItemRenderer = go.AddComponent<SpriteRenderer>();
            }
            heldItemRenderer.sprite = itemSprite;
            heldItemRenderer.gameObject.SetActive(true);
            UpdateHeldItemPose();
        }

        void UpdateHeldItemPose()
        {
            if (heldItemRenderer == null || !heldItemRenderer.gameObject.activeSelf) return;
            if (facing == 1) // Up: slightly behind right shoulder
            {
                heldItemRenderer.transform.localPosition = new Vector3(0.24f, 0.50f, 0f);
                heldItemRenderer.sortingOrder = lastBaseOrder - 1;
            }
            else if (facing == 2) // Side: held out in front of chest
            {
                float dir = flipX ? -1f : 1f;
                heldItemRenderer.transform.localPosition = new Vector3(0.27f * dir, 0.56f, 0f);
                heldItemRenderer.sortingOrder = lastBaseOrder + 4;
            }
            else // Down: held clearly in right hand in front
            {
                heldItemRenderer.transform.localPosition = new Vector3(0.25f, 0.54f, 0f);
                heldItemRenderer.sortingOrder = lastBaseOrder + 4;
            }
        }

        public void TickAnimation(bool moving, float deltaTime)
        {
            if (layersRoot != null && !homeCaptured)
            {
                layersHome = layersRoot.localPosition;
                homeCaptured = true;
            }

            if (moving)
            {
                animTimer += deltaTime * walkFps;
                int step = Mathf.FloorToInt(animTimer) % WalkSequence.Length;
                int nextFrame = WalkSequence[step];
                if (nextFrame != currentFrame)
                {
                    currentFrame = nextFrame;
                    RefreshSprites();
                }
                if (layersRoot != null)
                {
                    float bob = Mathf.Abs(Mathf.Sin(animTimer * Mathf.PI * 0.5f)) * walkBobHeight;
                    layersRoot.localPosition = layersHome + Vector3.up * bob;
                }
            }
            else
            {
                animTimer = 0f;
                if (currentFrame != 0)
                {
                    currentFrame = 0;
                    RefreshSprites();
                }
                if (layersRoot != null)
                    layersRoot.localPosition = Vector3.Lerp(layersRoot.localPosition, layersHome, deltaTime * 18f);
            }
        }

        void RefreshSprites()
        {
            if (outfitRenderer != null && activeOutfit != null)
            {
                outfitRenderer.sprite = activeOutfit.GetForSkin(isTanSkin).GetFrame(facing, currentFrame);
                outfitRenderer.flipX = flipX;
            }
            if (hairRenderer != null && activeHair != null)
            {
                hairRenderer.sprite = activeHair.GetForSkin(isTanSkin).GetFrame(facing, currentFrame);
                hairRenderer.flipX = flipX;
            }
            if (eyesRenderer != null)
            {
                Sprite eyeSprite = activeEye != null && activeEye.overlay != null
                    ? activeEye.overlay.GetFrame(facing, currentFrame)
                    : null;
                eyesRenderer.sprite = eyeSprite;
                eyesRenderer.enabled = eyeSprite != null;
                eyesRenderer.flipX = flipX;
            }
            UpdateHeldItemPose();
        }
    }
}
