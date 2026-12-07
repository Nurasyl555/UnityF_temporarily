using SunfallHaven.Core;
using SunfallHaven.Inventory;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Final Lighthouse treasure chest. Cannot be opened until LighthouseBeacon is activated.
    /// Pressing E after activation triggers the Victory screen.
    /// </summary>
    public class VictoryChest : MonoBehaviour, IInteractable
    {
        [Header("Victory Settings")]
        [SerializeField] private string openPrompt = "Press E to open treasure";
        [SerializeField] private string lockedByLighthousePrompt = "Activate the Lighthouse first!";
        [SerializeField] private LighthouseBeacon requiredLighthouse;
        [Tooltip("Optional item needed (leave empty if only Lighthouse activation is required)")]
        [SerializeField] private string requiredItemId = "";
        [SerializeField] private GameFlowManager gameFlowManager;

        private bool claimed;

        private void Awake()
        {
            if (gameFlowManager == null)
            {
                gameFlowManager = FindFirstObjectByType<GameFlowManager>();
            }

            if (requiredLighthouse == null)
            {
                requiredLighthouse = FindFirstObjectByType<LighthouseBeacon>();
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (claimed)
            {
                return string.Empty;
            }

            if (!IsLighthouseActivated())
            {
                return lockedByLighthousePrompt;
            }

            if (!HasRequiredItem(interactor))
            {
                return $"Need {requiredItemId} to open treasure";
            }

            return openPrompt;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !claimed && IsLighthouseActivated() && HasRequiredItem(interactor);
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
                Debug.Log("[VictoryChest] YOU FOUND THE TREASURE! Add a GameFlowManager to display Victory UI.");
            }
        }

        private bool IsLighthouseActivated()
        {
            if (requiredLighthouse == null)
            {
                requiredLighthouse = FindFirstObjectByType<LighthouseBeacon>();
            }

            if (requiredLighthouse == null)
            {
                return true;
            }

            return requiredLighthouse.IsActivated && requiredLighthouse.ArePrerequisitesMet();
        }

        private bool HasRequiredItem(GameObject interactor)
        {
            if (string.IsNullOrWhiteSpace(requiredItemId))
            {
                return true;
            }

            PlayerInventory inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            return inventory != null && inventory.HasItem(requiredItemId);
        }
    }
}
