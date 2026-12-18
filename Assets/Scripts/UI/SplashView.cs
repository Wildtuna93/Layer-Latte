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

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            if (logo != null) logo.anchoredPosition = logoHome + new Vector2(0f, 700f);
            if (fill != null) fill.anchorMax = new Vector2(0f, 1f);
            if (beans != null && beanHome != null)
            {
                for (int i = 0; i < beans.Length; i++)
                {
                    if (beans[i] == null || i >= beanHome.Length) continue;
                    beans[i].anchoredPosition = beanHome[i] + new Vector2(0f, 520f);
                    beans[i].gameObject.SetActive(true);
                }
            }
            float t = 0f;
            while (t < Tweens.LogoDrop)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Tweens.LogoDrop);
                if (logo != null) logo.anchoredPosition = Vector2.LerpUnclamped(logoHome + new Vector2(0f, 700f), logoHome, Tweens.OutBack(u));
                if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(t / Tweens.SplashMin), 1f);
                yield return null;
            }
            while (t < Tweens.SplashMin)
            {
                t += Time.unscaledDeltaTime;
                if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(t / Tweens.SplashMin), 1f);
                FallBeans(t - Tweens.LogoDrop);
                yield return null;
            }
            if (logo != null) logo.anchoredPosition = logoHome;
            if (fill != null) fill.anchorMax = new Vector2(1f, 1f);
            RestoreBeans();
        }

        void FallBeans(float elapsed)
        {
            if (beans == null || beanHome == null) return;
            float u = Mathf.Clamp01(elapsed / 0.9f);
            for (int i = 0; i < beans.Length; i++)
            {
                if (beans[i] == null || i >= beanHome.Length) continue;
                Vector2 from = beanHome[i] + new Vector2(0f, 520f);
                beans[i].anchoredPosition = Vector2.LerpUnclamped(from, beanHome[i], Tweens.OutBack(u));
                beans[i].localEulerAngles += new Vector3(0f, 0f, 140f * Time.unscaledDeltaTime);
            }
        }

        void RestoreBeans()
        {
            if (beans == null || beanHome == null) return;
            for (int i = 0; i < beans.Length; i++)
            {
                if (beans[i] == null || i >= beanHome.Length) continue;
                beans[i].anchoredPosition = beanHome[i];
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
