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
        [SerializeField] Clicker statsClick;
        [SerializeField] Clicker settingsClick;
        [SerializeField] Clicker playClick;
        [SerializeField] Clicker levelsClick;
        [SerializeField] Clicker howClick;
        [SerializeField] TMP_Text starLabel;
        [SerializeField] TMP_Text playSubtitle;
        [SerializeField] RectTransform playButton;
        [SerializeField] VesselWidget[] decorCups;
        [SerializeField] CurrencyBar currencyBar;
        [SerializeField] Clicker endlessClick, shiftClick, guestsClick;
        [SerializeField] TMP_Text endlessBest, shiftBest;
        [SerializeField] EnergyCost endlessCost, shiftCost;
        [SerializeField] RectTransform guestNotice;

        public void Open(Action play, Action levels, Action how, Action stats, Action settings)
        {
            if (statsClick != null) statsClick.Handler = stats;
            if (settingsClick != null) settingsClick.Handler = settings;
            if (playClick != null) playClick.Handler = play;
            if (levelsClick != null) levelsClick.Handler = levels;
            if (howClick != null) howClick.Handler = how;
            if (starLabel != null) starLabel.text = Strings.StarCount(SaveService.TotalStars(App.Save));
            if (playSubtitle != null) playSubtitle.text = Strings.Level(NextLevel());
            if (endlessClick != null) endlessClick.Handler = () => MainController.Instance?.PlayEndless();
            if (shiftClick != null) shiftClick.Handler = () => MainController.Instance?.PlayShift();
            if (guestsClick != null) guestsClick.Handler = () => MainController.Instance?.ShowGuests();
            if (endlessBest != null)
                endlessBest.text = App.Save.endlessBest > 0 ? Strings.BestLabel(MetaService.RunCoins(App.Save.endlessBest)) : "";
            if (shiftBest != null)
                shiftBest.text = App.Save.shiftBest > 0 ? Strings.BestLabel(MetaService.RunCoins(App.Save.shiftBest)) : Strings.ShiftDuration;
            if (currencyBar != null)
            {
                currencyBar.Refreshed -= RefreshCosts;
                currencyBar.Refreshed += RefreshCosts;
                currencyBar.Open(text => MainController.Instance?.Toast(text));
            }
            RefreshGuestNotice();
            StopAllCoroutines();
            if (guestNotice != null && guestNotice.gameObject.activeSelf) StartCoroutine(PulseNotice());
            if (playButton != null) StartCoroutine(Breathe(playButton));
            if (decorCups == null) return;
            for (int i = 0; i < decorCups.Length; i++)
            {
                var cup = decorCups[i];
                if (cup != null && cup.gameObject.activeSelf) StartCoroutine(Idle(cup));
            }
        }

        public void RefreshWallet() { if (currencyBar != null) currencyBar.Refresh(); }

        void RefreshCosts()
        {
            if (endlessCost != null) endlessCost.Refresh(MetaService.Balance.EnergyEndless);
            if (shiftCost != null) shiftCost.Refresh(MetaService.Balance.EnergyShift);
        }

        internal void ShowDenied(ServiceMode mode)
        {
            var badge = mode == ServiceMode.Shift ? shiftCost : endlessCost;
            if (badge != null) badge.Denied();
        }

        public void RefreshGuestNotice()
        {
            if (guestNotice != null) guestNotice.gameObject.SetActive(MetaService.HasUnseenGuest());
        }

        IEnumerator PulseNotice()
        {
            while (guestNotice.gameObject.activeSelf)
            {
                guestNotice.localScale = Vector3.one * (1f + 0.1f * (1f - Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / 1.2f)));
                yield return null;
            }
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var rounds = new List<Clicker>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name.EndsWith("Round")) rounds.Add(child.GetComponent<Clicker>());
            }
            if (rounds.Count > 0) statsClick = rounds[0];
            if (rounds.Count > 1) settingsClick = rounds[1];
            var play = transform.Find("Play Button");
            if (play != null)
            {
                playClick = play.GetComponent<Clicker>();
                playButton = play as RectTransform;
                var texts = play.GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 1) playSubtitle = texts[1];
            }
            var levels = transform.Find("Levels Button");
            if (levels != null) levelsClick = levels.GetComponent<Clicker>();
            var how = transform.Find("How to Play Button");
            if (how != null) howClick = how.GetComponent<Clicker>();
            var star = transform.Find("StarCounter");
            if (star != null) starLabel = star.GetComponentInChildren<TMP_Text>(true);
            decorCups = GetComponentsInChildren<VesselWidget>(true);
        }
#endif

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
            return App.ContinueLevel();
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

}
