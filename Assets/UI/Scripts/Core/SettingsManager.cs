using System;
using System.Collections.Generic;
using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Core
{
    public enum QualityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>All user-facing settings. Serialized to JSON in PlayerPrefs.</summary>
    [Serializable]
    public class GameSettings
    {
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.8f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;

        public QualityPreset quality = QualityPreset.High;
        public int resolutionWidth;   // 0 = use current screen resolution
        public int resolutionHeight;
        public bool fullscreen = true;

        [Range(0.1f, 3f)] public float mouseSensitivity = 1f;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }

    /// <summary>
    /// Data + apply layer for settings. No UI references: views call the setters,
    /// gameplay reads <see cref="Current"/> (e.g. camera uses mouseSensitivity).
    /// Optional AudioMixer support: expose params "MasterVolume", "MusicVolume", "SFXVolume".
    /// Without a mixer, master volume drives AudioListener.volume and music/SFX are
    /// applied by <see cref="AudioVolumeBinder"/> components.
    /// </summary>
    public static class SettingsManager
    {
        private const string SettingsKey = "SunfallHaven.Settings.v1";
        public const float GameplaySensitivityScale = 0.15f;

        public const string MasterParam = "MasterVolume";
        public const string MusicParam = "MusicVolume";
        public const string SfxParam = "SFXVolume";

        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 3f;

        private static GameSettings current;
        private static AudioMixer mixer;
        private static bool dirty;
        private static SettingsLifecycleHook lifecycleHook;

        /// <summary>Raised after any setting changes (live, while dragging sliders too).</summary>
        public static event Action<GameSettings> Changed;

        public static GameSettings Current
        {
            get
            {
                if (current == null) Load();
                return current;
            }
        }

        public static float GameplayMouseSensitivity => GameplaySensitivityScale * Current.mouseSensitivity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            current = null;
            mixer = null;
            dirty = false;
            Changed = null;

            Load();
            ApplyAudio();
            if (PlayerPrefs.HasKey(SettingsKey))
            {
                ApplyQuality();
            }
#if !UNITY_EDITOR
            ApplyGraphics();
#endif

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= Flush;
            Application.quitting += Flush;
            EnsureLifecycleHook();
        }

        private static void EnsureLifecycleHook()
        {
            if (lifecycleHook != null) return;
            var go = new GameObject("SettingsLifecycleHook");
            go.hideFlags = HideFlags.HideInHierarchy;
            UnityEngine.Object.DontDestroyOnLoad(go);
            lifecycleHook = go.AddComponent<SettingsLifecycleHook>();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyAudio();
            BindSceneMusicSources(scene);
        }

        private static void BindSceneMusicSources(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (source == null || !source.loop || !source.playOnAwake) continue;
                    if (source.GetComponent<AudioVolumeBinder>() != null) continue;

                    float initialVolume = source.volume;
                    var binder = source.gameObject.AddComponent<AudioVolumeBinder>();
                    binder.Configure(AudioVolumeBinder.Channel.Music, initialVolume);
                }
            }
        }

        #region Persistence

        public static void Load()
        {
            var defaults = new GameSettings
            {
                masterVolume = GameSaveSystem.LoadVolume(),
                mouseSensitivity = Mathf.Clamp(
                    GameSaveSystem.LoadMouseSensitivity() / GameplaySensitivityScale,
                    MinSensitivity, MaxSensitivity)
            };
            current = defaults;
            if (!PlayerPrefs.HasKey(SettingsKey)) return;

            try
            {
                current = defaults.Clone();
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SettingsKey), current);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Settings] Invalid settings reset to defaults: {e.Message}");
                current = defaults;
            }

            current.masterVolume = Mathf.Clamp01(current.masterVolume);
            current.musicVolume = Mathf.Clamp01(current.musicVolume);
            current.sfxVolume = Mathf.Clamp01(current.sfxVolume);
            current.mouseSensitivity = Mathf.Clamp(current.mouseSensitivity, MinSensitivity, MaxSensitivity);
            SyncToGameSaveSystem(saveImmediately: false);
        }

        /// <summary>Writes current settings to disk immediately.</summary>
        public static void Flush()
        {
            if (current == null) return;
            WriteToPrefs(saveToDisk: true);
        }

        public static void ResetToDefaults()
        {
            current = new GameSettings();
            ApplyAudio();
            ApplyGraphics();
            MarkChanged(saveToDisk: true);
        }

        private static void WriteToPrefs(bool saveToDisk)
        {
            if (current == null) return;
            PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(current));
            SyncToGameSaveSystem(saveImmediately: false);
            if (saveToDisk)
            {
                PlayerPrefs.Save();
                dirty = false;
            }
            else
            {
                dirty = true;
            }
        }

        private static void SyncToGameSaveSystem(bool saveImmediately = true)
        {
            if (current == null) return;
            GameSaveSystem.SaveSettings(current.masterVolume, GameplaySensitivityScale * current.mouseSensitivity, saveImmediately);
        }

        private static void MarkChanged(bool saveToDisk = false)
        {
            WriteToPrefs(saveToDisk);
            Changed?.Invoke(current);
        }

        #endregion

        #region Setters (called by UI)

        public static void SetMasterVolume(float value) { Current.masterVolume = Mathf.Clamp01(value); ApplyAudio(); MarkChanged(); }
        public static void SetMusicVolume(float value) { Current.musicVolume = Mathf.Clamp01(value); ApplyAudio(); MarkChanged(); }
        public static void SetSfxVolume(float value) { Current.sfxVolume = Mathf.Clamp01(value); ApplyAudio(); MarkChanged(); }

        public static void SetMouseSensitivity(float value)
        {
            Current.mouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            MarkChanged();
        }

        public static void SetGameplayMouseSensitivity(float rawSensitivity)
        {
            SetMouseSensitivity(rawSensitivity / GameplaySensitivityScale);
        }

        public static void SetQuality(QualityPreset preset)
        {
            Current.quality = preset;
            ApplyQuality();
            MarkChanged(saveToDisk: true);
        }

        public static void SetResolution(int width, int height)
        {
            Current.resolutionWidth = width;
            Current.resolutionHeight = height;
            ApplyDisplay();
            MarkChanged(saveToDisk: true);
        }

        public static void SetFullscreen(bool fullscreen)
        {
            Current.fullscreen = fullscreen;
            ApplyDisplay();
            MarkChanged(saveToDisk: true);
        }

        #endregion

        #region Apply

        public static void BindMixer(AudioMixer audioMixer)
        {
            mixer = audioMixer;
            ApplyAudio();
        }

        public static void ApplyAudio()
        {
            GameSettings s = Current;
            if (mixer != null)
            {
                AudioListener.volume = 1f;
                mixer.SetFloat(MasterParam, LinearToDecibel(s.masterVolume));
                mixer.SetFloat(MusicParam, LinearToDecibel(s.musicVolume));
                mixer.SetFloat(SfxParam, LinearToDecibel(s.sfxVolume));
            }
            else
            {
                AudioListener.volume = s.masterVolume;
            }
        }

        /// <summary>True when an AudioMixer handles music/SFX, so binders should not scale volume twice.</summary>
        public static bool UsesMixer => mixer != null;

        public static void ApplyGraphics()
        {
            ApplyQuality();
            ApplyDisplay();
        }

        private static void ApplyQuality()
        {
            int index = MapPresetToQualityLevel(Current.quality);
            if (QualitySettings.GetQualityLevel() != index)
            {
                QualitySettings.SetQualityLevel(index, true);
            }
        }

        private static void ApplyDisplay()
        {
            if (Application.isMobilePlatform) return;

            GameSettings s = Current;
            FullScreenMode mode = s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            int width = s.resolutionWidth > 0 ? s.resolutionWidth : Screen.currentResolution.width;
            int height = s.resolutionHeight > 0 ? s.resolutionHeight : Screen.currentResolution.height;
            Screen.SetResolution(width, height, mode);
        }

        /// <summary>
        /// Maps Low/Medium/High onto however many quality levels the project defines
        /// (works with 2 levels like "Mobile/PC" or with 3+ levels).
        /// </summary>
        public static int MapPresetToQualityLevel(QualityPreset preset)
        {
            int levels = Mathf.Max(1, QualitySettings.names.Length);
            float t = (int)preset / 2f; // 0, 0.5, 1
            return Mathf.Clamp(Mathf.RoundToInt(t * (levels - 1)), 0, levels - 1);
        }

        /// <summary>Unique resolutions (ignoring refresh rate), sorted ascending.</summary>
        public static List<Vector2Int> GetAvailableResolutions()
        {
            var result = new List<Vector2Int>();
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!result.Contains(size)) result.Add(size);
            }

            if (result.Count == 0)
            {
                result.Add(new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));
            }

            result.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return result;
        }

        public static float LinearToDecibel(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        }

        #endregion

        private sealed class SettingsLifecycleHook : MonoBehaviour
        {
            private void OnApplicationQuit() => Flush();
            private void OnDestroy() => Flush();

            private void OnApplicationPause(bool pauseStatus)
            {
                if (pauseStatus && dirty) Flush();
            }

            private void OnApplicationFocus(bool hasFocus)
            {
                if (!hasFocus && dirty) Flush();
            }
        }
    }
}

