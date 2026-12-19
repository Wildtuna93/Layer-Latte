using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LayerLatte
{
    public class GameController : MonoBehaviour
    {
        [SerializeField] RectTransform pages;
        [SerializeField] GameScreen game;
        [SerializeField] Popup popup;
        [SerializeField] Popup winPopup;
        [SerializeField] Popup losePopup;
        [SerializeField] Popup pausePopup;
        [SerializeField] ToastView toast;
        [SerializeField] CoachMark coach;

        bool built;

        void Start()
        {
            App.Bootstrap();
            GameScreen.ToastHook = message => { if (toast != null) toast.Show(message); };
            GameScreen.PopupHook = ShowPopup;
            GameScreen.HideHook = HidePopups;
            GameScreen.PopupOpenHook = AnyPopup;
            GameScreen.CoachHook = (text, hole, anywhere, closed) => { if (coach != null) coach.Show(text, hole, anywhere, closed); };
            built = true;
            int id = App.PendingLevel;
            bool resume = App.ResumePending;
            App.PendingLevel = 0;
            App.ResumePending = false;
            var service = App.PendingServiceMode;
            App.PendingServiceMode = ServiceMode.None;
            if (service != ServiceMode.None)
            {
                StartService(service);
                return;
            }
            if (id < 1) id = App.ContinueLevel();
            OpenLevel(id, resume);
        }

        void Update()
        {
            if (!built) return;
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F8) && pages != null) PourDemo.Begin(pages.parent);
            if (Input.GetKeyDown(KeyCode.F9) && pages != null)
            {
                var game = pages.GetComponentInChildren<GameScreen>(true);
                if (game != null) DrinkShowcase.Begin(pages.parent, game.CupPrefab, game.XlCupPrefab);
            }
#endif
            if (pages != null) Ui.ApplySafe((RectTransform)pages.parent);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                Immersive.Apply();
                if (AudioManager.I != null) AudioManager.I.ResumeFromBackground();
                return;
            }
            if (game != null && game.Active) game.SaveParty();
            if (AudioManager.I != null) AudioManager.I.PauseForBackground();
        }

        public void OpenLevel(int id, bool resume)
        {
            var level = App.Catalog.Get(id);
            if (level == null) return;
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
            game.RequestMenu = GoMenu;
            game.RequestLevels = GoLevels;
            game.RequestHow = GoHow;
            game.RequestLevel = next =>
            {
                App.PendingLevel = next;
                App.ResumePending = false;
                SceneManager.LoadScene("Game");
            };
            game.Begin(level, party);
        }

        void StartService(ServiceMode mode)
        {
            game.RequestMenu = GoMenu;
            game.RequestLevels = GoMenu;
            game.RequestHow = GoHow;
            game.RequestLevel = next =>
            {
                App.PendingLevel = next;
                App.ResumePending = false;
                SceneManager.LoadScene("Game");
            };
            if (mode == ServiceMode.Shift) game.BeginShift();
            else game.BeginEndless();
        }

        void GoMenu()
        {
            AudioManager.I?.ResumeMusicAfterLoss();
            if (game != null && game.Active) game.SaveParty();
            App.PendingLevel = 0;
            App.OpenLevels = false;
            App.OpenHow = false;
            SceneManager.LoadScene("Main");
        }

        void GoLevels()
        {
            AudioManager.I?.ResumeMusicAfterLoss();
            if (game != null && game.Active) game.SaveParty();
            App.PendingLevel = 0;
            App.OpenLevels = true;
            SceneManager.LoadScene("Main");
        }

        void GoHow()
        {
            if (game != null && game.Active) game.SaveParty();
            App.OpenHow = true;
            App.HowReturn = "game";
            SceneManager.LoadScene("Main");
        }

        void ShowPopup(string title, string body, Action back, PopupButton[] buttons)
        {
            Popup view = popup;
            if (title == Strings.Paused || title == Strings.RestartAsk) view = pausePopup != null ? pausePopup : popup;
            else if (title == Strings.OrderComplete) view = winPopup != null ? winPopup : popup;
            else if (title == Strings.Oops || title == Strings.ShiftOver) view = losePopup != null ? losePopup : popup;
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
    }
}
