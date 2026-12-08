using System.Collections.Generic;
using System.IO;
using SunfallHaven.Core;
using SunfallHaven.Presentation;
using SunfallHaven.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SunfallHaven.EditorTools
{
    /// <summary>
    /// One-click builder for the complete Sunfall Haven main menu.
    /// Menu: Tools > Sunfall Haven > Build Main Menu (run it inside the menu scene, e.g. UI_Work).
    /// Generates rounded/gradient sprites + a drop-shadow text material, builds the whole
    /// Canvas hierarchy, wires every reference and saves a prefab to Assets/Prefabs/UI.
    /// </summary>
    public static class SunfallMenuBuilder
    {
        private const string RootName = "SunfallMainMenu";
        private const string PrefabPath = "Assets/Resources/SunfallMainMenu.prefab";
        private const string ArtFolder = "Assets/UI/Art";
        private const string FontFolder = "Assets/UI/Fonts";
        private const string MenuBackgroundPhotoPath = "Assets/SunfallUI/Resources/SunfallUI/Island.png";
        private const string FirstGameplayScene = "Assets/Scenes/Beach.unity";

        // ── Palette ────────────────────────────────────────────────
        private static readonly Color Coral = Hex("#E0533D");
        private static readonly Color Amber = Hex("#E8992C");
        private static readonly Color Gold = Hex("#FFD166");
        private static readonly Color Twilight = Hex("#22102E");
        private static readonly Color TwilightPanel = Hex("#2A1633", 0.85f);
        private static readonly Color Cream = Hex("#FFF1D6");
        private static readonly Color LagoonDeep = Hex("#17809A");
        private static readonly Color Lagoon = Hex("#2EC4B6");

        private enum ButtonStyle { Primary, Secondary, Lagoon, Ghost }

        private static Sprite rounded, gradient, softCircle, knob, checkmark, dropdownArrow, uiMask, inputField, background;
        private static TMP_FontAsset font, titleFont;
        private static Material shadowMaterial, titleShadowMaterial;
        private static Sprite softRect, roundedRing, circle, checkIcon, chevronLeft, chevronRight;
        private static Sprite iconSpeaker, iconMuted, iconMusic, iconSparkle, iconSun, iconMonitor, iconExpand, iconMouse;

        private const string SettingsArtFolder = ArtFolder + "/Settings";
        /// <summary>Sliced pixels-per-unit that turns RoundedRect into a 14 px capsule (slider tracks).</summary>
        private const float TrackPpu = 3.8f;

        [MenuItem("Tools/Sunfall Haven/Build Main Menu", priority = 0)]
        public static void Build()
        {
            if (TMP_Settings.defaultFontAsset == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro needed",
                    "Import TMP essentials first:\nWindow > TextMeshPro > Import TMP Essential Resources", "OK");
                return;
            }

            GameObject existing = GameObject.Find(RootName);
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Rebuild main menu?",
                        $"'{RootName}' already exists in this scene. Replace it?", "Rebuild", "Cancel")) return;
                Undo.DestroyObjectImmediate(existing);
            }

            LoadResources();
            EnsureEventSystem();

            // ── Canvas ─────────────────────────────────────────────
            var root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var controller = root.AddComponent<MainMenuController>();

            // Disable any legacy SunfallInterface baked into MainMenu.unity so it never overlaps the new menu
            var legacyUi = Object.FindFirstObjectByType<SunfallInterface>();
            if (legacyUi != null && legacyUi.gameObject.activeSelf)
            {
                Undo.RecordObject(legacyUi.gameObject, "Disable legacy Sunfall UI in MainMenu");
                legacyUi.gameObject.SetActive(false);
            }

            // Full-screen island background photo from UnityF_temporarily (SunfallArtwork or Island.png)
            var artwork = AssetDatabase.LoadAssetAtPath<SunfallArtwork>("Assets/SunfallUI/Resources/SunfallArtwork.asset");
            Texture2D bgPhoto = artwork != null ? artwork.Get("Island") : null;
            if (bgPhoto == null) bgPhoto = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuBackgroundPhotoPath);
            if (bgPhoto != null)
            {
                RectTransform bgSlot = CreateRect("BackgroundPhoto", root.transform);
                SetAnchors(bgSlot, Vector2.zero, Vector2.one);
                RectTransform artRect = CreateRect("Artwork", bgSlot);
                SetAnchors(artRect, Vector2.zero, Vector2.one);
                var raw = artRect.gameObject.AddComponent<RawImage>();
                raw.texture = bgPhoto;
                raw.color = Color.white;
                raw.raycastTarget = false;
                var fitter = artRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = bgPhoto.height > 0 ? bgPhoto.width / (float)bgPhoto.height : 16f / 9f;
            }

            // Left-side readability gradient (keeps the right side open for the island photo)
            Image vignette = CreateImage("LeftVignette", root.transform, gradient, Hex("#22102E", 0.82f));
            vignette.type = Image.Type.Simple;
            SetAnchors(vignette.rectTransform, new Vector2(0f, 0f), new Vector2(0.58f, 1f));

            // ── Screens ────────────────────────────────────────────
            MainRefs main = BuildMainPanel(root.transform);
            SettingsRefs settings = BuildSettingsPanel(root.transform);
            CreditsRefs credits = BuildCreditsPanel(root.transform);
            ModalRefs modal = BuildModal(root.transform);

            // ── Audio ──────────────────────────────────────────────
            var sound = new GameObject("UISound", typeof(AudioSource), typeof(UISoundPlayer));
            sound.transform.SetParent(root.transform, false);
            sound.GetComponent<AudioSource>().playOnAwake = false;

            // ── Wiring ─────────────────────────────────────────────
            Set(controller, "mainPanel", main.transition);
            Set(controller, "settingsPanel", settings.transition);
            Set(controller, "settingsView", settings.view);
            Set(controller, "creditsPanel", credits.transition);
            Set(controller, "confirmationModal", modal.modal);
            Set(controller, "continueButton", main.continueButton);
            Set(controller, "continueBadge", main.continueBadge);
            Set(controller, "newGameButton", main.newGameButton);
            Set(controller, "playButton", main.playButton);
            Set(controller, "settingsButton", main.settingsButton);
            Set(controller, "creditsButton", main.creditsButton);
            Set(controller, "quitButton", main.quitButton);
            Set(controller, "settingsBackButton", settings.backButton);
            Set(controller, "creditsCloseButton", credits.closeButton);

            Undo.RegisterCreatedObjectUndo(root, "Build Sunfall Main Menu");

            SetupCamera();
            SavePrefab(root);
            EnsureScenesInBuild();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log($"[Sunfall] Main menu built and saved to {PrefabPath}. Press Cmd/Ctrl+S to save the scene, then Play.");
        }

        [MenuItem("Tools/Sunfall Haven/Regenerate Settings Art", priority = 1)]
        private static void RegenerateSettingsArt()
        {
            if (!EditorUtility.DisplayDialog("Regenerate settings art?",
                    $"Deletes {SettingsArtFolder} so the next Build Main Menu regenerates every procedural sprite. Rebuild the menu afterwards.",
                    "Delete & Rebuild", "Cancel")) return;
            if (AssetDatabase.IsValidFolder(SettingsArtFolder)) AssetDatabase.DeleteAsset(SettingsArtFolder);
            Build();
        }

        [MenuItem("Tools/Sunfall Haven/Generate Font Assets", priority = 2)]
        private static void GenerateFontAssetsMenu()
        {
            int created = EnsureProjectFontAssets();
            Debug.Log($"[Sunfall] Font assets ready in {FontFolder} ({created} newly created). Main font: {(FindProjectFont("Unbounded-SemiBold") ?? FindProjectFont("Unbounded"))?.name ?? "default"}.");
        }

        [MenuItem("Tools/Sunfall Haven/Debug/Create Test Save (Jungle, 2 relics)")]
        private static void CreateTestSave()
        {
            Core.SaveSystemManager.SaveProgress(Core.Biome.Jungle, Core.KeyItem.Machete | Core.KeyItem.Flint, "Jungle_Work");
            Debug.Log("[Sunfall] Test save created → menu will show CONTINUE / NEW GAME.");
        }

        [MenuItem("Tools/Sunfall Haven/Debug/Delete Save")]
        private static void DeleteSave()
        {
            Core.SaveSystemManager.DeleteSave();
            Debug.Log("[Sunfall] Save deleted → menu will show PLAY.");
        }

        // ════════════════════════════════════════════════════════════
        #region Screens

        private struct MainRefs
        {
            public UIPanelTransition transition;
            public Button continueButton, newGameButton, playButton, settingsButton, creditsButton, quitButton;
            public TMP_Text continueBadge;
        }

        private static MainRefs BuildMainPanel(Transform parent)
        {
            var refs = new MainRefs();

            RectTransform panel = CreateRect("MainPanel", parent);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.sizeDelta = new Vector2(560f, 0f);
            panel.anchoredPosition = new Vector2(130f, 0f);
            refs.transition = AddTransition(panel, new Vector2(-70f, 0f), 1f, false);

            // Title
            RectTransform titleGroup = CreateRect("TitleGroup", panel);
            titleGroup.anchorMin = titleGroup.anchorMax = new Vector2(0f, 1f);
            titleGroup.pivot = new Vector2(0.5f, 0.5f);
            titleGroup.sizeDelta = new Vector2(560f, 260f);
            titleGroup.anchoredPosition = new Vector2(280f, -235f);
            titleGroup.gameObject.AddComponent<UIFloatingTitle>();

            Image sun = CreateImage("SunGlow", titleGroup, softCircle, Hex("#E8992C", 0.55f));
            sun.type = Image.Type.Simple;
            SetCentered(sun.rectTransform, new Vector2(150f, 40f), new Vector2(300f, 300f));

            TextMeshProUGUI title = CreateText("Title", titleGroup,
                "<color=#FFD166>SUNFALL</color>\n<color=#FFF1D6>HAVEN</color>", 100f, Cream, TextAlignmentOptions.BottomLeft, true, true);
            if (titleFont != null) title.font = titleFont;
            if (titleShadowMaterial != null) title.fontSharedMaterial = titleShadowMaterial;
            title.enableAutoSizing = true;
            title.fontSizeMin = 56f;
            title.fontSizeMax = 100f;
            title.lineSpacing = -20f;
            title.characterSpacing = 2f;
            SetAnchors(title.rectTransform, new Vector2(0f, 0.25f), Vector2.one);

            Image divider = CreateImage("Divider", titleGroup, rounded, Coral, false, 4f);
            divider.rectTransform.anchorMin = divider.rectTransform.anchorMax = new Vector2(0f, 0.2f);
            divider.rectTransform.pivot = new Vector2(0f, 0.5f);
            divider.rectTransform.sizeDelta = new Vector2(140f, 8f);
            divider.rectTransform.anchoredPosition = new Vector2(6f, 0f);

            TextMeshProUGUI tagline = CreateText("Tagline", titleGroup, "A forgotten island awaits...", 28f, Hex("#FFF1D6", 0.8f),
                TextAlignmentOptions.TopLeft, false, true);
            tagline.fontStyle = FontStyles.Italic;
            SetAnchors(tagline.rectTransform, Vector2.zero, new Vector2(1f, 0.15f), 8f, 0f, 0f, 0f);

            // Buttons
            RectTransform stack = CreateRect("ButtonStack", panel);
            stack.anchorMin = stack.anchorMax = new Vector2(0f, 1f);
            stack.pivot = new Vector2(0f, 1f);
            stack.sizeDelta = new Vector2(440f, 580f);
            stack.anchoredPosition = new Vector2(0f, -410f);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            refs.continueButton = CreateButton("ContinueButton", stack, "CONTINUE", ButtonStyle.Primary, 108f, 40f, out TextMeshProUGUI continueLabel);
            SetAnchors(continueLabel.rectTransform, new Vector2(0f, 0.38f), Vector2.one, 0f, 0f, 0f, 2f);
            continueLabel.alignment = TextAlignmentOptions.Bottom;
            refs.continueBadge = CreateText("SaveBadge", refs.continueButton.transform, "Whispering Jungle  ·  2/3 relics", 21f,
                Hex("#FFF1D6", 0.9f), TextAlignmentOptions.Top);
            SetAnchors(refs.continueBadge.rectTransform, Vector2.zero, new Vector2(1f, 0.38f), 12f, 4f, 12f, 0f);

            refs.newGameButton = CreateButton("NewGameButton", stack, "NEW GAME", ButtonStyle.Secondary, 76f, 30f, out _);
            refs.playButton = CreateButton("PlayButton", stack, "PLAY", ButtonStyle.Primary, 100f, 44f, out _);
            refs.settingsButton = CreateButton("SettingsButton", stack, "SETTINGS", ButtonStyle.Lagoon, 76f, 30f, out _);
            refs.creditsButton = CreateButton("CreditsButton", stack, "CREDITS", ButtonStyle.Secondary, 76f, 30f, out _);
            refs.quitButton = CreateButton("QuitButton", stack, "QUIT", ButtonStyle.Ghost, 68f, 28f, out _);

            refs.transition.FirstSelected = refs.playButton.gameObject;

            TextMeshProUGUI footer = CreateText("Footer", panel, "v0.1  ·  Pokedex Lab  ·  Esc to go back", 18f,
                Hex("#FFF1D6", 0.5f), TextAlignmentOptions.BottomLeft);
            footer.rectTransform.anchorMin = footer.rectTransform.anchorMax = new Vector2(0f, 0f);
            footer.rectTransform.pivot = new Vector2(0f, 0f);
            footer.rectTransform.sizeDelta = new Vector2(560f, 30f);
            footer.rectTransform.anchoredPosition = new Vector2(4f, 44f);

            return refs;
        }

        private struct SettingsRefs
        {
            public UIPanelTransition transition;
            public SettingsPanelView view;
            public Button backButton;
        }

        // Horizontal split of every settings row: label block | control block.
        private const float ControlStart = 0.42f;
        private const float SliderEnd = 0.80f;
        private static readonly Color Ink = Hex("#170A20");

        private static SettingsRefs BuildSettingsPanel(Transform parent)
        {
            var refs = new SettingsRefs();

            // ── Layered card ───────────────────────────────────────
            RectTransform panel = CreateRect("SettingsPanel", parent);
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.sizeDelta = new Vector2(920f, 860f);
            panel.anchoredPosition = new Vector2(130f, 0f);
            refs.transition = AddTransition(panel, new Vector2(70f, 0f), 0.97f, false);
            refs.view = panel.gameObject.AddComponent<SettingsPanelView>();

            Image dropShadow = CreateImage("DropShadow", panel, softRect, new Color(0.03f, 0.01f, 0.05f, 0.6f));
            SetAnchors(dropShadow.rectTransform, Vector2.zero, Vector2.one, -30f, -16f, -30f, -44f);

            Image card = CreateImage("Card", panel, rounded, Hex("#2A1633", 0.94f), true);
            SetAnchors(card.rectTransform, Vector2.zero, Vector2.one);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            RectTransform c = card.rectTransform;

            Image sunset = CreateImage("SunsetGlow", c, softCircle, Hex("#E0533D", 0.42f));
            sunset.type = Image.Type.Simple;
            sunset.rectTransform.anchorMin = sunset.rectTransform.anchorMax = new Vector2(1f, 1f);
            sunset.rectTransform.sizeDelta = new Vector2(980f, 820f);
            sunset.rectTransform.anchoredPosition = new Vector2(-70f, 10f);

            Image amberGlow = CreateImage("AmberGlow", c, softCircle, Hex("#E8992C", 0.2f));
            amberGlow.type = Image.Type.Simple;
            amberGlow.rectTransform.anchorMin = amberGlow.rectTransform.anchorMax = new Vector2(0.2f, 1f);
            amberGlow.rectTransform.sizeDelta = new Vector2(640f, 520f);
            amberGlow.rectTransform.anchoredPosition = new Vector2(0f, -40f);

            Image lagoonGlow = CreateImage("LagoonGlow", c, softCircle, Hex("#2EC4B6", 0.1f));
            lagoonGlow.type = Image.Type.Simple;
            lagoonGlow.rectTransform.anchorMin = lagoonGlow.rectTransform.anchorMax = new Vector2(0f, 0f);
            lagoonGlow.rectTransform.sizeDelta = new Vector2(820f, 620f);
            lagoonGlow.rectTransform.anchoredPosition = new Vector2(60f, 20f);

            Image sheen = CreateImage("TopSheen", c, null, Hex("#FFF1D6", 0.07f));
            SetTop(sheen.rectTransform, 0f, 230f, 0f);
            sheen.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, new Color(1f, 1f, 1f, 0f), Color.white);

            // ── Header ─────────────────────────────────────────────
            CreateHeader(card.rectTransform, "SETTINGS");
            TextMeshProUGUI live = CreateText("LiveHint", c, "changes apply instantly", 18f, Hex("#FFF1D6", 0.5f), TextAlignmentOptions.BottomRight);
            live.fontStyle = FontStyles.Italic;
            SetTop(live.rectTransform, 64f, 40f);

            // ── Tab bar (Q / E) ────────────────────────────────────
            SegmentedControl tabBar = CreateSegmented("TabBar", c, new[] { "AUDIO", "GRAPHICS", "CONTROLS" }, 24f, 6f, out _);
            var tabRect = (RectTransform)tabBar.transform;
            tabRect.anchorMin = new Vector2(0f, 1f);
            tabRect.anchorMax = new Vector2(1f, 1f);
            tabRect.pivot = new Vector2(0.5f, 1f);
            tabRect.offsetMin = new Vector2(124f, -218f);
            tabRect.offsetMax = new Vector2(-124f, -152f);
            CreateKeyHint(c, "Q", new Vector2(0f, 1f), new Vector2(90f, -185f));
            CreateKeyHint(c, "E", new Vector2(1f, 1f), new Vector2(-90f, -185f));

            // ── Pages ──────────────────────────────────────────────
            RectTransform pages = CreateRect("Pages", c);
            SetAnchors(pages, Vector2.zero, Vector2.one, 56f, 242f, 56f, 140f);

            RectTransform audioPage = CreateSettingsPage("AudioPage", pages);
            Slider master = CreateSliderRow(audioPage, "Master Volume", "Everything you hear", iconSpeaker, true, SunfallSlider.ValueFormat.Percent, 0f, 1f, 1f);
            Slider music = CreateSliderRow(audioPage, "Music", "Island themes and ambience", iconMusic, true, SunfallSlider.ValueFormat.Percent, 0f, 1f, 0.8f);
            Slider sfx = CreateSliderRow(audioPage, "Sound Effects", "Waves, steps, interface", iconSparkle, true, SunfallSlider.ValueFormat.Percent, 0f, 1f, 0.9f);

            RectTransform graphicsPage = CreateSettingsPage("GraphicsPage", pages);
            SegmentedControl quality = CreateQualityRow(graphicsPage);
            StepperSelector resolution = CreateResolutionRow(graphicsPage, out RectTransform resolutionRow);
            Toggle fullscreen = CreatePillRow(graphicsPage, "Fullscreen", "Borderless window", iconExpand, out RectTransform fullscreenRow);

            RectTransform controlsPage = CreateSettingsPage("ControlsPage", pages);
            Slider sensitivity = CreateSliderRow(controlsPage, "Camera Sensitivity", "How fast the view turns", iconMouse, false, SunfallSlider.ValueFormat.Multiplier,
                SettingsManager.MinSensitivity, SettingsManager.MaxSensitivity, 1f);
            CreateKeyBindingsCard(controlsPage);

            // ── Footer ─────────────────────────────────────────────
            Image divider = CreateImage("FooterDivider", c, null, Hex("#FFF1D6", 0.08f));
            divider.rectTransform.anchorMin = new Vector2(0f, 0f);
            divider.rectTransform.anchorMax = new Vector2(1f, 0f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0f);
            divider.rectTransform.offsetMin = new Vector2(56f, 128f);
            divider.rectTransform.offsetMax = new Vector2(-56f, 130f);

            Button reset = CreateButton("ResetButton", c, "RESET DEFAULTS", ButtonStyle.Ghost, 64f, 22f, out TextMeshProUGUI resetLabel);
            PlaceBottom(reset, new Vector2(0f, 0f), new Vector2(56f, 46f), new Vector2(330f, 64f));
            resetLabel.enableAutoSizing = true;
            resetLabel.fontSizeMin = 14f;
            resetLabel.fontSizeMax = 22f;
            Image timer = CreateImage("TimerBar", reset.transform, rounded, Gold, false, 8f);
            timer.rectTransform.anchorMin = new Vector2(0f, 0f);
            timer.rectTransform.anchorMax = new Vector2(1f, 0f);
            timer.rectTransform.pivot = new Vector2(0f, 0f);
            timer.rectTransform.offsetMin = new Vector2(18f, 8f);
            timer.rectTransform.offsetMax = new Vector2(-18f, 13f);
            timer.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            var resetConfirm = reset.gameObject.AddComponent<ResetConfirmButton>();
            Set(resetConfirm, "background", reset.targetGraphic);
            Set(resetConfirm, "label", resetLabel);
            Set(resetConfirm, "timerBar", timer.rectTransform);
            Set(resetConfirm, "shakeTarget", resetLabel.rectTransform);
            SetColor(resetConfirm, "idleColor", Hex("#22102E", 0.55f));
            SetColor(resetConfirm, "armedColor", Coral);

            refs.backButton = CreateButton("BackButton", c, "BACK", ButtonStyle.Primary, 70f, 30f, out _);
            PlaceBottom(refs.backButton, new Vector2(1f, 0f), new Vector2(-56f, 46f), new Vector2(240f, 70f));
            refs.transition.FirstSelected = refs.backButton.gameObject;

            TextMeshProUGUI hint = CreateText("ShortcutHint", c,
                "<b>ESC</b>  back      <b>Q / E</b>  switch tabs      <b>ARROWS</b>  adjust", 17f, Hex("#FFF1D6", 0.42f), TextAlignmentOptions.Center);
            hint.rectTransform.anchorMin = new Vector2(0f, 0f);
            hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            hint.rectTransform.pivot = new Vector2(0.5f, 0f);
            hint.rectTransform.offsetMin = new Vector2(56f, 10f);
            hint.rectTransform.offsetMax = new Vector2(-56f, 38f);

            // Rim light on top of everything inside the card (outside the mask so it stays crisp).
            Image rim = CreateImage("RimLight", panel, roundedRing, Color.white);
            SetAnchors(rim.rectTransform, Vector2.zero, Vector2.one);
            rim.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Hex("#FFF1D6", 0.06f), Hex("#FFD166", 0.75f));

            UIToast toast = CreateToast(panel);

            // ── Wiring ─────────────────────────────────────────────
            Set(refs.view, "tabBar", tabBar);
            SetArray(refs.view, "pages", new Object[]
            {
                audioPage.GetComponent<CanvasGroup>(), graphicsPage.GetComponent<CanvasGroup>(), controlsPage.GetComponent<CanvasGroup>()
            });
            Set(refs.view, "masterSlider", master);
            Set(refs.view, "musicSlider", music);
            Set(refs.view, "sfxSlider", sfx);
            Set(refs.view, "qualityControl", quality);
            Set(refs.view, "resolutionStepper", resolution);
            Set(refs.view, "fullscreenToggle", fullscreen);
            SetArray(refs.view, "desktopOnlyRows", new Object[] { resolutionRow.gameObject, fullscreenRow.gameObject });
            Set(refs.view, "sensitivitySlider", sensitivity);
            Set(refs.view, "resetButton", resetConfirm);
            Set(refs.view, "toast", toast);

            graphicsPage.gameObject.SetActive(false);
            controlsPage.gameObject.SetActive(false);
            return refs;
        }

        private struct CreditsRefs
        {
            public UIPanelTransition transition;
            public Button closeButton;
        }

        private static CreditsRefs BuildCreditsPanel(Transform parent)
        {
            var refs = new CreditsRefs();
            RectTransform panel = CreatePanelFrame("CreditsPanel", parent, new Vector2(660f, 760f));
            refs.transition = AddTransition(panel, new Vector2(70f, 0f), 1f, false);

            CreateHeader(panel, "CREDITS");

            TextMeshProUGUI by = CreateText("MadeBy", panel, "a game by", 24f, Hex("#FFF1D6", 0.7f), TextAlignmentOptions.TopLeft);
            SetTop(by.rectTransform, 160f, 34f);
            TextMeshProUGUI team = CreateText("TeamName", panel, "POKEDEX LAB", 54f, Lagoon, TextAlignmentOptions.TopLeft, true, true);
            team.characterSpacing = 4f;
            SetTop(team.rectTransform, 192f, 70f);

            RectTransform list = CreateRect("Members", panel);
            SetAnchors(list, Vector2.zero, Vector2.one, 56f, 290f, 56f, 140f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // TODO(team): double-check the role of each member.
            CreateMemberCard(list, "ADELIYA", "Player 1  ·  Programmer", Hex("#FF7A59"));
            CreateMemberCard(list, "ADEMAI", "Player 2  ·  Level Designer", Lagoon);
            CreateMemberCard(list, "NURASYL", "Player 3  ·  UI/UX Designer", Gold);

            refs.closeButton = CreateButton("CloseButton", panel, "CLOSE", ButtonStyle.Primary, 72f, 32f, out _);
            PlaceBottom(refs.closeButton, new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(260f, 72f));
            refs.transition.FirstSelected = refs.closeButton.gameObject;
            return refs;
        }

        private struct ModalRefs
        {
            public ConfirmationModal modal;
        }

        private static ModalRefs BuildModal(Transform parent)
        {
            RectTransform root = CreateRect("ConfirmModal", parent);
            SetAnchors(root, Vector2.zero, Vector2.one);

            Image dimmer = CreateImage("Dimmer", root, null, new Color(0.05f, 0.02f, 0.08f, 0.7f), true);
            SetAnchors(dimmer.rectTransform, Vector2.zero, Vector2.one);

            Image dialog = CreateImage("Dialog", root, rounded, Hex("#2A1633", 0.97f), true);
            SetCentered(dialog.rectTransform, Vector2.zero, new Vector2(780f, 420f));
            AddOutline(dialog.gameObject, Hex("#FFF1D6", 0.5f), 3f);

            Image accent = CreateImage("Accent", dialog.transform, rounded, Coral, false, 4f);
            accent.rectTransform.anchorMin = accent.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            accent.rectTransform.sizeDelta = new Vector2(120f, 8f);
            accent.rectTransform.anchoredPosition = new Vector2(0f, -28f);

            TextMeshProUGUI title = CreateText("Title", dialog.transform, "Start a New Adventure?", 42f, Gold, TextAlignmentOptions.Center, true, true);
            SetTop(title.rectTransform, 50f, 64f, 40f);

            TextMeshProUGUI message = CreateText("Message", dialog.transform, "Your current journey will be lost.", 26f,
                Hex("#FFF1D6", 0.9f), TextAlignmentOptions.Top);
            message.textWrappingMode = TextWrappingModes.Normal;
            SetAnchors(message.rectTransform, Vector2.zero, Vector2.one, 56f, 128f, 56f, 120f);

            Button cancel = CreateButton("CancelButton", dialog.transform, "Cancel", ButtonStyle.Secondary, 72f, 28f, out TextMeshProUGUI cancelLabel);
            PlaceBottom(cancel, new Vector2(0.5f, 0f), new Vector2(-150f, 36f), new Vector2(270f, 72f));
            Button confirm = CreateButton("ConfirmButton", dialog.transform, "Start Fresh", ButtonStyle.Primary, 72f, 28f, out TextMeshProUGUI confirmLabel);
            PlaceBottom(confirm, new Vector2(0.5f, 0f), new Vector2(150f, 36f), new Vector2(270f, 72f));

            UIPanelTransition transition = AddTransition(root, new Vector2(0f, -40f), 0.9f, true);
            Set(transition, "motionTarget", dialog.rectTransform);

            var modal = root.gameObject.AddComponent<ConfirmationModal>();
            Set(modal, "titleText", title);
            Set(modal, "messageText", message);
            Set(modal, "confirmButton", confirm);
            Set(modal, "confirmLabel", confirmLabel);
            Set(modal, "cancelButton", cancel);
            Set(modal, "cancelLabel", cancelLabel);

            return new ModalRefs { modal = modal };
        }

        #endregion

        // ════════════════════════════════════════════════════════════
        #region Widgets

        private static Button CreateButton(string name, Transform parent, string label, ButtonStyle style, float height, float fontSize, out TextMeshProUGUI labelText)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.sizeDelta = new Vector2(420f, height);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;

            Color fill, text = Cream;
            switch (style)
            {
                case ButtonStyle.Primary: fill = Coral; break;
                case ButtonStyle.Lagoon: fill = LagoonDeep; break;
                case ButtonStyle.Ghost: fill = Hex("#22102E", 0.55f); text = Hex("#FFF1D6", 0.85f); break;
                default: fill = TwilightPanel; break;
            }

            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = rounded;
            bg.type = Image.Type.Sliced;
            bg.color = fill;

            // Chunky drop shadow = tactile, toy-like buttons
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Hex("#22102E", 0.75f);
            shadow.effectDistance = new Vector2(0f, -6f);
            if (style != ButtonStyle.Primary) AddOutline(rect.gameObject, Hex("#FFF1D6", 0.28f), 2f);

            Image glow = CreateImage("Glow", rect, rounded, new Color(Gold.r, Gold.g, Gold.b, 0f));

            SetAnchors(glow.rectTransform, Vector2.zero, Vector2.one);

            labelText = CreateText("Label", rect, label, fontSize, text, TextAlignmentOptions.Center, true, true);
            labelText.characterSpacing = 1.5f;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 15f;
            labelText.fontSizeMax = fontSize;
            SetAnchors(labelText.rectTransform, Vector2.zero, Vector2.one, 16f, 0f, 16f, 0f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.97f, 0.92f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.85f, 0.8f, 0.78f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var juice = rect.gameObject.AddComponent<UIButtonJuice>();
            Set(juice, "glow", glow);
            return button;
        }

        private static RectTransform CreatePanelFrame(string name, Transform parent, Vector2 size)
        {
            Image frame = CreateImage(name, parent, rounded, TwilightPanel, true);
            RectTransform rect = frame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(130f, 0f);
            AddOutline(frame.gameObject, Hex("#FFF1D6", 0.45f), 3f);
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -12f);
            return rect;
        }

        private static void CreateHeader(RectTransform panel, string text)
        {
            TextMeshProUGUI header = CreateText("Header", panel, text, 58f, Gold, TextAlignmentOptions.BottomLeft, true, true);
            header.characterSpacing = 6f;
            SetTop(header.rectTransform, 40f, 80f);

            Image bar = CreateImage("HeaderAccent", panel, rounded, Coral, false, 4f);
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(120f, 8f);
            bar.rectTransform.anchoredPosition = new Vector2(58f, -132f);
        }

        private const float RowHeight = 96f;

        private static RectTransform CreateSettingsPage(string name, Transform parent)
        {
            RectTransform page = CreateRect(name, parent);
            SetAnchors(page, Vector2.zero, Vector2.one);
            var layout = page.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(0, 0, 4, 0);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            page.gameObject.AddComponent<CanvasGroup>();
            return page;
        }

        /// <summary>Row card: icon chip, title + subtitle on the left, control area on the right, hover accent.</summary>
        private static RectTransform CreateSettingsRow(Transform parent, string title, string subtitle, Sprite iconSprite,
            bool iconIsButton, out Button iconButton, out Image iconImage)
        {
            Image bg = CreateImage(title.Replace(" ", "") + "Row", parent, rounded, Hex("#170A20", 0.55f), true, 1.5f);
            var element = bg.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = RowHeight;
            RectTransform row = bg.rectTransform;

            Image highlight = CreateImage("Highlight", row, rounded, new Color(Cream.r, Cream.g, Cream.b, 0f), false, 1.5f);
            SetAnchors(highlight.rectTransform, Vector2.zero, Vector2.one);

            Image accent = CreateImage("AccentBar", row, rounded, new Color(1f, 1f, 1f, 0f), false, 8f);
            accent.rectTransform.anchorMin = accent.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.sizeDelta = new Vector2(6f, 44f);
            accent.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            accent.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Coral, Gold);

            Image chip = CreateImage("IconChip", row, circle, Hex("#2A1633"), iconIsButton);
            chip.rectTransform.anchorMin = chip.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            chip.rectTransform.sizeDelta = new Vector2(52f, 52f);
            chip.rectTransform.anchoredPosition = new Vector2(52f, 0f);
            AddOutline(chip.gameObject, Hex("#FFF1D6", 0.16f), 1.5f);

            iconImage = CreateImage("Icon", chip.rectTransform, iconSprite, Hex("#FFF1D6", 0.9f));
            iconImage.preserveAspect = true;
            SetAnchors(iconImage.rectTransform, Vector2.zero, Vector2.one, 12f, 12f, 12f, 12f);

            iconButton = null;
            if (iconIsButton)
            {
                iconButton = chip.gameObject.AddComponent<Button>();
                iconButton.targetGraphic = chip;
                ColorBlock colors = iconButton.colors;
                colors.highlightedColor = Hex("#FFD166");
                colors.pressedColor = Coral;
                colors.selectedColor = Color.white;
                colors.fadeDuration = 0.08f;
                iconButton.colors = colors;
                Navigation nav = iconButton.navigation;
                nav.mode = Navigation.Mode.None; // keyboard focus goes straight to the slider
                iconButton.navigation = nav;
                UIButtonJuice juice = chip.gameObject.AddComponent<UIButtonJuice>();
                SetFloat(juice, "hoverScale", 1.12f);
                SetFloat(juice, "hoverTilt", 6f);
            }

            const float labelLeft = 94f;
            TextMeshProUGUI label = CreateText("Label", row, title, 26f, Hex("#FFF1D6", 0.85f), TextAlignmentOptions.BottomLeft, true);
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMin = 19f;
            label.fontSizeMax = 26f;
            SetAnchors(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(ControlStart, 1f), labelLeft, 12f, 14f, -4f);

            TextMeshProUGUI sub = CreateText("Subtitle", row, subtitle, 17f, Hex("#FFF1D6", 0.5f), TextAlignmentOptions.TopLeft);
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 13f;
            sub.fontSizeMax = 17f;
            SetAnchors(sub.rectTransform, Vector2.zero, new Vector2(ControlStart, 0.5f), labelLeft, 6f, 14f, 10f);

            var hover = row.gameObject.AddComponent<SettingsRowHover>();
            Set(hover, "background", bg);
            Set(hover, "highlight", highlight);
            Set(hover, "accentBar", accent.rectTransform);
            Set(hover, "accentGraphic", accent);
            Set(hover, "label", label);
            return row;
        }

        private static void PlaceControl(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(ControlStart, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(0f, -height * 0.5f);
            rect.offsetMax = new Vector2(-22f, height * 0.5f);
        }

        private static void SetAlphaTint(Selectable selectable, float highlighted, float selected)
        {
            selectable.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = selectable.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, highlighted);
            colors.selectedColor = new Color(1f, 1f, 1f, selected);
            colors.pressedColor = new Color(1f, 1f, 1f, Mathf.Min(1f, selected + 0.1f));
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            selectable.colors = colors;
        }

        private static Slider CreateSliderRow(Transform parent, string title, string subtitle, Sprite icon, bool muteable,
            SunfallSlider.ValueFormat format, float min, float max, float value)
        {
            RectTransform row = CreateSettingsRow(parent, title, subtitle, icon, muteable, out Button iconButton, out Image iconImage);

            RectTransform root = CreateRect("Slider", row);
            root.anchorMin = new Vector2(ControlStart, 0.5f);
            root.anchorMax = new Vector2(SliderEnd, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(0f, 48f);
            root.anchoredPosition = Vector2.zero;
            root.gameObject.AddComponent<UIRaycastArea>(); // the whole 48 px strip is grabbable

            Image track = CreateImage("Track", root, rounded, Ink, false, TrackPpu);
            SetAnchors(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            track.rectTransform.sizeDelta = new Vector2(0f, 14f);
            AddOutline(track.gameObject, Hex("#FFF1D6", 0.12f), 1f);
            for (int i = 1; i <= 3; i++)
            {
                Image tick = CreateImage("Tick" + i, track.rectTransform, null, Hex("#FFF1D6", 0.14f));
                tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(i * 0.25f, 0.5f);
                tick.rectTransform.sizeDelta = new Vector2(2f, 6f);
            }

            // Fill and knob share the same 10 px inset so the fill always ends under the knob centre.
            RectTransform fillArea = CreateRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(10f, -7f);
            fillArea.offsetMax = new Vector2(-10f, 7f);
            Image fill = CreateImage("Fill", fillArea, rounded, Color.white, false, TrackPpu);
            SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one, -10f, 0f, 0f, 0f);
            fill.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Horizontal, Coral, Gold);

            RectTransform handleArea = CreateRect("Handle Slide Area", root);
            SetAnchors(handleArea, Vector2.zero, Vector2.one, 10f, 0f, 10f, 0f);
            RectTransform handle = CreateRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(36f, 0f);

            Image glow = CreateImage("KnobGlow", handle, softCircle, Hex("#FFD166", 0.18f));
            SetCentered(glow.rectTransform, Vector2.zero, new Vector2(96f, 96f));
            Image knobShadow = CreateImage("KnobShadow", handle, circle, new Color(0.05f, 0.02f, 0.08f, 0.5f));
            SetCentered(knobShadow.rectTransform, new Vector2(0f, -3f), new Vector2(36f, 36f));
            Image knobFace = CreateImage("Knob", handle, circle, Cream);
            SetCentered(knobFace.rectTransform, Vector2.zero, new Vector2(34f, 34f));
            knobFace.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Hex("#FFD9A0"), Color.white);
            Image core = CreateImage("Core", knobFace.rectTransform, circle, Coral);
            SetCentered(core.rectTransform, Vector2.zero, new Vector2(12f, 12f));

            var slider = root.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None; // SunfallSlider animates the knob instead
            slider.targetGraphic = knobFace;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.value = value;

            Image badge = CreateImage("ValueBadge", row, rounded, Hex("#2A1633"), false, 2.2f);
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            badge.rectTransform.pivot = new Vector2(1f, 0.5f);
            badge.rectTransform.sizeDelta = new Vector2(104f, 46f);
            badge.rectTransform.anchoredPosition = new Vector2(-22f, 0f);
            AddOutline(badge.gameObject, Hex("#FFD166", 0.35f), 1.5f);
            TextMeshProUGUI valueText = CreateText("Value", badge.rectTransform, "100%", 22f, Gold, TextAlignmentOptions.Center, true);
            SetAnchors(valueText.rectTransform, Vector2.zero, Vector2.one, 6f, 0f, 6f, 0f);

            var view = root.gameObject.AddComponent<SunfallSlider>();
            SetEnum(view, "format", (int)format);
            Set(view, "valueLabel", valueText);
            Set(view, "badge", badge.rectTransform);
            Set(view, "knob", knobFace.rectTransform);
            Set(view, "knobGlow", glow);
            Set(view, "iconButton", iconButton);
            Set(view, "icon", iconImage);
            Set(view, "iconSprite", icon);
            Set(view, "mutedSprite", muteable ? iconMuted : null);
            return slider;
        }

        /// <summary>Pill track with a sliding gradient indicator; one Button per option.</summary>
        private static SegmentedControl CreateSegmented(string name, Transform parent, string[] options, float fontSize, float inset, out Button[] buttons)
        {
            Image track = CreateImage(name, parent, rounded, Hex("#170A20", 0.9f), true, 1.6f);
            AddOutline(track.gameObject, Hex("#FFF1D6", 0.12f), 1.5f);
            RectTransform rect = track.rectTransform;
            var layout = track.gameObject.AddComponent<HorizontalLayoutGroup>();
            int pad = Mathf.RoundToInt(inset);
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = 4f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            Image indicator = CreateImage("Indicator", rect, rounded, Color.white, false, 1.8f);
            indicator.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform ind = indicator.rectTransform;
            ind.anchorMin = new Vector2(0.5f, 0f);
            ind.anchorMax = new Vector2(0.5f, 1f);
            ind.pivot = new Vector2(0.5f, 0.5f);
            ind.sizeDelta = new Vector2(120f, -2f * inset);
            ind.anchoredPosition = Vector2.zero;
            indicator.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Hex("#C8432F"), Amber);
            var indicatorShadow = indicator.gameObject.AddComponent<Shadow>();
            indicatorShadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.6f);
            indicatorShadow.effectDistance = new Vector2(0f, -3f);
            Image shine = CreateImage("Shine", ind, rounded, Hex("#FFF1D6", 0.16f), false, 3f);
            SetAnchors(shine.rectTransform, new Vector2(0f, 0.5f), Vector2.one, 6f, 3f, 6f, 0f);

            buttons = new Button[options.Length];
            var labels = new TMP_Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                Image segment = CreateImage(options[i] + "Segment", rect, rounded, Cream, true, 1.8f);
                var button = segment.gameObject.AddComponent<Button>();
                button.targetGraphic = segment;
                SetAlphaTint(button, 0.07f, 0.1f);

                TextMeshProUGUI label = CreateText("Label", segment.rectTransform, options[i], fontSize, Cream, TextAlignmentOptions.Center, true);
                label.characterSpacing = 1.5f;
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = fontSize;
                SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, 6f, 0f, 6f, 0f);

                UIButtonJuice juice = segment.gameObject.AddComponent<UIButtonJuice>();
                SetFloat(juice, "hoverScale", 1.03f);
                SetFloat(juice, "hoverTilt", 0f);
                SetFloat(juice, "punchStrength", 0.06f);

                buttons[i] = button;
                labels[i] = label;
            }

            var control = track.gameObject.AddComponent<SegmentedControl>();
            Set(control, "indicator", ind);
            SetArray(control, "segments", buttons);
            SetArray(control, "labels", labels);
            return control;
        }

        private static SegmentedControl CreateQualityRow(Transform parent)
        {
            RectTransform row = CreateSettingsRow(parent, "Quality", "Shadows, effects, detail", iconSun, false, out _, out _);
            SegmentedControl control = CreateSegmented("QualitySelector", row, new[] { "LOW", "MEDIUM", "HIGH" }, 19f, 5f, out _);
            PlaceControl((RectTransform)control.transform, 56f);
            return control;
        }

        private static StepperSelector CreateResolutionRow(Transform parent, out RectTransform row)
        {
            row = CreateSettingsRow(parent, "Resolution", "Screen size in pixels", iconMonitor, false, out _, out _);

            Image frame = CreateImage("ResolutionStepper", row, rounded, Hex("#170A20", 0.9f), true, 1.6f);
            AddOutline(frame.gameObject, Hex("#FFF1D6", 0.12f), 1.5f);
            RectTransform rect = frame.rectTransform;
            PlaceControl(rect, 68f);

            Image ring = CreateImage("FocusRing", rect, roundedRing, Gold, false, 1.6f);
            SetAnchors(ring.rectTransform, Vector2.zero, Vector2.one, -3f, -3f, -3f, -3f);

            Button previous = CreateArrowButton("Previous", rect, chevronLeft, new Vector2(0f, 0.5f), new Vector2(34f, 0f));
            Button next = CreateArrowButton("Next", rect, chevronRight, new Vector2(1f, 0.5f), new Vector2(-34f, 0f));

            RectTransform group = CreateRect("ValueGroup", rect);
            SetAnchors(group, Vector2.zero, Vector2.one, 66f, 0f, 66f, 0f);
            TextMeshProUGUI value = CreateText("Value", group, "1920 × 1080", 25f, Cream, TextAlignmentOptions.Center, true);
            value.characterSpacing = 1f;
            SetAnchors(value.rectTransform, new Vector2(0f, 0.42f), Vector2.one, 0f, 4f, 0f, 0f);

            Image chip = CreateImage("CaptionChip", group, rounded, Hex("#2EC4B6", 0.16f), false, 3.5f);
            chip.rectTransform.anchorMin = chip.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            chip.rectTransform.pivot = new Vector2(0.5f, 0f);
            chip.rectTransform.sizeDelta = new Vector2(156f, 22f);
            chip.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            TextMeshProUGUI caption = CreateText("Caption", chip.rectTransform, "16:9", 14f, Lagoon, TextAlignmentOptions.Center, true);
            caption.characterSpacing = 2f;
            SetAnchors(caption.rectTransform, Vector2.zero, Vector2.one);

            var stepper = frame.gameObject.AddComponent<StepperSelector>();
            stepper.targetGraphic = ring;
            SetAlphaTint(stepper, 0.45f, 0.9f);
            Set(stepper, "previousButton", previous);
            Set(stepper, "nextButton", next);
            Set(stepper, "valueLabel", value);
            Set(stepper, "captionLabel", caption);
            Set(stepper, "valueGroup", group);
            return stepper;
        }

        private static Button CreateArrowButton(string name, RectTransform parent, Sprite chevron, Vector2 anchor, Vector2 position)
        {
            Image hit = CreateImage(name + "Arrow", parent, circle, Hex("#FFF1D6", 0.07f), true);
            RectTransform rect = hit.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(48f, 48f);
            rect.anchoredPosition = position;

            Image icon = CreateImage("Chevron", rect, chevron, Gold);
            icon.preserveAspect = true;
            SetAnchors(icon.rectTransform, Vector2.zero, Vector2.one, 12f, 12f, 12f, 12f);

            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            button.transition = Selectable.Transition.None; // StepperSelector dims arrows at the ends
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            UIButtonJuice juice = hit.gameObject.AddComponent<UIButtonJuice>();
            SetFloat(juice, "hoverScale", 1.15f);
            SetFloat(juice, "hoverTilt", 0f);
            return button;
        }

        private static Toggle CreatePillRow(Transform parent, string title, string subtitle, Sprite icon, out RectTransform row)
        {
            row = CreateSettingsRow(parent, title, subtitle, icon, false, out _, out _);

            Image track = CreateImage("PillToggle", row, rounded, Ink, true, 1f);
            RectTransform rect = track.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(ControlStart, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(108f, 52f);
            rect.anchoredPosition = Vector2.zero;
            AddOutline(track.gameObject, Hex("#FFF1D6", 0.16f), 1.5f);

            Image on = CreateImage("OnFill", rect, rounded, new Color(1f, 1f, 1f, 0f), false, 1f);
            SetAnchors(on.rectTransform, Vector2.zero, Vector2.one);
            on.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Horizontal, LagoonDeep, Lagoon);

            Image ring = CreateImage("FocusRing", rect, roundedRing, Gold, false, 1f);
            SetAnchors(ring.rectTransform, Vector2.zero, Vector2.one, -4f, -4f, -4f, -4f);

            RectTransform knob = CreateRect("Knob", rect);
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(42f, 42f);
            Image knobShadow = CreateImage("Shadow", knob, circle, new Color(0.05f, 0.02f, 0.08f, 0.45f));
            SetAnchors(knobShadow.rectTransform, Vector2.zero, Vector2.one, 0f, 3f, 0f, -3f);
            Image knobFace = CreateImage("Face", knob, circle, Cream);
            SetAnchors(knobFace.rectTransform, Vector2.zero, Vector2.one);
            knobFace.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Hex("#FFD9A0"), Color.white);

            TextMeshProUGUI state = CreateText("State", row, "ON", 20f, Lagoon, TextAlignmentOptions.MidlineLeft, true);
            state.characterSpacing = 3f;
            RectTransform stateRect = state.rectTransform;
            stateRect.anchorMin = stateRect.anchorMax = new Vector2(ControlStart, 0.5f);
            stateRect.pivot = new Vector2(0f, 0.5f);
            stateRect.sizeDelta = new Vector2(80f, 40f);
            stateRect.anchoredPosition = new Vector2(126f, 0f);

            var toggle = track.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = ring;
            toggle.graphic = null;
            toggle.isOn = true;
            SetAlphaTint(toggle, 0.45f, 0.9f);

            UIButtonJuice juice = track.gameObject.AddComponent<UIButtonJuice>();
            SetFloat(juice, "hoverScale", 1.04f);
            SetFloat(juice, "hoverTilt", 0f);

            var pill = track.gameObject.AddComponent<PillToggle>();
            Set(pill, "knob", knob);
            Set(pill, "track", track);
            Set(pill, "trackOnOverlay", on);
            Set(pill, "stateLabel", state);
            SetColor(pill, "offTrackColor", Ink);
            return toggle;
        }

        /// <summary>Interactive keyboard map: every keycap sinks and lights up while the real key is held.</summary>
        private static void CreateKeyBindingsCard(Transform parent)
        {
            Image card = CreateImage("KeyBindings", parent, rounded, Hex("#170A20", 0.55f), false, 1.5f);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 300f;
            RectTransform c = card.rectTransform;

            TextMeshProUGUI title = CreateText("Title", c, "TRY THE KEYS", 20f, Lagoon, TextAlignmentOptions.TopLeft, true);
            title.characterSpacing = 4f;
            SetTop(title.rectTransform, 22f, 28f, 30f);
            TextMeshProUGUI hint = CreateText("Hint", c, "press one — its keycap reacts", 17f, Hex("#FFF1D6", 0.5f), TextAlignmentOptions.TopRight);
            hint.fontStyle = FontStyles.Italic;
            SetTop(hint.rectTransform, 24f, 28f, 30f);

            const float cx = 150f;
            CreateKeycap(c, "W", GameKey.W, new Vector2(0f, 1f), new Vector2(cx, -112f), new Vector2(64f, 64f), 24f);
            CreateKeycap(c, "A", GameKey.A, new Vector2(0f, 1f), new Vector2(cx - 72f, -184f), new Vector2(64f, 64f), 24f);
            CreateKeycap(c, "S", GameKey.S, new Vector2(0f, 1f), new Vector2(cx, -184f), new Vector2(64f, 64f), 24f);
            CreateKeycap(c, "D", GameKey.D, new Vector2(0f, 1f), new Vector2(cx + 72f, -184f), new Vector2(64f, 64f), 24f);
            CreateKeyAction(c, "MOVE", new Vector2(cx - 100f, -248f), 200f, TextAlignmentOptions.Center);

            CreateKeycap(c, "SHIFT", GameKey.LeftShift, new Vector2(0f, 1f), new Vector2(395f, -100f), new Vector2(130f, 56f), 20f);
            CreateKeyAction(c, "SPRINT <size=75%><color=#FFF1D680>hold</color></size>", new Vector2(560f, -100f), 220f, TextAlignmentOptions.MidlineLeft);
            CreateKeycap(c, "SPACE", GameKey.Space, new Vector2(0f, 1f), new Vector2(430f, -170f), new Vector2(200f, 56f), 20f);
            CreateKeyAction(c, "JUMP", new Vector2(560f, -170f), 220f, TextAlignmentOptions.MidlineLeft);
            CreateKeycap(c, "MOUSE", GameKey.MouseMove, new Vector2(0f, 1f), new Vector2(395f, -240f), new Vector2(130f, 56f), 20f);
            CreateKeyAction(c, "LOOK AROUND", new Vector2(560f, -240f), 220f, TextAlignmentOptions.MidlineLeft);
        }

        private static void CreateKeyAction(RectTransform parent, string text, Vector2 position, float width, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI label = CreateText("Action", parent, text, 21f, Cream, alignment, true);
            label.characterSpacing = 3f;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, 40f);
            rect.anchoredPosition = position;
        }

        private static void CreateKeycap(RectTransform parent, string text, GameKey key, Vector2 anchor, Vector2 position, Vector2 size, float fontSize)
        {
            float depth = size.y >= 50f ? 7f : 5f;

            RectTransform root = CreateRect(text + "Key", parent);
            root.anchorMin = root.anchorMax = anchor;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = position;

            Image glow = CreateImage("Glow", root, softRect, new Color(Gold.r, Gold.g, Gold.b, 0f));
            SetAnchors(glow.rectTransform, Vector2.zero, Vector2.one, -24f, -24f, -24f, -24f);

            Image side = CreateImage("Side", root, rounded, Hex("#B85A2A"), false, 2.4f);
            SetCentered(side.rectTransform, new Vector2(0f, -depth * 0.5f), new Vector2(size.x, size.y - depth));
            var shadow = side.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.7f);
            shadow.effectDistance = new Vector2(0f, -4f);

            Image face = CreateImage("Face", root, rounded, Cream, false, 2.4f);
            SetCentered(face.rectTransform, new Vector2(0f, depth * 0.5f), new Vector2(size.x, size.y - depth));
            face.gameObject.AddComponent<UIGradient>().Configure(UIGradient.Direction.Vertical, Hex("#F0D9B5"), Color.white);

            TextMeshProUGUI label = CreateText("Label", face.rectTransform, text, fontSize, Twilight, TextAlignmentOptions.Center, true);
            label.characterSpacing = 2f;
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one);

            var view = root.gameObject.AddComponent<KeycapView>();
            SetEnum(view, "key", (int)key);
            Set(view, "face", face.rectTransform);
            Set(view, "faceGraphic", face);
            Set(view, "glow", glow);
            Set(view, "label", label);
            SetFloat(view, "depth", depth);
        }

        private static UIToast CreateToast(RectTransform panel)
        {
            Image pill = CreateImage("Toast", panel, rounded, Hex("#17809A", 0.97f), false, 1f);
            RectTransform rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(360f, 58f);
            rect.anchoredPosition = new Vector2(0f, 150f);
            AddOutline(pill.gameObject, Hex("#2EC4B6", 0.8f), 2f);
            var shadow = pill.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.6f);
            shadow.effectDistance = new Vector2(0f, -6f);

            Image icon = CreateImage("Icon", rect, checkIcon, Cream);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.sizeDelta = new Vector2(30f, 30f);
            icon.rectTransform.anchoredPosition = new Vector2(36f, 0f);

            TextMeshProUGUI text = CreateText("Message", rect, "Defaults restored", 22f, Cream, TextAlignmentOptions.MidlineLeft, true);
            text.characterSpacing = 1f;
            SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, 64f, 0f, 20f, 0f);

            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            var toast = pill.gameObject.AddComponent<UIToast>();
            Set(toast, "messageLabel", text);
            Set(toast, "motionTarget", rect);
            return toast;
        }

        private static void CreateKeyHint(RectTransform parent, string key, Vector2 anchor, Vector2 position)
        {
            Image cap = CreateImage(key + "Hint", parent, rounded, Hex("#FFF1D6", 0.1f), false, 2.6f);
            cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = anchor;
            cap.rectTransform.sizeDelta = new Vector2(40f, 40f);
            cap.rectTransform.anchoredPosition = position;
            AddOutline(cap.gameObject, Hex("#FFF1D6", 0.25f), 1.5f);
            TextMeshProUGUI label = CreateText("Key", cap.rectTransform, key, 19f, Hex("#FFF1D6", 0.7f), TextAlignmentOptions.Center, true);
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one);
        }

        private static void CreateMemberCard(Transform parent, string name, string role, Color accent)
        {
            Image card = CreateImage(name + "Card", parent, rounded, Hex("#22102E", 0.6f), false, 1.5f);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 92f;

            Image dot = CreateImage("Dot", card.transform, knob, accent);
            dot.type = Image.Type.Simple;
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.sizeDelta = new Vector2(26f, 26f);
            dot.rectTransform.anchoredPosition = new Vector2(40f, 0f);

            TextMeshProUGUI nameText = CreateText("Name", card.transform, name, 32f, Cream, TextAlignmentOptions.BottomLeft, true, true);
            nameText.characterSpacing = 3f;
            SetAnchors(nameText.rectTransform, new Vector2(0f, 0.48f), Vector2.one, 74f, 0f, 20f, 0f);

            TextMeshProUGUI roleText = CreateText("Role", card.transform, role, 22f, Hex("#FFF1D6", 0.7f), TextAlignmentOptions.TopLeft);
            SetAnchors(roleText.rectTransform, Vector2.zero, new Vector2(1f, 0.48f), 74f, 2f, 20f, 0f);
        }

        #endregion

        // ════════════════════════════════════════════════════════════
        #region Primitive helpers

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = false, float pixelsPerUnit = 1f)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = pixelsPerUnit;
            }
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment, bool bold = false, bool dropShadow = false)
        {
            RectTransform rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            if (dropShadow && shadowMaterial != null) tmp.fontSharedMaterial = shadowMaterial;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StyleImage(Transform target, Sprite sprite, Color color, float pixelsPerUnit)
        {
            if (target == null) return;
            var image = target.GetComponent<Image>();
            if (image == null) return;
            if (sprite != null) image.sprite = sprite;
            image.color = color;
            if (image.sprite != null && image.sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = pixelsPerUnit;
            }
        }

        private static void StyleText(Transform target, float size, Color color)
        {
            if (target == null) return;
            var tmp = target.GetComponent<TMP_Text>();
            if (tmp == null) return;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
        }

        private static void AddOutline(GameObject go, Color color, float distance)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }

        private static UIPanelTransition AddTransition(RectTransform rect, Vector2 slideOffset, float hiddenScale, bool popIn)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var transition = rect.gameObject.AddComponent<UIPanelTransition>();
            var so = new SerializedObject(transition);
            so.FindProperty("slideOffset").vector2Value = slideOffset;
            so.FindProperty("hiddenScale").floatValue = hiddenScale;
            if (popIn) so.FindProperty("showCurve").animationCurveValue = UITween.EaseOutBack();
            so.ApplyModifiedPropertiesWithoutUndo();
            return transition;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetCentered(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        /// <summary>Full-width strip anchored to the top of the parent.</summary>
        private static void SetTop(RectTransform rect, float fromTop, float height, float sidePadding = 56f)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(sidePadding, -fromTop - height);
            rect.offsetMax = new Vector2(-sidePadding, -fromTop);
        }

        private static void PlaceBottom(Component target, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)target.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 0f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogError($"[Sunfall] {target.GetType().Name}.{property} not found");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) return;
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string property, Color value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) { Debug.LogError($"[Sunfall] {target.GetType().Name}.{property} not found"); return; }
            prop.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string property, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) { Debug.LogError($"[Sunfall] {target.GetType().Name}.{property} not found"); return; }
            prop.enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null || !prop.isArray) { Debug.LogError($"[Sunfall] {target.GetType().Name}.{property} not found"); return; }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            color.a = alpha;
            return color;
        }

        #endregion

        // ════════════════════════════════════════════════════════════
        #region Scene / assets

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        private static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null || cam.GetComponent<MainMenuCameraController>() != null) return;
            Undo.AddComponent<MainMenuCameraController>(cam.gameObject);
        }

        private static void SavePrefab(GameObject root)
        {
            EnsureFolder("Assets/Resources");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);
        }

        private static void EnsureScenesInBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool changed = false;

            string menuScene = EditorSceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(menuScene) && !scenes.Exists(s => s.path == menuScene))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(menuScene, true));
                changed = true;
            }

            if (File.Exists(FirstGameplayScene) && !scenes.Exists(s => s.path == FirstGameplayScene))
            {
                scenes.Add(new EditorBuildSettingsScene(FirstGameplayScene, true));
                changed = true;
            }

            if (!changed) return;
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Sunfall] Added menu scene + Beach to the Build Profile scene list.");
        }

        private static void LoadResources()
        {
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            dropdownArrow = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
            uiMask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");

            EnsureFolder(ArtFolder);
            rounded = GetOrCreateSprite("RoundedRect", 64, 64, new Vector4(26, 26, 26, 26), RoundedRectPixel);
            gradient = GetOrCreateSprite("LeftGradient", 256, 4, Vector4.zero, GradientPixel);
            softCircle = GetOrCreateSprite("SoftCircle", 128, 128, Vector4.zero, SoftCirclePixel);
            LoadSettingsArt();

            EnsureProjectFontAssets();
            font = FindProjectFont("Unbounded-SemiBold") ?? FindProjectFont("Unbounded") ?? FindProjectFont(null) ?? TMP_Settings.defaultFontAsset;
            titleFont = FindProjectFont("Unbounded-ExtraBold") ?? font;
            shadowMaterial = GetOrCreateShadowMaterial(font);
            titleShadowMaterial = titleFont == font ? shadowMaterial : GetOrCreateShadowMaterial(titleFont);
        }

        private static DefaultControls.Resources UiResources()
        {
            return new DefaultControls.Resources
            {
                standard = rounded,
                background = background,
                knob = knob,
                checkmark = checkmark,
                dropdown = dropdownArrow,
                mask = uiMask,
                inputField = inputField
            };
        }

        private static TMP_DefaultControls.Resources TmpResources()
        {
            return new TMP_DefaultControls.Resources
            {
                standard = rounded,
                background = background,
                knob = knob,
                checkmark = checkmark,
                dropdown = dropdownArrow,
                mask = uiMask,
                inputField = inputField
            };
        }

        /// <summary>Auto-creates dynamic TMP_FontAsset files for every .ttf/.otf in Assets/UI/Fonts.</summary>
        private static int EnsureProjectFontAssets()
        {
            if (!AssetDatabase.IsValidFolder(FontFolder)) return 0;
            string[] fontGuids = AssetDatabase.FindAssets("t:Font", new[] { FontFolder });
            int created = 0;

            foreach (string guid in fontGuids)
            {
                string srcPath = AssetDatabase.GUIDToAssetPath(guid);
                var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(srcPath);
                if (sourceFont == null) continue;

                string baseName = Path.GetFileNameWithoutExtension(srcPath);
                string assetName = baseName + " SDF";
                string assetPath = $"{FontFolder}/{assetName}.asset";
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) continue;

                TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
                if (fontAsset == null) continue;

                fontAsset.name = assetName;
                AssetDatabase.CreateAsset(fontAsset, assetPath);

                if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
                {
                    fontAsset.atlasTextures[0].name = assetName + " Atlas";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
                }

                if (fontAsset.material != null)
                {
                    fontAsset.material.name = assetName + " Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }

                EditorUtility.SetDirty(fontAsset);
                created++;
            }

            if (created > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return created;
        }

        /// <summary>Finds a TMP_FontAsset in Assets/UI/Fonts matching namePrefix (or the first one if null).</summary>
        private static TMP_FontAsset FindProjectFont(string namePrefix = null)
        {
            if (!AssetDatabase.IsValidFolder(FontFolder)) return null;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (asset == null) continue;
                if (string.IsNullOrEmpty(namePrefix) || asset.name.StartsWith(namePrefix, System.StringComparison.OrdinalIgnoreCase))
                    return asset;
            }
            return null;
        }

        private static Material GetOrCreateShadowMaterial(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.material == null) return null;

            EnsureFolder(FontFolder);
            string path = $"{FontFolder}/{fontAsset.name} - Sunfall Shadow.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var mat = new Material(fontAsset.material) { name = Path.GetFileNameWithoutExtension(path) };
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", Hex("#22102E", 0.85f));
            mat.SetFloat("_UnderlayOffsetX", 0.45f);
            mat.SetFloat("_UnderlayOffsetY", -0.55f);
            mat.SetFloat("_UnderlayDilate", 0.15f);
            mat.SetFloat("_UnderlaySoftness", 0.1f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Sprite GetOrCreateSprite(string fileName, int width, int height, Vector4 border, System.Func<int, int, int, int, Color> pixel)
        {
            string path = $"{ArtFolder}/{fileName}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel(x, y, width, height);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = border;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color RoundedRectPixel(int x, int y, int w, int h)
        {
            const float radius = 24f;
            float px = Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - radius);
            float py = Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(px, py), 0f);
            float distance = outside + inside - radius;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
        }

        private static Color GradientPixel(int x, int y, int w, int h)
        {
            float t = x / (float)(w - 1);
            float alpha = t < 0.3f ? 1f : Mathf.Pow(1f - (t - 0.3f) / 0.7f, 1.8f);
            return new Color(1f, 1f, 1f, alpha);
        }

        private static Color SoftCirclePixel(int x, int y, int w, int h)
        {
            float dx = (x + 0.5f) / w * 2f - 1f;
            float dy = (y + 0.5f) / h * 2f - 1f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            a = a * a * (3f - 2f * a);
            return new Color(1f, 1f, 1f, a * a);
        }

        // ── Settings art (procedural, SDF-antialiased, generated into Assets/UI/Art/Settings) ──

        private static void LoadSettingsArt()
        {
            EnsureFolder(SettingsArtFolder);
            softRect = GetOrCreateSprite("Settings/SoftRect", 128, 128, new Vector4(56, 56, 56, 56), SoftRectPixel);
            roundedRing = GetOrCreateSprite("Settings/RoundedRing", 64, 64, new Vector4(26, 26, 26, 26), RoundedRingPixel);
            circle = GetOrCreateSprite("Settings/Circle", 64, 64, Vector4.zero, (x, y, w, h) => Coverage(Disc(Pixel(x, y), new Vector2(32f, 32f), 31f)));

            iconSpeaker = Icon("Speaker", p => Mathf.Min(SpeakerBody(p), Mathf.Min(Arc(p, new Vector2(30f, 32f), 12f, 48f, 2.6f), Arc(p, new Vector2(30f, 32f), 21f, 48f, 2.6f))));
            iconMuted = Icon("SpeakerMuted", p => Mathf.Min(SpeakerBody(p), Mathf.Min(Seg(p, new Vector2(41f, 24f), new Vector2(55f, 40f), 2.6f), Seg(p, new Vector2(41f, 40f), new Vector2(55f, 24f), 2.6f))));
            iconMusic = Icon("Music", MusicSdf);
            iconSparkle = Icon("Sparkle", p => Mathf.Min(Star(p, new Vector2(27f, 29f), 22f), Star(p, new Vector2(49f, 49f), 9f)));
            iconSun = Icon("Sun", SunSdf);
            iconMonitor = Icon("Monitor", p => Mathf.Min(Mathf.Abs(Box(p, new Vector2(32f, 37f), new Vector2(23f, 15f), 4f)) - 2.6f,
                Mathf.Min(Seg(p, new Vector2(32f, 22f), new Vector2(32f, 13f), 2.6f), Seg(p, new Vector2(21f, 12f), new Vector2(43f, 12f), 2.6f))));
            iconExpand = Icon("Expand", ExpandSdf);
            iconMouse = Icon("Mouse", p => Mathf.Min(Mathf.Abs(Box(p, new Vector2(32f, 32f), new Vector2(14f, 22f), 13f)) - 2.6f,
                Seg(p, new Vector2(32f, 43f), new Vector2(32f, 35f), 2.6f)));
            chevronLeft = Icon("ChevronLeft", p => Mathf.Min(Seg(p, new Vector2(39f, 12f), new Vector2(23f, 32f), 4f), Seg(p, new Vector2(23f, 32f), new Vector2(39f, 52f), 4f)));
            chevronRight = Icon("ChevronRight", p => Mathf.Min(Seg(p, new Vector2(25f, 12f), new Vector2(41f, 32f), 4f), Seg(p, new Vector2(41f, 32f), new Vector2(25f, 52f), 4f)));
            checkIcon = Icon("Check", p => Mathf.Min(Seg(p, new Vector2(13f, 33f), new Vector2(26f, 20f), 4.2f), Seg(p, new Vector2(26f, 20f), new Vector2(51f, 45f), 4.2f)));
        }

        private static Sprite Icon(string name, System.Func<Vector2, float> sdf)
        {
            return GetOrCreateSprite("Settings/Icon" + name, 64, 64, Vector4.zero, (x, y, w, h) => Coverage(sdf(Pixel(x, y))));
        }

        private static Vector2 Pixel(int x, int y) => new Vector2(x + 0.5f, y + 0.5f);

        private static Color Coverage(float distance) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));

        private static float Disc(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

        private static float Seg(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a, ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * t).magnitude - radius;
        }

        private static float Box(Vector2 p, Vector2 center, Vector2 half, float radius)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + Vector2.one * radius;
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
        }

        /// <summary>Arc opening to the right (+x), spanning ±maxAngle degrees.</summary>
        private static float Arc(Vector2 p, Vector2 center, float radius, float maxAngle, float thickness)
        {
            Vector2 d = p - center;
            float angle = Mathf.Abs(Mathf.Atan2(d.y, d.x)) * Mathf.Rad2Deg;
            if (angle <= maxAngle) return Mathf.Abs(d.magnitude - radius) - thickness;
            float a = maxAngle * Mathf.Deg2Rad;
            Vector2 e1 = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            Vector2 e2 = center + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * radius;
            return Mathf.Min((p - e1).magnitude, (p - e2).magnitude) - thickness;
        }

        /// <summary>Four-pointed sparkle (astroid-like).</summary>
        private static float Star(Vector2 p, Vector2 center, float radius)
        {
            float dx = Mathf.Abs(p.x - center.x) / radius;
            float dy = Mathf.Abs(p.y - center.y) / radius;
            return (Mathf.Sqrt(dx) + Mathf.Sqrt(dy) - 1f) * radius * 0.5f;
        }

        private static float SpeakerBody(Vector2 p)
        {
            float body = Box(p, new Vector2(13f, 32f), new Vector2(5f, 8f), 2f);
            float h = Mathf.Lerp(8f, 17f, Mathf.InverseLerp(16f, 29f, p.x));
            float cone = Mathf.Max(Mathf.Max(16f - p.x, p.x - 29f), Mathf.Abs(p.y - 32f) - h);
            return Mathf.Min(body, cone);
        }

        private static float MusicSdf(Vector2 p)
        {
            float heads = Mathf.Min(Disc(p, new Vector2(19f, 17f), 7f), Disc(p, new Vector2(44f, 23f), 7f));
            float stems = Mathf.Min(Seg(p, new Vector2(24.5f, 18f), new Vector2(24.5f, 50f), 2.4f), Seg(p, new Vector2(49.5f, 24f), new Vector2(49.5f, 56f), 2.4f));
            float beam = Seg(p, new Vector2(24.5f, 49f), new Vector2(49.5f, 55f), 3.6f);
            return Mathf.Min(heads, Mathf.Min(stems, beam));
        }

        private static float SunSdf(Vector2 p)
        {
            var c = new Vector2(32f, 32f);
            float d = Disc(p, c, 9f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                d = Mathf.Min(d, Seg(p, c + dir * 16f, c + dir * 24f, 2.6f));
            }
            return d;
        }

        private static float ExpandSdf(Vector2 p)
        {
            float d = float.MaxValue;
            Vector2[] corners = { new Vector2(12f, 12f), new Vector2(52f, 12f), new Vector2(12f, 52f), new Vector2(52f, 52f) };
            foreach (Vector2 corner in corners)
            {
                float sx = corner.x < 32f ? 1f : -1f;
                float sy = corner.y < 32f ? 1f : -1f;
                d = Mathf.Min(d, Seg(p, corner, corner + new Vector2(12f * sx, 0f), 2.8f));
                d = Mathf.Min(d, Seg(p, corner, corner + new Vector2(0f, 12f * sy), 2.8f));
            }
            return d;
        }

        private static float RoundedDistance(int x, int y, int w, int h)
        {
            const float radius = 24f;
            float px = Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - radius);
            float py = Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(px, py), 0f);
            return outside + inside - radius;
        }

        /// <summary>2.5 px inner stroke of the RoundedRect shape (rim light / focus ring).</summary>
        private static Color RoundedRingPixel(int x, int y, int w, int h)
        {
            float d = RoundedDistance(x, y, w, h);
            return Coverage(Mathf.Abs(d + 1.75f) - 1.25f);
        }

        /// <summary>Blurred rounded rect used for drop shadows and keycap glows.</summary>
        private static Color SoftRectPixel(int x, int y, int w, int h)
        {
            float d = Box(Pixel(x, y), new Vector2(w * 0.5f, h * 0.5f), new Vector2(w * 0.5f - 26f, h * 0.5f - 26f), 18f);
            float t = Mathf.Clamp01(1f - Mathf.Max(d + 6f, 0f) / 26f);
            return new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        #endregion
    }
}

