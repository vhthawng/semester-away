namespace HocKyDauTien.Game.Contracts
{
    public enum HometownId
    {
        BinhDinh = 0,
        QuangNgai = 1
    }

    public enum GenderId
    {
        Male = 0,
        Female = 1
    }

    public enum CarryingItemId
    {
        None = 0,
        Drink = 1,
        Book = 2
    }

    public enum MemoryCategory
    {
        Study = 0,
        Friends = 1,
        Food = 2,
        Exploration = 3
    }

    public enum DayShiftId
    {
        Morning = 0,
        Afternoon = 1,
        Night = 2
    }

    public enum RepeatableQuestMechanicGroup
    {
        TimingRhythm = 0,
        PhysicsMovement = 1,
        ManagementPuzzle = 2
    }

    public enum MinigameInputMode
    {
        UiOnly = 0,
        Movement = 1
    }

    public static class GameIds
    {
        // Quests (Giai đoạn 1 — Nhập học)
        public const string Q_01 = "Q-01";
        public const string Q_02 = "Q-02";

        // Repeatable Quests (Phase 2 Core Farm Loop)
        public const string RQ_01 = "RQ-01";
        public const string RQ_02 = "RQ-02";
        public const string RQ_03 = "RQ-03";
        public const string RQ_04 = "RQ-04";
        public const string RQ_05 = "RQ-05";
        public const string RQ_06 = "RQ-06";
        public const string RQ_07 = "RQ-07";
        public const string RQ_08 = "RQ-08";
        public const string RQ_09 = "RQ-09";
        public const string RQ_10 = "RQ-10";
        public const string RQ_11 = "RQ-11";
        public const string RQ_12 = "RQ-12";
        public const string RQ_13 = "RQ-13";
        public const string RQ_14 = "RQ-14";
        public const string RQ_15 = "RQ-15";

        // Scene Names
        public const string SCENE_MAIN_MENU = "MainMenu";
        public const string SCENE_CHARACTER_CREATE = "CharacterCreate";
        public const string SCENE_HOMETOWN_STATION = "Scene_HometownStation";
        public const string SCENE_BUS_TERMINAL = "Scene_BusTerminal";
        public const string SCENE_DORM_STREET = "Scene_DormStreet";
        public const string SCENE_CAMPUS = "Scene_Campus";
        public const string SCENE_CHAPTER1_FIRST_DAY = "Chapter1_FirstDay";
        public const string SCENE_EXAM_BOSS = "Scene_ExamBoss";

        // Minigames (Giai đoạn 1 — Tìm phòng B204)
        public const string MG_03 = "MG-03";

        // Memories
        public const string MEM_01 = "MEM-01";
        public const string MEM_02 = "MEM-02";
        public const string MEM_03 = "MEM-03";
        public const string MEM_04 = "MEM-04";
        public const string MEM_05 = "MEM-05";
        public const string MEM_06 = "MEM-06";
        public const string MEM_07 = "MEM-07";
        public const string MEM_08 = "MEM-08";
        public const string MEM_09 = "MEM-09";

        // Side dialogues
        public const string DIA_02 = "DIA-02";
        public const string DIA_03 = "DIA-03";

        // Areas (khuôn viên KHTN Cơ sở 2 Đông Hòa)
        public const string AREA_01 = "AREA-01";
        public const string AREA_02 = "AREA-02";
        public const string AREA_03 = "AREA-03";
        public const string AREA_04 = "AREA-04";
        public const string AREA_05 = "AREA-05";

        // Main NPCs & Family
        public const string NPC_01 = "NPC-01";
        public const string NPC_02 = "NPC-02";
        public const string NPC_LECTURER = "NPC-LECTURER";
        public const string FAM_01 = "FAM-01";

        // Key story flags
        public const string FLAG_HOME_TALK = "HOME_TALK";
        public const string FLAG_CANTEEN_HINT = "CANTEEN_HINT";
        public const string FLAG_HEARD_01 = "HEARD_01";
        public const string FLAG_HEARD_02 = "HEARD_02";
        public const string FLAG_ENDING_SEEN = "ENDING_SEEN";
        public const string FLAG_CH1_INTRO_SEEN = "CH1_INTRO_SEEN";
        public const string FLAG_KNOWS_ROOM_B204 = "KNOWS_ROOM_B204";
        public const string FLAG_READ_SCHEDULE_BOARD = "READ_SCHEDULE_BOARD";
        public const string FLAG_CHALK_TRACE_AREA03 = "CHALK_TRACE_AREA03";
        public const string FLAG_PROLOGUE_DONE = "PROLOGUE_DONE";
        public const string FLAG_PROLOGUE_BONUS = "PROLOGUE_BONUS";
        public const string FLAG_HOMETOWN_DEPARTED = "HOMETOWN_DEPARTED";
        public const string FLAG_BUS_TERMINAL_ARRIVAL_DONE = "BUS_TERMINAL_ARRIVAL_DONE";
        public const string FLAG_BUS_TERMINAL_TICKET_CHECKED = "BUS_TERMINAL_TICKET_CHECKED";
        public const string FLAG_DORM_UNLOCKED = "DORM_UNLOCKED";
        public const string FLAG_HAS_STUDENT_CARD = "HAS_STUDENT_CARD";

        // Story director onboarding flags (one-shot per save slot)
        public const string STORY_TITLE_DEPART = "STORY_TITLE_DEPART";
        public const string STORY_TITLE_DORM = "STORY_TITLE_DORM";
        public const string STORY_DORM_ARRIVAL = "STORY_DORM_ARRIVAL";
        public const string STORY_ROOM_FIRST = "STORY_ROOM_FIRST";
        public const string STORY_CAMPUS_FLYOVER = "STORY_CAMPUS_FLYOVER";
        public const string STORY_CARD_STEP = "STORY_CARD_STEP";
        public const string STORY_ORIENTATION = "STORY_ORIENTATION";
        public const string STORY_GUIDE_DONE = "STORY_GUIDE_DONE";
        /// <summary>Prefix of the one-shot flags of Vy's guide lines.</summary>
        public const string STORY_VY_PREFIX = "STORY_VY_";
        public const string STORY_FIRST_LESSON = "STORY_FIRST_LESSON";
        public const string STORY_PHONE_DAY1 = "STORY_PHONE_DAY1";
        public const string STORY_PHONE_DAY1_READ = "STORY_PHONE_DAY1_READ";

        // Stable HUD highlight keys (SurvivalHudUI.RequestHighlight)
        public const string HUD_STAMINA = "hud_stamina";
        public const string HUD_SANITY = "hud_sanity";
        public const string HUD_KNOWLEDGE = "hud_knowledge";
        public const string HUD_COINS = "hud_coins";
        public const string HUD_STUDENT_CARD = "hud_student_card";

        // Relationship event IDs (idempotent)
        public const string REL_NPC01_Q02 = "REL_NPC01_Q02";

        // Default appearance option IDs
        public const string HAIR_MALE_BUZZ = "hair_male_buzz";
        public const string HAIR_MALE_SOFT = "hair_male_soft";
        public const string HAIR_FEMALE_BOB = "hair_female_bob";
        public const string HAIR_FEMALE_LONG = "hair_female_long";

        public const string EYE_ROUND = "eye_round";
        public const string EYE_GLASSES = "eye_glasses";

        public const string SKIN_LIGHT = "skin_light";
        public const string SKIN_TAN = "skin_tan";

        public const string OUTFIT_KHTN = "outfit_khtn_polo";
        public const string OUTFIT_KHTN_WHITE = "outfit_khtn_white";
        public const string OUTFIT_FIT_CNTT = "outfit_fit_cntt";
        public const string OUTFIT_RED_POLO = "outfit_red_polo";
        public const string OUTFIT_BIO_POLO = "outfit_bio_polo";
        public const string OUTFIT_JACKET = "outfit_blue_jacket";

        // Gacha banners (Phase 3)
        public const string GACHA_BANNER_OUTFIT = "GACHA_BANNER_OUTFIT";
        public const string GACHA_BANNER_AI = "GACHA_BANNER_AI";
        public const string GACHA_BANNER_SUPPORT = "GACHA_BANNER_SUPPORT";

        // Gacha & Equipment item IDs (Phase 3)
        public const string ITEM_CARD_PLASTIC = "ITEM_CARD_PLASTIC";
        public const string ITEM_CARD_SILVER = "ITEM_CARD_SILVER";
        public const string ITEM_CARD_GOLD = "ITEM_CARD_GOLD";

        public const string ITEM_OUTFIT_MU = "ITEM_OUTFIT_MU";
        public const string ITEM_OUTFIT_T1 = "ITEM_OUTFIT_T1";
        public const string ITEM_OUTFIT_CR7 = "ITEM_OUTFIT_CR7";
        public const string ITEM_OUTFIT_M10 = "ITEM_OUTFIT_M10";

        public const string ITEM_AI_FREE = "ITEM_AI_FREE";
        public const string ITEM_AI_PRO = "ITEM_AI_PRO";
        public const string ITEM_AI_MAX = "ITEM_AI_MAX";

        public const string ITEM_KEY_BASEMENT = "ITEM_KEY_BASEMENT";
        public const string ITEM_KEY_ROOFTOP = "ITEM_KEY_ROOFTOP";
        public const string ITEM_FLASHLIGHT = "ITEM_FLASHLIGHT";
        public const string ITEM_SMOKE_BOMB = "ITEM_SMOKE_BOMB";
        public const string ITEM_CARTON_BOX = "ITEM_CARTON_BOX";
        public const string ITEM_EARPIECE_BT = "ITEM_EARPIECE_BT";

        public static string HometownDisplayName(HometownId hometown) =>
            hometown == HometownId.BinhDinh ? "Bình Định" : "Quảng Ngãi";

        public static string GenderDisplayName(GenderId gender) =>
            gender == GenderId.Male ? "Nam" : "Nữ";

        public static string DayShiftDisplayName(DayShiftId shift) =>
            shift switch
            {
                DayShiftId.Morning => "Ca Sáng",
                DayShiftId.Afternoon => "Ca Chiều",
                _ => "Ca Đêm"
            };
    }
}
