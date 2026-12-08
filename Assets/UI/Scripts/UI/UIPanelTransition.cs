using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Fade + slide (+ optional pop) transition for any UI panel, driven by a CanvasGroup.
    /// Hidden panels stay active but are invisible and don't block raycasts,
    /// so transitions can be interrupted and reversed at any moment.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanelTransition : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private bool startVisible;

        [Header("Motion")]
        [Tooltip("What moves/scales. Defaults to this object. For modals, point it at the dialog box so the dimmer only fades.")]
        [SerializeField] private RectTransform motionTarget;
        [SerializeField] private Vector2 slideOffset = new Vector2(-60f, 0f);
        [SerializeField, Range(0.5f, 1f)] private float hiddenScale = 1f;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float showDuration = 0.35f;
        [SerializeField, Min(0f)] private float hideDuration = 0.22f;
        [SerializeField] private AnimationCurve showCurve = UITween.EaseOutCubic();
        [SerializeField] private AnimationCurve hideCurve = UITween.EaseInCubic();

        [Header("Navigation")]
        [Tooltip("Selected when shown (keyboard / gamepad navigation).")]
        [SerializeField] private GameObject firstSelected;

        private CanvasGroup group;
        private Vector2 restPosition;
        private Coroutine routine;
        private bool initialized;

        public bool IsVisible { get; private set; }

        public event Action Shown;
        public event Action Hidden;

        public GameObject FirstSelected
        {
            get => firstSelected;
            set => firstSelected = value;
        }

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;

            group = GetComponent<CanvasGroup>();
            if (motionTarget == null) motionTarget = (RectTransform)transform;
            restPosition = motionTarget.anchoredPosition;
            SetVisibleImmediate(startVisible);
        }

        public void Show() => Play(true);
        public void Hide() => Play(false);
        public void Toggle() => Play(!IsVisible);

        public void SetRestAnchoredPosition(Vector2 position)
        {
            Initialize();
            restPosition = position;
            motionTarget.anchoredPosition = IsVisible ? restPosition : restPosition + slideOffset;
        }

        public void SetVisibleImmediate(bool visible)
        {
            Initialize();
            StopRoutine();

            IsVisible = visible;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            motionTarget.anchoredPosition = visible ? restPosition : restPosition + slideOffset;
            motionTarget.localScale = Vector3.one * (visible ? 1f : hiddenScale);
        }

        private void Play(bool show)
        {
            Initialize();
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            if (!isActiveAndEnabled)
            {
                SetVisibleImmediate(show);
                return;
            }

            StopRoutine();
            routine = StartCoroutine(Animate(show));
        }

        private IEnumerator Animate(bool show)
        {
            IsVisible = show;
            group.interactable = false;
            group.blocksRaycasts = show;

            float fromAlpha = group.alpha;
            float toAlpha = show ? 1f : 0f;

            bool fromHidden = show && fromAlpha <= 0.01f;
            Vector2 fromPos = fromHidden ? restPosition + slideOffset : motionTarget.anchoredPosition;
            Vector2 toPos = show ? restPosition : restPosition + slideOffset;

            float fromScale = fromHidden ? hiddenScale : motionTarget.localScale.x;
            float toScale = show ? 1f : hiddenScale;

            AnimationCurve curve = show ? showCurve : hideCurve;
            float duration = show ? showDuration : hideDuration;

            yield return UITween.Run(duration, curve, t =>
            {
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
                motionTarget.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, t);
                motionTarget.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, toScale, t);
            });

            group.interactable = show;
            routine = null;

            if (show)
            {
                if (firstSelected != null && EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(firstSelected);
                }
                Shown?.Invoke();
            }
            else
            {
                Hidden?.Invoke();
            }
        }

        private void StopRoutine()
        {
            if (routine == null) return;
            StopCoroutine(routine);
            routine = null;
        }
    }
}

