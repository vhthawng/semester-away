using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Live corner Minimap (bottom-left) displaying the Đông Hòa KHTN campus layout,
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

        public bool IsVisible => minimapRoot != null && minimapRoot.activeSelf;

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
            Vector2 worldPos;
            if (zone == Chapter1Zone.CourtyardArea01)
            {
                worldPos = player.transform.position;
                if (zoneTitleText != null)
                {
                    string area = slot != null ? slot.currentAreaId : GameIds.AREA_01;
                    zoneTitleText.text = area switch
                    {
                        GameIds.AREA_01 => "Minimap · Cổng trường",
                        GameIds.AREA_05 => "Minimap · Căn-tin",
                        GameIds.AREA_06 => "Minimap · Vườn Điều & Hồ",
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
