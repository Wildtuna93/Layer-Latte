using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LayerLatte
{
    public class MainController : MonoBehaviour
    {
        public static MainController Instance;

        [SerializeField] RectTransform pages;
        [SerializeField] MenuScreen menu;
        [SerializeField] LevelSelectScreen levelSelect;
        [SerializeField] HowToScreen howTo;
        [SerializeField] StatsScreen statsScreen;
        [SerializeField] SettingsScreen settingsScreen;
        [SerializeField] GameScreen game;
        [SerializeField] Popup popup;
        [SerializeField] Popup winPopup;
        [SerializeField] Popup losePopup;
        [SerializeField] Popup pausePopup;
        [SerializeField] ToastView toast;
        [SerializeField] CoachMark coach;
        [SerializeField] SplashView splash;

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
            GameScreen.ToastHook = message => toast.Show(message);
            GameScreen.PopupHook = ShowPopup;
            GameScreen.HideHook = HidePopups;
            GameScreen.PopupOpenHook = AnyPopup;
            GameScreen.CoachHook = (text, hole, anywhere, closed) => coach.Show(text, hole, anywhere, closed);
            built = true;
            StartCoroutine(StartFlow());
        }

        IEnumerator StartFlow()
        {
            HideScreens();
            if (splash != null) yield return splash.Play();
            if (splash != null) splash.gameObject.SetActive(false);
            if (App.PendingLevel > 0)
            {
                int id = App.PendingLevel;
                bool resume = App.ResumePending;
                App.PendingLevel = 0;
                OpenLevel(id, resume);
            }
            else ShowMenu();
        }

        void Update()
        {
            if (!built) return;
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F8) && pages != null) PourDemo.Begin(pages.parent);
#endif
            if (pages != null) Ui.ApplySafe((RectTransform)pages.parent);
            if (game != null && game.Active && game.gameObject.activeInHierarchy) return;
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

        public void Toast(string message)
        {
            if (toast != null) toast.Show(message);
        }

        public void ShowMenu()
        {
            Clock.Frozen = false;
            where = "menu";
            if (game != null) game.Leave();
            ShowOnly(menu.gameObject);
            menu.Open(Play, ShowLevels, () => ShowHow("menu"), ShowStats, () => ShowSettings("menu"));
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
            where = "game";
            ShowOnly(game.gameObject);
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
            if (game != null) game.Leave();
            ShowOnly(levelSelect.gameObject);
            levelSelect.Open(ShowMenu, id => OpenLevel(id, App.Save.current != null && App.Save.current.levelId == id));
        }

        public void ShowHow(string backTo)
        {
            where = "how";
            history.Push(backTo);
            ShowOnly(howTo.gameObject);
            howTo.Open(ReturnHow);
        }

        void ReturnHow()
        {
            string backTo = history.Count > 0 ? history.Pop() : "menu";
            if (backTo == "game" && game != null && game.Active)
            {
                where = "game";
                ShowOnly(game.gameObject);
                return;
            }
            if (backTo == "settings") ShowSettings("menu");
            else ShowMenu();
        }

        public void ShowStats()
        {
            where = "stats";
            if (game != null) game.Leave();
            ShowOnly(statsScreen.gameObject);
            statsScreen.Open(ShowMenu);
        }

        public void ShowSettings(string backTo)
        {
            where = "settings";
            ShowOnly(settingsScreen.gameObject);
            settingsScreen.Open(() =>
            {
                if (backTo == "game" && game != null && game.Active)
                {
                    where = "game";
                    ShowOnly(game.gameObject);
                }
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
            if (popup != null && popup.Visible) { popup.Hide(); return; }
            if (pausePopup != null && pausePopup.Visible) { pausePopup.Hide(); return; }
            if (winPopup != null && winPopup.Visible) { winPopup.Hide(); return; }
            if (losePopup != null && losePopup.Visible) { losePopup.Hide(); return; }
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

        void ShowPopup(string title, string body, Action back, PopupButton[] buttons)
        {
            Popup view = popup;
            if (title == Strings.Paused || title == Strings.RestartAsk) view = pausePopup != null ? pausePopup : popup;
            else if (title == Strings.OrderComplete) view = winPopup != null ? winPopup : popup;
            else if (title == Strings.Oops) view = losePopup != null ? losePopup : popup;
            if (view != null) view.Show(title, body, back, buttons);
        }

        void HidePopups()
        {
            if (popup != null) popup.Hide();
            if (winPopup != null) winPopup.Hide();
            if (losePopup != null) losePopup.Hide();
            if (pausePopup != null) pausePopup.Hide();
        }

        bool AnyPopup()
        {
            if (popup != null && popup.Visible) return true;
            if (winPopup != null && winPopup.Visible) return true;
            if (losePopup != null && losePopup.Visible) return true;
            if (pausePopup != null && pausePopup.Visible) return true;
            return coach != null && coach.Visible;
        }

        void HideScreens()
        {
            if (menu != null) menu.gameObject.SetActive(false);
            if (levelSelect != null) levelSelect.gameObject.SetActive(false);
            if (howTo != null) howTo.gameObject.SetActive(false);
            if (statsScreen != null) statsScreen.gameObject.SetActive(false);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
            if (game != null && !game.Active) game.gameObject.SetActive(false);
            if (splash != null) splash.gameObject.SetActive(false);
        }

        void ShowOnly(GameObject screen)
        {
            if (menu != null) menu.gameObject.SetActive(menu.gameObject == screen);
            if (levelSelect != null) levelSelect.gameObject.SetActive(levelSelect.gameObject == screen);
            if (howTo != null) howTo.gameObject.SetActive(howTo.gameObject == screen);
            if (statsScreen != null) statsScreen.gameObject.SetActive(statsScreen.gameObject == screen);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(settingsScreen.gameObject == screen);
            if (game != null) game.gameObject.SetActive(game.gameObject == screen);
            if (splash != null && splash.gameObject != screen) splash.gameObject.SetActive(false);
            if (screen != null) screen.SetActive(true);
        }
    }
}
