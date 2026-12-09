using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Counts down the current level and restarts it when time runs out.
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
            switch (gameObject.scene.name)
            {
                case "Beach":
                    timeLimitSeconds = 160f;
                    break;
                case "Jungle_Work":
                    timeLimitSeconds = 140f;
                    break;
            }

            ResetCountdown();
            flowManager = FindFirstObjectByType<GameFlowManager>();
        }

        public void ResetCountdown()
        {
            RemainingSeconds = timeLimitSeconds;
            HasExpired = false;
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
                Debug.Log($"[Timer] Time expired! Restarting {gameObject.scene.name}.");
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
