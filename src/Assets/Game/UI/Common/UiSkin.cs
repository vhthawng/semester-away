using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Đổi các khung gỗ cũ sang khung gỗ mảnh và chọn màu chữ đọc được trên nền xám. Ảnh minh hoạ,
    /// khung trưng bày và ô nền kem giữ nguyên.
    /// </summary>
    public static class UiSkin
    {
        static readonly Color Gold = new Color(1f, 0.84f, 0.48f, 1f);
        static Sprite thin;

        static Sprite Thin => thin != null ? thin : thin = Resources.Load<Sprite>("UI/ThinWoodPanel");

        /// <summary>Puts a sprite on an image, swapping an old wooden frame for the thin one.</summary>
        public static void Apply(Image image, Sprite sprite)
        {
            if (image == null) return;
            if (sprite == null || Thin == null || !Restyle(sprite.name, out float ppu, out bool highlight))
            {
                image.sprite = sprite;
                return;
            }
            image.sprite = Thin;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ppu;
            // Keep a tint the caller chose; only white and our own gold are replaced.
            if (image.color == Color.white || image.color == Gold) image.color = highlight ? Gold : Color.white;
        }

        static bool Restyle(string name, out float ppu, out bool highlight)
        {
            highlight = name == "GreenButtonPrimary" || name == "WoodButtonSelected" || name == "SlotTileSelected";
            switch (name)
            {
                case "WoodModalFrame": ppu = 1.5f; return true;
                case "DialogueBoxFrame": ppu = 1.7f; return true;
                case "SectionGroupBox": ppu = 2.6f; return true;
                case "SlotTileNormal":
                case "SlotTileSelected": ppu = 3f; return true;
                case "WoodNameplateRibbon": ppu = 3f; return true;
                case "WoodButtonNormal":
                case "WoodButtonSelected":
                case "GreenButtonPrimary": ppu = 3.2f; return true;
                default: ppu = 1f; return false;
            }
        }

        /// <summary>Colour for text placed under <paramref name="parent"/>.</summary>
        public static Color TextColor(Transform parent, Color wanted)
        {
            if (!SitsOnThinPanel(parent)) return wanted;
            if (Same(wanted, UiTheme.InkPrimary)) return UiTheme.TextLight;
            if (Same(wanted, UiTheme.InkSecondary)) return UiTheme.TextMuted;
            if (Same(wanted, UiTheme.WoodBrown)) return UiTheme.BannerGold;
            if (Same(wanted, UiTheme.NavyKhtn)) return new Color(0.66f, 0.82f, 1f);
            if (Same(wanted, UiTheme.ForestDeep)) return new Color(0.73f, 0.96f, 0.63f);
            if (Same(wanted, UiTheme.ErrorText)) return UiTheme.TextError;
            return wanted;
        }

        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        // The nearest opaque surface behind the text decides which ink reads.
        static bool SitsOnThinPanel(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (!t.TryGetComponent(out Image image) || !image.enabled || image.color.a < 0.5f) continue;
                if (t.TryGetComponent(out Mask mask) && !mask.showMaskGraphic) continue;
                return image.sprite != null && image.sprite == Thin;
            }
            return false;
        }
    }
}
