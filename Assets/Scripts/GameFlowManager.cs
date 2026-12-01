using System;
using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Coordinates pause menu (Esc), victory screen, scene transitions, and UI button hooks.
    /// Ready for UI/UX Designer buttons via public methods (ResumeGame, RestartLevel, QuitGame, etc.).
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        [Header("Optional UI Panels (assign when UI is ready)")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject victoryPanel;

        [Header("Scene Names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string firstLevelSceneName = "MainScene";

        [Header("Debug Fallback UI (when UI panels are not assigned)")]
        [SerializeField] private bool showDebugOverlay = true;

        public event Action<bool> OnPauseChanged;
        public event Action OnVictory;

        public bool IsPaused { get; private set; }
        public bool IsVictory { get; private set; }

        private GUIStyle overlayStyle;

        private void Start()
        {
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);

            string activeScene = SceneManager.GetActiveScene().name;
            if (activeScene == "Beach" || activeScene == "Jungle_Work" || activeScene == "Lighthouse")
            {
                GameSaveSystem.SaveLastScene(activeScene);
            }
        }

        private void Update()
        {
            if (IsVictory)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        public void BindInterface(GameObject pause, GameObject victory)
        {
            pausePanel = pause;
            victoryPanel = victory;
            pausePanel.SetActive(IsPaused);
            victoryPanel.SetActive(IsVictory);
        }

        public void TogglePause()
        {
            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            if (IsVictory)
            {
                return;
            }

            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            SetCursorVisible(paused);

            if (pausePanel != null)
            {
                pausePanel.SetActive(paused);
            }

            OnPauseChanged?.Invoke(paused);
        }

        public void ResumeGame()
        {
            SetPaused(false);
        }

        public void TriggerVictory()
        {
            if (IsVictory)
            {
                return;
            }

            IsVictory = true;
            IsPaused = false;
            Time.timeScale = 0f;
            SetCursorVisible(true);

            if (pausePanel != null) pausePanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(true);

            Debug.Log("[GameFlow] VICTORY! Sunfall Haven completed.");
            OnVictory?.Invoke();
        }

        public void StartNewGame()
        {
            GameSaveSystem.ClearAllSaves();
            Time.timeScale = 1f;
            SceneManager.LoadScene(firstLevelSceneName);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void QuitGame()
        {
            Debug.Log("[GameFlow] QuitGame called.");
            Application.Quit();
        }

        private static void SetCursorVisible(bool visible)
        {
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = visible;
        }

        private void OnGUI()
        {
            if (!showDebugOverlay)
            {
                return;
            }

            if (IsVictory && victoryPanel == null)
            {
                DrawCenteredBanner("YOU FOUND THE TREASURE!", new Color(1f, 0.85f, 0.3f));
            }
            else if (IsPaused && pausePanel == null)
            {
                DrawCenteredBanner("PAUSED (Press Esc to Resume)", Color.white);
            }
        }

        private void DrawCenteredBanner(string text, Color color)
        {
            if (overlayStyle == null)
            {
                overlayStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            overlayStyle.normal.textColor = color;
            Rect rect = new Rect((Screen.width - 440f) * 0.5f, (Screen.height - 64f) * 0.5f, 440f, 64f);
            GUI.Box(rect, text, overlayStyle);
        }
    }
}
