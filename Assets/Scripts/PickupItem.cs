using SunfallHaven.Inventory;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// World item that can be picked up with E and added to PlayerInventory.
    /// </summary>
    public class PickupItem : MonoBehaviour, IInteractable
    {
        [Header("Item Settings")]
        [SerializeField] private string itemId = "Machete";
        [SerializeField] private string displayName = "Machete";
        [SerializeField] private bool destroyOnPickup = true;

        private PlayerInventory collector;

        private void RestoreIfMissing()
        {
            if (collector.HasItem(itemId)) return;
            collector.OnInventoryReset -= RestoreIfMissing;
            collector = null;
            gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (collector != null) collector.OnInventoryReset -= RestoreIfMissing;
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return $"[E] Pick up {displayName}";
        }

        public bool CanInteract(GameObject interactor)
        {
            PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
            return inventory != null && !inventory.HasItem(itemId);
        }

        public void Interact(GameObject interactor)
        {
            PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                return;
            }

            if (inventory.AddItem(itemId))
            {
                if (destroyOnPickup)
                {
                    collector = inventory;
                    collector.OnInventoryReset += RestoreIfMissing;
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
