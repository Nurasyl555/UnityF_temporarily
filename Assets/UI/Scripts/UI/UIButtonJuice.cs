using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Reusable "game feel" for buttons: smooth hover scale + tilt, glow fade,
    /// click punch, and hover/click SFX hooks. Works with mouse, keyboard and gamepad.
    /// Drop it on any GameObject with a Selectable (Button, Toggle, ...).
    /// </summary>
    [DisallowMultipleComponent]
    public class UIButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [Header("Target")]
        [Tooltip("Visual that scales/tilts. Use a child if the button sits inside a LayoutGroup and you want the hit area to stay fixed.")]
        [SerializeField] private RectTransform visual;

        [Header("Scale")]
        [SerializeField, Range(1f, 1.3f)] private float hoverScale = 1.06f;
        [SerializeField, Range(0.7f, 1f)] private float pressedScale = 0.94f;
        [SerializeField, Min(1f)] private float sharpness = 16f;

        [Header("Tilt")]
        [SerializeField, Range(0f, 8f)] private float hoverTilt = 1.5f;

        [Header("Punch (on click)")]
        [SerializeField, Range(0f, 0.4f)] private float punchStrength = 0.12f;
        [SerializeField, Min(0.05f)] private float punchDuration = 0.35f;

        [Header("Glow")]
        [Tooltip("Optional overlay graphic (e.g. a soft gold image) faded in on hover.")]
        [SerializeField] private Graphic glow;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.22f;

        [Header("Audio (falls back to UISoundPlayer defaults)")]
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;

        [Header("Hooks")]
        public UnityEvent onHover;
        public UnityEvent onPress;

        private Selectable selectable;
        private bool hovered;
        private bool selected;
        private bool pressed;
        private float scale = 1f;
        private float tilt;
        private float punchTime = -1f;
        private float glowCurrent;

        private bool Interactable => selectable == null || selectable.IsInteractable();
        private bool Highlighted => (hovered || selected) && Interactable;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (visual == null) visual = (RectTransform)transform;
            SetGlow(0f);
        }

        private void OnDisable()
        {
            hovered = selected = pressed = false;
            scale = 1f;
            tilt = 0f;
            punchTime = -1f;
            glowCurrent = 0f;
            if (visual != null)
            {
                visual.localScale = Vector3.one;
                visual.localRotation = Quaternion.identity;
            }
            SetGlow(0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = UITween.Damp(sharpness, dt);

            float targetScale = pressed && Interactable ? pressedScale : (Highlighted ? hoverScale : 1f);
            scale = Mathf.Lerp(scale, targetScale, k);

            float targetTilt = Highlighted ? hoverTilt : 0f;
            tilt = Mathf.Lerp(tilt, targetTilt, k);

            float punch = 0f;
            if (punchTime >= 0f)
            {
                punchTime += dt;
                float t = punchTime / punchDuration;
                if (t >= 1f)
                {
                    punchTime = -1f;
                }
                else
                {
                    // Damped spring: squash first, then wobble back.
                    punch = -Mathf.Sin(t * Mathf.PI * 3f) * punchStrength * (1f - t);
                }
            }

            visual.localScale = Vector3.one * (scale + punch);
            visual.localRotation = Quaternion.Euler(0f, 0f, tilt);

            glowCurrent = Mathf.Lerp(glowCurrent, Highlighted ? glowAlpha : 0f, k);
            SetGlow(glowCurrent);
        }

        private void SetGlow(float alpha)
        {
            if (glow == null) return;
            Color c = glow.color;
            c.a = alpha;
            glow.color = c;
        }

        private void Enter()
        {
            if (!Interactable) return;
            UISoundPlayer.PlayHover(hoverClip);
            onHover?.Invoke();
        }

        private void Press()
        {
            if (!Interactable) return;
            punchTime = 0f;
            UISoundPlayer.PlayClick(clickClip);
            onPress?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; Enter(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; }
        public void OnPointerClick(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) Press(); }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            // Pointer hover already plays the sound; only keyboard/gamepad selection triggers it here.
            if (!(eventData is PointerEventData) && !hovered) Enter();
        }

        public void OnDeselect(BaseEventData eventData) { selected = false; }
        public void OnSubmit(BaseEventData eventData) { Press(); }
    }
}

