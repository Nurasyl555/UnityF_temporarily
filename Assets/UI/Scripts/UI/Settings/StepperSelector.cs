using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// "&lt;  1920 × 1080  &gt;" selector. Arrow buttons or Left/Right (keyboard / d-pad) step
    /// through the options; the value slides out in the stepping direction and the new one
    /// slides in. An optional caption shows extra info (e.g. the aspect ratio).
    /// </summary>
    [AddComponentMenu("UI/Sunfall Stepper Selector")]
    public class StepperSelector : Selectable
    {
        [Header("Parts")]
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private TMP_Text captionLabel;
        [SerializeField] private RectTransform valueGroup;

        [Header("Behaviour")]
        [SerializeField] private bool wrap;
        [SerializeField, Min(0f)] private float slideDistance = 46f;
        [SerializeField, Min(0.01f)] private float slideDuration = 0.22f;
        [SerializeField] private Color disabledArrowColor = new Color(1f, 1f, 1f, 0.25f);

        private readonly List<string> options = new List<string>();
        private readonly List<string> captions = new List<string>();
        private Coroutine slideRoutine;
        private CanvasGroup valueGroupAlpha;
        private bool listenersBound;

        /// <summary>Raised when the user steps to another option.</summary>
        public event Action<int> ValueChanged;

        public int Value { get; private set; }
        public int Count => options.Count;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying) return;
            BindListeners();
            if (valueGroup != null)
            {
                valueGroupAlpha = valueGroup.GetComponent<CanvasGroup>();
                if (valueGroupAlpha == null) valueGroupAlpha = valueGroup.gameObject.AddComponent<CanvasGroup>();
                valueGroupAlpha.blocksRaycasts = false;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (slideRoutine != null) StopCoroutine(slideRoutine);
            slideRoutine = null;
            ResetValueGroup();
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;
            if (previousButton != null) previousButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(IList<string> labels, IList<string> optionCaptions = null)
        {
            options.Clear();
            captions.Clear();
            if (labels != null) options.AddRange(labels);
            for (int i = 0; i < options.Count; i++)
            {
                captions.Add(optionCaptions != null && i < optionCaptions.Count ? optionCaptions[i] : string.Empty);
            }
            Value = Mathf.Clamp(Value, 0, Mathf.Max(0, options.Count - 1));
            RefreshContent();
        }

        public void SetValueWithoutNotify(int index)
        {
            Value = options.Count == 0 ? 0 : Mathf.Clamp(index, 0, options.Count - 1);
            RefreshContent();
        }

        public void Step(int direction)
        {
            if (options.Count < 2 || !IsInteractable()) return;

            int next = Value + direction;
            if (wrap) next = (next % options.Count + options.Count) % options.Count;
            else next = Mathf.Clamp(next, 0, options.Count - 1);

            if (next == Value)
            {
                Nudge(direction);
                return;
            }

            Value = next;
            AnimateTo(direction);
            ValueChanged?.Invoke(Value);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
            {
                base.OnMove(eventData);
                return;
            }

            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Step(-1);
                    UISoundPlayer.PlayClick();
                    eventData.Use();
                    break;
                case MoveDirection.Right:
                    Step(1);
                    UISoundPlayer.PlayClick();
                    eventData.Use();
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            if (!(eventData is PointerEventData)) UISoundPlayer.PlayHover();
        }

        private void RefreshContent()
        {
            if (valueLabel != null) valueLabel.text = options.Count > 0 ? options[Value] : "—";
            if (captionLabel != null)
            {
                string caption = Value < captions.Count ? captions[Value] : string.Empty;
                captionLabel.text = caption;
                captionLabel.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            }
            RefreshArrows();
        }

        private void RefreshArrows()
        {
            bool canPrevious = wrap ? options.Count > 1 : Value > 0;
            bool canNext = wrap ? options.Count > 1 : Value < options.Count - 1;
            TintArrow(previousButton, canPrevious);
            TintArrow(nextButton, canNext);
        }

        private void TintArrow(Button arrow, bool enabledState)
        {
            if (arrow == null) return;
            arrow.interactable = enabledState;
            if (arrow.targetGraphic != null)
            {
                arrow.targetGraphic.CrossFadeColor(enabledState ? Color.white : disabledArrowColor, 0.12f, true, true);
            }
        }

        private void AnimateTo(int direction)
        {
            if (valueGroup == null || !isActiveAndEnabled)
            {
                RefreshContent();
                return;
            }
            if (slideRoutine != null) StopCoroutine(slideRoutine);
            slideRoutine = StartCoroutine(Slide(direction));
        }

        private IEnumerator Slide(int direction)
        {
            float half = slideDuration * 0.45f;
            Vector2 start = valueGroup.anchoredPosition;
            AnimationCurve easeIn = UITween.EaseInCubic();
            AnimationCurve easeOut = UITween.EaseOutCubic();

            yield return UITween.Run(half, easeIn, t =>
            {
                valueGroup.anchoredPosition = Vector2.Lerp(start, new Vector2(-direction * slideDistance, 0f), t);
                if (valueGroupAlpha != null) valueGroupAlpha.alpha = 1f - t;
            });

            RefreshContent();

            yield return UITween.Run(slideDuration - half, easeOut, t =>
            {
                valueGroup.anchoredPosition = Vector2.Lerp(new Vector2(direction * slideDistance, 0f), Vector2.zero, t);
                if (valueGroupAlpha != null) valueGroupAlpha.alpha = t;
            });

            slideRoutine = null;
        }

        /// <summary>Little "bump" when the end of the list is reached.</summary>
        private void Nudge(int direction)
        {
            if (valueGroup == null || !isActiveAndEnabled || slideRoutine != null) return;
            slideRoutine = StartCoroutine(NudgeRoutine(direction));
        }

        private IEnumerator NudgeRoutine(int direction)
        {
            yield return UITween.Run(0.28f, null, t =>
            {
                float offset = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * 10f * direction;
                valueGroup.anchoredPosition = new Vector2(offset, 0f);
            });
            valueGroup.anchoredPosition = Vector2.zero;
            slideRoutine = null;
        }

        private void ResetValueGroup()
        {
            if (valueGroup != null) valueGroup.anchoredPosition = Vector2.zero;
            if (valueGroupAlpha != null) valueGroupAlpha.alpha = 1f;
        }

        /// <summary>"16:9", "16:10", "21:9"... for a resolution.</summary>
        public static string AspectLabel(int width, int height)
        {
            if (width <= 0 || height <= 0) return string.Empty;
            float ratio = width / (float)height;
            (float value, string label)[] known =
            {
                (4f / 3f, "4:3"), (5f / 4f, "5:4"), (3f / 2f, "3:2"), (16f / 10f, "16:10"),
                (16f / 9f, "16:9"), (21f / 9f, "21:9"), (2.37f, "21:9"), (32f / 9f, "32:9")
            };
            foreach ((float value, string label) in known)
            {
                if (Mathf.Abs(ratio - value) < 0.025f) return label;
            }

            int a = width, b = height;
            while (b != 0) { int t = a % b; a = b; b = t; }
            return $"{width / a}:{height / a}";
        }
    }
}
