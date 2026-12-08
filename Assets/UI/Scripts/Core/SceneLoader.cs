using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SunfallHaven.UI;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Self-contained async scene loader with a fade-to-black curtain and progress bar.
    /// No scene setup required: call <c>SceneLoader.Load("Beach")</c> from anywhere.
    /// The loader creates its own overlay canvas and survives scene changes.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        private static SceneLoader instance;

        [Header("Curtain")]
        [SerializeField] private Color curtainColor = new Color(0.05f, 0.02f, 0.08f, 1f);
        [SerializeField] private Color accentColor = new Color(1f, 0.82f, 0.4f, 1f); // #FFD166
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.55f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.65f;
        [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Loading")]
        [Tooltip("Keeps the curtain up at least this long so fast loads don't flicker.")]
        [SerializeField, Min(0f)] private float minimumLoadTime = 0.6f;

        private CanvasGroup curtainGroup;
        private RectTransform progressFill;
        private TMP_Text loadingLabel;

        public static bool IsLoading { get; private set; }

        public static void Load(string sceneName)
        {
            if (IsLoading) return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in the Build Profile scene list. " +
                               "Add it via File > Build Profiles > Scene List.");
                return;
            }

            EnsureInstance().StartCoroutine(instance.LoadRoutine(sceneName));
        }

        private static SceneLoader EnsureInstance()
        {
            if (instance != null) return instance;
            instance = new GameObject("[SceneLoader]").AddComponent<SceneLoader>();
            return instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            IsLoading = false;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            BuildCurtain();
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            Time.timeScale = 1f;
            curtainGroup.blocksRaycasts = true;
            SetProgress(0f);

            // 1. Fade to black
            float startAlpha = curtainGroup.alpha;
            yield return UITween.Run(fadeOutDuration, fadeCurve, t => curtainGroup.alpha = Mathf.Lerp(startAlpha, 1f, t));

            // 2. Load in the background
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;

            float elapsed = 0f;
            float shown = 0f;
            while (op.progress < 0.9f || elapsed < minimumLoadTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float target = Mathf.Min(Mathf.Clamp01(op.progress / 0.9f), elapsed / Mathf.Max(0.01f, minimumLoadTime));
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 2.5f);
                SetProgress(shown);
                yield return null;
            }

            SetProgress(1f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            // 3. Let the new scene render one frame, then fade back in
            yield return null;
            yield return UITween.Run(fadeInDuration, fadeCurve, t => curtainGroup.alpha = 1f - t);

            curtainGroup.blocksRaycasts = false;
            IsLoading = false;
        }

        private void SetProgress(float value)
        {
            if (progressFill != null) progressFill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            if (loadingLabel != null) loadingLabel.text = $"Sailing to shore...  {Mathf.RoundToInt(value * 100f)}%";
        }

        private void BuildCurtain()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            curtainGroup = gameObject.AddComponent<CanvasGroup>();
            curtainGroup.alpha = 0f;
            curtainGroup.blocksRaycasts = false;
            curtainGroup.interactable = false;

            Image bg = CreateChild<Image>("Curtain", transform);
            Stretch(bg.rectTransform);
            bg.color = curtainColor;

            // Progress bar track
            Image track = CreateChild<Image>("ProgressTrack", transform);
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = trackRect.anchorMax = new Vector2(0.5f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.sizeDelta = new Vector2(520f, 8f);
            trackRect.anchoredPosition = new Vector2(0f, 110f);
            track.color = new Color(1f, 0.945f, 0.84f, 0.15f);

            Image fill = CreateChild<Image>("ProgressFill", trackRect);
            progressFill = fill.rectTransform;
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0f, 1f);
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
            fill.color = accentColor;

            if (TMP_Settings.defaultFontAsset != null)
            {
                TextMeshProUGUI label = CreateChild<TextMeshProUGUI>("LoadingLabel", transform);
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
                labelRect.pivot = new Vector2(0.5f, 0f);
                labelRect.sizeDelta = new Vector2(700f, 50f);
                labelRect.anchoredPosition = new Vector2(0f, 130f);
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = 26f;
                label.color = new Color(1f, 0.945f, 0.84f, 0.85f);
                label.raycastTarget = false;
                loadingLabel = label;
            }
        }

        private static T CreateChild<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

