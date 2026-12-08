using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SunfallVictoryView : MonoBehaviour
    {
        [SerializeField] Button replayButton;
        [SerializeField] Button mainMenuButton;

        public Button ReplayButton => replayButton;
        public Button MainMenuButton => mainMenuButton;
    }
}
