using UnityEngine;

namespace HocKyDauTien.Game.UI
{
    public static class UiTheme
    {
        // Warm Cozy Wood & Campus Life-Sim Palette (Mẫu 2)
        public static readonly Color ModalBackdropTint = new Color(0.11f, 0.08f, 0.05f, 0.34f);
        public static readonly Color PanelPaper = Hex("#FAF3E0");
        public static readonly Color PanelSoft = Hex("#F1E4C8");

        public static readonly Color ForestDeep = Hex("#24573A");
        public static readonly Color ForestMid = Hex("#2F6D49");
        public static readonly Color NavyKhtn = Hex("#1C3B69");
        public static readonly Color AccentGold = Hex("#E5A832");
        public static readonly Color WoodBrown = Hex("#5A361C");
        public static readonly Color WoodWarm = Hex("#7B4D2A");

        public static readonly Color InkPrimary = Hex("#452915");
        public static readonly Color InkSecondary = Hex("#7A583B");
        public static readonly Color InkOnDark = Hex("#FFF9EB");
        public static readonly Color InkOnWood = Hex("#FFF7E4");
        public static readonly Color BannerGold = Hex("#FFE9A8");
        public static readonly Color ErrorText = Hex("#B83227");
        public static readonly Color DisabledTint = new Color(0.74f, 0.70f, 0.65f, 0.85f);
        public static readonly Color DisabledInk = Hex("#8A7D70");

        // Khung đơn giản: viền gỗ mỏng, ruột xám mờ, chữ sáng.
        public static readonly Color TextLight = Hex("#FFF3DC");
        public static readonly Color TextMuted = Hex("#D9C5A3");
        public static readonly Color TextError = Hex("#FF9B8C");

        // Font Asset Paths
        public const string DisplayFontPath = "Assets/Game/UI/Common/Fonts/CozyDisplayFont.asset";
        public const string DisplayBoldPath = "Assets/Game/UI/Common/Fonts/CozyDisplayBold.asset";
        public const string FontAssetPath = "Assets/Game/UI/Common/Fonts/VietnameseFont.asset";
        public const string FontBoldPath = "Assets/Game/UI/Common/Fonts/VietnameseFontBold.asset";
        public const string RoundedSpritePath = "Assets/Game/UI/Common/Sprites/UiRoundedPanel.png";

        // Cozy Wood UI Art Kit Paths
        const string CozyRoot = "Assets/Game/UI/Common/Sprites/CozyWood/";
        public const string CampusBackdropPath = CozyRoot + "CampusOverviewBackdrop.png";
        public const string WoodModalFramePath = CozyRoot + "WoodModalFrame.png";
        public const string ThinPanelPath = "Assets/Game/Resources/UI/ThinWoodPanel.png";
        public const string TitleBackgroundPath = "Assets/Game/Art/MainMenu/title-bg.png";
        public const string TitleRiderPath = "Assets/Game/Art/MainMenu/title-rider.png";
        public const string VillageBackdropPath = "Assets/Game/Art/MainMenu/campus-village-bg.png";
        public const string ArchedShowcasePath = CozyRoot + "ArchedShowcaseFrame.png";
        public const string SectionGroupBoxPath = CozyRoot + "SectionGroupBox.png";
        public const string WoodInputFramePath = CozyRoot + "WoodInputFrame.png";
        public const string WoodButtonNormalPath = CozyRoot + "WoodButtonNormal.png";
        public const string WoodButtonSelectedPath = CozyRoot + "WoodButtonSelected.png";
        public const string GreenButtonPrimaryPath = CozyRoot + "GreenButtonPrimary.png";
        public const string WoodNameplateRibbonPath = CozyRoot + "WoodNameplateRibbon.png";
        public const string SlotTileNormalPath = CozyRoot + "SlotTileNormal.png";
        public const string SlotTileSelectedPath = CozyRoot + "SlotTileSelected.png";
        public const string WoodArrowLeftPath = CozyRoot + "WoodArrowLeft.png";
        public const string WoodArrowRightPath = CozyRoot + "WoodArrowRight.png";
        public const string WoodWalkFootprintsPath = CozyRoot + "WoodWalkFootprints.png";
        public const string DongHoaMinimapPath = CozyRoot + "DongHoaCampusMinimap.png";

        static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString(html, out var c);
            return c;
        }
    }
}
