using System.Collections.Generic;
using System.Text.RegularExpressions;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Exploration
{
    /// <summary>
    /// Detects nearby IInteractable targets within D-15 radius (1.6 units), picks exactly one
    /// highest-priority target based on distance and player facing, displays the prompt banner,
    /// and triggers interaction on E while in Exploration context.
    /// </summary>
    public sealed class InteractionDetector : MonoBehaviour
    {
        [SerializeField] PlayerExplorer player;
        [SerializeField] float interactionRadius = 1.6f;
        [SerializeField] GameObject promptRoot;
        [SerializeField] TextMeshProUGUI promptText;

        readonly List<IInteractable> registry = new List<IInteractable>();
        IInteractable currentTarget;

        public IInteractable CurrentTarget => currentTarget;
        public float InteractionRadius => interactionRadius;

        public void Configure(PlayerExplorer explorer, GameObject promptContainer, TextMeshProUGUI promptLabel, float radius = 1.6f)
        {
            player = explorer;
            promptRoot = promptContainer;
            promptText = promptLabel;
            interactionRadius = radius;
            RefreshRegistry();
            UpdatePromptUi(null);
        }

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerExplorer>();
            RefreshRegistry();
            UpdatePromptUi(null);
            InputContextManager.OnContextChanged += HandleContextChanged;
        }

        void OnDestroy()
        {
            InputContextManager.OnContextChanged -= HandleContextChanged;
        }

        void HandleContextChanged(InputContext prev, InputContext next)
        {
            if (!InputContextManager.CanInteract)
            {
                currentTarget = null;
                UpdatePromptUi(null);
            }
            else
            {
                ForceRefresh();
            }
        }

        public void ForceRefresh()
        {
            if (player == null || !InputContextManager.CanInteract)
            {
                currentTarget = null;
                UpdatePromptUi(null);
                return;
            }
            currentTarget = FindBestTarget();
            UpdatePromptUi(currentTarget);
        }

        public void RefreshRegistry()
        {
            registry.Clear();
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IInteractable interactable)
                    registry.Add(interactable);
            }
        }

        void Update()
        {
            if (player == null) return;

            if (!InputContextManager.CanInteract)
            {
                if (currentTarget != null)
                {
                    currentTarget = null;
                    UpdatePromptUi(null);
                }
                return;
            }

            currentTarget = FindBestTarget();
            UpdatePromptUi(currentTarget);

            if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
            {
                TriggerCurrentTarget();
            }
        }

        public bool TriggerCurrentTarget()
        {
            if (!InputContextManager.CanInteract) return false;
            if (currentTarget == null) currentTarget = FindBestTarget();
            if (currentTarget == null || !currentTarget.CanInteract) return false;
            currentTarget.Interact(player);
            return true;
        }

        public IInteractable FindBestTarget()
        {
            if (player == null) return null;
            if (registry.Count == 0) RefreshRegistry();

            Vector2 origin = player.transform.position;
            Vector2 facing = player.FacingVector;
            float maxDistSq = interactionRadius * interactionRadius;

            IInteractable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < registry.Count; i++)
            {
                var item = registry[i];
                if (item == null) continue;
                if (item is MonoBehaviour mb && (!mb.isActiveAndEnabled || !mb.gameObject.activeInHierarchy)) continue;
                if (!item.CanInteract) continue;

                Vector2 anchor = item.InteractionAnchor;
                Vector2 delta = anchor - origin;
                float distSq = delta.sqrMagnitude;

                if (item is Component comp)
                {
                    var cols = comp.GetComponents<Collider2D>();
                    for (int c = 0; c < cols.Length; c++)
                    {
                        var col = cols[c];
                        if (col == null || !col.enabled) continue;
                        Vector2 closest = col.ClosestPoint(origin);
                        Vector2 cDelta = closest - origin;
                        float cDistSq = cDelta.sqrMagnitude;
                        if (cDistSq < distSq)
                        {
                            distSq = cDistSq;
                            delta = cDelta;
                        }
                    }
                }

                if (distSq > maxDistSq) continue;

                float dist = Mathf.Sqrt(distSq);
                float dot = dist > 0.001f ? Vector2.Dot(facing, delta / dist) : 1f;
                // Lower score is better: distance minus small facing alignment bonus
                float score = dist - dot * 0.35f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = item;
                }
            }
            return best;
        }

        /// <summary>The prompt draws its own key cap, so key hints and area codes are dropped.</summary>
        public static string DisplayLabel(string label)
            => Regex.Replace(label ?? "", @"\s*\((E|E / Click|AREA-\d+)\)", "").Trim();

        void UpdatePromptUi(IInteractable target)
        {
            bool show = target != null && InputContextManager.CanInteract;
            if (promptRoot != null && promptRoot.activeSelf != show)
                promptRoot.SetActive(show);
            if (show && promptText != null)
                promptText.text = DisplayLabel(target.PromptLabel);
        }
    }
}
