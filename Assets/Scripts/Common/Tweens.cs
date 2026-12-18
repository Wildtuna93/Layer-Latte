using System;
using System.Collections;
using UnityEngine;

namespace LayerLatte
{
    public static class Tweens
    {
        public const float Select = 0.15f;
        public const float Pour = 0.45f;
        public const float PourFly = 0.12f;
        public const float PourTilt = 0.08f;
        public const float PourStream = 0.17f;
        public const float PourBack = 0.08f;
        public const float Undo = 0.3f;
        public const float Refuse = 0.3f;
        public const float LayerTick = 0.25f;
        public const float Serve = 0.8f;
        public const float WinDelay = 0.6f;
        public const float PressDown = 0.08f;
        public const float PressUp = 0.15f;
        public const float Screen = 0.25f;
        public const float Dim = 0.2f;
        public const float Pop = 0.3f;
        public const float ExtraJug = 0.4f;
        public const float Reveal = 0.35f;
        public const float Star = 0.35f;
        public const float SplashMin = 1.5f;
        public const float LogoDrop = 0.6f;

        public static float OutQuad(float t) { return 1f - (1f - t) * (1f - t); }
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        }
        public static float Linear(float t) { return t; }
        public static float InOutSine(float t) { return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f; }

        public static IEnumerator Run(float duration, bool unscaled, Action<float> step, Func<float, float> ease)
        {
            if (duration <= 0f)
            {
                step(1f);
                yield break;
            }
            float time = 0f;
            int stuck = 0;
            while (time < duration)
            {
                float delta = unscaled ? Time.unscaledDeltaTime : (Clock.Frozen ? 0f : Time.deltaTime);
                if (delta < 0.0001f)
                {
                    // A frozen clock or a zero delta must not leave the pour
                    // coroutine — and the input lock — running forever.
                    if (++stuck > 10) delta = 0.016f;
                    else
                    {
                        yield return null;
                        continue;
                    }
                }
                else stuck = 0;
                time += delta;
                float u = Mathf.Clamp01(time / duration);
                step(ease(u));
                yield return null;
            }
            step(1f);
        }

        public static IEnumerator Scale(Transform target, float to, float duration, bool unscaled, Func<float, float> ease)
        {
            Vector3 from = target.localScale;
            Vector3 dest = Vector3.one * to;
            yield return Run(duration, unscaled, u => target.localScale = Vector3.LerpUnclamped(from, dest, u), ease);
        }

        public static IEnumerator Anchor(RectTransform target, Vector2 to, float duration, bool unscaled, Func<float, float> ease)
        {
            Vector2 from = target.anchoredPosition;
            yield return Run(duration, unscaled, u => target.anchoredPosition = Vector2.LerpUnclamped(from, to, u), ease);
        }

        public static IEnumerator Rotate(RectTransform target, float to, float duration, bool unscaled, Func<float, float> ease)
        {
            float from = target.localEulerAngles.z;
            if (from > 180f) from -= 360f;
            yield return Run(duration, unscaled, u => target.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpUnclamped(from, to, u)), ease);
        }

        public static IEnumerator Fade(CanvasGroup group, float to, float duration, bool unscaled)
        {
            float from = group.alpha;
            yield return Run(duration, unscaled, u => group.alpha = Mathf.Lerp(from, to, u), Linear);
        }
    }

    public static class Clock
    {
        public static bool Frozen;
    }
}
