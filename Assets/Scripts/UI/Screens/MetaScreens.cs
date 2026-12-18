using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class MenuScreen : MonoBehaviour
    {
        public static MenuScreen Create(Transform parent, Action play, Action levels, Action how, Action stats, Action settings)
        {
            var root = Ui.Rect(parent, "Menu");
            var screen = root.gameObject.AddComponent<MenuScreen>();
            Sprites.Backdrop(root, false);
            var statsBtn = Ui.RoundButton(root, Icons.BarChart, 110f, stats);
            Ui.TopLeft(statsBtn, new Vector2(48f, 48f), new Vector2(110f, 110f));
            var setBtn = Ui.RoundButton(root, Icons.Settings, 110f, settings);
            setBtn.anchorMin = setBtn.anchorMax = new Vector2(1f, 1f);
            setBtn.pivot = new Vector2(1f, 1f);
            setBtn.anchoredPosition = new Vector2(-48f, -48f);
            setBtn.sizeDelta = new Vector2(110f, 110f);

            if (Sprites.Logo != null)
            {
                var logo = Ui.Image(root, "Logo", Sprites.Logo);
                var lr = logo.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 1f);
                lr.pivot = new Vector2(0.5f, 1f);
                lr.sizeDelta = new Vector2(680f, 220f);
                lr.anchoredPosition = new Vector2(0f, -160f);
                logo.preserveAspect = true;
                logo.color = Color.white;
            }

            for (int i = 0; i < 3; i++)
            {
                string[] drinks = { "latte", "mocha", "berry_raf" };
                var cup = VesselWidget.Create(root, true, new Vector2(180f, 280f));
                var rt = cup.Root;
                rt.anchorMin = rt.anchorMax = new Vector2(0.26f + i * 0.15f, 0.66f);
                var recipe = App.Catalog.Recipes[drinks[i]];
                cup.ShowCup(recipe, recipe.Length, false);
                cup.OnTap = widget =>
                {
                    widget.Kick(14f);
                    AudioManager.I.Play(Synth.Bloop);
                };
                screen.StartCoroutine(screen.Idle(cup));
            }

            var machine = Ui.Image(root, "Machine", Sprites.Machine != null ? Sprites.Machine : Art.Rounded(48, 48, 28, Palette.Counter));
            var mr = machine.rectTransform;
            mr.anchorMin = mr.anchorMax = new Vector2(1f, 0f);
            mr.pivot = new Vector2(1f, 0f);
            mr.sizeDelta = new Vector2(210f, 300f);
            mr.anchoredPosition = new Vector2(-8f, 470f);
            machine.preserveAspect = Sprites.Machine != null;
            machine.color = Sprites.Machine != null ? Color.white : Palette.Counter;

            const float playCenter = 900f;
            const float levelsCenter = 700f;
            const float howCenter = 520f;
            const float starCenter = 1088f;

            int stars = SaveService.TotalStars(App.Save);
            if (Sprites.StarFull != null)
            {
                var starIcon = Ui.Image(root, "Star", Sprites.StarFull);
                var si = starIcon.rectTransform;
                Pin(si, starCenter, new Vector2(48f, 48f));
                si.anchoredPosition = new Vector2(-130f, starCenter);
                starIcon.preserveAspect = true;
            }
            var starRow = Ui.Text(root, (Sprites.StarFull != null ? "" : Icons.Star + "  ") + Strings.StarCount(stars), 42, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var sr = starRow.rectTransform;
            Pin(sr, starCenter, new Vector2(420f, 70f));
            if (Sprites.StarFull != null) sr.anchoredPosition = new Vector2(28f, starCenter);

            var playBtn = Ui.Button(root, Strings.Play, new Vector2(680f, 180f), true, play);
            Pin(playBtn, playCenter, new Vector2(640f, 180f));
            playBtn.anchoredPosition = new Vector2(-56f, playCenter);
            var playLabel = playBtn.GetComponentInChildren<TMP_Text>();
            if (playLabel != null)
            {
                playLabel.rectTransform.anchorMin = new Vector2(0.12f, 0.52f);
                playLabel.rectTransform.anchorMax = new Vector2(0.88f, 0.86f);
                playLabel.rectTransform.offsetMin = Vector2.zero;
                playLabel.rectTransform.offsetMax = Vector2.zero;
            }
            var sub = Ui.Text(playBtn, Strings.Level(NextLevel()), 28, new Color(1f, 1f, 1f, 0.92f), Fonts.Body, TextAlignmentOptions.Center);
            var subRt = sub.rectTransform;
            subRt.anchorMin = new Vector2(0.12f, 0.28f);
            subRt.anchorMax = new Vector2(0.88f, 0.52f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            screen.StartCoroutine(screen.Breathe(playBtn));

            var levelsBtn = Ui.Button(root, Strings.Levels, new Vector2(680f, 156f), false, levels);
            Pin(levelsBtn, levelsCenter, new Vector2(640f, 156f));
            levelsBtn.anchoredPosition = new Vector2(-56f, levelsCenter);
            var howBtn = Ui.Button(root, Strings.HowToPlay, new Vector2(640f, 156f), false, how);
            Pin(howBtn, howCenter, new Vector2(640f, 156f));
            howBtn.anchoredPosition = new Vector2(-56f, howCenter);
            return screen;
        }

        static void Pin(RectTransform rt, float centerFromBottom, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(0f, centerFromBottom);
        }

        static int NextLevel()
        {
            if (App.Save.current != null) return App.Save.current.levelId;
            return Mathf.Clamp(App.Save.maxUnlockedLevel, 1, 30);
        }

        IEnumerator Idle(VesselWidget cup)
        {
            while (true)
            {
                cup.Tick(Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator Breathe(RectTransform button)
        {
            while (true)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f) * 0.02f;
                button.localScale = Vector3.one * Mathf.Lerp(1f, 1.04f, (s - 0.98f) / 0.04f);
                yield return null;
            }
        }
    }

    public class LevelSelectScreen : MonoBehaviour
    {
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

    public class HowToScreen : MonoBehaviour
    {
        int page;
        TMP_Text body;
        TMP_Text dots;
        readonly string[] pages =
        {
            Strings.How1, Strings.How2, Strings.How3, Strings.How4
        };

        public static HowToScreen Create(Transform parent, Action close)
        {
            var root = Ui.Rect(parent, "How");
            var screen = root.gameObject.AddComponent<HowToScreen>();
            Sprites.Backdrop(root, false);
            var x = Ui.RoundButton(root, Icons.Close, 110f, close);
            Ui.TopLeft(x, new Vector2(36f, 36f), new Vector2(110f, 110f));
            var title = Ui.Text(root, Strings.HowToPlay, 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 100f);
            tr.anchoredPosition = new Vector2(0f, -48f);
            var card = Ui.Image(root, "Card", Sprites.Panel != null ? Sprites.Panel : Art.Rounded(48, 48, 32, Color.white));
            Ui.Card(card);
            var cr = card.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.58f);
            cr.sizeDelta = new Vector2(900f, 780f);
            var demo = VesselWidget.Create(cr, true, new Vector2(220f, 320f));
            demo.Root.anchoredPosition = new Vector2(0f, 80f);
            var recipe = App.Catalog.Recipes["latte"];
            demo.ShowCup(recipe, 2, false);
            screen.StartCoroutine(screen.Loop(demo));
            screen.body = Ui.Text(cr, screen.pages[0], 36, Palette.Text, Fonts.Body, TextAlignmentOptions.Center);
            var br = screen.body.rectTransform;
            br.anchorMin = new Vector2(0f, 0f);
            br.anchorMax = new Vector2(1f, 0.35f);
            br.offsetMin = new Vector2(32f, 24f);
            br.offsetMax = new Vector2(-32f, 0f);
            var left = Ui.RoundButton(root, Icons.ChevronLeft, 110f, () => screen.Step(-1));
            left.anchorMin = left.anchorMax = new Vector2(0.5f, 0.28f);
            left.anchoredPosition = new Vector2(-160f, 0f);
            var right = Ui.RoundButton(root, Icons.ChevronRight, 110f, () => screen.Step(1));
            right.anchorMin = right.anchorMax = new Vector2(0.5f, 0.28f);
            right.anchoredPosition = new Vector2(160f, 0f);
            screen.dots = Ui.Text(root, "● ○ ○ ○", 36, Palette.Text, Fonts.Body, TextAlignmentOptions.Center);
            var dr = screen.dots.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.28f);
            dr.sizeDelta = new Vector2(200f, 50f);
            var got = Ui.Button(root, Strings.GotIt, new Vector2(720f, 170f), true, close);
            got.anchorMin = got.anchorMax = new Vector2(0.5f, 0.12f);
            return screen;
        }

        void Step(int dir)
        {
            page = (page + dir + pages.Length) % pages.Length;
            body.text = pages[page];
            var marks = new string[pages.Length];
            for (int i = 0; i < marks.Length; i++) marks[i] = i == page ? "●" : "○";
            dots.text = string.Join(" ", marks);
        }

        IEnumerator Loop(VesselWidget cup)
        {
            var recipe = App.Catalog.Recipes["latte"];
            int filled = 1;
            while (true)
            {
                cup.Tick(Time.deltaTime);
                filled = filled % recipe.Length + 1;
                cup.ShowCup(recipe, filled, false);
                cup.Kick(8f);
                yield return new WaitForSeconds(0.7f);
            }
        }
    }

    public class StatsScreen : MonoBehaviour
    {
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
                fav == null ? Strings.FavoriteEmpty : Strings.Drink(fav)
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

    public class SettingsScreen : MonoBehaviour
    {
        public static SettingsScreen Create(Transform parent, Action back, Action how, Action reset)
        {
            var root = Ui.Rect(parent, "Settings");
            Sprites.Backdrop(root, false);
            var backBtn = Ui.RoundButton(root, Icons.ArrowBack, 110f, back);
            Ui.TopLeft(backBtn, new Vector2(36f, 36f), new Vector2(110f, 110f));
            var title = Ui.Text(root, Strings.Settings, 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 110f);
            tr.anchoredPosition = new Vector2(0f, -40f);
            AddToggle(root, 0, Icons.Music, Strings.Music, App.Save.music, value => { App.Save.music = value; App.Persist(); AudioManager.I.ApplyMusic(); });
            AddToggle(root, 1, Icons.Volume, Strings.Sounds, App.Save.sounds, value => { App.Save.sounds = value; App.Persist(); });
            AddToggle(root, 2, Icons.Vibration, Strings.Vibration, App.Save.vibration, value => { App.Save.vibration = value; App.Persist(); });
            AddToggle(root, 3, Icons.Lightbulb, Strings.ShowMoves, App.Save.showMoves, value => { App.Save.showMoves = value; App.Persist(); });
            var howBtn = Ui.Button(root, Strings.HowToPlay, new Vector2(720f, 150f), false, how);
            howBtn.anchorMin = howBtn.anchorMax = new Vector2(0.5f, 0.28f);
            var resetBtn = Ui.Button(root, Strings.ResetProgress, new Vector2(720f, 150f), false, reset);
            resetBtn.anchorMin = resetBtn.anchorMax = new Vector2(0.5f, 0.16f);
            var resetLabel = resetBtn.GetComponentInChildren<TMP_Text>();
            if (resetLabel != null) resetLabel.color = Palette.Danger;
            var version = Ui.Text(root, Strings.Version, 28, Palette.TextSoft, Fonts.Body, TextAlignmentOptions.Center);
            var vr = version.rectTransform;
            vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 0f);
            vr.sizeDelta = new Vector2(200f, 40f);
            vr.anchoredPosition = new Vector2(0f, 36f);
            return root.gameObject.AddComponent<SettingsScreen>();
        }

        static void AddToggle(Transform parent, int index, string icon, string label, bool on, Action<bool> changed)
        {
            var row = Ui.Image(parent, label, Sprites.Panel != null ? Sprites.Panel : Art.Rounded(32, 32, 24, Color.white));
            Ui.Card(row);
            var rt = row.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(960f, 140f);
            rt.anchoredPosition = new Vector2(0f, -200f - index * 160f);
            var ic = Ui.Text(rt, icon, 48, Palette.Text, Fonts.Icon, TextAlignmentOptions.Center);
            var ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.sizeDelta = new Vector2(100f, 100f);
            ir.anchoredPosition = new Vector2(70f, 0f);
            var text = Ui.Text(rt, label, 40, Palette.Text, Fonts.Bold, TextAlignmentOptions.MidlineLeft);
            var tr = text.rectTransform;
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(140f, 0f);
            tr.offsetMax = new Vector2(-180f, 0f);
            bool state = on;
            var track = Ui.Image(rt, "Track", Art.Rounded(80, 40, 28, Color.white));
            track.type = Image.Type.Sliced;
            track.color = state ? Palette.Caramel : new Color(0.78f, 0.72f, 0.64f, 1f);
            var trk = track.rectTransform;
            trk.anchorMin = trk.anchorMax = new Vector2(1f, 0.5f);
            trk.pivot = new Vector2(1f, 0.5f);
            trk.sizeDelta = new Vector2(112f, 58f);
            trk.anchoredPosition = new Vector2(-36f, 0f);
            var thumb = Ui.Image(trk, "Thumb", Art.Circle(32, Color.white));
            thumb.type = Image.Type.Simple;
            thumb.color = Color.white;
            var th = thumb.rectTransform;
            th.anchorMin = th.anchorMax = new Vector2(0f, 0.5f);
            th.sizeDelta = new Vector2(44f, 44f);
            th.anchoredPosition = new Vector2(state ? 84f : 28f, 0f);
            var click = row.gameObject.AddComponent<Clicker>();
            click.Handler = () =>
            {
                state = !state;
                track.color = state ? Palette.Caramel : new Color(0.78f, 0.72f, 0.64f, 1f);
                th.anchoredPosition = new Vector2(state ? 84f : 28f, 0f);
                changed(state);
            };
        }
    }
}
