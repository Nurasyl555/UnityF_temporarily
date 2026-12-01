using SunfallHaven.Respawn;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Small white pine trap in Jungle.
    /// Walking near it is completely safe, but trying to cut it with E kills the player and respawns at JungleStart.
    /// </summary>
    public class TrapWhiteTree : MonoBehaviour, IInteractable
    {
        [Header("Trap Prompt")]
        [SerializeField] private string promptText = "Press E to cut";

        private void Awake()
        {
            if (GetComponentInChildren<Collider>(true) == null)
            {
                CapsuleCollider fallback = gameObject.AddComponent<CapsuleCollider>();
                fallback.center = new Vector3(0f, 1.8f, 0f);
                fallback.radius = 0.9f;
                fallback.height = 4f;
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return promptText;
        }

        public bool CanInteract(GameObject interactor)
        {
            return true;
        }

        public void Interact(GameObject interactor)
        {
            PlayerRespawn respawn = interactor != null ? interactor.GetComponent<PlayerRespawn>() : null;
            if (respawn != null)
            {
                Debug.Log($"[Jungle] Player tried to cut trap white tree: {gameObject.name}");
                respawn.Respawn();
            }
        }
    }
}
