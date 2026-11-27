using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Optional zone portal that loads another scene when the Player enters the trigger.
    /// Useful if biomes stay in separate scenes instead of one combined MainScene.
    /// </summary>
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "Jungle_Work";

        private bool triggered;

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || !other.CompareTag("Player") || string.IsNullOrWhiteSpace(targetSceneName))
            {
                return;
            }

            triggered = true;
            SceneManager.LoadScene(targetSceneName.Trim());
        }
    }
}
