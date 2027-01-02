using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;

namespace HocKyDauTien.Game.Character
{
    public enum PlayerStateId
    {
        Idle = 0,
        Walk = 1,
        Sprint = 2,
        Exhausted = 3,
        Overthinking = 4,
        Interacting = 5,
        MinigameState = 6
    }

    /// <summary>
    /// 8-direction top-down player controller upgraded to a clean Finite State Machine (FSM).
    /// Supports Shift Sprint (consuming Stamina), Exhausted (-60% speed), Overthinking (-50% speed),
    /// Interacting & MinigameState locking while remaining 100% backwards-compatible with legacy scenes.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerExplorer : MonoBehaviour
    {
        [Header("Movement & Sprint")]
        [SerializeField] float moveSpeed = 4.8f;
        [SerializeField] float sprintSpeedMultiplier = 1.55f;
        [SerializeField] float sprintStaminaPerSecond = 14f;
        [SerializeField] float idleRegenDelaySeconds = 1.25f;
        [SerializeField] float idleStaminaRegenPerSecond = 6.0f;
        [SerializeField] float exhaustedSpeedMultiplier = 0.40f;
        [SerializeField] float overthinkingSpeedMultiplier = 0.50f;
        [SerializeField] float movementSmoothing = 18f;

        [Header("Visuals & State")]
        [SerializeField] LayeredCharacterVisual visual;
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] bool inputLocked;
        [SerializeField] bool survivalModeEnabled;

        Rigidbody2D body;
        Vector2 movement;
        Vector2 smoothedVelocity;
        int facing;
        bool flipX;
        PlayerStateId currentState = PlayerStateId.Idle;
        float sprintDustTimer;
        float idleRegenTimer;

        public event Action<PlayerStateId, PlayerStateId> OnStateChanged;

        public LayeredCharacterVisual Visual => visual;
        public CharacterAppearanceCatalog Catalog => catalog;
        public Vector2 Movement => movement;
        public bool InputLocked { get => inputLocked; set => inputLocked = value; }
        public bool SurvivalModeEnabled { get => survivalModeEnabled; set => survivalModeEnabled = value; }
        public PlayerStateId CurrentState => currentState;
        public float BaseMoveSpeed => moveSpeed;
        public Vector2 FacingVector => facing == 2 ? (flipX ? Vector2.left : Vector2.right) : (facing == 1 ? Vector2.up : Vector2.down);

        public float EffectiveMoveSpeed
        {
            get
            {
                if (currentState == PlayerStateId.Interacting || currentState == PlayerStateId.MinigameState)
                    return 0f;
                if (currentState == PlayerStateId.Sprint)
                    return moveSpeed * sprintSpeedMultiplier;

                var stats = PlayerStatsManager.Instance;
                if (survivalModeEnabled && stats != null)
                {
                    float mult = 1f;
                    if (stats.IsExhausted) mult = Mathf.Min(mult, exhaustedSpeedMultiplier);
                    if (stats.IsOverthinking) mult = Mathf.Min(mult, overthinkingSpeedMultiplier);
                    return moveSpeed * mult;
                }
                return moveSpeed;
            }
        }

