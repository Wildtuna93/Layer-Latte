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
        [SerializeField] GuestsScreen guestsScreen;
        [SerializeField] EnergyPopup energyPopup;
        [SerializeField] Popup popup;
        [SerializeField] ToastView toast;
        [SerializeField] SplashView splash;

        string where = "menu";
        readonly Stack<string> history = new Stack<string>();
        bool built;
        bool enteringGame;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            App.Bootstrap();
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
                SceneManager.LoadScene("Game");
                yield break;
            }
            if (App.OpenLevels)
            {
                App.OpenLevels = false;
                ShowLevels();
                yield break;
            }
            if (App.OpenHow)
            {
                App.OpenHow = false;
                ShowHow(string.IsNullOrEmpty(App.HowReturn) ? "menu" : App.HowReturn);
                yield break;
            }
            ShowMenu();
        }

        void Update()
        {
            if (!built) return;
            if (pages != null) Ui.ApplySafe((RectTransform)pages.parent);
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                Immersive.Apply();
                if (AudioManager.I != null) AudioManager.I.ResumeFromBackground();
                if (built && where == "menu") menu.RefreshWallet();
                return;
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
            ShowOnly(menu.gameObject);
            menu.Open(Play, ShowLevels, () => ShowHow("menu"), ShowStats, () => ShowSettings("menu"));
        }

        public void PlayEndless() { StartService(ServiceMode.Endless); }

        public void PlayShift() { StartService(ServiceMode.Shift); }

        void StartService(ServiceMode mode)
        {
            if (enteringGame) return;
            int price = MetaService.EnergyForService(mode);
            if (!MetaService.TrySpendEnergy(price))
            {
                menu.ShowDenied(mode);
                energyPopup.Open(price);
                return;
            }
            enteringGame = true;
            menu.RefreshWallet();
            Haptics.Pulse(10);
            StartCoroutine(EnterService(mode));
        }

        IEnumerator EnterService(ServiceMode mode)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            App.PendingServiceMode = mode;
            App.PendingLevel = 0;
            SceneManager.LoadScene("Game");
        }

        public void Play()
        {
            var party = App.Save.current;
            if (party != null && party.levelId >= 1) OpenLevel(party.levelId, true);
            else OpenLevel(App.ContinueLevel(), false);
        }

        public void OpenLevel(int id, bool resume)
        {
            if (enteringGame || App.Catalog.Get(id) == null) return;
            int cost = MetaService.EnergyForLevel(id);
            if (!MetaService.CanAfford(cost)) { energyPopup.Open(cost); return; }
            enteringGame = true;
            App.PendingLevel = id;
            App.ResumePending = resume;
            SceneManager.LoadScene("Game");
        }

        public void ShowLevels()
        {
            Clock.Frozen = false;
            where = "levels";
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
            if (backTo == "game")
            {
                var party = App.Save.current;
                bool resume = party != null && party.levelId >= 1;
                OpenLevel(resume ? party.levelId : App.ContinueLevel(), resume);
                return;
            }
            if (backTo == "settings") ShowSettings("menu");
            else ShowMenu();
        }

        public void ShowGuests()
        {
            where = "guests";
            ShowOnly(guestsScreen.gameObject);
            guestsScreen.Open(ShowMenu, Toast);
            menu.RefreshGuestNotice();
        }

        public void ShowStats()
        {
            where = "stats";
            ShowOnly(statsScreen.gameObject);
            statsScreen.Open(ShowMenu);
        }

        public void ShowSettings(string backTo)
        {
            where = "settings";
            ShowOnly(settingsScreen.gameObject);
            settingsScreen.Open(() => ShowMenu(), () => ShowHow("settings"), ConfirmReset);
        }

        void ConfirmReset()
        {
            popup.Show(Strings.ResetAsk, Strings.ResetWarning, () => popup.Hide(),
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
            if (energyPopup != null && energyPopup.Visible) { energyPopup.Close(); return; }
            if (popup != null && popup.Visible) { popup.Hide(); return; }
            if (where == "guests")
            {
                if (!guestsScreen.CloseDetail()) ShowMenu();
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

        void HideScreens()
        {
            if (menu != null) menu.gameObject.SetActive(false);
            if (levelSelect != null) levelSelect.gameObject.SetActive(false);
            if (howTo != null) howTo.gameObject.SetActive(false);
            if (statsScreen != null) statsScreen.gameObject.SetActive(false);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
            if (guestsScreen != null) guestsScreen.gameObject.SetActive(false);
            if (splash != null) splash.gameObject.SetActive(false);
        }

        void ShowOnly(GameObject screen)
        {
            if (menu != null) menu.gameObject.SetActive(menu.gameObject == screen);
            if (levelSelect != null) levelSelect.gameObject.SetActive(levelSelect.gameObject == screen);
            if (howTo != null) howTo.gameObject.SetActive(howTo.gameObject == screen);
            if (statsScreen != null) statsScreen.gameObject.SetActive(statsScreen.gameObject == screen);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(settingsScreen.gameObject == screen);
            if (guestsScreen != null) guestsScreen.gameObject.SetActive(guestsScreen.gameObject == screen);
            if (splash != null && splash.gameObject != screen) splash.gameObject.SetActive(false);
            if (screen != null) screen.SetActive(true);
        }
    }
}
