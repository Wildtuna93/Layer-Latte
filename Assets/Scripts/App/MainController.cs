using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LayerLatte
{
    public class MainController : MonoBehaviour
    {
        public static MainController Instance;

        RectTransform pages;
        Popup popup;
        ToastView toast;
        CoachMark coach;
        GameScreen game;
        string where = "menu";
        readonly Stack<string> history = new Stack<string>();
        bool built;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            App.Bootstrap();
            var canvas = Ui.BuildCanvas("Main");
            var safe = Ui.SafeArea(canvas.transform);
            pages = Ui.Rect(safe, "Pages");
            game = GameScreen.Create(pages);
            popup = Popup.Create(safe);
            toast = ToastView.Create(safe);
            coach = CoachMark.Create(safe);
            GameScreen.ToastHook = message => toast.Show(message);
            GameScreen.PopupHook = (title, body, back, buttons) => popup.Show(title, body, back, buttons);
            GameScreen.HideHook = () => popup.Hide();
            GameScreen.PopupOpenHook = () => popup.Visible || coach.Visible;
            GameScreen.CoachHook = (text, hole, anywhere, closed) => coach.Show(text, hole, anywhere, closed);
            built = true;
            if (App.PendingLevel > 0)
            {
                int id = App.PendingLevel;
                bool resume = App.ResumePending;
                App.PendingLevel = 0;
                OpenLevel(id, resume);
            }
            else ShowMenu();
#if UNITY_EDITOR
            PourDemo.TryFlag(safe);
#endif
        }

        void Update()
        {
            if (!built) return;
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F8) && pages != null) PourDemo.Begin(pages.parent);
#endif
            Ui.ApplySafe((RectTransform)pages.parent);
            if (game.Active) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                Immersive.Apply();
                if (AudioManager.I != null) AudioManager.I.ResumeFromBackground();
                return;
            }
            if (game != null && game.Active)
            {
                game.SaveParty();
                Clock.Frozen = true;
            }
            if (AudioManager.I != null) AudioManager.I.PauseForBackground();
        }

        public void Toast(string message) { toast.Show(message); }

        public void ShowMenu()
        {
            Clock.Frozen = false;
            where = "menu";
            ClearPages(null);
            int starsBefore = 0;
            MenuScreen.Create(pages, Play, () => ShowLevels(), () => ShowHow("menu"), ShowStats, () => ShowSettings("menu"));
            game.gameObject.SetActive(false);
        }

        public void Play()
        {
            if (App.Save.current != null) OpenLevel(App.Save.current.levelId, true);
            else OpenLevel(Mathf.Clamp(App.Save.maxUnlockedLevel, 1, 30), false);
        }

        public void OpenLevel(int id, bool resume)
        {
            var level = App.Catalog.Get(id);
            if (level == null) return;
            ClearPages(game.gameObject);
            where = "game";
            var fresh = new List<string>();
            if (!resume)
            {
                for (int i = 0; i < level.Drinks.Length; i++)
                {
                    if (!App.Save.recipesSeen.Contains(level.Drinks[i]) && !fresh.Contains(level.Drinks[i]))
                        fresh.Add(level.Drinks[i]);
                }
            }
            if (fresh.Count > 0) ShowRecipes(fresh, 0, level, resume);
            else StartLevel(level, resume);
        }

        void ShowRecipes(List<string> ids, int index, LevelDef level, bool resume)
        {
            if (index >= ids.Count)
            {
                StartLevel(level, resume);
                return;
            }
            string id = ids[index];
            App.Save.recipesSeen.Add(id);
            App.Persist();
            var recipe = App.Catalog.Recipes[id];
            string layers = "";
            for (int i = 0; i < recipe.Length; i++)
            {
                if (i > 0) layers += " → ";
                layers += Strings.Ingredient(recipe[i]);
            }
            popup.Show(Strings.NewRecipe, Strings.Drink(id) + "\n" + layers, () =>
            {
                popup.Hide();
                ShowRecipes(ids, index + 1, level, resume);
            }, new PopupButton
            {
                Label = Strings.GotIt,
                Primary = true,
                Handler = () =>
                {
                    popup.Hide();
                    ShowRecipes(ids, index + 1, level, resume);
                }
            });
        }

        void StartLevel(LevelDef level, bool resume)
        {
            Party party = null;
            if (resume && App.Save.current != null && App.Save.current.levelId == level.Id) party = App.Save.current;
            game.RequestMenu = ShowMenu;
            game.RequestLevels = ShowLevels;
            game.RequestHow = () => ShowHow("game");
            game.RequestLevel = next => OpenLevel(next, false);
            game.Begin(level, party);
        }

        public void ShowLevels()
        {
            Clock.Frozen = false;
            where = "levels";
            ClearPages(null);
            LevelSelectScreen.Create(pages, ShowMenu, id => OpenLevel(id, App.Save.current != null && App.Save.current.levelId == id));
        }

        public void ShowHow(string backTo)
        {
            where = "how";
            history.Push(backTo);
            ClearPages(null);
            HowToScreen.Create(pages, () => ReturnHow());
        }

        void ReturnHow()
        {
            string backTo = history.Count > 0 ? history.Pop() : "menu";
            if (backTo == "game" && game.Active) { where = "game"; return; }
            if (backTo == "settings") ShowSettings("menu");
            else ShowMenu();
        }

        public void ShowStats()
        {
            where = "stats";
            ClearPages(null);
            StatsScreen.Create(pages, ShowMenu);
        }

        public void ShowSettings(string backTo)
        {
            where = "settings";
            ClearPages(null);
            SettingsScreen.Create(pages, () =>
            {
                if (backTo == "game" && game.Active) where = "game";
                else ShowMenu();
            }, () => ShowHow("settings"), ConfirmReset);
        }

        void ConfirmReset()
        {
            popup.Show(Strings.ResetAsk, "", () => popup.Hide(),
                new PopupButton
                {
                    Label = Strings.Reset,
                    Primary = true,
                    Danger = true,
                    Handler = () =>
                    {
                        App.Save = SaveService.Fresh();
                        App.Persist();
                        popup.Hide();
                        toast.Show(Strings.ProgressReset);
                        SceneManager.LoadScene("Boot");
                    }
                },
                new PopupButton { Label = Strings.Cancel, Primary = false, Handler = () => popup.Hide() });
        }

        public void Back()
        {
            if (popup.Visible)
            {
                popup.Hide();
                return;
            }
            if (where == "menu")
            {
                popup.Show(Strings.LeaveCafe, "", () => popup.Hide(),
                    new PopupButton { Label = Strings.Stay, Primary = true, Handler = () => popup.Hide() },
                    new PopupButton { Label = Strings.Exit, Primary = false, Handler = Immersive.Minimize });
            }
            else if (where == "levels" || where == "stats") ShowMenu();
            else if (where == "how") ReturnHow();
            else if (where == "settings") ShowMenu();
        }

        void ClearPages(GameObject keep)
        {
            for (int i = pages.childCount - 1; i >= 0; i--)
            {
                var child = pages.GetChild(i).gameObject;
                if (child == keep) continue;
                if (child == game.gameObject)
                {
                    child.SetActive(false);
                    continue;
                }
                Destroy(child);
            }
        }
    }
}
