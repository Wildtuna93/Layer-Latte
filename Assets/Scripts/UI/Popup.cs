using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class Popup : MonoBehaviour
    {
        public static Sprite PendingArt;
        public static int PendingStars = -1;

        CanvasGroup group;
        RectTransform panel;
        TMP_Text title;
        TMP_Text body;
        RectTransform buttons;
        Image art;
        Image[] stars;
        Action onBack;

        public static Popup Create(Transform parent)
        {
            var root = Ui.Rect(parent, "Popup");
            root.gameObject.SetActive(false);
            var view = root.gameObject.AddComponent<Popup>();
            var dim = Ui.Image(root, "Dim", Art.Rounded(8, 8, 0, Color.white));
            dim.color = new Color(0f, 0f, 0f, 0.5f);
            Ui.Stretch(dim.rectTransform);
            var click = dim.gameObject.AddComponent<Clicker>();
            click.Handler = () => { if (view.onBack != null) view.onBack(); };

            var panelImage = Ui.Image(root, "Panel", Sprites.Panel != null ? Sprites.Panel : Art.Rounded(80, 80, 36, Color.white));
            view.panel = panelImage.rectTransform;
            view.panel.anchorMin = view.panel.anchorMax = new Vector2(0.5f, 0.5f);
            view.panel.sizeDelta = new Vector2(860f, 760f);
            Ui.Card(panelImage);

            view.title = Ui.Text(view.panel, "", 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = view.title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(-80f, 120f);
            tr.anchoredPosition = new Vector2(0f, -36f);

            view.body = Ui.Text(view.panel, "", 34, Palette.TextSoft, Fonts.Body, TextAlignmentOptions.Center);
            var br = view.body.rectTransform;
            br.anchorMin = new Vector2(0f, 0.35f);
            br.anchorMax = new Vector2(1f, 1f);
            br.offsetMin = new Vector2(48f, 180f);
            br.offsetMax = new Vector2(-48f, -170f);

            view.buttons = Ui.Rect(view.panel, "Buttons");
            view.buttons.anchorMin = new Vector2(0f, 0f);
            view.buttons.anchorMax = new Vector2(1f, 0f);
            view.buttons.pivot = new Vector2(0.5f, 0f);
            view.buttons.sizeDelta = new Vector2(-64f, 420f);
            view.buttons.anchoredPosition = new Vector2(0f, 36f);
            view.group = root.gameObject.AddComponent<CanvasGroup>();
            return view;
        }

        public void Show(string ribbon, string message, Action back, params PopupButton[] actions)
        {
            onBack = back;
            title.text = ribbon;
            body.text = message ?? "";
            ShowArt();
            for (int i = buttons.childCount - 1; i >= 0; i--) Destroy(buttons.GetChild(i).gameObject);
            float y = 0f;
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                var button = Ui.Button(buttons, action.Label, new Vector2(760f, action.Primary ? 160f : 130f), action.Primary, action.Handler);
                button.anchorMin = button.anchorMax = new Vector2(0.5f, 1f);
                button.pivot = new Vector2(0.5f, 1f);
                button.anchoredPosition = new Vector2(0f, -y);
                var label = button.GetComponentInChildren<TMP_Text>();
                if (label != null && IsIcon(action.Label))
                {
                    label.font = Fonts.Icon;
                    label.fontSize = 58;
                }
                if (!action.Primary && action.Danger && label != null) label.color = Palette.Danger;
                y += (action.Primary ? 180f : 150f);
            }
            bool pictured = art != null && art.gameObject.activeSelf;
            bool starred = stars != null && stars[0] != null && stars[0].gameObject.activeSelf;
            float artSpace = starred ? 520f : pictured ? 320f : 0f;
            float height = Mathf.Max(520f, 220f + y + artSpace);
            panel.sizeDelta = new Vector2(880f, height);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            StopAllCoroutines();
            StartCoroutine(Intro());
            if (starred) StartCoroutine(PopStars());
            AudioManager.I.Play(Synth.Pop);
        }

        static bool IsIcon(string label)
        {
            return !string.IsNullOrEmpty(label) && label.Length == 1 && label[0] >= '\uE000';
        }

        void ShowArt()
        {
            var picture = PendingArt;
            int earned = PendingStars;
            PendingArt = null;
            PendingStars = -1;
            if (picture == null)
            {
                if (art != null) art.gameObject.SetActive(false);
                if (stars != null)
                    for (int i = 0; i < stars.Length; i++)
                        if (stars[i] != null) stars[i].gameObject.SetActive(false);
                body.rectTransform.offsetMax = new Vector2(-48f, -170f);
                return;
            }
            if (art == null)
            {
                art = Ui.Image(panel, "Art", picture);
                art.preserveAspect = true;
                var rt = art.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(460f, 280f);
                rt.anchoredPosition = new Vector2(0f, -140f);
            }
            art.sprite = picture;
            art.color = Color.white;
            art.gameObject.SetActive(true);
            bool win = picture == Sprites.WinCups && earned >= 0 && Sprites.StarFull != null;
            if (win)
            {
                if (stars == null) stars = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    if (stars[i] == null)
                    {
                        stars[i] = Ui.Image(panel, "WinStar", Sprites.StarEmpty);
                        stars[i].preserveAspect = true;
                        var sr = stars[i].rectTransform;
                        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 1f);
                        sr.sizeDelta = new Vector2(120f, 120f);
                        sr.anchoredPosition = new Vector2((i - 1) * 140f, -430f);
                    }
                    stars[i].sprite = i < earned ? Sprites.StarFull : Sprites.StarEmpty;
                    stars[i].color = Color.white;
                    stars[i].gameObject.SetActive(true);
                    stars[i].rectTransform.localScale = Vector3.zero;
                }
                body.rectTransform.offsetMax = new Vector2(-48f, -560f);
            }
            else
            {
                if (stars != null)
                    for (int i = 0; i < stars.Length; i++)
                        if (stars[i] != null) stars[i].gameObject.SetActive(false);
                body.rectTransform.offsetMax = new Vector2(-48f, -430f);
            }
        }

        IEnumerator PopStars()
        {
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null || !stars[i].gameObject.activeSelf) continue;
                float t = 0f;
                while (t < 0.35f)
                {
                    t += Time.unscaledDeltaTime;
                    stars[i].rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, Tweens.OutBack(Mathf.Clamp01(t / 0.35f)));
                    yield return null;
                }
                stars[i].rectTransform.localScale = Vector3.one;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public bool Visible { get { return gameObject.activeSelf; } }

        IEnumerator Intro()
        {
            group.alpha = 0f;
            panel.localScale = Vector3.one * 0.8f;
            float t = 0f;
            while (t < Tweens.Pop)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Tweens.Pop);
                group.alpha = Mathf.Clamp01(t / Tweens.Dim);
                panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, Tweens.OutBack(u));
                yield return null;
            }
            group.alpha = 1f;
            panel.localScale = Vector3.one;
        }
    }

    public struct PopupButton
    {
        public string Label;
        public bool Primary;
        public bool Danger;
        public Action Handler;
    }

    public class ToastView : MonoBehaviour
    {
        TMP_Text label;
        Coroutine routine;

        public static ToastView Create(Transform parent)
        {
            var image = Ui.Image(parent, "Toast", Art.Rounded(64, 64, 40, Color.white));
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(860f, 110f);
            rt.anchoredPosition = new Vector2(0f, 80f);
            image.color = Palette.Text;
            image.type = Image.Type.Sliced;
            var view = image.gameObject.AddComponent<ToastView>();
            view.label = Ui.Text(rt, "", 34, Color.white, Fonts.Bold, TextAlignmentOptions.Center);
            Ui.Stretch(view.label.rectTransform);
            image.gameObject.SetActive(false);
            return view;
        }

        public void Show(string message)
        {
            label.text = message;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Life());
        }

        IEnumerator Life()
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = t / 0.15f;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.6f);
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - t / 0.25f;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
