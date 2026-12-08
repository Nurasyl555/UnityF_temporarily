using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Two-step destructive button: the first click arms it (label + colour change,
    /// a shake and a shrinking timer bar), a second click within the window confirms.
    /// Letting the timer run out (or closing the panel) disarms it.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [DisallowMultipleComponent]
    public class ResetConfirmButton : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform timerBar;
        [SerializeField] private RectTransform shakeTarget;
        [SerializeField] private string idleText = "RESET DEFAULTS";
        [SerializeField] private string armedText = "CLICK AGAIN TO CONFIRM";
        [SerializeField] private Color idleColor = new Color(0.133f, 0.063f, 0.18f, 0.55f);
        [SerializeField] private Color armedColor = new Color32(0xE0, 0x53, 0x3D, 0xFF);
        [SerializeField, Min(0.5f)] private float window = 3f;

        private Button button;
        private float remaining;
        private float shake;
        private float colorBlend;

        public event Action Confirmed;

        public bool IsArmed => remaining > 0f;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
            Disarm();
        }

        private void OnDisable()
        {
            Disarm();
            colorBlend = 0f;
            ApplyColor();
        }

        private void OnClick()
        {
            if (!IsArmed)
            {
                remaining = window;
                shake = 1f;
                if (label != null) label.text = armedText;
                return;
            }

            Disarm();
            Confirmed?.Invoke();
        }

        public void Disarm()
        {
            remaining = 0f;
            shake = 0f;
            if (label != null) label.text = idleText;
            if (timerBar != null) timerBar.localScale = new Vector3(0f, 1f, 1f);
            if (shakeTarget != null) shakeTarget.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (IsArmed)
            {
                remaining -= dt;
                if (remaining <= 0f) Disarm();
            }

            if (timerBar != null) timerBar.localScale = new Vector3(Mathf.Clamp01(remaining / window), 1f, 1f);

            if (shakeTarget != null)
            {
                shake = Mathf.MoveTowards(shake, 0f, dt * 3.5f);
                float offset = Mathf.Sin(Time.unscaledTime * 70f) * 7f * shake * shake;
                shakeTarget.anchoredPosition = new Vector2(offset, 0f);
            }

            colorBlend = Mathf.Lerp(colorBlend, IsArmed ? 1f : 0f, UITween.Damp(14f, dt));
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (background != null) background.color = Color.Lerp(idleColor, armedColor, colorBlend);
        }
    }
}
