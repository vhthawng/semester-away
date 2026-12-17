using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Bố cục HUD khám phá theo bốn góc (change refactor-hud-phone-jobs, bố cục A):
    /// trên-trái khối chỉ số có avatar, trên-giữa đồng hồ và toast hệ thống, trên-phải minimap tròn
    /// rồi mục tiêu (tự giãn chiều cao), dưới-trái toast Kỷ niệm, dưới-phải ba nút Điện thoại · Sổ · Menu.
    /// Mọi scene builder gọi <see cref="Apply"/> một lần sau khi đã dựng đủ HUD.
    /// </summary>
    public static class ExplorationHudLayout
    {
        public const float EdgeMargin = 16f;
        public static readonly Vector2 MinimapSize = new Vector2(168f, 168f);
        public const float CaptionHeight = 22f;
        public static readonly Vector2 StatsSize = new Vector2(340f, 96f);
        public static readonly Vector2 ClockSize = new Vector2(264f, 56f);
        public const float ObjectiveWidth = 304f;
        public const float IconButtonSize = 60f;
        public const float IconButtonSpacing = 14f;

        public static readonly Color IconOutline = new Color(1f, 0.96f, 0.86f, 0.9f);

        public static void Apply(Canvas canvas, bool hasMinimap)
        {
            if (canvas == null) return;
            var root = canvas.transform;
            var stats = root.Find("SurvivalStatsPanel") as RectTransform;

            // 1. Student name/hometown: merged into the stats header when the survival block exists,
            //    otherwise the compact card stays top-left on its own.
            var hud = canvas.GetComponent<CharacterPlaygroundHud>();
            var studentCard = root.Find("StudentCard") as RectTransform;
            if (studentCard != null)
            {
                var header = stats != null ? stats.Find("HeaderRow") as RectTransform : null;
                if (header != null)
                {
                    var nameTxt = studentCard.Find("StudentName")?.GetComponent<TextMeshProUGUI>();
                    var detailTxt = studentCard.Find("StudentDetail")?.GetComponent<TextMeshProUGUI>();
                    if (nameTxt != null)
                    {
                        nameTxt.transform.SetParent(header, false);
                        Object.DestroyImmediate(nameTxt.GetComponent<LayoutElement>());
                        nameTxt.fontSize = 15f;
                        nameTxt.color = new Color(0.98f, 0.80f, 0.34f, 1f);
                        nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                        nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                        UiFactory.StretchFill(nameTxt.rectTransform, 0f, 0f, 0f, 0f);
                    }
                    if (detailTxt != null)
                    {
                        detailTxt.transform.SetParent(header, false);
                        detailTxt.text = "";
                        detailTxt.gameObject.SetActive(false);
                    }
                    if (hud != null) hud.SetCompactHeader(true);
                    Object.DestroyImmediate(studentCard.gameObject);
                }
                else
                {
                    SetCorner(studentCard, new Vector2(0f, 1f), new Vector2(EdgeMargin, -EdgeMargin), new Vector2(340f, 64f));
                    if (hud != null) hud.SetCompactHeader(true);
                }
            }

            // 2. Stats block + delta popups (already sized by SurvivalHudBuilder; re-assert the corner).
            if (stats != null)
                SetCorner(stats, new Vector2(0f, 1f), new Vector2(EdgeMargin, -EdgeMargin), StatsSize);
            var delta = root.Find("StatDeltaPopupAnchor") as RectTransform;
            if (delta != null)
                SetCorner(delta, new Vector2(0f, 1f), new Vector2(EdgeMargin + 6f, -(EdgeMargin + StatsSize.y + 8f)), new Vector2(230f, 120f));

            // 3. Clock + system toast (top-center).
            var clock = root.Find("DayShiftClockCard") as RectTransform;
            if (clock != null)
                SetCorner(clock, new Vector2(0.5f, 1f), new Vector2(0f, -EdgeMargin), ClockSize);
            var sysToast = root.Find("SurvivalSystemToast") as RectTransform;
            if (sysToast != null)
                SetCorner(sysToast, new Vector2(0.5f, 1f), new Vector2(0f, -(EdgeMargin + ClockSize.y + 8f)), new Vector2(540f, 38f));

            // 4. Round minimap + objective (top-right column).
            var minimap = root.Find("CampusMinimapHud") as RectTransform;
            bool minimapShown = hasMinimap && minimap != null;
            if (minimap != null)
                SetCorner(minimap, Vector2.one, new Vector2(-EdgeMargin, -EdgeMargin), MinimapSize);
            float columnY = minimapShown ? -(EdgeMargin + MinimapSize.y + CaptionHeight + 12f) : -EdgeMargin;

            var objective = root.Find("ObjectiveCard") as RectTransform;
            if (objective != null) LayoutObjective(objective, columnY);

            // Memory toast moves to the empty bottom-left corner so it never fights the objective height.
            var memToast = root.Find("MemoryToast") as RectTransform;
            if (memToast != null)
                SetCorner(memToast, Vector2.zero, new Vector2(EdgeMargin, EdgeMargin), new Vector2(300f, 78f));

            // 5. Bottom-center: interaction prompt, overthinking hint stays above it.
            var prompt = root.Find("InteractionPrompt") as RectTransform;
            if (prompt != null)
            {
                var pos = prompt.anchoredPosition;
                prompt.anchoredPosition = new Vector2(pos.x, 20f);
            }

            // 6. Bottom-right icon buttons: Điện thoại · Sổ · Menu.
            float step = IconButtonSize + IconButtonSpacing;
            var phoneBtn = root.Find("BtnPhoneHud") as RectTransform;
            if (phoneBtn != null)
                SetCorner(phoneBtn, new Vector2(1f, 0f), new Vector2(-(18f + 2f * step), 14f), new Vector2(IconButtonSize, IconButtonSize));

            var journalBtn = root.Find("BtnOpenJournal")?.GetComponent<Button>();
            if (journalBtn != null)
            {
                MakeIconButton(journalBtn, HudIconAssets.Load(HudIconAssets.Journal), "Sổ Kỷ niệm (Tab)");
                SetCorner((RectTransform)journalBtn.transform, new Vector2(1f, 0f), new Vector2(-(18f + step), 14f), new Vector2(IconButtonSize, IconButtonSize));
            }

            var menuBtn = root.Find("BtnPauseMenu")?.GetComponent<Button>();
            if (menuBtn != null)
            {
                MakeIconButton(menuBtn, HudIconAssets.Load(HudIconAssets.Hamburger), "Menu (Esc)");
                SetCorner((RectTransform)menuBtn.transform, new Vector2(1f, 0f), new Vector2(-18f, 14f), new Vector2(IconButtonSize, IconButtonSize));
            }

            // 7. Removed elements: the save button now lives in the pause menu, the key list in "Phím điều khiển".
            DestroyIfPresent(root, "BtnSaveAndMenu");
            DestroyIfPresent(root, "BottomControlsBar");

            // 8. Minigame hint button: only visible inside minigames, parked above the icon row.
            var hint = root.Find("BtnMg03Hint") as RectTransform;
            if (hint != null)
                SetCorner(hint, new Vector2(1f, 0f), new Vector2(-18f, 14f + IconButtonSize + 14f), new Vector2(136f, 44f));

            // 9. Guidance arrow (yellow) circling the player, drawn below modals.
            if (root.Find("GuidanceArrow") == null)
            {
                var arrowGo = new GameObject("GuidanceArrow", typeof(RectTransform), typeof(Image));
                arrowGo.transform.SetParent(root, false);
                var arrowRt = (RectTransform)arrowGo.transform;
                arrowRt.anchorMin = arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.sizeDelta = new Vector2(40f, 40f);
                var arrowImg = arrowGo.GetComponent<Image>();
                arrowImg.raycastTarget = false;
                arrowImg.enabled = false;
                var arrow = arrowGo.AddComponent<GuidanceArrow>();
                arrow.Wire(arrowImg, Camera.main);
                // Keep the arrow under every modal: place it right after the last top-level HUD widget.
                int siblingIndex = phoneBtn != null ? phoneBtn.GetSiblingIndex() : 0;
                arrowGo.transform.SetSiblingIndex(siblingIndex);
            }
        }

        /// <summary>Wide card whose height follows its text, so long objectives never overlap or spill.</summary>
        static void LayoutObjective(RectTransform objective, float y)
        {
            SetCorner(objective, Vector2.one, new Vector2(-EdgeMargin, y), new Vector2(ObjectiveWidth, 96f));

            var vlg = objective.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = objective.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 12, 14);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = objective.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = objective.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            void Style(string child, float size)
            {
                var text = objective.Find(child)?.GetComponent<TextMeshProUGUI>();
                if (text == null) return;
                Object.DestroyImmediate(text.GetComponent<LayoutElement>());
                text.fontSize = size;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Overflow;
            }

            Style("ObjectiveTitle", 14f);
            Style("ObjectiveDetail", 13f);
        }

        /// <summary>Rebuilds every exploration scene in dependency order (Chapter 1 base → DormStreet → Scene_Campus).</summary>
        [MenuItem("Học Kỳ Đầu Tiên/18 - Rebuild exploration scenes (HUD layout)")]
        public static void RebuildExplorationScenes()
        {
            Chapter1SceneBuilder.BuildChapter1Scene();
            DormStreetSceneBuilder.BuildDormStreetScene();
            CampusExpansionSceneBuilder.BuildCampusScene();
        }

        public static void RebuildExplorationScenesBatch()
        {
            int code = 0;
            try { RebuildExplorationScenes(); }
            catch (System.Exception ex) { Debug.LogError("HUD_LAYOUT_REBUILD_FAILED: " + ex); code = 1; }
            Debug.Log("HUD_LAYOUT_REBUILD_DONE code=" + code);
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        internal static void SetCorner(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Turns a cozy wood button into a transparent icon-only button (label kept, hidden, for tooltips/tests).</summary>
        internal static void MakeIconButton(Button button, Sprite icon, string accessibleName)
        {
            var bg = button.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = new Color(1f, 1f, 1f, 0f);
                bg.raycastTarget = true;
            }

            var label = button.transform.Find("Label");
            if (label != null)
            {
                var tmp = label.GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.text = accessibleName;
                label.gameObject.SetActive(false);
            }

            var iconTf = button.transform.Find("Icon");
            Image iconImg;
            if (iconTf == null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(button.transform, false);
                iconImg = iconGo.GetComponent<Image>();
                UiFactory.StretchFill(iconImg.rectTransform, 4f, 4f, 4f, 4f);
            }
            else iconImg = iconTf.GetComponent<Image>();

            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.color = Color.white;
            if (iconImg.GetComponent<Outline>() == null)
            {
                var outline = iconImg.gameObject.AddComponent<Outline>();
                outline.effectColor = IconOutline;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            // Button tint now targets the icon so hover/press stays visible without a background.
            button.targetGraphic = iconImg;
        }

        static void DestroyIfPresent(Transform root, string childName)
        {
            var child = root.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
