using UnityEngine;

namespace SunfallHaven.Presentation
{
    /// <summary>
    /// Rotates a spotlight (or any child pivot) to create a sweeping lighthouse beam
    /// for the menu background, with an optional gentle intensity flicker.
    /// </summary>
    public class LighthouseBeam : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 25f;
        [SerializeField] private Vector3 axis = Vector3.up;

        [Header("Optional Flicker")]
        [SerializeField] private Light beamLight;
        [SerializeField, Range(0f, 0.5f)] private float flickerAmount = 0.08f;
        [SerializeField, Min(0.1f)] private float flickerSpeed = 1.7f;

        private float baseIntensity;

        private void Awake()
        {
            if (beamLight != null) baseIntensity = beamLight.intensity;
        }

        private void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.unscaledDeltaTime, Space.Self);

            if (beamLight != null)
            {
                float noise = Mathf.PerlinNoise(Time.unscaledTime * flickerSpeed, 0.37f) * 2f - 1f;
                beamLight.intensity = baseIntensity * (1f + noise * flickerAmount);
            }
        }
    }
}

