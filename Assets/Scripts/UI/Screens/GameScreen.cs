using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public partial class GameScreen : MonoBehaviour
    {
        public Action RequestMenu;
        public Action RequestLevels;
        public Action RequestHow;
        public Action<int> RequestLevel;
        public Action<int, bool, Action> RequestEnergyPopup;
        public Action<int> PresentEnergyLoss;
        public Action<LevelMetaReward, int> PresentLevelReward;
        public Action<int> PresentRunReward;
        public Action<List<CardReward>, Action> PresentCards;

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
        bool madeMoveThisAttempt;
        GuestCard[] guests;
        VesselWidget[] jugs;
        VesselWidget[] cups;
        [SerializeField] TMP_Text levelLabel;
        [SerializeField] TMP_Text movesLabel;
        [SerializeField] Image movesPlate;
        [SerializeField] GameObject coinIcon;
        [SerializeField] TMP_Text serviceCoinsLabel;
        [SerializeField] GameObject stepsIcon;
        [SerializeField] TMP_Text comboLabel;
        [SerializeField] CoinFlyout coinFlyout;
        [SerializeField] Image[] forecast;
        [SerializeField] RectTransform guestBand;
        [SerializeField] RectTransform cupBand;
        [SerializeField] RectTransform jugBand;
        [SerializeField] RectTransform boosterBand;
        [SerializeField] Image stream;
        [SerializeField] RectTransform banner;
        [SerializeField] RectTransform bannerStart;
        [SerializeField] RectTransform bannerEnd;
        [SerializeField] TMP_Text[] boosterCounts;
        [SerializeField] Image[] boosterLocks;
        [SerializeField] Clicker[] boosterClicks;
        [SerializeField] TMP_Text[] boosterLabels;
        [SerializeField] RectTransform pauseButton;
        [SerializeField] Clicker backdropClick;
        [SerializeField] Clicker pauseClick;
        [SerializeField] Clicker pourDemoClick;
        [SerializeField] VesselWidget jugPrefab;
        [SerializeField] VesselWidget cupPrefab;
        public VesselWidget CupPrefab { get { return cupPrefab; } }
        // Big (5-layer) drinks are served in a jar with a handle.
        [SerializeField] VesselWidget xlCupPrefab;
        public VesselWidget XlCupPrefab { get { return xlCupPrefab; } }
        [SerializeField] GuestCard guestPrefab;
        [SerializeField] RectTransform[] guestSlots;
        [SerializeField] RectTransform[] jugSlots;
        [SerializeField] RectTransform soloGuestSlot;
        [SerializeField] RectTransform[] pairedGuestSlots;
        [SerializeField] RectTransform[] tripleGuestSlots;
        [SerializeField] GuestCardMount[] guestCardMounts;

        [Serializable]
        struct GuestCardMount
        {
            public RectTransform slot;
            public RectTransform order;
        }

        [SerializeField] RectTransform[] singleJugRow;
        [SerializeField] RectTransform[] rearJugRow;
        [SerializeField] RectTransform[] frontJugRow;
        int roundId;
        const int GuidedLevelLimit = 5;
        bool resolving;
        bool campaignLoss;
        int nextPortionVisual;
        readonly HashSet<int> lockedJugs = new HashSet<int>();
        readonly HashSet<int> lockedCups = new HashSet<int>();

        public bool Active { get { return active; } }

        public void Leave()
        {
            active = false;
            StopAllCoroutines();
            gameObject.SetActive(false);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        public void BindHands()
        {
            if (backdropClick != null) backdropClick.Handler = ClearSelection;
            if (pauseClick != null) pauseClick.Handler = OpenPause;
            if (boosterClicks != null)
            {
                Action[] actions = { DoUndo, DoHint, DoExtra };
                for (int i = 0; i < boosterClicks.Length && i < actions.Length; i++)
                    if (boosterClicks[i] != null) boosterClicks[i].Handler = actions[i];
            }
#if UNITY_EDITOR
            if (pourDemoClick != null) pourDemoClick.Handler = () => PourDemo.Begin(transform);
#endif
        }

        public void Begin(LevelDef def, Party party)
        {
            AudioManager.I?.ResumeMusicAfterLoss();
            if (!startingEndless)
            {
                endless = false;
                timedShift = false;
            }
            level = def;
            history.Clear();
            selected = -1;
            busy = false;
            hint = null;
            idle = 0f;
            layersThisAttempt = 0;
            madeMoveThisAttempt = false;
            tutorial = def.Tutorial && !App.Save.tutorialDone && party == null;
            tutorialStep = tutorial ? 0 : -1;
            active = true;
            resolving = false;
            campaignLoss = false;
            roundId++;
            lockedJugs.Clear();
            lockedCups.Clear();
            BindHands();
            PourAnimator.ClearStrays();
            StopAllCoroutines();
            gameObject.SetActive(true);
            if (party == null || party.layoutRevision != def.LayoutRevision) Fresh(def);
            else Restore(party);
            BuildPeople();
            RefreshAll();
            if (levelLabel != null)
            {
                levelLabel.text = Strings.Level(def.Id);
                levelLabel.color = Palette.Text;
            }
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
            board.EnsurePoured();
            for (int i = 0; i < board.Recipe.Length; i++)
            {
                string codes = party.poured != null && i < party.poured.Length ? party.poured[i] : null;
                for (int k = 0; k < board.Filled[i] && k < board.Poured[i].Length; k++)
                    board.Poured[i][k] = !string.IsNullOrEmpty(codes) && k < codes.Length ? codes[k] : board.Recipe[i][k];
            }
            board.MovesUsed = party.movesUsed;
            madeMoveThisAttempt = party.hasMadeMove || party.movesUsed > 0;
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
                        Revealed = true,
                        Portions = RestoredPortions(m)
                    });
                }
            }
        }

        internal static int GuestForLevel(int levelId, int slot)
        {
            var open = MetaService.UnlockedGuests();
            return open[(levelId - 1 + slot) % open.Count];
        }

        void BuildPeople()
        {
            if (guestPrefab == null || cupPrefab == null || jugPrefab == null || guestSlots == null || jugSlots == null)
            {
                Debug.LogError("Game screen slots are not assigned.");
                return;
            }
            int count = board.DrinkIds.Length;
            guests = new GuestCard[count];
            cups = new VesselWidget[count];
            var slots = PickGuestSlots(count);
            SetSpawnSlots(AllGuestSlots(), slots, ClearGuestSpawn);
            for (int i = 0; i < slots.Length; i++)
            {
                var card = Instantiate(guestPrefab, CardMountFor(slots[i]));
                int guestIndex = GuestForLevel(level.Id, i);
                int captured = i;
                card.Present(guestIndex, board.DrinkIds[i], board.Recipe[i], i * 0.7f);
                card.Tap = () => OnCup(captured);
                guests[i] = card;
                var cup = Instantiate(board.Recipe[i].Length >= 5 && xlCupPrefab != null ? xlCupPrefab : cupPrefab, slots[i]);
                cup.Index = i;
                cup.Home = cup.Root.anchoredPosition;
                cup.OnTap = widget => OnCup(widget.Index);
                cups[i] = cup;
            }
            LayoutJugs();
        }

        void LayoutJugs()
        {
            int n = board.Jugs.Count;
            jugs = new VesselWidget[n];
            var slots = PickJugSlots(n);
            SetSpawnSlots(AllJugSlots(), slots, ClearSpawn);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < slots.Length; i++)
            {
                var jug = Instantiate(jugPrefab, slots[i]);
                jug.Index = i;
                jug.Home = jug.Root.anchoredPosition;
                jug.OnTap = OnJug;
                jugs[i] = jug;
            }
        }

        internal IEnumerable<RectTransform> AllGuestSlots()
        {
            return SlotsOrEmpty(guestSlots).Concat(SlotsOrEmpty(pairedGuestSlots))
                .Concat(SlotsOrEmpty(tripleGuestSlots)).Append(soloGuestSlot).Where(slot => slot != null);
        }

        internal IEnumerable<RectTransform> AllJugSlots()
        {
            return SlotsOrEmpty(jugSlots).Concat(SlotsOrEmpty(singleJugRow))
                .Concat(SlotsOrEmpty(rearJugRow)).Concat(SlotsOrEmpty(frontJugRow))
                .Where(slot => slot != null);
        }

        internal RectTransform[] PickGuestSlots(int count)
        {
            if (count == 1 && soloGuestSlot != null) return new[] { soloGuestSlot };
            if (count == 2 && pairedGuestSlots != null && pairedGuestSlots.Length == 2
                && pairedGuestSlots.All(slot => slot != null)) return pairedGuestSlots;
            if (count == 3 && tripleGuestSlots != null && tripleGuestSlots.Length == 3
                && tripleGuestSlots.All(slot => slot != null)) return tripleGuestSlots;
            return CenteredSlots(guestSlots, count);
        }

        internal RectTransform[] PickJugSlots(int count)
        {
            if (singleJugRow != null && count <= singleJugRow.Length
                && singleJugRow.Take(count).All(slot => slot != null))
                return singleJugRow.Take(count).ToArray();

            int rearCount = (count + 1) / 2;
            int frontCount = count - rearCount;
            if (rearJugRow != null && frontJugRow != null && rearCount <= rearJugRow.Length
                && frontCount <= frontJugRow.Length)
            {
                var twoRows = rearJugRow.Take(rearCount).Concat(frontJugRow.Take(frontCount)).ToArray();
                if (twoRows.All(slot => slot != null)) return twoRows;
            }
            return CenteredSlots(jugSlots, count);
        }

        internal static void SetSpawnSlots(IEnumerable<RectTransform> allSlots, RectTransform[] chosen,
            Action<RectTransform> clear = null)
        {
            foreach (var slot in allSlots)
            {
                if (slot == null) continue;
                clear?.Invoke(slot);
                slot.gameObject.SetActive(Array.IndexOf(chosen, slot) >= 0);
            }
        }

        static RectTransform[] CenteredSlots(RectTransform[] slots, int count)
        {
            var available = SlotsOrEmpty(slots).Where(slot => slot != null).ToArray();
            int start = Math.Max(0, (available.Length - count) / 2);
            return available.Skip(start).Take(count).ToArray();
        }

        static RectTransform[] SlotsOrEmpty(RectTransform[] slots)
        {
            return slots ?? Array.Empty<RectTransform>();
        }

        internal RectTransform CardMountFor(RectTransform slot)
        {
            if (guestCardMounts != null)
                foreach (var mount in guestCardMounts)
                    if (mount.slot == slot && mount.order != null) return mount.order;
            return slot;
        }

        void ClearGuestSpawn(RectTransform slot)
        {
            ClearSpawn(slot);
            var order = CardMountFor(slot);
            if (order != slot) ClearSpawn(order);
        }

        static void ClearSpawn(RectTransform slot)
        {
            if (slot == null) return;
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                var child = slot.GetChild(i).gameObject;
                if (child.GetComponent<VesselWidget>() != null || child.GetComponent<GuestCard>() != null)
                    Destroy(child);
            }
        }

