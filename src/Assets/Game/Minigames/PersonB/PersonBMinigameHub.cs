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

        RQ05_FindClassroomMazeMinigame rq05;
        RQ06_CanteenTrayBalanceMinigame rq06;
        RQ09_MakeFriendsDialogueMinigame rq09;
        RQ10_StreetIcedTeaMinigame rq10;
        RQ11_DormCoffeeMakingMinigame rq11;
        RQ12_ParkingLotPuzzleMinigame rq12;
        bool stagesBuilt;

        public void WireReferences(
            Canvas targetCanvas,
            TMP_FontAsset dispBold, TMP_FontAsset bFont, TMP_FontAsset bBold,
            Sprite modalFrame, Sprite sectionBox, Sprite woodBtn, Sprite greenBtn, Sprite rounded,
            Sprite q6Tray, Sprite q10Tea, Sprite q11Phin, Sprite q12Bike, Sprite[] q11Ingredients)
        {
            hudCanvas = targetCanvas;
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
        }

        public void EnsureStagesBuilt()
        {
            if (stagesBuilt || hudCanvas == null) return;

            rq05 = gameObject.AddComponent<RQ05_FindClassroomMazeMinigame>();
            rq05.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp);

            rq06 = gameObject.AddComponent<RQ06_CanteenTrayBalanceMinigame>();
            rq06.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q6RiceTraySp);

            rq09 = gameObject.AddComponent<RQ09_MakeFriendsDialogueMinigame>();
            rq09.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp);

            rq10 = gameObject.AddComponent<RQ10_StreetIcedTeaMinigame>();
            rq10.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q10IcedTeaSp);

            rq11 = gameObject.AddComponent<RQ11_DormCoffeeMakingMinigame>();
            rq11.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q11CoffeePhinSp, q11IngredientSprites);

            rq12 = gameObject.AddComponent<RQ12_ParkingLotPuzzleMinigame>();
            rq12.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp, q12MotorbikeSp);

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
                default: return null;
            }
        }
    }
}
