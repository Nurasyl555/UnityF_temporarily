using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// iOS-style pill switch on top of a regular Toggle: the knob springs across the track
    /// (with a little squash while travelling), the track blends between two colours
    /// and an optional ON / OFF label follows the state.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    [DisallowMultipleComponent]
    public class PillToggle : MonoBehaviour
    {
        [SerializeField] private RectTransform knob;
        [SerializeField] private Graphic track;
        [SerializeField] private Graphic trackOnOverlay;
        [SerializeField] private TMP_Text stateLabel;
        [SerializeField] private Color offTrackColor = new Color32(0x17, 0x0A, 0x20, 0xFF);
        [SerializeField] private Color onLabelColor = new Color32(0x2E, 0xC4, 0xB6, 0xFF);
        [SerializeField] private Color offLabelColor = new Color32(0xFF, 0xF1, 0xD6, 0x80);
        [SerializeField] private float knobPadding = 5f;
        [SerializeField, Min(1f)] private float stiffness = 420f;
        [SerializeField, Min(0f)] private float damping = 26f;

        private Toggle toggle;
        private float position;
        private float velocity;
        private float blend;
        private bool initialized;

        private void Awake()
        {
            toggle = GetComponent<Toggle>();
        }

        private void OnEnable()
        {
            initialized = false;
        }

        private void Update()
        {
            if (toggle == null || knob == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float target = toggle.isOn ? 1f : 0f;

            if (!initialized)
            {
                position = blend = target;
                velocity = 0f;
                initialized = true;
            }
            else
            {
                // Semi-implicit spring: slight overshoot, settles quickly.
                velocity += ((target - position) * stiffness - velocity * damping) * dt;
                position += velocity * dt;
                blend = Mathf.Lerp(blend, target, UITween.Damp(14f, dt));
            }

            var trackRect = (RectTransform)knob.parent;
            float travel = Mathf.Max(0f, trackRect.rect.width - knob.rect.width - knobPadding * 2f);
            knob.anchoredPosition = new Vector2(knobPadding + knob.rect.width * 0.5f + travel * position - trackRect.rect.width * 0.5f, 0f);

            float stretch = Mathf.Clamp(Mathf.Abs(velocity) * 0.012f, 0f, 0.28f);
            knob.localScale = new Vector3(1f + stretch, 1f - stretch * 0.6f, 1f);

            if (track != null) track.color = offTrackColor;
            if (trackOnOverlay != null)
            {
                Color c = trackOnOverlay.color;
                c.a = blend;
                trackOnOverlay.color = c;
            }

            if (stateLabel != null)
            {
                stateLabel.text = toggle.isOn ? "ON" : "OFF";
                stateLabel.color = Color.Lerp(offLabelColor, onLabelColor, blend);
            }
        }
    }
}