        public void Configure(LayeredCharacterVisual layeredVisual, CharacterAppearanceCatalog appearanceCatalog)
        {
            visual = layeredVisual;
            catalog = appearanceCatalog;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual == null) visual = GetComponent<LayeredCharacterVisual>();
            if (visual != null) visual.EnableProtagonistMasterMode(true);
        }

        void Start()
        {
            RefreshVisual();
            UpdateSortingOrder();
        }

        public void RefreshVisual()
        {
            var profile = GameSession.Instance.CurrentSlot != null
                ? GameSession.Instance.CurrentSlot.profile
                : new PlayerProfile { playerName = "Tân sinh viên" };
            if (visual != null)
            {
                visual.EnableProtagonistMasterMode(true);
                visual.ApplyProfile(profile, catalog);
                visual.SetPose(facing, flipX, 0);
            }
        }

        /// <summary>Allows automated tests or controllers to drive a deterministic input tick.</summary>
        public void TickMovementInput(Vector2 rawInput, bool wantsSprint, float deltaTime)
        {
            var ctx = InputContextManager.Current;
            if (inputLocked || !InputContextManager.CanMove)
            {
                movement = Vector2.zero;
                smoothedVelocity = Vector2.zero;
                if (body != null) body.linearVelocity = Vector2.zero;
                if (visual != null) visual.TickAnimation(false, deltaTime);

                if (ctx == InputContext.MinigameUI)
                    TransitionState(PlayerStateId.MinigameState);
                else
                    TransitionState(PlayerStateId.Interacting);
                return;
            }

            movement = rawInput.sqrMagnitude > 0.001f ? rawInput.normalized : Vector2.zero;
            bool moving = movement.sqrMagnitude > 0.01f;

            var stats = survivalModeEnabled ? PlayerStatsManager.Instance : null;
            bool exhausted = stats != null && stats.IsExhausted;
            bool overthinking = stats != null && stats.IsOverthinking;
            bool canSprint = survivalModeEnabled && moving && wantsSprint && !exhausted && !overthinking
                && stats != null && stats.Stamina > 0.01f;

            PlayerStateId nextState;
            if (ctx == InputContext.MinigameMove)
                nextState = PlayerStateId.MinigameState;
            else if (exhausted)
                nextState = PlayerStateId.Exhausted;
            else if (overthinking)
                nextState = PlayerStateId.Overthinking;
            else if (canSprint)
                nextState = PlayerStateId.Sprint;
            else if (moving)
                nextState = PlayerStateId.Walk;
            else
                nextState = PlayerStateId.Idle;

            TransitionState(nextState);

            if (nextState == PlayerStateId.Sprint && stats != null)
            {
                idleRegenTimer = 0f;
                stats.ModifyStamina(-sprintStaminaPerSecond * deltaTime, "Chạy nhanh");
                sprintDustTimer -= deltaTime;
                if (sprintDustTimer <= 0f)
                {
                    sprintDustTimer = 0.16f;
                    SpawnSprintDustPuff();
                }
            }
            else
            {
                sprintDustTimer = 0f;
                if (moving || ctx != InputContext.Exploration)
                {
                    idleRegenTimer = 0f;
                }
                else if (survivalModeEnabled && stats != null && stats.Stamina < stats.MaxStamina)
                {
                    idleRegenTimer += deltaTime;
                    if (idleRegenTimer >= idleRegenDelaySeconds)
                        stats.ModifyStamina(idleStaminaRegenPerSecond * deltaTime, "");
                }
            }
            if (visual != null) visual.SetSprintVisual(nextState == PlayerStateId.Sprint);

            if (moving)
            {
                if (Mathf.Abs(movement.x) >= Mathf.Abs(movement.y))
                {
                    facing = 2;
                    flipX = movement.x < 0f;
                }
                else
                {
                    facing = movement.y > 0f ? 1 : 0;
                    flipX = false;
                }
                if (visual != null) visual.SetPose(facing, flipX, visual.CurrentFrame);
            }

            float animMult = nextState == PlayerStateId.Sprint ? 1.4f
                : (nextState == PlayerStateId.Exhausted || nextState == PlayerStateId.Overthinking ? 0.65f : 1f);
            if (visual != null) visual.TickAnimation(moving, deltaTime * animMult);
        }

        void Update()
        {
            Vector2 raw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            TickMovementInput(raw, wantsSprint, Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (body == null) return;
            Vector2 targetVel = movement * EffectiveMoveSpeed;
            smoothedVelocity = Vector2.Lerp(smoothedVelocity, targetVel, Mathf.Clamp01(Time.fixedDeltaTime * movementSmoothing));
            if (targetVel.sqrMagnitude < 0.0001f) smoothedVelocity = Vector2.zero;
            body.linearVelocity = smoothedVelocity;
        }

        void LateUpdate() => UpdateSortingOrder();

        void TransitionState(PlayerStateId next)
        {
            if (currentState == next) return;
            var prev = currentState;
            currentState = next;
            OnStateChanged?.Invoke(prev, next);
        }

        void SpawnSprintDustPuff()
        {
            var puff = new GameObject("SprintDustPuff");
            puff.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), 0.08f, 0f);
            var sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = CreateTinyDustSprite();
            sr.color = new Color(0.95f, 0.92f, 0.84f, 0.72f);
            sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) - 2;
            puff.AddComponent<SprintDustFade>();
        }

        static Sprite cachedDustSprite;
        static Sprite CreateTinyDustSprite()
        {
            if (cachedDustSprite != null) return cachedDustSprite;
            var tex = new Texture2D(6, 6, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color(0, 0, 0, 0);
            var solid = Color.white;
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++)
                {
                    bool corner = (x == 0 || x == 5) && (y == 0 || y == 5);
                    tex.SetPixel(x, y, corner ? clear : solid);
                }
            tex.Apply();
            cachedDustSprite = Sprite.Create(tex, new Rect(0, 0, 6, 6), new Vector2(0.5f, 0.5f), 28f);
            return cachedDustSprite;
        }

        void UpdateSortingOrder()
        {
            if (visual != null)
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-transform.position.y * 100f));
        }

        void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        sealed class SprintDustFade : MonoBehaviour
        {
            float life = 0.32f;
            SpriteRenderer sr;
            void Awake() => sr = GetComponent<SpriteRenderer>();
            void Update()
            {
                life -= Time.deltaTime;
                transform.position += Vector3.up * (0.45f * Time.deltaTime);
                transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.6f, life / 0.32f);
                if (sr != null)
                {
                    var c = sr.color;
                    c.a = Mathf.Clamp01(life / 0.32f) * 0.72f;
                    sr.color = c;
                }
                if (life <= 0f) Destroy(gameObject);
            }
        }
    }
}
