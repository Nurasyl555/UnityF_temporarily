using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfallHaven.Saving
{
    /// <summary>
    /// Saves and loads collected quest items and opened passages using PlayerPrefs.
    /// </summary>
    public static class GameSaveSystem
    {
        private const string ItemsKey = "Sunfall_CollectedItems";
        private const string PassageKeyPrefix = "Sunfall_Passage_";
        private const string SavedPassagesListKey = "Sunfall_SavedPassageIds";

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

        public static void ClearAllSaves()
        {
            PlayerPrefs.DeleteKey(ItemsKey);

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
