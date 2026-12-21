using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class StatsScreen : MonoBehaviour
    {
        [SerializeField] Clicker backClick;
        [SerializeField] TMP_Text[] values;
        [SerializeField] TMP_Text[] metaValues;
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_Text[] recipeLabels;
        [SerializeField] string[] recipeIds;
        [SerializeField] Image[] recipePlates;
        [SerializeField] Clicker[] recipeClicks;
        [SerializeField] RecipePopup recipePopup;

        static readonly Color OpenPlate = Color.white;
        static readonly Color LockedPlate = new Color(0.85f, 0.78f, 0.7f, 1f);

        public void Open(Action back)
        {
            if (backClick != null) backClick.Handler = back;
            if (recipePopup != null) recipePopup.Hide();
            string fav = SaveService.Favorite(App.Save);
            string[] numbers =
            {
                SaveService.Completed(App.Save) + " / 30",
                SaveService.TotalStars(App.Save) + " / 90",
                App.Save.drinksServed.ToString(),
                App.Save.layersPoured.ToString(),
                Perfect().ToString(),
                fav == null ? Strings.FavoriteEmpty : Strings.Drink(fav),
                MetaService.RunCoins(App.Save.endlessBest).ToString()
            };
            if (values != null)
                for (int i = 0; i < values.Length && i < numbers.Length; i++)
                    if (values[i] != null) values[i].text = numbers[i];
            if (scroll != null) scroll.content.anchoredPosition = Vector2.zero;
            if (metaValues != null)
            {
                var save = App.Save;
                var meta = MetaService.Data;
                int bestFriends = save.guests.FindAll(guest => guest.level == meta.Friendship.Length - 1).Count;
                string[] progress =
                {
                    save.coinsEarnedTotal.ToString(), save.beans.ToString(),
                    MetaService.UnlockedGuests().Count + " / " + meta.Guests.Length,
                    bestFriends.ToString(), save.cardsFoundTotal + " / " + (meta.Guests.Length * 4),
                    MetaService.RunCoins(save.shiftBest).ToString()
                };
                for (int i = 0; i < metaValues.Length && i < progress.Length; i++)
                    metaValues[i].text = progress[i];
            }
            if (recipeLabels == null || recipeIds == null) return;
            for (int i = 0; i < recipeLabels.Length && i < recipeIds.Length; i++)
            {
                if (recipeLabels[i] == null) continue;
                string id = recipeIds[i];
                bool open = SaveService.CountOf(App.Save, id) > 0;
                recipeLabels[i].text = open ? Strings.Drink(id) : Strings.Unknown;
                if (recipePlates != null && i < recipePlates.Length && recipePlates[i] != null)
                    recipePlates[i].color = open ? OpenPlate : LockedPlate;
                if (recipeClicks != null && i < recipeClicks.Length && recipeClicks[i] != null)
                {
                    recipeClicks[i].Interactable = open;
                    string drink = id;
                    recipeClicks[i].Handler = open ? () => ShowRecipe(drink) : null;
                }
            }
        }

        void ShowRecipe(string id)
        {
            if (recipePopup != null) recipePopup.Show(id);
        }

#if UNITY_EDITOR
        public void Cache()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.name.EndsWith("Round")) continue;
                backClick = child.GetComponent<Clicker>();
                break;
            }
            var numbers = new List<TMP_Text>();
            var labels = new List<TMP_Text>();
            var ids = new List<string>();
            var plates = new List<Image>();
            var clicks = new List<Clicker>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "Stat")
                {
                    var texts = child.GetComponentsInChildren<TMP_Text>(true);
                    if (texts.Length > 0) numbers.Add(texts[0]);
                }
                else if (IsRecipe(child.name))
                {
                    var text = child.GetComponentInChildren<TMP_Text>(true);
                    if (text != null)
                    {
                        labels.Add(text);
                        ids.Add(child.name);
                        plates.Add(child.GetComponent<Image>());
                        clicks.Add(child.GetComponent<Clicker>());
                    }
                }
            }
            values = numbers.ToArray();
            recipeLabels = labels.ToArray();
            recipeIds = ids.ToArray();
            recipePlates = plates.ToArray();
            recipeClicks = clicks.ToArray();
            var popup = transform.Find("RecipePopup");
            recipePopup = popup != null ? popup.GetComponent<RecipePopup>() : null;
        }

        static bool IsRecipe(string name)
        {
            for (int i = 0; i < Catalog.RecipeOrder.Length; i++)
                if (Catalog.RecipeOrder[i] == name) return true;
            return false;
        }
