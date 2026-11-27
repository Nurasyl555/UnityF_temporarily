using SunfallHaven.Inventory;
using SunfallHaven.Saving;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Cave torch / campfire that can be lit with E once the player has Flint.
    /// </summary>
    public class TorchInteractable : MonoBehaviour, IInteractable
    {
        [Header("Torch Settings")]
        [SerializeField] private string requiredItemId = "Flint";
        [SerializeField] private string actionLabel = "Light Torch";
        [SerializeField] private GameObject flameVisual;
        [SerializeField] private Light torchLight;

        [Header("Persistence")]
        [SerializeField] private string saveId = "";

        private bool isLit;

        private void Start()
        {
            if (!string.IsNullOrWhiteSpace(saveId) && GameSaveSystem.IsPassageOpened(saveId))
            {
                SetLitState(true);
            }
            else
            {
                SetLitState(false);
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (isLit)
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
            return !isLit && HasRequiredItem(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            SetLitState(true);
            if (!string.IsNullOrWhiteSpace(saveId))
            {
                GameSaveSystem.SavePassageOpened(saveId);
            }

            Debug.Log($"[Torch] Lit: {gameObject.name}");
        }

        private void SetLitState(bool lit)
        {
            isLit = lit;
            if (flameVisual != null) flameVisual.SetActive(lit);
            if (torchLight != null) torchLight.enabled = lit;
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
