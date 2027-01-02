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

        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] PlayerProfile activeProfile;
        HairOption activeHair;
        OutfitOption activeOutfit;
        EyeOption activeEye;
        bool isTanSkin;

        int facing;
        bool flipX;
        int currentFrame;
        float animTimer;
        Vector3 layersHome;
        Vector3 layersBaseScale = Vector3.one;
        bool homeCaptured;
        SpriteRenderer heldItemRenderer;
        SpriteRenderer backpackRenderer;
        SpriteRenderer carriedBoxRenderer;
        Sprite bpDownSprite, bpUpSprite, bpSideSprite;
        Sprite boxDownSprite, boxUpSprite, boxSideSprite;
        bool isSprinting;
        bool wearingBackpack;
        bool carryingBox;
        bool isRidingMotorbike;
        int rideAnimFrame;
        int lastBaseOrder;

        // Unified Master Spritesheet Mode (used for the 2 canonical protagonists: Male Buzz & Female Bob KHTN).
        // Ambient NPCs keep useMasterSheet = false and continue using legacy multi-layer catalog rendering untouched.
        [SerializeField] bool useMasterSheet;
        GenderId masterGender = GenderId.Male;
        CharacterActionState activeAction = CharacterActionState.Locomotion;
        float actionAnimTimer;
        float actionFps = 6f;
        bool actionLoop = true;
        int actionFrame;
        bool actionFinished;
        bool carryPoseOverride;

        public bool IsWearingBackpack => wearingBackpack;
        public bool IsCarryingBox => carryingBox;
        public bool IsSprintingVisual => isSprinting;
        public bool IsRidingMotorbike => isRidingMotorbike;
        public bool IsMasterSheetActive => useMasterSheet && MasterCharacterSheetRegistry.HasMasterSheet(masterGender);
        public GenderId MasterGender => masterGender;
        public CharacterActionState ActiveAction => activeAction;
        public bool IsPlayingAction => activeAction != CharacterActionState.Locomotion;
        public bool IsActionFinished => actionFinished;

        public SpriteRenderer OutfitRenderer => outfitRenderer;
        public SpriteRenderer HairRenderer => hairRenderer;
        public SpriteRenderer EyesRenderer => eyesRenderer;
        public int CurrentFacing => facing;
        public bool CurrentFlipX => flipX;
        public int CurrentFrame => currentFrame;
        public CharacterAppearanceCatalog Catalog => catalog;

        public void ConfigureRenderers(Transform root, SpriteRenderer outfit, SpriteRenderer hair, SpriteRenderer eyes)
        {
            layersRoot = root;
            outfitRenderer = outfit;
            hairRenderer = hair;
            eyesRenderer = eyes;
            if (layersRoot != null)
            {
                layersHome = layersRoot.localPosition;
                layersBaseScale = layersRoot.localScale.sqrMagnitude > 0.001f ? layersRoot.localScale : Vector3.one;
                homeCaptured = true;
            }
        }

        void Awake()
        {
            if (layersRoot != null && !homeCaptured)
            {
                layersHome = layersRoot.localPosition;
                layersBaseScale = layersRoot.localScale.sqrMagnitude > 0.001f ? layersRoot.localScale : Vector3.one;
                homeCaptured = true;
            }
            EnsureProfileBound();
        }

        void EnsureProfileBound()
        {
            if (catalog == null) return;
            if (activeOutfit != null && activeHair != null) return;
            if (activeProfile == null) activeProfile = new PlayerProfile();
            var skin = catalog.FindSkin(activeProfile.skinId);
            isTanSkin = skin != null && skin.isTan;
            activeHair = catalog.FindHair(activeProfile.hairId, activeProfile.gender);
            activeOutfit = catalog.FindOutfit(activeProfile.outfitId);
            activeEye = catalog.FindEye(activeProfile.eyeId);
        }

        public void EnableProtagonistMasterMode(bool enabled)
        {
            if (useMasterSheet == enabled) return;
            useMasterSheet = enabled;
            RefreshSprites();
        }

        public void SetCarryPoseOverride(bool carrying)
        {
            if (carryPoseOverride == carrying) return;
            carryPoseOverride = carrying;
            RefreshSprites();
        }

        /// <summary>
        /// Triggers a standardized multi-frame animation from the protagonist Master Spritesheet
        /// (KneelPack, InteractReach, PhoneUse, CelebrateCheer, Talk, Think, CarryWalk, RideMotorbike).
        /// </summary>
        public void PlayAction(
            CharacterActionState action,
            int overrideFacing = -1,
            bool overrideFlipX = false,
            bool loop = true,
            float customFps = -1f)
        {
            activeAction = action;
            actionLoop = loop;
            actionFps = customFps > 0f ? customFps : MasterCharacterSheetRegistry.GetDefaultActionFps(action);
            actionAnimTimer = 0f;
            actionFrame = 0;
            actionFinished = false;

            if (overrideFacing >= 0)
            {
                facing = Mathf.Clamp(overrideFacing, 0, 2);
                flipX = overrideFlipX;
            }
            else if (overrideFlipX)
            {
                flipX = true;
            }

            if (layersRoot != null && homeCaptured)
            {
                layersRoot.localPosition = layersHome;
                layersRoot.localRotation = Quaternion.identity;
                layersRoot.localScale = layersBaseScale;
            }
            RefreshSprites();
        }

        public void ClearAction()
        {
            if (activeAction == CharacterActionState.Locomotion) return;
            activeAction = CharacterActionState.Locomotion;
            actionAnimTimer = 0f;
            actionFrame = 0;
            actionFinished = false;
            RefreshSprites();
        }

        public void TickActionAnimation(float deltaTime)
        {
            if (activeAction == CharacterActionState.Locomotion) return;
            int totalFrames = MasterCharacterSheetRegistry.GetActionFrameCount(activeAction);
            actionAnimTimer += deltaTime * actionFps;
            int rawIdx = Mathf.FloorToInt(actionAnimTimer);

            int nextFrame;
            if (actionLoop)
            {
                nextFrame = ((rawIdx % totalFrames) + totalFrames) % totalFrames;
            }
            else
            {
                if (rawIdx >= totalFrames - 1)
                {
                    nextFrame = totalFrames - 1;
                    actionFinished = true;
                }
                else
                {
                    nextFrame = Mathf.Max(0, rawIdx);
                }
            }

            if (nextFrame != actionFrame)
            {
                actionFrame = nextFrame;
                RefreshSprites();
            }
        }

        public void ApplyProfile(PlayerProfile profile, CharacterAppearanceCatalog appearanceCatalog)
        {
            catalog = appearanceCatalog;
            activeProfile = profile != null ? profile.Clone() : new PlayerProfile();
            masterGender = activeProfile.gender;
            if (catalog == null && !IsMasterSheetActive) return;

            if (catalog != null)
            {
                var skin = catalog.FindSkin(activeProfile.skinId);
                isTanSkin = skin != null && skin.isTan;
                activeHair = catalog.FindHair(activeProfile.hairId, activeProfile.gender);
                activeOutfit = catalog.FindOutfit(activeProfile.outfitId);
                activeEye = catalog.FindEye(activeProfile.eyeId);
            }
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
            if (hairRenderer != null) hairRenderer.sortingOrder = baseOrder + 2;
            if (eyesRenderer != null) eyesRenderer.sortingOrder = baseOrder + 3;
            UpdateHeldItemPose();
            UpdateBackpackAndBoxPoses();
        }

        public void SetSprintVisual(bool sprinting)
        {
            isSprinting = sprinting;
        }

        public void SetRidingMotorbike(bool riding, int frameIndex = 0)
        {
            int clamped = ((frameIndex % 2) + 2) % 2;
            if (isRidingMotorbike == riding && rideAnimFrame == clamped) return;
            isRidingMotorbike = riding;
            rideAnimFrame = clamped;
            RefreshSprites();
        }

        public void SetWearingBackpack(bool wearing, Sprite downSpr = null, Sprite upSpr = null, Sprite sideSpr = null)
        {
            if (downSpr != null) bpDownSprite = downSpr;
            if (upSpr != null) bpUpSprite = upSpr;
            if (sideSpr != null) bpSideSprite = sideSpr;

            wearingBackpack = wearing && (bpDownSprite != null || bpUpSprite != null || bpSideSprite != null);
            if (!wearingBackpack)
            {
                if (backpackRenderer != null) backpackRenderer.gameObject.SetActive(false);
                return;
            }
            if (backpackRenderer == null)
            {
                var go = new GameObject("WornBackpackSprite");
                go.transform.SetParent(layersRoot != null ? layersRoot : transform, false);
                backpackRenderer = go.AddComponent<SpriteRenderer>();
            }
            backpackRenderer.gameObject.SetActive(true);
            UpdateBackpackAndBoxPoses();
        }

        public void SetCarryingStyrofoamBox(bool carrying, Sprite downSpr = null, Sprite upSpr = null, Sprite sideSpr = null)
        {
            if (downSpr != null) boxDownSprite = downSpr;
            if (upSpr != null) boxUpSprite = upSpr;
            if (sideSpr != null) boxSideSprite = sideSpr;

            carryingBox = carrying && (boxDownSprite != null || boxUpSprite != null || boxSideSprite != null);
            if (!carryingBox)
            {
                if (carriedBoxRenderer != null) carriedBoxRenderer.gameObject.SetActive(false);
                RefreshSprites();
                return;
            }
            if (carriedBoxRenderer == null)
            {
                var go = new GameObject("CarriedStyrofoamBoxSprite");
                go.transform.SetParent(layersRoot != null ? layersRoot : transform, false);
                carriedBoxRenderer = go.AddComponent<SpriteRenderer>();
            }
            carriedBoxRenderer.gameObject.SetActive(true);
            RefreshSprites();
        }

        void UpdateBackpackAndBoxPoses()
        {
            if (backpackRenderer != null && backpackRenderer.gameObject.activeSelf)
            {
                if (facing == 1) // Up: full detailed back view prominently on back (pivot = BottomCenter)
                {
                    backpackRenderer.sprite = bpUpSprite != null ? bpUpSprite : bpDownSprite;
                    backpackRenderer.transform.localPosition = new Vector3(0f, 0.44f, 0f);
                    backpackRenderer.transform.localScale = Vector3.one * 0.86f;
                    backpackRenderer.sortingOrder = lastBaseOrder + 4;
                    backpackRenderer.flipX = false;
                }
                else if (facing == 2) // Side: slim curved side-profile flush on back + shoulder strap on shirt!
                {
                    float backDir = flipX ? 1f : -1f;
                    backpackRenderer.sprite = bpSideSprite != null ? bpSideSprite : bpUpSprite;
                    backpackRenderer.transform.localPosition = new Vector3(0.15f * backDir, 0.44f, 0f);
                    backpackRenderer.transform.localScale = Vector3.one * 0.86f;
                    backpackRenderer.sortingOrder = lastBaseOrder + 1;
                    backpackRenderer.flipX = flipX;
                }
                else // Down: front shoulder straps over shirt (above outfit, below hair)
                {
                    backpackRenderer.sprite = bpDownSprite != null ? bpDownSprite : bpUpSprite;
                    backpackRenderer.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                    backpackRenderer.transform.localScale = Vector3.one * 0.84f;
                    backpackRenderer.sortingOrder = bpDownSprite != null ? lastBaseOrder + 1 : lastBaseOrder - 1;
                    backpackRenderer.flipX = false;
                }
            }

            if (carriedBoxRenderer != null)
            {
                bool showBox = carryingBox && (activeAction == CharacterActionState.Locomotion || activeAction == CharacterActionState.CarryWalk);
                if (carriedBoxRenderer.gameObject.activeSelf != showBox)
                    carriedBoxRenderer.gameObject.SetActive(showBox);
            }

            if (carriedBoxRenderer != null && carriedBoxRenderer.gameObject.activeSelf)
            {
                float boxBob = (currentFrame == 1 || currentFrame == 3) ? 0.032f : 0f;
                if (facing == 1) // Up: clean top-back edge peeking naturally past elbows (no fake hands!)
                {
                    carriedBoxRenderer.sprite = boxUpSprite != null ? boxUpSprite : boxDownSprite;
                    carriedBoxRenderer.transform.localPosition = new Vector3(0f, 0.56f + boxBob, 0f);
                    carriedBoxRenderer.transform.localScale = Vector3.one * 0.84f;
                    carriedBoxRenderer.sortingOrder = lastBaseOrder - 1;
                    carriedBoxRenderer.flipX = false;
                }
                else if (facing == 2) // Side: clean hand-free side box tucked neatly in front of torso
                {
                    float frontDir = flipX ? -1f : 1f;
                    carriedBoxRenderer.sprite = boxSideSprite != null ? boxSideSprite : boxDownSprite;
                    carriedBoxRenderer.transform.localPosition = new Vector3(0.22f * frontDir, 0.48f + boxBob, 0f);
                    carriedBoxRenderer.transform.localScale = Vector3.one * 0.86f;
                    carriedBoxRenderer.sortingOrder = lastBaseOrder + 5;
                    carriedBoxRenderer.flipX = flipX;
                }
                else // Down: clean hand-free foam box held snugly at waist-chest height
                {
                    carriedBoxRenderer.sprite = boxDownSprite != null ? boxDownSprite : boxUpSprite;
                    carriedBoxRenderer.transform.localPosition = new Vector3(0f, 0.44f + boxBob, 0f);
                    carriedBoxRenderer.transform.localScale = Vector3.one * 0.86f;
                    carriedBoxRenderer.sortingOrder = lastBaseOrder + 5;
                    carriedBoxRenderer.flipX = false;
                }
            }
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
                layersBaseScale = layersRoot.localScale.sqrMagnitude > 0.001f ? layersRoot.localScale : Vector3.one;
                homeCaptured = true;
            }

            if (activeAction != CharacterActionState.Locomotion)
            {
                TickActionAnimation(deltaTime);
                UpdateBackpackAndBoxPoses();
                return;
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
                    float bobMult = isSprinting ? 2.1f : (carryingBox ? 1.35f : 1f);
                    float bob = Mathf.Abs(Mathf.Sin(animTimer * Mathf.PI * 0.5f)) * walkBobHeight * bobMult;
                    layersRoot.localPosition = layersHome + Vector3.up * bob;

                    float targetTilt = 0f;
                    if (isSprinting)
                    {
                        float dirTilt = facing == 2 ? (flipX ? 9.5f : -9.5f) : (Mathf.Sin(animTimer * Mathf.PI) * 5.5f);
                        targetTilt = dirTilt;
                    }
                    else if (carryingBox)
                    {
                        targetTilt = Mathf.Sin(animTimer * Mathf.PI * 0.5f) * 3.0f;
                    }
                    layersRoot.localRotation = Quaternion.Lerp(layersRoot.localRotation, Quaternion.Euler(0f, 0f, targetTilt), deltaTime * 16f);

                    Vector3 sprintMul = isSprinting
                        ? new Vector3(1.04f, 0.96f + Mathf.Abs(Mathf.Sin(animTimer * Mathf.PI)) * 0.06f, 1f)
                        : Vector3.one;
                    Vector3 targetScale = Vector3.Scale(layersBaseScale, sprintMul);
                    layersRoot.localScale = Vector3.Lerp(layersRoot.localScale, targetScale, deltaTime * 14f);
                }
                UpdateBackpackAndBoxPoses();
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
                {
                    layersRoot.localPosition = Vector3.Lerp(layersRoot.localPosition, layersHome, deltaTime * 18f);
                    layersRoot.localRotation = Quaternion.Lerp(layersRoot.localRotation, Quaternion.identity, deltaTime * 16f);
                    layersRoot.localScale = Vector3.Lerp(layersRoot.localScale, layersBaseScale, deltaTime * 16f);
                }
                UpdateBackpackAndBoxPoses();
            }
        }

        void RefreshSprites()
        {
            EnsureProfileBound();

            if (IsMasterSheetActive)
            {
                if (outfitRenderer != null)
                {
                    Sprite masterSprite;
                    if (activeAction != CharacterActionState.Locomotion)
                    {
                        masterSprite = MasterCharacterSheetRegistry.GetActionFrame(masterGender, activeAction, facing, actionFrame);
                    }
                    else
                    {
                        bool carrying = carryingBox || carryPoseOverride;
                        int frame = isRidingMotorbike ? rideAnimFrame : currentFrame;
                        masterSprite = MasterCharacterSheetRegistry.GetLocomotionFrame(masterGender, facing, frame, carrying, isRidingMotorbike);
                    }

                    outfitRenderer.sprite = masterSprite;
                    outfitRenderer.enabled = masterSprite != null;
                    outfitRenderer.flipX = flipX;
                }

                if (hairRenderer != null)
                {
                    hairRenderer.sprite = null;
                    hairRenderer.enabled = false;
                }
                if (eyesRenderer != null)
                {
                    eyesRenderer.sprite = null;
                    eyesRenderer.enabled = false;
                }

                UpdateHeldItemPose();
                UpdateBackpackAndBoxPoses();
                return;
            }

            if (outfitRenderer != null && activeOutfit != null)
            {
                outfitRenderer.enabled = true;
                outfitRenderer.sprite = isRidingMotorbike
                    ? activeOutfit.GetRidingForSkin(isTanSkin).GetFrame(facing, rideAnimFrame)
                    : activeOutfit.GetForSkin(isTanSkin).GetFrame(facing, currentFrame);
                outfitRenderer.flipX = flipX;
            }
            if (hairRenderer != null && activeHair != null)
            {
                hairRenderer.enabled = true;
                hairRenderer.sprite = activeHair.GetForSkin(isTanSkin).GetFrame(facing, isRidingMotorbike ? 0 : currentFrame);
                hairRenderer.flipX = flipX;
            }
            if (eyesRenderer != null)
            {
                Sprite eyeSprite = activeEye != null && activeEye.overlay != null
                    ? activeEye.overlay.GetFrame(facing, isRidingMotorbike ? 0 : currentFrame)
                    : null;
                eyesRenderer.sprite = eyeSprite;
                eyesRenderer.enabled = eyeSprite != null;
                eyesRenderer.flipX = flipX;
            }
            UpdateHeldItemPose();
            UpdateBackpackAndBoxPoses();
        }
    }
}
