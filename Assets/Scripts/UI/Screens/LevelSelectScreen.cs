using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class LevelSelectScreen : MonoBehaviour
    {
        [SerializeField] Clicker backClick;
        [SerializeField] TMP_Text starLabel;
        [SerializeField] ScrollRect scroll;
        [SerializeField] LevelChip[] chips;

        public void Open(Action back, Action<int> open)
        {
            if (backClick != null) backClick.Handler = back;
            if (starLabel != null) starLabel.text = SaveService.TotalStars(App.Save).ToString();
            int current = Mathf.Clamp(App.Save.maxUnlockedLevel, 1, 30);
            RectTransform pulse = null;
            if (chips != null)
            {
                for (int i = 0; i < chips.Length; i++)
                {
                    var chip = chips[i];
                    if (chip == null) continue;
                    bool locked = chip.id > App.Save.maxUnlockedLevel;
                    int stars = chip.id - 1 < App.Save.stars.Length ? App.Save.stars[chip.id - 1] : 0;
                    var def = App.Catalog.Get(chip.id);
                    chip.Apply(locked, stars, def != null && SaveService.IsHard(def));
                    int levelId = chip.id;
                    if (chip.Click != null)
                    {
                        chip.Click.Handler = () =>
                        {
                            if (levelId > App.Save.maxUnlockedLevel)
                            {
                                MainController.Instance.Toast(Strings.FinishFirst(App.Save.maxUnlockedLevel));
                                return;
                            }
                            open(levelId);
                        };
                    }
                    if (chip.id == current) pulse = chip.transform as RectTransform;
                }
            }
            if (scroll != null)
            {
                float rowOfCurrent = (current - 1) / 5f;
                scroll.verticalNormalizedPosition = 1f - rowOfCurrent / 5f;
            }
            StopAllCoroutines();
            if (pulse != null) StartCoroutine(Pulse(pulse));
        }

#if UNITY_EDITOR
        public void Cache()
        {
            Clicker round = null;
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.name.EndsWith("Round")) continue;
                round = child.GetComponent<Clicker>();
                break;
            }
            backClick = round;
            scroll = GetComponentInChildren<ScrollRect>(true);
            var list = new List<LevelChip>();
            if (scroll != null && scroll.content != null)
            {
                for (int i = 0; i < scroll.content.childCount; i++)
                {
                    var chip = scroll.content.GetChild(i).GetComponent<LevelChip>();
                    if (chip != null) list.Add(chip);
                }
            }
            chips = list.ToArray();
            var texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].transform.parent != transform) continue;
                if (texts[i].alignment == TextAlignmentOptions.MidlineRight) starLabel = texts[i];
            }
        }
