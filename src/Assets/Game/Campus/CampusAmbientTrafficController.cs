using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Simulates living KHTN CS2 campus life during daytime hours:
    /// - Commuter students dynamically randomized per trip (gender, hair, eyes, skin, outfit, bike paint, helmet tint)
    ///   riding modular riderless 3-direction 32-bit motorbikes with genuine 2-frame SEATED riding animation
    ///   (bent knees on footboard, hands gripping handlebars, snug 3-direction helmet, independent suspension bob),
    ///   parking in Parking Lot 1 or Parking Lot 2, taking off the helmet and walking with full 4-dir animation +
    ///   real-time Physics2D obstacle avoidance + overhead thinking chat bubbles into campus buildings, then returning.
    /// - Strolling pedestrian students distributed across every zone of the campus (West/East/North/South/Center)
    ///   using verified walkway routes + real-time Physics2D obstacle avoidance & turn-around steering so they never
    ///   walk through buildings, trees, fences, benches, or the pond.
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

        internal sealed class ThinkingBubbleRig
        {
            public GameObject root;
            public SpriteRenderer bgSr;
            public TextMeshPro textMesh;
            public Vector3 baseLocalPos;
            public float timer;
            public bool showing;
            public int lastPhraseIdx = -1;
        }

        [Serializable]
        public sealed class CommuterAgent
        {
            public string label;
            public LayeredCharacterVisual studentVisual;
            public GameObject motorbikeGo;
            public SpriteRenderer motorbikeSr;
            public SpriteRenderer motorbikeFrontSr;
            public Vector3[] bikeApproachPath;
            public Vector3 parkSpot;
            public Vector3[] walkToBuildingPath;
            public Vector3[] bikeExitPath;
            public float startDelay = 1.5f;
            public float rideSpeed = 4.6f;
            public float walkSpeed = 2.3f;
            public float stayDuration = 8.5f;

            [NonSerialized] public CommuterPhase phase;
            [NonSerialized] public int waypointIndex;
            [NonSerialized] public float timer;
            [NonSerialized] public float enginePhase;
            [NonSerialized] public float riderMotionPhase;
            [NonSerialized] public float rideAnimTimer;
            [NonSerialized] public float stuckTimer;
            [NonSerialized] public Vector3 lastCheckPos;
            [NonSerialized] public SpriteRenderer helmetSr;
            [NonSerialized] public GameObject studentShadowGo;
            [NonSerialized] public Color bikeColor = Color.white;
            [NonSerialized] public Color helmetColor = Color.white;
            [NonSerialized] internal ThinkingBubbleRig thoughtBubble;
        }

        [Serializable]
        public sealed class PedestrianAgent
        {
            public string label;
            public LayeredCharacterVisual studentVisual;
            public Vector3[] outboundPath;
            public float startDelay = 1.5f;
            public float walkSpeed = 2.15f;
            public float stayDuration = 5.5f;

            [NonSerialized] public bool goingOutbound = true;
            [NonSerialized] public bool insideBuilding;
            [NonSerialized] public int waypointIndex;
            [NonSerialized] public float timer;
            [NonSerialized] public float stuckTimer;
            [NonSerialized] public Vector3 lastCheckPos;
            [NonSerialized] internal ThinkingBubbleRig thoughtBubble;
        }

        static readonly string[] StudentThoughts =
        {
            "Giải tích 1B khó quá...",
            "Trưa ăn cơm sườn ha?",
            "Sắp giờ ĐK tín chỉ!",
            "Buýt 08 đông ghê...",
            "Chiều ghé thư viện ôn",
            "Code bug từ sáng giờ",
            "Quên thẻ SV không ta?",
            "Trà tắc đầu hẻm ngon!",
            "Đừng mưa lúc tan học",
            "Hôm nay thầy điểm danh",
            "Cà phê sữa đá tỉnh ngủ",
            "Phòng B204 lầu 2 nè",
            "Deadline tối nay rồi!",
            "Đi bộ quanh hồ mát ghê",
            "Lát ghé Căn-tin ăn mì",
            "Thi cuối kỳ tới nơi!",
            "Tìm chỗ gửi xe bãi 1",
            "KHTN nắng đẹp quá",
            "Sắp tới giờ thể dục!",
            "Vườn Điều hôm nay mát"
        };

        static readonly string[] RiderThoughts =
        {
            "Sắp trễ tiết 1 rồi!",
            "Tìm chỗ trống bãi xe!",
            "Kẹt xe ngoài cổng...",
            "Đội nón bảo hiểm kỹ nè",
            "Chạy chậm trong sân",
            "Gửi xe xong ăn sáng!",
            "Hôm nay đi học sớm!"
        };

        // Paint tints for neutral white/silver 32-bit motorbike fairing
        static readonly Color[] BikePaintPalette =
        {
            new Color(0.92f, 0.28f, 0.24f, 1f), // Crimson Wave red
            new Color(0.24f, 0.50f, 0.88f, 1f), // Ocean Vision blue
            new Color(0.96f, 0.94f, 0.88f, 1f), // Pearl cream white
            new Color(0.26f, 0.72f, 0.62f, 1f), // Mint teal
            new Color(0.42f, 0.46f, 0.54f, 1f), // Matte slate grey
            new Color(0.92f, 0.68f, 0.22f, 1f)  // Warm amber yellow
        };

        static readonly Color[] HelmetPaintPalette =
        {
            new Color(0.95f, 0.94f, 0.90f, 1f), // Classic white
            new Color(0.24f, 0.44f, 0.78f, 1f), // KHTN blue
            new Color(0.86f, 0.26f, 0.28f, 1f), // Cherry red
            new Color(0.92f, 0.74f, 0.26f, 1f), // Mustard yellow
            new Color(0.28f, 0.32f, 0.38f, 1f), // Charcoal black
            new Color(0.32f, 0.68f, 0.56f, 1f)  // Pastel mint
        };

        // Steering probe fan angles (degrees) when avoiding solid campus obstacles
        static readonly float[] SteerProbeAnglesDeg = { 32f, -32f, 64f, -64f, 96f, -96f, 132f, -132f };
        static readonly RaycastHit2D[] CastHitBuffer = new RaycastHit2D[12];
        static readonly Collider2D[] OverlapBuffer = new Collider2D[8];
        static readonly Vector2 FootOffset = new Vector2(0f, 0.22f);
        const float FootRadius = 0.24f;
        const float ObstacleLookahead = 0.62f;

        // Exact pixel-verified seated scale (layersRoot is 1.12 -> 0.9375 * 1.12 = 1.05, matching motoScale = 1.05)
        const float SeatedRootScale = 1.05f / 1.12f;
        const float SideSeatOffsetX = 11f * (1.05f / 48f); // ~0.241 units back onto brown saddle
        const float SideSeatOffsetY = 6f * (1.05f / 48f);  // ~0.131 units onto footboard
        const float VertSeatOffsetY = 9f * (1.05f / 48f);  // ~0.197 units seated height

        [SerializeField] CommuterAgent[] commuters = Array.Empty<CommuterAgent>();
        [SerializeField] PedestrianAgent[] pedestrians = Array.Empty<PedestrianAgent>();

        [Header("Appearance Catalog (Random NPC Riders)")]
        [SerializeField] CharacterAppearanceCatalog appearanceCatalog;

        [Header("32-bit Modular Riderless Motorbike, Helmet & Thinking Bubble Assets")]
        [SerializeField] Sprite motoSideBack;
        [SerializeField] Sprite motoSideFront;
        [SerializeField] Sprite motoUp;
        [SerializeField] Sprite motoDownFront;
        [SerializeField] Sprite motoParkedSide;
        [SerializeField] Sprite helmetSide;
        [SerializeField] Sprite helmetUp;
        [SerializeField] Sprite helmetDown;
        [SerializeField] Sprite thinkingBubbleSprite;
        [SerializeField] TMP_FontAsset bubbleFont;

        bool isCurfewSuspended;

        public bool IsTrafficSuspendedForCurfew => isCurfewSuspended;
        public int CommuterCount => commuters != null ? commuters.Length : 0;
        public int PedestrianCount => pedestrians != null ? pedestrians.Length : 0;
        public bool HasModularMotorbikeSprites =>
            motoSideBack != null && motoSideFront != null
            && motoUp != null && motoDownFront != null
            && motoParkedSide != null
            && helmetSide != null && helmetUp != null && helmetDown != null;

        public void ConfigureAgents(CommuterAgent[] commuterAgents, PedestrianAgent[] pedestrianAgents)
        {
            commuters = commuterAgents ?? Array.Empty<CommuterAgent>();
            pedestrians = pedestrianAgents ?? Array.Empty<PedestrianAgent>();
        }

        public void ConfigureVisualAssets(
            CharacterAppearanceCatalog catalog,
            Sprite sideBack,
            Sprite sideFront,
            Sprite upBike,
            Sprite downFront,
            Sprite parkedSide,
            Sprite helmetSideSp,
            Sprite helmetUpSp,
            Sprite helmetDownSp,
            Sprite thoughtBubbleSp,
            TMP_FontAsset font)
        {
            appearanceCatalog = catalog;
            motoSideBack = sideBack;
            motoSideFront = sideFront;
            motoUp = upBike;
            motoDownFront = downFront;
            motoParkedSide = parkedSide;
            helmetSide = helmetSideSp;
            helmetUp = helmetUpSp;
            helmetDown = helmetDownSp;
            thinkingBubbleSprite = thoughtBubbleSp;
            bubbleFont = font;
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
            EnsureRigsCreated();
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

        void EnsureRigsCreated()
        {
            if (commuters != null)
            {
                for (int i = 0; i < commuters.Length; i++)
                {
                    var c = commuters[i];
                    if (c?.studentVisual == null) continue;

                    if (c.thoughtBubble == null)
                        c.thoughtBubble = CreateThinkingBubble(c.studentVisual.transform, 1.0f + i * 1.4f);

                    if (c.helmetSr == null)
                        c.helmetSr = CreateHelmetRenderer(c.studentVisual);

                    if (c.studentShadowGo == null)
                    {
                        var sh = c.studentVisual.transform.Find("Shadow");
                        if (sh != null) c.studentShadowGo = sh.gameObject;
                    }

                    if (c.motorbikeGo != null && c.motorbikeFrontSr == null)
                    {
                        var frontTr = c.motorbikeGo.transform.Find("BikeFrontShield");
                        if (frontTr != null)
                        {
                            c.motorbikeFrontSr = frontTr.GetComponent<SpriteRenderer>();
                        }
                        else
                        {
                            var fg = new GameObject("BikeFrontShield");
                            fg.transform.SetParent(c.motorbikeGo.transform, false);
                            c.motorbikeFrontSr = fg.AddComponent<SpriteRenderer>();
                        }
                        if (c.motorbikeFrontSr != null)
                            c.motorbikeFrontSr.gameObject.SetActive(false);
                    }
                }
            }

            if (pedestrians != null)
            {
                for (int i = 0; i < pedestrians.Length; i++)
                {
                    if (pedestrians[i]?.studentVisual != null && pedestrians[i].thoughtBubble == null)
                        pedestrians[i].thoughtBubble = CreateThinkingBubble(pedestrians[i].studentVisual.transform, 0.7f + (i % 6) * 1.15f);
                }
            }
        }

        SpriteRenderer CreateHelmetRenderer(LayeredCharacterVisual visual)
        {
            Transform parent = visual.OutfitRenderer != null && visual.OutfitRenderer.transform.parent != null
                ? visual.OutfitRenderer.transform.parent
                : visual.transform;
            var go = new GameObject("RiderHelmet");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1.00f, 0f);
            go.transform.localScale = Vector3.one;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = helmetSide;
            go.SetActive(false);
            return sr;
        }

        void RandomizeCommuterAppearance(CommuterAgent c)
        {
            c.bikeColor = BikePaintPalette[UnityEngine.Random.Range(0, BikePaintPalette.Length)];
            c.helmetColor = HelmetPaintPalette[UnityEngine.Random.Range(0, HelmetPaintPalette.Length)];

            if (c.motorbikeSr != null) c.motorbikeSr.color = c.bikeColor;
            if (c.motorbikeFrontSr != null) c.motorbikeFrontSr.color = c.bikeColor;
            if (c.helmetSr != null) c.helmetSr.color = c.helmetColor;

            if (appearanceCatalog == null || c.studentVisual == null) return;
            c.studentVisual.ApplyProfile(CreateRandomStudentProfile(c.label), appearanceCatalog);
        }

        PlayerProfile CreateRandomStudentProfile(string baseName)
        {
            var gender = UnityEngine.Random.value < 0.5f ? GenderId.Male : GenderId.Female;
            var hairs = appearanceCatalog.GetHairsForGender(gender);
            string hairId = hairs.Count > 0
                ? hairs[UnityEngine.Random.Range(0, hairs.Count)].id
                : (gender == GenderId.Male ? GameIds.HAIR_MALE_SOFT : GameIds.HAIR_FEMALE_LONG);
            string eyeId = appearanceCatalog.eyes.Count > 0
                ? appearanceCatalog.eyes[UnityEngine.Random.Range(0, appearanceCatalog.eyes.Count)].id
                : GameIds.EYE_ROUND;
            string skinId = appearanceCatalog.skins.Count > 0
                ? appearanceCatalog.skins[UnityEngine.Random.Range(0, appearanceCatalog.skins.Count)].id
                : GameIds.SKIN_LIGHT;
            string outfitId = appearanceCatalog.outfits.Count > 0
                ? appearanceCatalog.outfits[UnityEngine.Random.Range(0, appearanceCatalog.outfits.Count)].id
                : GameIds.OUTFIT_KHTN;

            return new PlayerProfile
            {
                playerName = baseName,
                gender = gender,
                hairId = hairId,
                eyeId = eyeId,
                skinId = skinId,
                outfitId = outfitId
            };
        }

        ThinkingBubbleRig CreateThinkingBubble(Transform npcTransform, float initialWait)
        {
            var go = new GameObject("ThinkingBubble");
            go.transform.SetParent(npcTransform, false);
            var basePos = new Vector3(0f, 1.76f, 0f);
            go.transform.localPosition = basePos;
            go.transform.localScale = Vector3.one * 0.84f;

            SpriteRenderer bgSr = null;
            if (thinkingBubbleSprite != null)
            {
                bgSr = go.AddComponent<SpriteRenderer>();
                bgSr.sprite = thinkingBubbleSprite;
                bgSr.color = new Color(1f, 1f, 1f, 0.95f);
                bgSr.sortingOrder = 5400;
            }

            var txtGo = new GameObject("ThoughtText");
            txtGo.transform.SetParent(go.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0.50f, 0f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            if (bubbleFont != null) tmp.font = bubbleFont;
            tmp.fontSize = 1.48f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.24f, 0.16f, 0.10f, 1f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 1.05f;
            tmp.fontSizeMax = 1.48f;
            tmp.rectTransform.sizeDelta = new Vector2(2.60f, 0.56f);
            tmp.sortingOrder = 5402;

            go.SetActive(false);
            return new ThinkingBubbleRig
            {
                root = go,
                bgSr = bgSr,
                textMesh = tmp,
                baseLocalPos = basePos,
                timer = initialWait,
                showing = false
            };
        }

        static void FitThinkingBubbleToText(ThinkingBubbleRig rig)
        {
            if (rig == null || rig.textMesh == null || rig.root == null) return;
            var tmp = rig.textMesh;
            tmp.enableAutoSizing = false;
            tmp.fontSize = 1.48f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.ForceMeshUpdate();
            float singleLineW = tmp.preferredWidth;

            const float minW = 2.0f;
            const float maxSingleW = 3.15f;
            const float padX = 0.52f;
            const float padY = 0.24f;

            float targetW;
            float targetH;
            if (singleLineW <= maxSingleW)
            {
                targetW = Mathf.Max(minW, singleLineW + padX);
                targetH = 0.48f + padY;
            }
            else
            {
                tmp.textWrappingMode = TextWrappingModes.Normal;
                targetW = maxSingleW + padX;
                tmp.rectTransform.sizeDelta = new Vector2(maxSingleW, 1.4f);
                tmp.ForceMeshUpdate();
                targetH = Mathf.Max(0.72f, tmp.preferredHeight + padY);
            }

            tmp.rectTransform.sizeDelta = new Vector2(targetW - 0.30f, targetH);

            if (rig.bgSr != null && rig.bgSr.sprite != null)
            {
                Vector2 spriteSize = rig.bgSr.sprite.bounds.size;
                float sx = spriteSize.x > 0.01f ? Mathf.Max(0.84f, (targetW / spriteSize.x) * 0.92f) : 0.84f;
                float sy = spriteSize.y > 0.01f ? Mathf.Max(0.84f, (targetH / 0.56f) * 0.84f) : 0.84f;
                rig.root.transform.localScale = new Vector3(sx, Mathf.Min(sy, 1.28f), 1f);
            }
        }

        void TickThinkingBubble(ThinkingBubbleRig rig, bool canShow, int npcBaseOrder, float dt, bool isRiding = false)
        {
            if (rig == null || rig.root == null) return;

            if (!canShow)
            {
                if (rig.root.activeSelf) rig.root.SetActive(false);
                rig.showing = false;
                return;
            }

            rig.timer -= dt;
            if (rig.timer <= 0f)
            {
                rig.showing = !rig.showing;
                if (rig.showing)
                {
                    string[] pool = isRiding ? RiderThoughts : StudentThoughts;
                    int idx = UnityEngine.Random.Range(0, pool.Length);
                    if (idx == rig.lastPhraseIdx) idx = (idx + 1) % pool.Length;
                    rig.lastPhraseIdx = idx;
                    if (rig.textMesh != null)
                    {
                        rig.textMesh.text = pool[idx];
                        FitThinkingBubbleToText(rig);
                    }
                    rig.timer = UnityEngine.Random.Range(3.2f, 4.8f);
                }
                else
                {
                    rig.timer = UnityEngine.Random.Range(3.2f, 6.2f);
                }
                rig.root.SetActive(rig.showing);
            }

            if (rig.showing)
            {
                float bob = Mathf.Sin(Time.time * 3.2f + rig.lastPhraseIdx) * 0.035f;
                float extraY = isRiding ? 0.16f : 0f;
                rig.root.transform.localPosition = rig.baseLocalPos + new Vector3(0f, bob + extraY, 0f);
                rig.root.transform.rotation = Quaternion.identity;
                int order = Mathf.Max(npcBaseOrder + 40, 5200);
                if (rig.bgSr != null) rig.bgSr.sortingOrder = order;
                if (rig.textMesh != null) rig.textMesh.sortingOrder = order + 2;
            }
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
                    c.timer = Mathf.Max(0.2f, c.startDelay);
                    c.enginePhase = UnityEngine.Random.Range(0f, 6.28f);
                    c.riderMotionPhase = UnityEngine.Random.Range(0f, 6.28f);
                    c.rideAnimTimer = 0f;
                    c.stuckTimer = 0f;
                    SetGameObjectVisible(c.motorbikeGo, false);
                    if (c.studentVisual != null)
                    {
                        c.studentVisual.SetRidingMotorbike(false);
                        c.studentVisual.transform.localScale = Vector3.one;
                        c.studentVisual.transform.localRotation = Quaternion.identity;
                    }
                    SetVisualVisible(c.studentVisual, false);
                    if (c.helmetSr != null) c.helmetSr.gameObject.SetActive(false);
                    if (c.motorbikeFrontSr != null) c.motorbikeFrontSr.gameObject.SetActive(false);
                    if (c.thoughtBubble?.root != null) c.thoughtBubble.root.SetActive(false);
                }
            }

            if (pedestrians != null)
            {
                for (int i = 0; i < pedestrians.Length; i++)
                {
                    var p = pedestrians[i];
                    if (p == null) continue;
                    p.stuckTimer = 0f;
                    if (p.outboundPath != null && p.outboundPath.Length >= 2 && p.startDelay <= 0.6f)
                    {
                        // Start ~half the campus pedestrians ALREADY strolling across their zones immediately on load!
                        p.goingOutbound = (i % 2) == 0;
                        p.insideBuilding = false;
                        int midIdx = p.outboundPath.Length / 2;
                        Vector3 spawnPos = Vector3.Lerp(p.outboundPath[Mathf.Max(0, midIdx - 1)], p.outboundPath[midIdx], 0.5f);
                        p.studentVisual.transform.position = spawnPos;
                        p.lastCheckPos = spawnPos;
                        p.waypointIndex = p.goingOutbound ? midIdx : Mathf.Max(0, midIdx - 1);
                        SetVisualVisible(p.studentVisual, true);
                    }
                    else
                    {
                        p.goingOutbound = true;
                        p.insideBuilding = true;
                        p.waypointIndex = 0;
                        p.timer = Mathf.Max(0.25f, p.startDelay);
                        SetVisualVisible(p.studentVisual, false);
                    }
                    if (p.thoughtBubble?.root != null) p.thoughtBubble.root.SetActive(false);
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
                    if (c.helmetSr != null) c.helmetSr.gameObject.SetActive(false);
                    if (c.motorbikeFrontSr != null) c.motorbikeFrontSr.gameObject.SetActive(false);
                    if (c.thoughtBubble?.root != null) c.thoughtBubble.root.SetActive(false);
                }
            }

            if (pedestrians != null)
            {
                foreach (var p in pedestrians)
                {
                    if (p == null) continue;
                    SetVisualVisible(p.studentVisual, false);
                    if (p.thoughtBubble?.root != null) p.thoughtBubble.root.SetActive(false);
                }
            }
        }

        void SetSeatedRiderMode(CommuterAgent c, bool seated)
        {
            if (c.studentVisual == null) return;
            c.studentVisual.SetRidingMotorbike(seated, 0);
            if (c.helmetSr != null) c.helmetSr.gameObject.SetActive(seated);
            if (c.studentShadowGo != null) c.studentShadowGo.SetActive(!seated);

            if (seated)
            {
                c.studentVisual.transform.localScale = Vector3.one * SeatedRootScale;
            }
            else
            {
                c.studentVisual.transform.localScale = Vector3.one;
                c.studentVisual.transform.localRotation = Quaternion.identity;
            }
        }

        void TickCommuter(CommuterAgent c, float dt)
        {
            if (c == null || c.studentVisual == null || c.motorbikeGo == null) return;

            bool useModularBike = HasModularMotorbikeSprites;

            switch (c.phase)
            {
                case CommuterPhase.IdlePause:
                    c.timer -= dt;
                    if (c.timer <= 0f)
                    {
                        RandomizeCommuterAppearance(c);

                        Vector3 startPos = (c.bikeApproachPath != null && c.bikeApproachPath.Length > 0)
                            ? c.bikeApproachPath[0]
                            : c.parkSpot;
                        c.motorbikeGo.transform.position = startPos;
                        c.motorbikeGo.transform.rotation = Quaternion.identity;
                        SetGameObjectVisible(c.motorbikeGo, true);
                        SetVisualVisible(c.studentVisual, true);
                        SetSeatedRiderMode(c, true);
                        c.studentVisual.transform.position = startPos + new Vector3(0f, SideSeatOffsetY, 0f);
                        c.waypointIndex = 1;
                        c.phase = CommuterPhase.RideIn;
                    }
                    break;

                case CommuterPhase.RideIn:
                    Vector3 rideTarget = c.bikeApproachPath != null && c.waypointIndex < c.bikeApproachPath.Length
                        ? c.bikeApproachPath[c.waypointIndex]
                        : c.parkSpot;

                    if (MoveMotorbikeStep(c, rideTarget, c.rideSpeed, dt, useModularBike))
                    {
                        if (c.bikeApproachPath != null && c.waypointIndex < c.bikeApproachPath.Length)
                        {
                            c.waypointIndex++;
                        }
                        else
                        {
                            c.motorbikeGo.transform.position = c.parkSpot;
                            c.motorbikeGo.transform.rotation = Quaternion.identity;
                            if (c.motorbikeSr != null)
                            {
                                c.motorbikeSr.enabled = true;
                                if (motoParkedSide != null) c.motorbikeSr.sprite = motoParkedSide;
                                c.motorbikeSr.flipX = false;
                                c.motorbikeSr.color = c.bikeColor;
                                c.motorbikeSr.sortingOrder = Mathf.RoundToInt(-c.parkSpot.y * 100f) - 2;
                            }
                            if (c.motorbikeFrontSr != null)
                                c.motorbikeFrontSr.gameObject.SetActive(false);

                            SetSeatedRiderMode(c, false);
                            c.studentVisual.transform.position = c.parkSpot + new Vector3(0.55f, -0.05f, 0f);
                            c.lastCheckPos = c.studentVisual.transform.position;
                            c.stuckTimer = 0f;
                            SetVisualVisible(c.studentVisual, true);
                            c.waypointIndex = 0;
                            c.phase = CommuterPhase.WalkToBuilding;
                        }
                    }
                    else
                    {
                        TickThinkingBubble(c.thoughtBubble, true, Mathf.RoundToInt(-c.motorbikeGo.transform.position.y * 100f), dt, isRiding: true);
                    }
                    break;

                case CommuterPhase.WalkToBuilding:
                    if (c.walkToBuildingPath == null || c.walkToBuildingPath.Length == 0)
                    {
                        EnterBuildingPhase(c);
                        break;
                    }

                    Vector3 target = c.walkToBuildingPath[Mathf.Clamp(c.waypointIndex, 0, c.walkToBuildingPath.Length - 1)];
                    if (MoveWalkerStep(c.studentVisual, target, c.walkSpeed, dt, out bool blocked))
                    {
                        c.stuckTimer = 0f;
                        c.waypointIndex++;
                        if (c.waypointIndex >= c.walkToBuildingPath.Length)
                            EnterBuildingPhase(c);
                    }
                    else
                    {
                        UpdateStuckCheck(c.studentVisual.transform.position, ref c.lastCheckPos, ref c.stuckTimer, blocked, dt);
                        if (c.stuckTimer > 1.6f)
                        {
                            // Turn around / advance cleanly if an obstacle completely blocks the current waypoint
                            c.stuckTimer = 0f;
                            c.waypointIndex++;
                            if (c.waypointIndex >= c.walkToBuildingPath.Length)
                                EnterBuildingPhase(c);
                        }
                    }
                    TickThinkingBubble(c.thoughtBubble, true, Mathf.RoundToInt(-c.studentVisual.transform.position.y * 100f), dt);
                    break;

                case CommuterPhase.InsideBuilding:
                    TickThinkingBubble(c.thoughtBubble, false, 0, dt);
                    c.timer -= dt;
                    if (c.timer <= 0f)
                    {
                        Vector3 exitDoor = (c.walkToBuildingPath != null && c.walkToBuildingPath.Length > 0)
                            ? c.walkToBuildingPath[c.walkToBuildingPath.Length - 1]
                            : c.parkSpot;
                        c.studentVisual.transform.position = exitDoor;
                        c.lastCheckPos = exitDoor;
                        c.stuckTimer = 0f;
                        SetSeatedRiderMode(c, false);
                        SetVisualVisible(c.studentVisual, true);
                        c.waypointIndex = (c.walkToBuildingPath != null ? c.walkToBuildingPath.Length - 1 : 0);
                        c.phase = CommuterPhase.WalkToBike;
                    }
                    break;

                case CommuterPhase.WalkToBike:
                    Vector3 walkBackTarget = (c.walkToBuildingPath != null && c.waypointIndex >= 0 && c.waypointIndex < c.walkToBuildingPath.Length)
                        ? c.walkToBuildingPath[c.waypointIndex]
                        : c.parkSpot + new Vector3(0.55f, -0.05f, 0f);

                    if (MoveWalkerStep(c.studentVisual, walkBackTarget, c.walkSpeed, dt, out bool backBlocked))
                    {
                        c.stuckTimer = 0f;
                        c.waypointIndex--;
                        if (c.waypointIndex < -1)
                        {
                            SetSeatedRiderMode(c, true);
                            c.waypointIndex = 0;
                            c.phase = CommuterPhase.RideOut;
                        }
                    }
                    else
                    {
                        UpdateStuckCheck(c.studentVisual.transform.position, ref c.lastCheckPos, ref c.stuckTimer, backBlocked, dt);
                        if (c.stuckTimer > 1.6f)
                        {
                            c.stuckTimer = 0f;
                            c.waypointIndex--;
                            if (c.waypointIndex < -1)
                            {
                                SetSeatedRiderMode(c, true);
                                c.waypointIndex = 0;
                                c.phase = CommuterPhase.RideOut;
                            }
                        }
                        TickThinkingBubble(c.thoughtBubble, true, Mathf.RoundToInt(-c.studentVisual.transform.position.y * 100f), dt);
                    }
                    break;

                case CommuterPhase.RideOut:
                    if (c.bikeExitPath == null || c.waypointIndex >= c.bikeExitPath.Length)
                    {
                        TickThinkingBubble(c.thoughtBubble, false, 0, dt);
                        SetSeatedRiderMode(c, false);
                        SetGameObjectVisible(c.motorbikeGo, false);
                        SetVisualVisible(c.studentVisual, false);
                        if (c.motorbikeFrontSr != null) c.motorbikeFrontSr.gameObject.SetActive(false);
                        c.timer = UnityEngine.Random.Range(2.2f, 4.8f);
                        c.phase = CommuterPhase.IdlePause;
                        break;
                    }

                    Vector3 exitTarget = c.bikeExitPath[c.waypointIndex];
                    if (MoveMotorbikeStep(c, exitTarget, c.rideSpeed, dt, useModularBike))
                        c.waypointIndex++;
                    else
                        TickThinkingBubble(c.thoughtBubble, true, Mathf.RoundToInt(-c.motorbikeGo.transform.position.y * 100f), dt, isRiding: true);
                    break;
            }
        }

        void EnterBuildingPhase(CommuterAgent c)
        {
            TickThinkingBubble(c.thoughtBubble, false, 0, 0f);
            SetVisualVisible(c.studentVisual, false);
            c.timer = Mathf.Max(4.0f, c.stayDuration + UnityEngine.Random.Range(-1.5f, 2.5f));
            c.phase = CommuterPhase.InsideBuilding;
        }

        void TickPedestrian(PedestrianAgent p, float dt)
        {
            if (p == null || p.studentVisual == null || p.outboundPath == null || p.outboundPath.Length < 2)
                return;

            if (p.insideBuilding)
            {
                TickThinkingBubble(p.thoughtBubble, false, 0, dt);
                p.timer -= dt;
                if (p.timer <= 0f)
                {
                    p.insideBuilding = false;
                    int spawnIdx = p.goingOutbound ? 0 : p.outboundPath.Length - 1;
                    p.studentVisual.transform.position = p.outboundPath[spawnIdx];
                    p.lastCheckPos = p.outboundPath[spawnIdx];
                    p.stuckTimer = 0f;
                    p.waypointIndex = p.goingOutbound ? 1 : p.outboundPath.Length - 2;
                    SetVisualVisible(p.studentVisual, true);
                }
                return;
            }

            Vector3 target = p.outboundPath[Mathf.Clamp(p.waypointIndex, 0, p.outboundPath.Length - 1)];
            bool arrived = MoveWalkerStep(p.studentVisual, target, p.walkSpeed, dt, out bool blocked);
            TickThinkingBubble(p.thoughtBubble, true, Mathf.RoundToInt(-p.studentVisual.transform.position.y * 100f), dt);

            if (!arrived)
            {
                UpdateStuckCheck(p.studentVisual.transform.position, ref p.lastCheckPos, ref p.stuckTimer, blocked, dt);
                if (p.stuckTimer > 1.35f)
                {
                    // Obstacle dead-end: turn smoothly around and walk back toward previous clear waypoint!
                    p.stuckTimer = 0f;
                    p.goingOutbound = !p.goingOutbound;
                    p.waypointIndex = p.goingOutbound
                        ? Mathf.Min(p.outboundPath.Length - 1, p.waypointIndex + 1)
                        : Mathf.Max(0, p.waypointIndex - 1);
                }
                return;
            }

            p.stuckTimer = 0f;
            if (p.goingOutbound)
            {
                if (p.waypointIndex < p.outboundPath.Length - 1)
                {
                    p.waypointIndex++;
                }
                else
                {
                    TickThinkingBubble(p.thoughtBubble, false, 0, 0f);
                    SetVisualVisible(p.studentVisual, false);
                    p.insideBuilding = true;
                    p.goingOutbound = false;
                    p.timer = Mathf.Max(2.5f, p.stayDuration + UnityEngine.Random.Range(-1.2f, 2.2f));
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
                    TickThinkingBubble(p.thoughtBubble, false, 0, 0f);
                    SetVisualVisible(p.studentVisual, false);
                    p.insideBuilding = true;
                    p.goingOutbound = true;
                    p.timer = Mathf.Max(2.5f, p.stayDuration + UnityEngine.Random.Range(-1.2f, 2.2f));
                }
            }
        }

        static void UpdateStuckCheck(Vector3 currentPos, ref Vector3 lastCheckPos, ref float stuckTimer, bool blocked, float dt)
        {
            if (Vector2.Distance(currentPos, lastCheckPos) < 0.08f * dt * 10f || blocked)
                stuckTimer += dt;
            else
                stuckTimer = Mathf.Max(0f, stuckTimer - dt * 2f);
            lastCheckPos = currentPos;
        }

        bool MoveMotorbikeStep(CommuterAgent c, Vector3 target, float speed, float dt, bool useModularBike)
        {
            Vector3 pos = c.motorbikeGo.transform.position;
            Vector2 delta = target - pos;
            float dist = delta.magnitude;
            if (dist <= 0.10f)
            {
                c.motorbikeGo.transform.position = target;
                return true;
            }

            Vector2 dir = delta / dist;
            Vector3 next = Vector3.MoveTowards(pos, target, speed * dt);
            c.enginePhase += dt * 28f;
            c.riderMotionPhase += dt * 10.5f;
            c.rideAnimTimer += dt * 6.5f;
            int rideFrame = Mathf.FloorToInt(c.rideAnimTimer) & 1;

            int baseOrder = Mathf.RoundToInt(-next.y * 100f);

            if (useModularBike)
            {
                float engineHum = Mathf.Sin(c.enginePhase) * 0.012f;
                float riderBob = Mathf.Sin(c.riderMotionPhase) * 0.022f;
                float riderSwayDeg = Mathf.Sin(c.riderMotionPhase * 0.7f) * 1.4f;

                c.motorbikeGo.transform.position = new Vector3(next.x, next.y + engineHum, next.z);
                c.motorbikeGo.transform.rotation = Quaternion.identity;

                // Genuine 2-frame SEATED riding animation at exact bike scale (1.05x)
                c.studentVisual.transform.localScale = Vector3.one * SeatedRootScale;
                c.studentVisual.SetRidingMotorbike(true, rideFrame);

                if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
                {
                    bool facingLeft = dir.x < 0f;
                    float seatOffsetX = facingLeft ? SideSeatOffsetX : -SideSeatOffsetX;

                    c.studentVisual.transform.position = new Vector3(next.x + seatOffsetX, next.y + SideSeatOffsetY + riderBob, 0f);
                    c.studentVisual.transform.localRotation = Quaternion.Euler(0f, 0f, riderSwayDeg);
                    c.studentVisual.SetPose(2, facingLeft, 0);
                    c.studentVisual.SetBaseSortingOrder(baseOrder + 2);

                    if (c.motorbikeSr != null)
                    {
                        c.motorbikeSr.enabled = true;
                        c.motorbikeSr.sprite = motoSideBack;
                        c.motorbikeSr.flipX = facingLeft;
                        c.motorbikeSr.color = c.bikeColor;
                        c.motorbikeSr.sortingOrder = baseOrder;
                    }
                    if (c.motorbikeFrontSr != null)
                    {
                        c.motorbikeFrontSr.gameObject.SetActive(true);
                        c.motorbikeFrontSr.sprite = motoSideFront;
                        c.motorbikeFrontSr.flipX = facingLeft;
                        c.motorbikeFrontSr.color = c.bikeColor;
                        c.motorbikeFrontSr.sortingOrder = baseOrder + 8;
                    }
                    if (c.helmetSr != null)
                    {
                        c.helmetSr.gameObject.SetActive(true);
                        c.helmetSr.sprite = helmetSide;
                        c.helmetSr.flipX = facingLeft;
                        c.helmetSr.color = c.helmetColor;
                        c.helmetSr.transform.localScale = Vector3.one;
                        c.helmetSr.transform.localPosition = new Vector3(0f, 1.00f, 0f);
                        c.helmetSr.sortingOrder = baseOrder + 6;
                    }
                }
                else if (dir.y > 0f)
                {
                    c.studentVisual.transform.position = new Vector3(next.x, next.y + VertSeatOffsetY + riderBob, 0f);
                    c.studentVisual.transform.localRotation = Quaternion.Euler(0f, 0f, riderSwayDeg * 0.6f);
                    c.studentVisual.SetPose(1, false, 0);
                    c.studentVisual.SetBaseSortingOrder(baseOrder + 1);

                    if (c.motorbikeSr != null)
                    {
                        c.motorbikeSr.enabled = true;
                        c.motorbikeSr.sprite = motoUp;
                        c.motorbikeSr.flipX = false;
                        c.motorbikeSr.color = c.bikeColor;
                        c.motorbikeSr.sortingOrder = baseOrder + 7;
                    }
                    if (c.motorbikeFrontSr != null)
                        c.motorbikeFrontSr.gameObject.SetActive(false);

                    if (c.helmetSr != null)
                    {
                        c.helmetSr.gameObject.SetActive(true);
                        c.helmetSr.sprite = helmetUp;
                        c.helmetSr.flipX = false;
                        c.helmetSr.color = c.helmetColor;
                        c.helmetSr.transform.localScale = Vector3.one;
                        c.helmetSr.transform.localPosition = new Vector3(0f, 1.02f, 0f);
                        c.helmetSr.sortingOrder = baseOrder + 5;
                    }
                }
                else
                {
                    c.studentVisual.transform.position = new Vector3(next.x, next.y + VertSeatOffsetY + riderBob, 0f);
                    c.studentVisual.transform.localRotation = Quaternion.Euler(0f, 0f, riderSwayDeg * 0.6f);
                    c.studentVisual.SetPose(0, false, 0);
                    c.studentVisual.SetBaseSortingOrder(baseOrder + 1);

                    if (c.motorbikeSr != null)
                        c.motorbikeSr.enabled = false;

                    if (c.motorbikeFrontSr != null)
                    {
                        c.motorbikeFrontSr.gameObject.SetActive(true);
                        c.motorbikeFrontSr.sprite = motoDownFront;
                        c.motorbikeFrontSr.flipX = false;
                        c.motorbikeFrontSr.color = c.bikeColor;
                        c.motorbikeFrontSr.sortingOrder = baseOrder + 7;
                    }
                    if (c.helmetSr != null)
                    {
                        c.helmetSr.gameObject.SetActive(true);
                        c.helmetSr.sprite = helmetDown;
                        c.helmetSr.flipX = false;
                        c.helmetSr.color = c.helmetColor;
                        c.helmetSr.transform.localScale = Vector3.one;
                        c.helmetSr.transform.localPosition = new Vector3(0f, 1.02f, 0f);
                        c.helmetSr.sortingOrder = baseOrder + 5;
                    }
                }
            }
            else
            {
                c.motorbikeGo.transform.position = next;
                c.motorbikeGo.transform.rotation = Quaternion.identity;
                if (c.motorbikeSr != null)
                {
                    c.motorbikeSr.enabled = true;
                    c.motorbikeSr.sortingOrder = baseOrder;
                }
                c.studentVisual.transform.position = next + new Vector3(0f, 0.12f, 0f);
                ApplyDirectionalPose(c.studentVisual, dir, false, 0f);
                c.studentVisual.SetBaseSortingOrder(baseOrder + 4);
            }

            return false;
        }

        internal static bool MoveWalkerStep(LayeredCharacterVisual visual, Vector3 target, float speed, float dt)
        {
            return MoveWalkerStep(visual, target, speed, dt, out _);
        }

        internal static bool MoveWalkerStep(LayeredCharacterVisual visual, Vector3 target, float speed, float dt, out bool obstacleHit)
        {
            obstacleHit = false;
            Vector3 pos = visual.transform.position;
            Vector2 delta = target - pos;
            float dist = delta.magnitude;
            if (dist <= 0.12f)
            {
                visual.transform.position = target;
                visual.TickAnimation(false, dt);
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-target.y * 100f));
                return true;
            }

            Vector2 desiredDir = delta / dist;
            float stepLen = Mathf.Min(speed * dt, dist);
            Vector2 footPos = (Vector2)pos + FootOffset;

            // Real-time Physics2D obstacle detection & steering avoidance (never walks through solid buildings/trees/fences!)
            Vector2 moveDir = desiredDir;
            float probeDist = Mathf.Min(ObstacleLookahead, dist);
            if (IsPathBlockedBySolid(footPos, desiredDir, probeDist, visual.transform))
            {
                obstacleHit = true;
                bool foundClear = false;
                for (int i = 0; i < SteerProbeAnglesDeg.Length; i++)
                {
                    Vector2 candidate = Rotate2D(desiredDir, SteerProbeAnglesDeg[i]);
                    if (!IsPathBlockedBySolid(footPos, candidate, ObstacleLookahead, visual.transform))
                    {
                        moveDir = candidate;
                        foundClear = true;
                        break;
                    }
                }
                if (!foundClear)
                {
                    // Completely boxed in: stop cleanly and let caller trigger turn-around!
                    visual.TickAnimation(false, dt);
                    return false;
                }
            }

            Vector2 nextFoot = footPos + moveDir * stepLen;
            // Final safety check: prevent stepping inside any solid collider edge
            if (!IsPointInsideSolid(nextFoot, FootRadius * 0.92f, visual.transform))
            {
                Vector3 nextPos = new Vector3(pos.x + moveDir.x * stepLen, pos.y + moveDir.y * stepLen, pos.z);
                visual.transform.position = nextPos;
                ApplyDirectionalPose(visual, moveDir, true, dt);
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-nextPos.y * 100f));
            }
            else
            {
                obstacleHit = true;
                // Gentle depenetration nudge if grazing an obstacle
                Vector2 push = ComputeSolidDepenetration(footPos, FootRadius, visual.transform);
                if (push.sqrMagnitude > 0.0001f)
                    visual.transform.position = pos + (Vector3)(push * Mathf.Min(1f, dt * 8f));
                visual.TickAnimation(false, dt);
            }

            return false;
        }

        static bool IsPathBlockedBySolid(Vector2 footPos, Vector2 dir, float distance, Transform selfRoot)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.CircleCast(footPos, FootRadius, dir, filter, CastHitBuffer, distance);
            for (int i = 0; i < count; i++)
            {
                var col = CastHitBuffer[i].collider;
                if (IsSolidWorldObstacle(col, selfRoot))
                    return true;
            }
            return false;
        }

        static bool IsPointInsideSolid(Vector2 footPos, float radius, Transform selfRoot)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(footPos, radius, filter, OverlapBuffer);
            for (int i = 0; i < count; i++)
            {
                if (IsSolidWorldObstacle(OverlapBuffer[i], selfRoot))
                    return true;
            }
            return false;
        }

        static Vector2 ComputeSolidDepenetration(Vector2 footPos, float radius, Transform selfRoot)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(footPos, radius, filter, OverlapBuffer);
            Vector2 totalPush = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                var col = OverlapBuffer[i];
                if (!IsSolidWorldObstacle(col, selfRoot)) continue;
                Vector2 closest = col.ClosestPoint(footPos);
                Vector2 diff = footPos - closest;
                if (diff.sqrMagnitude < 0.0001f) diff = Vector2.down;
                totalPush += diff.normalized * 0.25f;
            }
            return totalPush;
        }

        static bool IsSolidWorldObstacle(Collider2D col, Transform selfRoot)
        {
            if (col == null || col.isTrigger) return false;
            if (selfRoot != null && (col.transform == selfRoot || col.transform.IsChildOf(selfRoot)))
                return false;
            // Ignore player so NPCs don't freeze awkwardly forever when player stands on path
            if (col.GetComponentInParent<PlayerExplorer>() != null)
                return false;
            return true;
        }

        static Vector2 Rotate2D(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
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
