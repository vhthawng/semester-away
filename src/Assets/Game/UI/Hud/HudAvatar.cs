using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Round HUD portrait of the player, composed from the same outfit / hair / eyes layers as the
    /// world character (front-facing idle frame), so it always matches the created appearance.
    /// </summary>
    public sealed class HudAvatar : MonoBehaviour
    {
        /// <summary>Sprite frames are 160×160; the head and shoulders sit in a 72 px square centred at (80, 46).</summary>
        public const float FrameSize = 160f;
        public const float CropSize = 72f;
        public const float CropCentreFromTop = 46f;

        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] Image outfitLayer;
        [SerializeField] Image hairLayer;
        [SerializeField] Image eyesLayer;

        public bool HasPortrait => outfitLayer != null && outfitLayer.enabled && hairLayer != null && hairLayer.enabled;

        public void Wire(CharacterAppearanceCatalog appearanceCatalog, Image outfit, Image hair, Image eyes)
        {
            catalog = appearanceCatalog;
            outfitLayer = outfit;
            hairLayer = hair;
            eyesLayer = eyes;
        }

        void Start() => Refresh();

        public void Refresh()
        {
            var slot = GameSession.Instance.CurrentSlot;
            var profile = slot != null ? slot.profile : new PlayerProfile();
            if (catalog == null || profile == null) return;

            var skin = catalog.FindSkin(profile.skinId);
            bool tan = skin != null && skin.isTan;
            var outfit = catalog.FindOutfit(profile.outfitId);
            var hair = catalog.FindHair(profile.hairId, profile.gender);
            var eyes = catalog.FindEye(profile.eyeId);

            Apply(outfitLayer, outfit?.GetForSkin(tan)?.GetFrame(0, 0));
            Apply(hairLayer, hair?.GetForSkin(tan)?.GetFrame(0, 0));
            Apply(eyesLayer, eyes?.overlay?.GetFrame(0, 0));
        }

        static void Apply(Image layer, Sprite sprite)
        {
            if (layer == null) return;
            layer.sprite = sprite;
            layer.enabled = sprite != null;
        }
    }
}
