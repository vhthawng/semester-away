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
        // Quests
        public const string Q_01 = "Q-01";
        public const string Q_02 = "Q-02";
        public const string Q_03 = "Q-03";
        public const string Q_04 = "Q-04";
        public const string Q_05 = "Q-05";
        public const string Q_06 = "Q-06";
        public const string Q_07 = "Q-07";
        public const string Q_08 = "Q-08";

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

        // Scene Names
        public const string SCENE_MAIN_MENU = "MainMenu";
        public const string SCENE_CHARACTER_CREATE = "CharacterCreate";
        public const string SCENE_HOMETOWN_STATION = "Scene_HometownStation";
        public const string SCENE_DORM_STREET = "Scene_DormStreet";
        public const string SCENE_CAMPUS = "Scene_Campus";
        public const string SCENE_CHAPTER1_FIRST_DAY = "Chapter1_FirstDay";
        public const string SCENE_EXAM_BOSS = "Scene_ExamBoss";

        // Minigames
        public const string MG_01 = "MG-01";
        public const string MG_02 = "MG-02";
        public const string MG_03 = "MG-03";
        public const string MG_04 = "MG-04";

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
        public const string DIA_01 = "DIA-01";
        public const string DIA_02 = "DIA-02";
        public const string DIA_03 = "DIA-03";

        // Areas
        public const string AREA_01 = "AREA-01";
        public const string AREA_02 = "AREA-02";
        public const string AREA_03 = "AREA-03";
        public const string AREA_04 = "AREA-04";
        public const string AREA_05 = "AREA-05";
        public const string AREA_06 = "AREA-06";
        public const string AREA_07 = "AREA-07";
        public const string AREA_08 = "AREA-08";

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
        public const string FLAG_CH1_MOM_TRANSITION_SEEN = "CH1_MOM_TRANSITION_SEEN";
        public const string FLAG_PROLOGUE_DONE = "PROLOGUE_DONE";
        public const string FLAG_HOMETOWN_DEPARTED = "HOMETOWN_DEPARTED";
        public const string FLAG_DORM_UNLOCKED = "DORM_UNLOCKED";
        public const string FLAG_HAS_STUDENT_CARD = "HAS_STUDENT_CARD";
        public const string FLAG_CH2_INTRO_SEEN = "CH2_INTRO_SEEN";
        public const string FLAG_Q06_ACCEPTED = "Q06_ACCEPTED";
        public const string FLAG_DRINK_TRACE_AREA06 = "DRINK_TRACE_AREA06";
        public const string FLAG_DIA01_DONE = "DIA_01_DONE";
        public const string FLAG_CH2_TUAN_MET = "CH2_TUAN_MET";
        public const string FLAG_CH2_MOM_TRANSITION_SEEN = "CH2_MOM_TRANSITION_SEEN";

        // Relationship event IDs (idempotent)
        public const string REL_NPC01_Q02 = "REL_NPC01_Q02";
        public const string REL_NPC01_Q06 = "REL_NPC01_Q06";
        public const string REL_NPC02_CH2_END = "REL_NPC02_CH2_END";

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
