using SunfallHaven.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Visual layer for a settings Slider: glowing knob that grows on hover/drag,
    /// value badge that pulses on change, soft tick sound every step while dragging,
    /// and an optional clickable icon that mutes / restores the value.
    /// It never talks to SettingsManager: the Slider's onValueChanged does that.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    [DisallowMultipleComponent]
    public class SunfallSlider : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        public enum ValueFormat { Percent, Multiplier }

        [Header("Display")]
        [SerializeField] private ValueFormat format = ValueFormat.Percent;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private RectTransform badge;
        [SerializeField, Range(0f, 0.4f)] private float pulseStrength = 0.16f;

        [Header("Knob")]
        [SerializeField] private RectTransform knob;
        [SerializeField] private Graphic knobGlow;
        [SerializeField, Range(1f, 1.6f)] private float hoverKnobScale = 1.12f;
        [SerializeField, Range(1f, 1.8f)] private float pressedKnobScale = 1.3f;

        [Header("Icon / Mute (optional)")]
        [SerializeField] private Button iconButton;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private Sprite mutedSprite;

        [Header("Feedback")]
        [Tooltip("Tick sound every N of the normalised range while the user drags / steps.")]
        [SerializeField, Range(0.02f, 0.5f)] private float tickStep = 0.1f;
        [SerializeField] private AudioClip tickClip;

        private Slider slider;
        private bool hovered;
        private bool pressed;
        private bool selected;
        private float lastValue = float.NaN;
        private int lastTick;
        private float lastTickTime = -1f;
        private float pulse;
        private float knobScale = 1f;
        private float glowAlpha = 0.18f;
        private float savedValue = -1f;

        private Slider Slider => slider != null ? slider : (slider = GetComponent<Slider>());

        public bool IsMuted => Slider.value <= Slider.minValue + 0.0001f;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            if (iconButton != null) iconButton.onClick.AddListener(ToggleMute);
        }

        private void OnDisable()
        {
            hovered = pressed = selected = false;
            pulse = 0f;
            knobScale = 1f;
            if (knob != null) knob.localScale = Vector3.one;
            if (badge != null) badge.localScale = Vector3.one;
        }

        /// <summary>Mutes (remembering the value) or restores the previous value.</summary>
        public void ToggleMute()
        {
            Slider s = Slider;
            if (!IsMuted)
            {
                savedValue = s.value;
                s.value = s.minValue;
            }
            else
            {
                s.value = savedValue > s.minValue + 0.0001f ? savedValue : Mathf.Lerp(s.minValue, s.maxValue, 0.75f);
            }
            SettingsManager.Flush();
            pulse = 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Slider s = Slider;

            float value = s.value;
            if (!Mathf.Approximately(value, lastValue))
            {
                bool first = float.IsNaN(lastValue);
                int tick = Mathf.FloorToInt(s.normalizedValue / tickStep + 0.001f);
                if (!first)
                {
                    pulse = 1f;
                    bool interacting = pressed || selected;
                    if (tick != lastTick && interacting && Time.unscaledTime - lastTickTime > 0.045f)
                    {
                        UISoundPlayer.PlayHover(tickClip);
                        lastTickTime = Time.unscaledTime;
                    }
                }
                lastTick = tick;
                lastValue = value;
                RefreshLabel(value);
                RefreshIcon();
            }

            float k = UITween.Damp(18f, dt);
            bool highlighted = (hovered || selected) && s.IsInteractable();
            knobScale = Mathf.Lerp(knobScale, pressed ? pressedKnobScale : (highlighted ? hoverKnobScale : 1f), k);
            if (knob != null) knob.localScale = Vector3.one * knobScale;

            glowAlpha = Mathf.Lerp(glowAlpha, pressed ? 0.85f : (highlighted ? 0.5f : 0.18f), k);
            if (knobGlow != null)
            {
                Color c = knobGlow.color;
                c.a = glowAlpha;
                knobGlow.color = c;
            }

            pulse = Mathf.MoveTowards(pulse, 0f, dt * 4f);
            if (badge != null) badge.localScale = Vector3.one * (1f + pulseStrength * pulse * pulse);
        }

        private void RefreshLabel(float value)
        {
            if (valueLabel == null) return;
            if (format == ValueFormat.Multiplier)
            {
                valueLabel.text = $"{value:0.0}×";
            }
            else if (iconButton != null && IsMuted)
            {
                valueLabel.text = "MUTED";
            }
            else
            {
                valueLabel.text = $"{Mathf.RoundToInt(Slider.normalizedValue * 100f)}%";
            }
        }

        private void RefreshIcon()
        {
            if (icon == null) return;
            bool muted = iconButton != null && IsMuted;
            if (iconSprite != null) icon.sprite = muted && mutedSprite != null ? mutedSprite : iconSprite;
            Color c = icon.color;
            c.a = muted ? 0.45f : 0.9f;
            icon.color = c;
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; }
        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; SettingsManager.Flush(); }
        public void OnSelect(BaseEventData eventData) { selected = true; }
        public void OnDeselect(BaseEventData eventData) { selected = false; SettingsManager.Flush(); }
    }
}
