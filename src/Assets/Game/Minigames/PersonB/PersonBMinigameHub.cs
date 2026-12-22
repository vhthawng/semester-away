using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Quests;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// Scene-level coordinator owning Member B's 6 Phase 2 minigames (RQ-05, RQ-06, RQ-09, RQ-10, RQ-11, RQ-12)
    /// and registering them directly with RepeatableQuestManager.
    /// </summary>
    public sealed class PersonBMinigameHub : MonoBehaviour
    {
        [Header("Scene Links")]
        [SerializeField] Canvas hudCanvas;
        [SerializeField] CharacterAppearanceCatalog catalog;

        [Header("Fonts & Cozy UI")]
        [SerializeField] TMP_FontAsset displayBold;
        [SerializeField] TMP_FontAsset bodyFont;
        [SerializeField] TMP_FontAsset bodyBold;
        [SerializeField] Sprite modalFrameSp;
        [SerializeField] Sprite sectionBoxSp;
        [SerializeField] Sprite woodBtnSp;
        [SerializeField] Sprite greenBtnSp;
        [SerializeField] Sprite roundedSp;

        [Header("B3 32-bit Minigame Sprites")]
        [SerializeField] Sprite q6RiceTraySp;
        [SerializeField] Sprite q10IcedTeaSp;
        [SerializeField] Sprite q11CoffeePhinSp;
        [SerializeField] Sprite q12MotorbikeSp;
        [SerializeField] Sprite[] q11IngredientSprites;
        [SerializeField] Sprite q10BusShelterSp;
        [SerializeField] Sprite q10BusVehicleSp;
        [SerializeField] Sprite q10DrinkCartSp;
        [SerializeField] Sprite q10CafeTableSp;
        [SerializeField] Sprite q10DormBuildingSp;
        [SerializeField] Sprite q10SidewalkTileSp;
        [SerializeField] Sprite q10StreetBgSp;
        [SerializeField] Sprite q10KumquatTeaSp;
        [SerializeField] Sprite q10SunflowerSeedsSp;
        [SerializeField] Sprite slotNormalSp;
        [SerializeField] Sprite slotSelectedSp;
        [SerializeField] Sprite thinkingBubbleSp;
        [SerializeField] Sprite q11StageBgSp;
        [SerializeField] Sprite q11CoffeeBagSp;
        [SerializeField] Sprite q11IceBucketSp;
        [SerializeField] Sprite q11MilkCanSp;
        [SerializeField] Sprite q11KettleSp;
        [SerializeField] Sprite q11GlassCupSp;
        [SerializeField] Sprite q11PhinTopSp;
        [SerializeField] Sprite arrowUpSp;
        [SerializeField] Sprite arrowDownSp;
        [SerializeField] Sprite arrowLeftSp;
        [SerializeField] Sprite arrowRightSp;

        RQ05_FindClassroomMazeMinigame rq05;
        RQ06_CanteenTrayBalanceMinigame rq06;
        RQ09_MakeFriendsDialogueMinigame rq09;
        RQ10_StreetIcedTeaMinigame rq10;
        RQ11_DormCoffeeMakingMinigame rq11;
        RQ12_ParkingLotPuzzleMinigame rq12;
        RQ13_GymPenaltyMinigame rq13;
        RQ14_GymBasketballMinigame rq14;
        RQ15_GymAerobicMinigame rq15;
        bool stagesBuilt;

        public CharacterAppearanceCatalog Catalog => catalog;

        public void WireReferences(
            Canvas targetCanvas,
            TMP_FontAsset dispBold, TMP_FontAsset bFont, TMP_FontAsset bBold,
            Sprite modalFrame, Sprite sectionBox, Sprite woodBtn, Sprite greenBtn, Sprite rounded,
            Sprite q6Tray, Sprite q10Tea, Sprite q11Phin, Sprite q12Bike, Sprite[] q11Ingredients,
            CharacterAppearanceCatalog appearanceCatalog = null,
            Sprite q10Shelter = null, Sprite q10Bus = null, Sprite q10Cart = null,
            Sprite q10Table = null, Sprite q10Dorm = null, Sprite q10Sidewalk = null,
            Sprite q11StageBg = null, Sprite q11Bag = null, Sprite q11Ice = null,
            Sprite q11Milk = null, Sprite q11Kettle = null,
            Sprite q11GlassCup = null, Sprite q11PhinTop = null,
            Sprite q10StreetBg = null, Sprite q10KumquatTea = null, Sprite q10SunflowerSeeds = null,
            Sprite slotNormal = null, Sprite slotSelected = null, Sprite thinkingBubble = null,
            Sprite arrowUp = null, Sprite arrowDown = null, Sprite arrowLeft = null, Sprite arrowRight = null)
        {
            hudCanvas = targetCanvas;
            if (appearanceCatalog != null) catalog = appearanceCatalog;
            if (arrowUp != null) arrowUpSp = arrowUp;
            if (arrowDown != null) arrowDownSp = arrowDown;
            if (arrowLeft != null) arrowLeftSp = arrowLeft;
            if (arrowRight != null) arrowRightSp = arrowRight;
            if (q10Shelter != null) q10BusShelterSp = q10Shelter;
            if (q10Bus != null) q10BusVehicleSp = q10Bus;
            if (q10Cart != null) q10DrinkCartSp = q10Cart;
            if (q10Table != null) q10CafeTableSp = q10Table;
            if (q10Dorm != null) q10DormBuildingSp = q10Dorm;
            if (q10Sidewalk != null) q10SidewalkTileSp = q10Sidewalk;
            if (q10StreetBg != null) q10StreetBgSp = q10StreetBg;
            if (q10KumquatTea != null) q10KumquatTeaSp = q10KumquatTea;
            if (q10SunflowerSeeds != null) q10SunflowerSeedsSp = q10SunflowerSeeds;
            if (slotNormal != null) slotNormalSp = slotNormal;
            if (slotSelected != null) slotSelectedSp = slotSelected;
            if (thinkingBubble != null) thinkingBubbleSp = thinkingBubble;
            if (q11StageBg != null) q11StageBgSp = q11StageBg;
            if (q11Bag != null) q11CoffeeBagSp = q11Bag;
            if (q11Ice != null) q11IceBucketSp = q11Ice;
            if (q11Milk != null) q11MilkCanSp = q11Milk;
            if (q11Kettle != null) q11KettleSp = q11Kettle;
            if (q11GlassCup != null) q11GlassCupSp = q11GlassCup;
            if (q11PhinTop != null) q11PhinTopSp = q11PhinTop;
            displayBold = dispBold;
            bodyFont = bFont;
            bodyBold = bBold;
            modalFrameSp = modalFrame;
            sectionBoxSp = sectionBox;
            woodBtnSp = woodBtn;
            greenBtnSp = greenBtn;
            roundedSp = rounded;
            q6RiceTraySp = q6Tray;
            q10IcedTeaSp = q10Tea;
            q11CoffeePhinSp = q11Phin;
            q12MotorbikeSp = q12Bike;
            q11IngredientSprites = q11Ingredients;
        }

        void Start()
        {
            RegisterAllWithQuestManager();
        }

        void OnDestroy()
        {
            var mgr = RepeatableQuestManager.Instance;
            if (mgr == null) return;
            mgr.UnregisterMinigame(GameIds.RQ_05, rq05);
            mgr.UnregisterMinigame(GameIds.RQ_06, rq06);
            mgr.UnregisterMinigame(GameIds.RQ_09, rq09);
            mgr.UnregisterMinigame(GameIds.RQ_10, rq10);
            mgr.UnregisterMinigame(GameIds.RQ_11, rq11);
            mgr.UnregisterMinigame(GameIds.RQ_12, rq12);
            mgr.UnregisterMinigame(GameIds.RQ_13, rq13);
            mgr.UnregisterMinigame(GameIds.RQ_14, rq14);
            mgr.UnregisterMinigame(GameIds.RQ_15, rq15);
        }

        public void RegisterAllWithQuestManager()
        {
            EnsureStagesBuilt();
            var mgr = RepeatableQuestManager.EnsureInstance();
            if (rq05 != null) mgr.RegisterMinigame(GameIds.RQ_05, rq05);
            if (rq06 != null) mgr.RegisterMinigame(GameIds.RQ_06, rq06);
            if (rq09 != null) mgr.RegisterMinigame(GameIds.RQ_09, rq09);
            if (rq10 != null) mgr.RegisterMinigame(GameIds.RQ_10, rq10);
            if (rq11 != null) mgr.RegisterMinigame(GameIds.RQ_11, rq11);
            if (rq12 != null) mgr.RegisterMinigame(GameIds.RQ_12, rq12);
            if (rq13 != null) mgr.RegisterMinigame(GameIds.RQ_13, rq13);
            if (rq14 != null) mgr.RegisterMinigame(GameIds.RQ_14, rq14);
            if (rq15 != null) mgr.RegisterMinigame(GameIds.RQ_15, rq15);
        }

        public void EnsureStagesBuilt()
        {
            if (stagesBuilt || hudCanvas == null) return;
            if (thinkingBubbleSp != null) UiLayeredCharacterAvatar.SetDefaultBubbleSprite(thinkingBubbleSp);

            rq05 = gameObject.AddComponent<RQ05_FindClassroomMazeMinigame>();
            rq05.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, catalog);

            rq06 = gameObject.AddComponent<RQ06_CanteenTrayBalanceMinigame>();
            rq06.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q6RiceTraySp, catalog,
                slotNormalSp, slotSelectedSp);

            rq09 = gameObject.AddComponent<RQ09_MakeFriendsDialogueMinigame>();
            rq09.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, catalog);

            rq10 = gameObject.AddComponent<RQ10_StreetIcedTeaMinigame>();
            rq10.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q10IcedTeaSp, catalog,
                q10BusShelterSp, q10BusVehicleSp, q10DrinkCartSp, q10CafeTableSp, q10DormBuildingSp, q10SidewalkTileSp,
                q10StreetBgSp, q10KumquatTeaSp, q10SunflowerSeedsSp, slotNormalSp, slotSelectedSp);

            rq11 = gameObject.AddComponent<RQ11_DormCoffeeMakingMinigame>();
            rq11.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q11CoffeePhinSp, q11IngredientSprites, catalog,
                q11StageBgSp, q11CoffeeBagSp, q11IceBucketSp, q11MilkCanSp, q11KettleSp,
                q11GlassCupSp, q11PhinTopSp);

            rq12 = gameObject.AddComponent<RQ12_ParkingLotPuzzleMinigame>();
            rq12.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q12MotorbikeSp, catalog);

            rq13 = gameObject.AddComponent<RQ13_GymPenaltyMinigame>();
            rq13.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, catalog);

            rq14 = gameObject.AddComponent<RQ14_GymBasketballMinigame>();
            rq14.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, catalog);

            rq15 = gameObject.AddComponent<RQ15_GymAerobicMinigame>();
            rq15.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, catalog,
                arrowUpSp, arrowDownSp, arrowLeftSp, arrowRightSp);

            stagesBuilt = true;
        }

        public IMinigame ResolveMinigame(string questId)
        {
            EnsureStagesBuilt();
            switch (questId)
            {
                case GameIds.RQ_05: return rq05;
                case GameIds.RQ_06: return rq06;
                case GameIds.RQ_09: return rq09;
                case GameIds.RQ_10: return rq10;
                case GameIds.RQ_11: return rq11;
                case GameIds.RQ_12: return rq12;
                case GameIds.RQ_13: return rq13;
                case GameIds.RQ_14: return rq14;
                case GameIds.RQ_15: return rq15;
                default: return null;
            }
        }
    }
}
