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

        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [SerializeField] RectTransform buttons;
        [SerializeField] Image art;
        [SerializeField] Image[] stars;
        [SerializeField] TMP_Text energyLossLabel;
        [SerializeField] Clicker dimClick;
        [SerializeField] Clicker[] buttonSlots;
        [SerializeField] Image[] buttonFaces;
        [SerializeField] TMP_Text[] buttonLabels;
        [SerializeField] Sprite primarySprite;
        [SerializeField] Sprite secondarySprite;
        [SerializeField] Color dangerColor = new Color(0.76f, 0.27f, 0.18f, 1f);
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

        public void Show(string heading, string message, Action back, params PopupButton[] actions)
        {
            onBack = back;
            if (dimClick != null) dimClick.Handler = () => { if (onBack != null) onBack(); };
            if (title != null) title.text = heading;
            if (body != null) body.text = message ?? "";
            ShowArt();
            int count = actions == null ? 0 : actions.Length;
            if (buttonSlots != null)
            {
                for (int i = 0; i < buttonSlots.Length; i++)
                {
                    if (buttonSlots[i] == null) continue;
                    bool on = i < count;
                    buttonSlots[i].gameObject.SetActive(on);
                    if (!on) continue;
                    var action = actions[i];
                    buttonSlots[i].Handler = action.Handler;
                    if (buttonFaces != null && i < buttonFaces.Length && buttonFaces[i] != null)
                    {
                        if (action.Primary && primarySprite != null) buttonFaces[i].sprite = primarySprite;
                        else if (!action.Primary && secondarySprite != null) buttonFaces[i].sprite = secondarySprite;
                    }
                    if (buttonLabels == null || i >= buttonLabels.Length || buttonLabels[i] == null) continue;
                    var captions = buttonSlots[i].GetComponentsInChildren<TMP_Text>(true);
                    for (int t = 0; t < captions.Length; t++)
                        if (captions[t] != buttonLabels[i]) captions[t].gameObject.SetActive(false);
                    buttonLabels[i].text = action.Label;
                    bool iconLabel = IsIcon(action.Label);
                    buttonLabels[i].font = iconLabel ? Fonts.Icon : Fonts.Title;
                    buttonLabels[i].fontSize = iconLabel ? 58f : action.Primary ? 52f : 44f;
                    if (!action.Primary && action.Danger) buttonLabels[i].color = dangerColor;
                    else buttonLabels[i].color = action.Primary ? Color.white : Palette.Text;
                }
            }
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            StopAllCoroutines();
            StartCoroutine(Intro());
            bool starred = stars != null && stars.Length > 0 && stars[0] != null && stars[0].gameObject.activeSelf;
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
            if (art != null)
            {
                bool show = picture != null;
                art.gameObject.SetActive(show);
                if (show)
                {
                    art.sprite = picture;
                    art.preserveAspect = true;
                    art.color = Color.white;
                }
            }
            bool win = picture == Sprites.WinCups && earned >= 0 && Sprites.StarFull != null;
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                stars[i].gameObject.SetActive(win);
                if (!win) continue;
                stars[i].sprite = i < earned ? Sprites.StarFull : Sprites.StarEmpty;
                stars[i].color = Color.white;
                stars[i].rectTransform.localScale = Vector3.zero;
            }
        }

#if UNITY_EDITOR
        public void Cache()
        {
            group = GetComponent<CanvasGroup>();
            var panelTransform = transform.Find("Panel");
            panel = panelTransform as RectTransform;
            var dim = transform.Find("Dim");
            if (dim != null) dimClick = dim.GetComponent<Clicker>();
            if (panelTransform != null)
            {
                var texts = new System.Collections.Generic.List<TMP_Text>();
                for (int i = 0; i < panelTransform.childCount; i++)
                {
                    var child = panelTransform.GetChild(i);
                    if (child.name == "Text") texts.Add(child.GetComponent<TMP_Text>());
                    if (child.name == "Buttons") buttons = child as RectTransform;
                    if (child.name == "Art") art = child.GetComponent<Image>();
                }
                if (texts.Count > 0) title = texts[0];
                if (texts.Count > 1) body = texts[1];
                var starList = new System.Collections.Generic.List<Image>();
                for (int i = 0; i < panelTransform.childCount; i++)
                    if (panelTransform.GetChild(i).name == "WinStar")
                        starList.Add(panelTransform.GetChild(i).GetComponent<Image>());
                stars = starList.ToArray();
            }
            if (buttons != null)
            {
                var clicks = new System.Collections.Generic.List<Clicker>();
                var faces = new System.Collections.Generic.List<Image>();
                var labels = new System.Collections.Generic.List<TMP_Text>();
                for (int i = 0; i < buttons.childCount; i++)
                {
                    var child = buttons.GetChild(i);
                    var click = child.GetComponent<Clicker>();
                    if (click == null) continue;
                    clicks.Add(click);
                    faces.Add(child.GetComponent<Image>());
                    labels.Add(child.GetComponentInChildren<TMP_Text>(true));
                }
                buttonSlots = clicks.ToArray();
                buttonFaces = faces.ToArray();
                buttonLabels = labels.ToArray();
            }
            dangerColor = Palette.Danger;
        }
#endif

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

        public void SetEnergyLoss(int energy)
        {
            if (energyLossLabel == null) return;
            energyLossLabel.transform.parent.gameObject.SetActive(energy > 0);
            if (energy > 0) energyLossLabel.text = Strings.EnergyLoss(energy);
        }

        public void SetBody(string message) { if (body != null) body.text = message; }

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

}
