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
        public bool Paused { get; private set; }
        public Vector2 Movement { get; private set; }
        Rigidbody2D body;
        Vector3 visualHome;
        float gait;
#if UNITY_EDITOR
        Vector2? testInput;
        public void SetTestInput(Vector2? input) => testInput = input;
#endif

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (visual != null) visualHome = visual.localPosition;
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
            if (visual == null) return;
            if (Movement.sqrMagnitude > 0.01f)
            {
                gait += Time.deltaTime * 13;
                visual.localPosition = visualHome + Vector3.up * (Mathf.Abs(Mathf.Sin(gait)) * 0.055f);
                if (Mathf.Abs(Movement.x) > 0.1f && characterRenderer != null)
                    characterRenderer.flipX = Movement.x < 0;
            }
            else visual.localPosition = Vector3.Lerp(visual.localPosition, visualHome, Time.deltaTime * 18);
        }

        void FixedUpdate() => body.linearVelocity = Movement * speed;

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
            Teleport(spawn);
        }

        void OnDisable() { if (body != null) body.linearVelocity = Vector2.zero; }
    }
}
