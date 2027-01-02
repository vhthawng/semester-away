using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Character
{
    /// <summary>
    /// Runtime loader and O(1) sliced frame cache for the 2 canonical protagonist Master Spritesheets:
    /// - Male Buzzcut KHTN:   Resources/Character/Master/Student_Male_Buzz_KHTN_Master
    /// - Female Short Bob:    Resources/Character/Master/Student_Female_Bob_KHTN_Master
    ///
    /// Grid specification (identical row indices for Male and Female):
    ///   640 x 1760 px -> 4 columns x 11 rows of 160x160 cells (PPU = 96, Pivot = (0.5, 6/160)):
    ///     Row 00: Walk_Down      (col 0 = Idle_Down)
    ///     Row 01: Walk_Up        (col 0 = Idle_Up)
    ///     Row 02: Walk_Side      (col 0 = Idle_Side, facing right; flipX for left)
    ///     Row 03: Ride_Side      (2-frame motorbike ride loop mirrored across 4 cols)
    ///     Row 04: Carry_Down     (arms raised cradling box/item, front walk)
    ///     Row 05: Carry_Side     (arms raised cradling box/item, side walk)
    ///     Row 06: Interact_Reach (3/4 right reaching out / grabbing)
    ///     Row 07: Kneel_Pack     (3/4 kneeling folding & zipping suitcase)
    ///     Row 08: Phone_Use      (holding, scrolling, tapping & smiling at smartphone)
    ///     Row 09: Celebrate_Cheer(crouch -> jump -> peak double-arm cheer -> proud land)
    ///     Row 10: Talk_Think     (cols 0..1 = Talk/Listen, cols 2..3 = Think/Aha!)
    ///
    /// Future outfit / shader palette-swap extension hook:
    ///   Keyed cleanly by GenderId + optional outfitVariantId so additional sheets or a palette-swap
    ///   Material can be attached later without changing any caller code.
    /// </summary>
    public static class MasterCharacterSheetRegistry
    {
        public const int CellSize = 160;
        public const int Columns = 4;
        public const int Rows = 11;
        public const float PixelsPerUnit = 96f;
        public static readonly Vector2 PivotNormalized = new Vector2(0.5f, 6f / 160f);

        public const int RowWalkDown = 0;
        public const int RowWalkUp = 1;
        public const int RowWalkSide = 2;
        public const int RowRideSide = 3;
        public const int RowCarryDown = 4;
        public const int RowCarrySide = 5;
        public const int RowInteractReach = 6;
        public const int RowKneelPack = 7;
        public const int RowPhoneUse = 8;
        public const int RowCelebrateCheer = 9;
        public const int RowTalkThink = 10;

        const string MaleResPath = "Character/Master/Student_Male_Buzz_KHTN_Master";
        const string FemaleResPath = "Character/Master/Student_Female_Bob_KHTN_Master";

        static readonly Dictionary<GenderId, Sprite[,]> CachedGrids = new Dictionary<GenderId, Sprite[,]>();

        public static string ResolveCanonicalHairId(GenderId gender)
            => gender == GenderId.Female ? GameIds.HAIR_FEMALE_BOB : GameIds.HAIR_MALE_BUZZ;

        public static bool HasMasterSheet(GenderId gender)
            => GetGrid(gender) != null;

        public static Sprite GetCell(GenderId gender, int row, int col)
        {
            var grid = GetGrid(gender);
            if (grid == null) return null;
            int r = Mathf.Clamp(row, 0, Rows - 1);
            int c = ((col % Columns) + Columns) % Columns;
            return grid[r, c];
        }

        public static Sprite GetLocomotionFrame(GenderId gender, int facing, int frameIndex, bool carrying, bool riding)
        {
            if (riding)
                return GetCell(gender, RowRideSide, frameIndex);

            if (carrying)
            {
                if (facing == 1) return GetCell(gender, RowWalkUp, frameIndex);
                if (facing == 2) return GetCell(gender, RowCarrySide, frameIndex);
                return GetCell(gender, RowCarryDown, frameIndex);
            }

            int row = facing == 1 ? RowWalkUp : (facing == 2 ? RowWalkSide : RowWalkDown);
            return GetCell(gender, row, frameIndex);
        }

        public static Sprite GetActionFrame(GenderId gender, CharacterActionState action, int facing, int frameIndex)
        {
            switch (action)
            {
                case CharacterActionState.CarryWalk:
                    return GetLocomotionFrame(gender, facing, frameIndex, carrying: true, riding: false);
                case CharacterActionState.RideMotorbike:
                    return GetCell(gender, RowRideSide, frameIndex);
                case CharacterActionState.InteractReach:
                    return GetCell(gender, RowInteractReach, frameIndex);
                case CharacterActionState.KneelPack:
                    return GetCell(gender, RowKneelPack, frameIndex);
                case CharacterActionState.PhoneUse:
                    return GetCell(gender, RowPhoneUse, frameIndex);
                case CharacterActionState.CelebrateCheer:
                    return GetCell(gender, RowCelebrateCheer, frameIndex);
                case CharacterActionState.Talk:
                    return GetCell(gender, RowTalkThink, ((frameIndex % 2) + 2) % 2);
                case CharacterActionState.Think:
                    return GetCell(gender, RowTalkThink, 2 + (((frameIndex % 2) + 2) % 2));
                default:
                    return GetLocomotionFrame(gender, facing, frameIndex, carrying: false, riding: false);
            }
        }

        public static float GetDefaultActionFps(CharacterActionState action)
        {
            switch (action)
            {
                case CharacterActionState.KneelPack: return 5.2f;
                case CharacterActionState.InteractReach: return 5.0f;
                case CharacterActionState.PhoneUse: return 3.6f;
                case CharacterActionState.CelebrateCheer: return 6.4f;
                case CharacterActionState.Talk: return 4.2f;
                case CharacterActionState.Think: return 2.8f;
                case CharacterActionState.RideMotorbike: return 7.5f;
                default: return 8.0f;
            }
        }

        public static int GetActionFrameCount(CharacterActionState action)
        {
            switch (action)
            {
                case CharacterActionState.Talk:
                case CharacterActionState.Think:
                case CharacterActionState.RideMotorbike:
                    return 2;
                default:
                    return 4;
            }
        }

        public static void ClearCache() => CachedGrids.Clear();

        static Sprite[,] GetGrid(GenderId gender)
        {
            if (CachedGrids.TryGetValue(gender, out var existing) && existing != null && existing[0, 0] != null)
                return existing;

            string path = gender == GenderId.Female ? FemaleResPath : MaleResPath;
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                var sp = Resources.Load<Sprite>(path);
                if (sp != null) tex = sp.texture;
            }

            if (tex == null || tex.width < CellSize * Columns || tex.height < CellSize * Rows)
                return null;

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            var grid = new Sprite[Rows, Columns];
            for (int r = 0; r < Rows; r++)
            {
                // Row 0 is TOP row in PNG (Unity texture Y=0 is bottom!)
                float y = tex.height - (r + 1) * CellSize;
                for (int c = 0; c < Columns; c++)
                {
                    float x = c * CellSize;
                    var sp = Sprite.Create(
                        tex,
                        new Rect(x, y, CellSize, CellSize),
                        PivotNormalized,
                        PixelsPerUnit,
                        0,
                        SpriteMeshType.FullRect);
                    sp.name = $"{gender}_R{r:00}_C{c}";
                    grid[r, c] = sp;
                }
            }

            CachedGrids[gender] = grid;
            return grid;
        }
    }
}
