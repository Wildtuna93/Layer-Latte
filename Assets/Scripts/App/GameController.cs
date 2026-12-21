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
        [SerializeField] RecipePopup recipePopup;
        [SerializeField] Popup winPopup;
        [SerializeField] Popup losePopup;
        [SerializeField] Popup pausePopup;
        // Restart / leave confirmations with the energy warning (Popup_Confirm in the scene).
        [SerializeField] Popup confirmPopup;
        [SerializeField] EnergyPopup energyPopup;
        [SerializeField] CardPopup cardPopup;
        [SerializeField] LevelRewardView levelRewardView;
        [SerializeField] RewardAmount serviceReward;
        [SerializeField] ToastView toast;
        [SerializeField] CoachMark coach;

        bool built;
        LevelMetaReward pendingLevelReward;
        int rewardStars;
        int? pendingServiceReward;
        int pendingEnergyLoss;

        void Start()
        {
            App.Bootstrap();
            GameScreen.ToastHook = message => { if (toast != null) toast.Show(message); };
            GameScreen.PopupHook = ShowPopup;
            GameScreen.HideHook = HidePopups;
            GameScreen.PopupOpenHook = AnyPopup;
            GameScreen.CoachHook = (text, hole, anywhere, closed) => { if (coach != null) coach.Show(text, hole, anywhere, closed); };
            game.PresentCards = cardPopup.Show;
            game.PresentLevelReward = (reward, stars) => { pendingLevelReward = reward; rewardStars = stars; };
            game.PresentRunReward = coins => pendingServiceReward = coins;
            game.PresentEnergyLoss = energy => pendingEnergyLoss = energy;
            game.RequestEnergyPopup = (cost, fromResult, closed) => energyPopup.Open(cost, closed, fromResult ? (Action)GoMenu : null);
            MetaService.FriendshipRaised = FriendshipToast;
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
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (energyPopup.Visible) energyPopup.Close();
                else if (cardPopup.Visible) cardPopup.Back();
                else if (recipePopup.Visible) recipePopup.Hide();
            }
        }

        void OnDestroy()
        {
            if (MetaService.FriendshipRaised == FriendshipToast) MetaService.FriendshipRaised = null;
        }

        void FriendshipToast(int guest, int level)
        {
            var def = MetaService.Data.Guests[guest];
            if (toast != null)
                toast.ShowFriendship(Strings.FriendshipUp(def.Name, MetaService.Data.Friendship[level].Title));
            AudioManager.I?.Play(Synth.LevelUp);
            Haptics.Pulse(25);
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
            int cost = MetaService.EnergyForLevel(id);
            if (!MetaService.CanAfford(cost)) { energyPopup.Open(cost, GoMenu); return; }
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
            recipePopup.Show(id, () => ShowRecipes(ids, index + 1, level, resume));
        }

        void StartLevel(LevelDef level, bool resume)
        {
            Party party = null;
            if (resume && App.Save.current != null && App.Save.current.levelId == level.Id) party = App.Save.current;
            game.RequestMenu = GoMenu;
            game.RequestLevels = GoLevels;
            game.RequestHow = GoHow;
            game.RequestLevel = GoToLevel;
            game.Begin(level, party);
        }

        void StartService(ServiceMode mode)
        {
            game.RequestMenu = GoMenu;
            game.RequestLevels = GoMenu;
            game.RequestHow = GoHow;
            game.RequestLevel = GoToLevel;
            if (mode == ServiceMode.Shift) game.BeginShift();
            else game.BeginEndless();
        }

        void GoToLevel(int next)
        {
            int cost = MetaService.EnergyForLevel(next);
            if (!MetaService.CanAfford(cost)) { energyPopup.Open(cost, null, GoMenu); return; }
            App.PendingLevel = next;
            App.ResumePending = false;
            SceneManager.LoadScene("Game");
        }

        void GoMenu()
        {
            if (game != null && game.Active && game.Endless)
            {
                game.FinishService(ReturnToMenu);
                return;
            }
            ReturnToMenu();
        }

        void ReturnToMenu()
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
            if (coach != null && coach.Visible) coach.Dismiss();
            Popup view = popup;
            bool confirm = title == Strings.RestartAsk || title == Strings.RestartShiftAsk || title == Strings.LeaveShiftAsk;
            if (confirm && confirmPopup != null) view = confirmPopup;
            else if (title == Strings.Paused || confirm) view = pausePopup != null ? pausePopup : popup;
            else if (title == Strings.OrderComplete) view = winPopup != null ? winPopup : popup;
            else if (title == Strings.Oops || title == Strings.ShiftOver) view = losePopup != null ? losePopup : popup;
            if (serviceReward != null) serviceReward.gameObject.SetActive(false);
            if (confirmPopup != null && view != confirmPopup) confirmPopup.Hide();
            if (view == confirmPopup && pausePopup != null) pausePopup.Hide();
            if (view != null)
            {
                view.SetEnergyLoss(title == Strings.Oops || confirm ? pendingEnergyLoss : 0);
                view.Show(title, body, back, buttons);
            }
            pendingEnergyLoss = 0;
            if (title == Strings.OrderComplete && pendingLevelReward != null)
            {
                levelRewardView.Show(pendingLevelReward, rewardStars);
                pendingLevelReward = null;
            }
            if (title == Strings.ShiftOver && pendingServiceReward.HasValue)
            {
                serviceReward.Show(pendingServiceReward.Value);
                pendingServiceReward = null;
            }
        }

        void HidePopups()
        {
            if (popup != null) popup.Hide();
            if (winPopup != null) winPopup.Hide();
            if (losePopup != null) losePopup.Hide();
            if (pausePopup != null) pausePopup.Hide();
            if (confirmPopup != null) confirmPopup.Hide();
        }

        bool AnyPopup()
        {
            if (recipePopup.Visible) return true;
            if (popup != null && popup.Visible) return true;
            if (winPopup != null && winPopup.Visible) return true;
            if (losePopup != null && losePopup.Visible) return true;
            if (pausePopup != null && pausePopup.Visible) return true;
            if (confirmPopup != null && confirmPopup.Visible) return true;
            return energyPopup.Visible || cardPopup.Visible || (coach != null && coach.Visible);
        }
    }
}
