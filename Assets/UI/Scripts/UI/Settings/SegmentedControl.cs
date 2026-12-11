using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Segmented control used for the settings tabs and the quality presets.
    /// One Button per segment plus a "liquid" indicator: the leading edge races ahead,
    /// the trailing edge catches up, so the pill stretches while it travels.
    /// The indicator must be a sibling of the segments (LayoutElement.ignoreLayout = true).
    /// </summary>
    [DisallowMultipleComponent]
    public class SegmentedControl : MonoBehaviour
    {
        [SerializeField] private RectTransform indicator;
        [SerializeField] private Button[] segments;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private float indicatorInset;

        [Header("Colours")]
        [SerializeField] private Color activeLabelColor = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        [SerializeField] private Color inactiveLabelColor = new Color32(0xFF, 0xF1, 0xD6, 0x8C);

        [Header("Motion")]
        [SerializeField, Min(1f)] private float leadSharpness = 30f;
        [SerializeField, Min(1f)] private float trailSharpness = 11f;
        [SerializeField, Min(1f)] private float colorSharpness = 14f;

        private float left;
        private float right;
        private bool snapped;
        private bool bound;

        /// <summary>Raised when the user picks a different segment (not by SetValueWithoutNotify).</summary>
        public event Action<int> ValueChanged;

        public int Value { get; private set; }
        public int Count => segments != null ? segments.Length : 0;

        private void Awake()
        {
            Bind();
        }

        private void OnEnable()
        {
            snapped = false;
            SnapLabels();
        }

        private void Bind()
        {
            if (bound || segments == null) return;
            bound = true;
            for (int i = 0; i < segments.Length; i++)
            {
                int captured = i;
                if (segments[i] != null) segments[i].onClick.AddListener(() => Select(captured));
            }
        }

        public void Select(int index)
        {
            if (Count == 0) return;
            index = Mathf.Clamp(index, 0, Count - 1);
            if (index == Value) return;
            Value = index;
            ValueChanged?.Invoke(index);
        }

        public void SetValueWithoutNotify(int index)
        {
            if (Count == 0) return;
            Value = Mathf.Clamp(index, 0, Count - 1);
            SnapLabels();
        }

        public Button GetSegment(int index)
        {
            return index >= 0 && index < Count ? segments[index] : null;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateIndicator(dt);
            UpdateLabels(UITween.Damp(colorSharpness, dt));
        }

        private void UpdateIndicator(float dt)
        {
            if (indicator == null || Count == 0 || segments[Value] == null) return;

            var target = (RectTransform)segments[Value].transform;
            var parent = indicator.parent as RectTransform;
            if (parent == null || target.parent != parent || target.rect.width <= 0f) return;

            // rect + localPosition ignore the hover scale applied by UIButtonJuice.
            float x = target.localPosition.x;
            float targetLeft = x + target.rect.xMin + indicatorInset;
            float targetRight = x + target.rect.xMax - indicatorInset;

            if (!snapped)
            {
                left = targetLeft;
                right = targetRight;
                snapped = true;
            }
            else
            {
                bool movingRight = targetLeft + targetRight > left + right;
                float lead = UITween.Damp(leadSharpness, dt);
                float trail = UITween.Damp(trailSharpness, dt);
                left = Mathf.Lerp(left, targetLeft, movingRight ? trail : lead);
                right = Mathf.Lerp(right, targetRight, movingRight ? lead : trail);
            }

            float center = (left + right) * 0.5f;
            indicator.sizeDelta = new Vector2(Mathf.Max(0f, right - left), indicator.sizeDelta.y);
            indicator.anchoredPosition = new Vector2(center - parent.rect.center.x, indicator.anchoredPosition.y);
        }

        private void UpdateLabels(float k)
        {
            if (labels == null) return;
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null) continue;
                labels[i].color = Color.Lerp(labels[i].color, i == Value ? activeLabelColor : inactiveLabelColor, k);
            }
        }

        private void SnapLabels()
        {
            UpdateLabels(1f);
        }
    }
}
