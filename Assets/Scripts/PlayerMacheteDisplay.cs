using SunfallHaven.Inventory;
using UnityEngine;

namespace SunfallHaven.Player
{
    /// <summary>
    /// Shows or hides the Machete object in the player's hand based on PlayerInventory.
    /// Automatically restores visibility when entering Jungle or Lighthouse scenes.
    /// </summary>
    public class PlayerMacheteDisplay : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Drag the Machete child object placed inside the player's hand here")]
        [SerializeField] private GameObject macheteInHand;

        [Tooltip("Optional: drag the default Rifle object inside the character model to keep it hidden")]
        [SerializeField] private GameObject rifleToHide;

        [SerializeField] private string macheteItemId = "Machete";

        private PlayerInventory inventory;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            if (rifleToHide != null)
            {
                rifleToHide.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (inventory != null)
            {
                inventory.OnItemAdded += HandleItemAdded;
                inventory.OnInventoryReset += RefreshVisual;
            }
        }

        private void Start()
        {
            RefreshVisual();
        }

        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.OnItemAdded -= HandleItemAdded;
                inventory.OnInventoryReset -= RefreshVisual;
            }
        }

        private void HandleItemAdded(string itemId)
        {
            if (itemId == macheteItemId)
            {
                RefreshVisual();
            }
        }

        public void AttachToHand(Transform hand)
        {
            if (macheteInHand && hand) macheteInHand.transform.SetParent(hand, false);
        }

        public void RefreshVisual()
        {
            if (macheteInHand == null)
            {
                return;
            }

            bool hasMachete = inventory != null && inventory.HasItem(macheteItemId);
            macheteInHand.SetActive(hasMachete);
        }
    }
}
