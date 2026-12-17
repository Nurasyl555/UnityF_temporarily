using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using SunfallHaven.CameraControl;
using SunfallHaven.Core;
using SunfallHaven.Environment;
using SunfallHaven.Inventory;
using SunfallHaven.Interaction;
using SunfallHaven.Respawn;
using SunfallHaven.Saving;

namespace SunfallHaven.UI
{
    public sealed class SunfallInterface : MonoBehaviour
    {
        static readonly Color Ink = new Color32(49, 33, 22, 255);
        static readonly Color Ivory = new Color32(255, 244, 211, 255);
        static readonly Color Pine = new Color32(21, 58, 53, 245);
        static readonly Color Gold = new Color32(251, 196, 92, 255);

        RectTransform screen;
        [SerializeField] RectTransform title, book, pause, victory, hud;
        [SerializeField] Text levelName;
        [SerializeField] Button startButton, helpButton, backButton, resumeButton, restartButton, pauseMenuButton, replayButton, winMenuButton;
        [SerializeField] RawImage machete;
        [SerializeField] Text inventoryText;

        static readonly Color HudSurface = new Color32(34, 18, 44, 185);

        RectTransform settingsPanel, equipmentBox, promptBox, promptKey, toastBox, waterDeath, mouseLookHint;
        TMP_Text objectiveText, promptText, toastText, timerText;
        CanvasGroup hudGroup;
        AnimatedHudElement toastAnim, promptAnim, hintAnim, equipAnim, waterDeathAnim;
        bool waterDeathVisible;
        string lastObjective;
        float objectiveFade = 1f;
        Button waterRetryButton;
        SunfallGameplayTheme gameplayTheme;
        HazardZone[] hazards;
        Text volumeLabel, sensitivityLabel;
        Slider volumeSlider, sensitivitySlider;

        GameFlowManager flow;
        PlayerInventory bag;
        PlayerInteraction interaction;
        PlayerRespawn playerRespawn;
        ThirdPersonCamera thirdPersonCamera;
        JunglePortal junglePortal;
        LighthouseBeacon lighthouseBeacon;
        LighthouseCampfire lighthouseCampfire;
        LighthouseTimer levelTimer;

        float toastTimer;
        string activeSceneName;
        bool isMenu;
        Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SettingsManager.ApplyAudio();
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            switch (scene.name)
            {
                case "MainMenu":
                    if (FindFirstObjectByType<MainMenuController>() != null) break;
                    var menuPrefab = Resources.Load<GameObject>("SunfallMainMenu");
                    if (menuPrefab != null)
                    {
                        Instantiate(menuPrefab);
                        break;
                    }
                    goto case "Beach";
                case "Beach":
                case "Jungle_Work":
                case "Lighthouse":
                    if (FindFirstObjectByType<SunfallInterface>()) break;
                    var layout = Resources.Load<SunfallInterface>("SunfallLayout");
                    if (layout) Instantiate(layout);
                    else new GameObject("Sunfall Interface").AddComponent<SunfallInterface>();
                    break;
            }
        }

