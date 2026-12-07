using SunfallHaven.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Overall countdown timer for the Lighthouse level (default 2 minutes).
    /// Restarts the Lighthouse scene if time runs out before opening the treasure chest.
    /// </summary>
    public class LighthouseTimer : MonoBehaviour
    {
        [Header("Timer Settings")]
        [Tooltip("Total seconds allowed to complete the Lighthouse level (120 = 2 minutes)")]
        [Min(10f)]
        [SerializeField] private float timeLimitSeconds = 120f;

        public float RemainingSeconds { get; private set; }
        public bool HasExpired { get; private set; }

        private GameFlowManager flowManager;

        private void Awake()
        {
            RemainingSeconds = timeLimitSeconds;
            flowManager = FindFirstObjectByType<GameFlowManager>();
        }

        private void Update()
        {
            if (HasExpired || Time.timeScale <= 0f)
            {
                return;
            }

            if (flowManager == null)
            {
                flowManager = FindFirstObjectByType<GameFlowManager>();
            }

            if (flowManager != null && (flowManager.IsVictory || flowManager.IsPaused))
            {
                return;
            }

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);

            if (RemainingSeconds <= 0f)
            {
                HasExpired = true;
                Debug.Log("[LighthouseTimer] Time expired! Restarting Lighthouse.");
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        public string GetFormattedTime()
        {
            int totalSeconds = Mathf.CeilToInt(RemainingSeconds);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }
    }
}
