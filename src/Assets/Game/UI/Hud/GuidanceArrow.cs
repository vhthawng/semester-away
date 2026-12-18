using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI
{
    /// <summary>
    /// Yellow arrow circling the player that points toward the phone-guided location, or else toward the
    /// current story step. It sits next to the character, so no corner panel can ever cover it, and hides once the destination is close.
    /// </summary>
    public sealed class GuidanceArrow : MonoBehaviour
    {
        /// <summary>Distance from the character's centre, in canvas units.</summary>
        public const float OrbitRadius = 96f;
        /// <summary>World distance under which the destination is obvious and the arrow hides.</summary>
        public const float HideDistance = 2.5f;
        const float BodyHeight = 0.7f;

        [SerializeField] Image arrowImage;
        [SerializeField] Camera worldCamera;

        static Sprite runtimeArrowSprite;
        const float MarkerHeight = 1.9f;
        Image marker;
        RectTransform rect;
        RectTransform canvasRect;
        PlayerExplorer player;

        public bool IsArrowVisible => arrowImage != null && arrowImage.enabled;
        public float DistanceFromPlayer { get; private set; }

        public void Wire(Image arrow, Camera cam)
        {
            arrowImage = arrow;
            worldCamera = cam;
        }

        void Awake()
        {
            rect = GetComponent<RectTransform>();
            if (arrowImage == null) arrowImage = GetComponent<Image>();
            if (arrowImage != null)
            {
                var art = Resources.Load<Sprite>("UI/guide-arrow");
                if (art != null)
                {
                    arrowImage.sprite = art;
                    arrowImage.color = Color.white;
                    arrowImage.preserveAspect = true;
                }
                else
                {
                    if (arrowImage.sprite == null) arrowImage.sprite = GetOrCreateArrowSprite();
                    arrowImage.color = new Color(1.0f, 0.80f, 0.12f, 1f);
                }
                arrowImage.raycastTarget = false;
                arrowImage.enabled = false;
            }
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasRect = canvas.transform as RectTransform;
        }

        // Close to the destination the orbiting arrow gives way to a marker bobbing above the spot.
        void UpdateMarker(bool phoneGuided, Camera cam)
        {
            var guidance = QuestGuidance.Instance;
            bool show = (phoneGuided || StoryWaypoint.HasTarget) && cam != null && player != null
                && InputContextManager.Current == InputContext.Exploration;
            Vector3 target = Vector3.zero;
            if (show)
            {
                target = phoneGuided ? guidance.CurrentTarget.position : StoryWaypoint.Resolve(player.transform.position);
                show = Vector2.Distance(player.transform.position, target) <= HideDistance;
            }
            if (!show)
            {
                if (marker != null) marker.enabled = false;
                return;
            }

            if (marker == null)
            {
                marker = Instantiate(arrowImage, arrowImage.transform.parent);
                Destroy(marker.GetComponent<GuidanceArrow>());
                marker.name = "GuidanceDoorMarker";
            }
            Vector3 viewport = cam.WorldToViewportPoint(target + Vector3.up * MarkerHeight);
            Vector2 size = canvasRect.rect.size;
            var rt = marker.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y)
                + Vector2.up * (7f * Mathf.Sin(Time.unscaledTime * 5f));
            rt.localRotation = Quaternion.Euler(0f, 0f, -90f);
            marker.enabled = true;
        }

        void LateUpdate()
        {
            if (arrowImage == null || canvasRect == null) return;

            var guidance = QuestGuidance.Instance;
            var cam = worldCamera != null ? worldCamera : Camera.main;
            if (player == null) player = FindAnyObjectByType<PlayerExplorer>();

            bool phoneGuided = guidance != null && guidance.IsGuiding && guidance.CurrentTarget != null;
            bool show = (phoneGuided || StoryWaypoint.HasTarget) && cam != null && player != null
                && InputContextManager.Current == InputContext.Exploration;

            Vector3 body = Vector3.zero;
            Vector2 toTarget = Vector2.zero;
            if (show)
            {
                body = player.transform.position + Vector3.up * BodyHeight;
                Vector3 target = phoneGuided
                    ? guidance.CurrentTarget.position
                    : StoryWaypoint.Resolve(player.transform.position);
                toTarget = target - body;
                // Inside Tòa B / P.204 an outdoor target has no meaningful screen direction.
                show = QuestGuidance.IsInterior(body) == QuestGuidance.IsInterior(target)
                    && Vector2.Distance(player.transform.position, target) > HideDistance;
            }

            UpdateMarker(phoneGuided, cam);
            arrowImage.enabled = show;
            if (!show) return;

            Vector3 viewport = cam.WorldToViewportPoint(body);
            Vector2 size = canvasRect.rect.size;
            Vector2 playerOnCanvas = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);
            Vector2 direction = toTarget.normalized;
            Vector2 offset = direction * (OrbitRadius + 6f * Mathf.Sin(Time.unscaledTime * 6f));

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = playerOnCanvas + offset;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            DistanceFromPlayer = offset.magnitude;
        }

        /// <summary>Right-pointing triangle with a dark rim, generated once (UI glyph).</summary>
        static Sprite GetOrCreateArrowSprite()
        {
            if (runtimeArrowSprite != null) return runtimeArrowSprite;
            const int W = 64, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var rim = new Color(0.26f, 0.14f, 0.04f, 1f);
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    // Triangle: tip at (60, 32), base from (6, 6) to (6, 58).
                    float u = (x - 6f) / 54f;
                    float halfH = 26f * (1f - u);
                    float dy = Mathf.Abs(y - 32f);
                    Color c = Color.clear;
                    if (u >= 0f && u <= 1f && dy <= halfH)
                    {
                        bool inner = u >= 0.09f && dy <= halfH - 5f;
                        c = inner ? Color.white : rim;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            runtimeArrowSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            return runtimeArrowSprite;
        }
    }
}
