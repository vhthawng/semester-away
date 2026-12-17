using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Minigames.Common;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// Scene-level coordinator that owns &amp; launches Person A's illustrated minigames (RQ-01..RQ-04;
    /// Q7 &amp; Q8 will plug cleanly into this exact same hub in the next wave).
    /// Handles stamina checks, cooldowns, Overthinking lock, MinigameBase lifecycle, and reward payout.
    /// </summary>
    public sealed class PersonAMinigameHub : MonoBehaviour
    {
        [Header("Scene Links")]
        [SerializeField] DormStreetController dormController;
        [SerializeField] Canvas hudCanvas;
        [SerializeField] CharacterAppearanceCatalog appearanceCatalog;

        [Header("Fonts & Cozy UI")]
        [SerializeField] TMP_FontAsset displayBold;
        [SerializeField] TMP_FontAsset bodyFont;
        [SerializeField] TMP_FontAsset bodyBold;
        [SerializeField] Sprite modalFrameSp;
        [SerializeField] Sprite sectionBoxSp;
        [SerializeField] Sprite woodBtnSp;
        [SerializeField] Sprite greenBtnSp;
        [SerializeField] Sprite roundedSp;
        [SerializeField] Sprite shadowSp;

        [Header("32-bit Minigame Stage & Interactive Art")]
        [SerializeField] Sprite q1StageSp;
        [SerializeField] Sprite q1RulerSp;
        [SerializeField] Sprite q1PointerSp;
        [SerializeField] Sprite q2ParkBgSp;
        [SerializeField] Sprite q2RingSp;
        [SerializeField] Sprite q3ChalkboardSp;
        [SerializeField] Sprite q3LecturerSp;
        [SerializeField] Sprite[] q3ArrowSprites;
        [SerializeField] Sprite q3HitPadSp;
        [SerializeField] Sprite q4LaptopStageSp;
        [SerializeField] Sprite q4F5KeySp;
        [SerializeField] Sprite q7BusBodySp;
        [SerializeField] Sprite q7BusWheelSp;
        [SerializeField] Sprite q7BarricadeSp;
        [SerializeField] Sprite q7PuddleSp;
        [SerializeField] Sprite q8BalconyStageSp;
        [SerializeField] Sprite q8TrashCartSp;
        [SerializeField] Sprite q8TrashBagSp;
        [SerializeField] Sprite q1HandLeftSp;
        [SerializeField] Sprite q1HandRightSp;
        [SerializeField] Sprite q1HandSleeveLeftSp;
        [SerializeField] Sprite q1HandSleeveRightSp;

        RQ01_LibraryStudyMinigame rq01;
        RQ02_ParkExerciseMinigame rq02;
        RQ03_LectureQteMinigame rq03;
        RQ04_CourseRegistrationMinigame rq04;
        RQ07_BusChaseRunnerMinigame rq07;
        RQ08_TrashThrowMinigame rq08;
        bool stagesBuilt;

        public CharacterAppearanceCatalog Catalog => appearanceCatalog;

        public void WireReferences(
            DormStreetController dormCtrl,
            Canvas targetCanvas,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset dispBold, TMP_FontAsset bFont, TMP_FontAsset bBold,
            Sprite modalFrame, Sprite sectionBox, Sprite woodBtn, Sprite greenBtn, Sprite rounded, Sprite shadow,
            Sprite q1Stage, Sprite q1Ruler, Sprite q1Pointer,
            Sprite q2Park, Sprite q2Ring,
            Sprite q3Board, Sprite q3Lecturer, Sprite[] q3Arrows, Sprite q3HitPad,
            Sprite q4Laptop, Sprite q4F5Key,
            Sprite q7BusBody, Sprite q7BusWheel, Sprite q7Barricade, Sprite q7Puddle,
            Sprite q8BalconyStage, Sprite q8TrashCart, Sprite q8TrashBag,
            Sprite q1HandLeft = null, Sprite q1HandRight = null,
            Sprite q1HandSleeveLeft = null, Sprite q1HandSleeveRight = null)
        {
            dormController = dormCtrl;
            hudCanvas = targetCanvas;
            appearanceCatalog = catalog;
            displayBold = dispBold;
            bodyFont = bFont;
            bodyBold = bBold;
            modalFrameSp = modalFrame;
            sectionBoxSp = sectionBox;
            woodBtnSp = woodBtn;
            greenBtnSp = greenBtn;
            roundedSp = rounded;
            shadowSp = shadow;
            q1StageSp = q1Stage;
            q1RulerSp = q1Ruler;
            q1PointerSp = q1Pointer;
            q2ParkBgSp = q2Park;
            q2RingSp = q2Ring;
            q3ChalkboardSp = q3Board;
            q3LecturerSp = q3Lecturer;
            q3ArrowSprites = q3Arrows;
            q3HitPadSp = q3HitPad;
            q4LaptopStageSp = q4Laptop;
            q4F5KeySp = q4F5Key;
            q7BusBodySp = q7BusBody;
            q7BusWheelSp = q7BusWheel;
            q7BarricadeSp = q7Barricade;
            q7PuddleSp = q7Puddle;
            q8BalconyStageSp = q8BalconyStage;
            q8TrashCartSp = q8TrashCart;
            q8TrashBagSp = q8TrashBag;
            if (q1HandLeft != null) q1HandLeftSp = q1HandLeft;
            if (q1HandRight != null) q1HandRightSp = q1HandRight;
            if (q1HandSleeveLeft != null) q1HandSleeveLeftSp = q1HandSleeveLeft;
            if (q1HandSleeveRight != null) q1HandSleeveRightSp = q1HandSleeveRight;
        }

        void OnEnable()
        {
            if (dormController != null)
                dormController.OnMinigameRequested += HandleMinigameRequest;
        }

        void OnDisable()
        {
            if (dormController != null)
                dormController.OnMinigameRequested -= HandleMinigameRequest;
        }

        void EnsureStagesBuilt()
        {
            if (stagesBuilt || hudCanvas == null) return;

            rq01 = gameObject.AddComponent<RQ01_LibraryStudyMinigame>();
            rq01.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q1StageSp, q1RulerSp, q1PointerSp, roundedSp,
                appearanceCatalog, shadowSp, q1HandLeftSp, q1HandRightSp,
                q1HandSleeveLeftSp, q1HandSleeveRightSp);

            rq02 = gameObject.AddComponent<RQ02_ParkExerciseMinigame>();
            rq02.BuildStage(hudCanvas.transform, appearanceCatalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q2ParkBgSp, q2RingSp, roundedSp, shadowSp);

            rq03 = gameObject.AddComponent<RQ03_LectureQteMinigame>();
            rq03.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q3ChalkboardSp, q3LecturerSp, q3ArrowSprites, q3HitPadSp, roundedSp,
                appearanceCatalog, shadowSp);

            rq04 = gameObject.AddComponent<RQ04_CourseRegistrationMinigame>();
            rq04.BuildStage(hudCanvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q1StageSp != null ? q1StageSp : q4LaptopStageSp, q4F5KeySp, roundedSp,
                appearanceCatalog, shadowSp);

            rq07 = gameObject.AddComponent<RQ07_BusChaseRunnerMinigame>();
            rq07.BuildStage(hudCanvas.transform, appearanceCatalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q2ParkBgSp, q7BusBodySp, q7BusWheelSp, q7BarricadeSp, q7PuddleSp, roundedSp, shadowSp);

            rq08 = gameObject.AddComponent<RQ08_TrashThrowMinigame>();
            rq08.BuildStage(hudCanvas.transform, appearanceCatalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                q8BalconyStageSp, q8TrashCartSp, q8TrashBagSp, roundedSp, shadowSp);

            stagesBuilt = true;
        }

        public bool LaunchMinigame(string questId)
        {
            EnsureStagesBuilt();

            IMinigame target = ResolveMinigame(questId);
            if (target == null)
            {
                GameEventManager.RaiseSystemToast($"Không tìm thấy minigame {questId}.", ToastSeverity.Warning);
                return false;
            }

            if (IsAnyMinigameRunning())
                return false;

            var questData = PersonAQuestDefaults.GetOrCreate(questId);
            var stats = PlayerStatsManager.EnsureInstance();

            bool blockedByOverthinking = questId != GameIds.RQ_08;
            if (!stats.CanAcceptActivity(questData.staminaCost, blockedByOverthinking, out string failReason))
            {
                GameEventManager.RaiseSystemToast(failReason, ToastSeverity.Warning);
                return false;
            }

            float cd = stats.GetCooldownRemaining(questId);
            if (cd > 0.5f)
            {
                GameEventManager.RaiseSystemToast(
                    $"{questData.displayName} đang hồi chiêu ({Mathf.CeilToInt(cd)}s nữa).",
                    ToastSeverity.Info);
                return false;
            }

            if (questData.staminaCost > 0f)
                stats.TryConsumeStamina(questData.staminaCost, allowDropToZero: true, questData.displayName, out _);

            target.StartMinigame(questData, result => OnMinigameFinished(questData, result));
            return true;
        }

        public bool IsAnyMinigameRunning()
        {
            return (rq01 != null && rq01.IsRunning)
                || (rq02 != null && rq02.IsRunning)
                || (rq03 != null && rq03.IsRunning)
                || (rq04 != null && rq04.IsRunning)
                || (rq07 != null && rq07.IsRunning)
                || (rq08 != null && rq08.IsRunning);
        }

        public IMinigame ResolveMinigame(string questId)
        {
            EnsureStagesBuilt();
            switch (questId)
            {
                case GameIds.RQ_01: return rq01;
                case GameIds.RQ_02: return rq02;
                case GameIds.RQ_03: return rq03;
                case GameIds.RQ_04: return rq04;
                case GameIds.RQ_07: return rq07;
                case GameIds.RQ_08: return rq08;
                default: return null;
            }
        }

        void HandleMinigameRequest(string questId)
        {
            LaunchMinigame(questId);
        }

        void OnMinigameFinished(RepeatableQuestDataSO questData, MinigameResult result)
        {
            var stats = PlayerStatsManager.EnsureInstance();
            stats.ApplyMinigameCompletion(questData, result);

            if (result.IsCompleted)
            {
                GameEventManager.RaiseSystemToast(
                    string.IsNullOrEmpty(result.summaryMessage)
                        ? $"Hoàn thành {questData.displayName}!"
                        : result.summaryMessage,
                    ToastSeverity.Positive);
            }
            else if (result.outcome == MinigameOutcome.Failed)
            {
                GameEventManager.RaiseSystemToast(
                    string.IsNullOrEmpty(result.summaryMessage)
                        ? $"Chưa hoàn thành {questData.displayName} — thử lại nhé!"
                        : result.summaryMessage,
                    ToastSeverity.Warning);
            }

            dormController?.RefreshObjectiveBanner();
        }
    }
}
