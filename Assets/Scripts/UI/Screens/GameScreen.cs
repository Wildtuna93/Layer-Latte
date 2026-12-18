using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class GameScreen : MonoBehaviour
    {
        public Action RequestMenu;
        public Action RequestLevels;
        public Action RequestHow;
        public Action<int> RequestLevel;

        LevelDef level;
        BoardState board;
        readonly List<MoveRecord> history = new List<MoveRecord>();
        int undoCharges = 3;
        int hintCharges = 1;
        int extraCharges = 1;
        int selected = -1;
        bool busy;
        bool active;
        int tutorialStep;
        bool tutorial;
        PourMove? hint;
        float idle;
        int layersThisAttempt;
        GuestSlot[] guests;
        VesselWidget[] jugs;
        VesselWidget[] cups;
        TMP_Text levelLabel;
        TMP_Text movesLabel;
        Image movesPlate;
        Image[] forecast;
        RectTransform guestBand;
        RectTransform cupBand;
        RectTransform jugBand;
        RectTransform boosterBand;
        Image stream;
        RectTransform banner;
        TMP_Text[] boosterCounts;
        Image[] boosterLocks;
        Clicker[] boosterClicks;
        TMP_Text[] boosterLabels;
        Image stepsIcon;
        RectTransform pauseButton;
        int roundId;
        bool resolving;
        int nextPortionVisual;
        readonly HashSet<int> lockedJugs = new HashSet<int>();
        readonly HashSet<int> lockedCups = new HashSet<int>();

        public bool Active { get { return active; } }

        public static GameScreen Create(Transform parent)
        {
            var root = Ui.Rect(parent, "Game");
            var screen = root.gameObject.AddComponent<GameScreen>();
            Sprites.Backdrop(root, true);
            screen.BuildTop(root);
            // Counter top is where the brick ends in bg_game (about 39% up from the bottom).
            screen.guestBand = Line(root, "Guests", 0.394f);
            screen.cupBand = Line(root, "Cups", 0.394f);
            screen.jugBand = Line(root, "Jugs", 0.145f);
            screen.boosterBand = Band(root, "Boosters", 0.01f, 0.13f);
            screen.BuildBoosters();
            screen.stream = Ui.Image(root, "Stream", Art.Rounded(8, 32, 4, Color.white));
            screen.stream.gameObject.SetActive(false);
            var bannerImage = Ui.Image(root, "Banner", Sprites.Panel != null ? Sprites.Panel : Art.Rounded(40, 40, 24, Color.white));
            screen.banner = bannerImage.rectTransform;
            screen.banner.sizeDelta = new Vector2(420f, 110f);
            screen.banner.anchorMin = screen.banner.anchorMax = new Vector2(0.5f, 0.5f);
            Ui.Card(bannerImage);
            Ui.Text(screen.banner, "", 52, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            screen.banner.gameObject.SetActive(false);
            var backdrop = Ui.Image(root, "Backdrop", null);
            backdrop.color = new Color(0f, 0f, 0f, 0f);
            backdrop.rectTransform.SetAsFirstSibling();
            var miss = backdrop.gameObject.AddComponent<Clicker>();
            miss.Handler = screen.ClearSelection;
            if (screen.pauseButton != null) screen.pauseButton.SetAsLastSibling();
            screen.levelLabel.transform.parent.SetAsLastSibling();
            screen.movesPlate.transform.SetAsLastSibling();
            screen.stream.transform.SetAsLastSibling();
            screen.banner.SetAsLastSibling();
#if UNITY_EDITOR
            var demo = Ui.Image(root, "PourDemoButton", Art.Rounded(200, 48, 16, new Color(1f, 0.97f, 0.92f, 0.96f)));
            var demoRt = demo.rectTransform;
            demoRt.anchorMin = demoRt.anchorMax = new Vector2(0.5f, 1f);
            demoRt.pivot = new Vector2(0.5f, 1f);
            demoRt.sizeDelta = new Vector2(210f, 48f);
            demoRt.anchoredPosition = new Vector2(0f, -6f);
            var demoText = Ui.Text(demoRt, "Pour demo", 26, Palette.Text, Fonts.Bold, TextAlignmentOptions.Center);
            Ui.Stretch(demoText.rectTransform);
            var demoClick = demo.gameObject.AddComponent<Clicker>();
            demoClick.Handler = () => PourDemo.Begin(root);
            demoRt.SetAsLastSibling();
#endif
            root.gameObject.SetActive(false);
            return screen;
        }

        static RectTransform Band(Transform parent, string name, float ymin, float ymax)
        {
            var rt = Ui.Rect(parent, name);
            rt.anchorMin = new Vector2(0f, ymin);
            rt.anchorMax = new Vector2(1f, ymax);
            rt.offsetMin = new Vector2(24f, 0f);
            rt.offsetMax = new Vector2(-24f, 0f);
            return rt;
        }

        static RectTransform Line(Transform parent, string name, float y)
        {
            var rt = Ui.Rect(parent, name);
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(-48f, 0f);
            return rt;
        }

        void BuildTop(Transform root)
        {
            const float hud = 0.862f;
            pauseButton = Ui.RoundButton(root, Icons.Pause, 92f, OpenPause);
            var pause = pauseButton;
            pause.anchorMin = pause.anchorMax = new Vector2(0f, hud);
            pause.pivot = new Vector2(0.5f, 0.5f);
            pause.anchoredPosition = new Vector2(70f, 0f);

            var ribbon = Ui.Image(root, "Title", Sprites.Ribbon != null ? Sprites.Ribbon : Art.Rounded(48, 24, 16, Palette.Accent));
            ribbon.preserveAspect = Sprites.Ribbon != null;
            ribbon.color = Color.white;
            var rr = ribbon.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, hud);
            rr.sizeDelta = new Vector2(420f, 100f);
            rr.anchoredPosition = Vector2.zero;
            levelLabel = Ui.Text(rr, "", 46, Color.white, Fonts.Title, TextAlignmentOptions.Center);
            var lr = levelLabel.rectTransform;
            lr.anchorMin = new Vector2(0.18f, 0.2f);
            lr.anchorMax = new Vector2(0.82f, 0.8f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            var plate = Ui.Image(root, "Moves", Art.Rounded(40, 32, 18, Color.white));
            plate.type = Image.Type.Sliced;
            plate.color = new Color(1f, 0.965f, 0.91f, 0.96f);
            movesPlate = plate;
            var pr = plate.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(1f, hud);
            pr.pivot = new Vector2(1f, 0.5f);
            pr.sizeDelta = new Vector2(280f, 108f);
            pr.anchoredPosition = new Vector2(-16f, 0f);

            stepsIcon = Ui.Image(pr, "Steps", LiquidPaint.Steps());
            stepsIcon.preserveAspect = true;
            stepsIcon.raycastTarget = false;
            stepsIcon.color = Palette.Text;
            var sr = stepsIcon.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0f, 1f);
            sr.pivot = new Vector2(0f, 1f);
            sr.sizeDelta = new Vector2(34f, 34f);
            sr.anchoredPosition = new Vector2(14f, -12f);

            movesLabel = Ui.Text(pr, "Moves 0", 34, Palette.Text, Fonts.Title, TextAlignmentOptions.MidlineLeft);
            var ml = movesLabel.rectTransform;
            ml.anchorMin = new Vector2(0f, 0.4f);
            ml.anchorMax = new Vector2(1f, 1f);
            ml.offsetMin = new Vector2(54f, 0f);
            ml.offsetMax = new Vector2(-8f, -6f);
            forecast = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                forecast[i] = Ui.Image(pr, "Star", Sprites.StarEmpty != null ? Sprites.StarEmpty : Art.Circle(32, Palette.Caramel));
                forecast[i].preserveAspect = true;
                var fr = forecast[i].rectTransform;
                fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0f);
                fr.pivot = new Vector2(0.5f, 0f);
                fr.sizeDelta = new Vector2(32f, 32f);
                fr.anchoredPosition = new Vector2((i - 1) * 40f, 10f);
            }
        }

        void BuildBoosters()
        {
            Sprite[] arts = { Sprites.BoosterUndo, Sprites.BoosterHint, Sprites.BoosterJug };
            string[] icons = { Icons.Undo, Icons.Lightbulb, Icons.AddBox };
            string[] names = { Strings.Undo, Strings.Hint, Strings.ExtraJug };
            Action[] actions = { DoUndo, DoHint, DoExtra };
            boosterCounts = new TMP_Text[3];
            boosterLocks = new Image[3];
            boosterClicks = new Clicker[3];
            boosterLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform button;
                if (arts[i] != null)
                {
                    var face = Ui.Image(boosterBand, names[i], arts[i]);
                    face.preserveAspect = true;
                    face.color = Color.white;
                    button = face.rectTransform;
                    button.sizeDelta = new Vector2(140f, 140f);
                    var click = face.gameObject.AddComponent<Clicker>();
                    click.Handler = actions[i];
                }
                else button = Ui.RoundButton(boosterBand, icons[i], 140f, actions[i]);
                button.anchorMin = button.anchorMax = new Vector2(0.5f, 0.55f);
                button.anchoredPosition = new Vector2((i - 1) * 300f, 8f);
                boosterClicks[i] = button.GetComponent<Clicker>();
                var badge = Ui.Image(button, "Badge", Art.Circle(32, Color.white));
                badge.type = Image.Type.Simple;
                badge.color = Palette.Accent;
                var br = badge.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(1f, 1f);
                br.pivot = new Vector2(1f, 1f);
                br.sizeDelta = new Vector2(40f, 40f);
                br.anchoredPosition = new Vector2(4f, 4f);
                var count = Ui.Text(br, "0", 24, Color.white, Fonts.Title, TextAlignmentOptions.Center);
                Ui.Stretch(count.rectTransform);
                boosterCounts[i] = count;
                var caption = Ui.Text(boosterBand, names[i], 28, Palette.Text, Fonts.Bold, TextAlignmentOptions.Center);
                var cap = caption.rectTransform;
                cap.anchorMin = cap.anchorMax = new Vector2(0.5f, 0f);
                cap.sizeDelta = new Vector2(270f, 64f);
                cap.anchoredPosition = new Vector2((i - 1) * 300f, 36f);
                boosterLabels[i] = caption;
                var lockImage = Ui.Image(button, "Lock", Art.Circle(36, Palette.Text));
                lockImage.type = Image.Type.Simple;
                var lr = lockImage.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0f, 1f);
                lr.pivot = new Vector2(0f, 1f);
                lr.sizeDelta = new Vector2(40f, 40f);
                lr.anchoredPosition = new Vector2(-4f, 4f);
                var lockText = Ui.Text(lr, Icons.Lock, 26, Color.white, Fonts.Icon, TextAlignmentOptions.Center);
                Ui.Stretch(lockText.rectTransform);
                boosterLocks[i] = lockImage;
            }
        }

        public void Begin(LevelDef def, Party party)
        {
            level = def;
            history.Clear();
            selected = -1;
            busy = false;
            hint = null;
            idle = 0f;
            layersThisAttempt = 0;
            tutorial = def.Tutorial && !App.Save.tutorialDone && party == null;
            tutorialStep = tutorial ? 0 : -1;
            active = true;
            resolving = false;
            roundId++;
            lockedJugs.Clear();
            lockedCups.Clear();
            PourAnimator.ClearStrays();
            StopAllCoroutines();
            gameObject.SetActive(true);
            if (party == null) Fresh(def);
            else Restore(party);
            BuildPeople();
            RefreshAll();
            levelLabel.text = Strings.Level(def.Id);
            StartCoroutine(Intro());
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Fresh(LevelDef def)
        {
            board = BoardState.FromLevel(def, App.Catalog);
            undoCharges = 3;
            hintCharges = 1;
            extraCharges = 1;
        }

        void Restore(Party party)
        {
            Fresh(level);
            board.Jugs.Clear();
            board.NextId = party.nextId;
            for (int i = 0; i < party.jugs.Length; i++)
            {
                var stack = new List<Portion>();
                var save = party.jugs[i];
                var ids = string.IsNullOrEmpty(save.ids) ? new string[0] : save.ids.Split(',');
                for (int k = 0; k < save.codes.Length; k++)
                {
                    int id = board.NextId++;
                    if (k < ids.Length) int.TryParse(ids[k], out id);
                    bool revealed = k < save.revealed.Length && save.revealed[k] == '1';
                    stack.Add(new Portion { Code = save.codes[k], Id = id, Revealed = revealed || !level.HiddenLayers });
                }
                board.Jugs.Add(stack);
            }
            board.Filled = (int[])party.filled.Clone();
            board.MovesUsed = party.movesUsed;
            board.ExtraMovesTaken = party.extraMoves == 1;
            undoCharges = party.undo;
            hintCharges = party.hint;
            extraCharges = party.extra;
            if (party.history != null)
            {
                for (int i = 0; i < party.history.Length; i++)
                {
                    var m = party.history[i];
                    history.Add(new MoveRecord
                    {
                        Move = new PourMove(m.from, m.kind == 1 ? PourKind.Cup : PourKind.Jug, m.to),
                        Code = string.IsNullOrEmpty(m.code) ? 'E' : m.code[0],
                        PortionId = m.portionId,
                        MovesBefore = m.movesBefore,
                        Revealed = true
                    });
                }
            }
        }

        void BuildPeople()
        {
            Clear(guestBand);
            Clear(cupBand);
            Clear(jugBand);
            int count = board.DrinkIds.Length;
            guests = new GuestSlot[count];
            cups = new VesselWidget[count];
            for (int i = 0; i < count; i++)
            {
                int guestIndex = (level.Id - 1 + i) % 6;
                bool xl = board.Recipe[i].Length >= 5;
                float cupW = Mathf.Min(230f, 1032f / count - 20f);
                float cupH = xl ? 320f : 240f;
                guests[i] = GuestSlot.Build(guestBand, i, count, guestIndex, board.DrinkIds[i], board.Recipe[i], cupH + 16f);
                int captured = i;
                guests[i].Tap = () => OnCup(captured);
                var cup = VesselWidget.Create(cupBand, true, new Vector2(cupW, cupH));
                cup.Index = i;
                var rt = cup.Root;
                rt.anchorMin = rt.anchorMax = new Vector2((i + 0.5f) / count, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(cupW, cupH);
                cup.Home = Vector2.zero;
                cup.OnTap = widget => OnCup(widget.Index);
                cups[i] = cup;
            }
            LayoutJugs();
        }

        void LayoutJugs()
        {
            Clear(jugBand);
            int n = board.Jugs.Count;
            jugs = new VesselWidget[n];
            int rows = n <= 5 ? 1 : 2;
            int cols = rows == 1 ? n : 3;
            float jugW = Mathf.Min(230f, 1032f / cols - 18f);
            float jugH = rows == 1 ? 260f : 160f;
            for (int i = 0; i < n; i++)
            {
                var jug = VesselWidget.Create(jugBand, false, new Vector2(jugW, jugH));
                jug.Index = i;
                int row = rows == 1 ? 0 : i / 3;
                int col = rows == 1 ? i : i % 3;
                int inRow = rows == 1 ? n : (row == 0 ? Mathf.Min(3, n) : n - 3);
                var rt = jug.Root;
                rt.anchorMin = rt.anchorMax = new Vector2((col + 0.5f) / Mathf.Max(1, inRow), 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(jugW, jugH);
                rt.anchoredPosition = new Vector2(0f, rows == 1 ? 0f : (row == 0 ? jugH + 16f : 0f));
                jug.Home = rt.anchoredPosition;
                jug.OnTap = OnJug;
                jugs[i] = jug;
            }
        }

        static void Clear(Transform band)
        {
            for (int i = band.childCount - 1; i >= 0; i--) Destroy(band.GetChild(i).gameObject);
        }

        void RefreshAll()
        {
            for (int i = 0; i < jugs.Length; i++)
            {
                if (jugs[i] == null || lockedJugs.Contains(i)) continue;
                jugs[i].ShowJug(board.Jugs[i], board.Capacity);
                jugs[i].SetSelected(i == selected);
                bool dot = selected >= 0 && ShowDots() && board.CanPourJug(selected, i);
                jugs[i].SetDot(dot);
            }
            for (int i = 0; i < cups.Length; i++)
            {
                if (lockedCups.Contains(i)) continue;
                cups[i].ShowCup(board.Recipe[i], board.Filled[i], board.Recipe[i].Length >= 5);
                bool dot = selected >= 0 && ShowDots() && board.CanPourCup(selected, i);
                cups[i].SetDot(dot);
                guests[i].Refresh(board.Filled[i], board.Filled[i] >= board.Recipe[i].Length);
            }
            movesLabel.text = "Moves " + Mathf.Max(0, board.MovesLeft);
            bool low = board.MovesLeft <= 3;
            movesPlate.color = low ? Palette.Danger : new Color(1f, 0.965f, 0.91f, 0.96f);
            movesLabel.color = low ? Color.white : Palette.Text;
            if (stepsIcon != null) stepsIcon.color = low ? Color.white : Palette.Text;
            int stars = board.ForecastStars();
            for (int i = 0; i < forecast.Length; i++)
            {
                bool on = i < stars;
                if (Sprites.StarFull != null && Sprites.StarEmpty != null)
                {
                    forecast[i].sprite = on ? Sprites.StarFull : Sprites.StarEmpty;
                    forecast[i].color = Color.white;
                }
                else forecast[i].color = on ? Palette.Caramel : new Color(0.48f, 0.35f, 0.27f, 0.35f);
            }
            RefreshBoosters();
        }

        bool ShowDots()
        {
            return level.Id <= 10 || App.Save.showMoves;
        }

        void RefreshBoosters()
        {
            int[] unlock = { 2, 8, 11 };
            int[] charges = { undoCharges, hintCharges, extraCharges };
            for (int i = 0; i < 3; i++)
            {
                bool open = level.Id >= unlock[i];
                boosterLocks[i].gameObject.SetActive(!open);
                boosterCounts[i].text = charges[i].ToString();
                boosterCounts[i].transform.parent.gameObject.SetActive(open && charges[i] > 0);
                string[] names = { Strings.Undo, Strings.Hint, Strings.ExtraJug };
                boosterLabels[i].text = open ? names[i] : "Unlocks at Level " + unlock[i];
                boosterLabels[i].fontSize = open ? 28f : 24f;
                var image = boosterClicks[i].GetComponent<Image>();
                if (!open) image.color = new Color(0.38f, 0.30f, 0.24f, 1f);
                else image.color = charges[i] > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        IEnumerator Intro()
        {
            busy = true;
            var text = banner.GetComponentInChildren<TMP_Text>();
            text.text = Strings.Level(level.Id);
            banner.gameObject.SetActive(true);
            banner.localScale = Vector3.one * 0.8f;
            yield return Tweens.Scale(banner, 1f, 0.3f, true, Tweens.OutBack);
            yield return new WaitForSecondsRealtime(0.7f);
            banner.gameObject.SetActive(false);
            AudioManager.I.Play(Synth.Whoosh);
            busy = false;
            if (tutorial) ShowTutorial();
            else ShowCoach();
            Remember();
        }

        void ShowTutorial()
        {
            if (board.IsWin)
            {
                ShellToast(Strings.TutorDone);
                tutorial = false;
                return;
            }
            char need = NextNeed();
            if (tutorialStep == 0)
            {
                ShellCoach(Strings.TutorRecipe, guests[0].Root, true, () => { tutorialStep = 1; ShowTutorial(); });
                return;
            }
            if (selected < 0)
            {
                int jug = JugWith(need);
                string text = need == 'M' ? Strings.TutorMilk : need == 'F' ? Strings.TutorFoam : Strings.TutorPick;
                if (jug >= 0) ShellCoach(text, jugs[jug].Root, false, null);
                return;
            }
            ShellCoach(Strings.TutorPour, cups[0].Root, false, null);
        }

        char NextNeed()
        {
            for (int i = 0; i < board.Recipe.Length; i++)
                if (board.Filled[i] < board.Recipe[i].Length) return board.Recipe[i][board.Filled[i]];
            return 'E';
        }

        int JugWith(char code)
        {
            for (int i = 0; i < board.Jugs.Count; i++)
            {
                var stack = board.Jugs[i];
                if (stack.Count > 0 && stack[stack.Count - 1].Code == code) return i;
            }
            return -1;
        }

        void ShowCoach()
        {
            if (tutorial) return;
            string key = null;
            string text = null;
            RectTransform target = null;
            if (level.Id == 2 && !Seen("pour")) { key = "pour"; text = Strings.CoachPour; target = jugBand; }
            else if (level.Id == 2 && !Seen("undo")) { key = "undo"; text = Strings.CoachUndo; target = boosterClicks[0].GetComponent<RectTransform>(); }
            else if (level.Id == 8 && !Seen("hint")) { key = "hint"; text = Strings.CoachHint; target = boosterClicks[1].GetComponent<RectTransform>(); }
            else if (level.Id == 11 && !Seen("jug")) { key = "jug"; text = Strings.CoachJug; target = boosterClicks[2].GetComponent<RectTransform>(); }
            else if (level.Id == 21 && !Seen("hidden")) { key = "hidden"; text = Strings.CoachHidden; target = jugs.Length > 0 ? jugs[0].Root : jugBand; }
            else if (level.Id == 26 && !Seen("xl")) { key = "xl"; text = Strings.CoachXl; target = cups.Length > 0 ? cups[0].Root : cupBand; }
            if (key == null) return;
            string mark = key;
            ShellCoach(text, target, true, () =>
            {
                App.Save.coachMarksShown.Add(mark);
                App.Persist();
                ShowCoach();
            });
        }

        bool Seen(string key)
        {
            return App.Save.coachMarksShown.Contains(key);
        }

        void OnJug(VesselWidget widget)
        {
            if (!active || busy || widget == null) return;
            if (board != null && board.IsWin) return;
            int index = widget.Index;
            if (lockedJugs.Contains(index)) return;
            if (selected >= 0 && lockedJugs.Contains(selected)) return;
            if (tutorial && !TutorialAllowsJug(index)) return;
            if (selected < 0)
            {
                if (board.Jugs[index].Count == 0)
                {
                    ShellToast(Strings.JugEmpty);
                    StartCoroutine(Shake(widget));
                    return;
                }
                Select(index);
                return;
            }
            if (selected == index)
            {
                ClearSelection();
                return;
            }
            if (board.CanPourJug(selected, index)) StartCoroutine(Pour(new PourMove(selected, PourKind.Jug, index)));
            else
            {
                ShellToast(board.JugRefusal(selected, index));
                AudioManager.I.Play(Synth.Nope, 0.7f);
                Haptics.Pulse(30);
                StartCoroutine(RefuseThen(jugs[selected], index, true));
            }
        }

        void OnCup(int index)
        {
            if (!active || busy) return;
            if (board != null && board.IsWin) return;
            if (lockedCups.Contains(index)) return;
            if (selected >= 0 && lockedJugs.Contains(selected)) return;
            if (tutorial && selected < 0) return;
            if (tutorial && (tutorialStep < 2 || index != 0)) return;
            if (selected < 0)
            {
                ShellToast(Strings.PickJug);
                return;
            }
            if (board.CanPourCup(selected, index)) StartCoroutine(Pour(new PourMove(selected, PourKind.Cup, index)));
            else
            {
                string name = Strings.GuestNames[(level.Id - 1 + index) % 6];
                ShellToast(board.CupRefusal(selected, index, name));
                AudioManager.I.Play(Synth.Nope, 0.7f);
                Haptics.Pulse(30);
                StartCoroutine(RefuseThen(jugs[selected], -1, false));
            }
        }

        bool TutorialAllowsJug(int index)
        {
            if (!tutorial || tutorialStep == 0) return false;
            if (selected >= 0) return false;
            return index == JugWith(NextNeed());
        }

        void Select(int index)
        {
            selected = index;
            hint = null;
            AudioManager.I.Play(Synth.Pick);
            Haptics.Pulse(10);
            jugs[index].Kick(10f);
            StartCoroutine(Lift(jugs[index], jugs[index].Home + new Vector2(0f, 40f)));
            RefreshAll();
            if (tutorial) ShowTutorial();
        }

        void ClearSelection()
        {
            if (selected >= 0 && selected < jugs.Length && jugs[selected] != null)
            {
                AudioManager.I.Play(Synth.Put, 0.6f);
                StartCoroutine(Lift(jugs[selected], jugs[selected].Home));
            }
            selected = -1;
            RefreshAll();
        }

        IEnumerator Lift(VesselWidget widget, Vector2 to)
        {
            if (widget == null || widget.Root == null) yield break;
            int token = widget.Motion;
            var rt = widget.Root;
            Vector2 from = rt.anchoredPosition;
            bool up = to.y > from.y + 1f;
            float time = 0f;
            while (time < Tweens.Select)
            {
                if (widget == null || token != widget.Motion) yield break;
                float delta = Time.unscaledDeltaTime;
                if (delta < 0.0001f) delta = 0.016f;
                time += delta;
                float u = Mathf.Clamp01(time / Tweens.Select);
                float e = up ? Tweens.OutQuad(u) : Tweens.OutBack(u);
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, e);
                yield return null;
            }
            if (widget != null && token == widget.Motion) rt.anchoredPosition = to;
        }

        IEnumerator RefuseThen(VesselWidget source, int dest, bool selectDest)
        {
            if (source == null) yield break;
            int round = roundId;
            int id = source.Index;
            lockedJugs.Add(id);
            yield return PourAnimator.Refuse(source);
            if (round == roundId) lockedJugs.Remove(id);
            if (round != roundId || !active) yield break;
            if (selectDest && dest >= 0 && dest < board.Jugs.Count && board.Jugs[dest].Count > 0 && !lockedJugs.Contains(dest))
                Select(dest);
            else
            {
                selected = -1;
                RefreshAll();
            }
        }

        IEnumerator Pour(PourMove move)
        {
            int round = roundId;
            if (move.From < 0 || move.From >= board.Jugs.Count || jugs[move.From] == null) yield break;
            if (board.Jugs[move.From].Count == 0) yield break;
            if (lockedJugs.Contains(move.From)) yield break;
            bool cup = move.Kind == PourKind.Cup;
            if (cup)
            {
                if (move.To < 0 || move.To >= cups.Length || cups[move.To] == null) yield break;
                if (lockedCups.Contains(move.To)) yield break;
            }
            else
            {
                if (move.To < 0 || move.To >= jugs.Length || jugs[move.To] == null) yield break;
                if (lockedJugs.Contains(move.To)) yield break;
            }

            var from = jugs[move.From];
            var to = cup ? cups[move.To] : jugs[move.To];
            lockedJugs.Add(move.From);
            if (cup) lockedCups.Add(move.To);
            else lockedJugs.Add(move.To);
            var srcBefore = from.CopyBands();
            var dstBefore = to.CopyBands();
            char code = board.Jugs[move.From][board.Jugs[move.From].Count - 1].Code;
            var record = board.Commit(move);
            history.Add(record);
            if (cup) layersThisAttempt++;
            var srcAfter = VesselWidget.JugBands(board.Jugs[move.From], board.Capacity);
            var dstAfter = cup
                ? VesselWidget.CupBands(board.Recipe[move.To], board.Filled[move.To])
                : VesselWidget.JugBands(board.Jugs[move.To], board.Capacity);
            bool served = cup && board.Filled[move.To] >= board.Recipe[move.To].Length;
            selected = -1;
            from.SetSelected(false);
            try
            {
                yield return PourAnimator.Play(from, to, srcBefore, srcAfter, dstBefore, dstAfter, code, false, (RectTransform)transform);
                if (round == roundId && cup)
                {
                    if (served)
                    {
                        AudioManager.I.Play(Synth.Serve);
                        Haptics.Pulse(40);
                        guests[move.To].Celebrate();
                        yield return PourAnimator.Celebrate(to, (RectTransform)transform);
                    }
                    else AudioManager.I.Play(Synth.Ticks[Mathf.Clamp(board.Filled[move.To] - 1, 0, Synth.Ticks.Length - 1)]);
                }
            }
            finally
            {
                if (round == roundId)
                {
                    lockedJugs.Remove(move.From);
                    if (cup) lockedCups.Remove(move.To);
                    else lockedJugs.Remove(move.To);
                }
            }
            if (round != roundId) yield break;
            idle = 0f;
            RefreshAll();
            Remember();
            if (lockedJugs.Count == 0 && lockedCups.Count == 0) FinishTurn();
        }

        void FinishTurn()
        {
            if (board.IsWin) StartCoroutine(Win());
            else if (board.OutOfMoves) OfferMoves();
            else if (!board.HasAnyMove()) Deadlock();
            else if (tutorial) { tutorialStep = 2; ShowTutorial(); }
        }

        void ShowStream(VesselWidget from, RectTransform target, char code)
        {
            ClearStream();
            var look = Palette.Look(code);
            stream.color = Color.clear;
            stream.gameObject.SetActive(true);
            stream.rectTransform.localEulerAngles = Vector3.zero;
            Vector3 a = from.SpoutWorld();
            Vector3 b = target.TransformPoint(new Vector3(0f, target.rect.height * 0.35f, 0f));
            var parent = stream.rectTransform;
            Vector2 la = parent.InverseTransformPoint(a);
            Vector2 lb = parent.InverseTransformPoint(b);
            int count = code == 'F' ? 11 : 8;
            for (int i = 0; i < count; i++)
            {
                float u = count == 1 ? 1f : i / (float)(count - 1);
                float belly = Mathf.Sin(u * Mathf.PI);
                float size = code == 'F' ? 16f + belly * 18f : 7f + belly * 12f;
                var drop = Ui.Image(parent, "Drop", Art.Circle(16, Color.white));
                drop.type = Image.Type.Simple;
                drop.raycastTarget = false;
                Color tint = code == 'F' && i % 2 == 0 ? look.Edge : look.Base;
                drop.color = tint;
                var rt = drop.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float side = code == 'F' ? Mathf.Sin(i * 1.7f) * 10f : 0f;
                Vector2 along = lb - la;
                Vector2 perp = along.sqrMagnitude > 1f ? new Vector2(-along.y, along.x).normalized : Vector2.right;
                rt.anchoredPosition = Vector2.Lerp(la, lb, u) + perp * side;
                rt.sizeDelta = new Vector2(size, i == count - 1 ? size * 1.35f : size);
            }
            StartCoroutine(Splash(stream.transform.parent, lb, look.Base));
        }

        void ClearStream()
        {
            for (int i = stream.transform.childCount - 1; i >= 0; i--)
                Destroy(stream.transform.GetChild(i).gameObject);
            stream.gameObject.SetActive(false);
        }

        IEnumerator Splash(Transform parent, Vector2 at, Color color)
        {
            var bits = new RectTransform[5];
            var images = new Image[5];
            var vel = new Vector2[5];
            for (int i = 0; i < bits.Length; i++)
            {
                images[i] = Ui.Image(parent, "Splash", Art.Circle(12, Color.white));
                images[i].type = Image.Type.Simple;
                images[i].raycastTarget = false;
                images[i].color = color;
                bits[i] = images[i].rectTransform;
                bits[i].anchorMin = bits[i].anchorMax = new Vector2(0.5f, 0.5f);
                bits[i].anchoredPosition = at;
                bits[i].sizeDelta = new Vector2(10f, 10f);
                float ang = (-40f + i * 22f) * Mathf.Deg2Rad;
                vel[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * UnityEngine.Random.Range(80f, 150f);
            }
            float t = 0f;
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                for (int i = 0; i < bits.Length; i++)
                {
                    if (bits[i] == null) continue;
                    vel[i] += new Vector2(0f, -700f) * Time.deltaTime;
                    bits[i].anchoredPosition += vel[i] * Time.deltaTime;
                    var c = images[i].color;
                    c.a = 1f - t / 0.28f;
                    images[i].color = c;
                }
                yield return null;
            }
            for (int i = 0; i < bits.Length; i++)
                if (bits[i] != null) Destroy(bits[i].gameObject);
        }

        IEnumerator Win()
        {
            if (resolving) yield break;
            resolving = true;
            busy = true;
            tutorial = false;
            if (level.Id == 1) App.Save.tutorialDone = true;
            yield return new WaitForSecondsRealtime(Tweens.WinDelay);
            int stars = board.Stars();
            int idx = level.Id - 1;
            int previous = App.Save.bestMoves[idx];
            bool newBest = previous == 0 || board.MovesUsed < previous;
            if (App.Save.stars[idx] < stars) App.Save.stars[idx] = stars;
            if (newBest) App.Save.bestMoves[idx] = board.MovesUsed;
            for (int i = 0; i < board.DrinkIds.Length; i++)
            {
                App.Save.drinksServed++;
                SaveService.AddDrink(App.Save, board.DrinkIds[i]);
            }
            App.Save.layersPoured += layersThisAttempt;
            bool unlocked = false;
            if (level.Id >= App.Save.maxUnlockedLevel && level.Id < 30)
            {
                App.Save.maxUnlockedLevel = level.Id + 1;
                unlocked = true;
                App.CelebrateLevel = level.Id + 1;
            }
            App.Save.current = null;
            App.Persist();
            AudioManager.I.Play(Synth.Win);
            active = false;
            ShellWin(stars, previous, newBest, unlocked);
        }

        void OfferMoves()
        {
            if (!board.ExtraMovesTaken)
            {
                ShellPopup(Strings.OutOfMoves, Strings.TakeFive, () => Lose(),
                    new PopupButton { Label = Strings.PlusFive, Primary = true, Handler = GrantMoves },
                    new PopupButton { Label = Strings.GiveUp, Primary = false, Handler = Lose });
            }
            else Lose();
        }

        void GrantMoves()
        {
            board.ExtraMovesTaken = true;
            ShellHide();
            RefreshAll();
            Remember();
            if (!board.HasAnyMove()) Deadlock();
        }

        void Deadlock()
        {
            var buttons = new List<PopupButton>();
            if (level.Id >= 2 && undoCharges > 0)
                buttons.Add(new PopupButton { Label = Strings.Undo, Primary = false, Handler = () => { ShellHide(); DoUndo(); } });
            if (level.Id >= 11 && extraCharges > 0)
                buttons.Add(new PopupButton { Label = Strings.ExtraJug, Primary = false, Handler = () => { ShellHide(); DoExtra(); } });
            buttons.Add(new PopupButton { Label = Strings.Restart, Primary = true, Handler = () => { ShellHide(); RestartNow(); } });
            ShellPopup(Strings.NoMoves, Strings.Blocked, RestartNow, buttons.ToArray());
        }

        void Lose()
        {
            ShellHide();
            App.Save.current = null;
            App.Persist();
            active = false;
            AudioManager.I.Play(Synth.Lose);
            string tip = Strings.Tips[UnityEngine.Random.Range(0, Strings.Tips.Length)];
            Popup.PendingArt = Sprites.LoseSpill;
            ShellPopup(Strings.Oops, Strings.SoClose + "\n" + tip, () => { if (RequestLevels != null) RequestLevels(); },
                new PopupButton { Label = Strings.TryAgain, Primary = true, Handler = () => { ShellHide(); RestartNow(); } },
                new PopupButton { Label = Strings.Levels, Primary = false, Handler = () => { ShellHide(); if (RequestLevels != null) RequestLevels(); } });
        }

        void DoUndo()
        {
            if (busy || lockedJugs.Count > 0 || lockedCups.Count > 0) return;
            if (board != null && board.IsWin) return;
            if (level.Id < 2)
            {
                ShellToast(Strings.UnlocksAt(2));
                return;
            }
            if (undoCharges <= 0 || history.Count == 0)
            {
                ShellToast(Strings.NoMore);
                return;
            }
            var record = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            if (record.Move.Kind == PourKind.Cup && layersThisAttempt > 0) layersThisAttempt--;
            undoCharges--;
            selected = -1;
            hint = null;
            AudioManager.I.Play(Synth.Rewind);
            StartCoroutine(PlayUndo(record));
        }

        IEnumerator PlayUndo(MoveRecord record)
        {
            int round = roundId;
            var move = record.Move;
            if (move.From < 0 || move.From >= jugs.Length || jugs[move.From] == null) yield break;
            var from = jugs[move.From];
            bool cup = move.Kind == PourKind.Cup;
            VesselWidget to = cup
                ? (move.To >= 0 && move.To < cups.Length ? cups[move.To] : null)
                : (move.To >= 0 && move.To < jugs.Length ? jugs[move.To] : null);
            if (to == null) yield break;
            lockedJugs.Add(move.From);
            if (cup) lockedCups.Add(move.To);
            else lockedJugs.Add(move.To);
            var srcBefore = from.CopyBands();
            var dstBefore = to.CopyBands();
            board.Revert(record);
            var srcAfter = VesselWidget.JugBands(board.Jugs[move.From], board.Capacity);
            var dstAfter = cup
                ? VesselWidget.CupBands(board.Recipe[move.To], board.Filled[move.To])
                : VesselWidget.JugBands(board.Jugs[move.To], board.Capacity);
            from.SetSelected(false);
            try
            {
                yield return PourAnimator.Play(from, to, srcBefore, srcAfter, dstBefore, dstAfter, record.Code, true, (RectTransform)transform);
            }
            finally
            {
                if (round == roundId)
                {
                    lockedJugs.Remove(move.From);
                    if (cup) lockedCups.Remove(move.To);
                    else lockedJugs.Remove(move.To);
                }
            }
            if (round != roundId) yield break;
            RefreshAll();
            Remember();
        }

        void DoHint()
        {
            if (busy || lockedJugs.Count > 0 || lockedCups.Count > 0) return;
            if (level.Id < 8)
            {
                ShellToast(Strings.UnlocksAt(8));
                return;
            }
            if (hintCharges <= 0)
            {
                ShellToast(Strings.NoMore);
                return;
            }
            StartCoroutine(SolveHint());
        }

        IEnumerator SolveHint()
        {
            busy = true;
            var snapshot = board.Clone();
            PourMove move = default;
            bool found = false;
            var task = System.Threading.Tasks.Task.Run(() =>
            {
                PourMove best;
                found = Solver.TryBestMove(snapshot, out best);
                move = best;
            });
            while (!task.IsCompleted) yield return null;
            busy = false;
            if (task.IsFaulted || !found)
            {
                ShellToast(Strings.TryUndo);
                yield break;
            }
            hintCharges--;
            hint = move;
            AudioManager.I.Play(Synth.Hint);
            RefreshAll();
            Remember();
            if (move.Kind == PourKind.Cup) cups[move.To].SetDot(true);
            else if (move.To < jugs.Length) jugs[move.To].SetDot(true);
            jugs[move.From].SetSelected(true);
        }

        void DoExtra()
        {
            if (busy || lockedJugs.Count > 0 || lockedCups.Count > 0) return;
            if (level.Id < 11)
            {
                ShellToast(Strings.UnlocksAt(11));
                return;
            }
            if (extraCharges <= 0)
            {
                ShellToast(Strings.NoMore);
                return;
            }
            extraCharges--;
            board.AddEmptyJug();
            AudioManager.I.Play(Synth.Pop);
            LayoutJugs();
            RefreshAll();
            Remember();
        }

        void OpenPause()
        {
            if (!active || busy) return;
            Clock.Frozen = true;
            Remember();
            ShellPopup(Strings.Paused, "", ResumeGame,
                new PopupButton { Label = Strings.Resume, Primary = true, Handler = ResumeGame },
                new PopupButton { Label = Strings.Restart, Primary = false, Handler = ConfirmRestart },
                new PopupButton { Label = Strings.HowToPlay, Primary = false, Handler = () => { ShellHide(); if (RequestHow != null) RequestHow(); } },
                new PopupButton { Label = Strings.Levels, Primary = false, Handler = () => { ShellHide(); Clock.Frozen = false; if (RequestLevels != null) RequestLevels(); } },
                new PopupButton { Label = Strings.MainMenu, Primary = false, Handler = () => { ShellHide(); Clock.Frozen = false; if (RequestMenu != null) RequestMenu(); } });
        }

        void ResumeGame()
        {
            Clock.Frozen = false;
            ShellHide();
        }

        void ConfirmRestart()
        {
            ShellPopup(Strings.RestartAsk, "", ResumeGame,
                new PopupButton { Label = Strings.Restart, Primary = true, Handler = () => { ShellHide(); Clock.Frozen = false; RestartNow(); } },
                new PopupButton { Label = Strings.Cancel, Primary = false, Handler = OpenPause });
        }

        void RestartNow()
        {
            Clock.Frozen = false;
            App.Save.current = null;
            App.Persist();
            Begin(level, null);
        }

        public void SaveParty()
        {
            if (!active || board == null) return;
            Remember();
        }

        void Remember()
        {
            var party = new Party();
            party.levelId = level.Id;
            party.movesUsed = board.MovesUsed;
            party.filled = (int[])board.Filled.Clone();
            party.undo = undoCharges;
            party.hint = hintCharges;
            party.extra = extraCharges;
            party.extraMoves = board.ExtraMovesTaken ? 1 : 0;
            party.nextId = board.NextId;
            party.jugs = new JugSave[board.Jugs.Count];
            for (int i = 0; i < board.Jugs.Count; i++)
            {
                var codes = new char[board.Jugs[i].Count];
                var ids = new string[board.Jugs[i].Count];
                var rev = new char[board.Jugs[i].Count];
                for (int k = 0; k < board.Jugs[i].Count; k++)
                {
                    codes[k] = board.Jugs[i][k].Code;
                    ids[k] = board.Jugs[i][k].Id.ToString();
                    rev[k] = board.Jugs[i][k].Revealed ? '1' : '0';
                }
                party.jugs[i] = new JugSave { codes = new string(codes), ids = string.Join(",", ids), revealed = new string(rev) };
            }
            party.history = new MoveSave[history.Count];
            for (int i = 0; i < history.Count; i++)
            {
                var rec = history[i];
                party.history[i] = new MoveSave
                {
                    from = rec.Move.From,
                    kind = rec.Move.Kind == PourKind.Cup ? 1 : 0,
                    to = rec.Move.To,
                    code = rec.Code.ToString(),
                    portionId = rec.PortionId,
                    movesBefore = rec.MovesBefore
                };
            }
            App.Save.current = party;
            App.Persist();
        }

        void Update()
        {
            if (!active || board == null) return;
            float dt = Clock.Frozen ? 0f : Time.deltaTime;
            if (jugs != null)
                for (int i = 0; i < jugs.Length; i++) if (jugs[i] != null) jugs[i].Tick(dt);
            if (cups != null)
                for (int i = 0; i < cups.Length; i++) if (cups[i] != null) cups[i].Tick(dt);
            if (guests != null)
                for (int i = 0; i < guests.Length; i++) guests[i].Sway(Time.unscaledTime);
            if (board.MovesLeft <= 3 && movesPlate != null)
                movesPlate.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.05f);
            if (!busy && !Clock.Frozen && level.Id <= 10)
            {
                idle += dt;
                if (idle > 10f)
                {
                    idle = 0f;
                    Nudge();
                }
            }
            if (BackPressed()) HandleBack();
        }

        void Nudge()
        {
            for (int a = 0; a < board.Jugs.Count; a++)
            {
                for (int c = 0; c < board.Recipe.Length; c++)
                {
                    if (board.CanPourCup(a, c))
                    {
                        StartCoroutine(Lift(jugs[a], jugs[a].Home + new Vector2(0f, 24f)));
                        StartCoroutine(DropSoon(jugs[a]));
                        return;
                    }
                }
            }
        }

        IEnumerator DropSoon(VesselWidget widget)
        {
            if (widget == null) yield break;
            int token = widget.Motion;
            yield return new WaitForSecondsRealtime(0.35f);
            if (widget != null && token == widget.Motion && selected < 0)
                yield return Lift(widget, widget.Home);
        }

        IEnumerator Shake(VesselWidget widget)
        {
            if (widget == null || widget.Root == null) yield break;
            int token = widget.Motion;
            var rt = widget.Root;
            Vector2 origin = rt.anchoredPosition;
            for (int i = 0; i < 3; i++)
            {
                if (token != widget.Motion) yield break;
                rt.anchoredPosition = origin + new Vector2(12f, 0f);
                yield return new WaitForSecondsRealtime(0.05f);
                if (token != widget.Motion) yield break;
                rt.anchoredPosition = origin + new Vector2(-12f, 0f);
                yield return new WaitForSecondsRealtime(0.05f);
            }
            if (widget != null && token == widget.Motion) rt.anchoredPosition = origin;
        }

        void HandleBack()
        {
            if (ShellPopupOpen()) return;
            if (selected >= 0) ClearSelection();
            else OpenPause();
        }

        static bool BackPressed()
        {
            return Input.GetKeyDown(KeyCode.Escape);
        }

        void OnDisable()
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        public static Action<string> ToastHook;
        public static Action<string, string, Action, PopupButton[]> PopupHook;
        public static Action HideHook;
        public static Func<bool> PopupOpenHook;
        public static Action<string, RectTransform, bool, Action> CoachHook;

        void ShellToast(string message) { if (ToastHook != null) ToastHook(message); }
        void ShellHide() { if (HideHook != null) HideHook(); }
        bool ShellPopupOpen() { return PopupOpenHook != null && PopupOpenHook(); }
        void ShellPopup(string title, string body, Action back, params PopupButton[] buttons)
        {
            if (PopupHook != null) PopupHook(title, body, back, buttons);
        }
        void ShellCoach(string text, RectTransform hole, bool anywhere, Action closed)
        {
            if (CoachHook != null) CoachHook(text, hole, anywhere, closed);
        }
        void ShellWin(int stars, int previous, bool newBest, bool unlocked)
        {
            string body = Strings.Moves(board.MovesUsed);
            if (previous > 0) body += "\n" + Strings.Best(previous);
            if (newBest) body += "\n" + Strings.NewBest;
            var buttons = new List<PopupButton>();
            if (level.Id < 30)
                buttons.Add(new PopupButton { Label = Strings.Next, Primary = true, Handler = () => { ShellHide(); if (RequestLevel != null) RequestLevel(level.Id + 1); } });
            else
            {
                body += "\n" + Strings.MoreSoon;
                buttons.Add(new PopupButton { Label = Strings.MainMenu, Primary = true, Handler = () => { ShellHide(); if (RequestMenu != null) RequestMenu(); } });
            }
            buttons.Add(new PopupButton { Label = Icons.Replay, Primary = false, Handler = () => { ShellHide(); RestartNow(); } });
            buttons.Add(new PopupButton { Label = Icons.Grid, Primary = false, Handler = () => { ShellHide(); if (RequestLevels != null) RequestLevels(); } });
            Popup.PendingArt = Sprites.WinCups;
            Popup.PendingStars = stars;
            ShellPopup(Strings.OrderComplete, body, () => { if (RequestLevels != null) RequestLevels(); }, buttons.ToArray());
            for (int i = 0; i < stars; i++)
            {
                int star = i;
                StartCoroutine(StarPing(star));
            }
        }

        IEnumerator StarPing(int index)
        {
            yield return new WaitForSecondsRealtime(0.35f * index);
            AudioManager.I.Play(Synth.Stars[Mathf.Clamp(index, 0, Synth.Stars.Length - 1)]);
        }
    }

    public class GuestSlot
    {
        public RectTransform Root;
        public Action Tap;
        Image face;
        int guest;
        TMP_Text[] rows;
        TMP_Text[] checks;
        Image[] rowPlates;
        char[] recipe;
        TMP_Text name;
        float phase;

        public static GuestSlot Build(Transform parent, int index, int count, int guest, string drink, char[] layers, float rise)
        {
            var slot = new GuestSlot();
            slot.recipe = layers;
            slot.phase = index * 0.7f;
            int n = layers.Length;
            const float rowH = 36f;
            const float rowGap = 6f;
            float slotW = 1032f / Mathf.Max(1, count);
            float cardW = Mathf.Min(360f, slotW - 18f);
            float cardH = 86f + n * rowH + Mathf.Max(0, n - 1) * rowGap + 14f;
            var card = Ui.Image(parent, "Guest", Art.Rounded(48, 48, 22, Color.white));
            card.type = Image.Type.Sliced;
            card.color = new Color(1f, 0.965f, 0.91f, 0.96f);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2((index + 0.5f) / count, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(cardW, cardH);
            rt.anchoredPosition = new Vector2(0f, rise);
            slot.Root = rt;
            slot.guest = guest;
            float faceW = Mathf.Min(156f, cardW - 12f);
            float faceH = faceW * 1.22f;
            var portrait = Ui.Image(rt, "Face", Sprites.Wait[guest] != null ? Sprites.Wait[guest] : Art.Circle(96, Palette.GuestColors[guest]));
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            var pr = portrait.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f);
            pr.pivot = new Vector2(0.5f, 0f);
            pr.sizeDelta = new Vector2(faceW, faceH);
            pr.anchoredPosition = new Vector2(0f, -16f);
            slot.face = portrait;
            if (Sprites.Wait[guest] == null)
            {
                var letter = Ui.Text(pr, Strings.GuestNames[guest].Substring(0, 1), 64, Color.white, Fonts.Title, TextAlignmentOptions.Center);
                Ui.Stretch(letter.rectTransform);
            }
            slot.name = Ui.Text(rt, Strings.GuestNames[guest], 34, Palette.Text, Fonts.Bold, TextAlignmentOptions.Center);
            var nr = slot.name.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 1f);
            nr.pivot = new Vector2(0.5f, 1f);
            nr.sizeDelta = new Vector2(cardW - 20f, 36f);
            nr.anchoredPosition = new Vector2(0f, -12f);
            var drinkLabel = Ui.Text(rt, Strings.Drink(drink), 26, Palette.TextSoft, Fonts.Body, TextAlignmentOptions.Center);
            var dr = drinkLabel.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 1f);
            dr.pivot = new Vector2(0.5f, 1f);
            dr.sizeDelta = new Vector2(cardW - 20f, 30f);
            dr.anchoredPosition = new Vector2(0f, -48f);
            slot.rows = new TMP_Text[n];
            slot.checks = new TMP_Text[n];
            slot.rowPlates = new Image[n];
            float rowW = cardW - 28f;
            for (int r = 0; r < n; r++)
            {
                int layer = n - 1 - r;
                var plate = Ui.Image(rt, "Row", Art.Rounded(20, 12, 10, Color.white));
                plate.type = Image.Type.Sliced;
                var rr = plate.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
                rr.pivot = new Vector2(0.5f, 1f);
                rr.sizeDelta = new Vector2(rowW, rowH);
                rr.anchoredPosition = new Vector2(0f, -86f - r * (rowH + rowGap));
                var look = Palette.Look(layers[layer]);
                plate.color = look.Base;
                slot.rowPlates[r] = plate;
                float lum = look.Base.r * 0.3f + look.Base.g * 0.59f + look.Base.b * 0.11f;
                var ink = lum > 0.72f ? Palette.Text : Color.white;
                slot.rows[r] = Ui.Text(rr, Strings.Ingredient(layers[layer]), 26, ink, Fonts.Bold, TextAlignmentOptions.Center);
                var rowText = slot.rows[r].rectTransform;
                rowText.anchorMin = Vector2.zero;
                rowText.anchorMax = Vector2.one;
                rowText.offsetMin = new Vector2(8f, 0f);
                rowText.offsetMax = new Vector2(-36f, 0f);
                var mark = Ui.Image(rr, "Mark", LiquidPaint.Icon(layers[layer]));
                mark.preserveAspect = true;
                mark.color = Color.white;
                var mk = mark.rectTransform;
                mk.anchorMin = mk.anchorMax = new Vector2(1f, 0.5f);
                mk.pivot = new Vector2(1f, 0.5f);
                mk.sizeDelta = new Vector2(26f, 26f);
                mk.anchoredPosition = new Vector2(-8f, 0f);
                slot.checks[r] = Ui.Text(rr, Icons.Check, 26, ink, Fonts.Icon, TextAlignmentOptions.Center);
                var ck = slot.checks[r].rectTransform;
                ck.anchorMin = new Vector2(0f, 0f);
                ck.anchorMax = new Vector2(0.2f, 1f);
                ck.offsetMin = Vector2.zero;
                ck.offsetMax = Vector2.zero;
                slot.checks[r].gameObject.SetActive(false);
            }
            var click = card.gameObject.AddComponent<Clicker>();
            click.Handler = () => { if (slot.Tap != null) slot.Tap(); };
            return slot;
        }

        public void Refresh(int filled, bool served)
        {
            for (int r = 0; r < recipe.Length; r++)
            {
                int layer = recipe.Length - 1 - r;
                bool done = layer < filled;
                bool next = layer == filled && !served;
                var look = Palette.Look(recipe[layer]);
                rowPlates[r].color = done ? new Color(look.Base.r, look.Base.g, look.Base.b, 0.45f) : next ? look.Base : new Color(look.Base.r, look.Base.g, look.Base.b, 0.35f);
                rows[r].text = Strings.Ingredient(recipe[layer]);
                checks[r].gameObject.SetActive(done);
                checks[r].color = rows[r].color;
                if (next) rowPlates[r].rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.03f);
                else rowPlates[r].rectTransform.localScale = Vector3.one;
            }
            if (served)
            {
                name.text = Strings.Served;
                if (face != null && Sprites.Happy[guest] != null) face.sprite = Sprites.Happy[guest];
            }
        }

        public void Celebrate()
        {
            Root.localScale = Vector3.one * 1.06f;
        }

        public void Sway(float time)
        {
            Root.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 2.1f + phase) * 2f);
        }
    }
}
