using System;
using System.Collections;
using UnityEngine;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Tiny dependency-free tween helpers. Everything uses unscaled time so menus
    /// keep animating while the game is paused (Time.timeScale = 0).
    /// </summary>
    public static class UITween
    {
        /// <summary>Runs <paramref name="step"/> every frame with an eased 0..1 value.</summary>
        public static IEnumerator Run(float duration, AnimationCurve curve, Action<float> step)
        {
            if (duration <= 0f)
            {
                step(Evaluate(curve, 1f));
                yield break;
            }

            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                step(Evaluate(curve, Mathf.Clamp01(time / duration)));
                yield return null;
            }

            step(Evaluate(curve, 1f));
        }

        public static float Evaluate(AnimationCurve curve, float t)
        {
            return curve != null && curve.length > 0 ? curve.Evaluate(t) : t;
        }

        /// <summary>Frame-rate independent exponential smoothing factor.</summary>
        public static float Damp(float sharpness, float deltaTime)
        {
            return 1f - Mathf.Exp(-sharpness * deltaTime);
        }

        /// <summary>Fast start, soft landing.</summary>
        public static AnimationCurve EaseOutCubic()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 3f),
                new Keyframe(1f, 1f, 0f, 0f));
        }

        /// <summary>Slight overshoot, perfect for pop-in panels/modals.</summary>
        public static AnimationCurve EaseOutBack()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 4.2f),
                new Keyframe(0.62f, 1.06f, 0f, 0f),
                new Keyframe(1f, 1f, 0f, 0f));
        }

        public static AnimationCurve EaseInCubic()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(1f, 1f, 3f, 0f));
        }
    }
}

