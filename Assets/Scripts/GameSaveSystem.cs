using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfallHaven.Saving
{
    /// <summary>
    /// Saves and loads collected quest items, opened passages, last unlocked scene, and settings via PlayerPrefs.
    /// </summary>
    public static class GameSaveSystem
    {
        private const string ItemsKey = "Sunfall_CollectedItems";
        private const string PassageKeyPrefix = "Sunfall_Passage_";
        private const string SavedPassagesListKey = "Sunfall_SavedPassageIds";
        private const string CompletedKey = "Sunfall_JourneyCompleted";
        private const string LastSceneKey = "Sunfall_LastScene";
        private const string VolumeKey = "Sunfall_Volume";
        private const string SensitivityKey = "Sunfall_MouseSensitivity";

        private static string pendingSpawnPointName = string.Empty;

        public static void SaveItems(IEnumerable<string> items)
        {
            string serialized = string.Join(";", items);
            PlayerPrefs.SetString(ItemsKey, serialized);
            PlayerPrefs.Save();
        }

        public static List<string> LoadItems()
        {
            var result = new List<string>();
            string serialized = PlayerPrefs.GetString(ItemsKey, string.Empty);
            if (string.IsNullOrEmpty(serialized))
            {
                return result;
            }

            string[] parts = serialized.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string trimmed = part.Trim();
                if (!string.IsNullOrEmpty(trimmed) && !result.Contains(trimmed))
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }

        public static void SavePassageOpened(string passageId)
        {
            if (string.IsNullOrWhiteSpace(passageId))
            {
                return;
            }

            string normalized = passageId.Trim();
            PlayerPrefs.SetInt(PassageKeyPrefix + normalized, 1);

            List<string> tracked = LoadTrackedPassageIds();
            if (!tracked.Contains(normalized))
            {
                tracked.Add(normalized);
                PlayerPrefs.SetString(SavedPassagesListKey, string.Join(";", tracked));
            }

            PlayerPrefs.Save();
        }

        public static bool IsPassageOpened(string passageId)
        {
            if (string.IsNullOrWhiteSpace(passageId))
            {
                return false;
            }

            return PlayerPrefs.GetInt(PassageKeyPrefix + passageId.Trim(), 0) == 1;
        }

        public static void SaveLastScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            PlayerPrefs.DeleteKey(CompletedKey);
            PlayerPrefs.SetString(LastSceneKey, sceneName.Trim());
            PlayerPrefs.Save();
        }

        public static string LoadLastScene(string defaultScene = "Beach")
        {
            string saved = PlayerPrefs.GetString(LastSceneKey, string.Empty);
            return string.IsNullOrWhiteSpace(saved) ? defaultScene : saved;
        }

        public static bool JourneyCompleted => PlayerPrefs.GetInt(CompletedKey, 0) == 1;

        public static void MarkJourneyCompleted()
        {
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.Save();
        }

        public static bool HasSavedProgress()
        {
            return PlayerPrefs.HasKey(LastSceneKey) || !string.IsNullOrEmpty(PlayerPrefs.GetString(ItemsKey, string.Empty));
        }

        public static void SetPendingSpawnPoint(string objectName)
        {
            pendingSpawnPointName = string.IsNullOrWhiteSpace(objectName) ? string.Empty : objectName.Trim();
        }

        public static string ConsumePendingSpawnPoint()
        {
            string value = pendingSpawnPointName;
            pendingSpawnPointName = string.Empty;
            return value;
        }

        public static void SaveSettings(float volume, float mouseSensitivity, bool saveImmediately = true)
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
            PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(mouseSensitivity, 0.01f, 1.0f));
            if (saveImmediately)
            {
                PlayerPrefs.Save();
            }
        }

        public static float LoadVolume(float defaultVolume = 1f)
        {
            return PlayerPrefs.GetFloat(VolumeKey, defaultVolume);
        }

        public static float LoadMouseSensitivity(float defaultSensitivity = 0.15f)
        {
            return PlayerPrefs.GetFloat(SensitivityKey, defaultSensitivity);
        }

        public static void ClearAllSaves()
        {
            PlayerPrefs.DeleteKey(ItemsKey);
            PlayerPrefs.DeleteKey(LastSceneKey);
            PlayerPrefs.DeleteKey(CompletedKey);
            pendingSpawnPointName = string.Empty;

            foreach (string id in LoadTrackedPassageIds())
            {
                PlayerPrefs.DeleteKey(PassageKeyPrefix + id);
            }

            PlayerPrefs.DeleteKey(SavedPassagesListKey);
            PlayerPrefs.Save();
            Debug.Log("[SaveSystem] Cleared all saved progress.");
        }

        private static List<string> LoadTrackedPassageIds()
        {
            string raw = PlayerPrefs.GetString(SavedPassagesListKey, string.Empty);
            if (string.IsNullOrEmpty(raw))
            {
                return new List<string>();
            }

            return new List<string>(raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
