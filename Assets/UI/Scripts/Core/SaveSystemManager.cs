using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfallHaven.Core
{
    /// <summary>The three explorable biomes plus the final lighthouse area.</summary>
    public enum Biome
    {
        Beach = 0,
        Jungle = 1,
        Cave = 2,
        Lighthouse = 3
    }

    /// <summary>Key item chain: Machete -> Flint -> Stone Gear. Stored as bit flags.</summary>
    [Flags]
    public enum KeyItem
    {
        None = 0,
        Machete = 1 << 0,
        Flint = 1 << 1,
        StoneGear = 1 << 2
    }

    /// <summary>Serializable snapshot of player progress.</summary>
    [Serializable]
    public class SaveData
    {
        public string sceneName;
        public Biome biome;
        public KeyItem items;
        public string savedAtUtc;
    }

    /// <summary>
    /// Pure data layer for game progress (no UI code here).
    /// Gameplay code calls <see cref="SaveProgress"/>; the main menu only reads.
    /// Backed by PlayerPrefs + JsonUtility so it works on every platform with zero setup.
    /// </summary>
    public static class SaveSystemManager
    {
        private const string SaveKey = "SunfallHaven.Save.v1";

        public const int TotalKeyItems = 3;

        /// <summary>Raised whenever a save is written or deleted.</summary>
        public static event Action SaveChanged;

        public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

        /// <summary>Returns the saved progress, or null when there is no (valid) save.</summary>
        public static SaveData Load()
        {
            if (!HasSave) return null;

            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Corrupted save was discarded: {e.Message}");
                DeleteSave();
                return null;
            }
        }

        public static void Save(SaveData data)
        {
            if (data == null) return;

            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            SaveChanged?.Invoke();
        }

        /// <summary>Convenience API for gameplay code (checkpoints, item pickups, biome transitions).</summary>
        public static void SaveProgress(Biome biome, KeyItem items, string sceneName)
        {
            Save(new SaveData { biome = biome, items = items, sceneName = sceneName });
        }

        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            SaveChanged?.Invoke();
        }

        public static int CountItems(KeyItem items)
        {
            int count = 0;
            int value = (int)items;
            while (value != 0)
            {
                count += value & 1;
                value >>= 1;
            }
            return count;
        }

        public static string GetBiomeDisplayName(Biome biome)
        {
            switch (biome)
            {
                case Biome.Beach: return "Shipwreck Beach";
                case Biome.Jungle: return "Whispering Jungle";
                case Biome.Cave: return "Echo Cave";
                case Biome.Lighthouse: return "Ancient Lighthouse";
                default: return biome.ToString();
            }
        }

        public static string GetItemsDisplay(KeyItem items)
        {
            var names = new List<string>(TotalKeyItems);
            if ((items & KeyItem.Machete) != 0) names.Add("Machete");
            if ((items & KeyItem.Flint) != 0) names.Add("Flint");
            if ((items & KeyItem.StoneGear) != 0) names.Add("Stone Gear");
            return names.Count == 0 ? "No relics yet" : string.Join(" · ", names);
        }

        /// <summary>Short one-line summary used by the CONTINUE badge, e.g. "Whispering Jungle  ·  2/3 relics".</summary>
        public static string GetSummary(SaveData data)
        {
            if (data == null) return string.Empty;
            return $"{GetBiomeDisplayName(data.biome)}  ·  {CountItems(data.items)}/{TotalKeyItems} relics";
        }
    }
}

