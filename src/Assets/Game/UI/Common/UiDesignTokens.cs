using UnityEngine;

namespace HocKyDauTien.Game.UI
{
    public enum UiFrameRole
    {
        ModalCard,
        SubCard,
        SelectedCard,
        HeaderStrip,
        PrimaryButton,
        SecondaryButton,
        SelectedButton,
        KeyCapBadge,
        InputField
    }

    /// <summary>
    /// Shared design tokens for the project's translucent thin-wood frame style
    /// (ThinWoodPanel smoked glass + warm wood border, crisp light ink, left-aligned structured rows).
    /// </summary>
    public static class UiDesignTokens
    {
        public const float ModalPaddingH = 26f;
        public const float ModalPaddingV = 20f;
        public const float RowSpacing = 10f;
        public const float HeaderHeight = 42f;
        public const float FooterHeight = 52f;

        public const float TitleFontSize = 20f;
        public const float SectionFontSize = 15f;
        public const float BodyFontSize = 14.5f;
        public const float CaptionFontSize = 12.5f;

        public static readonly Color ModalBackdrop = new Color(0.05f, 0.04f, 0.03f, 0.46f);
        public static readonly Color PrimaryButtonTint = new Color(1f, 0.84f, 0.48f, 1f);
        public static readonly Color RowGlassTint = new Color(0.06f, 0.05f, 0.04f, 0.36f);
        public static readonly Color RowHighlightGlassTint = new Color(0.32f, 0.24f, 0.10f, 0.44f);
        public static readonly Color TagPillTint = new Color(0.96f, 0.78f, 0.38f, 0.22f);
        public static readonly Color TagLabelInk = new Color(1f, 0.88f, 0.56f, 1f);
        public static readonly Color SubtleDivider = new Color(0.96f, 0.78f, 0.40f, 0.32f);

        static Sprite thinWoodPanel;
        static Sprite roundedPanel;

        public static Sprite ThinWoodPanel => LoadCached(ref thinWoodPanel, "UI/ThinWoodPanel");
        public static Sprite RoundedPanel => roundedPanel != null ? roundedPanel : roundedPanel = Resources.Load<Sprite>("UI/UiRoundedPanel");

        public static Sprite SpriteForRole(UiFrameRole role) => ThinWoodPanel;

        static Sprite LoadCached(ref Sprite cache, string resPath)
        {
            if (cache != null) return cache;
            cache = Resources.Load<Sprite>(resPath);
            return cache;
        }
    }
}
