using SunfallHaven.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Central player for UI sounds. Buttons call the static methods, so there is no
    /// per-button wiring. If no clips are assigned, everything silently no-ops.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class UISoundPlayer : MonoBehaviour
    {
        private static UISoundPlayer instance;

        [Header("Default Clips")]
        [SerializeField] private AudioClip defaultHover;
        [SerializeField] private AudioClip defaultClick;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.8f;
        [Tooltip("Small random pitch variation keeps repeated hovers from sounding robotic.")]
        [SerializeField, Range(0f, 0.2f)] private float pitchJitter = 0.05f;
        [Tooltip("Optional: route through the SFX group of your AudioMixer.")]
        [SerializeField] private AudioMixerGroup outputGroup;

        private AudioSource source;

        private void Awake()
        {
            instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            if (outputGroup != null) source.outputAudioMixerGroup = outputGroup;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void PlayHover(AudioClip overrideClip = null)
        {
            if (instance == null) return;
            instance.PlayInternal(overrideClip != null ? overrideClip : instance.defaultHover, instance.hoverVolume);
        }

        public static void PlayClick(AudioClip overrideClip = null)
        {
            if (instance == null) return;
            instance.PlayInternal(overrideClip != null ? overrideClip : instance.defaultClick, instance.clickVolume);
        }

        private void PlayInternal(AudioClip clip, float volume)
        {
            if (clip == null) return;
            float channel = SettingsManager.UsesMixer ? 1f : SettingsManager.Current.sfxVolume;
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.PlayOneShot(clip, volume * channel);
        }
    }
}

