using System;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.Common
{
    /// <summary>
    /// Shared illustrated classroom kit built from the Chapter 1 KHTN classroom sprites
    /// (cream/maroon tiled wall, cream pan-tile floor, teal-curtain windows, green chalkboard,
    /// wooden lecture podium and wooden-steel desk rows) used by RQ-03 and RQ-05.
    /// </summary>
    public static class MinigameClassroomKit
    {
        const string ResRoot = "Minigames/Classroom/";

        static bool loaded;
        static Texture2D floorTex;
        static Texture2D wallTex;
        static Sprite deskRowSp;
        static Sprite chalkboardSp;
        static Sprite podiumSp;
        static Sprite windowSp;
        static Sprite acUnitSp;
        static Sprite projectorSp;

        public static readonly float[] DeskColumnXs = { -200f, -105f, 105f, 200f };
        public const float DeskWidth = 88f;
        public const float DeskHeight = 52f;

        public static Texture2D FloorTexture { get { EnsureLoaded(); return floorTex; } }
        public static Texture2D WallTexture { get { EnsureLoaded(); return wallTex; } }
        public static Sprite DeskRowSprite { get { EnsureLoaded(); return deskRowSp; } }
        public static Sprite ChalkboardSprite { get { EnsureLoaded(); return chalkboardSp; } }
        public static Sprite PodiumSprite { get { EnsureLoaded(); return podiumSp; } }
        public static Sprite WindowSprite { get { EnsureLoaded(); return windowSp; } }
        public static Sprite AcUnitSprite { get { EnsureLoaded(); return acUnitSp; } }
        public static Sprite ProjectorSprite { get { EnsureLoaded(); return projectorSp; } }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            floorTex = Resources.Load<Texture2D>(ResRoot + "classroom-floor");
            wallTex = Resources.Load<Texture2D>(ResRoot + "classroom-wall");
            deskRowSp = Resources.Load<Sprite>(ResRoot + "classroom-desk-row");
            chalkboardSp = Resources.Load<Sprite>(ResRoot + "classroom-chalkboard");
            podiumSp = Resources.Load<Sprite>(ResRoot + "classroom-podium");
            windowSp = Resources.Load<Sprite>(ResRoot + "classroom-window");
            acUnitSp = Resources.Load<Sprite>(ResRoot + "classroom-ac-unit");
            projectorSp = Resources.Load<Sprite>(ResRoot + "classroom-projector-screen");
        }

        public sealed class Backdrop
        {
            public RectTransform root;
            public RectTransform wallRect;
            public RectTransform floorRect;
            public RectTransform boardRect;
            public RectTransform boardSurface;
            public RectTransform podiumRect;
            public RectTransform teacherLayer;
            public RectTransform deskLayer;
            public RectTransform playerLayer;
            public RectTransform overlayLayer;
        }

        public sealed class ClassroomSeat
        {
            public GameObject root;
            public RectTransform rect;
            public Image deskImage;
            public UiLayeredCharacterAvatar student;
            public int rowIndex;
            public int columnIndex;
            public string displayName;
            public string[] chatLines;
            public int chatCursor;
            /// <summary>Center of the desk in coordinates relative to the classroom bottom-center.</summary>
            public Vector2 centerFromBottomCenter;

            public Vector2 GetRootLocalCenter(float rootHeight)
            {
                return new Vector2(centerFromBottomCenter.x, centerFromBottomCenter.y - rootHeight * 0.5f);
            }
        }

        public static Backdrop BuildBackdrop(Transform parent, string name, Sprite roundedSp)
        {
            var rootGo = new GameObject(name, typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(rootRt);

            // Warm base so no seam ever shows through tiled layers
            var baseImg = UiFactory.CreatePanel("ClassroomBase", rootGo.transform, new Color(0.90f, 0.86f, 0.78f, 1f), null, false);
            UiFactory.StretchFill(baseImg.rectTransform);

            // Cream/maroon tiled north wall (single tile stretched vertically so the maroon stripe sits along the bottom)
            var wallRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomWall", rootGo.transform, WallTexture, Color.white, 96f, 96f, stretchY: true);
            var wallRt = wallRaw.rectTransform;
            wallRt.anchorMin = new Vector2(0f, 0.56f);
            wallRt.anchorMax = Vector2.one;
            wallRt.offsetMin = Vector2.zero;
            wallRt.offsetMax = Vector2.zero;
            if (WallTexture == null)
            {
                wallRaw.color = new Color(0.94f, 0.90f, 0.82f, 1f);
                var stripe = UiFactory.CreatePanel("WallStripe", wallRt, new Color(0.47f, 0.19f, 0.23f, 1f), null, false);
                stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
                stripe.rectTransform.anchorMax = new Vector2(1f, 0.25f);
                stripe.rectTransform.offsetMin = Vector2.zero;
                stripe.rectTransform.offsetMax = Vector2.zero;
            }

            // Ceiling trim
            var topTrim = UiFactory.CreatePanel("CeilingTrim", rootGo.transform, new Color(0.26f, 0.19f, 0.14f, 0.95f), null, false);
            topTrim.rectTransform.anchorMin = new Vector2(0f, 0.985f);
            topTrim.rectTransform.anchorMax = Vector2.one;
            topTrim.rectTransform.offsetMin = Vector2.zero;
            topTrim.rectTransform.offsetMax = Vector2.zero;

            // Cream pan-tile classroom floor (2x2 tiles repeat)
            var floorRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomFloor", rootGo.transform, FloorTexture, Color.white, 88f, 88f, stretchY: false);
            var floorRt = floorRaw.rectTransform;
            floorRt.anchorMin = Vector2.zero;
            floorRt.anchorMax = new Vector2(1f, 0.565f);
            floorRt.offsetMin = Vector2.zero;
            floorRt.offsetMax = Vector2.zero;
            if (FloorTexture == null)
                floorRaw.color = new Color(0.86f, 0.81f, 0.70f, 1f);

            // Cream baseboard + dark trim between wall and floor
            var baseboard = UiFactory.CreatePanel("BaseboardTrim", rootGo.transform, new Color(0.33f, 0.20f, 0.12f, 0.95f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.554f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.575f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;
            var baseboardHi = UiFactory.CreatePanel("BaseboardCream", rootGo.transform, new Color(0.92f, 0.87f, 0.76f, 0.9f), null, false);
            baseboardHi.rectTransform.anchorMin = new Vector2(0f, 0.575f);
            baseboardHi.rectTransform.anchorMax = new Vector2(1f, 0.584f);
            baseboardHi.rectTransform.offsetMin = Vector2.zero;
            baseboardHi.rectTransform.offsetMax = Vector2.zero;

            // Four teal-curtained windows flanking the chalkboard (two each side, like B204)
            float[] winX = { 0.11f, 0.22f, 0.78f, 0.89f };
            for (int i = 0; i < winX.Length; i++)
                CreateSpritePanel(rootGo.transform, $"ClassroomWindow_{i}", WindowSprite, new Color(0.55f, 0.78f, 0.86f, 1f),
                    new Vector2(winX[i], 0.75f), new Vector2(54f, 46f));

            // Wall AC unit (top-left of board) and pulled-down projector screen (top-right of board)
            CreateSpritePanel(rootGo.transform, "WallACUnit", AcUnitSprite, new Color(0.86f, 0.88f, 0.90f, 1f),
                new Vector2(0.35f, 0.97f), new Vector2(54f, 23f));
            CreateSpritePanel(rootGo.transform, "ProjectorScreen", ProjectorSprite, new Color(0.88f, 0.90f, 0.92f, 1f),
                new Vector2(0.65f, 0.97f), new Vector2(70f, 31f));

            // Green chalkboard with silver frame (centered on the front wall)
            var boardImg = UiFactory.CreatePanel("ClassroomChalkboard", rootGo.transform,
                ChalkboardSprite != null ? Color.white : new Color(0.11f, 0.32f, 0.22f, 1f),
                ChalkboardSprite, false);
            var boardRt = boardImg.rectTransform;
            boardRt.anchorMin = boardRt.anchorMax = new Vector2(0.5f, 0.785f);
            boardRt.pivot = new Vector2(0.5f, 0.5f);
            boardRt.anchoredPosition = Vector2.zero;
            boardRt.sizeDelta = new Vector2(320f, 137f);
            if (ChalkboardSprite != null) boardImg.preserveAspect = true;

            // Content surface inside the board frame (leaves room for frame + chalk tray)
            var boardSurfaceGo = new GameObject("ChalkboardTextArea", typeof(RectTransform));
            boardSurfaceGo.transform.SetParent(boardRt, false);
            var boardSurfaceRt = boardSurfaceGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(boardSurfaceRt, 20f, 20f, 20f, 15f);

            // Wooden lecture podium in front of the chalkboard
            var podiumImg = CreateSpritePanel(rootGo.transform, "LecturePodium", PodiumSprite, new Color(0.55f, 0.36f, 0.20f, 1f),
                new Vector2(0.5f, 0.575f), new Vector2(150f, 37.5f));
            var podiumRt = podiumImg.rectTransform;

            // Ordered actor layers: teacher stands in front of wall/podium, desks draw over teacher,
            // the walking player draws over desks, and UI overlays sit on top of everything.
            var teacherLayer = CreateFullLayer("TeacherLayer", rootGo.transform);
            var deskLayer = CreateFullLayer("DeskLayer", rootGo.transform);
            var playerLayer = CreateFullLayer("PlayerLayer", rootGo.transform);
            var overlayLayer = CreateFullLayer("OverlayLayer", rootGo.transform);

            return new Backdrop
            {
                root = rootRt,
                wallRect = wallRt,
                floorRect = floorRt,
                boardRect = boardRt,
                boardSurface = boardSurfaceRt,
                podiumRect = podiumRt,
                teacherLayer = teacherLayer,
                deskLayer = deskLayer,
                playerLayer = playerLayer,
                overlayLayer = overlayLayer
            };
        }

        static Image CreateSpritePanel(Transform parent, string name, Sprite sprite, Color fallback,
            Vector2 anchor, Vector2 size)
        {
            var img = UiFactory.CreatePanel(name, parent, sprite != null ? Color.white : fallback, sprite, false);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            if (sprite != null) img.preserveAspect = true;
            return img;
        }

        static RectTransform CreateFullLayer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            UiFactory.StretchFill(rt);
            return rt;
        }

        /// <summary>Creates a row container positioned from the bottom-center of the classroom root.</summary>
        public static RectTransform CreateRowRoot(Transform deskLayer, string name, float bottomOffsetFromRootBottom)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(deskLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, bottomOffsetFromRootBottom);
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// Creates a wooden-steel desk with a seated classmate tucked behind it. The student avatar is created
        /// first and the desk sprite second so the desktop hides the lower body (accurate seated layering).
        /// </summary>
        public static ClassroomSeat CreateSeat(
            Transform rowRoot,
            string name,
            float xCenter,
            float deskBottomOffsetFromRootBottom,
            int rowIndex,
            int columnIndex,
            Vector2 deskSize,
            Vector2 avatarSize,
            float studentBottomOffset,
            Sprite shadowSprite = null)
        {
            var seatGo = new GameObject(name, typeof(RectTransform));
            seatGo.transform.SetParent(rowRoot, false);
            var seatRt = seatGo.GetComponent<RectTransform>();
            seatRt.anchorMin = seatRt.anchorMax = new Vector2(0f, 0f);
            seatRt.pivot = new Vector2(0.5f, 0f);
            seatRt.anchoredPosition = new Vector2(xCenter, 0f);
            seatRt.sizeDelta = deskSize;

            // Seated student behind the desk (kept for legacy profile/chat bindings; replaced visually by seated-pose NPC sprite!)
            var avatar = UiLayeredCharacterAvatar.Create(seatRt, name + "_Student", avatarSize, shadowSprite);
            var avatarRt = avatar.GetComponent<RectTransform>();
            avatarRt.anchorMin = avatarRt.anchorMax = new Vector2(0.5f, 0f);
            avatarRt.pivot = new Vector2(0.5f, 0f);
            avatarRt.anchoredPosition = new Vector2(0f, studentBottomOffset);

            // Desk-row sprite drawn in middle
            var deskImg = UiFactory.CreatePanel("DeskSprite", seatRt,
                DeskRowSprite != null ? Color.white : new Color(0.66f, 0.45f, 0.24f, 1f),
                DeskRowSprite, false);
            UiFactory.StretchFill(deskImg.rectTransform);
            if (DeskRowSprite != null) deskImg.preserveAspect = true;

            // Real straight rear-facing desk + seated student sprite (matching Reference Image 1!)
            int variant = (rowIndex * 4 + columnIndex) % 9;
            var rearSeatedDeskSp = Resources.Load<Sprite>($"Minigames/Classroom/SeatedRearDesks/rear_desk_npc_{variant}");
            if (rearSeatedDeskSp != null)
            {
                foreach (var im in avatar.GetComponentsInChildren<Image>(true)) im.enabled = false;
                deskImg.sprite = rearSeatedDeskSp;
                deskImg.preserveAspect = true;
            }

            return new ClassroomSeat
            {
                root = seatGo,
                rect = seatRt,
                deskImage = deskImg,
                student = avatar,
                rowIndex = rowIndex,
                columnIndex = columnIndex,
                centerFromBottomCenter = new Vector2(xCenter, deskBottomOffsetFromRootBottom + deskSize.y * 0.5f)
            };
        }

        /// <summary>Adds an invisible click target over a desk so the player can click a nearby classmate.</summary>
        public static Button AddSeatClickTarget(ClassroomSeat seat, Action onClick)
        {
            if (seat == null || seat.rect == null) return null;
            var hit = UiFactory.CreatePanel("SeatClickArea", seat.rect, new Color(0f, 0f, 0f, 0f), null, true);
            UiFactory.StretchFill(hit.rectTransform, -4f, -2f, -4f, -2f);
            var btn = hit.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>
        /// Lays out up to <paramref name="activeCount"/> desk rows from the front wall backwards.
        /// Row index 0 is the front row (highest on screen, closest to the chalkboard); later rows
        /// sit lower and are drawn later so they naturally occlude the row behind/in front correctly.
        /// </summary>
        public static void LayoutDeskRows(
            System.Collections.Generic.IList<RectTransform> rowRoots,
            int activeCount,
            float topLimitFromRootBottom,
            float deskHeight,
            float gap)
        {
            if (rowRoots == null) return;
            int active = Mathf.Clamp(activeCount, 0, rowRoots.Count);
            float stride = deskHeight + gap;
            for (int i = 0; i < rowRoots.Count; i++)
            {
                var row = rowRoots[i];
                if (row == null) continue;
                bool show = i < active;
                row.gameObject.SetActive(show);
                if (!show) continue;
                float bottomOffset = topLimitFromRootBottom - deskHeight - i * stride;
                row.anchoredPosition = new Vector2(0f, bottomOffset);
            }
        }

        /// <summary>
        /// Keeps the seat's stored center in sync after the parent row root is repositioned.
        /// </summary>
        public static void RefreshSeatCenter(ClassroomSeat seat, float rowBottomOffset)
        {
            if (seat == null || seat.rect == null) return;
            seat.centerFromBottomCenter = new Vector2(seat.rect.anchoredPosition.x, rowBottomOffset + seat.rect.sizeDelta.y * 0.5f);
        }

        public static Vector2 GetSeatLocalCenter(ClassroomSeat seat, float rootHeight)
        {
            if (seat == null || seat.rect == null) return Vector2.zero;
            float rowBottom = seat.centerFromBottomCenter.y - seat.rect.sizeDelta.y * 0.5f;
            var rowRt = seat.rect.parent as RectTransform;
            if (rowRt != null && Mathf.Approximately(rowRt.anchorMin.y, 0f) && Mathf.Approximately(rowRt.anchorMax.y, 0f))
                rowBottom = rowRt.anchoredPosition.y;
            return new Vector2(seat.rect.anchoredPosition.x, rowBottom + seat.rect.sizeDelta.y * 0.5f - rootHeight * 0.5f);
        }

        /// <summary>
        /// Finds the closest active seated classmate to the player. Coordinates are local to the
        /// classroom root (origin at the root center). Reads the live row position so rows that are
        /// laid out dynamically for a room still report accurate positions.
        /// </summary>
        public static ClassroomSeat FindNearestSeat(
            System.Collections.Generic.List<ClassroomSeat> seats,
            Vector2 playerRootLocalPos,
            float rootHeight,
            float maxDistance,
            bool skipInactive = true)
        {
            ClassroomSeat best = null;
            float bestDist = maxDistance;
            if (seats == null) return null;
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat == null || seat.student == null || seat.rect == null) continue;
                if (skipInactive && (seat.root == null || !seat.root.activeInHierarchy)) continue;

                bool rowVisible = true;
                if (skipInactive && seat.rect.parent != null && !seat.rect.parent.gameObject.activeInHierarchy)
                    rowVisible = false;
                if (!rowVisible) continue;

                var seatCenter = GetSeatLocalCenter(seat, rootHeight);
                float d = Vector2.Distance(playerRootLocalPos, seatCenter);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = seat;
                }
            }
            return best;
        }

        public static string TalkToSeat(ClassroomSeat seat, TMP_FontAsset font, Color bubbleColor, float duration = 2.8f)
        {
            if (seat == null || seat.student == null) return "";
            if (seat.chatLines == null || seat.chatLines.Length == 0) return "";
            string line = seat.chatLines[seat.chatCursor % seat.chatLines.Length];
            seat.chatCursor++;
            seat.student.ShowSpeechTag(line, font, bubbleColor, duration);
            return line;
        }
    }

    /// <summary>Gently cycles the 4 seated study frames for classroom NPCs in RQ-03 / RQ-05.</summary>
    public sealed class SeatedClassroomNpcAnimator : MonoBehaviour
    {
        Image target;
        Sprite[] frames;
        float phaseOffset;

        public void Init(Image img, int npcVariant, int seatSeed)
        {
            target = img;
            phaseOffset = seatSeed * 1.37f;
            frames = new Sprite[4];
            for (int f = 0; f < 4; f++)
                frames[f] = Resources.Load<Sprite>($"Minigames/Classroom/SeatedNpcs/npc{npcVariant}_{f}");
        }

        void Update()
        {
            if (target == null || frames == null) return;
            int idx = Mathf.FloorToInt(Time.unscaledTime * 0.85f + phaseOffset) % 4;
            if (frames[idx] != null) target.sprite = frames[idx];
        }
    }
}
