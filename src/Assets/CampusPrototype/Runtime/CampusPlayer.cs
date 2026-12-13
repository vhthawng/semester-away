using UnityEngine;

namespace HocKyDauTien.Prototype
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CampusPlayer : MonoBehaviour
    {
        public enum Facing
        {
            Down = 0,
            Up = 1,
            Left = 2,
            Right = 3
        }

        public float speed = 5.2f;
        public float sprintMultiplier = 1.45f;
        public float walkFrameRate = 9f;
        public Vector2 spawn = new Vector2(10.6f, -15.5f);
        public Transform visual;
        public SpriteRenderer characterRenderer;
        public Sprite[] downFrames;
        public Sprite[] upFrames;
        public Sprite[] sideFrames;

        public bool Paused { get; private set; }
        public Vector2 Movement { get; private set; }
        public Facing CurrentFacing { get; private set; } = Facing.Down;
        public bool IsMoving => Movement.sqrMagnitude > 0.01f;

        Rigidbody2D body;
        Vector3 visualHome;
        float animTime;
        float gait;
        bool sprinting;

#if UNITY_EDITOR
        Vector2? testInput;
        public void SetTestInput(Vector2? input) => testInput = input;
#endif

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual != null) visualHome = visual.localPosition;
            ApplySpriteFrame(0);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!Paused);
            if (Input.GetKeyDown(KeyCode.R)) ResetToEntrance();

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#if UNITY_EDITOR
            if (testInput.HasValue) input = testInput.Value;
#endif
            sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Movement = Paused ? Vector2.zero : Vector2.ClampMagnitude(input, 1f);

            if (IsMoving)
            {
                if (Mathf.Abs(Movement.y) >= Mathf.Abs(Movement.x))
                    CurrentFacing = Movement.y > 0f ? Facing.Up : Facing.Down;
                else
                    CurrentFacing = Movement.x < 0f ? Facing.Left : Facing.Right;

                float cadence = sprinting ? sprintMultiplier : 1f;
                animTime += Time.deltaTime * walkFrameRate * cadence;
                gait += Time.deltaTime * 13f * cadence;

                if (visual != null)
                    visual.localPosition = visualHome + visual.up * (Mathf.Abs(Mathf.Sin(gait)) * 0.025f);

                ApplySpriteFrame(1 + (Mathf.FloorToInt(animTime) % 3));
            }
            else
            {
                animTime = 0f;
                if (visual != null)
                    visual.localPosition = Vector3.Lerp(visual.localPosition, visualHome, Time.deltaTime * 18f);

                ApplySpriteFrame(0);
            }
        }

        void FixedUpdate()
        {
            float activeSpeed = speed * (sprinting ? sprintMultiplier : 1f);
            body.linearVelocity = Movement * activeSpeed;
        }

        void ApplySpriteFrame(int index)
        {
            if (characterRenderer == null) return;

            Sprite[] frames = downFrames;
            bool flip = false;
            switch (CurrentFacing)
            {
                case Facing.Up:
                    frames = upFrames;
                    break;
                case Facing.Left:
                    frames = sideFrames;
                    flip = true;
                    break;
                case Facing.Right:
                    frames = sideFrames;
                    flip = false;
                    break;
            }

            characterRenderer.flipX = flip;
            if (frames != null && frames.Length > 0)
            {
                int safeIndex = index == 0 ? 0 : (1 + ((index - 1) % Mathf.Max(1, frames.Length - 1)));
                if (safeIndex < frames.Length && frames[safeIndex] != null)
                    characterRenderer.sprite = frames[safeIndex];
                else if (frames[0] != null)
                    characterRenderer.sprite = frames[0];
            }
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Movement = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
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
            SetPaused(false);
            CurrentFacing = Facing.Down;
            ApplySpriteFrame(0);
            Teleport(spawn);
        }

        void OnDisable() { if (body != null) body.linearVelocity = Vector2.zero; }
    }
}
