using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Common contract for any world object the player can interact with using the E key.
    /// </summary>
    public interface IInteractable
    {
        string GetInteractionPrompt(GameObject interactor);
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