        void Start()
        {
            SettingsManager.ApplyAudio();
            activeSceneName = SceneManager.GetActiveScene().name;
            isMenu = activeSceneName == "MainMenu";

            if (isMenu)
            {
                var menuController = FindFirstObjectByType<MainMenuController>();
                if (menuController == null)
                {
                    var menuPrefab = Resources.Load<GameObject>("SunfallMainMenu");
                    if (menuPrefab != null)
                    {
                        Instantiate(menuPrefab);
                        menuController = FindFirstObjectByType<MainMenuController>();
                    }
                }
                if (menuController != null)
                {
                    if (!FindFirstObjectByType<EventSystem>())
                    {
                        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                    }
                    gameObject.SetActive(false);
                    return;
                }
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var existingCanvas = GetComponentInChildren<Canvas>(true);
            if (existingCanvas != null)
            {
                screen = (RectTransform)existingCanvas.transform;
            }
            else
            {
                CreateCanvas();
            }

            if (!FindFirstObjectByType<EventSystem>())
            {
                new GameObject("Interface Input", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);
            }

            bool loadedFromPrefab = title != null && hud != null;

            if (loadedFromPrefab)
            {
                ShowPage(isMenu ? "Main menu" : "HUD");
            }

            settingsPanel = BuildSettingsPanel();

            if (isMenu)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (loadedFromPrefab)
                {
                    if (startButton) startButton.onClick.AddListener(NewGame);
                    if (helpButton && book) helpButton.onClick.AddListener(() => book.gameObject.SetActive(true));
                    if (backButton && book) backButton.onClick.AddListener(() => book.gameObject.SetActive(false));
                }
                else
                {
                    title = BuildCover(false);
                }
                settingsPanel.SetAsLastSibling();
                return;
            }

            flow = FindFirstObjectByType<GameFlowManager>();
            if (!flow) flow = gameObject.AddComponent<GameFlowManager>();
            bag = FindFirstObjectByType<PlayerInventory>();
            interaction = FindFirstObjectByType<PlayerInteraction>();
            playerRespawn = FindFirstObjectByType<PlayerRespawn>();
            thirdPersonCamera = FindFirstObjectByType<ThirdPersonCamera>();
            junglePortal = FindFirstObjectByType<JunglePortal>();
            lighthouseBeacon = FindFirstObjectByType<LighthouseBeacon>();
            lighthouseCampfire = FindFirstObjectByType<LighthouseCampfire>();
            bool resetTimerOnRespawn = activeSceneName == "Beach" || activeSceneName == "Jungle_Work";
            if (resetTimerOnRespawn || activeSceneName == "Lighthouse")
            {
                levelTimer = FindFirstObjectByType<LighthouseTimer>();
                if (!levelTimer) levelTimer = gameObject.AddComponent<LighthouseTimer>();
                if (resetTimerOnRespawn && playerRespawn)
                    playerRespawn.OnPlayerRespawned += levelTimer.ResetCountdown;
            }

            if (interaction) interaction.SetDebugPromptEnabled(false);
            if (playerRespawn) playerRespawn.SetDebugBannerEnabled(false);

            if (loadedFromPrefab)
            {
                if (resumeButton) resumeButton.onClick.AddListener(flow.ResumeGame);
                if (restartButton) restartButton.onClick.AddListener(flow.RestartLevel);
                if (pauseMenuButton) pauseMenuButton.onClick.AddListener(Menu);
            }
            else
            {
                pause = BuildPausePanel();
                victory = BuildCover(true);
            }

            gameplayTheme = Resources.Load<SunfallGameplayTheme>("SunfallGameplayTheme");
            hazards = FindObjectsByType<HazardZone>(FindObjectsSortMode.None);
            BuildGameplayHud();
            ShowPage("HUD");

            if (activeSceneName == "Lighthouse")
            {
                var victoryPrefab = Resources.Load<GameObject>("SunfallVictory");
                if (victoryPrefab && victoryPrefab.TryGetComponent<SunfallVictoryView>(out var victoryView))
                {
                    var view = Instantiate(victoryView, screen, false);
                    view.gameObject.SetActive(false);
                    if (victory) victory.gameObject.SetActive(false);
                    victory = (RectTransform)view.transform;
                    replayButton = view.ReplayButton;
                    winMenuButton = view.MainMenuButton;
                }
            }

            if (replayButton) replayButton.onClick.AddListener(NewGame);
            if (winMenuButton) winMenuButton.onClick.AddListener(Menu);

            if (playerRespawn && System.Array.Exists(hazards, hazard => hazard && hazard.IsWater))
            {
                BuildWaterDeath();
                playerRespawn.OnWaterDeathRequested += ShowWaterDeath;
            }

            settingsPanel.SetAsLastSibling();

            if (pause && victory)
            {
                flow.BindInterface(pause.gameObject, victory.gameObject);
            }
            flow.OnPauseChanged += PauseChanged;
            flow.OnVictory += Won;
            ScenePortal.OnAnyPortalBlocked += ShowWarningToast;
            LighthouseBeacon.OnAnyBeaconActivated += ShowAccentToast;
            PlayerRespawn.OnAnyRespawnBannerRequested += ShowRespawnToast;
            IslandProgressionBarrier.OnAnyBarrierMessage += ShowWarningToast;
        }

