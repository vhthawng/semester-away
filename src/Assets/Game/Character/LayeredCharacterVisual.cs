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
            if (outfitRenderer != null) outfitRenderer.sortingOrder = baseOrder;
            if (hairRenderer != null) hairRenderer.sortingOrder = baseOrder + 1;
            if (eyesRenderer != null) eyesRenderer.sortingOrder = baseOrder + 2;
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
        }
    }
}