#endif

        public static StatsScreen Create(Transform parent, Action back)
        {
            var root = Ui.Rect(parent, "Stats");
            Sprites.Backdrop(root, false);
            var backBtn = Ui.RoundButton(root, Icons.ArrowBack, 110f, back);
            Ui.TopLeft(backBtn, new Vector2(36f, 36f), new Vector2(110f, 110f));
            var title = Ui.Text(root, Strings.Statistics, 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 110f);
            tr.anchoredPosition = new Vector2(0f, -40f);
            string fav = SaveService.Favorite(App.Save);
            string[] captions =
            {
                Strings.LevelsCompleted, Strings.Stars, Strings.DrinksServed,
                Strings.LayersPoured, Strings.PerfectLevels, Strings.FavoriteDrink
            };
            string[] values =
            {
                SaveService.Completed(App.Save) + " / 30",
                SaveService.TotalStars(App.Save) + " / 90",
                App.Save.drinksServed.ToString(),
                App.Save.layersPoured.ToString(),
                Perfect().ToString(),
                fav == null ? Strings.FavoriteEmpty : Strings.Drink(fav),
                App.Save.endlessBest.ToString()
            };
            for (int i = 0; i < 6; i++)
            {
                var card = Ui.Image(root, "Stat", Sprites.Panel != null ? Sprites.Panel : Art.Rounded(32, 32, 24, Color.white));
                Ui.Card(card);
                var rt = card.rectTransform;
                int col = i % 2;
                int row = i / 2;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(480f, 220f);
                rt.anchoredPosition = new Vector2(48f + col * 504f, -190f - row * 244f);
                bool named = i == 5;
                var number = Ui.Text(rt, values[i], named ? 36 : 52, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
                number.overflowMode = TextOverflowModes.Ellipsis;
                var nr = number.rectTransform;
                nr.anchorMin = new Vector2(0f, 0.42f);
                nr.anchorMax = new Vector2(1f, 0.88f);
                nr.offsetMin = new Vector2(36f, 0f);
                nr.offsetMax = new Vector2(-36f, 0f);
                var cap = Ui.Text(rt, captions[i], 26, Palette.TextSoft, Fonts.Body, TextAlignmentOptions.Center);
                cap.overflowMode = TextOverflowModes.Ellipsis;
                var cr = cap.rectTransform;
                cr.anchorMin = new Vector2(0f, 0.12f);
                cr.anchorMax = new Vector2(1f, 0.42f);
                cr.offsetMin = new Vector2(28f, 0f);
                cr.offsetMax = new Vector2(-28f, 0f);
            }
            var book = Ui.Text(root, Strings.RecipeBook, 40, Palette.Text, Fonts.Title, TextAlignmentOptions.MidlineLeft);
            var br = book.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
            br.pivot = new Vector2(0f, 1f);
            br.sizeDelta = new Vector2(600f, 60f);
            br.anchoredPosition = new Vector2(48f, -940f);
            for (int i = 0; i < Catalog.RecipeOrder.Length; i++)
            {
                string id = Catalog.RecipeOrder[i];
                int count = SaveService.CountOf(App.Save, id);
                bool open = count > 0;
                var chip = Ui.Image(root, id, Sprites.Panel != null ? Sprites.Panel : Art.Rounded(24, 24, 18, Color.white));
                Ui.Card(chip);
                if (!open) chip.color = new Color(0.85f, 0.78f, 0.7f, 1f);
                var rt = chip.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(310f, 90f);
                rt.anchoredPosition = new Vector2(48f + (i % 3) * 330f, -1010f - (i / 3) * 110f);
                Ui.Text(rt, open ? Strings.Drink(id) : Strings.Unknown, 26, Palette.Text, Fonts.Bold, TextAlignmentOptions.Center);
            }
            return root.gameObject.AddComponent<StatsScreen>();
        }

        static int Perfect()
        {
            int n = 0;
            for (int i = 0; i < App.Save.stars.Length; i++)
                if (App.Save.stars[i] >= 3) n++;
            return n;
        }
    }
}