        void CreateCanvas()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1440, 810);
            scale.matchWidthOrHeight = .55f;
            screen = (RectTransform)canvas.transform;
        }

        void BuildLevelPanels(string level)
        {
            hud = Layer("HUD");
            var badge = Box(hud, "Location", .026f, .86f, .36f, .966f, Pine);
            Label(badge, "SUNFALL HAVEN", .06f, .54f, .96f, .94f, 15, Gold);
            levelName = Label(badge, level == "Jungle_Work" ? "Jungle" : level, .06f, .04f, .96f, .57f, 28, Ivory);
            var slot = Box(hud, "Equipment", .75f, .875f, .975f, .966f, Pine);
            machete = Picture(slot, "Machete", .03f, .1f, .29f, .9f, true);
            inventoryText = Label(slot, "", .30f, .05f, .99f, .95f, 20, Ivory);

            pause = BuildPausePanel();
            victory = BuildCover(true);
        }

        void BuildGameplayHud()
        {
            if (hud) hud.gameObject.SetActive(false);
            hud = Layer("Gameplay HUD");
            hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
            hudGroup.alpha = 0f;

            // Single compact top-left card: region title + short 1-line goal.
            var goal = HudPanel(hud, "Objective", .016f, .902f, .280f, .978f);
            var region = activeSceneName == "Jungle_Work" ? "Jungle" : activeSceneName;
            GameplayLabel(goal, region.ToUpperInvariant(), .05f, .54f, .95f, .90f, 13,
                SunfallGameplayTheme.Gold, heading: true);
            objectiveText = GameplayLabel(goal, "", .05f, .10f, .95f, .54f, 15, SunfallGameplayTheme.Cream);
            lastObjective = null;
            objectiveFade = 1f;

            if (levelTimer)
            {
                var timer = HudPanel(hud, "Timer", .882f, .932f, .985f, .978f);
                timerText = GameplayLabel(timer, "", .07f, .12f, .93f, .88f, 15,
                    SunfallGameplayTheme.Gold, center: true, heading: true);
            }

            float equipBottom = levelTimer ? .880f : .932f;
            float equipTop = levelTimer ? .922f : .978f;
            equipmentBox = HudPanel(hud, "Equipment", .882f, equipBottom, .985f, equipTop);
            GameplayLabel(equipmentBox, "MACHETE", .07f, .12f, .93f, .88f, 12,
                SunfallGameplayTheme.Cream, center: true, heading: true);
            equipAnim = new AnimatedHudElement(equipmentBox, new Vector2(14f, 0f), 0.92f, 0.24f, 0.30f);

            promptBox = HudPointPanel(hud, "Prompt", new Vector2(0.5f, 0.125f), new Vector2(200f, 38f));
            promptKey = Rect(promptBox, "Interact Key", 0f, 0.5f, 0f, 0.5f);
            promptKey.pivot = new Vector2(0f, 0.5f);
            promptKey.anchoredPosition = new Vector2(9f, 0f);
            promptKey.sizeDelta = new Vector2(24f, 24f);
            gameplayTheme.Surface(promptKey, SunfallGameplayTheme.Gold);
            GameplayLabel(promptKey, "E", .06f, .06f, .94f, .94f, 14,
                SunfallGameplayTheme.Panel, center: true, heading: true);
            promptKey.gameObject.SetActive(false);
            promptText = GameplayLabel(promptBox, "", 0f, 0f, 1f, 1f, 14,
                SunfallGameplayTheme.Cream, center: true);
            promptAnim = new AnimatedHudElement(promptBox, new Vector2(0f, -12f), 0.95f, 0.16f, 0.26f);

            toastBox = HudPointPanel(hud, "Toast", new Vector2(0.5f, 0.955f), new Vector2(220f, 38f));
            toastText = GameplayLabel(toastBox, "", 0f, 0f, 1f, 1f, 14,
                SunfallGameplayTheme.Cream, center: true);
            toastText.rectTransform.offsetMin = new Vector2(16f, 4f);
            toastText.rectTransform.offsetMax = new Vector2(-16f, -4f);
            toastAnim = new AnimatedHudElement(toastBox, new Vector2(0f, 16f), 0.94f, 0.22f, 0.55f);

            if (thirdPersonCamera && !Application.isMobilePlatform)
            {
                mouseLookHint = HudPanel(hud, "Mouse Look Hint", .41f, .022f, .59f, .056f);
                GameplayLabel(mouseLookHint, "LMB: Look  ·  Esc: Pause", .05f, .08f, .95f, .92f, 12,
                    SunfallGameplayTheme.Cream, center: true);
                hintAnim = new AnimatedHudElement(mouseLookHint, new Vector2(0f, -10f), 0.96f, 0.22f, 0.32f);
            }
        }

        void BuildWaterDeath()
        {
            waterDeath = Layer("Water Defeat");
            Box(waterDeath, "Shade", 0f, 0f, 1f, 1f, new Color32(22, 12, 32, 205));
            var card = GameplayPanel(waterDeath, "Defeat Card", .235f, .235f, .765f, .765f);
            var border = card.gameObject.AddComponent<Outline>();
            border.effectColor = new Color32(255, 241, 214, 105);
            border.effectDistance = new Vector2(2f, -2f);
            GameplayLabel(card, "YOU FELL INTO THE WATER", .11f, .62f, .89f, .90f, 45,
                SunfallGameplayTheme.Gold, center: true, heading: true);
            string retry = playerRespawn.RestartsSceneOnDeath ? "Try again to restart the level." : "Try again to return to your last checkpoint.";
            GameplayLabel(card, $"The water is fatal. {retry}", .10f, .45f, .90f, .60f, 21,
                SunfallGameplayTheme.Cream, center: true);
            waterRetryButton = GameplayButton(card, "TRY AGAIN", .12f, .247f, .88f, .408f,
                SunfallGameplayTheme.Coral, RetryWaterDeath);
            GameplayButton(card, "MAIN MENU", .12f, .07f, .88f, .211f, SunfallGameplayTheme.ButtonSecondary, Menu);
            waterDeathAnim = new AnimatedHudElement(waterDeath, Vector2.zero, 0.96f, 0.24f, 0.20f, allowRaycasts: true);
            waterDeathVisible = false;
        }

        void ShowWaterDeath()
        {
            flow.ShowDefeat();
            if (settingsPanel) settingsPanel.gameObject.SetActive(false);
            waterDeathVisible = true;
            waterDeath.gameObject.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(waterRetryButton.gameObject);
        }

        void RetryWaterDeath()
        {
            waterRetryButton.interactable = false;
            if (playerRespawn.RestartsSceneOnDeath)
            {
                playerRespawn.RetryWaterDeath();
                return;
            }

            playerRespawn.RetryWaterDeath();
            waterDeathVisible = false;
            flow.ResumeAfterDefeat();
            waterRetryButton.interactable = true;
        }

        RectTransform BuildPausePanel()
        {
            var page = Layer("Pause");
            Shade(page);
            var frame = Picture(page, "Frame", .24f, .10f, .76f, .90f, false).rectTransform;
            Label(frame, "Paused", .13f, .69f, .87f, .86f, 46, Ink, true);
            resumeButton = ButtonAt(frame, "Resume", .28f, .55f, .72f, .66f, flow != null ? flow.ResumeGame : null);
            restartButton = ButtonAt(frame, "Restart level", .28f, .42f, .72f, .53f, flow != null ? flow.RestartLevel : null);
            ButtonAt(frame, "Settings", .28f, .29f, .72f, .40f, OpenSettings);
            pauseMenuButton = ButtonAt(frame, "Main menu", .28f, .16f, .72f, .27f, Menu);
            return page;
        }

        RectTransform BuildSettingsPanel()
        {
            var page = Layer("Settings");
            Shade(page);
            var frame = Picture(page, "Frame", .22f, .10f, .78f, .90f, false).rectTransform;
            Label(frame, "Settings", .13f, .69f, .87f, .86f, 44, Ink, true);

            float savedVol = SettingsManager.Current.masterVolume;
            float savedSens = SettingsManager.GameplayMouseSensitivity;
            float minSens = SettingsManager.MinSensitivity * SettingsManager.GameplaySensitivityScale;
            float maxSens = SettingsManager.MaxSensitivity * SettingsManager.GameplaySensitivityScale;

            volumeLabel = Label(frame, "", .18f, .57f, .82f, .65f, 22, Ink, true);
            volumeSlider = SliderAt(frame, "VolumeSlider", .20f, .50f, .80f, .56f, 0f, 1f, savedVol, OnVolumeChanged);
            UpdateVolumeLabel(savedVol);

            sensitivityLabel = Label(frame, "", .18f, .39f, .82f, .47f, 22, Ink, true);
            sensitivitySlider = SliderAt(frame, "SensitivitySlider", .20f, .32f, .80f, .38f, minSens, maxSens, savedSens, OnSensitivityChanged);
            UpdateSensitivityLabel(savedSens);

            ButtonAt(frame, "Back", .30f, .15f, .70f, .26f, CloseSettings);
            page.gameObject.SetActive(false);
            return page;
        }

        public void ShowPage(string page)
        {
            if (title) title.gameObject.SetActive(page == "Main menu" || page == "How to play");
            if (book) book.gameObject.SetActive(page == "How to play");
            if (hud) hud.gameObject.SetActive(page == "HUD");
            if (pause) pause.gameObject.SetActive(page == "Pause");
            if (victory) victory.gameObject.SetActive(page == "Victory");
        }

