using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.Audio
{
    /// <summary>
    /// Nhạc nền theo khu vực và các tiếng ngắn, sống suốt phiên chơi. Tệp được nạp theo tên từ
    /// Resources/Audio; thiếu tệp thì im lặng.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public const string Theme = "theme";
        public const string Silence = "";
        public const string Daily = "daily";

        const float FadeSeconds = 1.2f;
        const float MusicBase = 0.6f;
        const float StepWalkSeconds = 0.38f;
        const float StepSprintSeconds = 0.27f;
        const float SprintSpeed = 5f;

        public static AudioDirector Instance { get; private set; }

        static float heldUntil;

        AudioSource[] music;
        AudioSource sfx;
        AudioClip[] footsteps;
        AudioClip click;
        int activeSource;
        PlayerExplorer player;
        Vector3 lastPlayerPos;
        float stepTimer;

        /// <summary>Track wanted for the current scene, whether or not its file exists yet.</summary>
        public string CurrentTrack { get; private set; } = "";

        /// <summary>Music the game plays itself (xe khách, easter egg) calls this every frame it is audible.</summary>
        public static void HoldForExternalMusic() => heldUntil = Time.unscaledTime + 0.25f;

        public static float MusicVolume => GameSession.Instance != null ? GameSession.Instance.AudioSettings.musicVolume : 1f;
        public static float SfxVolume => GameSession.Instance != null ? GameSession.Instance.AudioSettings.sfxVolume : 1f;

        public static string TrackForScene(string sceneName)
        {
            if (sceneName == GameIds.SCENE_MAIN_MENU || sceneName == GameIds.SCENE_CHARACTER_CREATE) return Theme;
            return sceneName == GameIds.SCENE_HOMETOWN_STATION ? Silence : Daily;
        }

        public static void PlaySfx(string name)
        {
            if (Instance == null) return;
            var clip = Resources.Load<AudioClip>("Audio/Sfx/" + name);
            if (clip != null) Instance.sfx.PlayOneShot(clip, SfxVolume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioDirector>();
        }

        void Awake()
        {
            Instance = this;
            music = new[] { AddSource(true), AddSource(true) };
            sfx = AddSource(false);
            click = Resources.Load<AudioClip>("Audio/Sfx/ui_click");
            footsteps = new AudioClip[4];
            for (int i = 0; i < footsteps.Length; i++)
                footsteps[i] = Resources.Load<AudioClip>("Audio/Sfx/footstep_" + (i + 1));
            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameEventManager.OnQuestCompleted += HandleQuestCompleted;
            EnterScene(SceneManager.GetActiveScene().name);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            GameEventManager.OnQuestCompleted -= HandleQuestCompleted;
            if (Instance == this) Instance = null;
        }

        AudioSource AddSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => EnterScene(scene.name);

        void HandleQuestCompleted(string questId, Minigames.Common.MinigameResult result) => PlaySfx("quest_done");

        void EnterScene(string sceneName)
        {
            player = null;
            EnsureListener();

            string track = TrackForScene(sceneName);
            if (track == CurrentTrack) return;
            CurrentTrack = track;

            activeSource = 1 - activeSource;
            var next = music[activeSource];
            next.clip = track == Silence ? null : Resources.Load<AudioClip>("Audio/Music/" + track);
            next.volume = 0f;
            if (next.clip != null) next.Play();
            else next.Stop();
        }

        static void EnsureListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            if (GameSession.Instance != null)
                AudioListener.volume = GameSession.Instance.AudioSettings.masterVolume;
            TickMusic();
            TickFootsteps();
            TickClick();
        }

        void TickMusic()
        {
            float target = Time.unscaledTime < heldUntil ? 0f : MusicBase * MusicVolume * Ducking(InputContextManager.Current);
            float step = Time.unscaledDeltaTime * MusicBase / FadeSeconds;
            for (int i = 0; i < music.Length; i++)
            {
                var source = music[i];
                source.volume = Mathf.MoveTowards(source.volume, i == activeSource ? target : 0f, step);
                if (i != activeSource && source.isPlaying && source.volume <= 0f) source.Stop();
            }
        }

        static float Ducking(InputContext context)
        {
            switch (context)
            {
                case InputContext.Dialogue: return 0.4f;
                case InputContext.MinigameMove:
                case InputContext.MinigameUI: return 0.6f;
                case InputContext.Pause:
                case InputContext.Journal: return 0.75f;
                default: return 1f;
            }
        }

        void TickFootsteps()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerExplorer>();
                if (player != null) lastPlayerPos = player.transform.position;
                return;
            }

            float moved = Vector2.Distance(player.transform.position, lastPlayerPos);
            lastPlayerPos = player.transform.position;
            float speed = Time.deltaTime > 0f ? moved / Time.deltaTime : 0f;

            // A jump of a whole unit in one frame is a portal or a teleport, not a step.
            if (InputContextManager.Current != InputContext.Exploration || speed < 0.5f || moved > 1f)
            {
                stepTimer = 0.05f;
                return;
            }

            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f) return;
            stepTimer = speed > SprintSpeed ? StepSprintSeconds : StepWalkSeconds;

            var clip = footsteps[Random.Range(0, footsteps.Length)];
            if (clip != null) sfx.PlayOneShot(clip, SfxVolume * 0.55f);
        }

        void TickClick()
        {
            if (click == null || !Input.GetMouseButtonDown(0) || EventSystem.current == null) return;

            var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0) return;

            var button = hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>();
            // Full-screen "click to continue" catchers are buttons too; they stay quiet.
            if (button != null && button.IsInteractable() && button.transition != UnityEngine.UI.Selectable.Transition.None)
                sfx.PlayOneShot(click, SfxVolume);
        }
    }
}