#if UNITY_EDITOR
        public void Cache()
        {
            guestBand = Named("Guests");
            cupBand = Named("Cups");
            jugBand = Named("Jugs");
            boosterBand = Named("Boosters");

            var moves = transform.Find("Moves");
            if (moves != null)
            {
                movesPlate = moves.GetComponent<Image>();
                var steps = moves.Find("Steps");
                if (steps != null) steps.gameObject.SetActive(false);
                movesLabel = moves.GetComponentInChildren<TMP_Text>(true);
                var stars = new List<Image>();
                for (int i = 0; i < moves.childCount; i++)
                    if (moves.GetChild(i).name == "Star") stars.Add(moves.GetChild(i).GetComponent<Image>());
                forecast = stars.ToArray();
            }
            var streamTransform = transform.Find("Stream");
            if (streamTransform != null) stream = streamTransform.GetComponent<Image>();
            banner = Named("Banner");
            if (banner != null) levelLabel = banner.GetComponentInChildren<TMP_Text>(true);
            var backdrop = transform.Find("Backdrop");
            if (backdrop != null) backdropClick = backdrop.GetComponent<Clicker>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.name.EndsWith("Round")) continue;
                pauseButton = child as RectTransform;
                pauseClick = child.GetComponent<Clicker>();
            }
            var demo = transform.Find("PourDemoButton");
            if (demo != null) pourDemoClick = demo.GetComponent<Clicker>();
            var clicks = new List<Clicker>();
            var labels = new List<TMP_Text>();
            var counts = new List<TMP_Text>();
            var locks = new List<Image>();
            var band = transform.Find("Boosters");
            if (band != null)
            {
                for (int i = 0; i < band.childCount; i++)
                {
                    var child = band.GetChild(i);
                    var click = child.GetComponent<Clicker>();
                    if (click != null)
                    {
                        clicks.Add(click);
                        var badge = child.Find("Badge");
                        counts.Add(badge != null ? badge.GetComponentInChildren<TMP_Text>(true) : null);
                        var lockTransform = child.Find("Lock");
                        locks.Add(lockTransform != null ? lockTransform.GetComponent<Image>() : null);
                    }
                    else
                    {
                        var caption = child.GetComponent<TMP_Text>();
                        if (caption != null) labels.Add(caption);
                    }
                }
            }
            boosterClicks = clicks.ToArray();
            boosterLabels = labels.ToArray();
            boosterCounts = counts.ToArray();
            boosterLocks = locks.ToArray();
            var guestList = new List<RectTransform>();
            var jugList = new List<RectTransform>();
            for (int i = 1; i <= 8; i++)
            {
                var guestSlot = transform.Find("GuestSlot_" + i);
                if (guestSlot != null) guestList.Add(guestSlot as RectTransform);
                var jugSlot = transform.Find("JugSlot_" + i);
                if (jugSlot != null) jugList.Add(jugSlot as RectTransform);
            }
            guestSlots = guestList.ToArray();
            jugSlots = jugList.ToArray();
        }

        RectTransform Named(string name)
        {
            var child = transform.Find(name);
            return child as RectTransform;
        }
