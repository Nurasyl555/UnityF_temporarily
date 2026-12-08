using UnityEngine;

namespace SunfallHaven.UI
{
    /// <summary>Gentle floating / breathing idle animation for the title logo.</summary>
    public class UIFloatingTitle : MonoBehaviour
    {
        [SerializeField] private RectTransform target;

        [Header("Float")]
        [SerializeField] private float floatAmplitude = 8f;
        [SerializeField, Min(0.1f)] private float floatPeriod = 3.2f;

        [Header("Breathe")]
        [SerializeField, Range(0f, 0.1f)] private float breatheAmount = 0.018f;
        [SerializeField, Min(0.1f)] private float breathePeriod = 4.5f;

        [Header("Sway")]
        [SerializeField, Range(0f, 5f)] private float swayDegrees = 0.8f;
        [SerializeField, Min(0.1f)] private float swayPeriod = 6f;

        private Vector2 restPosition;

        private void Awake()
        {
            if (target == null) target = (RectTransform)transform;
            restPosition = target.anchoredPosition;
        }

        private void OnDisable()
        {
            if (target == null) return;
            target.anchoredPosition = restPosition;
            target.localScale = Vector3.one;
            target.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            const float tau = Mathf.PI * 2f;

            float y = Mathf.Sin(t * tau / floatPeriod) * floatAmplitude;
            float s = 1f + Mathf.Sin(t * tau / breathePeriod) * breatheAmount;
            float r = Mathf.Sin(t * tau / swayPeriod + 1.3f) * swayDegrees;

            target.anchoredPosition = restPosition + new Vector2(0f, y);
            target.localScale = new Vector3(s, s, 1f);
            target.localRotation = Quaternion.Euler(0f, 0f, r);
        }
    }
}

