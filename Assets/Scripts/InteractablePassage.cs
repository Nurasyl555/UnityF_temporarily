using SunfallHaven.Inventory;
using SunfallHaven.Saving;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Obstacle or passage (e.g. thorny bushes, torch, lighthouse gate) opened with E.
    /// Optionally requires an item from PlayerInventory and persists state via PlayerPrefs.
    /// </summary>
    public class InteractablePassage : MonoBehaviour, IInteractable
    {
        [Header("Passage Settings")]
        [SerializeField] private string actionLabel = "Open Passage";
        [Tooltip("Leave empty if no item is required, or enter e.g. Machete / Flint / StoneGear")]
        [SerializeField] private string requiredItemId = "";
        [SerializeField] private bool disableObjectOnOpen = true;

        [Header("Persistence")]
        [Tooltip("Unique ID to remember opened state across sessions (e.g. Jungle_Bushes_01). Leave empty to skip saving.")]
        [SerializeField] private string saveId = "";

        private bool isOpened;

        private void Start()
        {
            if (!string.IsNullOrWhiteSpace(saveId) && GameSaveSystem.IsPassageOpened(saveId))
            {
                isOpened = true;
                if (disableObjectOnOpen)
                {
                    gameObject.SetActive(false);
                }
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (isOpened)
            {
                return string.Empty;
            }

            if (HasRequiredItem(interactor))
            {
                return $"[E] {actionLabel}";
            }

            return $"Need {requiredItemId} to {actionLabel}";
        }

        public bool CanInteract(GameObject interactor)
        {
            return !isOpened && HasRequiredItem(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            isOpened = true;
            if (!string.IsNullOrWhiteSpace(saveId))
            {
                GameSaveSystem.SavePassageOpened(saveId);
            }

            Debug.Log($"[Passage] Opened: {gameObject.name}");

            if (disableObjectOnOpen)
            {
                gameObject.SetActive(false);
            }
        }

        private bool HasRequiredItem(GameObject interactor)
        {
            if (string.IsNullOrWhiteSpace(requiredItemId))
            {
                return true;
            }

            PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
            return inventory != null && inventory.HasItem(requiredItemId);
        }
    }
}
