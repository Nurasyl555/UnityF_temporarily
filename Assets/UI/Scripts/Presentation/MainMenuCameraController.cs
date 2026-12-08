using SunfallHaven.UI;
using UnityEngine;

namespace SunfallHaven.Presentation
{
    /// <summary>
    /// Subtle cinematic camera for the main menu background:
    /// mouse parallax (look + drift) layered on top of a slow idle "boat sway".
    /// Put it on the menu camera; the camera's starting pose is the rest pose.
    /// </summary>
    public class MainMenuCameraController : MonoBehaviour
    {
        [Header("Mouse Parallax")]
        [Tooltip("Max look rotation (degrees) when the cursor reaches the screen edge. X = yaw, Y = pitch.")]
        [SerializeField] private Vector2 lookAngles = new Vector2(2.5f, 1.5f);
        [Tooltip("Max positional drift (metres) at the screen edge.")]
        [SerializeField] private Vector2 driftDistance = new Vector2(0.25f, 0.12f);
        [SerializeField, Min(0.1f)] private float followSharpness = 3f;

        [Header("Idle Sway")]
        [SerializeField] private float swayRollDegrees = 0.4f;
        [SerializeField] private float swayBobMetres = 0.05f;
        [SerializeField, Min(0.1f)] private float swayPeriod = 7f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector2 smoothedPointer;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            smoothedPointer = Vector2.Lerp(smoothedPointer, UIInput.NormalizedPointer(), UITween.Damp(followSharpness, dt));

            float phase = Time.unscaledTime * Mathf.PI * 2f / swayPeriod;
            float roll = Mathf.Sin(phase) * swayRollDegrees;
            float bob = Mathf.Sin(phase * 0.5f + 0.7f) * swayBobMetres;

            Quaternion look = Quaternion.Euler(-smoothedPointer.y * lookAngles.y, smoothedPointer.x * lookAngles.x, roll);
            transform.localRotation = restRotation * look;

            Vector3 drift = restRotation * new Vector3(smoothedPointer.x * driftDistance.x, smoothedPointer.y * driftDistance.y + bob, 0f);
            transform.localPosition = restPosition + drift;
        }
    }
}

