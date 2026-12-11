using UnityEngine;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Put on any AudioSource (music, ambience, SFX) to follow the Music/SFX sliders
    /// when the project does not use an AudioMixer. Master volume is handled by AudioListener.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioVolumeBinder : MonoBehaviour
    {
        public enum Channel { Music, Sfx }

        [SerializeField] private Channel channel = Channel.Music;
        [Tooltip("Volume of this source at 100% slider value.")]
        [SerializeField, Range(0f, 1f)] private float baseVolume = 1f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            SettingsManager.Changed += Apply;
            Apply(SettingsManager.Current);
        }

        private void OnDisable()
        {
            SettingsManager.Changed -= Apply;
        }

        public void Configure(Channel targetChannel, float initialBaseVolume)
        {
            channel = targetChannel;
            baseVolume = Mathf.Clamp01(initialBaseVolume);
            if (source == null) source = GetComponent<AudioSource>();
            Apply(SettingsManager.Current);
        }

        private void Apply(GameSettings settings)
        {
            if (source == null) return;

            if (SettingsManager.UsesMixer)
            {
                source.volume = baseVolume; // the mixer group does the scaling
                return;
            }

            float channelVolume = channel == Channel.Music ? settings.musicVolume : settings.sfxVolume;
            source.volume = baseVolume * channelVolume;
        }
    }
}

