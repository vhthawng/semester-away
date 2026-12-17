using System;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.DormStreet;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Session-only "Dẫn đường" state for the phone jobs app (not saved to the slot).
    /// Resolves the current world target at runtime: the quest's WorldQuestBeacon in its own scene,
    /// the VinBus 08 stop when the quest lives in the other scene, or the dorm door when the
    /// player and the target are on different sides of the P.204 interior.
    /// </summary>
    public sealed class QuestGuidance : MonoBehaviour
    {
        public const float ArriveDistance = 2.0f;
        public const float InteriorMinX = 100f;
        const float ResolveInterval = 0.5f;

        static QuestGuidance instance;
        public static QuestGuidance Instance => instance;

        /// <summary>Fired with the guided quest id, or null when guidance stops.</summary>
        public static event Action<string> OnGuidanceChanged;

        public string GuidedQuestId { get; private set; }
        public bool IsGuiding => !string.IsNullOrEmpty(GuidedQuestId);
        public Transform CurrentTarget { get; private set; }
        /// <summary>True when the current target is the quest location itself (not a bus stop or door).</summary>
        public bool TargetIsFinal { get; private set; }

        PlayerExplorer player;
        float resolveTimer;

        public static QuestGuidance EnsureInstance()
        {
            if (instance != null) return instance;
            var go = new GameObject("QuestGuidance");
            instance = go.AddComponent<QuestGuidance>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            return instance;
        }

        public static bool IsGuidingQuest(string questId)
            => instance != null && instance.IsGuiding && instance.GuidedQuestId == questId;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Starts guidance, or stops it when the same quest is already guided.</summary>
        public void ToggleGuidance(string questId)
        {
            if (IsGuidingQuest(questId)) Stop();
            else StartGuidance(questId);
        }

        public void StartGuidance(string questId)
        {
            if (string.IsNullOrEmpty(questId) || !RepeatableQuestGuideTable.TryGet(questId, out _)) return;
            GuidedQuestId = questId;
            player = null;
            ResolveTarget();
            OnGuidanceChanged?.Invoke(GuidedQuestId);
        }

        public void Stop()
        {
            if (!IsGuiding && CurrentTarget == null) return;
            GuidedQuestId = null;
            CurrentTarget = null;
            TargetIsFinal = false;
            OnGuidanceChanged?.Invoke(null);
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            player = null;
            if (scene.name == GameIds.SCENE_MAIN_MENU || scene.name == GameIds.SCENE_CHARACTER_CREATE)
            {
                Stop();
                return;
            }
            if (!IsGuiding) return;
            CurrentTarget = null;
            resolveTimer = 0f;
            ResolveTarget();
            OnGuidanceChanged?.Invoke(GuidedQuestId);
        }

        void Update()
        {
            if (!IsGuiding) return;

            resolveTimer -= Time.unscaledDeltaTime;
            if (CurrentTarget == null || resolveTimer <= 0f)
            {
                resolveTimer = ResolveInterval;
                var before = CurrentTarget;
                ResolveTarget();
                if (before != CurrentTarget) OnGuidanceChanged?.Invoke(GuidedQuestId);
            }

            if (TargetIsFinal && CurrentTarget != null)
            {
                var p = FindPlayer();
                if (p != null && Vector2.Distance(p.transform.position, CurrentTarget.position) <= ArriveDistance)
                    Stop();
            }
        }

        /// <summary>Re-evaluates the world target for the active scene. Public for verifiers.</summary>
        public void ResolveTarget()
        {
            CurrentTarget = null;
            TargetIsFinal = false;
            if (!IsGuiding || !RepeatableQuestGuideTable.TryGet(GuidedQuestId, out var entry)) return;

            string activeScene = SceneManager.GetActiveScene().name;
            var p = FindPlayer();
            Vector3 from = p != null ? p.transform.position : Vector3.zero;

            if (entry.sceneName != activeScene)
            {
                CurrentTarget = FindNearestBusStop(from);
                return;
            }

            var beacon = FindBeaconFor(GuidedQuestId);
            if (beacon == null) return;

            CurrentTarget = beacon.transform;
            TargetIsFinal = true;

            if (p != null && IsInterior(from) != IsInterior(CurrentTarget.position))
            {
                var door = FindNearestDoor(from, IsInterior(from));
                if (door != null)
                {
                    CurrentTarget = door;
                    TargetIsFinal = false;
                }
            }
        }

        public static bool IsInterior(Vector3 worldPos) => worldPos.x > InteriorMinX;

        public static WorldQuestBeacon FindBeaconFor(string questId)
        {
            var beacons = FindObjectsByType<WorldQuestBeacon>(FindObjectsSortMode.None);
            for (int i = 0; i < beacons.Length; i++)
            {
                var ids = beacons[i].QuestIds;
                if (ids == null) continue;
                for (int j = 0; j < ids.Length; j++)
                    if (ids[j] == questId) return beacons[i];
            }
            return null;
        }

        public static Transform FindNearestBusStop(Vector3 from)
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (var stop in FindObjectsByType<CampusBus08Interactable>(FindObjectsSortMode.None))
                Consider(stop.transform, from, ref best, ref bestDist);
            foreach (var stop in FindObjectsByType<BusStop08Interactable>(FindObjectsSortMode.None))
                Consider(stop.transform, from, ref best, ref bestDist);
            return best;
        }

        static Transform FindNearestDoor(Vector3 from, bool interiorSide)
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (var door in FindObjectsByType<DormDoorPortalInteractable>(FindObjectsSortMode.None))
            {
                if (IsInterior(door.transform.position) != interiorSide) continue;
                Consider(door.transform, from, ref best, ref bestDist);
            }
            return best;
        }

        static void Consider(Transform candidate, Vector3 from, ref Transform best, ref float bestDist)
        {
            float d = Vector2.Distance(candidate.position, from);
            if (d < bestDist)
            {
                bestDist = d;
                best = candidate;
            }
        }

        PlayerExplorer FindPlayer()
        {
            if (player == null) player = FindAnyObjectByType<PlayerExplorer>();
            return player;
        }
    }
}
