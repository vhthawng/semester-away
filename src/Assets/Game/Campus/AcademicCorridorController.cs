using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// World-Space Academic Building Corridor cloned 1:1 from Building B's corridor geometry
    /// (same 26-unit tiled floor, 4 doors, wall sign, south balcony railing, courtyard vista trees,
    /// wooden exit mat, camera scroll, and PlayerExplorer scale). Dynamically adapts building/floor
    /// signs, room plaques, and 3 non-overlapping strolling student NPCs for Tòa A/B/C/D/E/F/G.
    /// </summary>
    public sealed class AcademicCorridorController : MonoBehaviour
    {
        public const float CorridorCenterX = 480f;

        [SerializeField] Chapter1Controller chapterController;
        [SerializeField] CharacterAppearanceCatalog appearanceCatalog;
        [SerializeField] TextMeshPro floorLabelText;
        [SerializeField] AcademicCorridorExitInteractable exitPortal;
        [SerializeField] AcademicCorridorDoorInteractable[] doors = new AcademicCorridorDoorInteractable[4];
        [SerializeField] Transform[] ambientNpcRoots = new Transform[3];
        [SerializeField] LayeredCharacterVisual[] ambientNpcVisuals = new LayeredCharacterVisual[3];

        readonly float[] npcMinX = { 473.2f, 479.8f, 485.6f };
        readonly float[] npcMaxX = { 478.0f, 484.4f, 490.4f };
        readonly float[] npcLaneY = { -1.35f, -0.35f, -1.55f };
        readonly float[] npcSpeeds = { 1.15f, 1.05f, 1.25f };
        readonly bool[] npcMovingLeft = { false, true, false };
        readonly float[] npcPauseTimers = { 0.4f, 1.1f, 0.7f };

        PlayerExplorer cachedPlayer;
        string activeBuildingLabel = "Tòa E";
        int activeFloorNum = 1;

        public string ActiveBuildingLabel => activeBuildingLabel;
        public int ActiveFloorNumber => activeFloorNum;

        public void Configure(
            Chapter1Controller ch1,
            CharacterAppearanceCatalog catalog,
            TextMeshPro floorLabel,
            AcademicCorridorExitInteractable exit,
            AcademicCorridorDoorInteractable[] corridorDoors,
            Transform[] npcRoots,
            LayeredCharacterVisual[] npcVisuals)
        {
            chapterController = ch1;
            appearanceCatalog = catalog;
            floorLabelText = floorLabel;
            exitPortal = exit;
            doors = corridorDoors;
            ambientNpcRoots = npcRoots;
            ambientNpcVisuals = npcVisuals;
        }

        void Start()
        {
            ApplyAmbientNpcAppearances();
        }

        public void EnterBuilding(string buildingLabel, Vector3 outdoorReturnPos)
        {
            if (chapterController == null) chapterController = FindAnyObjectByType<Chapter1Controller>();
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<PlayerExplorer>();

            activeBuildingLabel = string.IsNullOrWhiteSpace(buildingLabel)
                ? "Tòa B"
                : CourseCatalog.NormalizeBuildingName(buildingLabel);

            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            int day = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
            var todaySpec = CourseCatalog.GetTodayScheduledCourse(slot, day);

            char letter = ExtractBuildingLetter(activeBuildingLabel);
            activeFloorNum = 1;
            string scheduledRoomCode = null;
            if (todaySpec != null && CourseCatalog.NormalizeBuildingName(todaySpec.buildingName) == activeBuildingLabel)
            {
                scheduledRoomCode = CourseCatalog.GetRoomCode(todaySpec);
                activeFloorNum = ExtractFloorFromRoomCode(scheduledRoomCode, 1);
            }

            if (floorLabelText != null)
                floorLabelText.text = $"TẦNG {activeFloorNum} · {activeBuildingLabel.ToUpperInvariant()}";

            int floorPrefix = activeFloorNum * 100;
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] == null) continue;
                string code = $"{letter}{floorPrefix + (i + 1)}";
                bool isScheduled = !string.IsNullOrEmpty(scheduledRoomCode)
                    && string.Equals(code, scheduledRoomCode, System.StringComparison.OrdinalIgnoreCase);
                doors[i].SetupDoor(activeBuildingLabel, code, isScheduled ? todaySpec : null, todaySpec);
            }

            if (exitPortal != null)
                exitPortal.SetupReturn(activeBuildingLabel, outdoorReturnPos, chapterController);

            ApplyAmbientNpcAppearances();
            ResetAmbientNpcPositions();

            if (chapterController != null)
            {
                Vector3 spawnPos = new Vector3(CorridorCenterX - 8.2f, 0.0f, 0f);
                chapterController.TransitionPlayerToZone(Chapter1Zone.AcademicCorridor, spawnPos);
            }

            GameEventManager.RaiseSystemToast(
                $"Đã vào {activeBuildingLabel} (Tầng {activeFloorNum}) — mở Điện thoại [P] xem TKB để tìm đúng phòng học!",
                ToastSeverity.Info);
        }

        void ApplyAmbientNpcAppearances()
        {
            if (appearanceCatalog == null || ambientNpcVisuals == null) return;
            var profiles = new[]
            {
                new PlayerProfile { playerName = "Minh", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_SOFT, eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_KHTN },
                new PlayerProfile { playerName = "Thảo", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_LONG, eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_KHTN_WHITE },
                new PlayerProfile { playerName = "Khánh", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_BOB, eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_FIT_CNTT }
            };

            for (int i = 0; i < ambientNpcVisuals.Length && i < profiles.Length; i++)
            {
                if (ambientNpcVisuals[i] == null) continue;
                ambientNpcVisuals[i].ApplyProfile(profiles[i], appearanceCatalog);
                ambientNpcVisuals[i].SetPose(2, npcMovingLeft[i], 0);
            }
        }

        void ResetAmbientNpcPositions()
        {
            if (ambientNpcRoots == null) return;
            for (int i = 0; i < ambientNpcRoots.Length && i < npcMinX.Length; i++)
            {
                if (ambientNpcRoots[i] == null) continue;
                float startX = (npcMinX[i] + npcMaxX[i]) * 0.5f;
                ambientNpcRoots[i].position = new Vector3(startX, npcLaneY[i], 0f);
                if (ambientNpcVisuals != null && i < ambientNpcVisuals.Length && ambientNpcVisuals[i] != null)
                {
                    ambientNpcVisuals[i].SetBaseSortingOrder(Mathf.RoundToInt(-npcLaneY[i] * 100f) * 10);
                    ambientNpcVisuals[i].SetPose(2, npcMovingLeft[i], 0);
                }
            }
        }

        void Update()
        {
            if (chapterController == null || chapterController.CurrentZone != Chapter1Zone.AcademicCorridor)
                return;

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<PlayerExplorer>();
            Vector3 playerPos = cachedPlayer != null ? cachedPlayer.transform.position : new Vector3(-999f, -999f, 0f);
            float dt = Time.deltaTime;

            for (int i = 0; i < ambientNpcRoots.Length && i < npcMinX.Length; i++)
            {
                var rt = ambientNpcRoots[i];
                var vis = ambientNpcVisuals != null && i < ambientNpcVisuals.Length ? ambientNpcVisuals[i] : null;
                if (rt == null || vis == null) continue;

                // Politely yield/pause if player walks nearby so NPCs NEVER overlap the player
                float distToPlayer = Vector2.Distance(rt.position, playerPos);
                if (distToPlayer < 2.0f)
                {
                    vis.TickAnimation(false, dt);
                    continue;
                }

                if (npcPauseTimers[i] > 0f)
                {
                    npcPauseTimers[i] -= dt;
                    vis.TickAnimation(false, dt);
                    continue;
                }

                float dir = npcMovingLeft[i] ? -1f : 1f;
                Vector3 p = rt.position;
                p.x += dir * npcSpeeds[i] * dt;
                if (p.x <= npcMinX[i])
                {
                    p.x = npcMinX[i];
                    npcMovingLeft[i] = false;
                    npcPauseTimers[i] = 1.1f + (i * 0.35f);
                }
                else if (p.x >= npcMaxX[i])
                {
                    p.x = npcMaxX[i];
                    npcMovingLeft[i] = true;
                    npcPauseTimers[i] = 1.0f + (i * 0.4f);
                }
                p.y = npcLaneY[i];
                rt.position = p;
                vis.SetBaseSortingOrder(Mathf.RoundToInt(-p.y * 100f) * 10);
                vis.SetPose(2, npcMovingLeft[i], vis.CurrentFrame);
                vis.TickAnimation(true, dt);
            }
        }

        static char ExtractBuildingLetter(string label)
        {
            if (string.IsNullOrEmpty(label)) return 'B';
            for (int i = label.Length - 1; i >= 0; i--)
            {
                char ch = char.ToUpperInvariant(label[i]);
                if (ch >= 'A' && ch <= 'G') return ch;
            }
            return 'B';
        }

        static int ExtractFloorFromRoomCode(string roomCode, int fallback)
        {
            if (string.IsNullOrEmpty(roomCode)) return fallback;
            for (int i = 0; i < roomCode.Length; i++)
            {
                if (char.IsDigit(roomCode[i]))
                {
                    int f = roomCode[i] - '0';
                    return Mathf.Clamp(f, 1, 4);
                }
            }
            return fallback;
        }
    }
}