#if UNITY_EDITOR
        public void CreateEditableLayout()
        {
            CreateCanvas();
            title = BuildCover(false);
            BuildLevelPanels("Beach");
            if (inventoryText) inventoryText.text = "Machete equipped";
            ShowPage("Main menu");
        }
#endif

        RectTransform BuildCover(bool won)
        {
            var page = Layer(won ? "Victory" : "Title");
            Picture(page, won ? "Treasure" : "Island", 0, 0, 1, 1, false, true);

            float cardBottom = won ? .17f : .08f;
            float cardTop = won ? .81f : .92f;
            var card = Box(page, "Menu", won ? .53f : .055f, cardBottom, won ? .95f : .455f, cardTop, new Color32(16, 42, 42, 238));

            if (won)
            {
                Label(card, "LIGHTHOUSE", .10f, .78f, .94f, .90f, 18, Gold);
                Label(card, "Treasure found!", .10f, .54f, .94f, .78f, 54, Ivory);
                Label(card, "The island’s treasure is yours.", .10f, .43f, .94f, .56f, 21, Ivory);
                replayButton = ButtonAt(card, "Play again", .10f, .24f, .90f, .38f);
                winMenuButton = ButtonAt(card, "Main menu", .10f, .07f, .90f, .20f);
                return page;
            }

            Label(card, "ISLAND ADVENTURE", .10f, .84f, .94f, .93f, 17, Gold);
            Label(card, "Sunfall Haven", .10f, .66f, .94f, .84f, 50, Ivory);
            Label(card, "Follow the island trail to the lighthouse.", .10f, .58f, .94f, .67f, 20, Ivory);

            startButton = ButtonAt(card, "Play", .10f, .45f, .90f, .55f, NewGame);
            ButtonAt(card, "Settings", .10f, .23f, .90f, .33f, OpenSettings);
            helpButton = ButtonAt(card, "How to play", .10f, .12f, .90f, .22f, () => { if (book) book.gameObject.SetActive(true); });
            ButtonAt(card, "Quit", .10f, .02f, .90f, .105f, QuitGame);

            book = Layer("How to play");
            Shade(book);
            var frame = Picture(book, "Frame", .20f, .10f, .80f, .90f, false).rectTransform;
            Label(frame, "How to play", .13f, .62f, .87f, .83f, 44, Ink, true);
            Label(frame, "WASD   Move       Shift   Sprint\nSpace   Jump       E   Interact\nMouse   Look       Esc   Pause", .15f, .32f, .85f, .63f, 25, Ink, true);
            backButton = ButtonAt(frame, "Back", .32f, .15f, .68f, .28f, () => { if (book) book.gameObject.SetActive(false); });
            book.gameObject.SetActive(false);

            return page;
        }

        void Update()
        {
            if (isMenu) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (toastTimer > 0f)
            {
                toastTimer -= dt;
            }
            toastAnim?.Tick(toastTimer > 0f, dt);
            waterDeathAnim?.Tick(waterDeathVisible, dt);

            if (!hud || !hud.gameObject.activeSelf) return;

            if (hudGroup && hudGroup.alpha < 1f)
            {
                hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, 1f, dt / 0.32f);
            }

            bool equipped = bag && bag.HasItem("Machete");
            equipAnim?.Tick(equipped, dt);

            UpdateObjectiveText(equipped, dt);
            UpdateInteractionPrompt(dt);
            UpdateTimerDisplay();
            if (hintAnim != null)
            {
                bool showHint = Mouse.current != null && Cursor.lockState != CursorLockMode.Locked && !SceneLoader.IsLoading;
                hintAnim.Tick(showHint, dt);
            }
        }

        void UpdateTimerDisplay()
        {
            if (!timerText || !levelTimer) return;
            timerText.text = levelTimer.GetFormattedTime();
            timerText.color = levelTimer.RemainingSeconds <= 20f
                ? (Color)new Color32(255, 143, 123, 255)
                : SunfallGameplayTheme.Gold;
        }

        void UpdateObjectiveText(bool hasMachete, float dt)
        {
            if (!objectiveText) return;

            string next = objectiveText.text;
            if (activeSceneName == "Beach")
            {
                next = hasMachete
                    ? "Enter the Jungle portal"
                    : "Find the Machete";
            }
            else if (activeSceneName == "Jungle_Work")
            {
                int cutCount = 0;
                int totalCount = 0;
                if (junglePortal != null)
                {
                    junglePortal.GetProgress(out cutCount, out totalCount);
                }
                else
                {
                    CuttableTree.GetGoalProgress(out cutCount, out totalCount);
                }

                next = cutCount < totalCount
                    ? $"Cut trees ({cutCount}/{totalCount}) · Hide in firs"
                    : "Reach Lighthouse portal";
            }
            else if (activeSceneName == "Lighthouse")
            {
                bool campfireBurning = (lighthouseCampfire != null && !lighthouseCampfire.IsOut)
                    || (lighthouseBeacon != null && lighthouseBeacon.CampfireStillBurning);

                CuttableTree.GetGroupProgress("Island1", out int cut1, out int total1);
                bool palmsRemaining = total1 > 0 && cut1 < total1;

                if (campfireBurning || palmsRemaining)
                {
                    if (campfireBurning && palmsRemaining)
                        next = $"Put out fire, cut palms ({cut1}/{total1})";
                    else if (campfireBurning)
                        next = "Put out the campfire";
                    else
                        next = $"Cut palms ({cut1}/{total1})";
                }
                else
                {
                    CuttableTree.GetGroupProgress("Island2", out int cut2, out int total2);
                    if (total2 > 0 && cut2 < total2)
                    {
                        next = $"Cut pines on Island 2 ({cut2}/{total2})";
                    }
                    else
                    {
                        bool lit = lighthouseBeacon != null && lighthouseBeacon.IsActivated;
                        next = lit
                            ? "Open the Treasure Chest"
                            : "Pull the Lighthouse lever";
                    }
                }
            }

            if (next != lastObjective)
            {
                bool hadPrevious = !string.IsNullOrEmpty(lastObjective);
                lastObjective = next;
                objectiveText.text = next;
                if (hadPrevious) objectiveFade = 0.2f;
            }

            if (objectiveFade < 1f)
            {
                objectiveFade = Mathf.MoveTowards(objectiveFade, 1f, dt / 0.28f);
                float eased = 1f - Mathf.Pow(1f - objectiveFade, 2f);
                Color c = SunfallGameplayTheme.Cream;
                c.a = eased;
                objectiveText.color = c;
            }
        }

        void UpdateInteractionPrompt(float dt)
        {
            if (!promptBox || !promptText) return;

            string current = interaction != null ? interaction.CurrentPrompt : string.Empty;
            bool show = !string.IsNullOrEmpty(current);

            if (show)
            {
                const string pressPrefix = "Press E to ";
                const string keyPrefix = "[E] ";
                string action = null;
                if (current.StartsWith(pressPrefix, System.StringComparison.OrdinalIgnoreCase))
                {
                    action = current.Substring(pressPrefix.Length);
                }
                else if (current.StartsWith(keyPrefix, System.StringComparison.Ordinal))
                {
                    action = current.Substring(keyPrefix.Length);
                }

                bool showKey = !string.IsNullOrEmpty(action);
                string display = showKey ? char.ToUpperInvariant(action[0]) + action.Substring(1) : current;
                if (promptKey.gameObject.activeSelf != showKey)
                {
                    promptKey.gameObject.SetActive(showKey);
                }
                promptText.alignment = showKey ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                promptText.rectTransform.offsetMin = new Vector2(showKey ? 41f : 14f, 4f);
                promptText.rectTransform.offsetMax = new Vector2(-14f, -4f);
                promptText.text = display;
                float textWidth = promptText.GetPreferredValues(display).x;
                float boxWidth = Mathf.Clamp(textWidth + (showKey ? 56f : 28f), 108f, 560f);
                promptBox.sizeDelta = new Vector2(boxWidth, 38f);
            }

            promptAnim?.Tick(show, dt);
        }

        void OpenSettings()
        {
            float savedVol = SettingsManager.Current.masterVolume;
            float savedSens = SettingsManager.GameplayMouseSensitivity;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(savedVol);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(savedSens);
            UpdateVolumeLabel(savedVol);
            UpdateSensitivityLabel(savedSens);
            if (settingsPanel) settingsPanel.gameObject.SetActive(true);
        }

        void CloseSettings()
        {
            SaveCurrentSettings();
            SettingsManager.Flush();
            if (settingsPanel) settingsPanel.gameObject.SetActive(false);
        }

        void OnVolumeChanged(float value)
        {
            SettingsManager.SetMasterVolume(value);
            UpdateVolumeLabel(SettingsManager.Current.masterVolume);
        }

        void OnSensitivityChanged(float value)
        {
            SettingsManager.SetGameplayMouseSensitivity(value);
            float applied = SettingsManager.GameplayMouseSensitivity;
            if (thirdPersonCamera == null)
            {
                thirdPersonCamera = FindFirstObjectByType<ThirdPersonCamera>();
            }
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.SetMouseSensitivity(applied);
            }

            UpdateSensitivityLabel(applied);
        }

        void SaveCurrentSettings()
        {
            if (volumeSlider != null) SettingsManager.SetMasterVolume(volumeSlider.value);
            if (sensitivitySlider != null) SettingsManager.SetGameplayMouseSensitivity(sensitivitySlider.value);
        }

        void UpdateVolumeLabel(float value)
        {
            if (volumeLabel) volumeLabel.text = $"Master Volume: {Mathf.RoundToInt(value * 100f)}%";
        }

        void UpdateSensitivityLabel(float value)
        {
            if (sensitivityLabel) sensitivityLabel.text = $"Mouse Sensitivity: {value:F2}";
        }

        void ShowWarningToast(string msg) => ShowToast(msg, SunfallGameplayTheme.Gold, 1.8f);
        void ShowAccentToast(string msg) => ShowToast(msg, SunfallGameplayTheme.Cream, 2.4f);
        void ShowRespawnToast() => ShowToast("Checkpoint", SunfallGameplayTheme.Cream, 1.15f);

        void ShowToast(string msg, Color color, float duration)
        {
            if (!toastBox || !toastText || string.IsNullOrEmpty(msg)) return;
            toastText.text = msg;
            toastText.color = color;
            float textWidth = toastText.GetPreferredValues(msg).x;
            toastBox.sizeDelta = new Vector2(Mathf.Clamp(textWidth + 34f, 128f, 580f), 38f);
            toastTimer = duration;
            toastAnim?.Retrigger();
        }

        void PauseChanged(bool paused)
        {
            if (hud)
            {
                hud.gameObject.SetActive(!paused);
                if (!paused && hudGroup) hudGroup.alpha = 0f;
            }
            if (interaction) interaction.enabled = !paused;
            if (!paused && settingsPanel) settingsPanel.gameObject.SetActive(false);
        }

        void Won() => PauseChanged(true);

        void OnDestroy()
        {
            ScenePortal.OnAnyPortalBlocked -= ShowWarningToast;
            LighthouseBeacon.OnAnyBeaconActivated -= ShowAccentToast;
            PlayerRespawn.OnAnyRespawnBannerRequested -= ShowRespawnToast;
            IslandProgressionBarrier.OnAnyBarrierMessage -= ShowWarningToast;
            if (playerRespawn)
            {
                playerRespawn.OnWaterDeathRequested -= ShowWaterDeath;
                if (levelTimer) playerRespawn.OnPlayerRespawned -= levelTimer.ResetCountdown;
            }

            if (!flow) return;
            flow.OnPauseChanged -= PauseChanged;
            flow.OnVictory -= Won;
        }

        static void NewGame()
        {
            ExplorerSelection.Open(() =>
            {
                GameSaveSystem.ClearAllSaves();
                Load("Beach");
            });
        }

        public void SetMenuCover(bool covered)
        {
            if (!screen) return;
            if (!screen.TryGetComponent<CanvasGroup>(out var group))
                group = screen.gameObject.AddComponent<CanvasGroup>();
            group.alpha = covered ? 0f : 1f;
            group.interactable = group.blocksRaycasts = !covered;
            if (covered || !EventSystem.current) return;
            if (flow.IsDefeated && waterRetryButton)
                EventSystem.current.SetSelectedGameObject(waterRetryButton.gameObject);
            else if (flow.IsVictory && replayButton)
                EventSystem.current.SetSelectedGameObject(replayButton.gameObject);
        }

        void Menu()
        {
            if (flow) flow.LoadMainMenu();
            else Load("MainMenu");
        }

        static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        static void QuitGame()
        {
            Debug.Log("[SunfallUI] QuitGame called.");
            Application.Quit();
        }

        RectTransform Layer(string name) => Rect(screen, name, 0, 0, 1, 1);

        RectTransform GameplayPanel(RectTransform parent, string name, float x, float y, float right, float top)
        {
            var rect = Rect(parent, name, x, y, right, top);
            gameplayTheme.Surface(rect, SunfallGameplayTheme.Panel);
            return rect;
        }

        RectTransform HudPanel(RectTransform parent, string name, float x, float y, float right, float top)
        {
            var rect = Rect(parent, name, x, y, right, top);
            var img = gameplayTheme.Surface(rect, HudSurface);
            img.pixelsPerUnitMultiplier = 2.6f;
            return rect;
        }

        RectTransform HudPointPanel(RectTransform parent, string name, Vector2 anchor, Vector2 size)
        {
            var rect = Rect(parent, name, anchor.x, anchor.y, anchor.x, anchor.y);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var img = gameplayTheme.Surface(rect, HudSurface);
            img.pixelsPerUnitMultiplier = 2.6f;
            return rect;
        }

        TMP_Text GameplayLabel(RectTransform parent, string value, float x, float y, float right, float top,
            int size, Color color, bool center = false, bool heading = false)
        {
            var alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            return gameplayTheme.Label(Rect(parent, "Label", x, y, right, top), value, size, color, alignment, heading);
        }

        Button GameplayButton(RectTransform parent, string caption, float x, float y, float right, float top,
            Color color, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, caption, x, y, right, top);
            var image = gameplayTheme.Surface(rect, color, raycast: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            rect.gameObject.AddComponent<UIButtonJuice>();
            GameplayLabel(rect, caption, .07f, .1f, .93f, .9f, 24, SunfallGameplayTheme.Cream,
                center: true, heading: true);
            return button;
        }

        static RectTransform Rect(RectTransform parent, string name, float x, float y, float right, float top)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(x, y);
            r.anchorMax = new Vector2(right, top);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return r;
        }

        static RectTransform Box(RectTransform parent, string name, float x, float y, float right, float top, Color color)
        {
            var r = Rect(parent, name, x, y, right, top);
            r.gameObject.AddComponent<Image>().color = color;
            return r;
        }

        static void Shade(RectTransform page) => Box(page, "Shade", 0, 0, 1, 1, new Color32(11, 30, 31, 185));

        static RawImage Picture(RectTransform parent, string name, float x, float y, float right, float top, bool fit, bool cover = false)
        {
            var slot = Rect(parent, name, x, y, right, top);
            var view = Rect(slot, "Artwork", 0, 0, 1, 1);
            var image = view.gameObject.AddComponent<RawImage>();
            var artwork = SunfallArtwork.Current;
            if (!artwork) artwork = Resources.Load<SunfallArtwork>("SunfallArtwork");
            image.texture = artwork ? artwork.Get(name) : Resources.Load<Texture2D>("SunfallUI/" + name);
            image.raycastTarget = false;
            if ((fit || cover) && image.texture)
            {
                var aspect = view.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = cover ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = (float)image.texture.width / image.texture.height;
            }
            return image;
        }

        Text Label(RectTransform parent, string value, float x, float y, float right, float top, int size, Color color, bool center = false)
        {
            var label = Rect(parent, "Label", x, y, right, top).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = size;
            label.raycastTarget = false;
            return label;
        }

        Button ButtonAt(RectTransform parent, string caption, float x, float y, float right, float top, UnityEngine.Events.UnityAction action = null)
        {
            var r = Box(parent, caption, x, y, right, top, Gold);
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = r.GetComponent<Image>();
            if (action != null) button.onClick.AddListener(action);
            Label(r, caption, .04f, .05f, .96f, .95f, 24, Ink, true);
            return button;
        }

        Slider SliderAt(RectTransform parent, string name, float x, float y, float right, float top, float min, float max, float initial, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var root = Rect(parent, name, x, y, right, top);
            Box(root, "Background", 0f, .32f, 1f, .68f, new Color32(49, 33, 22, 190));

            var fillArea = Rect(root, "Fill Area", .02f, .32f, .98f, .68f);
            var fill = Box(fillArea, "Fill", 0f, 0f, 1f, 1f, Gold);

            var handleArea = Rect(root, "Handle Slide Area", .02f, 0f, .98f, 1f);
            var handle = Box(handleArea, "Handle", 0f, .1f, 0f, .9f, Pine);
            handle.sizeDelta = new Vector2(24f, 0f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(Mathf.Clamp(initial, min, max));
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        sealed class AnimatedHudElement
        {
            readonly RectTransform rect;
            readonly CanvasGroup group;
            readonly Vector2 hiddenOffset;
            readonly float hiddenScale;
            readonly float showDuration;
            readonly float hideDuration;
            readonly bool allowRaycasts;
            float progress;

            public AnimatedHudElement(RectTransform target, Vector2 offset, float scale,
                float fadeInDuration, float fadeOutDuration, bool allowRaycasts = false)
            {
                rect = target;
                hiddenOffset = offset;
                hiddenScale = scale;
                showDuration = Mathf.Max(0.01f, fadeInDuration);
                hideDuration = Mathf.Max(0.01f, fadeOutDuration);
                this.allowRaycasts = allowRaycasts;

                if (!rect.TryGetComponent(out group))
                {
                    group = rect.gameObject.AddComponent<CanvasGroup>();
                }
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
                rect.anchoredPosition = hiddenOffset;
                rect.localScale = Vector3.one * hiddenScale;
                rect.gameObject.SetActive(false);
            }

            public void Retrigger()
            {
                if (!rect) return;
                if (!rect.gameObject.activeSelf)
                {
                    progress = 0f;
                    rect.gameObject.SetActive(true);
                }
                else if (progress > 0.72f)
                {
                    progress = 0.72f;
                }
                Apply(1f - Mathf.Pow(1f - progress, 3f), true);
            }

            public void Tick(bool visible, float dt)
            {
                if (!rect) return;

                if (visible)
                {
                    if (!rect.gameObject.activeSelf) rect.gameObject.SetActive(true);
                    if (progress < 1f)
                    {
                        progress = Mathf.MoveTowards(progress, 1f, dt / showDuration);
                        float eased = 1f - Mathf.Pow(1f - progress, 3f);
                        Apply(eased, true);
                    }
                }
                else if (rect.gameObject.activeSelf)
                {
                    progress = Mathf.MoveTowards(progress, 0f, dt / hideDuration);
                    float eased = progress * progress * (3f - 2f * progress);
                    Apply(eased, false);
                    if (progress <= 0.001f)
                    {
                        rect.gameObject.SetActive(false);
                    }
                }
            }

            void Apply(float t, bool active)
            {
                group.alpha = t;
                if (allowRaycasts)
                {
                    bool interactive = active && t > 0.05f;
                    group.interactable = interactive;
                    group.blocksRaycasts = interactive;
                }
                rect.anchoredPosition = Vector2.LerpUnclamped(hiddenOffset, Vector2.zero, t);
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(hiddenScale, 1f, t);
            }
        }
    }
}