#endif

        public static LevelSelectScreen Create(Transform parent, Action back, Action<int> open)
        {
            var root = Ui.Rect(parent, "Levels");
            var screen = root.gameObject.AddComponent<LevelSelectScreen>();
            Sprites.Backdrop(root, false);
            var backBtn = Ui.RoundButton(root, Icons.ArrowBack, 110f, back);
            Ui.TopLeft(backBtn, new Vector2(36f, 36f), new Vector2(110f, 110f));
            if (Sprites.Ribbon != null)
            {
                var ribbon = Ui.Image(root, "Ribbon", Sprites.Ribbon);
                ribbon.color = Color.white;
                ribbon.type = Image.Type.Sliced;
                var rr = ribbon.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
                rr.pivot = new Vector2(0.5f, 1f);
                rr.sizeDelta = new Vector2(560f, 150f);
                rr.anchoredPosition = new Vector2(0f, -16f);
            }
            var title = Ui.Text(root, Strings.Levels, 64, Sprites.Ribbon != null ? Color.white : Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 120f);
            tr.anchoredPosition = new Vector2(0f, -40f);
            if (Sprites.StarFull != null)
            {
                var starIcon = Ui.Image(root, "Star", Sprites.StarFull);
                var si = starIcon.rectTransform;
                si.anchorMin = si.anchorMax = new Vector2(1f, 1f);
                si.pivot = new Vector2(1f, 1f);
                si.sizeDelta = new Vector2(48f, 48f);
                si.anchoredPosition = new Vector2(-200f, -62f);
                starIcon.preserveAspect = true;
            }
            var stars = Ui.Text(root, (Sprites.StarFull != null ? "" : Icons.Star + " ") + SaveService.TotalStars(App.Save), 36, Palette.Text, Fonts.Title, TextAlignmentOptions.MidlineRight);
            var sr = stars.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(1f, 1f);
            sr.pivot = new Vector2(1f, 1f);
            sr.sizeDelta = new Vector2(220f, 80f);
            sr.anchoredPosition = new Vector2(-36f, -50f);

            var scrollGo = new GameObject("Scroll", typeof(RectTransform));
            scrollGo.transform.SetParent(root, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(36f, 24f);
            scrollRt.offsetMax = new Vector2(-36f, -180f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var content = Ui.Rect(scrollRt, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            int rows = 6;
            content.sizeDelta = new Vector2(0f, rows * 210f + 40f);
            scroll.content = content;
            scroll.viewport = scrollRt;
            var current = Mathf.Clamp(App.Save.maxUnlockedLevel, 1, 30);
            for (int i = 0; i < 30; i++)
            {
                int id = i + 1;
                int row = i / 5;
                int col = i % 5;
                if (row % 2 == 1) col = 4 - col;
                bool locked = id > App.Save.maxUnlockedLevel;
                bool done = App.Save.stars[i] > 0;
                Sprite plate = locked ? Sprites.LevelLocked : done ? Sprites.LevelDone : Sprites.LevelOpen;
                var button = Ui.Image(content, "L" + id, plate != null ? plate : Art.Rounded(32, 32, 24, Color.white));
                button.color = plate != null ? Color.white : (locked ? new Color(0.75f, 0.68f, 0.6f, 1f) : done ? Palette.Caramel : Palette.Panel);
                button.preserveAspect = plate != null;
                var rt = button.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(170f, 170f);
                rt.anchoredPosition = new Vector2(col * 190f, -row * 210f - 10f);
                string label = locked ? Icons.Lock : id.ToString();
                var text = Ui.Text(rt, label, locked ? 48 : 56, Palette.Text, locked ? Fonts.Icon : Fonts.Title, TextAlignmentOptions.Center);
                Ui.Stretch(text.rectTransform);
                if (done)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        bool on = s < App.Save.stars[i];
                        var starSprite = on ? Sprites.StarFull : Sprites.StarEmpty;
                        if (starSprite != null)
                        {
                            var star = Ui.Image(rt, "Star", starSprite);
                            star.preserveAspect = true;
                            star.color = Color.white;
                            var st = star.rectTransform;
                            st.anchorMin = st.anchorMax = new Vector2(0.5f, 0f);
                            st.sizeDelta = new Vector2(28f, 28f);
                            st.anchoredPosition = new Vector2((s - 1) * 32f, 18f);
                        }
                        else
                        {
                            var star = Ui.Text(rt, Icons.Star, 22, on ? Palette.Accent : new Color(1f, 1f, 1f, 0.45f), Fonts.Icon, TextAlignmentOptions.Center);
                            var st = star.rectTransform;
                            st.anchorMin = st.anchorMax = new Vector2(0.5f, 0f);
                            st.sizeDelta = new Vector2(28f, 28f);
                            st.anchoredPosition = new Vector2((s - 1) * 30f, 16f);
                        }
                    }
                }
                var def = App.Catalog.Get(id);
                if (def != null && SaveService.IsHard(def) && !locked)
                {
                    var hard = Ui.Text(rt, Strings.Hard, 22, Color.white, Fonts.Bold, TextAlignmentOptions.Center);
                    var hr = hard.rectTransform;
                    hr.anchorMin = hr.anchorMax = new Vector2(1f, 1f);
                    hr.pivot = new Vector2(1f, 1f);
                    hr.sizeDelta = new Vector2(80f, 28f);
                    hr.anchoredPosition = new Vector2(-6f, -6f);
                    hard.color = Palette.Danger;
                }
                int levelId = id;
                var click = button.gameObject.AddComponent<Clicker>();
                click.Handler = () =>
                {
                    if (levelId > App.Save.maxUnlockedLevel)
                    {
                        MainController.Instance.Toast(Strings.FinishFirst(App.Save.maxUnlockedLevel));
                        return;
                    }
                    open(levelId);
                };
                if (id == current) screen.StartCoroutine(screen.Pulse(rt));
            }
            float rowOfCurrent = (current - 1) / 5;
            scroll.verticalNormalizedPosition = 1f - rowOfCurrent / 5f;
            return screen;
        }

        IEnumerator Pulse(RectTransform rt)
        {
            while (rt != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.04f;
                rt.localScale = Vector3.one * s;
                yield return null;
            }
        }
    }
}