#endif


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
                cups[i].ShowCup(board.Recipe[i], board.Poured[i], board.Filled[i], board.Recipe[i].Length >= 5);
                bool dot = selected >= 0 && (GuidedLevel || App.Save.showMoves) && board.CanPourCup(selected, i);
                cups[i].SetDot(dot);
                guests[i].Refresh(board.Poured[i], board.Filled[i], board.CupDone(i));
                cups[i].SetGarnish(board.CupDone(i), board.DrinkIds[i]);
            }
            movesLabel.gameObject.SetActive(!endless);
            if (serviceCoinsLabel != null) serviceCoinsLabel.gameObject.SetActive(endless);
            movesLabel.text = "Moves " + Mathf.Max(0, board.MovesLeft);
            bool low = board.MovesLeft <= 3;
            movesPlate.color = low ? Palette.Danger : new Color(1f, 0.965f, 0.91f, 0.96f);
            movesLabel.color = low ? Color.white : Palette.Text;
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
            if (endless) EndlessHud();
            else
            {
                if (coinIcon != null) coinIcon.SetActive(false);
                if (stepsIcon != null) stepsIcon.SetActive(true);
                if (comboLabel != null) comboLabel.gameObject.SetActive(false);
            }
            RefreshBoosters();
        }

        bool GuidedLevel => level.Id <= GuidedLevelLimit;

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
            if (banner != null && bannerStart != null && bannerEnd != null)
            {
                banner.position = bannerStart.position;
                banner.gameObject.SetActive(true);
                banner.SetAsLastSibling();
                yield return new WaitForSecondsRealtime(0.32f);
                AudioManager.I.Play(Synth.Whoosh);
                const float duration = 0.42f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    float progress = Mathf.Clamp01(elapsed / duration);
                    banner.position = Vector3.Lerp(bannerStart.position, bannerEnd.position, Tweens.InOutSine(progress));
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }
                banner.position = bannerEnd.position;
            }
            else if (banner != null)
            {
                var label = banner.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = Strings.Level(level.Id);
                banner.gameObject.SetActive(true);
                yield return new WaitForSecondsRealtime(0.7f);
                banner.gameObject.SetActive(false);
                AudioManager.I.Play(Synth.Whoosh);
            }
            busy = false;
            shiftClockReady = timedShift;
            if (board.OrderFailed())
            {
                Lose(Strings.WrongDrink);
                yield break;
            }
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
                ShellCoach(Strings.TutorRecipe, new[] { guests[0].GetComponent<Image>() }, true, () => { tutorialStep = 1; ShowTutorial(); });
                return;
            }
            if (selected < 0)
            {
                int jug = JugWith(need);
                string text = need == 'M' ? Strings.TutorMilk : need == 'F' ? Strings.TutorFoam : Strings.TutorPick;
                if (jug >= 0) ShellCoach(text, jugs[jug].CoachShapes(), false, null);
                return;
            }
            ShellCoach(Strings.TutorPour, cups[0].CoachShapes(), false, null);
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
            Image[] targets = null;
            if (level.Id == 2 && !Seen("pour"))
            {
                key = "pour";
                text = Strings.CoachPour;
                var vessels = new List<Image>();
                foreach (var jug in jugs) vessels.AddRange(jug.CoachShapes());
                targets = vessels.ToArray();
            }
            else if (level.Id == 2 && !Seen("undo")) { key = "undo"; text = Strings.CoachUndo; targets = new[] { boosterClicks[0].GetComponent<Image>() }; }
            else if (level.Id == 8 && !Seen("hint")) { key = "hint"; text = Strings.CoachHint; targets = new[] { boosterClicks[1].GetComponent<Image>() }; }
            else if (level.Id == 11 && !Seen("jug")) { key = "jug"; text = Strings.CoachJug; targets = new[] { boosterClicks[2].GetComponent<Image>() }; }
            else if (level.Id == 21 && !Seen("hidden")) { key = "hidden"; text = Strings.CoachHidden; targets = jugs.Length > 0 ? jugs[0].CoachShapes() : null; }
            else if (level.Id == 26 && !Seen("xl")) { key = "xl"; text = Strings.CoachXl; targets = cups.Length > 0 ? cups[0].CoachShapes() : null; }
            if (key == null) return;
            string mark = key;
            ShellCoach(text, targets, true, () =>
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
            if (tutorial && (selected < 0 || index != 0)) return;
            if (selected < 0)
            {
                ShellToast(Strings.PickJug);
                return;
            }
            if (board.CanPourCup(selected, index, requireRecipe: GuidedLevel || timedShift))
                StartCoroutine(Pour(new PourMove(selected, PourKind.Cup, index)));
            else
            {
                int guestIndex = endless ? faces[index] : GuestForLevel(level.Id, index);
                string name = Strings.GuestNames[guestIndex];
                string reason = board.CupRefusal(selected, index, name);
                if (timedShift && board.CanPourCup(selected, index, requireRecipe: false))
                {
                    MetaService.AddFriendship(guestIndex, MetaService.Balance.FpWrongDrink);
                    PenalizeShift(reason);
                }
                else ShellToast(reason);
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
            idle = 0f;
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
            widget.HoldMotion();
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
            from.SetDot(false);
            to.SetDot(false);
            var srcBefore = from.CopyBands();
            var dstBefore = to.CopyBands();
            char code = board.Jugs[move.From][board.Jugs[move.From].Count - 1].Code;
            var record = board.Commit(move);
            madeMoveThisAttempt = true;
            bool wrongDrink = cup && board.OrderFailed();
            if (wrongDrink) busy = true;
            history.Add(record);
            if (cup) layersThisAttempt += record.Portions != null ? record.Portions.Length : 1;
            var srcAfter = VesselWidget.JugBands(board.Jugs[move.From], board.Capacity);
            var dstAfter = cup
                ? VesselWidget.CupBands(board.Recipe[move.To], board.Poured[move.To], board.Filled[move.To])
                : VesselWidget.JugBands(board.Jugs[move.To], board.Capacity);
            bool served = cup && board.CupDone(move.To);
            selected = -1;
            from.SetSelected(false);
            RefreshAll();
            try
            {
                yield return PourAnimator.Play(from, to, srcBefore, srcAfter, dstBefore, dstAfter, code, false, (RectTransform)transform);
                if (round == roundId && active && cup)
                {
                    if (served)
                    {
                        AudioManager.I.Play(Synth.Serve);
                        Haptics.Pulse(40);
                        guests[move.To].Celebrate();
                        if (endless) StartCoroutine(EndlessServe(move.To));
                        yield return PourAnimator.Celebrate(to, (RectTransform)transform);
                    }
                    else if (!wrongDrink) AudioManager.I.Play(Synth.Ticks[Mathf.Clamp(board.Filled[move.To] - 1, 0, Synth.Ticks.Length - 1)]);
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
            if (round != roundId || !active) yield break;
            idle = 0f;
            RefreshAll();
            if (wrongDrink)
            {
                int guest = endless ? faces[move.To] : GuestForLevel(level.Id, move.To);
                MetaService.AddFriendship(guest, MetaService.Balance.FpWrongDrink);
                Lose(Strings.WrongDrink);
                yield break;
            }
            Remember();
            if (lockedJugs.Count == 0 && lockedCups.Count == 0) FinishTurn();
        }

        void FinishTurn()
        {
            if (endless) { EndlessFinishTurn(); return; }
            if (board.IsWin) StartCoroutine(Win());
            else if (board.OrderFailed()) Lose(Strings.WrongDrink);
            else if (board.OutOfMoves) OfferMoves();
            else if (!board.HasAnyMove()) Deadlock();
            else if (tutorial) ShowTutorial();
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
            int oldStars = App.Save.stars[idx];
            var guestIndices = new int[board.DrinkIds.Length];
            for (int i = 0; i < guestIndices.Length; i++) guestIndices[i] = GuestForLevel(level.Id, i);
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
            var reward = MetaService.LevelReward(level, oldStars, stars, guestIndices);
            AudioManager.I.Play(Synth.Win);
            active = false;
            ShellWin(stars, previous, newBest, unlocked, reward);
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
            if (timedShift)
            {
                RestockShiftJugs();
                return;
            }
            var buttons = new List<PopupButton>();
            if (level.Id >= 2 && undoCharges > 0)
                buttons.Add(new PopupButton { Label = Strings.Undo, Primary = false, Handler = () => { ShellHide(); DoUndo(); } });
            if (level.Id >= 11 && extraCharges > 0)
                buttons.Add(new PopupButton { Label = Strings.ExtraJug, Primary = false, Handler = () => { ShellHide(); DoExtra(); } });
            if (buttons.Count == 0) AudioManager.I.SlowMusicOnLoss();
            buttons.Add(new PopupButton { Label = Strings.Restart, Primary = true, Handler = () => { ShellHide(); RestartNow(); } });
            ShellPopup(Strings.NoMoves, Strings.Blocked, RestartNow, buttons.ToArray());
        }

        void Lose()
        {
            string tip = Strings.Tips[UnityEngine.Random.Range(0, Strings.Tips.Length)];
            Lose(Strings.SoClose + "\n" + tip);
        }

        void Lose(string body)
        {
            if (endless) { EndlessOver(body); return; }
            if (!active) return;
            ShellHide();
            active = false;
            campaignLoss = true;
            App.Save.current = null;
            int energy = MetaService.ChargeLevelLoss(level.Id);
            App.Persist();
            PresentEnergyLoss?.Invoke(energy);
            AudioManager.I.SlowMusicOnLoss();
            AudioManager.I.Play(Synth.Lose);
            Popup.PendingArt = Sprites.LoseSpill;
            ShellPopup(Strings.Oops, body, () => { if (RequestLevels != null) RequestLevels(); },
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
            if (record.Move.Kind == PourKind.Cup && layersThisAttempt > 0)
            {
                int poured = record.Portions != null ? record.Portions.Length : 1;
                layersThisAttempt -= poured;
                if (layersThisAttempt < 0) layersThisAttempt = 0;
            }
            undoCharges--;
            if (endless) EndlessPenalty();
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
            from.SetDot(false);
            to.SetDot(false);
            var srcBefore = from.CopyBands();
            var dstBefore = to.CopyBands();
            board.Revert(record);
            var srcAfter = VesselWidget.JugBands(board.Jugs[move.From], board.Capacity);
            var dstAfter = cup
                ? VesselWidget.CupBands(board.Recipe[move.To], board.Poured[move.To], board.Filled[move.To])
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
            while (active && !task.IsCompleted) yield return null;
            if (!active) yield break;
            busy = false;
            if (task.IsFaulted || !found)
            {
                ShellToast(Strings.TryUndo);
                yield break;
            }
            hintCharges--;
            if (endless) EndlessPenalty();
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
                new PopupButton { Label = Strings.MainMenu, Primary = false, Handler = ConfirmMenu });
        }

        // Leaving a running Endless / Shift ends it, so the energy paid for it is gone: ask first.
        // A campaign level is saved and resumed later, so the menu needs no confirmation there.
        void ConfirmMenu()
        {
            if (!endless || !active)
            {
                LeaveToMenu();
                return;
            }
            int spent = MetaService.EnergyForService(timedShift ? ServiceMode.Shift : ServiceMode.Endless);
            ShellPopup(Strings.LeaveShiftAsk, Strings.LeaveShiftWarning(spent), ResumeGame,
                new PopupButton { Label = Strings.Leave, Primary = true, Handler = LeaveToMenu },
                new PopupButton { Label = Strings.Cancel, Primary = false, Handler = OpenPause });
        }

        void LeaveToMenu()
        {
            ShellHide();
            Clock.Frozen = false;
            if (RequestMenu != null) RequestMenu();
        }

        // Energy that pressing Restart takes right now (0 when nothing is lost).
        int RestartEnergyCost()
        {
            if (endless) return MetaService.EnergyForService(timedShift ? ServiceMode.Shift : ServiceMode.Endless);
            if (!active || !madeMoveThisAttempt) return 0;
            return Mathf.Min(App.Save.energy, MetaService.EnergyForLevel(level.Id));
        }

        void ResumeGame()
        {
            Clock.Frozen = false;
            ShellHide();
        }

        void ConfirmRestart()
        {
            int energy = RestartEnergyCost();
            if (energy > 0) PresentEnergyLoss?.Invoke(energy);
            string title = endless ? Strings.RestartShiftAsk : Strings.RestartAsk;
            string body = endless ? Strings.RestartShiftWarning(energy) : energy > 0 ? Strings.RestartLevelWarning(energy) : "";
            ShellPopup(title, body, ResumeGame,
                new PopupButton { Label = Strings.Restart, Primary = true, Handler = RestartNow },
                new PopupButton { Label = Strings.Cancel, Primary = false, Handler = OpenPause });
        }

        void RestartNow()
        {
            Clock.Frozen = false;
            if (endless)
            {
                int cost = MetaService.EnergyForService(timedShift ? ServiceMode.Shift : ServiceMode.Endless);
                if (!MetaService.TrySpendEnergy(cost))
                {
                    RequestEnergyPopup?.Invoke(cost, true, null);
                    return;
                }
                if (active) FinishService(() => BeginService(timedShift));
                else { ShellHide(); BeginService(timedShift); }
                return;
            }
            bool charge = active && madeMoveThisAttempt;
            if (!active && !campaignLoss && !MetaService.CanAfford(MetaService.EnergyForLevel(level.Id)))
            {
                RequestEnergyPopup?.Invoke(MetaService.EnergyForLevel(level.Id), true, null);
                return;
            }
            ShellHide();
            App.Save.current = null;
            if (charge) MetaService.ChargeLevelLoss(level.Id);
            App.Persist();
            Begin(level, null);
        }

        public void SaveParty()
        {
            if (!active || board == null) return;
            Remember();
        }

        static Portion[] RestoredPortions(MoveSave save)
        {
            if (save == null) return null;
            string ids = save.portionIds;
            if (string.IsNullOrEmpty(ids))
            {
                return new[]
                {
                    new Portion
                    {
                        Code = string.IsNullOrEmpty(save.code) ? 'E' : save.code[0],
                        Id = save.portionId,
                        Revealed = true
                    }
                };
            }
            var idParts = ids.Split(',');
            var revealed = save.revealed ?? "";
            char code = string.IsNullOrEmpty(save.code) ? 'E' : save.code[0];
            var portions = new Portion[idParts.Length];
            for (int i = 0; i < idParts.Length; i++)
            {
                int id = save.portionId;
                int.TryParse(idParts[i], out id);
                portions[i] = new Portion
                {
                    Code = code,
                    Id = id,
                    Revealed = i >= revealed.Length || revealed[i] != '0'
                };
            }
            return portions;
        }

        static string PortionIds(MoveRecord record)
        {
            if (record.Portions == null || record.Portions.Length == 0) return record.PortionId.ToString();
            var parts = new string[record.Portions.Length];
            for (int i = 0; i < record.Portions.Length; i++) parts[i] = record.Portions[i].Id.ToString();
            return string.Join(",", parts);
        }

        static string PortionRevealed(MoveRecord record)
        {
            if (record.Portions == null || record.Portions.Length == 0) return "1";
            var chars = new char[record.Portions.Length];
            for (int i = 0; i < record.Portions.Length; i++) chars[i] = record.Portions[i].Revealed ? '1' : '0';
            return new string(chars);
        }

        void Remember()
        {
            if (endless) return;
            var party = new Party();
            party.levelId = level.Id;
            party.layoutRevision = level.LayoutRevision;
            party.movesUsed = board.MovesUsed;
            party.hasMadeMove = madeMoveThisAttempt;
            party.filled = (int[])board.Filled.Clone();
            board.EnsurePoured();
            party.poured = new string[board.Poured.Length];
            for (int i = 0; i < board.Poured.Length; i++)
            {
                int n = board.Filled[i];
                if (n < 0) n = 0;
                if (n > board.Poured[i].Length) n = board.Poured[i].Length;
                party.poured[i] = n == 0 ? "" : new string(board.Poured[i], 0, n);
            }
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
                    portionIds = PortionIds(rec),
                    revealed = PortionRevealed(rec),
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
            if (endless) TickEndless(dt);
            if (!active) return;
            if (board.MovesLeft <= 3 && movesPlate != null)
                movesPlate.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.05f);
            if (!busy && !Clock.Frozen && selected < 0 && lockedJugs.Count == 0 && lockedCups.Count == 0
                && (GuidedLevel || App.Save.showMoves))
            {
                idle += dt;
                if (idle > 10f)
                {
                    idle = 0f;
                    StartCoroutine(Nudge());
                }
            }
            if (BackPressed()) HandleBack();
        }

        IEnumerator Nudge()
        {
            int round = roundId;
            var snapshot = board.Clone();
            var source = System.Threading.Tasks.Task.Run(() =>
                Solver.TryBestMove(snapshot, out var move) ? move.From : -1);
            while (!source.IsCompleted) yield return null;
            if (source.IsFaulted || source.Result < 0 || !active || busy || Clock.Frozen || selected >= 0
                || round != roundId || snapshot.MovesUsed != board.MovesUsed
                || lockedJugs.Count > 0 || lockedCups.Count > 0) yield break;
            jugs[source.Result].Cue();
        }

        IEnumerator Shake(VesselWidget widget)
        {
            if (widget == null || widget.Root == null) yield break;
            widget.HoldMotion();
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
        public static Action<string, Image[], bool, Action> CoachHook;

        void ShellToast(string message) { if (ToastHook != null) ToastHook(message); }
        void ShellHide() { if (HideHook != null) HideHook(); }
        bool ShellPopupOpen() { return PopupOpenHook != null && PopupOpenHook(); }
        void ShellPopup(string title, string body, Action back, params PopupButton[] buttons)
        {
            if (PopupHook != null) PopupHook(title, body, back, buttons);
        }
        void ShellCoach(string text, Image[] targets, bool anywhere, Action closed)
        {
            if (CoachHook != null) CoachHook(text, targets, anywhere, closed);
        }
        void ShellWin(int stars, int previous, bool newBest, bool unlocked, LevelMetaReward reward)
        {
            string body = Strings.Moves(board.MovesUsed);
            if (previous > 0) body += "\n" + Strings.Best(previous);
            if (newBest) body += "\n" + Strings.NewBest;
            foreach (int guest in reward.NewGuests) body += "\n" + Strings.NewGuest(MetaService.Data.Guests[guest].Name);
            var buttons = new List<PopupButton>();
            if (level.Id < 30)
                buttons.Add(new PopupButton { Label = Strings.Next, Primary = true, Handler = () => { if (RequestLevel != null) RequestLevel(level.Id + 1); } });
            else
            {
                body += "\n" + Strings.MoreSoon;
                buttons.Add(new PopupButton { Label = Strings.MainMenu, Primary = true, Handler = () => { ShellHide(); if (RequestMenu != null) RequestMenu(); } });
            }
            buttons.Add(new PopupButton { Label = Icons.Replay, Primary = false, Handler = RestartNow });
            buttons.Add(new PopupButton { Label = Icons.Grid, Primary = false, Handler = () => { ShellHide(); if (RequestLevels != null) RequestLevels(); } });
            Popup.PendingArt = Sprites.WinCups;
            Popup.PendingStars = stars;
            PresentLevelReward?.Invoke(reward, stars);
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
}
