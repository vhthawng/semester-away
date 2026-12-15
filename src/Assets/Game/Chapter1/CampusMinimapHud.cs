using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Live corner Minimap (bottom-left) displaying the Đông Hòa KHTN campus diagram,
    /// live player dot, and current quest target indicator. Automatically adapts when inside Tòa B floors.
    /// </summary>
    public sealed class CampusMinimapHud : MonoBehaviour
    {
        [SerializeField] GameObject minimapRoot;
        [SerializeField] RectTransform mapCanvasRect;
        [SerializeField] RectTransform playerDot;
        [SerializeField] RectTransform targetDot;
        [SerializeField] TextMeshProUGUI zoneTitleText;
        [SerializeField] PlayerExplorer player;
        [SerializeField] Chapter1Controller chapterController;

        static readonly Rect CampusWorldRect = new Rect(-50f, -24f, 102f, 54f);
        static readonly Color QuestReadyColor = new Color(0.22f, 0.78f, 0.36f, 1f);
        static readonly Color QuestCooldownColor = new Color(0.58f, 0.60f, 0.64f, 0.90f);

        sealed class QuestMarkerEntry
        {
            public string questId;
            public Vector2 worldPos;
            public RectTransform rectTransform;
            public Image image;
        }

        readonly Dictionary<string, QuestMarkerEntry> questMarkers = new Dictionary<string, QuestMarkerEntry>();
        Sprite runtimeMinimapSprite;

        public bool IsVisible => minimapRoot != null && minimapRoot.activeSelf;
        public int QuestMarkerCount => questMarkers.Count;

        public void WireReferences(GameObject root, RectTransform mapArea, RectTransform pDot, RectTransform tDot,
            TextMeshProUGUI titleTxt, PlayerExplorer explorer, Chapter1Controller ch1)
        {
            minimapRoot = root;
            mapCanvasRect = mapArea;
            playerDot = pDot;
            targetDot = tDot;
            zoneTitleText = titleTxt;
            player = explorer;
            chapterController = ch1;
            RefreshAllQuestMarkerColors();
        }

        void Awake()
        {
            ApplyDiagramMinimapSprite();
        }

        void OnEnable()
        {
            GameEventManager.OnQuestCooldownUpdated += HandleQuestCooldownUpdated;
            RefreshAllQuestMarkerColors();
        }

        void OnDisable()
        {
            GameEventManager.OnQuestCooldownUpdated -= HandleQuestCooldownUpdated;
        }

        public void RegisterQuestMarker(string questId, Vector2 worldPos)
        {
            if (string.IsNullOrEmpty(questId)) return;

            if (!questMarkers.TryGetValue(questId, out var entry))
            {
                entry = new QuestMarkerEntry { questId = questId, worldPos = worldPos };
                questMarkers[questId] = entry;
            }
            else
            {
                entry.worldPos = worldPos;
            }

            EnsureQuestMarkerVisual(entry);
            UpdateQuestMarkerColor(entry, GameSession.Instance.CurrentSlot?.GetQuestCooldown(questId) ?? 0f);
        }

        public void ClearQuestMarkers()
        {
            foreach (var kv in questMarkers)
            {
                if (kv.Value != null && kv.Value.rectTransform != null)
                {
                    if (Application.isPlaying)
                        Destroy(kv.Value.rectTransform.gameObject);
                    else
                        DestroyImmediate(kv.Value.rectTransform.gameObject);
                }
            }
            questMarkers.Clear();
        }

        public Color GetQuestMarkerColor(string questId)
        {
            if (!string.IsNullOrEmpty(questId) && questMarkers.TryGetValue(questId, out var entry) && entry?.image != null)
                return entry.image.color;
            return Color.clear;
        }

        void EnsureQuestMarkerVisual(QuestMarkerEntry entry)
        {
            if (entry == null || mapCanvasRect == null) return;
            if (entry.rectTransform == null)
            {
                var go = new GameObject("RQMarker_" + entry.questId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(mapCanvasRect, false);

                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(10f, 10f);

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var dotTemplate = playerDot != null ? playerDot.GetComponent<Image>() : (targetDot != null ? targetDot.GetComponent<Image>() : null);
                if (dotTemplate != null && dotTemplate.sprite != null)
                    img.sprite = dotTemplate.sprite;

                var outline = go.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                entry.rectTransform = rt;
                entry.image = img;
            }

            entry.rectTransform.gameObject.SetActive(true);
            PlaceDot(entry.rectTransform, entry.worldPos);

            if (targetDot != null) targetDot.SetAsLastSibling();
            if (playerDot != null) playerDot.SetAsLastSibling();
        }

        void HandleQuestCooldownUpdated(string questId, float remainingSeconds)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (questMarkers.TryGetValue(questId, out var entry))
                UpdateQuestMarkerColor(entry, remainingSeconds);
        }

        void RefreshAllQuestMarkerColors()
        {
            var slot = GameSession.Instance.CurrentSlot;
            foreach (var kv in questMarkers)
            {
                if (kv.Value == null) continue;
                EnsureQuestMarkerVisual(kv.Value);
                float cd = slot != null ? slot.GetQuestCooldown(kv.Key) : 0f;
                UpdateQuestMarkerColor(kv.Value, cd);
            }
        }

        static void UpdateQuestMarkerColor(QuestMarkerEntry entry, float remainingSeconds)
        {
            if (entry?.image == null) return;
            entry.image.color = remainingSeconds > 0.01f ? QuestCooldownColor : QuestReadyColor;
        }

        bool IsQuestMarkerTransform(Transform candidate)
        {
            foreach (var kv in questMarkers)
            {
                if (kv.Value?.rectTransform == candidate) return true;
            }
            return false;
        }

        void ApplyDiagramMinimapSprite()
        {
            if (mapCanvasRect == null) return;

            var sp = Resources.Load<Sprite>("UI/DongHoaCampusMinimap");
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>("UI/DongHoaCampusMinimap");
                if (tex != null)
                {
                    runtimeMinimapSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    sp = runtimeMinimapSprite;
                }
            }
            if (sp == null) return;

            var mapImage = mapCanvasRect.GetComponent<Image>();
            if (mapImage != null)
            {
                mapImage.sprite = sp;
                mapImage.type = Image.Type.Simple;
                mapImage.color = Color.white;
                mapImage.preserveAspect = false;
            }

            // Hide any legacy flat-rectangle blocks if running on an un-rebuilt scene
            for (int i = 0; i < mapCanvasRect.childCount; i++)
            {
                var child = mapCanvasRect.GetChild(i);
                if (child == playerDot || child == targetDot || IsQuestMarkerTransform(child)) continue;
                child.gameObject.SetActive(false);
            }

            RefreshAllQuestMarkerColors();
            EnsureDotVisibility(targetDot);
            EnsureDotVisibility(playerDot);

            if (minimapRoot != null)
            {
                var rootRt = minimapRoot.GetComponent<RectTransform>();
                if (rootRt != null && rootRt.sizeDelta.x < 300f)
                    rootRt.sizeDelta = new Vector2(306f, 186f);
            }
        }

        static void EnsureDotVisibility(RectTransform dot)
        {
            if (dot == null) return;
            dot.gameObject.SetActive(true);
            dot.SetAsLastSibling();
            if (dot.Find("Inner") == null)
            {
                dot.sizeDelta = new Vector2(12f, 12f);
                if (dot.GetComponent<Outline>() == null)
                {
                    var outline = dot.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.white;
                    outline.effectDistance = new Vector2(1.6f, -1.6f);
                }
            }
        }

        void LateUpdate()
        {
            if (minimapRoot == null || player == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            bool hideForHometown = slot != null && slot.currentChapter >= 5;
            if (minimapRoot.activeSelf == hideForHometown)
                minimapRoot.SetActive(!hideForHometown);
            if (hideForHometown) return;

            var zone = chapterController != null ? chapterController.CurrentZone : Chapter1Zone.CourtyardArea01;
            bool inCh2ClubInterior = chapterController == null && player.transform.position.x > 80f;
            Vector2 worldPos;
            if (inCh2ClubInterior)
            {
                worldPos = new Vector2(-16.8f, 10.6f);
                if (zoneTitleText != null)
                    zoneTitleText.text = "AREA-06 · Quán nước & CLB";
            }
            else if (zone == Chapter1Zone.CourtyardArea01)
            {
                worldPos = player.transform.position;
                if (zoneTitleText != null)
                {
                    string area = slot != null ? slot.currentAreaId : GameIds.AREA_01;
                    zoneTitleText.text = area switch
                    {
                        GameIds.AREA_01 => "Minimap · Cổng trường",
                        GameIds.AREA_05 => "Minimap · Căn-tin",
                        GameIds.AREA_06 => "Minimap · Quán nước & CLB",
                        _ => "Minimap · Khuôn viên KHTN"
                    };
                }
            }
            else
            {
                // Show player pinned at Tòa B on campus minimap with current floor title
                worldPos = new Vector2(-30.5f, 0.0f);
                if (zoneTitleText != null)
                {
                    zoneTitleText.text = zone switch
                    {
                        Chapter1Zone.CorridorFloor1 => "Tòa B · Tầng 1 (B101–104)",
                        Chapter1Zone.CorridorFloor2 => "Tòa B · Tầng 2 (B201–204)",
                        Chapter1Zone.CorridorFloor3 => "Tòa B · Tầng 3 (B301–304)",
                        Chapter1Zone.ClassroomB204Area03 => "Tòa B · Giảng đường B204",
                        _ => "Tòa B · Giảng đường"
                    };
                }
            }

            PlaceDot(playerDot, worldPos);
            UpdateTargetDot(slot);
        }

        void UpdateTargetDot(SaveSlotData slot)
        {
            if (targetDot == null) return;
            if (slot != null && slot.currentChapter >= 2 && chapterController == null)
            {
                bool q6Done = slot.completedQuests.Contains(GameIds.Q_06);
                PlaceDot(targetDot, q6Done ? new Vector2(10.6f, -18.5f) : new Vector2(-16.8f, 10.6f));
                return;
            }

            bool q1Done = slot != null && slot.completedQuests.Contains(GameIds.Q_01);
            bool q2Done = slot != null && slot.completedQuests.Contains(GameIds.Q_02);

            Vector2 tgt;
            if (q1Done && q2Done) tgt = new Vector2(10.6f, -18.5f); // Gate Ch1->Ch2
            else if (!q2Done) tgt = new Vector2(13.0f, -12.6f);     // Vy
            else tgt = new Vector2(-30.5f, 0.0f);                   // Tòa B (B204)

            PlaceDot(targetDot, tgt);
        }

        void PlaceDot(RectTransform dot, Vector2 worldPos)
        {
            if (dot == null || mapCanvasRect == null) return;
            float nx = Mathf.Clamp01((worldPos.x - CampusWorldRect.xMin) / CampusWorldRect.width);
            float ny = Mathf.Clamp01((worldPos.y - CampusWorldRect.yMin) / CampusWorldRect.height);
            dot.anchorMin = new Vector2(nx, ny);
            dot.anchorMax = new Vector2(nx, ny);
            dot.anchoredPosition = Vector2.zero;
        }
    }
}
