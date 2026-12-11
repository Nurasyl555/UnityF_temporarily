using System.Collections;
using System.Collections.Generic;
using SunfallHaven.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// View for the tabbed settings panel. Only binds widgets &lt;-&gt; SettingsManager;
    /// it never stores settings itself (SettingsManager stays the single source of truth).
    /// All listeners are registered in code, so the builder only wires object references.
    ///
    /// Tabs: click, Q / E, PgUp / PgDn, LB / RB, or Left / Right while a tab is focused.
    /// Pages cross-fade and slide in the direction of travel.
    /// </summary>
    public class SettingsPanelView : MonoBehaviour
    {
        [Header("Tabs")]
        [SerializeField] private SegmentedControl tabBar;
        [SerializeField] private CanvasGroup[] pages;
        [SerializeField] private float pageSlide = 48f;
        [SerializeField, Min(0.01f)] private float pageOutDuration = 0.12f;
        [SerializeField, Min(0.01f)] private float pageInDuration = 0.26f;

        [Header("Audio")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        [Header("Graphics & Display")]
        [SerializeField] private SegmentedControl qualityControl;
        [SerializeField] private StepperSelector resolutionStepper;
        [SerializeField] private Toggle fullscreenToggle;
        [Tooltip("Hidden on mobile/WebGL where resolution can't be changed.")]
        [SerializeField] private GameObject[] desktopOnlyRows;

        [Header("Controls")]
        [SerializeField] private Slider sensitivitySlider;

        [Header("Footer")]
        [SerializeField] private ResetConfirmButton resetButton;
        [SerializeField] private UIToast toast;
        [SerializeField] private string resetToastMessage = "Defaults restored";

        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private UIPanelTransition transition;
        private Coroutine pageRoutine;
        private int activeTab;
        private bool listenersBound;
        private GameObject lastFocused;

        public int ActiveTab => activeTab;
        public int TabCount => pages != null ? pages.Length : 0;

        private void Awake()
        {
            transition = GetComponent<UIPanelTransition>();
            BindListeners();
        }

        private void Start()
        {
            PopulateResolutions();
            PullFromSettings(SettingsManager.Current);
        }

        private void OnEnable()
        {
            SettingsManager.Changed += OnSettingsChanged;
        }

        private void OnDisable()
        {
            SettingsManager.Changed -= OnSettingsChanged;
            SettingsManager.Flush();
            StopPageRoutine();
        }

        /// <summary>Call right before showing the panel.</summary>
        public void Refresh()
        {
            BindListeners();
            PopulateResolutions();
            PullFromSettings(SettingsManager.Current);
            ShowPageImmediate(activeTab);
            if (resetButton != null) resetButton.Disarm();

            bool desktop = !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
            if (desktopOnlyRows != null)
            {
                foreach (GameObject row in desktopOnlyRows)
                {
                    if (row != null) row.SetActive(desktop);
                }
            }
        }

        private void Update()
        {
            if (transition != null && !transition.IsVisible) return;
            if (SceneLoader.IsLoading) return;

            int step = UIInput.TabStepThisFrame();
            if (step != 0)
            {
                int target = Mathf.Clamp(activeTab + step, 0, Mathf.Max(0, TabCount - 1));
                if (target != activeTab)
                {
                    UISoundPlayer.PlayClick();
                    SelectTab(target);
                }
                return;
            }

            // Arrow keys / d-pad on the tab bar switch pages as focus moves.
            if (tabBar == null || EventSystem.current == null) return;
            GameObject focused = EventSystem.current.currentSelectedGameObject;
            if (focused == lastFocused) return;
            lastFocused = focused;
            if (focused == null) return;
            for (int i = 0; i < tabBar.Count; i++)
            {
                Button segment = tabBar.GetSegment(i);
                if (segment != null && segment.gameObject == focused && i != activeTab)
                {
                    SelectTab(i);
                    break;
                }
            }
        }

        public void SelectTab(int index)
        {
            if (TabCount == 0) return;
            index = Mathf.Clamp(index, 0, TabCount - 1);
            if (tabBar != null) tabBar.SetValueWithoutNotify(index);
            if (index == activeTab && pageRoutine == null && pages[index] != null && pages[index].gameObject.activeSelf) return;

            int direction = index >= activeTab ? 1 : -1;
            int previous = activeTab;
            activeTab = index;

            if (!isActiveAndEnabled)
            {
                ShowPageImmediate(index);
                return;
            }

            StopPageRoutine();
            pageRoutine = StartCoroutine(SwitchPage(previous, index, direction));
        }

        private void ShowPageImmediate(int index)
        {
            StopPageRoutine();
            if (TabCount == 0) return;
            activeTab = Mathf.Clamp(index, 0, TabCount - 1);
            if (tabBar != null) tabBar.SetValueWithoutNotify(activeTab);
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] == null) continue;
                bool active = i == activeTab;
                pages[i].gameObject.SetActive(active);
                pages[i].alpha = 1f;
                pages[i].interactable = active;
                pages[i].blocksRaycasts = active;
                ((RectTransform)pages[i].transform).anchoredPosition = Vector2.zero;
            }
        }

        private IEnumerator SwitchPage(int from, int to, int direction)
        {
            CanvasGroup outgoing = from >= 0 && from < pages.Length && from != to ? pages[from] : null;
            CanvasGroup incoming = pages[to];

            // Hide everything that is neither leaving nor arriving (e.g. after rapid switching).
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null && pages[i] != outgoing && pages[i] != incoming) pages[i].gameObject.SetActive(false);
            }

            if (outgoing != null && outgoing.gameObject.activeSelf)
            {
                outgoing.interactable = false;
                outgoing.blocksRaycasts = false;
                var outRect = (RectTransform)outgoing.transform;
                float startAlpha = outgoing.alpha;
                Vector2 startPos = outRect.anchoredPosition;
                yield return UITween.Run(pageOutDuration, UITween.EaseInCubic(), t =>
                {
                    outgoing.alpha = Mathf.Lerp(startAlpha, 0f, t);
                    outRect.anchoredPosition = Vector2.Lerp(startPos, new Vector2(-direction * pageSlide * 0.5f, 0f), t);
                });
                outgoing.gameObject.SetActive(false);
                outRect.anchoredPosition = Vector2.zero;
                outgoing.alpha = 1f;
            }

            if (incoming == null)
            {
                pageRoutine = null;
                yield break;
            }

            var inRect = (RectTransform)incoming.transform;
            incoming.gameObject.SetActive(true);
            incoming.interactable = false;
            incoming.blocksRaycasts = true;
            yield return UITween.Run(pageInDuration, UITween.EaseOutCubic(), t =>
            {
                incoming.alpha = t;
                inRect.anchoredPosition = Vector2.LerpUnclamped(new Vector2(direction * pageSlide, 0f), Vector2.zero, t);
            });
            incoming.interactable = true;
            pageRoutine = null;
        }

        private void StopPageRoutine()
        {
            if (pageRoutine == null) return;
            StopCoroutine(pageRoutine);
            pageRoutine = null;
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;

            if (tabBar != null) tabBar.ValueChanged += SelectTab;

            ConfigureSlider(masterSlider, 0f, 1f, SettingsManager.SetMasterVolume);
            ConfigureSlider(musicSlider, 0f, 1f, SettingsManager.SetMusicVolume);
            ConfigureSlider(sfxSlider, 0f, 1f, SettingsManager.SetSfxVolume);
            ConfigureSlider(sensitivitySlider, SettingsManager.MinSensitivity, SettingsManager.MaxSensitivity, SettingsManager.SetMouseSensitivity);

            if (qualityControl != null) qualityControl.ValueChanged += i => SettingsManager.SetQuality((QualityPreset)i);

            if (resolutionStepper != null)
            {
                resolutionStepper.ValueChanged += i =>
                {
                    if (i >= 0 && i < resolutions.Count) SettingsManager.SetResolution(resolutions[i].x, resolutions[i].y);
                };
            }

            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(SettingsManager.SetFullscreen);
            if (resetButton != null) resetButton.Confirmed += OnResetConfirmed;
        }

        private void OnResetConfirmed()
        {
            SettingsManager.ResetToDefaults();
            PopulateResolutions();
            PullFromSettings(SettingsManager.Current);
            if (toast != null) toast.Show(resetToastMessage);
        }

        private static void ConfigureSlider(Slider slider, float min, float max, UnityEngine.Events.UnityAction<float> onChanged)
        {
            if (slider == null) return;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(onChanged);
        }

        private void PopulateResolutions()
        {
            if (resolutionStepper == null) return;

            resolutions.Clear();
            resolutions.AddRange(SettingsManager.GetAvailableResolutions());

            GameSettings s = SettingsManager.Current;
            if (s.resolutionWidth > 0 && s.resolutionHeight > 0)
            {
                var savedRes = new Vector2Int(s.resolutionWidth, s.resolutionHeight);
                if (!resolutions.Contains(savedRes))
                {
                    resolutions.Add(savedRes);
                    resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
                }
            }

            Resolution native = Screen.currentResolution;
            var labels = new List<string>(resolutions.Count);
            var captions = new List<string>(resolutions.Count);
            foreach (Vector2Int r in resolutions)
            {
                labels.Add($"{r.x} × {r.y}");
                string aspect = StepperSelector.AspectLabel(r.x, r.y);
                bool isNative = r.x == native.width && r.y == native.height;
                captions.Add(isNative ? $"{aspect}  ·  NATIVE" : aspect);
            }

            resolutionStepper.SetOptions(labels, captions);
        }

        private void OnSettingsChanged(GameSettings settings)
        {
            // Keeps widgets in sync (e.g. after "Reset to Defaults") without re-triggering callbacks.
            PullFromSettings(settings);
        }

        private void PullFromSettings(GameSettings s)
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(s.masterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(s.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s.sfxVolume);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(s.mouseSensitivity);

            if (qualityControl != null) qualityControl.SetValueWithoutNotify((int)s.quality);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(s.fullscreen);

            if (resolutionStepper != null && resolutions.Count > 0)
            {
                int w = s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width;
                int h = s.resolutionHeight > 0 ? s.resolutionHeight : Screen.height;
                int index = resolutions.IndexOf(new Vector2Int(w, h));
                if (index < 0) index = resolutions.Count - 1;
                resolutionStepper.SetValueWithoutNotify(index);
            }
        }
    }
}
