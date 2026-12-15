using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Simulates living KHTN CS2 campus life during daytime hours:
    /// - Commuter students riding motorbikes into Parking Lot 1, walking to campus buildings,
    ///   staying inside briefly, then returning to ride home.
    /// - Strolling pedestrian students walking between campus buildings along open paths.
    /// Automatically clears all ambient traffic past 17:30 curfew.
    /// </summary>
    public sealed class CampusAmbientTrafficController : MonoBehaviour
    {
        public enum CommuterPhase
        {
            IdlePause = 0,
            RideIn = 1,
            WalkToBuilding = 2,
            InsideBuilding = 3,
            WalkToBike = 4,
            RideOut = 5
        }

        [Serializable]
        public sealed class CommuterAgent
        {
            public string label;
            public LayeredCharacterVisual studentVisual;
            public GameObject motorbikeGo;
            public SpriteRenderer motorbikeSr;
            public Vector3[] bikeApproachPath;
            public Vector3 parkSpot;
            public Vector3[] walkToBuildingPath;
            public Vector3[] bikeExitPath;
            public float startDelay = 1.5f;
            public float rideSpeed = 4.6f;
            public float walkSpeed = 2.3f;
            public float stayDuration = 12f;

            [NonSerialized] public CommuterPhase phase;
            [NonSerialized] public int waypointIndex;
            [NonSerialized] public float timer;
        }

        [Serializable]
        public sealed class PedestrianAgent
        {
            public string label;
            public LayeredCharacterVisual studentVisual;
            public Vector3[] outboundPath;
            public float startDelay = 2f;
            public float walkSpeed = 2.15f;
            public float stayDuration = 9f;

            [NonSerialized] public bool goingOutbound = true;
            [NonSerialized] public bool insideBuilding;
            [NonSerialized] public int waypointIndex;
            [NonSerialized] public float timer;
        }

        [SerializeField] CommuterAgent[] commuters = Array.Empty<CommuterAgent>();
        [SerializeField] PedestrianAgent[] pedestrians = Array.Empty<PedestrianAgent>();

        bool isCurfewSuspended;

        public bool IsTrafficSuspendedForCurfew => isCurfewSuspended;
        public int CommuterCount => commuters != null ? commuters.Length : 0;
        public int PedestrianCount => pedestrians != null ? pedestrians.Length : 0;

        public void ConfigureAgents(CommuterAgent[] commuterAgents, PedestrianAgent[] pedestrianAgents)
        {
            commuters = commuterAgents ?? Array.Empty<CommuterAgent>();
            pedestrians = pedestrianAgents ?? Array.Empty<PedestrianAgent>();
        }

        void OnEnable()
        {
            GameEventManager.OnCurfewChanged += HandleCurfewChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
        }

        void OnDisable()
        {
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
        }

        void Start()
        {
            ResetCycles();
            ApplyCurfewState(DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep);
        }

        void Update()
        {
            bool curfewNow = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            if (curfewNow != isCurfewSuspended)
                ApplyCurfewState(curfewNow);

            if (isCurfewSuspended) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < commuters.Length; i++)
                TickCommuter(commuters[i], dt);

            for (int i = 0; i < pedestrians.Length; i++)
                TickPedestrian(pedestrians[i], dt);
        }

        void HandleCurfewChanged(bool mustReturnHome) => ApplyCurfewState(mustReturnHome);

        void HandleDayAdvanced(int _)
        {
            ResetCycles();
            ApplyCurfewState(DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep);
        }

        public void ResetCycles()
        {
            if (commuters != null)
            {
                foreach (var c in commuters)
                {
                    if (c == null) continue;
                    c.phase = CommuterPhase.IdlePause;
                    c.waypointIndex = 0;
                    c.timer = Mathf.Max(0.4f, c.startDelay);
                    SetGameObjectVisible(c.motorbikeGo, false);
                    SetVisualVisible(c.studentVisual, false);
                }
            }

            if (pedestrians != null)
            {
                foreach (var p in pedestrians)
                {
                    if (p == null) continue;
                    p.goingOutbound = true;
                    p.insideBuilding = true;
                    p.waypointIndex = 0;
                    p.timer = Mathf.Max(0.4f, p.startDelay);
                    SetVisualVisible(p.studentVisual, false);
                }
            }
        }

        public void ApplyCurfewState(bool curfewActive)
        {
            isCurfewSuspended = curfewActive;
            if (!curfewActive) return;

            if (commuters != null)
            {
                foreach (var c in commuters)
                {
                    if (c == null) continue;
                    SetGameObjectVisible(c.motorbikeGo, false);
                    SetVisualVisible(c.studentVisual, false);
                }
            }

            if (pedestrians != null)
            {
                foreach (var p in pedestrians)
                {
                    if (p == null) continue;
                    SetVisualVisible(p.studentVisual, false);
                }
            }
        }

        void TickCommuter(CommuterAgent c, float dt)
        {
            if (c == null || c.studentVisual == null || c.motorbikeGo == null) return;

            switch (c.phase)
            {
                case CommuterPhase.IdlePause:
                    c.timer -= dt;
                    if (c.timer <= 0f)
                    {
                        Vector3 startPos = (c.bikeApproachPath != null && c.bikeApproachPath.Length > 0)
                            ? c.bikeApproachPath[0]
                            : c.parkSpot;
                        c.motorbikeGo.transform.position = startPos;
                        c.studentVisual.transform.position = startPos + new Vector3(0f, 0.08f, 0f);
                        SetGameObjectVisible(c.motorbikeGo, true);
                        SetVisualVisible(c.studentVisual, true);
                        c.waypointIndex = 1;
                        c.phase = CommuterPhase.RideIn;
                    }
                    break;

                case CommuterPhase.RideIn:
                    Vector3 rideTarget = c.bikeApproachPath != null && c.waypointIndex < c.bikeApproachPath.Length
                        ? c.bikeApproachPath[c.waypointIndex]
                        : c.parkSpot;

                    if (MoveMotorbikeStep(c, rideTarget, c.rideSpeed, dt))
                    {
                        if (c.bikeApproachPath != null && c.waypointIndex < c.bikeApproachPath.Length)
                        {
                            c.waypointIndex++;
                        }
                        else
                        {
                            // Arrived at parkSpot: bike faces North, student dismounts cleanly
                            c.motorbikeGo.transform.position = c.parkSpot;
                            c.motorbikeGo.transform.rotation = Quaternion.identity;
                            if (c.motorbikeSr != null)
                                c.motorbikeSr.sortingOrder = Mathf.RoundToInt(-c.parkSpot.y * 100f) - 2;
                            c.studentVisual.transform.position = c.parkSpot + new Vector3(0.45f, 0f, 0f);
                            c.waypointIndex = 0;
                            c.phase = CommuterPhase.WalkToBuilding;
                        }
                    }
                    break;

                case CommuterPhase.WalkToBuilding:
                    if (c.walkToBuildingPath == null || c.walkToBuildingPath.Length == 0)
                    {
                        EnterBuildingPhase(c);
                        break;
                    }

                    Vector3 target = c.walkToBuildingPath[Mathf.Clamp(c.waypointIndex, 0, c.walkToBuildingPath.Length - 1)];
                    if (MoveWalkerStep(c.studentVisual, target, c.walkSpeed, dt))
                    {
                        c.waypointIndex++;
                        if (c.waypointIndex >= c.walkToBuildingPath.Length)
                            EnterBuildingPhase(c);
                    }
                    break;

                case CommuterPhase.InsideBuilding:
                    c.timer -= dt;
                    if (c.timer <= 0f)
                    {
                        Vector3 exitDoor = (c.walkToBuildingPath != null && c.walkToBuildingPath.Length > 0)
                            ? c.walkToBuildingPath[c.walkToBuildingPath.Length - 1]
                            : c.parkSpot;
                        c.studentVisual.transform.position = exitDoor;
                        SetVisualVisible(c.studentVisual, true);
                        c.waypointIndex = (c.walkToBuildingPath != null ? c.walkToBuildingPath.Length - 1 : 0);
                        c.phase = CommuterPhase.WalkToBike;
                    }
                    break;

                case CommuterPhase.WalkToBike:
                    Vector3 walkBackTarget = (c.walkToBuildingPath != null && c.waypointIndex >= 0 && c.waypointIndex < c.walkToBuildingPath.Length)
                        ? c.walkToBuildingPath[c.waypointIndex]
                        : c.parkSpot + new Vector3(0.45f, 0f, 0f);

                    if (MoveWalkerStep(c.studentVisual, walkBackTarget, c.walkSpeed, dt))
                    {
                        c.waypointIndex--;
                        if (c.waypointIndex < -1)
                        {
                            c.studentVisual.transform.position = c.parkSpot + new Vector3(0f, 0.08f, 0f);
                            c.waypointIndex = 0;
                            c.phase = CommuterPhase.RideOut;
                        }
                    }
                    break;

                case CommuterPhase.RideOut:
                    if (c.bikeExitPath == null || c.waypointIndex >= c.bikeExitPath.Length)
                    {
                        SetGameObjectVisible(c.motorbikeGo, false);
                        SetVisualVisible(c.studentVisual, false);
                        c.timer = UnityEngine.Random.Range(4f, 8f);
                        c.phase = CommuterPhase.IdlePause;
                        break;
                    }

                    Vector3 exitTarget = c.bikeExitPath[c.waypointIndex];
                    if (MoveMotorbikeStep(c, exitTarget, c.rideSpeed, dt))
                        c.waypointIndex++;
                    break;
            }
        }

        void EnterBuildingPhase(CommuterAgent c)
        {
            SetVisualVisible(c.studentVisual, false);
            c.timer = Mathf.Max(6f, c.stayDuration + UnityEngine.Random.Range(-2f, 4f));
            c.phase = CommuterPhase.InsideBuilding;
        }

        void TickPedestrian(PedestrianAgent p, float dt)
        {
            if (p == null || p.studentVisual == null || p.outboundPath == null || p.outboundPath.Length < 2)
                return;

            if (p.insideBuilding)
            {
                p.timer -= dt;
                if (p.timer <= 0f)
                {
                    p.insideBuilding = false;
                    int spawnIdx = p.goingOutbound ? 0 : p.outboundPath.Length - 1;
                    p.studentVisual.transform.position = p.outboundPath[spawnIdx];
                    p.waypointIndex = p.goingOutbound ? 1 : p.outboundPath.Length - 2;
                    SetVisualVisible(p.studentVisual, true);
                }
                return;
            }

            Vector3 target = p.outboundPath[Mathf.Clamp(p.waypointIndex, 0, p.outboundPath.Length - 1)];
            if (!MoveWalkerStep(p.studentVisual, target, p.walkSpeed, dt)) return;

            if (p.goingOutbound)
            {
                if (p.waypointIndex < p.outboundPath.Length - 1)
                {
                    p.waypointIndex++;
                }
                else
                {
                    SetVisualVisible(p.studentVisual, false);
                    p.insideBuilding = true;
                    p.goingOutbound = false;
                    p.timer = p.stayDuration + UnityEngine.Random.Range(-1.5f, 3.5f);
                }
            }
            else
            {
                if (p.waypointIndex > 0)
                {
                    p.waypointIndex--;
                }
                else
                {
                    SetVisualVisible(p.studentVisual, false);
                    p.insideBuilding = true;
                    p.goingOutbound = true;
                    p.timer = p.stayDuration + UnityEngine.Random.Range(-1.5f, 3.5f);
                }
            }
        }

        static bool MoveMotorbikeStep(CommuterAgent c, Vector3 target, float speed, float dt)
        {
            Vector3 pos = c.motorbikeGo.transform.position;
            Vector2 delta = target - pos;
            float dist = delta.magnitude;
            if (dist <= 0.08f)
            {
                c.motorbikeGo.transform.position = target;
                c.studentVisual.transform.position = target + new Vector3(0f, 0.08f, 0f);
                return true;
            }

            Vector2 dir = delta / dist;
            Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
            c.motorbikeGo.transform.position = next;
            c.motorbikeGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

            int baseOrder = Mathf.RoundToInt(-next.y * 100f);
            if (c.motorbikeSr != null) c.motorbikeSr.sortingOrder = baseOrder;

            c.studentVisual.transform.position = next + new Vector3(0f, 0.08f, 0f);
            ApplyDirectionalPose(c.studentVisual, dir, false, 0f);
            c.studentVisual.SetBaseSortingOrder(baseOrder + 4);
            return false;
        }

        internal static bool MoveWalkerStep(LayeredCharacterVisual visual, Vector3 target, float speed, float dt)
        {
            Vector3 pos = visual.transform.position;
            Vector2 delta = target - pos;
            float dist = delta.magnitude;
            if (dist <= 0.06f)
            {
                visual.transform.position = target;
                visual.TickAnimation(false, dt);
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-target.y * 100f));
                return true;
            }

            Vector2 dir = delta / dist;
            Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
            visual.transform.position = next;
            ApplyDirectionalPose(visual, dir, true, dt);
            visual.SetBaseSortingOrder(Mathf.RoundToInt(-next.y * 100f));
            return false;
        }

        internal static void ApplyDirectionalPose(LayeredCharacterVisual visual, Vector2 dir, bool moving, float dt)
        {
            int facing;
            bool flipX;
            if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
            {
                facing = 2;
                flipX = dir.x < 0f;
            }
            else
            {
                facing = dir.y > 0f ? 1 : 0;
                flipX = false;
            }

            visual.SetPose(facing, flipX, moving ? visual.CurrentFrame : 0);
            if (moving)
                visual.TickAnimation(true, dt);
            else
                visual.TickAnimation(false, 0.1f);
        }

        static void SetVisualVisible(LayeredCharacterVisual visual, bool visible)
        {
            if (visual != null && visual.gameObject.activeSelf != visible)
                visual.gameObject.SetActive(visible);
        }

        static void SetGameObjectVisible(GameObject go, bool visible)
        {
            if (go != null && go.activeSelf != visible)
                go.SetActive(visible);
        }
    }
}
