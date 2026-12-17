using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Story
{
    public enum VinBusRideDirection
    {
        DormToCampus = 0,
        CampusToDorm = 1
    }

    /// <summary>
    /// ~7 second skippable VinBus 08 ride through Làng Đại học, played on every bus trip between
    /// Xóm trọ and KHTN CS2. Side-scrolling 32-bit Hi-Bit parallax on a screen-space overlay:
    /// sky → clouds → far skyline → landmark row (Nhà Văn hóa SV, ĐH KHXH&NV, ĐH Bách khoa, ĐH CNTT)
    /// → roadside trees → sidewalk → road, with the VinBus driving right. The trip ends in front of
    /// the KHTN gate (to campus) or the row of boarding houses (to the dorm), then hands control back
    /// to the caller, which loads the destination scene.
    /// </summary>
    public sealed class VinBusRideCutscene : MonoBehaviour
    {
        public const float DurationSeconds = 7f;
        const float FadeInSeconds = 0.35f;
        const float CruiseUntil = 4.8f;
        const float ArriveAt = 6.2f;
        const float FadeOutStart = 6.4f;
        const float SkipFadeSeconds = 0.25f;

        // Native pixel art is drawn at 2 canvas units per pixel (canvas reference 1440x900).
        const float PixelScale = 2f;
        const float GroundSpeed = 640f;      // native px / second for road, sidewalk, trees
        const float LandmarkParallax = 0.55f;
        const float SkylineParallax = 0.22f;
        const float CloudParallax = 0.06f;
        const float LetterboxHeight = 50f;

        static readonly float[] LandmarkPassTimes = { 0.65f, 1.6f, 2.55f, 3.5f };

        public static VinBusRideCutscene Active { get; private set; }
        public static bool IsPlaying => Active != null && !Active.finished;

        /// <summary>Test hook: when set, the overlay renders through this camera (snapshots/verifiers).</summary>
        public static Camera RenderCameraOverride { get; set; }

        /// <summary>Test hook: forces the sky/tint shift instead of reading the current save slot.</summary>
        public static DayShiftId? ShiftOverride { get; set; }

        public VinBusRideDirection Direction => direction;
        public IReadOnlyList<string> LandmarkCaptions => landmarkCaptions;
        public string DestinationCaption => destinationCaption;
        public float Elapsed => elapsed;
        public bool IsSkipping => skipping;

        VinBusRideDirection direction;
        Action onFinished;
        VinBusRideArtSet art;
        TMP_FontAsset font;

        RectTransform stage;
        CanvasGroup fadeGroup;
        Image fadeCurtain;
        TextMeshProUGUI captionText;
        Image captionBack;
        RectTransform busRoot;
        RectTransform busBody;
        RectTransform wheelRear;
        RectTransform wheelFront;

        readonly List<TileStrip> strips = new List<TileStrip>();
        readonly List<Landmark> landmarks = new List<Landmark>();
        readonly List<string> landmarkCaptions = new List<string>();
        string destinationCaption;

        float elapsed;
        float stageWidthNative;
        float lastTraveled;
        bool skipping;
        float skipStartedAt;
        bool finished;

        sealed class TileStrip
        {
            public readonly List<RectTransform> tiles = new List<RectTransform>();
            public float periodNative;
            public float parallax;
        }

        sealed class Landmark
        {
            public RectTransform rt;
            public float worldCenterNative;
            public float widthNative;
            public string caption;
            public float passTime;
        }

        /// <summary>
        /// Starts the ride. Returns false (and calls <paramref name="finishedCallback"/> immediately)
        /// when the art set is missing, so a bus trip can never get stuck on a broken cutscene.
        /// </summary>
        public static bool Play(VinBusRideDirection rideDirection, TMP_FontAsset captionFont, Action finishedCallback)
        {
            if (IsPlaying) return false;

            var artSet = VinBusRideArtSet.Load();
            if (artSet == null || !artSet.IsComplete)
            {
                Debug.LogWarning("[VinBusRideCutscene] Missing VinBusRideArt set; skipping the ride cutscene.");
                finishedCallback?.Invoke();
                return false;
            }

            var go = new GameObject("VinBusRideCutscene");
            var cutscene = go.AddComponent<VinBusRideCutscene>();
            cutscene.Begin(rideDirection, artSet, captionFont, finishedCallback);
            return true;
        }

        public void Skip()
        {
            if (finished || skipping) return;
            skipping = true;
            skipStartedAt = elapsed;
        }

        void Begin(VinBusRideDirection rideDirection, VinBusRideArtSet artSet, TMP_FontAsset captionFont, Action finishedCallback)
        {
            Active = this;
            direction = rideDirection;
            art = artSet;
            font = captionFont != null ? captionFont : TMP_Settings.defaultFontAsset;
            onFinished = finishedCallback;

            InputContextManager.SetContext(InputContext.Cutscene);
            BuildVisual();
            Tick(0f);
        }

        void Update()
        {
            if (finished) return;

            if (!skipping && elapsed > 0.1f &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape) ||
                 Input.GetMouseButtonDown(0)))
            {
                Skip();
            }

            elapsed += Time.unscaledDeltaTime;
            Tick(elapsed);
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (!finished && InputContextManager.Current == InputContext.Cutscene)
                InputContextManager.ResetToExploration();
        }

        /// <summary>Test hook: advances the timeline deterministically.</summary>
        public void AdvanceForTesting(float seconds)
        {
            float step = 1f / 30f;
            for (float t = 0f; t < seconds && !finished; t += step)
            {
                elapsed += step;
                Tick(elapsed);
            }
        }

        void Tick(float t)
        {
            float traveled = Traveled(Mathf.Min(t, ArriveAt));
            float delta = traveled - lastTraveled;
            lastTraveled = traveled;

            foreach (var strip in strips) LayoutStrip(strip, traveled);
            foreach (var lm in landmarks) PlaceAtWorld(lm.rt, lm.worldCenterNative, traveled * LandmarkParallax);

            if (wheelRear != null && wheelFront != null && delta > 0f)
            {
                float radiusNative = 14f;
                float degrees = delta / radiusNative * Mathf.Rad2Deg;
                wheelRear.Rotate(0f, 0f, -degrees);
                wheelFront.Rotate(0f, 0f, -degrees);
            }

            if (busBody != null)
            {
                float bob = t < ArriveAt && Mathf.Repeat(t * 9f, 1f) < 0.5f ? PixelScale : 0f;
                busBody.anchoredPosition = new Vector2(0f, bob);
            }

            UpdateCaption(t);
            UpdateFade(t);
        }

        static float Traveled(float t)
        {
            if (t <= CruiseUntil) return GroundSpeed * t;
            float decel = ArriveAt - CruiseUntil;
            float u = Mathf.Min(t - CruiseUntil, decel);
            return GroundSpeed * CruiseUntil + GroundSpeed * u - GroundSpeed * u * u / (2f * decel);
        }

        void UpdateFade(float t)
        {
            float alpha;
            if (skipping)
            {
                alpha = Mathf.Clamp01((t - skipStartedAt) / SkipFadeSeconds);
                if (t - skipStartedAt >= SkipFadeSeconds) Finish();
            }
            else if (t < FadeInSeconds)
            {
                alpha = 1f - t / FadeInSeconds;
            }
            else if (t >= FadeOutStart)
            {
                alpha = Mathf.Clamp01((t - FadeOutStart) / (DurationSeconds - FadeOutStart));
                if (t >= DurationSeconds) Finish();
            }
            else
            {
                alpha = 0f;
            }

            if (fadeCurtain != null) fadeCurtain.color = new Color(0f, 0f, 0f, alpha);
        }

        void UpdateCaption(float t)
        {
            string text = "";
            foreach (var lm in landmarks)
            {
                if (lm.caption == null) continue;
                if (Mathf.Abs(t - lm.passTime) <= 0.45f) { text = lm.caption; break; }
            }
            if (string.IsNullOrEmpty(text) && t >= CruiseUntil) text = destinationCaption;

            if (captionText != null && captionText.text != text) captionText.text = text;
            if (captionBack != null) captionBack.enabled = !string.IsNullOrEmpty(text);
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            if (Active == this) Active = null;
            if (InputContextManager.Current == InputContext.Cutscene)
                InputContextManager.ResetToExploration();

            var cb = onFinished;
            onFinished = null;
            cb?.Invoke();

            // When the callback loads a scene, this overlay is destroyed with it; otherwise clean up.
            Destroy(gameObject, 1f);
        }

        // ------------------------------------------------------------------ visual construction

        void BuildVisual()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            if (RenderCameraOverride != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = RenderCameraOverride;
                canvas.planeDistance = 5f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            canvas.sortingOrder = 32100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var esGo = new GameObject("VinBusRideEventSystem");
                esGo.transform.SetParent(transform, false);
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            var root = UiFactory.CreateRect("Root", transform);
            UiFactory.StretchFill(root);
            Canvas.ForceUpdateCanvases();
            float canvasWidth = ((RectTransform)transform).rect.width;
            if (canvasWidth < 100f) canvasWidth = 1440f;
            stageWidthNative = canvasWidth / PixelScale;

            var shift = ShiftOverride
                ?? (Application.isPlaying && GameSession.Instance != null && GameSession.Instance.CurrentSlot != null
                    ? GameSession.Instance.CurrentSlot.CurrentShift
                    : DayShiftId.Morning);
            Color tint = shift == DayShiftId.Night ? new Color(0.62f, 0.60f, 0.80f, 1f)
                : shift == DayShiftId.Afternoon ? new Color(1f, 0.94f, 0.86f, 1f)
                : Color.white;

            BuildSky(root, shift);

            stage = UiFactory.CreateRect("Stage", root);
            stage.anchorMin = new Vector2(0f, 0f);
            stage.anchorMax = new Vector2(1f, 1f);
            stage.offsetMin = new Vector2(0f, LetterboxHeight);
            stage.offsetMax = new Vector2(0f, -LetterboxHeight);

            AddStrip("Clouds", art.clouds, 270f, CloudParallax, 80f, new Color(1f, 1f, 1f, 0.92f) * tint);
            AddStrip("Skyline", art.skyline, 86f, SkylineParallax, 0f, new Color(0.86f, 0.92f, 0.98f, 1f) * tint);

            BuildLandmarks(tint);

            AddStrip("RoadsideTrees", art.roadsideTrees, 108f, 1f, 40f, tint);
            AddStrip("Sidewalk", art.sidewalk, 90f, 1f, 0f, tint);
            AddStrip("Road", art.road, 0f, 1f, 0f, tint);

            BuildBus(tint);
            BuildLetterboxAndCaptions(root);
        }

        void BuildSky(RectTransform root, DayShiftId shift)
        {
            Color top, bottom;
            switch (shift)
            {
                case DayShiftId.Night:
                    top = Hex("1E2147"); bottom = Hex("C77B5E"); break;
                case DayShiftId.Afternoon:
                    top = Hex("6AA6D8"); bottom = Hex("F4D9A8"); break;
                default:
                    top = Hex("5FA8E0"); bottom = Hex("CFE8F5"); break;
            }

            const int bands = 8;
            for (int i = 0; i < bands; i++)
            {
                var band = CreateImage("SkyBand" + i, root, Color.Lerp(top, bottom, i / (float)(bands - 1)));
                var rt = band.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f - (i + 1) / (float)bands);
                rt.anchorMax = new Vector2(1f, 1f - i / (float)bands);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        void AddStrip(string name, Sprite sprite, float bottomNative, float parallax, float gapNative, Color color)
        {
            var strip = new TileStrip { parallax = parallax };
            float w = sprite.rect.width;
            strip.periodNative = w + gapNative;
            int count = Mathf.CeilToInt(stageWidthNative / strip.periodNative) + 2;

            var container = UiFactory.CreateRect(name, stage);
            container.anchorMin = Vector2.zero;
            container.anchorMax = new Vector2(1f, 0f);
            container.pivot = Vector2.zero;
            container.anchoredPosition = new Vector2(0f, bottomNative * PixelScale);
            container.sizeDelta = new Vector2(0f, sprite.rect.height * PixelScale);

            for (int i = 0; i < count; i++)
            {
                var img = CreateImage(name + "_" + i, container, color);
                img.sprite = sprite;
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
                rt.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * PixelScale;
                strip.tiles.Add(rt);
            }
            strips.Add(strip);
        }

        void LayoutStrip(TileStrip strip, float traveled)
        {
            float offset = Mathf.Repeat(traveled * strip.parallax, strip.periodNative);
            for (int i = 0; i < strip.tiles.Count; i++)
            {
                float x = i * strip.periodNative - offset;
                strip.tiles[i].anchoredPosition = new Vector2(Mathf.Round(x) * PixelScale, 0f);
            }
        }

        void BuildLandmarks(Color tint)
        {
            var row = UiFactory.CreateRect("Landmarks", stage);
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = Vector2.zero;
            row.anchoredPosition = new Vector2(0f, 94f * PixelScale);
            row.sizeDelta = new Vector2(0f, 300f * PixelScale);

            var order = new List<(Sprite sprite, string caption)>
            {
                (art.nhaVanHoaSinhVien, "Nhà Văn hóa Sinh viên"),
                (art.dhNhanVan, "ĐH Khoa học Xã hội & Nhân văn"),
                (art.dhBachKhoa, "ĐH Bách khoa"),
                (art.dhUit, "ĐH Công nghệ Thông tin")
            };
            if (direction == VinBusRideDirection.CampusToDorm) order.Reverse();

            // Each landmark centre crosses the middle of the screen at its pass time.
            for (int i = 0; i < order.Count; i++)
            {
                float passTime = LandmarkPassTimes[i];
                float center = Traveled(passTime) * LandmarkParallax + stageWidthNative * 0.5f;
                var rt = CreateSpriteRect("Landmark_" + i, row, order[i].sprite, tint);
                landmarks.Add(new Landmark
                {
                    rt = rt,
                    worldCenterNative = center,
                    widthNative = order[i].sprite.rect.width,
                    caption = order[i].caption,
                    passTime = passTime
                });
                landmarkCaptions.Add(order[i].caption);
            }

            // Destination stops near the middle of the screen once the bus has braked.
            float finalShift = Traveled(ArriveAt) * LandmarkParallax;
            if (direction == VinBusRideDirection.DormToCampus)
            {
                destinationCaption = "Đến KHTN Cơ sở 2";
                var gate = CreateSpriteRect("Destination_KHTNGate", row, art.campusGate, tint);
                float center = finalShift + stageWidthNative * 0.5f + art.campusGate.rect.width * 0.18f;
                landmarks.Add(new Landmark { rt = gate, worldCenterNative = center, widthNative = art.campusGate.rect.width, passTime = ArriveAt });
            }
            else
            {
                destinationCaption = "Về Xóm trọ Làng Đại học";
                var houses = UiFactory.CreateRect("Destination_DormRow", row);
                houses.anchorMin = Vector2.zero;
                houses.anchorMax = Vector2.zero;
                houses.pivot = new Vector2(0.5f, 0f);
                float houseW = art.dormHouse.rect.width;
                float gap = 6f;
                float rowW = houseW * 3f + gap * 2f;
                houses.sizeDelta = new Vector2(rowW, art.dormHouse.rect.height) * PixelScale;
                for (int i = 0; i < 3; i++)
                {
                    var h = CreateSpriteRect("DormHouse_" + i, houses, art.dormHouse, tint);
                    h.pivot = Vector2.zero;
                    h.anchoredPosition = new Vector2(i * (houseW + gap) * PixelScale, 0f);
                }
                float center = finalShift + stageWidthNative * 0.55f;
                landmarks.Add(new Landmark { rt = houses, worldCenterNative = center, widthNative = rowW, passTime = ArriveAt });
            }
        }

        void PlaceAtWorld(RectTransform rt, float worldCenterNative, float shiftNative)
        {
            rt.anchoredPosition = new Vector2(Mathf.Round(worldCenterNative - shiftNative) * PixelScale, 0f);
        }

        void BuildBus(Color tint)
        {
            busRoot = UiFactory.CreateRect("VinBus08", stage);
            busRoot.anchorMin = Vector2.zero;
            busRoot.anchorMax = Vector2.zero;
            busRoot.pivot = new Vector2(0.5f, 0f);
            float bodyW = art.busBody.rect.width;
            float bodyH = art.busBody.rect.height;
            busRoot.sizeDelta = new Vector2(bodyW, bodyH) * PixelScale;
            busRoot.anchoredPosition = new Vector2(Mathf.Round(stageWidthNative * 0.40f) * PixelScale, 16f * PixelScale);

            var shadow = CreateImage("ContactShadow", busRoot, new Color(0f, 0f, 0f, 0.28f));
            var shRt = shadow.rectTransform;
            shRt.anchorMin = shRt.anchorMax = new Vector2(0.5f, 0f);
            shRt.pivot = new Vector2(0.5f, 0.5f);
            shRt.sizeDelta = new Vector2(bodyW * 0.92f, 8f) * PixelScale;
            shRt.anchoredPosition = new Vector2(0f, 2f * PixelScale);

            busBody = CreateSpriteRect("Body", busRoot, art.busBody, tint);
            busBody.pivot = Vector2.zero;
            busBody.anchorMin = busBody.anchorMax = Vector2.zero;

            // Axle centres on the 237x112 body: (59,95) and (162,95) from the top-left.
            wheelRear = CreateWheel("Wheel_Rear", busRoot, new Vector2(59f, bodyH - 95f), tint);
            wheelFront = CreateWheel("Wheel_Front", busRoot, new Vector2(162f, bodyH - 95f), tint);
        }

        RectTransform CreateWheel(string name, RectTransform parent, Vector2 axleNative, Color tint)
        {
            var rt = CreateSpriteRect(name, parent, art.busWheel, tint);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = axleNative * PixelScale;
            return rt;
        }

        void BuildLetterboxAndCaptions(RectTransform root)
        {
            var top = CreateImage("LetterboxTop", root, Color.black);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, LetterboxHeight);

            var bottom = CreateImage("LetterboxBottom", root, Color.black);
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.sizeDelta = new Vector2(0f, LetterboxHeight);

            string route = direction == VinBusRideDirection.DormToCampus
                ? "VinBus 08 · Xóm trọ → KHTN Cơ sở 2"
                : "VinBus 08 · KHTN Cơ sở 2 → Xóm trọ";
            var header = UiFactory.CreateText("RouteLabel", top.rectTransform, route, font, 20f,
                new Color(0.94f, 0.91f, 0.84f, 1f), TextAlignmentOptions.MidlineLeft);
            header.rectTransform.anchorMin = Vector2.zero;
            header.rectTransform.anchorMax = Vector2.one;
            header.rectTransform.offsetMin = new Vector2(32f, 0f);
            header.rectTransform.offsetMax = new Vector2(-32f, 0f);

            var hint = UiFactory.CreateText("SkipHint", bottom.rectTransform, "Space / Click để bỏ qua", font, 17f,
                new Color(0.94f, 0.91f, 0.84f, 0.75f), TextAlignmentOptions.MidlineRight);
            hint.rectTransform.anchorMin = Vector2.zero;
            hint.rectTransform.anchorMax = Vector2.one;
            hint.rectTransform.offsetMin = new Vector2(32f, 0f);
            hint.rectTransform.offsetMax = new Vector2(-32f, 0f);

            captionBack = CreateImage("CaptionBack", root, new Color(0.08f, 0.07f, 0.06f, 0.62f));
            var cbRt = captionBack.rectTransform;
            cbRt.anchorMin = cbRt.anchorMax = new Vector2(0.5f, 1f);
            cbRt.pivot = new Vector2(0.5f, 1f);
            cbRt.anchoredPosition = new Vector2(0f, -(LetterboxHeight + 22f));
            cbRt.sizeDelta = new Vector2(560f, 56f);

            captionText = UiFactory.CreateText("Caption", cbRt, "", font, 28f,
                new Color(1f, 0.90f, 0.62f, 1f), TextAlignmentOptions.Center);
            captionText.fontStyle = FontStyles.Bold;
            UiFactory.StretchFill(captionText.rectTransform);

            fadeCurtain = CreateImage("FadeCurtain", root, Color.black);
            UiFactory.StretchFill(fadeCurtain.rectTransform);

            // Whole-screen click target for skipping (sits under the fade so clicks always register).
            var clickCatcher = CreateImage("SkipClickArea", root, new Color(0f, 0f, 0f, 0f));
            clickCatcher.raycastTarget = true;
            UiFactory.StretchFill(clickCatcher.rectTransform);
            var btn = clickCatcher.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(Skip);
        }

        RectTransform CreateSpriteRect(string name, RectTransform parent, Sprite sprite, Color tint)
        {
            var img = CreateImage(name, parent, tint);
            img.sprite = sprite;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * PixelScale;
            return rt;
        }

        static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
