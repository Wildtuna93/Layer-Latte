using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LayerLatte
{
    public class BootController : MonoBehaviour
    {
        void Start()
        {
            App.Bootstrap();
            var canvas = Ui.BuildCanvas("Splash");
            Sprites.Backdrop(canvas.transform, false);
            var dim = Ui.Image(canvas.transform, "Dim", Art.Rounded(4, 4, 0, Color.white));
            dim.color = new Color(0f, 0f, 0f, 0.3f);
            Ui.Stretch(dim.rectTransform);

            var logo = Ui.Image(canvas.transform, "Logo", Sprites.Logo != null ? Sprites.Logo : Art.Rounded(80, 80, 36, Color.white));
            var lrt = logo.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(864f, 288f);
            lrt.anchoredPosition = new Vector2(0f, 80f);
            logo.color = Color.white;
            logo.preserveAspect = true;
            StartCoroutine(Steam(lrt));

            var barBg = Ui.Image(canvas.transform, "Bar", Art.Rounded(20, 8, 6, Color.white));
            var br = barBg.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
            br.sizeDelta = new Vector2(640f, 14f);
            br.anchoredPosition = new Vector2(0f, 180f);
            barBg.color = new Color(1f, 1f, 1f, 0.45f);
            var fill = Ui.Image(br, "Fill", Art.Rounded(12, 8, 6, Color.white));
            fill.color = Palette.Caramel;
            fill.type = Image.Type.Sliced;
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = new Vector2(0f, 1f);
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;

            if (App.MissingAssets.Length > 0)
                Debug.Log("Layer Latte missing files: " + string.Join(", ", App.MissingAssets));
            StartCoroutine(Play(lrt, fr));
        }

        IEnumerator Steam(RectTransform logo)
        {
            while (logo != null)
            {
                if (logo.gameObject.activeInHierarchy)
                {
                    var puff = Ui.Image(logo, "Steam", Art.Circle(32, new Color(1f, 1f, 1f, 0.45f)));
                    var rt = puff.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.62f, 1f);
                    rt.sizeDelta = new Vector2(28f, 36f);
                    rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-20f, 20f), 10f);
                    StartCoroutine(Rise(puff));
                }
                yield return new WaitForSecondsRealtime(0.35f);
            }
        }

        IEnumerator Rise(Image puff)
        {
            float t = 0f;
            var rt = puff.rectTransform;
            Vector2 from = rt.anchoredPosition;
            while (t < 1.1f && puff != null)
            {
                t += Time.unscaledDeltaTime;
                rt.anchoredPosition = from + new Vector2(Mathf.Sin(t * 4f) * 12f, t * 70f);
                var c = puff.color;
                c.a = 0.45f * (1f - t / 1.1f);
                puff.color = c;
                yield return null;
            }
            if (puff != null) Destroy(puff.gameObject);
        }

        IEnumerator Beans(RectTransform canvas)
        {
            if (Sprites.Bean == null) yield break;
            int count = 9;
            var beans = new RectTransform[count];
            var images = new Image[count];
            var velocity = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                images[i] = Ui.Image(canvas, "Bean", Sprites.Bean);
                images[i].preserveAspect = true;
                beans[i] = images[i].rectTransform;
                beans[i].anchorMin = beans[i].anchorMax = new Vector2(0.5f, 1f);
                beans[i].pivot = new Vector2(0.5f, 0.5f);
                beans[i].sizeDelta = new Vector2(48f, 48f);
                beans[i].anchoredPosition = new Vector2(UnityEngine.Random.Range(-460f, 460f), UnityEngine.Random.Range(30f, 220f));
                beans[i].localEulerAngles = new Vector3(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                velocity[i] = new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(-40f, 10f));
            }
            float t = 0f;
            while (t < 1.5f)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < count; i++)
                {
                    if (beans[i] == null) continue;
                    velocity[i] += new Vector2(0f, -980f) * Time.unscaledDeltaTime;
                    beans[i].anchoredPosition += velocity[i] * Time.unscaledDeltaTime;
                    beans[i].localEulerAngles += new Vector3(0f, 0f, 140f * Time.unscaledDeltaTime);
                    var c = images[i].color;
                    c.a = 1f - Mathf.Clamp01((t - 1.05f) / 0.45f);
                    images[i].color = c;
                }
                yield return null;
            }
            for (int i = 0; i < count; i++)
                if (beans[i] != null) Destroy(beans[i].gameObject);
        }

        IEnumerator Play(RectTransform logo, RectTransform fill)
        {
            Vector2 rest = logo.anchoredPosition;
            Vector2 from = rest + new Vector2(0f, 700f);
            logo.anchoredPosition = from;
            float t = 0f;
            while (t < Tweens.LogoDrop)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Tweens.LogoDrop);
                logo.anchoredPosition = Vector2.LerpUnclamped(from, rest, Tweens.OutBack(u));
                fill.anchorMax = new Vector2(Mathf.Clamp01(t / Tweens.SplashMin), 1f);
                yield return null;
            }
            StartCoroutine(Beans(logo.parent as RectTransform));
            while (t < Tweens.SplashMin)
            {
                t += Time.unscaledDeltaTime;
                fill.anchorMax = new Vector2(Mathf.Clamp01(t / Tweens.SplashMin), 1f);
                yield return null;
            }
            if (App.FirstLaunch())
            {
                App.PendingLevel = 1;
                App.ResumePending = false;
            }
            else
            {
                App.PendingLevel = 0;
            }
            SceneManager.LoadScene("Main");
        }
    }
}
