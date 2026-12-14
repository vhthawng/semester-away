using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using UnityEngine;

namespace HocKyDauTien.Game.Character
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerExplorer : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 4.8f;
        [SerializeField] LayeredCharacterVisual visual;
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] bool inputLocked;

        Rigidbody2D body;
        Vector2 movement;
        int facing;
        bool flipX;

        public LayeredCharacterVisual Visual => visual;
        public Vector2 Movement => movement;
        public bool InputLocked { get => inputLocked; set => inputLocked = value; }
        public Vector2 FacingVector => facing == 2 ? (flipX ? Vector2.left : Vector2.right) : (facing == 1 ? Vector2.up : Vector2.down);

        public void Configure(LayeredCharacterVisual layeredVisual, CharacterAppearanceCatalog appearanceCatalog)
        {
            visual = layeredVisual;
            catalog = appearanceCatalog;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual == null) visual = GetComponent<LayeredCharacterVisual>();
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
            if (visual != null && catalog != null)
            {
                visual.ApplyProfile(profile, catalog);
                visual.SetPose(facing, flipX, 0);
            }
        }

        void Update()
        {
            if (inputLocked || !InputContextManager.CanMove)
            {
                movement = Vector2.zero;
                if (body != null) body.linearVelocity = Vector2.zero;
                if (visual != null) visual.TickAnimation(false, Time.deltaTime);
                return;
            }

            Vector2 raw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            movement = Vector2.ClampMagnitude(raw, 1f);
            bool moving = movement.sqrMagnitude > 0.01f;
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
            if (visual != null) visual.TickAnimation(moving, Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (body != null) body.linearVelocity = movement * moveSpeed;
        }

        void LateUpdate() => UpdateSortingOrder();

        void UpdateSortingOrder()
        {
            if (visual != null)
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-transform.position.y * 100f));
        }

        void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }
}
