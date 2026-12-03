using UnityEngine;

namespace SunfallHaven.Interaction
{
    public class LighthouseCampfire : MonoBehaviour, IInteractable
    {
        public bool IsOut { get; private set; }

        private SphereCollider interactionZone;

        private void Awake()
        {
            interactionZone = gameObject.AddComponent<SphereCollider>();
            interactionZone.isTrigger = true;
            interactionZone.radius = 0.8f;
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return IsOut ? string.Empty : "Press E to put out the campfire";
        }

        public bool CanInteract(GameObject interactor)
        {
            return !IsOut && Time.timeScale > 0f;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            IsOut = true;
            interactionZone.enabled = false;
            foreach (var particles in GetComponentsInChildren<ParticleSystem>())
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
