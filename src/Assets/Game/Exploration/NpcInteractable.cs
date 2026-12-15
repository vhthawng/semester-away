using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Dialogue;
using UnityEngine;

namespace HocKyDauTien.Game.Exploration
{
    /// <summary>
    /// World-space NPC (NPC-01 Vy, NPC-02 Tuan) with 4-direction sprite facing and JSON dialogue launch.
    /// </summary>
    public sealed class NpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string npcId = "NPC-01";
        [SerializeField] string displayName = "Vy";
        [SerializeField] string promptLabel = "Trò chuyện với Vy";
        [SerializeField] string dialogueResourcePath = "Content/Dialogues/npc01_vy_intro";
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite downSprite;
        [SerializeField] Sprite upSprite;
        [SerializeField] Sprite sideSprite;
        [SerializeField] bool lockFacing;

        public string InteractableId => npcId;
        public string DisplayName => displayName;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled && !string.IsNullOrEmpty(dialogueResourcePath);

        public string DialogueResourcePath => dialogueResourcePath;

        public void SetDialoguePath(string newPath)
        {
            if (!string.IsNullOrEmpty(newPath))
                dialogueResourcePath = newPath;
        }

        public void Configure(string id, string name, string prompt, string dialoguePath,
            SpriteRenderer sr, Sprite down, Sprite up, Sprite side, bool isStaticProp = false)
        {
            npcId = id;
            displayName = name;
            promptLabel = prompt;
            dialogueResourcePath = dialoguePath;
            spriteRenderer = sr;
            downSprite = down;
            upSprite = up;
            sideSprite = side;
            lockFacing = isStaticProp;
            if (!lockFacing) SetFacing(Vector2.down);
            UpdateSortingOrder();
        }

        void Start()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (!lockFacing) SetFacing(Vector2.down);
            UpdateSortingOrder();
        }

        void LateUpdate() => UpdateSortingOrder();

        void UpdateSortingOrder()
        {
            if (spriteRenderer != null)
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }

        public void SetFacing(Vector2 dir)
        {
            if (spriteRenderer == null) return;
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            {
                if (sideSprite != null) spriteRenderer.sprite = sideSprite;
                spriteRenderer.flipX = dir.x < 0f;
            }
            else if (dir.y > 0f)
            {
                if (upSprite != null) spriteRenderer.sprite = upSprite;
                spriteRenderer.flipX = false;
            }
            else
            {
                if (downSprite != null) spriteRenderer.sprite = downSprite;
                spriteRenderer.flipX = false;
            }
        }

        public void Interact(PlayerExplorer player)
        {
            if (!lockFacing && player != null)
            {
                Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
                if (toPlayer.sqrMagnitude > 0.001f)
                    SetFacing(toPlayer.normalized);
            }

            var runner = FindFirstObjectByType<DialogueRunner>();
            if (runner != null)
                runner.StartDialogueFromResource(dialogueResourcePath);
        }
    }
}
