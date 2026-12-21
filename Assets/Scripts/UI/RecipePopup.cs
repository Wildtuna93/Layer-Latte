using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class RecipePopup : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text title;
        [SerializeField] GameObject[] rows;
        [SerializeField] Image[] icons;
        [SerializeField] TMP_Text[] labels;
        [SerializeField] VesselWidget cup;
        [SerializeField] VesselWidget jar;
        [SerializeField] Clicker dimClick;
        [SerializeField] Clicker closeClick;

        Coroutine brew;
        VesselWidget shown;
        Action onClose;

        public bool Visible => gameObject.activeSelf;

        public void Show(string id, Action closed = null)
        {
            if (App.Catalog == null || !App.Catalog.Recipes.TryGetValue(id, out var recipe))
            {
                closed?.Invoke();
                return;
            }
            onClose = closed;
            bool xl = recipe.Length >= 5;
            shown = xl && jar != null ? jar : cup;
            if (cup != null) cup.gameObject.SetActive(shown == cup);
            if (jar != null) jar.gameObject.SetActive(shown == jar);
            if (title != null) title.text = Strings.Drink(id);
            FillRows(recipe);
            if (shown != null)
            {
                shown.SetGarnish(false, id);
                shown.ShowCup(recipe, 0, xl);
            }
            if (dimClick != null) dimClick.Handler = Hide;
            if (closeClick != null) closeClick.Handler = Hide;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (group != null) group.alpha = 0f;
            if (panel != null) panel.localScale = Vector3.one * 0.86f;
            StopAllCoroutines();
            brew = StartCoroutine(OpenAndBrew(id, recipe, xl));
        }

        public void Hide()
        {
            StopAllCoroutines();
            brew = null;
            shown = null;
            gameObject.SetActive(false);
            var closed = onClose;
            onClose = null;
            closed?.Invoke();
        }

        void Update()
        {
            if (shown == null) return;
            shown.Tick(Time.unscaledDeltaTime);
        }

        void FillRows(char[] recipe)
        {
            int count = recipe == null ? 0 : recipe.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                bool on = i < count;
                if (rows[i] != null) rows[i].SetActive(on);
                if (!on) continue;
                // Same order as the guest card: top of the drink is the first row.
                char code = recipe[count - 1 - i];
                var look = Palette.Look(code);
                float lum = look.Base.r * 0.3f + look.Base.g * 0.59f + look.Base.b * 0.11f;
                var ink = lum > 0.72f ? Palette.Text : Color.white;
                var plate = rows[i] != null ? rows[i].GetComponent<Image>() : null;
                if (plate != null) plate.color = look.Base;
                if (labels != null && i < labels.Length && labels[i] != null)
                {
                    labels[i].text = Strings.Ingredient(code);
                    labels[i].color = ink;
                }
                if (icons != null && i < icons.Length && icons[i] != null)
                {
                    var sprite = Sprites.Ingredient(code);
                    icons[i].sprite = sprite;
                    icons[i].enabled = sprite != null;
                    icons[i].color = Color.white;
                }
            }
        }

        IEnumerator OpenAndBrew(string id, char[] recipe, bool xl)
        {
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Tweens.OutBack(Mathf.Clamp01(t / 0.22f));
                if (group != null) group.alpha = Mathf.Clamp01(t / 0.16f);
                if (panel != null) panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, u);
                yield return null;
            }
            if (group != null) group.alpha = 1f;
            if (panel != null) panel.localScale = Vector3.one;
            if (shown == null || recipe == null) yield break;
            for (int filled = 1; filled <= recipe.Length; filled++)
            {
                shown.ShowCup(recipe, filled, xl);
                shown.Kick(8f);
                if (AudioManager.I != null) AudioManager.I.Play(Synth.Plop, 0.9f);
                yield return new WaitForSecondsRealtime(0.38f);
            }
            shown.SetGarnish(true, id);
            brew = null;
        }
    }
}
