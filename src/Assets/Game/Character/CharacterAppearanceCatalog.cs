using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Character
{
    [Serializable]
    public sealed class DirectionSpriteSet
    {
        public Sprite[] down = new Sprite[4];
        public Sprite[] up = new Sprite[4];
        public Sprite[] side = new Sprite[4];

        public Sprite GetFrame(int facing, int frameIndex)
        {
            Sprite[] arr = facing == 1 ? up : (facing == 2 ? side : down);
            if (arr == null || arr.Length == 0) return null;
            int idx = ((frameIndex % arr.Length) + arr.Length) % arr.Length;
            return arr[idx];
        }
    }

    [Serializable]
    public sealed class HairOption
    {
        public string id;
        public string displayName;
        public GenderId gender;
        public Sprite icon;
        public DirectionSpriteSet lightSkin = new DirectionSpriteSet();
        public DirectionSpriteSet tanSkin = new DirectionSpriteSet();

        public DirectionSpriteSet GetForSkin(bool isTan)
        {
            if (isTan && tanSkin != null && tanSkin.down != null && tanSkin.down.Length > 0 && tanSkin.down[0] != null)
                return tanSkin;
            return lightSkin;
        }
    }

    [Serializable]
    public sealed class OutfitOption
    {
        public string id;
        public string displayName;
        public string subtitle;
        public Sprite icon;
        public DirectionSpriteSet lightSkin = new DirectionSpriteSet();
        public DirectionSpriteSet tanSkin = new DirectionSpriteSet();
        public DirectionSpriteSet ridingLightSkin = new DirectionSpriteSet();
        public DirectionSpriteSet ridingTanSkin = new DirectionSpriteSet();

        public DirectionSpriteSet GetForSkin(bool isTan)
        {
            if (isTan && tanSkin != null && tanSkin.down != null && tanSkin.down.Length > 0 && tanSkin.down[0] != null)
                return tanSkin;
            return lightSkin;
        }
        public DirectionSpriteSet GetRidingForSkin(bool isTan)
        {
            var set = isTan && ridingTanSkin != null && ((ridingTanSkin.side != null && ridingTanSkin.side.Length > 0 && ridingTanSkin.side[0] != null)
                || (ridingTanSkin.down != null && ridingTanSkin.down.Length > 0 && ridingTanSkin.down[0] != null))
                ? ridingTanSkin
                : ridingLightSkin;
            bool hasSeated = set != null && ((set.side != null && set.side.Length > 0 && set.side[0] != null)
                || (set.down != null && set.down.Length > 0 && set.down[0] != null));
            return hasSeated ? set : GetForSkin(isTan);
        }
    }

    [Serializable]
    public sealed class EyeOption
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public DirectionSpriteSet overlay = new DirectionSpriteSet();
    }

    [Serializable]
    public sealed class SkinOption
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public Color swatchColor = new Color(0.95f, 0.80f, 0.67f, 1f);
        public bool isTan;
    }

    [CreateAssetMenu(menuName = "Học Kỳ Đầu Tiên/Character Appearance Catalog", fileName = "CharacterAppearanceCatalog")]
    public sealed class CharacterAppearanceCatalog : ScriptableObject
    {
        public List<HairOption> hairs = new List<HairOption>();
        public List<EyeOption> eyes = new List<EyeOption>();
        public List<SkinOption> skins = new List<SkinOption>();
        public List<OutfitOption> outfits = new List<OutfitOption>();

        [Header("Hometown Postcard Icons")]
        public Sprite binhDinhIcon;
        public Sprite quangNgaiIcon;

        public List<HairOption> GetHairsForGender(GenderId gender)
        {
            var result = new List<HairOption>();
            foreach (var h in hairs)
                if (h != null && h.gender == gender) result.Add(h);
            return result;
        }

        public HairOption FindHair(string hairId, GenderId fallbackGender)
        {
            var match = hairs.Find(h => h != null && h.id == hairId);
            if (match != null) return match;
            var byGender = GetHairsForGender(fallbackGender);
            return byGender.Count > 0 ? byGender[0] : (hairs.Count > 0 ? hairs[0] : null);
        }

        public EyeOption FindEye(string eyeId)
        {
            var match = eyes.Find(e => e != null && e.id == eyeId);
            return match ?? (eyes.Count > 0 ? eyes[0] : null);
        }

        public SkinOption FindSkin(string skinId)
        {
            var match = skins.Find(s => s != null && s.id == skinId);
            return match ?? (skins.Count > 0 ? skins[0] : null);
        }

        public OutfitOption FindOutfit(string outfitId)
        {
            var match = outfits.Find(o => o != null && o.id == outfitId);
            return match ?? (outfits.Count > 0 ? outfits[0] : null);
        }
    }
}
