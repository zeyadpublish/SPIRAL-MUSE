using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Spiral.UI
{
    /// <summary>Hand-rolled UI tween helper (easing coroutines, unscaled time).</summary>
    public static class UITween
    {
        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float EaseInOut(float t) => t * t * (3f - 2f * t);
        public static float EaseOutBack(float t)
        { const float c = 1.70158f; t -= 1f; return 1f + (c + 1f) * t * t * t + c * t * t; }

        public static IEnumerator Run(float duration, Action<float> apply,
            Func<float, float> ease = null, Action onDone = null)
        {
            ease ??= EaseOutCubic;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, duration);
                apply(ease(Mathf.Clamp01(t)));
                yield return null;
            }
            apply(1f);
            onDone?.Invoke();
        }

        public static IEnumerator FadeGroup(CanvasGroup g, float from, float to,
            float duration, Action onDone = null)
        {
            g.alpha = from;
            yield return Run(duration, e => g.alpha = Mathf.Lerp(from, to, e),
                EaseInOut, onDone);
        }

        public static IEnumerator SlideFade(RectTransform rt, CanvasGroup g,
            Vector2 fromOffset, float duration)
        {
            Vector2 home = rt.anchoredPosition;
            rt.anchoredPosition = home + fromOffset;
            g.alpha = 0f;
            yield return Run(duration, e =>
            {
                rt.anchoredPosition = Vector2.Lerp(home + fromOffset, home, e);
                g.alpha = e;
            });
        }

        public static IEnumerator ScalePulse(Transform tr, float from, float to,
            float duration)
        {
            yield return Run(duration,
                e => tr.localScale = Vector3.one * Mathf.Lerp(from, to, e),
                EaseOutBack);
        }
    }
}
