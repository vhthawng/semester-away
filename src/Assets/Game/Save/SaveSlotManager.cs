using System;
using System.IO;
using System.Text;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Save
{
    public enum SaveSlotStatus
    {
        Empty = 0,
        Valid = 1,
        Corrupted = 2
    }

    public sealed class SaveSlotSummary
    {
        public int slotIndex;
        public SaveSlotStatus status;
        public SaveSlotData data;
        public string errorMessage;
        public string filePath;
    }

    public readonly struct SaveOperationResult
    {
        public readonly bool success;
        public readonly string errorMessage;

        public SaveOperationResult(bool ok, string error = "")
        {
            success = ok;
            errorMessage = error ?? "";
        }
    }

    [Serializable]
    public sealed class AudioSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.85f;

        public void Clamp()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
        }
    }

    /// <summary>
    /// Local JSON UTF-8 persistence for 3 independent save slots (slot_1..3.json)
    /// and shared audio settings (settings.json) with atomic .tmp writes and strict corruption isolation.
    /// </summary>
    public static class SaveSlotManager
    {
        public const int SlotCount = 3;
        static string customSaveRoot;

        public static string SaveRootDirectory =>
            !string.IsNullOrEmpty(customSaveRoot)
                ? customSaveRoot
                : Path.Combine(Application.persistentDataPath, "Saves");

        public static void SetCustomSaveRootForTesting(string directoryPath)
        {
            customSaveRoot = directoryPath;
        }

        public static string GetSlotFilePath(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 1, SlotCount);
            return Path.Combine(SaveRootDirectory, $"slot_{clamped}.json");
        }

        public static string GetSettingsFilePath()
        {
            return Path.Combine(SaveRootDirectory, "settings.json");
        }

        public static SaveSlotSummary InspectSlot(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 1, SlotCount);
            string path = GetSlotFilePath(clamped);
            var summary = new SaveSlotSummary
            {
                slotIndex = clamped,
                filePath = path,
                status = SaveSlotStatus.Empty
            };

            if (!File.Exists(path))
                return summary;

            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    summary.status = SaveSlotStatus.Corrupted;
                    summary.errorMessage = $"Ô {clamped}: tệp lưu trống hoặc bị hỏng.";
                    return summary;
                }

                var parsed = JsonUtility.FromJson<SaveSlotData>(raw);
                if (parsed != null &&
                    parsed.schemaVersion >= SaveSlotData.MinSupportedSchemaVersion &&
                    parsed.schemaVersion < SaveSlotData.CurrentSchemaVersion)
                {
                    parsed.MigrateToCurrentSchema();
                }

                if (!ValidateLoadedSlot(parsed, clamped, out string validationError))
                {
                    summary.status = SaveSlotStatus.Corrupted;
                    summary.errorMessage = validationError;
                    return summary;
                }

                summary.status = SaveSlotStatus.Valid;
                summary.data = parsed;
                return summary;
            }
            catch (Exception ex)
            {
                summary.status = SaveSlotStatus.Corrupted;
                summary.errorMessage = $"Ô {clamped}: không thể đọc dữ liệu ({ex.GetType().Name}).";
                return summary;
            }
        }

        public static SaveSlotSummary[] InspectAllSlots()
        {
            var list = new SaveSlotSummary[SlotCount];
            for (int i = 0; i < SlotCount; i++)
                list[i] = InspectSlot(i + 1);
            return list;
        }

        public static SaveOperationResult SaveSlot(SaveSlotData slotData)
        {
            if (slotData == null)
                return new SaveOperationResult(false, "Dữ liệu lượt chơi rỗng, chưa thể lưu.");

            int slotIndex = Mathf.Clamp(slotData.slotIndex, 1, SlotCount);
            slotData.slotIndex = slotIndex;
            slotData.schemaVersion = SaveSlotData.CurrentSchemaVersion;
            slotData.savedAtUtc = DateTime.UtcNow.ToString("o");

            if (!ValidateLoadedSlot(slotData, slotIndex, out string preErr))
                return new SaveOperationResult(false, preErr);

            string targetPath = GetSlotFilePath(slotIndex);
            string tmpPath = targetPath + ".tmp";

            try
            {
                Directory.CreateDirectory(SaveRootDirectory);
                string json = JsonUtility.ToJson(slotData, true);
                File.WriteAllText(tmpPath, json, Encoding.UTF8);

                // Verify written .tmp parses cleanly before replacing the real slot file
                string verifyRaw = File.ReadAllText(tmpPath, Encoding.UTF8);
                var verifyObj = JsonUtility.FromJson<SaveSlotData>(verifyRaw);
                if (!ValidateLoadedSlot(verifyObj, slotIndex, out string verifyErr))
                {
                    TryDeleteQuietly(tmpPath);
                    return new SaveOperationResult(false, "Kiểm tra tệp lưu tạm thất bại: " + verifyErr);
                }

                if (File.Exists(targetPath))
                {
                    string bakPath = targetPath + ".bak";
                    File.Replace(tmpPath, targetPath, bakPath, true);
                    TryDeleteQuietly(bakPath);
                }
                else
                {
                    File.Move(tmpPath, targetPath);
                }

                return new SaveOperationResult(true);
            }
            catch (Exception ex)
            {
                TryDeleteQuietly(tmpPath);
                return new SaveOperationResult(false, $"Không thể ghi dữ liệu ô {slotIndex}: {ex.Message}");
            }
        }

        public static AudioSettingsData LoadAudioSettings()
        {
            var defaults = new AudioSettingsData();
            string path = GetSettingsFilePath();
            if (!File.Exists(path))
            {
                ApplyAudioSettings(defaults);
                return defaults;
            }
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                var loaded = JsonUtility.FromJson<AudioSettingsData>(raw);
                if (loaded == null) loaded = defaults;
                loaded.Clamp();
                ApplyAudioSettings(loaded);
                return loaded;
            }
            catch
            {
                ApplyAudioSettings(defaults);
                return defaults;
            }
        }

        public static SaveOperationResult SaveAudioSettings(AudioSettingsData settings)
        {
            if (settings == null) settings = new AudioSettingsData();
            settings.Clamp();
            ApplyAudioSettings(settings);

            string targetPath = GetSettingsFilePath();
            string tmpPath = targetPath + ".tmp";
            try
            {
                Directory.CreateDirectory(SaveRootDirectory);
                File.WriteAllText(tmpPath, JsonUtility.ToJson(settings, true), Encoding.UTF8);
                if (File.Exists(targetPath))
                {
                    File.Replace(tmpPath, targetPath, null, true);
                }
                else
                {
                    File.Move(tmpPath, targetPath);
                }
                return new SaveOperationResult(true);
            }
            catch (Exception ex)
            {
                TryDeleteQuietly(tmpPath);
                return new SaveOperationResult(false, $"Không thể lưu cài đặt âm thanh: {ex.Message}");
            }
        }

        public static void ApplyAudioSettings(AudioSettingsData settings)
        {
            if (settings == null) return;
            AudioListener.volume = Mathf.Clamp01(settings.masterVolume);
        }

        static bool ValidateLoadedSlot(SaveSlotData data, int expectedSlotIndex, out string error)
        {
            if (data == null)
            {
                error = $"Ô {expectedSlotIndex}: dữ liệu JSON không hợp lệ.";
                return false;
            }
            if (data.schemaVersion != SaveSlotData.CurrentSchemaVersion)
            {
                error = $"Ô {expectedSlotIndex}: phiên bản tệp lưu không tương thích (v{data.schemaVersion}).";
                return false;
            }
            if (data.slotIndex != expectedSlotIndex)
            {
                error = $"Ô {expectedSlotIndex}: chỉ số ô lưu bị sai lệch.";
                return false;
            }
            if (data.profile == null || !PlayerProfile.IsValidName(data.profile.playerName, out _))
            {
                error = $"Ô {expectedSlotIndex}: thiếu thông tin tên nhân vật hợp lệ.";
                return false;
            }
            if (data.currentChapter < 1 || data.currentChapter > 5)
            {
                error = $"Ô {expectedSlotIndex}: số chương không hợp lệ ({data.currentChapter}).";
                return false;
            }
            error = "";
            return true;
        }

        static void TryDeleteQuietly(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { /* ignore cleanup failure */ }
        }
    }
}
