using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Save;
using UnityEngine;

namespace HocKyDauTien.Game.Core
{
    /// <summary>
    /// Holds active play-session state across scenes and coordinates atomic local save-slot persistence.
    /// </summary>
    public sealed class GameSession : MonoBehaviour, IGameSession
    {
        static GameSession instance;
        static bool isQuitting;

        public static bool HasInstance => instance != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            isQuitting = false;
        }

        public static GameSession Instance
        {
            get
            {
                if (instance == null)
                {
                    if (isQuitting) return null;
                    var go = new GameObject("GameSession");
                    instance = go.AddComponent<GameSession>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        public SaveSlotData CurrentSlot { get; private set; }
        public int PendingSlotIndex { get; private set; } = 1;
        public SaveSlotData PendingExistingSlot { get; private set; }
        public string ReturnSceneName { get; private set; } = "MainMenu";
        public string NextSceneAfterCreate { get; private set; } = GameIds.SCENE_HOMETOWN_STATION;
        public string LastSaveError { get; private set; } = "";
        public AudioSettingsData AudioSettings { get; private set; } = new AudioSettingsData();

        public Func<SaveSlotData, bool> PersistHandler;

        public event Action<SaveSlotData> OnSlotCommitted;
        public event Action OnNewCharacterCancelled;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            AudioSettings = SaveSlotManager.LoadAudioSettings();
        }

        void OnApplicationQuit()
        {
            isQuitting = true;
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                isQuitting = true;
            }
        }

        public void BeginNewCharacterFlow(int targetSlotIndex, SaveSlotData existingSlot, string returnSceneName, string nextSceneName)
        {
            PendingSlotIndex = Mathf.Clamp(targetSlotIndex, 1, SaveSlotManager.SlotCount);
            PendingExistingSlot = existingSlot != null ? existingSlot.Clone() : null;
            ReturnSceneName = returnSceneName ?? "";
            NextSceneAfterCreate = string.IsNullOrEmpty(nextSceneName) ? GameIds.SCENE_HOMETOWN_STATION : nextSceneName;
            LastSaveError = "";
        }

        public SaveSlotData CommitNewCharacter(PlayerProfile confirmedProfile)
        {
            var created = SaveSlotData.CreateNew(PendingSlotIndex, confirmedProfile);
            if (!TryPersist(created, out string err))
            {
                LastSaveError = err;
                return null;
            }
            LastSaveError = "";
            CurrentSlot = created;
            PendingExistingSlot = null;
            OnSlotCommitted?.Invoke(CurrentSlot);
            return CurrentSlot;
        }

        public SaveOperationResult SaveCurrentSlot()
        {
            if (CurrentSlot == null)
                return new SaveOperationResult(false, "Chưa có lượt chơi đang mở để lưu.");

            if (!TryPersist(CurrentSlot, out string err))
            {
                LastSaveError = err;
                return new SaveOperationResult(false, err);
            }
            LastSaveError = "";
            return new SaveOperationResult(true);
        }

        bool TryPersist(SaveSlotData data, out string error)
        {
            if (PersistHandler != null)
            {
                bool ok = PersistHandler(data);
                error = ok ? "" : "Không thể ghi dữ liệu lượt chơi.";
                return ok;
            }
            var res = SaveSlotManager.SaveSlot(data);
            error = res.errorMessage;
            return res.success;
        }

        public void CancelNewCharacterFlow()
        {
            if (PendingExistingSlot != null && (CurrentSlot == null || CurrentSlot.slotIndex == PendingExistingSlot.slotIndex))
                CurrentSlot = PendingExistingSlot.Clone();
            OnNewCharacterCancelled?.Invoke();
        }

        public void LoadSlot(SaveSlotData slotData)
        {
            CurrentSlot = slotData != null ? slotData.Clone() : null;
            LastSaveError = "";
        }

        public void ReloadAudioSettings()
        {
            AudioSettings = SaveSlotManager.LoadAudioSettings();
        }

        public SaveOperationResult UpdateAudioSettings(float master, float music, float sfx)
        {
            AudioSettings.masterVolume = Mathf.Clamp01(master);
            AudioSettings.musicVolume = Mathf.Clamp01(music);
            AudioSettings.sfxVolume = Mathf.Clamp01(sfx);
            return SaveSlotManager.SaveAudioSettings(AudioSettings);
        }

        public void ResetForTesting()
        {
            CurrentSlot = null;
            PendingSlotIndex = 1;
            PendingExistingSlot = null;
            ReturnSceneName = "";
            NextSceneAfterCreate = GameIds.SCENE_HOMETOWN_STATION;
            LastSaveError = "";
            PersistHandler = null;
        }
    }
}
