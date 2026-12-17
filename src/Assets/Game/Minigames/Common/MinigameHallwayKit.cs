using System;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.Common
{
    /// <summary>
    /// Builds the shared illustrated Tòa B hallway (tile floor, cream wall with maroon stripe,
    /// baseboard/railing, wooden classroom doors with blue glass panes and blue room plaques)
    /// used by RQ-05 Find Classroom and RQ-03 Class Entry.
    /// Mirrors the Chapter 1 corridor presentation so the minigames feel part of the same campus.
    /// </summary>
    public static class MinigameHallwayKit
    {
        const string ResRoot = "Minigames/Hallway/";

        static bool loaded;
        static Texture2D floorTex;
        static Texture2D wallTex;
        static Texture2D railingTex;
        static Sprite doorSprite;

        public static Texture2D FloorTexture { get { EnsureLoaded(); return floorTex; } }
        public static Texture2D WallTexture { get { EnsureLoaded(); return wallTex; } }
        public static Texture2D RailingTexture { get { EnsureLoaded(); return railingTex; } }
        public static Sprite DoorSprite { get { EnsureLoaded(); return doorSprite; } }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            floorTex = Resources.Load<Texture2D>(ResRoot + "hallway-floor");
            wallTex = Resources.Load<Texture2D>(ResRoot + "hallway-wall");
            railingTex = Resources.Load<Texture2D>(ResRoot + "hallway-railing");
            doorSprite = Resources.Load<Sprite>(ResRoot + "hallway-door");
        }

        public sealed class CorridorView
        {
            public RectTransform root;
            public RectTransform wallRect;
            public RectTransform floorRect;
            public RectTransform railingRect;
            public RectTransform doorsLayer;
            public RectTransform walkArea;
        }

        public struct DoorUi
        {
            public RectTransform rect;
            public Image image;
            public Image highlight;
            public Button button;
            public TextMeshProUGUI codeText;
            public TextMeshProUGUI badgeText;
            public Image badgeBg;
            public GameObject badgeRoot;
        }

        public static CorridorView BuildCorridor(Transform parent, string name, Sprite roundedSp, TMP_FontAsset signFont = null, string floorSignText = null)
        {
            var rootGo = new GameObject(name, typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(rootRt);

            // Warm fallback base under all tiled layers
            var baseImg = UiFactory.CreatePanel("CorridorBase", rootGo.transform, new Color(0.88f, 0.84f, 0.74f, 1f), null, false);
            UiFactory.StretchFill(baseImg.rectTransform);

            // North classroom wall: cream tiles + dark red horizontal stripe (tiled horizontally only)
            var wallRaw = CreateTiledRaw("NorthWall", rootGo.transform, WallTexture, Color.white, 104f, 104f, stretchY: true);
            var wallRt = wallRaw.rectTransform;
            wallRt.anchorMin = new Vector2(0f, 0.56f);
            wallRt.anchorMax = new Vector2(1f, 1f);
            wallRt.offsetMin = Vector2.zero;
            wallRt.offsetMax = Vector2.zero;
            if (WallTexture == null)
            {
                wallRaw.color = new Color(0.94f, 0.90f, 0.82f, 1f);
                var stripe = UiFactory.CreatePanel("MaroonStripe", wallRt, new Color(0.50f, 0.16f, 0.22f, 1f), null, false);
                stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
                stripe.rectTransform.anchorMax = new Vector2(1f, 0.24f);
                stripe.rectTransform.offsetMin = Vector2.zero;
                stripe.rectTransform.offsetMax = Vector2.zero;
            }

            // Top ceiling trim
            var topTrim = UiFactory.CreatePanel("CeilingTrim", rootGo.transform, new Color(0.24f, 0.18f, 0.14f, 0.92f), null, false);
            topTrim.rectTransform.anchorMin = new Vector2(0f, 0.985f);
            topTrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topTrim.rectTransform.offsetMin = Vector2.zero;
            topTrim.rectTransform.offsetMax = Vector2.zero;

            // Light tiled hallway floor
            var floorRaw = CreateTiledRaw("TiledHallwayFloor", rootGo.transform, FloorTexture, Color.white, 92f, 92f, stretchY: false);
            var floorRt = floorRaw.rectTransform;
            floorRt.anchorMin = new Vector2(0f, 0.105f);
            floorRt.anchorMax = new Vector2(1f, 0.565f);
            floorRt.offsetMin = Vector2.zero;
            floorRt.offsetMax = Vector2.zero;
            if (FloorTexture == null)
                floorRaw.color = new Color(0.85f, 0.81f, 0.71f, 1f);

            // Cream/brown baseboard between wall and floor
            var baseboard = UiFactory.CreatePanel("Baseboard", rootGo.transform, new Color(0.42f, 0.29f, 0.18f, 1f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.553f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.578f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            var baseboardHighlight = UiFactory.CreatePanel("BaseboardHighlight", rootGo.transform, new Color(0.92f, 0.87f, 0.76f, 0.85f), null, false);
            baseboardHighlight.rectTransform.anchorMin = new Vector2(0f, 0.578f);
            baseboardHighlight.rectTransform.anchorMax = new Vector2(1f, 0.589f);
            baseboardHighlight.rectTransform.offsetMin = Vector2.zero;
            baseboardHighlight.rectTransform.offsetMax = Vector2.zero;

            // South balcony railing along the bottom edge (signature campus corridor look)
            var railingRaw = CreateTiledRaw("BalconyRailing", rootGo.transform, RailingTexture, Color.white, 72f, 72f, stretchY: true);
            var railingRt = railingRaw.rectTransform;
            railingRt.anchorMin = new Vector2(0f, 0.008f);
            railingRt.anchorMax = new Vector2(1f, 0.112f);
            railingRt.offsetMin = Vector2.zero;
            railingRt.offsetMax = Vector2.zero;
            if (RailingTexture == null)
                railingRaw.color = new Color(0.78f, 0.56f, 0.36f, 1f);

            if (!string.IsNullOrEmpty(floorSignText))
            {
                var sign = UiFactory.CreatePanel("FloorSign", rootGo.transform, new Color(0.11f, 0.23f, 0.41f, 0.96f), roundedSp, false);
                var sRt = sign.rectTransform;
                sRt.anchorMin = sRt.anchorMax = new Vector2(0f, 1f);
                sRt.pivot = new Vector2(0f, 1f);
                sRt.anchoredPosition = new Vector2(16f, -14f);
                sRt.sizeDelta = new Vector2(164f, 32f);
                var signTxt = UiFactory.CreateText("FloorSignText", sRt, floorSignText, signFont, 12.5f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(signTxt.rectTransform, 6f, 2f, 6f, 2f);
                signTxt.textWrappingMode = TextWrappingModes.NoWrap;
                signTxt.overflowMode = TextOverflowModes.Overflow;
            }

            // Door layer sits above wall/floor; avatars live in walkArea created after it so they draw on top
            var doorsGo = new GameObject("ClassroomDoors", typeof(RectTransform));
            doorsGo.transform.SetParent(rootGo.transform, false);
            var doorsRt = doorsGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(doorsRt);

            // Walkable rect centered on the tiled floor for avatar/mat coordinates
            var walkGo = new GameObject("HallwayWalkArea", typeof(RectTransform));
            walkGo.transform.SetParent(rootGo.transform, false);
            var walkRt = walkGo.GetComponent<RectTransform>();
            walkRt.anchorMin = new Vector2(0.02f, 0.13f);
            walkRt.anchorMax = new Vector2(0.98f, 0.55f);
            walkRt.offsetMin = Vector2.zero;
            walkRt.offsetMax = Vector2.zero;

            return new CorridorView
            {
                root = rootRt,
                wallRect = wallRt,
                floorRect = floorRt,
                railingRect = railingRt,
                doorsLayer = doorsRt,
                walkArea = walkRt
            };
        }

        public static DoorUi CreateDoor(
            Transform doorsLayer,
            string name,
            string roomCode,
            Vector2 anchoredPos,
            Vector2 size,
            TMP_FontAsset codeFont,
            TMP_FontAsset badgeFont,
            Sprite roundedSp,
            Action onClick,
            string initialBadge = null)
        {
            var rootGo = new GameObject(name, typeof(RectTransform));
            rootGo.transform.SetParent(doorsLayer, false);
            var rt = rootGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            // Soft warm highlight when player stands in front of this door
            var glowImg = UiFactory.CreatePanel("DoorHighlight", rootGo.transform,
                new Color(1f, 0.84f, 0.25f, 0.58f), roundedSp, false);
            UiFactory.StretchFill(glowImg.rectTransform, -8f, -5f, -8f, -5f);
            glowImg.gameObject.SetActive(false);

            Image doorImg;
            var sprite = DoorSprite;
            if (sprite != null)
            {
                doorImg = UiFactory.CreatePanel("DoorSprite", rootGo.transform, Color.white, sprite, true);
                UiFactory.StretchFill(doorImg.rectTransform);
                doorImg.preserveAspect = true;
                doorImg.type = Image.Type.Simple;
            }
            else
            {
                doorImg = BuildFallbackDoorVisual(rootGo.transform, rt, size, roundedSp);
            }

            // Transparent hit layer ensures the whole door bounds are clickable
            var hit = UiFactory.CreatePanel("DoorHitArea", rootGo.transform, new Color(0f, 0f, 0f, 0f), null, true);
            UiFactory.StretchFill(hit.rectTransform);

            var btn = rootGo.AddComponent<Button>();
            btn.targetGraphic = doorImg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.04f, 1.01f, 0.92f, 1f);
            colors.pressedColor = new Color(0.88f, 0.84f, 0.76f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.72f, 0.70f, 0.66f, 0.8f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            // White room code over the blue plaque area at the top of the door sprite
            var codeTxt = UiFactory.CreateText("RoomCodePlaque", rootGo.transform, roomCode,
                codeFont, Mathf.Clamp(size.y * 0.096f, 9.5f, 13f), new Color(1f, 0.97f, 0.88f, 1f),
                TextAlignmentOptions.Center, FontStyles.Bold);
            codeTxt.rectTransform.anchorMin = new Vector2(0.16f, 0.885f);
            codeTxt.rectTransform.anchorMax = new Vector2(0.84f, 0.982f);
            codeTxt.rectTransform.offsetMin = Vector2.zero;
            codeTxt.rectTransform.offsetMax = Vector2.zero;
            codeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            codeTxt.overflowMode = TextOverflowModes.Overflow;
            codeTxt.raycastTarget = false;

            // Small status pill floating on the wall just above the door (keeps the wooden door clean)
            var badgeBg = UiFactory.CreatePanel("DoorBadgeBg", rootGo.transform,
                new Color(0.10f, 0.13f, 0.20f, 0.88f), roundedSp, false);
            badgeBg.rectTransform.anchorMin = badgeBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            badgeBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            badgeBg.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            badgeBg.rectTransform.sizeDelta = new Vector2(98f, 17f);
            var badgeTxt = UiFactory.CreateText("DoorBadgeText", badgeBg.transform, initialBadge ?? "",
                badgeFont, 9.5f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(badgeTxt.rectTransform, 3f, 0f, 3f, 0f);
            badgeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            badgeTxt.overflowMode = TextOverflowModes.Overflow;
            badgeTxt.raycastTarget = false;
            badgeBg.gameObject.SetActive(!string.IsNullOrEmpty(initialBadge));

            return new DoorUi
            {
                rect = rt,
                image = doorImg,
                highlight = glowImg,
                button = btn,
                codeText = codeTxt,
                badgeText = badgeTxt,
                badgeBg = badgeBg,
                badgeRoot = badgeBg.gameObject
            };
        }

        static Image BuildFallbackDoorVisual(Transform parent, RectTransform rootRt, Vector2 size, Sprite roundedSp)
        {
            var frame = UiFactory.CreatePanel("DoorFrame", parent, new Color(0.90f, 0.86f, 0.74f, 1f), roundedSp, true);
            UiFactory.StretchFill(frame.rectTransform);

            var wood = UiFactory.CreatePanel("WoodLeaf", frame.transform, new Color(0.62f, 0.38f, 0.18f, 1f), roundedSp, false);
            wood.rectTransform.anchorMin = new Vector2(0.12f, 0.02f);
            wood.rectTransform.anchorMax = new Vector2(0.88f, 0.90f);
            wood.rectTransform.offsetMin = Vector2.zero;
            wood.rectTransform.offsetMax = Vector2.zero;

            var glass = UiFactory.CreatePanel("GlassPane", wood.transform, new Color(0.40f, 0.68f, 0.72f, 1f), null, false);
            glass.rectTransform.anchorMin = new Vector2(0.12f, 0.48f);
            glass.rectTransform.anchorMax = new Vector2(0.88f, 0.88f);
            glass.rectTransform.offsetMin = Vector2.zero;
            glass.rectTransform.offsetMax = Vector2.zero;

            var plaque = UiFactory.CreatePanel("BluePlaque", parent, new Color(0.20f, 0.32f, 0.48f, 1f), roundedSp, false);
            plaque.rectTransform.anchorMin = new Vector2(0.22f, 0.895f);
            plaque.rectTransform.anchorMax = new Vector2(0.78f, 0.975f);
            plaque.rectTransform.offsetMin = Vector2.zero;
            plaque.rectTransform.offsetMax = Vector2.zero;

            return frame;
        }

        public static RawImage CreateTiledRaw(
            string name,
            Transform parent,
            Texture2D texture,
            Color tint,
            float tileWidthPx,
            float tileHeightPx,
            bool stretchY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            UiFactory.StretchFill(rt);
            var raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.color = texture != null ? tint : Color.clear;
            raw.raycastTarget = false;
            var fitter = go.AddComponent<HallwayTiledFitter>();
            fitter.Configure(raw, tileWidthPx, tileHeightPx, stretchY);
            return raw;
        }

        public static RectTransform BuildMinimap(
            Transform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            string title,
            int doorCount,
            TMP_FontAsset titleFont,
            Sprite roundedSp,
            out RectTransform playerDot,
            out Image[] doorDots)
        {
            var rootImg = UiFactory.CreatePanel("HallwayMinimap", parent, new Color(0.11f, 0.15f, 0.23f, 0.90f), roundedSp, false);
            var rt = rootImg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var titleTxt = UiFactory.CreateText("MinimapTitle", rt, title, titleFont,
                Mathf.Clamp(size.y * 0.125f, 9f, 11.5f), UiTheme.BannerGold, TextAlignmentOptions.Left, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.98f);
            titleTxt.rectTransform.offsetMin = Vector2.zero;
            titleTxt.rectTransform.offsetMax = Vector2.zero;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            titleTxt.overflowMode = TextOverflowModes.Overflow;

            var mapBg = UiFactory.CreatePanel("MinimapMap", rt, new Color(0.88f, 0.83f, 0.72f, 1f), roundedSp, false);
            mapBg.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            mapBg.rectTransform.anchorMax = new Vector2(0.95f, 0.78f);
            mapBg.rectTransform.offsetMin = Vector2.zero;
            mapBg.rectTransform.offsetMax = Vector2.zero;

            var wallStrip = UiFactory.CreatePanel("MinimapWall", mapBg.transform, new Color(0.55f, 0.20f, 0.26f, 0.88f), null, false);
            wallStrip.rectTransform.anchorMin = new Vector2(0.02f, 0.62f);
            wallStrip.rectTransform.anchorMax = new Vector2(0.98f, 0.76f);
            wallStrip.rectTransform.offsetMin = Vector2.zero;
            wallStrip.rectTransform.offsetMax = Vector2.zero;

            doorDots = new Image[Mathf.Max(0, doorCount)];
            for (int i = 0; i < doorDots.Length; i++)
            {
                float t = doorDots.Length == 1 ? 0.5f : (float)i / (doorDots.Length - 1);
                float x = Mathf.Lerp(0.12f, 0.88f, t);
                var dot = UiFactory.CreatePanel($"MinimapDoor_{i}", mapBg.transform, new Color(0.62f, 0.38f, 0.18f, 1f), null, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(x, 0.69f);
                dot.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, size.x * 0.055f), 5f);
                doorDots[i] = dot;
            }

            var dotImg = UiFactory.CreatePanel("MinimapPlayer", mapBg.transform, new Color(0.16f, 0.56f, 0.86f, 1f), null, false);
            dotImg.rectTransform.anchorMin = dotImg.rectTransform.anchorMax = new Vector2(0.5f, 0.32f);
            dotImg.rectTransform.sizeDelta = new Vector2(8f, 8f);
            playerDot = dotImg.rectTransform;

            return rt;
        }

        public static void UpdateMinimapDot(RectTransform dot, Vector2 playerPos, float minX, float maxX, float minY, float maxY,
            int nearestDoor, Image[] doorDots)
        {
            if (dot != null)
            {
                float nx = Mathf.InverseLerp(minX, maxX, playerPos.x);
                float ny = Mathf.InverseLerp(minY, maxY, playerPos.y);
                dot.anchorMin = dot.anchorMax = new Vector2(Mathf.Lerp(0.12f, 0.88f, nx), Mathf.Lerp(0.16f, 0.58f, ny));
            }
            if (doorDots != null)
            {
                for (int i = 0; i < doorDots.Length; i++)
                {
                    if (doorDots[i] == null) continue;
                    doorDots[i].color = i == nearestDoor
                        ? new Color(0.98f, 0.78f, 0.22f, 1f)
                        : new Color(0.62f, 0.38f, 0.18f, 1f);
                }
            }
        }

        public static void SetBadge(MinigameHallwayKit.DoorUi door, string text, Color bgColor, bool visible = true)
        {
            if (door.rect == null) return;
            if (door.badgeText != null) door.badgeText.text = text ?? "";
            if (door.badgeBg != null) door.badgeBg.color = bgColor;
            if (door.badgeRoot != null) door.badgeRoot.SetActive(visible && !string.IsNullOrEmpty(text));

            // Keep the door highlight directly below the open badge area
            if (door.badgeRoot != null)
            {
                var badgeRt = door.badgeRoot.GetComponent<RectTransform>();
                if (badgeRt != null)
                    badgeRt.anchoredPosition = new Vector2(0f, 6f);
            }
        }
    }

    /// <summary>
    /// Keeps RawImage texture tiling in sync with its current UI rect size (point-filtered 32-bit tiles).
    /// </summary>
    public sealed class HallwayTiledFitter : MonoBehaviour
    {
        RawImage rawImage;
        float tileWidth = 96f;
        float tileHeight = 96f;
        bool stretchY;
        Vector2 lastSize;

        public void Configure(RawImage raw, float tileWidthPx, float tileHeightPx, bool stretchVertically)
        {
            rawImage = raw;
            tileWidth = Mathf.Max(1f, tileWidthPx);
            tileHeight = Mathf.Max(1f, tileHeightPx);
            stretchY = stretchVertically;
            Sync();
        }

        void OnEnable() => Sync();
        void OnRectTransformDimensionsChange() => Sync();
        void LateUpdate() => Sync();

        void Sync()
        {
            if (rawImage == null)
            {
                rawImage = GetComponent<RawImage>();
                if (rawImage == null) return;
            }
            var rt = (RectTransform)transform;
            Vector2 size = rt.rect.size;
            if (size.x <= 0.01f || size.y <= 0.01f) return;
            if ((size - lastSize).sqrMagnitude < 0.01f) return;
            lastSize = size;

            float ux = Mathf.Max(0.01f, size.x / tileWidth);
            float uy = stretchY ? 1f : Mathf.Max(0.01f, size.y / tileHeight);
            rawImage.uvRect = new Rect(0f, 0f, ux, uy);
        }
    }
}
