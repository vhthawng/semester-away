using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CampusPlayer : MonoBehaviour
    {
        public float speed = 4.8f;
        public Vector2 spawn = new Vector2(0, -9);
        public Transform visual;
        public SpriteRenderer characterRenderer;
        public Animator animator;
        public bool Paused { get; private set; }
        public Vector2 Movement { get; private set; }
        public int Facing { get; private set; } // 0 = Down, 1 = Up, 2 = Side
        Rigidbody2D body;
        Vector3 visualHome;
        float gait;
        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        static readonly int FacingHash = Animator.StringToHash("Facing");
#if UNITY_EDITOR
        Vector2? testInput;
        public void SetTestInput(Vector2? input) => testInput = input;
#endif

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual != null) visualHome = visual.localPosition;
            if (animator == null && visual != null) animator = visual.GetComponent<Animator>();
            ApplyAnimation(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!Paused);
            if (Input.GetKeyDown(KeyCode.R)) ResetToEntrance();
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#if UNITY_EDITOR
            if (testInput.HasValue) input = testInput.Value;
#endif
            Movement = Paused ? Vector2.zero : Vector2.ClampMagnitude(input, 1);
            bool moving = Movement.sqrMagnitude > 0.01f;
            if (moving)
            {
                if (Mathf.Abs(Movement.x) >= Mathf.Abs(Movement.y))
                {
                    Facing = 2;
                    if (characterRenderer != null) characterRenderer.flipX = Movement.x < 0;
                }
                else
                {
                    Facing = Movement.y > 0 ? 1 : 0;
                    if (characterRenderer != null) characterRenderer.flipX = false;
                }
            }
            ApplyAnimation(moving);

            if (visual == null) return;
            if (moving)
            {
                gait += Time.deltaTime * 12f;
                visual.localPosition = visualHome + Vector3.up * (Mathf.Abs(Mathf.Sin(gait)) * 0.025f);
            }
            else
            {
                visual.localPosition = Vector3.Lerp(visual.localPosition, visualHome, Time.deltaTime * 18f);
            }
        }

        void FixedUpdate() => body.linearVelocity = Movement * speed;

        void ApplyAnimation(bool moving)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetBool(IsMovingHash, moving);
            animator.SetInteger(FacingHash, Facing);
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Movement = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
            ApplyAnimation(false);
        }

        public void Teleport(Vector2 position)
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            transform.position = new Vector3(position.x, position.y, 0);
            Movement = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        public void ResetToEntrance()
        {
            Facing = 0;
            if (characterRenderer != null) characterRenderer.flipX = false;
            SetPaused(false);
            Teleport(spawn);
        }

        void OnDisable() { if (body != null) body.linearVelocity = Vector2.zero; }
    }
}
