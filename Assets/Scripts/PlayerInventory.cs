using System;
using System.Collections.Generic;
using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfallHaven.Inventory
{
    /// <summary>
    /// Stores collected quest items (e.g. Machete) on the Player and automatically saves/loads them via PlayerPrefs.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Header("Persistence")]
        [SerializeField] private bool saveWithPlayerPrefs = true;
        [Tooltip("Press F9 during Play mode to reset saved items & passages for testing")]
        [SerializeField] private bool allowF9ResetInPlayMode = true;

        [Header("Collected Items (Debug View)")]
        [SerializeField] private List<string> collectedItems = new List<string>();

        public event Action<string> OnItemAdded;
        public event Action OnInventoryReset;

        public IReadOnlyList<string> Items => collectedItems;

        private void Awake()
        {
            if (saveWithPlayerPrefs)
            {
                List<string> saved = GameSaveSystem.LoadItems();
                foreach (string item in saved)
                {
                    if (!collectedItems.Contains(item))
                    {
                        collectedItems.Add(item);
                    }
                }
            }
            if (gameObject.scene.name == "Beach") RemoveBeachMachete();
        }

        private void OnEnable()
        {
            if (gameObject.scene.name == "Beach" && TryGetComponent<SunfallHaven.Respawn.PlayerRespawn>(out var respawn))
                respawn.OnPlayerRespawned += RemoveBeachMachete;
        }

        private void OnDisable()
        {
            if (TryGetComponent<SunfallHaven.Respawn.PlayerRespawn>(out var respawn))
                respawn.OnPlayerRespawned -= RemoveBeachMachete;
        }

        private void RemoveBeachMachete()
        {
            if (!collectedItems.Remove("Machete")) return;
            if (saveWithPlayerPrefs) GameSaveSystem.SaveItems(collectedItems);
            OnInventoryReset?.Invoke();
        }

        private void Update()
        {
            if (allowF9ResetInPlayMode && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                ResetSavedProgress();
            }
        }

        public bool HasItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return true;
            }

            return collectedItems.Contains(itemId.Trim());
        }

        public bool AddItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return false;
            }

            string normalized = itemId.Trim();
            if (collectedItems.Contains(normalized))
            {
                return false;
            }

            collectedItems.Add(normalized);
            if (saveWithPlayerPrefs)
            {
                GameSaveSystem.SaveItems(collectedItems);
            }

            Debug.Log($"[Inventory] Collected item: {normalized}");
            OnItemAdded?.Invoke(normalized);
            return true;
        }

        [ContextMenu("Reset Saved Progress")]
        public void ResetSavedProgress()
        {
            collectedItems.Clear();
            GameSaveSystem.ClearAllSaves();
            OnInventoryReset?.Invoke();
        }
    }
}
