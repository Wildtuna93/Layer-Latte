using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LayerLatte
{
    public class SplashView : MonoBehaviour
    {
        [SerializeField] RectTransform logo;
        [SerializeField] RectTransform fill;
        [SerializeField] RectTransform[] beans;
        [SerializeField] Vector2 logoHome;
        [SerializeField] Vector2[] beanHome;

        // Beans pop in one by one as the loading indicator; the logo drops in, then breathes.
        [SerializeField] bool hideBar = true;
        [SerializeField] float duration = 1.8f;
        [SerializeField] float beanPop = 0.22f;

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            if (fill != null && hideBar) fill.parent.gameObject.SetActive(false);
            if (logo != null) { logo.anchoredPosition = logoHome + new Vector2(0f, 700f); logo.localScale = Vector3.one; logo.localEulerAngles = Vector3.zero; }
            if (fill != null) fill.anchorMax = new Vector2(0f, 1f);
            if (beans != null)
                for (int i = 0; i < beans.Length; i++)
                {
                    if (beans[i] == null) continue;
                    if (beanHome != null && i < beanHome.Length) beans[i].anchoredPosition = beanHome[i];
                    beans[i].localScale = Vector3.zero;
                    beans[i].localEulerAngles = new Vector3(0f, 0f, (i % 2 == 0 ? -1f : 1f) * 18f);
                    beans[i].gameObject.SetActive(true);
                }
            float total = Mathf.Max(duration, Tweens.LogoDrop + 0.3f);
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                AnimateLogo(t);
                AnimateBeans(t, total);
                if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(t / total), 1f);
                yield return null;
            }
            AnimateBeans(total + beanPop, total);
            if (logo != null) { logo.anchoredPosition = logoHome; logo.localScale = Vector3.one; logo.localEulerAngles = Vector3.zero; }
        }

        void AnimateLogo(float t)
        {
            if (logo == null) return;
            if (t < Tweens.LogoDrop)
            {
                float u = Mathf.Clamp01(t / Tweens.LogoDrop);
                logo.anchoredPosition = Vector2.LerpUnclamped(logoHome + new Vector2(0f, 700f), logoHome, Tweens.OutBack(u));
                return;
            }
            float k = t - Tweens.LogoDrop;
            // Landing squash, then a soft breathing pulse and a tiny sway.
            float squash = Mathf.Exp(-k * 7f) * Mathf.Sin(k * 22f) * 0.08f;
            float breathe = Mathf.Sin(k * 3.2f) * 0.025f;
            logo.anchoredPosition = logoHome + new Vector2(0f, Mathf.Sin(k * 2.4f) * 6f);
            logo.localScale = new Vector3(1f + squash + breathe, 1f - squash + breathe, 1f);
            logo.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(k * 1.9f) * 1.5f);
        }

        void AnimateBeans(float t, float total)
        {
            if (beans == null || beans.Length == 0) return;
            float step = (total - beanPop) / beans.Length;
            for (int i = 0; i < beans.Length; i++)
            {
                if (beans[i] == null) continue;
                float local = Mathf.Clamp01((t - i * step) / beanPop);
                float s = local <= 0f ? 0f : Tweens.OutBack(local);
                beans[i].localScale = new Vector3(s, s, 1f);
                float tilt = (i % 2 == 0 ? -1f : 1f) * 18f * (1f - local);
                beans[i].localEulerAngles = new Vector3(0f, 0f, tilt);
            }
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var logoTransform = transform.Find("Logo");
            if (logoTransform != null)
            {
                logo = logoTransform as RectTransform;
                logoHome = logo.anchoredPosition;
            }
            var bar = transform.Find("Bar");
            if (bar != null)
            {
                var fillTransform = bar.Find("Fill");
                if (fillTransform != null) fill = fillTransform as RectTransform;
            }
            var found = new List<RectTransform>();
            var homes = new List<Vector2>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.name.StartsWith("Bean")) continue;
                var rect = child as RectTransform;
                found.Add(rect);
                homes.Add(rect.anchoredPosition);
            }
            beans = found.ToArray();
            beanHome = homes.ToArray();
        }
#endif
    }
}
