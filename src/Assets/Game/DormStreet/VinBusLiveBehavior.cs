using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>
    /// Brings electric VinBus vehicles to life on Scene_DormStreet:
    /// - Parked bus: subtle electric chassis suspension hum + headlight/LED glow that brightens in Afternoon/Night.
    /// - Patrol/Route bus: smoothly drives horizontally along the asphalt lane, slows down & stops cleanly
    ///   at the East Bus Shelter to pick up students, flashes boarding light, then glides out & loops back!
    /// </summary>
    public sealed class VinBusLiveBehavior : MonoBehaviour
    {
        [SerializeField] bool driveAlongRoad;
        [SerializeField] float cruiseSpeed = 4.6f;
        [SerializeField] float stopX = -5.2f;
        [SerializeField] float stopDuration = 4.5f;
        [SerializeField] float minX = -32f;
        [SerializeField] float maxX = 32f;
        [SerializeField] GameObject headlightGlow;
        [SerializeField] GameObject boardingIndicator;
        [SerializeField] GameObject turnSignalGlow;
        [SerializeField] GameObject brakeLightGlow;
        [SerializeField] GameObject openDoorOverlay;
        [SerializeField] Transform rearWheel;
        [SerializeField] Transform frontWheel;
        [SerializeField] Transform chassisRoot;

        Vector3 basePos;
        float stopTimer;
        bool stoppedThisPass;
        float humPhase;
        float currentSpeed;
        float prevSpeed;

        public void Configure(bool shouldDrive, float stopAtX, GameObject headGlow, GameObject boardLight,
            GameObject turnSignal = null, GameObject brakeGlow = null, GameObject openDoor = null,
            Transform rearWh = null, Transform frontWh = null, Transform bodyRoot = null)
        {
            driveAlongRoad = shouldDrive;
            stopX = stopAtX;
            headlightGlow = headGlow;
            boardingIndicator = boardLight;
            turnSignalGlow = turnSignal;
            brakeLightGlow = brakeGlow;
            openDoorOverlay = openDoor;
            rearWheel = rearWh;
            frontWheel = frontWh;
            chassisRoot = bodyRoot;
        }

        void Start()
        {
            basePos = transform.position;
            humPhase = Random.Range(0f, 6.28f);
            currentSpeed = driveAlongRoad ? cruiseSpeed : 0f;
            prevSpeed = currentSpeed;
            RefreshLights();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            humPhase += dt * 10f;
            float idleHumY = Mathf.Sin(humPhase) * 0.007f;

            if (!driveAlongRoad)
            {
                // Parked VinBus at West Shelter: subtle electric A/C suspension hum, doors open ready for boarding!
                if (chassisRoot != null)
                    chassisRoot.localPosition = new Vector3(0f, idleHumY, 0f);
                if (boardingIndicator != null)
                    boardingIndicator.SetActive(Mathf.Sin(Time.time * 3.0f) > 0.1f);
                if (openDoorOverlay != null)
                    openDoorOverlay.SetActive(true);
                if (turnSignalGlow != null)
                    turnSignalGlow.SetActive(false);
                if (brakeLightGlow != null)
                    brakeLightGlow.SetActive(true);
                RefreshLights();
                return;
            }

            Vector3 p = transform.position;
            bool blinkSignal = false;
            bool isBraking = false;
            bool doorsOpen = false;
            prevSpeed = currentSpeed;

            if (stopTimer > 0f)
            {
                stopTimer -= dt;
                currentSpeed = 0f;
                isBraking = true;
                // Doors stay wide open for boarding, then slide shut 0.9s before pulling away!
                doorsOpen = stopTimer > 0.9f;
                if (boardingIndicator != null)
                    boardingIndicator.SetActive(doorsOpen && Mathf.Sin(Time.time * 5.2f) > 0f);
                // Flash amber turn signal while closing doors & preparing to merge back into traffic
                blinkSignal = stopTimer <= 1.5f && Mathf.Sin(Time.time * 10f) > 0f;
            }
            else
            {
                if (boardingIndicator != null) boardingIndicator.SetActive(false);

                float distToStop = stopX - p.x;
                float targetSpeed = cruiseSpeed;
                if (!stoppedThisPass && distToStop > 0f && distToStop < 6.8f)
                {
                    targetSpeed = Mathf.Lerp(0.45f, cruiseSpeed, distToStop / 6.8f);
                    blinkSignal = Mathf.Sin(Time.time * 10f) > 0f;
                    isBraking = true;
                }

                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, dt * 3.2f);
                p.x += currentSpeed * dt;

                if (!stoppedThisPass && p.x >= stopX)
                {
                    p.x = stopX;
                    currentSpeed = 0f;
                    stoppedThisPass = true;
                    stopTimer = stopDuration;
                }

                if (p.x > maxX)
                {
                    p.x = minX;
                    stoppedThisPass = false;
                }
            }

            transform.position = p;

            // Real wheel spin proportional to world travel speed (wheel world radius ≈ 0.44u)
            if (currentSpeed > 0.005f)
            {
                float wheelAngleDelta = -(currentSpeed / 0.44f) * Mathf.Rad2Deg * dt;
                if (rearWheel != null) rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                if (frontWheel != null) frontWheel.Rotate(0f, 0f, wheelAngleDelta);
            }

            // Realistic chassis suspension bounce & subtle brake/acceleration pitch (wheels stay planted on road!)
            if (chassisRoot != null)
            {
                float speedRatio = Mathf.Clamp01(currentSpeed / Mathf.Max(0.1f, cruiseSpeed));
                float bounceY = speedRatio > 0.02f
                    ? Mathf.Sin(humPhase * 1.8f) * 0.014f * speedRatio
                    : idleHumY;
                float accel = (currentSpeed - prevSpeed) / Mathf.Max(0.001f, dt);
                float targetPitch = Mathf.Clamp(accel * 0.18f, -0.65f, 0.45f);
                chassisRoot.localPosition = new Vector3(0f, bounceY, 0f);
                Quaternion desiredRot = Quaternion.Euler(0f, 0f, targetPitch);
                chassisRoot.localRotation = Quaternion.Lerp(chassisRoot.localRotation, desiredRot, dt * 8f);
            }

            if (turnSignalGlow != null) turnSignalGlow.SetActive(blinkSignal);
            if (brakeLightGlow != null) brakeLightGlow.SetActive(isBraking);
            if (openDoorOverlay != null) openDoorOverlay.SetActive(doorsOpen);

            RefreshLights();
        }

        void RefreshLights()
        {
            if (headlightGlow == null) return;
            var cycle = DayCycleManager.Instance;
            bool brightLights = cycle != null && cycle.CurrentShift != DayShiftId.Morning;
            headlightGlow.SetActive(brightLights || driveAlongRoad);
        }
    }
}
