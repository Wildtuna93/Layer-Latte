using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class GuestCard : MonoBehaviour
    {
        public Action Tap;
        public RectTransform Root { get { return (RectTransform)transform; } }

        [SerializeField] Image face;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text drinkLabel;
        [SerializeField] Image[] plates;
        [SerializeField] TMP_Text[] rowLabels;
        [SerializeField] TMP_Text[] checks;
        [SerializeField] Image[] marks;

        // Speech bubble with the order. Phrases are editable in the Inspector; {0} is the drink name.
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text bubbleText;
        [SerializeField] string[] phrases =
        {
            "{0}, please!", "Can I get a {0}?", "One {0}, please!", "I'd love a {0}!",
            "A {0} for me!", "I want some {0}!", "Could I have a {0}?", "{0} time!", "Make me a {0}?"
        };
        [SerializeField] string thanks = "Thank you!";
        // Card turns green once the drink is served.
        // Recipe row colour once that layer is poured.
        [SerializeField] Color doneColor = new Color(0.42f, 0.70f, 0.33f, 1f);
        [SerializeField] Color servedTint = new Color(0.72f, 0.92f, 0.62f, 1f);
        [SerializeField] Color drinkColor = new Color(0.878f, 0.439f, 0.180f, 1f);
        [SerializeField] float bubbleMinWidth = 200f;
        [SerializeField] float bubbleMaxWidth = 330f;
        [SerializeField] float bubbleMinHeight = 70f;
        [SerializeField] float bubblePadding = 56f;
        bool thanked;
        Coroutine popping;

        int guest;
        char[] recipe = new char[0];
        float phase;

        public void Present(int guestIndex, string drink, char[] layers, float swayPhase)
        {
            guest = guestIndex;
            recipe = layers ?? new char[0];
            phase = swayPhase;
            if (face != null && Sprites.Wait != null && guest >= 0 && guest < Sprites.Wait.Length && Sprites.Wait[guest] != null)
                face.sprite = Sprites.Wait[guest];
            if (nameLabel != null) nameLabel.text = Strings.GuestNames[guest];
            if (drinkLabel != null) drinkLabel.text = Strings.Drink(drink);
            int count = recipe.Length;
            for (int r = 0; r < plates.Length; r++)
            {
                bool on = r < count;
                if (plates[r] != null) plates[r].gameObject.SetActive(on);
                if (!on) continue;
                int layer = count - 1 - r;
                var look = Palette.Look(recipe[layer]);
                plates[r].color = look.Base;
                float lum = look.Base.r * 0.3f + look.Base.g * 0.59f + look.Base.b * 0.11f;
                var ink = lum > 0.72f ? Palette.Text : Color.white;
                if (r < rowLabels.Length && rowLabels[r] != null)
                {
                    rowLabels[r].text = Strings.Ingredient(recipe[layer]);
                    rowLabels[r].color = ink;
                }
                if (r < marks.Length && marks[r] != null)
                {
                    marks[r].sprite = Sprites.Ingredient(recipe[layer]);
                    marks[r].color = Color.white;
                    marks[r].gameObject.SetActive(marks[r].sprite != null);
                }
                if (r < checks.Length && checks[r] != null)
                {
                    checks[r].color = ink;
                    checks[r].gameObject.SetActive(false);
                }
            }
            FitToRecipe(count);
            Say(Phrase(drink), swayPhase);
            var click = GetComponent<Clicker>();
            if (click != null) click.Handler = () => { if (Tap != null) Tap(); };
        }

        // Card height follows the recipe: header + one row per layer, no empty tail.
        // Tune these in the Inspector; set FitHeight off to keep the prefab size.
        [SerializeField] bool fitHeight = true;
        [SerializeField] float headerHeight = 86f;
        [SerializeField] float rowStep = 42f;
        [SerializeField] float bottomPadding = 14f;

        void FitToRecipe(int count)
        {
            if (!fitHeight || count <= 0) return;
            var size = Root.sizeDelta;
            size.y = headerHeight + count * rowStep + bottomPadding + (patienceOn ? patienceRoom : 0f);
            Root.sizeDelta = size;
        }

        // Endless mode: patience bar at the bottom of the card, green -> yellow -> red.
        [SerializeField] RectTransform patienceBar;
        [SerializeField] RectTransform patienceFill;
        [SerializeField] float patienceRoom = 26f;
        [SerializeField] Color patienceGreen = new Color(0.40f, 0.72f, 0.30f, 1f);
        [SerializeField] Color patienceYellow = new Color(0.95f, 0.72f, 0.18f, 1f);
        [SerializeField] Color patienceRed = new Color(0.86f, 0.30f, 0.22f, 1f);
        bool patienceOn;

        public void SetPatience(float frac)
        {
            if (patienceBar == null || patienceFill == null) return;
            if (!patienceOn)
            {
                patienceOn = true;
                patienceBar.gameObject.SetActive(true);
                FitToRecipe(recipe != null ? recipe.Length : 0);
            }
            frac = Mathf.Clamp01(frac);
            patienceFill.anchorMax = new Vector2(frac, 1f);
            var img = patienceFill.GetComponent<Image>();
            if (img != null)
            {
                Color c = frac > 2f / 3f ? patienceGreen : frac > 1f / 3f ? patienceYellow : patienceRed;
                if (frac <= 1f / 3f) c = Color.Lerp(c, Color.white, (Mathf.Sin(Time.unscaledTime * 10f) * 0.5f + 0.5f) * 0.25f);
                img.color = c;
            }
        }

        public void Refresh(int filled, bool served)
        {
            Refresh(null, filled, served);
        }

        public void Refresh(char[] poured, int filled, bool served)
        {
            if (recipe == null) return;
            for (int r = 0; r < recipe.Length && r < plates.Length; r++)
            {
                int layer = recipe.Length - 1 - r;
                bool done = layer < filled && (poured == null || layer >= poured.Length || poured[layer] == '\0' || poured[layer] == recipe[layer]);
                bool next = layer == filled && !served;
                var look = Palette.Look(recipe[layer]);
                plates[r].color = done
                    ? doneColor
                    : next ? look.Base : new Color(look.Base.r, look.Base.g, look.Base.b, 0.35f);
                if (r < rowLabels.Length && rowLabels[r] != null)
                {
                    rowLabels[r].text = Strings.Ingredient(recipe[layer]);
                    float lum = look.Base.r * 0.3f + look.Base.g * 0.59f + look.Base.b * 0.11f;
                    rowLabels[r].color = done ? Color.white : (lum > 0.72f ? Palette.Text : Color.white);
                }
                if (r < marks.Length && marks[r] != null)
                {
                    marks[r].sprite = Sprites.Ingredient(recipe[layer]);
                    marks[r].color = Color.white;
                }
                if (r < checks.Length && checks[r] != null)
                {
                    checks[r].gameObject.SetActive(done);
                    if (r < rowLabels.Length && rowLabels[r] != null) checks[r].color = rowLabels[r].color;
                }
                plates[r].rectTransform.localScale = next ? Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.03f) : Vector3.one;
            }
            if (served && !thanked) { thanked = true; Say(thanks, 0f); }
            var cardImage = GetComponent<Image>();
            if (cardImage != null) cardImage.color = served ? servedTint : Color.white;
            if (served && nameLabel != null)
            {
                nameLabel.text = Strings.Served;
                if (face != null && Sprites.Happy != null && guest < Sprites.Happy.Length && Sprites.Happy[guest] != null)
                    face.sprite = Sprites.Happy[guest];
            }
        }

        string Phrase(string drink)
        {
            string name = Strings.Drink(drink);
            string hex = ColorUtility.ToHtmlStringRGB(drinkColor);
            string marked = "<color=#" + hex + "><b>" + name + "</b></color>";
            if (phrases == null || phrases.Length == 0) return marked;
            string pattern = phrases[UnityEngine.Random.Range(0, phrases.Length)];
            return string.Format(pattern, marked);
        }

        void Say(string text, float delay)
        {
            if (bubble == null || bubbleText == null) return;
            thanked = text == thanks && thanked;
            bubbleText.text = text;
            // One line when it fits, otherwise wrap to two lines inside the max width.
            bubbleText.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Vector2 one = bubbleText.GetPreferredValues(text, 9999f, 0f);
            float inner = Mathf.Min(one.x, bubbleMaxWidth - bubblePadding);
            Vector2 fit = bubbleText.GetPreferredValues(text, inner, 0f);
            float width = Mathf.Clamp(inner + bubblePadding, bubbleMinWidth, bubbleMaxWidth);
            float height = Mathf.Max(bubbleMinHeight, fit.y + 26f);
            bubble.sizeDelta = new Vector2(width, height);
            bubble.gameObject.SetActive(true);
            if (popping != null) StopCoroutine(popping);
            if (isActiveAndEnabled) popping = StartCoroutine(PopBubble(delay * 0.5f + 0.15f));
        }

        System.Collections.IEnumerator PopBubble(float delay)
        {
            bubble.localScale = Vector3.zero;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                float s = Tweens.OutBack(Mathf.Clamp01(t / 0.3f));
                bubble.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            bubble.localScale = Vector3.one;
        }

        public void Celebrate()
        {
            Root.localScale = Vector3.one * 1.06f;
        }

        public void Sway(float time)
        {
            Root.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 2.1f + phase) * 2f);
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var faceTransform = transform.Find("Face");
            if (faceTransform != null) face = faceTransform.GetComponent<Image>();
            var headers = new List<TMP_Text>();
            var plateList = new List<Image>();
            var rowList = new List<TMP_Text>();
            var checkList = new List<TMP_Text>();
            var markList = new List<Image>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "Text") headers.Add(child.GetComponent<TMP_Text>());
                if (child.name != "Row") continue;
                plateList.Add(child.GetComponent<Image>());
                var texts = child.GetComponentsInChildren<TMP_Text>(true);
                rowList.Add(texts.Length > 0 ? texts[0] : null);
                checkList.Add(texts.Length > 1 ? texts[1] : null);
                var mark = child.Find("Mark");
                markList.Add(mark != null ? mark.GetComponent<Image>() : null);
            }
            if (headers.Count > 0) nameLabel = headers[0];
            if (headers.Count > 1) drinkLabel = headers[1];
            plates = plateList.ToArray();
            rowLabels = rowList.ToArray();
            checks = checkList.ToArray();
            marks = markList.ToArray();
        }
#endif
    }
}
