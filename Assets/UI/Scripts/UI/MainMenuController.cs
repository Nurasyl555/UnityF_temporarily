using SunfallHaven.Core;
using SunfallHaven.Saving;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SunfallHaven.UI
{
    /// <summary>
    /// Orchestrates the main menu screens. Reads save data to decide between
    /// PLAY and CONTINUE / NEW GAME, opens Settings / Credits, and starts scene loads.
    /// Button listeners are registered in code: only drag references in the Inspector.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private UIPanelTransition mainPanel;
        [SerializeField] private UIPanelTransition settingsPanel;
        [SerializeField] private SettingsPanelView settingsView;
        [SerializeField] private UIPanelTransition creditsPanel;
        [SerializeField] private ConfirmationModal confirmationModal;

        [Header("Main Buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueBadge;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        [Header("Back Buttons")]
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button creditsCloseButton;

        [Header("Flow")]
        [Tooltip("First gameplay scene for PLAY / NEW GAME. Must be in the Build Profile scene list.")]
        [SerializeField] private string newGameScene = "Beach";
        [SerializeField] private bool showCreditsButton = true;
        [SerializeField] private bool confirmBeforeQuit;

        [Header("Audio (optional)")]
        [Tooltip("Expose MasterVolume / MusicVolume / SFXVolume params on the mixer to use it.")]
        [SerializeField] private AudioMixer audioMixer;

        private GameFlowManager pausedGame;

        public void BindPausedGame(GameFlowManager game)
        {
            pausedGame = game;
            // Above the gameplay HUD, below the explorer picker and the loading curtain.
            GetComponent<Canvas>().sortingOrder = short.MaxValue - 2;
        }

        private void Awake()
        {
            EnsureEventSystem();
            EnsureBackgroundPhoto();
            AddListener(continueButton, OnContinue);
            AddListener(newGameButton, OnNewGame);
            AddListener(playButton, OnPlay);
            AddListener(settingsButton, OpenSettings);
            AddListener(creditsButton, OpenCredits);
            AddListener(quitButton, OnQuit);
            AddListener(settingsBackButton, CloseSettings);
            AddListener(creditsCloseButton, CloseCredits);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        private void EnsureBackgroundPhoto()
        {
            var artwork = SunfallArtwork.Current != null ? SunfallArtwork.Current : Resources.Load<SunfallArtwork>("SunfallArtwork");
            Texture2D photo = artwork != null ? artwork.Get("Island") : null;
            if (photo == null) photo = Resources.Load<Texture2D>("SunfallUI/Island");
            if (photo == null)
            {
                Debug.LogWarning("[Sunfall] Could not load Island background texture from SunfallArtwork or Resources/SunfallUI/Island.");
                return;
            }

            Transform existing = transform.Find("BackgroundPhoto");
            if (existing != null)
            {
                var existingRaw = existing.GetComponentInChildren<RawImage>(true);
                if (existingRaw != null && existingRaw.texture != null) return;
                Destroy(existing.gameObject);
            }

            // Parent wrapper fills the entire Canvas; child Artwork uses AspectRatioFitter added AFTER parenting.
            var slot = new GameObject("BackgroundPhoto", typeof(RectTransform));
            slot.layer = gameObject.layer;
            var slotRect = (RectTransform)slot.transform;
            slotRect.SetParent(transform, false);
            slotRect.SetAsFirstSibling();
            slotRect.anchorMin = Vector2.zero;
            slotRect.anchorMax = Vector2.one;
            slotRect.offsetMin = slotRect.offsetMax = Vector2.zero;
            slotRect.localScale = Vector3.one;

            var art = new GameObject("Artwork", typeof(RectTransform), typeof(RawImage));
            art.layer = gameObject.layer;
            var artRect = (RectTransform)art.transform;
            artRect.SetParent(slotRect, false);
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            artRect.localScale = Vector3.one;

            var raw = art.GetComponent<RawImage>();
            raw.texture = photo;
            raw.color = Color.white;
            raw.raycastTarget = false;

            var fitter = art.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = photo.height > 0 ? photo.width / (float)photo.height : 16f / 9f;
        }

        private void Start()
        {
            if (!pausedGame) Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (audioMixer != null) SettingsManager.BindMixer(audioMixer);
            if (creditsButton != null) creditsButton.gameObject.SetActive(showCreditsButton);

            RefreshPlayFlow();

            if (settingsPanel != null) settingsPanel.SetVisibleImmediate(false);
            if (creditsPanel != null) creditsPanel.SetVisibleImmediate(false);
            if (mainPanel != null)
            {
                mainPanel.SetVisibleImmediate(false);
                mainPanel.Show();
            }
        }

        private void OnEnable() => SaveSystemManager.SaveChanged += RefreshPlayFlow;
        private void OnDisable() => SaveSystemManager.SaveChanged -= RefreshPlayFlow;

        private void Update()
        {
            if (SceneLoader.IsLoading || !UIInput.CancelPressedThisFrame()) return;

            if (confirmationModal != null && confirmationModal.IsOpen) confirmationModal.Cancel();
            else if (settingsPanel != null && settingsPanel.IsVisible) CloseSettings();
            else if (creditsPanel != null && creditsPanel.IsVisible) CloseCredits();
        }

        public void RefreshPlayFlow()
        {
            bool canContinue = TryReadJourney(out _, out string summary);
            SetActive(continueButton, canContinue);
            SetActive(newGameButton, canContinue);
            SetActive(playButton, !canContinue);
            if (continueBadge) continueBadge.text = summary;

            Button primary = canContinue ? continueButton : playButton;
            if (mainPanel && primary) mainPanel.FirstSelected = primary.gameObject;
        }

        private bool TryReadJourney(out string scene, out string summary)
        {
            scene = string.Empty;
            summary = string.Empty;
            if (pausedGame != null)
            {
                scene = pausedGame.gameObject.scene.name;
                string zone = scene == "Jungle_Work" ? "Whispering Jungle" : scene;
                int items = GameSaveSystem.LoadItems().Count;
                summary = items > 0 ? $"{zone}  ·  {items} {(items == 1 ? "item" : "items")}" : zone;
                return true;
            }
            if (GameSaveSystem.JourneyCompleted) return false;

            if (GameSaveSystem.HasSavedProgress())
            {
                scene = GameSaveSystem.LoadLastScene(newGameScene);
                if (Application.CanStreamedLevelBeLoaded(scene))
                {
                    string zone = scene == "Jungle_Work" ? "Whispering Jungle" : scene;
                    int items = GameSaveSystem.LoadItems().Count;
                    summary = items > 0 ? $"{zone}  ·  {items} {(items == 1 ? "item" : "items")}" : zone;
                    return true;
                }
            }

            SaveData legacy = SaveSystemManager.Load();
            if (legacy == null) return false;
            scene = string.IsNullOrWhiteSpace(legacy.sceneName) ? newGameScene : legacy.sceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            summary = SaveSystemManager.GetSummary(legacy);
            return true;
        }

        #region Button handlers

        private void OnPlay()
        {
            ExplorerSelection.Open(BeginNewGame, playButton ? playButton.gameObject : null);
        }

        private void BeginNewGame()
        {
            ClearJourney();
            StartGame(newGameScene);
        }

        private static void ClearJourney()
        {
            GameSaveSystem.ClearAllSaves();
            SaveSystemManager.DeleteSave();
        }

        private void OnContinue()
        {
            if (SceneLoader.IsLoading) return;
            if (pausedGame != null)
            {
                pausedGame.ResumeFromMainMenu();
                return;
            }
            if (TryReadJourney(out string scene, out _)) StartGame(scene);
            else RefreshPlayFlow();
        }

        private void OnNewGame()
        {
            if (confirmationModal == null)
            {
                OpenNewGameSelection();
                return;
            }

            TryReadJourney(out _, out string summary);
            string progress = !string.IsNullOrEmpty(summary)
                ? $"\n<size=80%><color=#FFD166>{summary}</color></size>"
                : string.Empty;

            confirmationModal.Open(
                "Start a New Adventure?",
                "Your current journey will be washed away by the tide and can't be recovered." + progress,
                "Start Fresh",
                OpenNewGameSelection);
        }

        private void OpenNewGameSelection()
        {
            if (SceneLoader.IsLoading) return;

            // Confirming Start Fresh ends the paused journey. The save change refreshes the menu to Play.
            pausedGame = null;
            ClearJourney();
            Debug.Log("[Sunfall] Start Fresh confirmed. Back returns to Play.");
            ExplorerSelection.Open(() => StartGame(newGameScene), playButton ? playButton.gameObject : null);
        }

        private void OpenSettings()
        {
            if (settingsView != null) settingsView.Refresh();
            SwapPanels(mainPanel, settingsPanel);
        }

        private void CloseSettings()
        {
            SettingsManager.Flush();
            SwapPanels(settingsPanel, mainPanel);
        }

        private void OpenCredits() => SwapPanels(mainPanel, creditsPanel);
        private void CloseCredits() => SwapPanels(creditsPanel, mainPanel);

        private void OnQuit()
        {
            if (confirmBeforeQuit && confirmationModal != null)
            {
                confirmationModal.Open("Leave the Island?", "The lighthouse will wait for your return.", "Quit", QuitApplication, null, "Stay");
                return;
            }
            QuitApplication();
        }

        #endregion

        private void StartGame(string sceneName)
        {
            if (SceneLoader.IsLoading) return;
            SettingsManager.Flush();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            SceneLoader.Load(sceneName);
        }

        private static void QuitApplication()
        {
            SettingsManager.Flush();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void SwapPanels(UIPanelTransition from, UIPanelTransition to)
        {
            if (from != null) from.Hide();
            if (to != null) to.Show();
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null) component.gameObject.SetActive(active);
        }
    }
}

