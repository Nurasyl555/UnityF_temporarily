using System.Collections;
using TMPro;
using UnityEngine;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Small pill notification ("Defaults restored") that pops up, waits and fades out.
    /// Uses unscaled time and never blocks raycasts.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public class UIToast : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private RectTransform motionTarget;
        [SerializeField] private float rise = 26f;
        [SerializeField, Min(0.05f)] private float inDuration = 0.28f;
        [SerializeField, Min(0.1f)] private float holdDuration = 1.8f;
        [SerializeField, Min(0.05f)] private float outDuration = 0.3f;

        private CanvasGroup group;
        private Vector2 restPosition;
        private Coroutine routine;
        private bool initialized;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            if (motionTarget == null) motionTarget = (RectTransform)transform;
            restPosition = motionTarget.anchoredPosition;
            HideImmediate();
        }

        private void OnDisable()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (initialized) HideImmediate();
        }

        public void Show(string message)
        {
            Initialize();
            if (messageLabel != null) messageLabel.text = message;
            if (!isActiveAndEnabled) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Play());
        }

        private void HideImmediate()
        {
            group.alpha = 0f;
            motionTarget.anchoredPosition = restPosition - new Vector2(0f, rise);
            motionTarget.localScale = Vector3.one;
        }

        private IEnumerator Play()
        {
            float fromAlpha = group.alpha;
            Vector2 from = restPosition - new Vector2(0f, rise);
            AnimationCurve pop = UITween.EaseOutBack();

            yield return UITween.Run(inDuration, pop, t =>
            {
                group.alpha = Mathf.Lerp(fromAlpha, 1f, Mathf.Clamp01(t));
                motionTarget.anchoredPosition = Vector2.LerpUnclamped(from, restPosition, t);
                motionTarget.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, t);
            });

            float time = 0f;
            while (time < holdDuration)
            {
                time += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return UITween.Run(outDuration, UITween.EaseInCubic(), t =>
            {
                group.alpha = 1f - t;
                motionTarget.anchoredPosition = Vector2.Lerp(restPosition, restPosition + new Vector2(0f, rise * 0.5f), t);
            });

            HideImmediate();
            routine = null;
        }
    }
}
