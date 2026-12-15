using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Allows clicking directly on world locations / stations / doors / NPCs when in Exploration mode,
    /// triggering IInteractable if the player is reasonably close or guiding them to move closer.
    /// </summary>
    public sealed class WorldClickInteractor : MonoBehaviour
    {
        [SerializeField] PlayerExplorer player;
        [SerializeField] Camera worldCamera;
        [SerializeField] float clickPickRadius = 1.65f;
        [SerializeField] float maxInteractDistance = 5.5f;

        public void Configure(PlayerExplorer explorer, Camera cam)
        {
            player = explorer;
            worldCamera = cam;
        }

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerExplorer>();
            if (worldCamera == null) worldCamera = Camera.main;
        }

        void Update()
        {
            if (!InputContextManager.CanInteract) return;
            if (!Input.GetMouseButtonDown(0)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            var cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null || player == null) return;

            Vector3 screen = Input.mousePosition;
            screen.z = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(screen);
            Vector2 click2D = new Vector2(world.x, world.y);

            IInteractable best = FindClickedInteractable(click2D);
            if (best == null || !best.CanInteract) return;

            float distToPlayer = Vector2.Distance(player.transform.position, best.InteractionAnchor);
            if (distToPlayer <= maxInteractDistance)
            {
                best.Interact(player);
            }
            else
            {
                GameEventManager.RaiseSystemToast(
                    $"Hãy di chuyển lại gần hơn để tương tác: {best.PromptLabel}",
                    ToastSeverity.Info);
            }
        }

        IInteractable FindClickedInteractable(Vector2 click2D)
        {
            IInteractable best = null;
            float bestScore = float.MaxValue;

            // 1. Direct Collider2D hit under cursor
            var hits = Physics2D.OverlapPointAll(click2D);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                var candidate = hits[i].GetComponent<IInteractable>() ?? hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract) continue;

                float d = Vector2.Distance(click2D, candidate.InteractionAnchor);
                float score = candidate is LocationHubInteractable ? d * 0.5f : d;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best != null) return best;

            // 2. Fallback proximity check near click point (supports trigger-less interactables/NPCs)
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (!(behaviours[i] is IInteractable candidate) || !candidate.CanInteract) continue;
                float d = Vector2.Distance(click2D, candidate.InteractionAnchor);
                if (d > clickPickRadius) continue;

                float score = candidate is LocationHubInteractable ? d * 0.5f : d;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
