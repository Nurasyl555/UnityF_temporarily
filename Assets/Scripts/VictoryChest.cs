using SunfallHaven.Core;
using SunfallHaven.Inventory;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Final Lighthouse treasure chest/mechanism. Pressing E triggers victory when requirements are met.
    /// </summary>
    public class VictoryChest : MonoBehaviour, IInteractable
    {
        [Header("Victory Settings")]
        [SerializeField] private string actionLabel = "Open Treasure";
        [Tooltip("Optional item needed (e.g. StoneGear, or leave empty if gate already required StoneGear)")]
        [SerializeField] private string requiredItemId = "";
        [SerializeField] private GameFlowManager gameFlowManager;

        private bool claimed;

        private void Awake()
        {
            if (gameFlowManager == null)
            {
                gameFlowManager = FindFirstObjectByType<GameFlowManager>();
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (claimed)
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
            return !claimed && HasRequiredItem(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            claimed = true;
            if (gameFlowManager == null)
            {
                gameFlowManager = FindFirstObjectByType<GameFlowManager>();
            }

            if (gameFlowManager != null)
            {
                gameFlowManager.TriggerVictory();
            }
            else
            {
                Debug.Log("[VictoryChest] Treasure claimed! Add a GameFlowManager to the scene to display Victory UI.");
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
