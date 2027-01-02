using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Transport
{
    /// <summary>
    /// Reusable 2-way 2D Parallax Cutscene for riding Anh Tý's Xanh SM electric scooter:
    /// - BusTerminalToDorm: Early morning Saigon -> Thu Duc (left -> right, player holds styrofoam box).
    /// - DormToBusTerminal: Pre-Tet golden sunset Thu Duc -> Bus Terminal (right -> left, player holds suitcase).
    /// Synchronizes 100% with the player's actual 160x160 HairLayer + OutfitLayer riding animation!
    /// </summary>
    public sealed class XanhSmCutscenePlayer : MonoBehaviour
    {
        public static readonly Vector3 StageOrigin = new Vector3(-420f, 0f, 0f);
        const float CutsceneDurationSeconds = 13.5f;

        [Header("Stage References")]
        [SerializeField] GameObject stageRoot;
        [SerializeField] Camera cutsceneCamera;
        [SerializeField] Transform skyA, skyB;
        [SerializeField] SpriteRenderer skySrA, skySrB;
        [SerializeField] Transform midA, midB;
        [SerializeField] SpriteRenderer midSrA, midSrB;
        [SerializeField] Transform roadA, roadB;
        [SerializeField] SpriteRenderer roadSrA, roadSrB;
        [SerializeField] float skyWidth = 24f;
        [SerializeField] float midWidth = 24f;
        [SerializeField] float roadWidth = 14f;

        [Header("Mode Sprites")]
        [SerializeField] Sprite skyMorningSp, midMorningSp, roadMorningSp;
        [SerializeField] Sprite skySunsetSp, midSunsetSp, roadSunsetSp;

        [Header("Hero Bike & Riders Rig")]
        [SerializeField] Transform heroRigRoot;
        [SerializeField] Transform chassisRoot;
        [SerializeField] Transform rearWheel;
        [SerializeField] Transform frontWheel;
        [SerializeField] SpriteRenderer driverSr;
        [SerializeField] Sprite driverRide0;
        [SerializeField] Sprite driverRide1;
        [SerializeField] LayeredCharacterVisual passengerVisual;
        [SerializeField] CharacterAppearanceCatalog catalog;
        [SerializeField] GameObject luggageBoxObj;
        [SerializeField] GameObject luggageSuitcaseObj;
        [SerializeField] Transform thoughtBubbleRoot;
        [SerializeField] SpriteRenderer thoughtBubbleBgSr;
        [SerializeField] TextMeshPro thoughtBubbleTmp;
        [SerializeField] AutoSizeSpeechBubble2D thoughtBubbleAuto;

        [Header("Cutscene HUD")]
        [SerializeField] GameObject hudRoot;
        [SerializeField] TextMeshProUGUI routeTitleText;
        [SerializeField] TextMeshProUGUI timerText;
        [SerializeField] Image progressFillImg;
        [SerializeField] Button skipButton;
        [SerializeField] Image fadeCurtainImg;

        XanhSmRideMode activeMode;
        string destinationScene;
        Action onCompletedOverride;
        bool isPlaying;
        bool isFadingOut;
        int playStartFrame = -1;
        float elapsed;
        float fadeAlpha;
        float rideAnimTimer;
        int rideFrame;
        int lastBeatIdx = -1;
        string[] rideBeats;

        Vector3 savedCameraPos;
        float savedCameraOrtho;
        Color savedCameraBg;
        bool savedCameraValid;
        PixelSnapCamera2D savedPixelSnap;
        bool savedPixelSnapEnabled;
        readonly System.Collections.Generic.List<GameObject> hiddenHudObjects = new System.Collections.Generic.List<GameObject>();

        public bool IsPlaying => isPlaying;
        public LayeredCharacterVisual PassengerVisual => passengerVisual;
        public AutoSizeSpeechBubble2D ThoughtBubbleAuto => thoughtBubbleAuto;

        public void WireReferences(
            GameObject stage, Camera cam,
            Transform sA, Transform sB, SpriteRenderer sSrA, SpriteRenderer sSrB, float sW,
            Transform mA, Transform mB, SpriteRenderer mSrA, SpriteRenderer mSrB, float mW,
            Transform rA, Transform rB, SpriteRenderer rSrA, SpriteRenderer rSrB, float rW,
            Sprite skyM, Sprite midM, Sprite roadM,
            Sprite skyS, Sprite midS, Sprite roadS,
            Transform heroRoot, Transform chassis, Transform rWheel, Transform fWheel,
            SpriteRenderer drvSr, Sprite drv0, Sprite drv1,
            LayeredCharacterVisual passenger, CharacterAppearanceCatalog appCatalog,
            GameObject boxObj, GameObject valiObj,
            Transform bubbleRoot, SpriteRenderer bubbleBg, TextMeshPro bubbleTmp, AutoSizeSpeechBubble2D bubbleAuto,
            GameObject hud, TextMeshProUGUI routeTxt, TextMeshProUGUI timerTxt, Image fillImg, Button skipBtn, Image fadeImg)
        {
            stageRoot = stage;
            cutsceneCamera = cam;
            skyA = sA; skyB = sB; skySrA = sSrA; skySrB = sSrB; skyWidth = sW;
            midA = mA; midB = mB; midSrA = mSrA; midSrB = mSrB; midWidth = mW;
            roadA = rA; roadB = rB; roadSrA = rSrA; roadSrB = rSrB; roadWidth = rW;
            skyMorningSp = skyM; midMorningSp = midM; roadMorningSp = roadM;
            skySunsetSp = skyS; midSunsetSp = midS; roadSunsetSp = roadS;
            heroRigRoot = heroRoot;
            chassisRoot = chassis;
            rearWheel = rWheel;
            frontWheel = fWheel;
            driverSr = drvSr;
            driverRide0 = drv0;
            driverRide1 = drv1;
            passengerVisual = passenger;
            catalog = appCatalog;
            luggageBoxObj = boxObj;
            luggageSuitcaseObj = valiObj;
            thoughtBubbleRoot = bubbleRoot;
            thoughtBubbleBgSr = bubbleBg;
            thoughtBubbleTmp = bubbleTmp;
            thoughtBubbleAuto = bubbleAuto;
            hudRoot = hud;
            routeTitleText = routeTxt;
            timerText = timerTxt;
            progressFillImg = fillImg;
            skipButton = skipBtn;
            fadeCurtainImg = fadeImg;
        }

        void Awake()
        {
            if (skipButton != null) skipButton.onClick.AddListener(RequestSkip);
            if (!isPlaying && stageRoot != null) stageRoot.SetActive(false);
            if (!isPlaying && hudRoot != null) hudRoot.SetActive(false);
        }

        public void Play(XanhSmRideMode mode, string targetSceneName, Action onCompleted = null)
        {
            if (isPlaying) return;
            activeMode = mode;
            destinationScene = targetSceneName;
            onCompletedOverride = onCompleted;
            isPlaying = true;
            isFadingOut = false;
            playStartFrame = Time.frameCount;
            elapsed = 0f;
            fadeAlpha = 0.55f;
            rideAnimTimer = 0f;
            rideFrame = 0;
            lastBeatIdx = -1;

            InputContextManager.SetContext(InputContext.Dialogue);
            SetSceneHudVisible(false);

            if (cutsceneCamera == null) cutsceneCamera = Camera.main;
            if (cutsceneCamera != null)
            {
                savedCameraPos = cutsceneCamera.transform.position;
                savedCameraOrtho = cutsceneCamera.orthographicSize;
                savedCameraBg = cutsceneCamera.backgroundColor;
                savedCameraValid = true;
                savedPixelSnap = cutsceneCamera.GetComponent<PixelSnapCamera2D>();
                if (savedPixelSnap != null)
                {
                    savedPixelSnapEnabled = savedPixelSnap.enabled;
                    savedPixelSnap.enabled = false;
                }
                cutsceneCamera.transform.position = new Vector3(StageOrigin.x, StageOrigin.y, -10f);
                cutsceneCamera.orthographicSize = 5.4f;
                cutsceneCamera.backgroundColor = mode == XanhSmRideMode.BusTerminalToDorm
                    ? new Color(0.55f, 0.78f, 0.94f, 1f)
                    : new Color(0.28f, 0.16f, 0.24f, 1f);
            }

            ApplyModeVisuals(mode);
            SyncPassengerAppearance();

            if (stageRoot != null) stageRoot.SetActive(true);
            if (hudRoot != null) hudRoot.SetActive(true);
            SetFadeAlpha(fadeAlpha);
            UpdateThoughtBubble(0f);
            UpdateHud();
        }

        public void ClearFadeForTesting() => SetFadeAlpha(0f);

        public void ForceStopForTesting()
        {
            isPlaying = false;
            isFadingOut = false;
            onCompletedOverride = null;
            SetFadeAlpha(0f);
            if (stageRoot != null) stageRoot.SetActive(false);
            if (hudRoot != null) hudRoot.SetActive(false);
            SetSceneHudVisible(true);
            if (savedCameraValid && cutsceneCamera != null)
            {
                cutsceneCamera.transform.position = savedCameraPos;
                cutsceneCamera.orthographicSize = savedCameraOrtho;
                cutsceneCamera.backgroundColor = savedCameraBg;
                if (savedPixelSnap != null) savedPixelSnap.enabled = savedPixelSnapEnabled;
                savedCameraValid = false;
            }
            InputContextManager.ResetToExploration();
        }

        public void RequestSkip()
        {
            if (!isPlaying || isFadingOut) return;
            isFadingOut = true;
        }

        void ApplyModeVisuals(XanhSmRideMode mode)
        {
            bool morning = mode == XanhSmRideMode.BusTerminalToDorm;
            if (skySrA != null) skySrA.sprite = morning ? skyMorningSp : skySunsetSp;
            if (skySrB != null) skySrB.sprite = morning ? skyMorningSp : skySunsetSp;
            if (midSrA != null) midSrA.sprite = morning ? midMorningSp : midSunsetSp;
            if (midSrB != null) midSrB.sprite = morning ? midMorningSp : midSunsetSp;
            if (roadSrA != null) roadSrA.sprite = morning ? roadMorningSp : roadSunsetSp;
            if (roadSrB != null) roadSrB.sprite = morning ? roadMorningSp : roadSunsetSp;

            // Reset tile positions cleanly (center tileA + place tileB seamlessly to cover both left & right edges!)
            float tileSide = morning ? 1f : -1f;
            if (skyA != null && skyB != null)
            {
                skyA.localPosition = new Vector3(0f, skyA.localPosition.y, 0f);
                skyB.localPosition = new Vector3(skyWidth * tileSide, skyB.localPosition.y, 0f);
            }
            if (midA != null && midB != null)
            {
                midA.localPosition = new Vector3(0f, midA.localPosition.y, 0f);
                midB.localPosition = new Vector3(midWidth * tileSide, midB.localPosition.y, 0f);
            }
            if (roadA != null && roadB != null)
            {
                roadA.localPosition = new Vector3(0f, roadA.localPosition.y, 0f);
                roadB.localPosition = new Vector3(roadWidth * tileSide, roadB.localPosition.y, 0f);
            }

            // Flip bike & riders naturally: Morning goes Left->Right (+1); Evening Departure goes Right->Left (-1)
            float dirX = morning ? 1f : -1f;
            if (heroRigRoot != null)
            {
                Vector3 ls = heroRigRoot.localScale;
                float absX = Mathf.Abs(ls.x) > 0.01f ? Mathf.Abs(ls.x) : 1f;
                heroRigRoot.localScale = new Vector3(dirX * absX, ls.y, 1f);
            }
            if (thoughtBubbleRoot != null)
            {
                // Bubble lives on unflipped stageRoot right above riders so it stays upright in both directions
                thoughtBubbleRoot.localScale = Vector3.one;
            }

            if (luggageBoxObj != null) luggageBoxObj.SetActive(morning);
            if (luggageSuitcaseObj != null) luggageSuitcaseObj.SetActive(!morning);

            if (routeTitleText != null)
            {
                routeTitleText.text = morning
                    ? "XANH SM BIKE · BẾN XE MIỀN ĐÔNG → XÓM TRỌ THỦ ĐỨC"
                    : "XANH SM BIKE · XÓM TRỌ THỦ ĐỨC → BẾN XE MIỀN ĐÔNG";
            }

            string hometown = GameIds.HometownDisplayName(
                GameSession.Instance.CurrentSlot != null ? GameSession.Instance.CurrentSlot.profile.hometown : HometownId.BinhDinh);

            rideBeats = morning
                ? new[]
                {
                    "Anh Tý: \"5h sáng Sài Gòn mát ghê ha!\nNgồi chắc vô nha, xe điện bốc lắm đó!\"",
                    "\"Phố Thủ Đức bắt đầu tấp nập rồi...\nSắp tới xóm trọ sinh viên rồi.\"",
                    "Anh Tý: \"Tới hẻm trọ rồi nè!\nChúc tân SV kỳ đầu suôn sẻ, nhớ 5 sao nha!\""
                }
                : new[]
                {
                    "Anh Tý: \"Chiều giáp Tết rực đèn mai vàng!\nQuẩy về " + hometown + " ăn Tết lớn nha em!\"",
                    "\"Một học kỳ trôi qua nhanh thật...\nTừ thùng xốp ngày đầu nay thành vali về quê.\"",
                    "Anh Tý: \"Tới Bến xe Miền Đông rồi!\nVô bãi soát vé rồi ra Cổng 03 nhé!\""
                };
        }

        void SyncPassengerAppearance()
        {
            if (passengerVisual == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            var profile = slot != null && slot.profile != null ? slot.profile : new PlayerProfile();
            passengerVisual.EnableProtagonistMasterMode(true);
            passengerVisual.ApplyProfile(profile, catalog);
            passengerVisual.SetPose(2, false, 0);
            passengerVisual.SetRidingMotorbike(true, 0);
            passengerVisual.SetBaseSortingOrder(512);
        }

        void Update()
        {
            if (!isPlaying) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Prevent same-frame Space/Esc keydown from closing Anh Tý's dialogue from immediately skipping the cutscene!
            if (Time.frameCount != playStartFrame && elapsed >= 0.7f &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
                RequestSkip();

            if (isFadingOut)
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, 1f, dt * 2.2f);
                SetFadeAlpha(fadeAlpha);
                if (fadeAlpha >= 0.995f)
                    FinishCutscene();
                return;
            }

            if (fadeAlpha > 0f)
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, 0f, dt * 1.8f);
                SetFadeAlpha(fadeAlpha);
            }

            elapsed += dt;
            bool morning = activeMode == XanhSmRideMode.BusTerminalToDorm;
            float scrollSign = morning ? -1f : 1f;

            ScrollPair(skyA, skyB, skyWidth, 1.3f * scrollSign * dt);
            ScrollPair(midA, midB, midWidth, 4.8f * scrollSign * dt);
            ScrollPair(roadA, roadB, roadWidth, 11.2f * scrollSign * dt);

            // Spin scooter wheels & subtle electric suspension bounce
            float wheelDeg = -640f * dt;
            if (rearWheel != null) rearWheel.Rotate(0f, 0f, wheelDeg);
            if (frontWheel != null) frontWheel.Rotate(0f, 0f, wheelDeg);
            if (chassisRoot != null)
                chassisRoot.localPosition = new Vector3(0f, Mathf.Sin(elapsed * 16f) * 0.025f, 0f);

            rideAnimTimer += dt;
            if (rideAnimTimer >= 0.16f)
            {
                rideAnimTimer = 0f;
                rideFrame = 1 - rideFrame;
                if (driverSr != null && driverRide0 != null && driverRide1 != null)
                    driverSr.sprite = rideFrame == 0 ? driverRide0 : driverRide1;
                if (passengerVisual != null)
                    passengerVisual.SetRidingMotorbike(true, rideFrame);
            }

            if (cutsceneCamera != null)
            {
                float bob = Mathf.Sin(elapsed * 4.2f) * 0.015f;
                cutsceneCamera.transform.position = new Vector3(StageOrigin.x, StageOrigin.y + bob, -10f);
            }

            UpdateThoughtBubble(elapsed);
            UpdateHud();

            if (elapsed >= CutsceneDurationSeconds)
                isFadingOut = true;
        }

        static void ScrollPair(Transform a, Transform b, float width, float deltaX)
        {
            if (a == null || b == null || width <= 0.1f) return;
            Vector3 pa = a.localPosition;
            Vector3 pb = b.localPosition;
            pa.x += deltaX;
            pb.x += deltaX;

            if (deltaX < 0f)
            {
                if (pa.x <= -width) pa.x = pb.x + width;
                if (pb.x <= -width) pb.x = pa.x + width;
            }
            else
            {
                if (pa.x >= width) pa.x = pb.x - width;
                if (pb.x >= width) pb.x = pa.x - width;
            }

            a.localPosition = pa;
            b.localPosition = pb;
        }

        void UpdateThoughtBubble(float t)
        {
            if (rideBeats == null || rideBeats.Length == 0) return;
            float beatLen = CutsceneDurationSeconds / rideBeats.Length;
            int idx = Mathf.Clamp(Mathf.FloorToInt(t / beatLen), 0, rideBeats.Length - 1);
            float localT = t - idx * beatLen;

            float alpha = 1f;
            if (idx > 0 && localT < 0.45f) alpha = Mathf.Clamp01(localT / 0.45f);
            else if (localT > beatLen - 0.45f) alpha = Mathf.Clamp01((beatLen - localT) / 0.45f);

            if (thoughtBubbleRoot != null)
                thoughtBubbleRoot.gameObject.SetActive(alpha > 0.02f);

            if (thoughtBubbleAuto != null)
            {
                if (idx != lastBeatIdx)
                {
                    lastBeatIdx = idx;
                    thoughtBubbleAuto.SetText(rideBeats[idx]);
                }
                thoughtBubbleAuto.SetAlpha(alpha);
            }
            else
            {
                if (thoughtBubbleBgSr != null)
                    thoughtBubbleBgSr.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                if (thoughtBubbleTmp != null)
                {
                    thoughtBubbleTmp.text = rideBeats[idx];
                    thoughtBubbleTmp.color = new Color(0.16f, 0.11f, 0.07f, alpha);
                }
            }
        }

        void UpdateHud()
        {
            float rem = Mathf.Max(0f, CutsceneDurationSeconds - elapsed);
            int sec = Mathf.CeilToInt(rem);
            if (timerText != null)
                timerText.text = $"Đang di chuyển · Còn 00:{sec:00}";
            if (progressFillImg != null)
                progressFillImg.fillAmount = Mathf.Clamp01(elapsed / CutsceneDurationSeconds);
        }

        void SetFadeAlpha(float a)
        {
            if (fadeCurtainImg == null) return;
            var c = fadeCurtainImg.color;
            fadeCurtainImg.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            fadeCurtainImg.gameObject.SetActive(a > 0.005f);
        }

        void FinishCutscene()
        {
            isPlaying = false;
            isFadingOut = false;

            if (stageRoot != null) stageRoot.SetActive(false);
            if (hudRoot != null) hudRoot.SetActive(false);
            SetSceneHudVisible(true);

            if (savedCameraValid && cutsceneCamera != null)
            {
                cutsceneCamera.transform.position = savedCameraPos;
                cutsceneCamera.orthographicSize = savedCameraOrtho;
                cutsceneCamera.backgroundColor = savedCameraBg;
                if (savedPixelSnap != null) savedPixelSnap.enabled = savedPixelSnapEnabled;
                savedCameraValid = false;
            }

            InputContextManager.ResetToExploration();

            if (onCompletedOverride != null)
            {
                var cb = onCompletedOverride;
                onCompletedOverride = null;
                cb.Invoke();
                return;
            }

            var slot = GameSession.Instance.CurrentSlot;
            if (activeMode == XanhSmRideMode.BusTerminalToDorm)
            {
                if (slot != null)
                {
                    if (!slot.storyFlags.Contains(GameIds.FLAG_BUS_TERMINAL_ARRIVAL_DONE))
                        slot.storyFlags.Add(GameIds.FLAG_BUS_TERMINAL_ARRIVAL_DONE);
                    slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                    slot.safeSpawnId = "entrance";
                    GameSession.Instance.SaveCurrentSlot();
                }
            }
            else
            {
                BusTerminalSessionBridge.RequestDepartureHome();
                if (slot != null)
                {
                    slot.currentAreaId = GameIds.SCENE_BUS_TERMINAL;
                    slot.safeSpawnId = "departure_arrival";
                    GameSession.Instance.SaveCurrentSlot();
                }
            }

            if (!string.IsNullOrEmpty(destinationScene) && Application.CanStreamedLevelBeLoaded(destinationScene))
                SceneManager.LoadScene(destinationScene);
        }

        void SetSceneHudVisible(bool visible)
        {
            if (hudRoot == null || hudRoot.transform.parent == null) return;
            if (!visible)
            {
                hiddenHudObjects.Clear();
                var canvasTr = hudRoot.transform.parent;
                for (int i = 0; i < canvasTr.childCount; i++)
                {
                    var child = canvasTr.GetChild(i).gameObject;
                    if (!child.activeSelf) continue;
                    if (child == hudRoot || (fadeCurtainImg != null && child == fadeCurtainImg.gameObject)) continue;
                    child.SetActive(false);
                    hiddenHudObjects.Add(child);
                }
            }
            else
            {
                for (int i = 0; i < hiddenHudObjects.Count; i++)
                {
                    if (hiddenHudObjects[i] != null)
                        hiddenHudObjects[i].SetActive(true);
                }
                hiddenHudObjects.Clear();
            }
        }
    }
}
