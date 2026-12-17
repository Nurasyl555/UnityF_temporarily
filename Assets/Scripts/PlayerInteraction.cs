using System;
using SunfallHaven.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Detects nearby IInteractable objects and triggers interaction when pressing E.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float interactRadius = 2.5f;
        [SerializeField, Min(0f)] private float treeInteractRadius = 0.8f;
        [SerializeField] private Vector3 detectionOffset = new Vector3(0f, 0.9f, 0f);
        [SerializeField] private LayerMask interactableLayers = ~0;

        [Header("Debug UI (disable when HUD is ready)")]
        [SerializeField] private bool showDebugPrompt = true;

        public event Action<string> OnPromptChanged;

        public IInteractable CurrentInteractable { get; private set; }
        public string CurrentPrompt { get; private set; } = string.Empty;

        public void SetDebugPromptEnabled(bool enabled)
        {
            showDebugPrompt = enabled;
        }

        private readonly Collider[] hitBuffer = new Collider[24];
        private GUIStyle promptStyle;

        private void Update()
        {
            UpdateNearestInteractable();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && CurrentInteractable != null)
            {
                if (CurrentInteractable.CanInteract(gameObject))
                {
                    CurrentInteractable.Interact(gameObject);
                    UpdateNearestInteractable();
                }
            }
        }

        private void UpdateNearestInteractable()
        {
            Vector3 center = transform.position + detectionOffset;
            IInteractable nearest = null;
            float nearestSqrDist = float.MaxValue;

            FindNearestInteractable(center, interactRadius, treesOnly: false, ref nearest, ref nearestSqrDist);
            FindNearestInteractable(center, Mathf.Min(treeInteractRadius, interactRadius),
                treesOnly: true, ref nearest, ref nearestSqrDist);

            CurrentInteractable = nearest;
            string nextPrompt = nearest != null ? nearest.GetInteractionPrompt(gameObject) : string.Empty;

            if (nextPrompt != CurrentPrompt)
            {
                CurrentPrompt = nextPrompt;
                OnPromptChanged?.Invoke(CurrentPrompt);
            }
        }

        private void FindNearestInteractable(
            Vector3 center, float radius, bool treesOnly, ref IInteractable nearest, ref float nearestSqrDist)
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                center,
                radius,
                hitBuffer,
                interactableLayers,
                QueryTriggerInteraction.Collide
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = hitBuffer[i];
                if (col == null || col.transform == transform || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null || (interactable is CuttableTree) != treesOnly)
                {
                    continue;
                }

                // Overlap works with concave meshes, but ClosestPoint does not.
                float sqrDist = col is MeshCollider mesh && !mesh.convex
                    ? radius * radius
                    : (col.ClosestPoint(center) - center).sqrMagnitude;
                if (sqrDist < nearestSqrDist)
                {
                    nearestSqrDist = sqrDist;
                    nearest = interactable;
                }
            }
        }

        private void OnGUI()
        {
            if (!showDebugPrompt || string.IsNullOrEmpty(CurrentPrompt))
            {
                return;
            }

            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter
                };
                promptStyle.normal.textColor = Color.white;
            }

            float width = 360f;
            float height = 40f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height - 100f, width, height);
            GUI.Box(rect, CurrentPrompt, promptStyle);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + detectionOffset, interactRadius);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position + detectionOffset, Mathf.Min(treeInteractRadius, interactRadius));
        }
    }
}
