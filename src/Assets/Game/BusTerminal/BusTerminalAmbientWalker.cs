using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.BusTerminal
{
    /// <summary>
    /// Animates ambient 160x160 student & passenger NPCs inside the horizontal Scene_BusTerminal yard
    /// (walking horizontally with backpacks/styrofoam boxes or idling near ticket kiosk & coaches).
    /// </summary>
    public sealed class BusTerminalAmbientWalker : MonoBehaviour
    {
        [SerializeField] LayeredCharacterVisual visual;
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] PlayerProfile profile = new PlayerProfile();
        [SerializeField] Sprite backpackDown, backpackUp, backpackSide;
        [SerializeField] Sprite boxDown, boxUp, boxSide;
        [SerializeField] bool wearsBackpack = true;
        [SerializeField] bool carriesStyrofoamBox;
        [SerializeField] bool isStationary;
        [SerializeField] float minX = -12f;
        [SerializeField] float maxX = 12f;
        [SerializeField] float walkSpeed = 1.65f;
        [SerializeField] bool movingRight = true;
        [SerializeField] float pauseDuration = 1.4f;
        [SerializeField] int idleFacing = 0; // 0=down, 1=up, 2=side

        float pauseTimer;

        public void Configure(
            LayeredCharacterVisual vis,
            CharacterAppearanceCatalog appCatalog,
            PlayerProfile npcProfile,
            Sprite bpD, Sprite bpU, Sprite bpS,
            Sprite bxD, Sprite bxU, Sprite bxS,
            bool backpack, bool styrofoamBox,
            bool stationary, float patrolMinX, float patrolMaxX,
            float speed, bool startRight, float pauseSec, int facingWhenIdle = 0)
        {
            visual = vis;
            catalog = appCatalog;
            profile = npcProfile ?? new PlayerProfile();
            backpackDown = bpD;
            backpackUp = bpU;
            backpackSide = bpS;
            boxDown = bxD;
            boxUp = bxU;
            boxSide = bxS;
            wearsBackpack = backpack;
            carriesStyrofoamBox = styrofoamBox;
            isStationary = stationary;
            minX = Mathf.Min(patrolMinX, patrolMaxX);
            maxX = Mathf.Max(patrolMinX, patrolMaxX);
            walkSpeed = Mathf.Max(0.4f, speed);
            movingRight = startRight;
            pauseDuration = Mathf.Max(0f, pauseSec);
            idleFacing = facingWhenIdle;
        }

        void Start()
        {
            if (visual == null) return;
            if (catalog != null)
                visual.ApplyProfile(profile, catalog);

            if (wearsBackpack && (backpackDown != null || backpackUp != null || backpackSide != null))
                visual.SetWearingBackpack(true, backpackDown, backpackUp, backpackSide);

            if (carriesStyrofoamBox && (boxDown != null || boxUp != null || boxSide != null))
                visual.SetCarryingStyrofoamBox(true, boxDown, boxUp, boxSide);

            visual.SetBaseSortingOrder(Mathf.RoundToInt(-transform.position.y * 100f));
            if (isStationary)
                visual.SetPose(idleFacing, idleFacing == 2 && !movingRight, 0);
            else
                visual.SetPose(2, !movingRight, 0);
        }

        void Update()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;

            if (isStationary)
            {
                visual.SetPose(idleFacing, idleFacing == 2 && !movingRight, 0);
                visual.TickAnimation(false, dt);
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                visual.SetPose(0, false, 0);
                visual.TickAnimation(false, dt);
                return;
            }

            Vector3 p = transform.position;
            float dir = movingRight ? 1f : -1f;
            p.x += dir * walkSpeed * dt;

            if (movingRight && p.x >= maxX)
            {
                p.x = maxX;
                movingRight = false;
                pauseTimer = pauseDuration;
            }
            else if (!movingRight && p.x <= minX)
            {
                p.x = minX;
                movingRight = true;
                pauseTimer = pauseDuration;
            }

            transform.position = p;
            visual.SetBaseSortingOrder(Mathf.RoundToInt(-p.y * 100f));
            visual.SetPose(2, !movingRight, visual.CurrentFrame);
            visual.TickAnimation(true, dt);
        }
    }
}
