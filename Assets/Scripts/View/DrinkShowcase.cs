using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LayerLatte
{
    // Debug overlay: every drink fully poured with its garnish. F9 in the game scene, tap to close.
    public class DrinkShowcase : MonoBehaviour
    {
        readonly List<VesselWidget> cups = new List<VesselWidget>();

        public static void Begin(Transform parent, VesselWidget cupPrefab, VesselWidget xlPrefab = null)
        {
            if (parent == null || cupPrefab == null) return;
            var existing = parent.Find("DrinkShowcase");
            if (existing != null) { Destroy(existing.gameObject); return; }
            var root = Ui.Rect(parent, "DrinkShowcase");
            root.SetAsLastSibling();
            root.gameObject.AddComponent<DrinkShowcase>().Build(cupPrefab, xlPrefab);
        }

        void Build(VesselWidget cupPrefab, VesselWidget xlPrefab)
        {
            var root = (RectTransform)transform;
            Ui.Stretch(root);
            var bg = Ui.Image(root, "Bg", null);
            bg.color = new Color(0.95f, 0.89f, 0.80f, 1f);
            bg.raycastTarget = true;
            Ui.Stretch(bg.rectTransform);
            var close = bg.gameObject.AddComponent<Clicker>();
            close.Handler = () => Destroy(gameObject);
            var title = Ui.Text(root, "All drinks", 56, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(900f, 90f);
            tr.anchoredPosition = new Vector2(0f, -40f);

            var ids = new List<string>(App.Catalog.Recipes.Keys);
            int cols = 3;
            for (int i = 0; i < ids.Count; i++)
            {
                int col = i % cols, row = i / cols;
                var slot = Ui.Rect(root, "Slot " + ids[i]);
                slot.anchorMin = slot.anchorMax = new Vector2((col + 0.5f) / cols, 0.82f - row * 0.27f);
                slot.sizeDelta = new Vector2(10f, 10f);
                var big = App.Catalog.Recipes[ids[i]].Length >= 5;
                var cup = Instantiate(big && xlPrefab != null ? xlPrefab : cupPrefab, slot);
                cup.Root.anchoredPosition = Vector2.zero;
                cup.Home = Vector2.zero;
                var recipe = App.Catalog.Recipes[ids[i]];
                cup.ShowCup(recipe, recipe.Length, recipe.Length >= 5);
                // garnish shown already in place (no drop animation) so all drinks can be compared
                cup.gameObject.SetActive(false);
                cup.SetGarnish(true, ids[i]);
                cup.gameObject.SetActive(true);
                cups.Add(cup);
                var label = Ui.Text(slot, Strings.Drink(ids[i]), 30, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
                var lr = label.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
                lr.sizeDelta = new Vector2(320f, 50f);
                lr.anchoredPosition = new Vector2(0f, -185f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < cups.Count; i++) if (cups[i] != null) cups[i].Tick(dt);
        }
    }
}
