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
                    marks[r].sprite = LiquidPaint.Icon(recipe[layer]);
                    marks[r].color = Color.white;
                }
                if (r < checks.Length && checks[r] != null)
                {
                    checks[r].color = ink;
                    checks[r].gameObject.SetActive(false);
                }
            }
            var click = GetComponent<Clicker>();
            if (click != null) click.Handler = () => { if (Tap != null) Tap(); };
        }

        public void Refresh(int filled, bool served)
        {
            if (recipe == null) return;
            for (int r = 0; r < recipe.Length && r < plates.Length; r++)
            {
                int layer = recipe.Length - 1 - r;
                bool done = layer < filled;
                bool next = layer == filled && !served;
                var look = Palette.Look(recipe[layer]);
                plates[r].color = done
                    ? new Color(look.Base.r, look.Base.g, look.Base.b, 0.45f)
                    : next ? look.Base : new Color(look.Base.r, look.Base.g, look.Base.b, 0.35f);
                if (r < rowLabels.Length && rowLabels[r] != null) rowLabels[r].text = Strings.Ingredient(recipe[layer]);
                if (r < checks.Length && checks[r] != null)
                {
                    checks[r].gameObject.SetActive(done);
                    if (r < rowLabels.Length && rowLabels[r] != null) checks[r].color = rowLabels[r].color;
                }
                plates[r].rectTransform.localScale = next ? Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.03f) : Vector3.one;
            }
            if (served && nameLabel != null)
            {
                nameLabel.text = Strings.Served;
                if (face != null && Sprites.Happy != null && guest < Sprites.Happy.Length && Sprites.Happy[guest] != null)
                    face.sprite = Sprites.Happy[guest];
            }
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
