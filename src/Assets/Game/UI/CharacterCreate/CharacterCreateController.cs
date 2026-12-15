using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.UI
{
    public sealed class CharacterCreateController : MonoBehaviour
    {
        [Serializable]
        public sealed class IconCardBinding
        {
            public string id;
            public UnityEngine.UI.Button button;
            public UnityEngine.UI.Image background;
            public UnityEngine.UI.Image icon;
            public TextMeshProUGUI caption;
        }

        [Header("Data & Preview")]
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] LayeredCharacterVisual previewVisual;
        [SerializeField] TMP_FontAsset displayFont;
        [SerializeField] TMP_FontAsset bodyFont;
        [SerializeField] TMP_FontAsset bodyFontBold;

        [Header("Cozy Wood UI Sprites")]
        [SerializeField] Sprite woodButtonNormalSprite;
        [SerializeField] Sprite woodButtonSelectedSprite;
        [SerializeField] Sprite greenButtonPrimarySprite;
        [SerializeField] Sprite slotNormalSprite;
        [SerializeField] Sprite slotSelectedSprite;

        [Header("Name Input")]
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] TextMeshProUGUI nameErrorText;

        [Header("Preview Stage Labels & Controls")]
        [SerializeField] TextMeshProUGUI previewNameText;
        [SerializeField] TextMeshProUGUI previewMetaText;
        [SerializeField] UnityEngine.UI.Button rotateLeftButton;
        [SerializeField] UnityEngine.UI.Button rotateRightButton;
        [SerializeField] UnityEngine.UI.Button toggleWalkButton;
        [SerializeField] UnityEngine.UI.Image toggleWalkImage;

        [Header("Gender Controls")]
        [SerializeField] UnityEngine.UI.Button maleButton;
        [SerializeField] UnityEngine.UI.Image maleBg;
        [SerializeField] TextMeshProUGUI maleLabel;
        [SerializeField] UnityEngine.UI.Button femaleButton;
        [SerializeField] UnityEngine.UI.Image femaleBg;
        [SerializeField] TextMeshProUGUI femaleLabel;

        [Header("Visual Icon Card Containers")]
        [SerializeField] Transform hairCardsContainer;
        [SerializeField] Transform eyeCardsContainer;
        [SerializeField] Transform skinCardsContainer;
        [SerializeField] Transform outfitCardsContainer;

        [Header("Hometown Controls")]
        [SerializeField] UnityEngine.UI.Button binhDinhButton;
        [SerializeField] UnityEngine.UI.Image binhDinhBg;
        [SerializeField] TextMeshProUGUI binhDinhTitle;
        [SerializeField] UnityEngine.UI.Button quangNgaiButton;
        [SerializeField] UnityEngine.UI.Image quangNgaiBg;
        [SerializeField] TextMeshProUGUI quangNgaiTitle;

        [Header("Footer Actions")]
        [SerializeField] UnityEngine.UI.Button cancelButton;
        [SerializeField] UnityEngine.UI.Button confirmButton;
        [SerializeField] UnityEngine.UI.Image confirmBg;
        [SerializeField] TextMeshProUGUI confirmLabel;
        [SerializeField] TextMeshProUGUI statusNoticeText;

        readonly List<IconCardBinding> hairCards = new List<IconCardBinding>();
        readonly List<IconCardBinding> eyeCards = new List<IconCardBinding>();
        readonly List<IconCardBinding> skinCards = new List<IconCardBinding>();
        readonly List<IconCardBinding> outfitCards = new List<IconCardBinding>();

        PlayerProfile draft = new PlayerProfile();
        int previewDirStep; // 0=Front, 1=Right, 2=Back, 3=Left
        int previewFacing;
        bool previewFlipX;
        bool previewWalking = true;

        public PlayerProfile Draft => draft;
        public CharacterAppearanceCatalog Catalog => catalog;
        public LayeredCharacterVisual PreviewVisual => previewVisual;
        public UnityEngine.UI.Button ConfirmButton => confirmButton;
        public TMP_InputField NameInput => nameInput;
        public int OutfitCardCount => outfitCards.Count;
        public int HairCardCount => hairCards.Count;
        public int EyeCardCount => eyeCards.Count;
        public int SkinCardCount => skinCards.Count;

        public void WireReferences(
            CharacterAppearanceCatalog appearanceCatalog,
            LayeredCharacterVisual preview,
            TMP_FontAsset dispFont,
            TMP_FontAsset bdFont,
            TMP_FontAsset bdFontBold,
            Sprite woodNormal,
            Sprite woodSelected,
            Sprite greenPrimary,
            Sprite slotNormal,
            Sprite slotSelected,
            TMP_InputField nameField,
            TextMeshProUGUI nameErr,
            TextMeshProUGUI previewName,
            TextMeshProUGUI previewMeta,
            UnityEngine.UI.Button rotLeftBtn,
            UnityEngine.UI.Button rotRightBtn,
            UnityEngine.UI.Button walkBtn,
            UnityEngine.UI.Image walkImg,
            UnityEngine.UI.Button mBtn,
            UnityEngine.UI.Image mBg,
            TextMeshProUGUI mLbl,
            UnityEngine.UI.Button fBtn,
            UnityEngine.UI.Image fBg,
            TextMeshProUGUI fLbl,
            Transform hairContainer,
            Transform eyeContainer,
            Transform skinContainer,
            Transform outfitContainer,
            UnityEngine.UI.Button bdBtn,
            UnityEngine.UI.Image bdBg,
            TextMeshProUGUI bdTitle,
            UnityEngine.UI.Button qnBtn,
            UnityEngine.UI.Image qnBg,
            TextMeshProUGUI qnTitle,
            UnityEngine.UI.Button backBtn,
            UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Image startBg,
            TextMeshProUGUI startLbl,
            TextMeshProUGUI statusTxt)
        {
            catalog = appearanceCatalog;
            previewVisual = preview;
            displayFont = dispFont;
            bodyFont = bdFont;
            bodyFontBold = bdFontBold;
            woodButtonNormalSprite = woodNormal;
            woodButtonSelectedSprite = woodSelected;
            greenButtonPrimarySprite = greenPrimary;
            slotNormalSprite = slotNormal;
            slotSelectedSprite = slotSelected;
            nameInput = nameField;
            nameErrorText = nameErr;
            previewNameText = previewName;
            previewMetaText = previewMeta;
            rotateLeftButton = rotLeftBtn;
            rotateRightButton = rotRightBtn;
            toggleWalkButton = walkBtn;
            toggleWalkImage = walkImg;
            maleButton = mBtn;
            maleBg = mBg;
            maleLabel = mLbl;
            femaleButton = fBtn;
            femaleBg = fBg;
            femaleLabel = fLbl;
            hairCardsContainer = hairContainer;
            eyeCardsContainer = eyeContainer;
            skinCardsContainer = skinContainer;
            outfitCardsContainer = outfitContainer;
            binhDinhButton = bdBtn;
            binhDinhBg = bdBg;
            binhDinhTitle = bdTitle;
            quangNgaiButton = qnBtn;
            quangNgaiBg = qnBg;
            quangNgaiTitle = qnTitle;
            cancelButton = backBtn;
            confirmButton = startBtn;
            confirmBg = startBg;
            confirmLabel = startLbl;
            statusNoticeText = statusTxt;
        }

        void Awake()
        {
            draft = new PlayerProfile
            {
                playerName = "",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            };
        }

        void Start()
        {
            BuildDynamicVisualCards();
            BindListeners();
            if (nameInput != null) nameInput.text = draft.playerName;
            SetPreviewDirection(0, false);
            RefreshAllUi();
        }

        void Update()
        {
            if (previewVisual != null)
                previewVisual.TickAnimation(previewWalking, Time.deltaTime);
        }

        void BindListeners()
        {
            if (nameInput != null) nameInput.onValueChanged.AddListener(OnNameChanged);
            if (rotateLeftButton != null) rotateLeftButton.onClick.AddListener(() => RotatePreview(-1));
            if (rotateRightButton != null) rotateRightButton.onClick.AddListener(() => RotatePreview(1));
            if (toggleWalkButton != null) toggleWalkButton.onClick.AddListener(() => SetPreviewWalking(!previewWalking));

            if (maleButton != null) maleButton.onClick.AddListener(() => SelectGender(GenderId.Male));
            if (femaleButton != null) femaleButton.onClick.AddListener(() => SelectGender(GenderId.Female));

            if (binhDinhButton != null) binhDinhButton.onClick.AddListener(() => SelectHometown(HometownId.BinhDinh));
            if (quangNgaiButton != null) quangNgaiButton.onClick.AddListener(() => SelectHometown(HometownId.QuangNgai));
            if (cancelButton != null) cancelButton.onClick.AddListener(ClickCancel);
            if (confirmButton != null) confirmButton.onClick.AddListener(() => ClickConfirm());
        }

        void BuildDynamicVisualCards()
        {
            RebuildHairCardsForGender();
            BuildEyeCards();
            BuildSkinCards();
            BuildOutfitCards();
        }

        void ClearChildren(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);
        }

        void RebuildHairCardsForGender()
        {
            hairCards.Clear();
            ClearChildren(hairCardsContainer);
            if (hairCardsContainer == null || catalog == null) return;

            var hairs = catalog.GetHairsForGender(draft.gender);
            foreach (var h in hairs)
            {
                string capturedId = h.id;
                var btn = UiFactory.CreateCozySlotCard("Hair_" + capturedId, hairCardsContainer, h.icon, h.displayName,
                    bodyFontBold != null ? bodyFontBold : bodyFont, slotNormalSprite, out var bg, out var ic, out var cap, 38f, 11.5f);
                var le = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = 1f;
                le.minHeight = 76f;
                le.preferredHeight = 78f;
                btn.onClick.AddListener(() => SelectHair(capturedId));
                hairCards.Add(new IconCardBinding { id = capturedId, button = btn, background = bg, icon = ic, caption = cap });
            }
        }

        void BuildEyeCards()
        {
            eyeCards.Clear();
            ClearChildren(eyeCardsContainer);
            if (eyeCardsContainer == null || catalog == null) return;

            foreach (var e in catalog.eyes)
            {
                string capturedId = e.id;
                var btn = UiFactory.CreateCozySlotCard("Eye_" + capturedId, eyeCardsContainer, e.icon, e.displayName,
                    bodyFontBold != null ? bodyFontBold : bodyFont, slotNormalSprite, out var bg, out var ic, out var cap, 38f, 11.5f);
                var le = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = 1f;
                le.minHeight = 76f;
                le.preferredHeight = 78f;
                btn.onClick.AddListener(() => SelectEye(capturedId));
                eyeCards.Add(new IconCardBinding { id = capturedId, button = btn, background = bg, icon = ic, caption = cap });
            }
        }

        void BuildSkinCards()
        {
            skinCards.Clear();
            ClearChildren(skinCardsContainer);
            if (skinCardsContainer == null || catalog == null) return;

            foreach (var s in catalog.skins)
            {
                string capturedId = s.id;
                var btn = UiFactory.CreateCozySlotCard("Skin_" + capturedId, skinCardsContainer, s.icon, s.displayName,
                    bodyFontBold != null ? bodyFontBold : bodyFont, slotNormalSprite, out var bg, out var ic, out var cap, 36f, 11.5f);
                var le = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = 1f;
                le.minHeight = 76f;
                le.preferredHeight = 78f;
                btn.onClick.AddListener(() => SelectSkin(capturedId));
                skinCards.Add(new IconCardBinding { id = capturedId, button = btn, background = bg, icon = ic, caption = cap });
            }
        }

        void BuildOutfitCards()
        {
            outfitCards.Clear();
            ClearChildren(outfitCardsContainer);
            if (outfitCardsContainer == null || catalog == null) return;

            foreach (var o in catalog.outfits)
            {
                if (o == null || string.IsNullOrEmpty(o.id)) continue;
                string capturedId = o.id;
                var btn = UiFactory.CreateCozySlotCard("Outfit_" + capturedId, outfitCardsContainer, o.icon, o.displayName,
                    bodyFontBold != null ? bodyFontBold : bodyFont, slotNormalSprite, out var bg, out var ic, out var cap, 42f, 11.5f);
                var le = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = 1f;
                le.minHeight = 80f;
                le.preferredHeight = 82f;
                btn.onClick.AddListener(() => SelectOutfit(capturedId));
                outfitCards.Add(new IconCardBinding { id = capturedId, button = btn, background = bg, icon = ic, caption = cap });
            }
        }

        public bool AllVisualIconsAssigned()
        {
            bool Check(List<IconCardBinding> list)
            {
                if (list.Count == 0) return false;
                foreach (var c in list)
                    if (c.icon == null || c.icon.sprite == null) return false;
                return true;
            }
            return Check(hairCards) && Check(eyeCards) && Check(skinCards) && Check(outfitCards);
        }

        public void SetNameValue(string rawName)
        {
            if (nameInput != null && nameInput.text != rawName)
                nameInput.text = rawName ?? "";
            OnNameChanged(rawName ?? "");
        }

        void OnNameChanged(string value)
        {
            draft.playerName = PlayerProfile.NormalizeName(value);
            if (statusNoticeText != null) statusNoticeText.text = "";
            RefreshValidationAndPreviewLabels();
        }

        public void SelectGender(GenderId gender)
        {
            bool changed = draft.gender != gender;
            draft.gender = gender;
            if (catalog != null)
            {
                var hairs = catalog.GetHairsForGender(gender);
                if (hairs.Count > 0 && !hairs.Exists(h => h.id == draft.hairId))
                    draft.hairId = hairs[0].id;
            }
            if (changed) RebuildHairCardsForGender();
            RefreshAllUi();
        }

        public void SelectHair(string hairId)
        {
            draft.hairId = hairId;
            RefreshAllUi();
        }

        public void SelectEye(string eyeId)
        {
            draft.eyeId = eyeId;
            RefreshAllUi();
        }

        public void SelectSkin(string skinId)
        {
            draft.skinId = skinId;
            RefreshAllUi();
        }

        public void SelectOutfit(string outfitId)
        {
            draft.outfitId = outfitId;
            RefreshAllUi();
        }

        public void SelectHometown(HometownId hometown)
        {
            draft.hometown = hometown;
            RefreshAllUi();
        }

        public void RotatePreview(int delta)
        {
            previewDirStep = ((previewDirStep + delta) % 4 + 4) % 4;
            switch (previewDirStep)
            {
                case 0: SetPreviewDirection(0, false); break;
                case 1: SetPreviewDirection(2, false); break;
                case 2: SetPreviewDirection(1, false); break;
                default: SetPreviewDirection(2, true); break;
            }
        }

        public void SetPreviewDirection(int facing, bool flipX)
        {
            previewFacing = Mathf.Clamp(facing, 0, 2);
            previewFlipX = flipX;
            previewDirStep = previewFacing == 0 ? 0 : (previewFacing == 1 ? 2 : (previewFlipX ? 3 : 1));
            if (previewVisual != null)
                previewVisual.SetPose(previewFacing, previewFlipX, previewVisual.CurrentFrame);
        }

        public void SetPreviewWalking(bool walking)
        {
            previewWalking = walking;
            if (toggleWalkImage != null)
                toggleWalkImage.color = previewWalking ? Color.white : new Color(0.76f, 0.72f, 0.66f, 1f);
        }

        public void ClickCancel()
        {
            var session = GameSession.Instance;
            session.CancelNewCharacterFlow();
            if (!string.IsNullOrEmpty(session.ReturnSceneName) && Application.CanStreamedLevelBeLoaded(session.ReturnSceneName))
            {
                SceneManager.LoadScene(session.ReturnSceneName);
            }
            else if (statusNoticeText != null)
            {
                statusNoticeText.text = session.PendingExistingSlot != null
                    ? $"Đã hủy tạo mới — giữ nguyên lượt cũ của {session.PendingExistingSlot.profile.playerName}."
                    : "Đã hủy nháp tạo nhân vật.";
            }
        }

        public bool ClickConfirm()
        {
            if (!PlayerProfile.IsValidName(nameInput != null ? nameInput.text : draft.playerName, out string err))
            {
                if (nameErrorText != null) nameErrorText.text = err;
                return false;
            }
            draft.playerName = PlayerProfile.NormalizeName(nameInput != null ? nameInput.text : draft.playerName);
            var session = GameSession.Instance;
            var committed = session.CommitNewCharacter(draft);
            if (committed == null)
            {
                if (statusNoticeText != null) statusNoticeText.text = "Không thể lưu lượt chơi mới. Vui lòng thử lại.";
                return false;
            }
            string targetScene = !string.IsNullOrEmpty(session.NextSceneAfterCreate) && Application.CanStreamedLevelBeLoaded(session.NextSceneAfterCreate)
                ? session.NextSceneAfterCreate
                : GameIds.SCENE_DORM_STREET;
            if (Application.CanStreamedLevelBeLoaded(targetScene))
                SceneManager.LoadScene(targetScene);
            return true;
        }

        void RefreshAllUi()
        {
            if (statusNoticeText != null) statusNoticeText.text = "";
            if (previewVisual != null && catalog != null)
            {
                previewVisual.ApplyProfile(draft, catalog);
                previewVisual.SetPose(previewFacing, previewFlipX, previewVisual.CurrentFrame);
            }

            SetWoodToggle(maleBg, maleLabel, draft.gender == GenderId.Male);
            SetWoodToggle(femaleBg, femaleLabel, draft.gender == GenderId.Female);

            StyleIconCardGroup(hairCards, draft.hairId);
            StyleIconCardGroup(eyeCards, draft.eyeId);
            StyleIconCardGroup(skinCards, draft.skinId);
            StyleIconCardGroup(outfitCards, draft.outfitId);

            SetHometownCard(binhDinhBg, binhDinhTitle, draft.hometown == HometownId.BinhDinh);
            SetHometownCard(quangNgaiBg, quangNgaiTitle, draft.hometown == HometownId.QuangNgai);

            if (toggleWalkImage != null)
                toggleWalkImage.color = previewWalking ? Color.white : new Color(0.76f, 0.72f, 0.66f, 1f);

            RefreshValidationAndPreviewLabels();
        }

        void StyleIconCardGroup(List<IconCardBinding> cards, string selectedId)
        {
            foreach (var c in cards)
            {
                bool active = c.id == selectedId;
                if (c.background != null)
                    c.background.sprite = active ? slotSelectedSprite : slotNormalSprite;
                if (c.caption != null)
                    c.caption.color = active ? UiTheme.WoodBrown : UiTheme.InkSecondary;
            }
        }

        void RefreshValidationAndPreviewLabels()
        {
            string raw = nameInput != null ? nameInput.text : draft.playerName;
            bool valid = PlayerProfile.IsValidName(raw, out string err);
            if (nameErrorText != null)
            {
                nameErrorText.text = valid ? "" : err;
                nameErrorText.gameObject.SetActive(!valid);
            }
            if (confirmButton != null) confirmButton.interactable = valid;
            if (confirmBg != null)
            {
                confirmBg.sprite = valid ? greenButtonPrimarySprite : woodButtonNormalSprite;
                confirmBg.color = valid ? Color.white : UiTheme.DisabledTint;
            }
            if (confirmLabel != null) confirmLabel.color = valid ? UiTheme.InkOnDark : UiTheme.DisabledInk;

            if (previewNameText != null)
                previewNameText.text = valid ? PlayerProfile.NormalizeName(raw) : "Tân sinh viên";
            if (previewMetaText != null)
                previewMetaText.text = $"{GameIds.GenderDisplayName(draft.gender)}  ·  Quê: {GameIds.HometownDisplayName(draft.hometown)}";
        }

        void SetWoodToggle(UnityEngine.UI.Image bg, TextMeshProUGUI label, bool active)
        {
            if (bg != null)
                bg.sprite = active ? woodButtonSelectedSprite : woodButtonNormalSprite;
            if (label != null)
                label.color = active ? UiTheme.WoodBrown : UiTheme.InkOnWood;
        }

        void SetHometownCard(UnityEngine.UI.Image bg, TextMeshProUGUI title, bool active)
        {
            if (bg != null)
                bg.sprite = active ? slotSelectedSprite : slotNormalSprite;
            if (title != null)
                title.color = active ? UiTheme.ForestDeep : UiTheme.InkPrimary;
        }
    }
}
