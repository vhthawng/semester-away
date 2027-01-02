namespace HocKyDauTien.Game.Character
{
    /// <summary>
    /// Standardized action states driven by the 2 unified 32-bit Hi-Bit Master Spritesheets
    /// (Male Buzzcut KHTN & Female Bob KHTN — 11 rows x 4 cols of 160x160 @ PPU=96).
    /// </summary>
    public enum CharacterActionState
    {
        Locomotion = 0,     // Normal Idle / Walk / Sprint (Rows 0..2), auto-Carry (Rows 4..5), auto-Ride (Row 3)
        CarryWalk = 1,      // Explicit Carry_Down / Carry_Side (Rows 4..5)
        RideMotorbike = 2,  // Seated side ride loop (Row 3)
        InteractReach = 3,  // Reaching forward to open fridge / grab item / brew coffee (Row 6)
        KneelPack = 4,      // Kneeling & folding / zipping suitcase (Row 7)
        PhoneUse = 5,       // Holding & tapping smartphone (Row 8)
        CelebrateCheer = 6, // Joyful jump & fist-pump cheer (Row 9)
        Talk = 7,           // Warm talking & nodding loop (Row 10, cols 0..1)
        Think = 8           // Thoughtful / Aha! emote loop (Row 10, cols 2..3)
    }
}
