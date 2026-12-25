using System;
using HocKyDauTien.Game.Save;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.Common
{
    /// <summary>
    /// Shared BGM + procedural cozy SFX controller for all Phase 2 minigames.
    /// Plays Resources/Audio/Minigames/minigame_bgm during active minigames and provides
    /// crisp, zero-bloat SFX for NPC chatter bubbles, footsteps, glass clinks, alerts, and rewards.
    /// </summary>
    public sealed class MinigameAudioController : MonoBehaviour
    {
        static MinigameAudioController instance;

        AudioSource bgmSource;
        AudioSource sfxSource;
        AudioClip bgmClip;

        AudioClip sfxClick;
        AudioClip sfxPop;
        AudioClip sfxClink;
        AudioClip sfxChatter;
        AudioClip sfxStep;
        AudioClip sfxWhistle;
        AudioClip sfxSuccess;
        AudioClip sfxFail;

        float lastStepTime = -10f;
        float lastChatterTime = -10f;
        int activeMinigamesCount;
        readonly System.Collections.Generic.Dictionary<AudioSource, bool> mutedExternalSources =
            new System.Collections.Generic.Dictionary<AudioSource, bool>();

        public static MinigameAudioController EnsureInstance()
        {
            if (!Application.isPlaying) return null;
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<MinigameAudioController>();
            if (existing != null)
            {
                instance = existing;
                return instance;
            }

            var go = new GameObject("MinigameAudioController");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MinigameAudioController>();
            return instance;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            bgmSource.spatialBlend = 0f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            bgmClip = Resources.Load<AudioClip>("Audio/Minigames/minigame_bgm");
            BuildProceduralSfx();
        }

        public void BeginMinigameMusic()
        {
            EnsureAudioListener();
            activeMinigamesCount++;
            if (activeMinigamesCount == 1)
                SetExternalAudioMuted(true);
            if (bgmSource == null) return;
            if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("Audio/Minigames/minigame_bgm");
            if (bgmClip == null) return;

            var settings = SaveSlotManager.LoadAudioSettings();
            bgmSource.volume = Mathf.Clamp01(settings.musicVolume) * 0.42f;
            if (bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        public void EndMinigameMusic()
        {
            activeMinigamesCount = Mathf.Max(0, activeMinigamesCount - 1);
            if (activeMinigamesCount == 0)
            {
                if (bgmSource != null && bgmSource.isPlaying)
                    bgmSource.Stop();
                SetExternalAudioMuted(false);
            }
        }

        void SetExternalAudioMuted(bool mute)
        {
            if (mute)
            {
                var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
                for (int i = 0; i < sources.Length; i++)
                {
                    var src = sources[i];
                    if (src == null || src == bgmSource || src == sfxSource) continue;
                    if (!mutedExternalSources.ContainsKey(src))
                        mutedExternalSources[src] = src.mute;
                    src.mute = true;
                }
            }
            else
            {
                foreach (var kv in mutedExternalSources)
                {
                    if (kv.Key != null)
                        kv.Key.mute = kv.Value;
                }
                mutedExternalSources.Clear();
            }
        }

        public void PlayClick() => PlaySfx(sfxClick, 0.36f, UnityEngine.Random.Range(0.96f, 1.06f));
        public void PlayPop() => PlaySfx(sfxPop, 0.45f, UnityEngine.Random.Range(0.95f, 1.08f));
        public void PlayClink() => PlaySfx(sfxClink, 0.46f, UnityEngine.Random.Range(0.96f, 1.08f));
        public void PlayAlertWhistle() => PlaySfx(sfxWhistle, 0.48f, 1.0f);
        public void PlaySuccess() => PlaySfx(sfxSuccess, 0.52f, 1.0f);
        public void PlayFail() => PlaySfx(sfxFail, 0.45f, 1.0f);

        public void PlayNpcChatter()
        {
            float now = Time.unscaledTime;
            if (now - lastChatterTime < 0.14f) return;
            lastChatterTime = now;
            PlaySfx(sfxChatter, 0.34f, UnityEngine.Random.Range(0.88f, 1.22f));
        }

        public void PlayStep()
        {
            float now = Time.unscaledTime;
            if (now - lastStepTime < 0.22f) return;
            lastStepTime = now;
            PlaySfx(sfxStep, 0.22f, UnityEngine.Random.Range(0.90f, 1.12f));
        }

        void PlaySfx(AudioClip clip, float baseVol, float pitch)
        {
            if (clip == null || sfxSource == null) return;
            EnsureAudioListener();
            var settings = SaveSlotManager.LoadAudioSettings();
            float vol = Mathf.Clamp01(settings.sfxVolume) * baseVol;
            if (vol <= 0.001f) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, vol);
        }

        static void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main;
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        }

        void BuildProceduralSfx()
        {
            sfxClick = CreateToneClip("Sfx_Click", 0.045f, t =>
            {
                float env = Mathf.Exp(-t * 85f);
                return Mathf.Sin(2f * Mathf.PI * 520f * t) * env * 0.65f;
            });

            sfxPop = CreateToneClip("Sfx_Pop", 0.08f, t =>
            {
                float env = Mathf.Sin(Mathf.Min(1f, t / 0.08f) * Mathf.PI);
                float freq = Mathf.Lerp(320f, 760f, t / 0.08f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            });

            sfxClink = CreateToneClip("Sfx_Clink", 0.20f, t =>
            {
                float env = Mathf.Exp(-t * 18f);
                float s1 = Mathf.Sin(2f * Mathf.PI * 1680f * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * 2520f * t) * 0.55f;
                return (s1 + s2) * 0.42f * env;
            });

            sfxChatter = CreateToneClip("Sfx_Chatter", 0.14f, t =>
            {
                float sub = t % 0.046f;
                float env = Mathf.Sin(Mathf.Clamp01(sub / 0.046f) * Mathf.PI) * Mathf.Exp(-t * 4f);
                int syllable = Mathf.FloorToInt(t / 0.046f);
                float freq = syllable == 0 ? 440f : (syllable == 1 ? 560f : 490f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.50f;
            });

            sfxStep = CreateToneClip("Sfx_Step", 0.055f, t =>
            {
                float env = Mathf.Exp(-t * 65f);
                float freq = Mathf.Lerp(170f, 95f, t / 0.055f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            });

            sfxWhistle = CreateToneClip("Sfx_Whistle", 0.26f, t =>
            {
                float env = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((0.26f - t) * 18f);
                float freq = t < 0.13f ? 1480f : 1820f;
                float vib = Mathf.Sin(2f * Mathf.PI * 24f * t) * 35f;
                return Mathf.Sin(2f * Mathf.PI * (freq + vib) * t) * env * 0.42f;
            });

            sfxSuccess = CreateToneClip("Sfx_Success", 0.36f, t =>
            {
                float freq = t < 0.11f ? 523.25f : (t < 0.22f ? 659.25f : 783.99f);
                float localT = t < 0.11f ? t : (t < 0.22f ? t - 0.11f : t - 0.22f);
                float env = Mathf.Exp(-localT * 10f);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)) * env * 0.42f;
            });

            sfxFail = CreateToneClip("Sfx_Fail", 0.28f, t =>
            {
                float freq = t < 0.14f ? 349.23f : 261.63f;
                float localT = t < 0.14f ? t : t - 0.14f;
                float env = Mathf.Exp(-localT * 11f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            });
        }

        static AudioClip CreateToneClip(string clipName, float durationSec, Func<float, float> sampleFunc)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = Mathf.Clamp(sampleFunc(i / (float)sampleRate), -0.95f, 0.95f);

            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
