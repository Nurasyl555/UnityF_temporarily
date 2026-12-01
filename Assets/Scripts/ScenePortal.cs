using SunfallHaven.Interaction;
using SunfallHaven.Inventory;
using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Zone portal that verifies requirements (such as having Machete),
    /// shows a clear message when locked, saves progress, and loads the next scene at a spawn point.
    /// </summary>
    public class ScenePortal : MonoBehaviour, IInteractable
    {
        [Header("Destination")]
        [SerializeField] private string targetSceneName = "Jungle_Work";
        [Tooltip("Name of the spawn Transform in the destination scene (e.g. JungleStart or Lighthouse_StartPoint)")]
        [SerializeField] private string targetSpawnPointName = "JungleStart";

        [Header("Requirements")]
        [Tooltip("Item required to pass through (e.g. Machete). Leave empty if no item is needed.")]
        [SerializeField] private string requiredItemId = "Machete";
        [SerializeField] protected string blockedMessage = "Find the Machete first!";
        [SerializeField] private string enterPrompt = "Enter Jungle";

        [Header("Behavior")]
        [Tooltip("If true, player enters automatically on walking into the portal trigger. If false, must press E.")]
        [SerializeField] private bool enterOnTouch = true;

        public static event System.Action<string> OnAnyPortalBlocked;

        private bool triggered;
        private float warningTimer;
        private GUIStyle warningStyle;

        private void Update()
        {
            if (warningTimer > 0f)
            {
                warningTimer -= Time.deltaTime;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || !other.CompareTag("Player"))
            {
                return;
            }

            if (!IsUnlocked(other.gameObject))
            {
                ShowBlockedWarning();
                return;
            }

            if (enterOnTouch)
            {
                EnterPortal();
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (!IsUnlocked(interactor))
            {
                return GetBlockedMessage();
            }

            return enterOnTouch ? enterPrompt : $"[E] {enterPrompt}";
        }

        public bool CanInteract(GameObject interactor)
        {
            return !triggered && IsUnlocked(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!IsUnlocked(interactor))
            {
                ShowBlockedWarning();
                return;
            }

            EnterPortal();
        }

        protected virtual bool IsUnlocked(GameObject player)
        {
            if (string.IsNullOrWhiteSpace(requiredItemId))
            {
                return true;
            }

            PlayerInventory inventory = player != null ? player.GetComponent<PlayerInventory>() : null;
            return inventory != null && inventory.HasItem(requiredItemId);
        }

        protected virtual string GetBlockedMessage()
        {
            return blockedMessage;
        }

        private void ShowBlockedWarning()
        {
            string msg = GetBlockedMessage();
            if (OnAnyPortalBlocked != null)
            {
                OnAnyPortalBlocked.Invoke(msg);
            }
            else
            {
                warningTimer = 2f;
            }
            Debug.Log($"[Portal] Blocked: {msg}");
        }

        private void EnterPortal()
        {
            if (triggered || string.IsNullOrWhiteSpace(targetSceneName))
            {
                return;
            }

            triggered = true;
            string cleanScene = targetSceneName.Trim();
            GameSaveSystem.SaveLastScene(cleanScene);
            GameSaveSystem.SetPendingSpawnPoint(targetSpawnPointName);
            SceneManager.LoadScene(cleanScene);
        }

        private void OnGUI()
        {
            string msg = GetBlockedMessage();
            if (warningTimer <= 0f || string.IsNullOrEmpty(msg))
            {
                return;
            }

            if (warningStyle == null)
            {
                warningStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                warningStyle.normal.textColor = new Color(1f, 0.8f, 0.35f);
            }

            Rect rect = new Rect((Screen.width - 420f) * 0.5f, Screen.height - 155f, 420f, 44f);
            GUI.Box(rect, msg, warningStyle);
        }
    }
}
