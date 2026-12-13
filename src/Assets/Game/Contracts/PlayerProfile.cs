using System;

namespace HocKyDauTien.Game.Contracts
{
    [Serializable]
    public sealed class PlayerProfile
    {
        public const int MaxNameLength = 24;

        public string playerName = "";
        public GenderId gender = GenderId.Male;
        public string hairId = GameIds.HAIR_MALE_BUZZ;
        public string eyeId = GameIds.EYE_ROUND;
        public string skinId = GameIds.SKIN_LIGHT;
        public string outfitId = GameIds.OUTFIT_KHTN;
        public HometownId hometown = HometownId.BinhDinh;

        public PlayerProfile Clone() => new PlayerProfile
        {
            playerName = playerName ?? "",
            gender = gender,
            hairId = hairId ?? GameIds.HAIR_MALE_BUZZ,
            eyeId = eyeId ?? GameIds.EYE_ROUND,
            skinId = skinId ?? GameIds.SKIN_LIGHT,
            outfitId = outfitId ?? GameIds.OUTFIT_KHTN,
            hometown = hometown
        };

        public static string NormalizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string trimmed = raw.Trim();
            return trimmed.Length > MaxNameLength ? trimmed.Substring(0, MaxNameLength) : trimmed;
        }

        public static bool IsValidName(string raw, out string errorMessage)
        {
            string normalized = NormalizeName(raw);
            if (string.IsNullOrEmpty(normalized))
            {
                errorMessage = "Hãy nhập tên nhân vật (1–24 ký tự).";
                return false;
            }
            errorMessage = "";
            return true;
        }
    }
}
