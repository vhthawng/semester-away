using HocKyDauTien.Game.Character;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Brings ambient students inside the Gymnasium Interior to life:
    /// - AerobicWarmup: rhythmic side-steps & synchronized hops near Cô Mai.
    /// - SidelinePatrol: strolling/jogging along the Futsal or Basketball sidelines with brief watch pauses.
    /// </summary>
    public sealed class GymAmbientStudentActivity : MonoBehaviour
    {
        public enum ActivityMode { AerobicWarmup = 0, SidelinePatrol = 1 }

        [SerializeField] ActivityMode mode = ActivityMode.AerobicWarmup;
        [SerializeField] Vector3 homePos;
        [SerializeField] Vector3 patrolOffset = new Vector3(0f, 3.2f, 0f);
        [SerializeField] float moveSpeed = 1.65f;
        [SerializeField] float phaseOffset;

        LayeredCharacterVisual visual;
        Vector3 targetPos;
        bool headingOut = true;
        float pauseTimer;

        public void Configure(ActivityMode activityMode, Vector3 startPos, Vector3 patrolDelta, float speed, float phase)
        {
            mode = activityMode;
            homePos = startPos;
            patrolOffset = patrolDelta;
            moveSpeed = speed;
            phaseOffset = phase;
        }

        void Awake()
        {
            visual = GetComponent<LayeredCharacterVisual>();
            if (homePos.sqrMagnitude < 0.001f) homePos = transform.position;
            targetPos = homePos + patrolOffset;
        }

        void Update()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (mode == ActivityMode.AerobicWarmup)
            {
                UpdateAerobicWarmup(dt);
            }
            else
            {
                UpdateSidelinePatrol(dt);
            }
        }

        void UpdateAerobicWarmup(float dt)
        {
            // Synchronized 116 BPM step-touch warmup: side-step left -> hop -> side-step right -> hop
            float t = Time.time * 2.1f + phaseOffset;
            float swayX = Mathf.Sin(t) * 0.42f;
            float hopY = Mathf.Abs(Mathf.Sin(t * 2f)) * 0.14f;

            Vector3 desired = new Vector3(homePos.x + swayX, homePos.y + hopY, homePos.z);
            Vector2 vel = new Vector2(Mathf.Cos(t), 0f);
            transform.position = desired;

            // Face forward/up slightly alternating with lively walking frame steps
            visual.SetPose(Mathf.Abs(vel.x) > 0.35f ? 2 : 0, vel.x < 0f, visual.CurrentFrame);
            visual.TickAnimation(true, dt);
            visual.SetBaseSortingOrder(Mathf.RoundToInt(-transform.position.y * 100f));
        }

        void UpdateSidelinePatrol(float dt)
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                visual.TickAnimation(false, dt);
                return;
            }

            Vector3 toTarget = targetPos - transform.position;
            float dist = toTarget.magnitude;
            if (dist < 0.12f)
            {
                headingOut = !headingOut;
                targetPos = headingOut ? (homePos + patrolOffset) : homePos;
                pauseTimer = 1.4f + (phaseOffset % 1.2f);
                visual.TickAnimation(false, dt);
                return;
            }

            Vector3 dir = toTarget / dist;
            transform.position += dir * (moveSpeed * dt);
            int face = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? 2 : (dir.y > 0f ? 1 : 0);
            visual.SetPose(face, dir.x < 0f, visual.CurrentFrame);
            visual.TickAnimation(true, dt);
            visual.SetBaseSortingOrder(Mathf.RoundToInt(-transform.position.y * 100f));
        }
    }
}
