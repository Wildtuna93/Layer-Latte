using Action = System.Action;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    // Endless mode: guests keep coming, each with a patience bar (green / yellow / red).
    // Faster serves score more, green streaks build a combo. A guest running out of patience
    // or a wrong layer ends the run.
    public partial class GameScreen
    {
        bool endless;
        bool startingEndless;
        bool timedShift;
        bool shiftClockReady;
        float shiftSecondsRemaining;
        int displayedShiftSeconds;
        bool refilling;
        int score;
        int combo;
        int servedCount;
        int runTips;
        bool serviceClaimed;
        int previousServiceBest;
        string serviceEndReason;
        bool serviceRecord;

        // Wallet in the top-right corner (MoveCounter/Wallet in the prefab).
        [SerializeField] RectTransform walletIcon;
        [SerializeField] Image bestPill;
        int walletShown = -1;
        int walletTarget = -1;
        float walletTilt = float.NaN;
        Coroutine walletMotion;
        readonly Dictionary<int, int> servedByGuest = new Dictionary<int, int>();
        float[] patience = new float[0];
        float[] patienceMax = new float[0];
        int[] faces = new int[0];
        readonly System.Random rng = new System.Random();

        const float ShiftSeconds = 120f;
        const int EndlessJugCount = 5;
        const int EndlessCapacity = 4;
        const int LayerPoints = 10;
        const int Penalty = 15;

        public bool Endless { get { return endless; } }

        // ---------- difficulty ----------

        // Shift climbs about twice as fast as Endless, so a two-minute run gets busy sooner.
        int DifficultyServed => timedShift ? servedCount * 2 : servedCount;

        int GuestsFor(int served)
        {
            if (timedShift) return served >= 4 ? 3 : 2;
            return served >= 6 ? 3 : 2;
        }

        float PatienceFor(char[] recipe, int served)
        {
            float t = timedShift
                ? Mathf.Max(22f, 50f - served * 2.5f)
                : Mathf.Max(30f, 75f - served * 1.5f);
            return recipe.Length >= 5 ? t * 1.4f : t;
        }

        bool HiddenFor(int served) { return timedShift ? served >= 10 : served >= 15; }

        string PickDrink(ICollection<string> others)
        {
            var pool = new List<string> { "latte", "cappuccino", "mocha" };
            int difficulty = DifficultyServed;
            int fancyAt = timedShift ? 2 : 4;
            int richAt = timedShift ? 6 : 8;
            if (difficulty >= fancyAt) { pool.Add("caramel_latte"); pool.Add("matcha_latte"); }
            if (difficulty >= richAt) { pool.Add("berry_raf"); pool.Add("hot_chocolate"); }
            bool xlTaken = false;
            if (others != null) foreach (var o in others) if (o != null && App.Catalog.Recipes[o].Length >= 5) xlTaken = true;
            if ((timedShift || difficulty >= 12) && !xlTaken) { pool.Add("big_mocha"); pool.Add("big_berry_latte"); }
            return pool[rng.Next(pool.Count)];
        }

        // ---------- start ----------

        public void BeginEndless() { BeginService(false); }

        public void BeginShift() { BeginService(true); }

        void BeginService(bool timed)
        {
            endless = true;
            timedShift = timed;
            shiftClockReady = false;
            shiftSecondsRemaining = ShiftSeconds;
            displayedShiftSeconds = -1;
            score = 0;
            walletShown = -1;
            walletTarget = -1;
            walletMotion = null;
            combo = 0;
            servedCount = 0;
            runTips = 0;
            serviceClaimed = false;
            servedByGuest.Clear();
            refilling = false;
            serveBusy = false;
            StopAllCoroutines();
            var drinks = new List<string>();
            for (int i = 0; i < GuestsFor(0); i++) drinks.Add(PickDrink(drinks));
            var def = new LevelDef
            {
                Id = 99,
                Drinks = drinks.ToArray(),
                JugCapacity = EndlessCapacity,
                HiddenLayers = false,
                MinMoves = 0,
                MoveLimit = 99999,
                Stars = new[] { 0, 0, 0 },
                Tutorial = false
            };
            var needs = new List<char[]>();
            foreach (var d in drinks) needs.Add(App.Catalog.Recipes[d]);
            var jugs = Arrange(needs, null, -1, 40);
            foreach (var j in jugs) def.Jugs.Add(Codes(j));
            startingEndless = true;
            Begin(def, null);
            startingEndless = false;
            undoCharges = 3;
            hintCharges = 2;
            extraCharges = 1;
            faces = new int[cups.Length];
            for (int i = 0; i < faces.Length; i++) faces[i] = -1;
            recentFaces.Clear();
            for (int i = 0; i < cups.Length; i++)
            {
                faces[i] = FreeFace(i, -1);
                guests[i].Present(faces[i], board.DrinkIds[i], board.Recipe[i], i * 0.4f);
            }
            patience = new float[cups.Length];
            patienceMax = new float[cups.Length];
            for (int i = 0; i < cups.Length; i++) ResetPatience(i);
            if (timedShift) UpdateShiftClock();
            else if (levelLabel != null) levelLabel.text = Strings.EndlessTitle;
            RefreshAll();
        }

        void ResetPatience(int i)
        {
            patienceMax[i] = PatienceFor(board.Recipe[i], DifficultyServed) * MetaService.PatienceMultiplier(faces[i]);
            patience[i] = patienceMax[i];
            if (i < guests.Length && guests[i] != null) guests[i].SetPatience(1f);
        }

        // ---------- per frame ----------

        void TickEndless(float dt)
        {
            if (!active || resolving || dt <= 0f) return;
            if (PopupOpenHook != null && PopupOpenHook()) return;
            if (timedShift)
            {
                if (!shiftClockReady) return;
                shiftSecondsRemaining = Mathf.Max(0f, shiftSecondsRemaining - dt);
                UpdateShiftClock();
                if (shiftSecondsRemaining <= 0f)
                {
                    EndlessOver(Strings.ShiftTimeUp, timeExpired: true);
                    return;
                }
            }

            for (int i = 0; i < cups.Length && i < patience.Length; i++)
            {
                if (board.CupDone(i) || (timedShift && patience[i] <= 0f)) continue;
                patience[i] = Mathf.Max(0f, patience[i] - dt);
                float frac = Mathf.Clamp01(patience[i] / Mathf.Max(0.01f, patienceMax[i]));
                if (guests[i] != null) guests[i].SetPatience(frac);
                if (patience[i] > 0f) continue;

                string reason = Strings.TiredOfWaiting(Strings.GuestNames[faces[i]]);
                MetaService.AddFriendship(faces[i], MetaService.Balance.FpGuestLeft);
                if (timedShift) PenalizeShift(reason);
                else
                {
                    EndlessOver(reason);
                    return;
                }
            }
        }

        void UpdateShiftClock()
        {
            int seconds = Mathf.CeilToInt(shiftSecondsRemaining);
            if (levelLabel == null || seconds == displayedShiftSeconds) return;
            displayedShiftSeconds = seconds;
            levelLabel.text = $"{Strings.TimedShift} {seconds / 60}:{seconds % 60:00}";
            levelLabel.color = seconds <= 15 ? Palette.Danger : Palette.Text;
        }

        void EndlessHud()
        {
            ShowWallet(MetaService.RunCoins(score, runTips));
            // The wallet draws its own plate; the campaign plate stays hidden in Endless / Shift.
            if (movesPlate != null) movesPlate.color = walletIcon != null ? Color.clear : Color.white;
            if (forecast != null)
                for (int i = 0; i < forecast.Length; i++) if (forecast[i] != null) forecast[i].gameObject.SetActive(false);
            if (coinIcon != null) coinIcon.SetActive(true);
            if (stepsIcon != null) stepsIcon.SetActive(false);
            if (comboLabel != null)
            {
                comboLabel.gameObject.SetActive(true);
                int best = timedShift ? App.Save.shiftBest : App.Save.endlessBest;
                comboLabel.text = combo >= 2 ? Strings.ComboLabel(ComboMultiplier()) : Strings.BestLabel(MetaService.RunCoins(best));
            }
            if (bestPill != null) bestPill.color = combo >= 2 ? Palette.Accent : Palette.Text;
        }

        void ShowWallet(int coins)
        {
            if (serviceCoinsLabel == null) return;
            if (walletIcon != null && float.IsNaN(walletTilt)) walletTilt = walletIcon.localEulerAngles.z;
            if (coins == walletTarget) return;
            bool rise = walletShown >= 0 && coins > walletShown && isActiveAndEnabled;
            walletTarget = coins;
            if (walletMotion != null) { StopCoroutine(walletMotion); walletMotion = null; }
            if (!rise)
            {
                walletShown = coins;
                serviceCoinsLabel.text = coins.ToString();
                serviceCoinsLabel.rectTransform.localScale = Vector3.one;
                if (walletIcon != null) walletIcon.localEulerAngles = new Vector3(0f, 0f, walletTilt);
                return;
            }
            walletMotion = StartCoroutine(WalletRise(walletShown, coins));
        }

        // Coins count up, the number hops and the banknotes wiggle.
        IEnumerator WalletRise(int from, int to)
        {
            var label = serviceCoinsLabel.rectTransform;
            const float duration = 0.5f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                walletShown = Mathf.RoundToInt(Mathf.Lerp(from, to, Tweens.OutQuad(u)));
                serviceCoinsLabel.text = walletShown.ToString();
                label.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(u * Mathf.PI));
                if (walletIcon != null)
                {
                    walletIcon.localEulerAngles = new Vector3(0f, 0f, walletTilt + 9f * Mathf.Sin(u * Mathf.PI * 3f) * (1f - u));
                    walletIcon.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(u * Mathf.PI));
                }
                yield return null;
            }
            walletShown = to;
            serviceCoinsLabel.text = to.ToString();
            label.localScale = Vector3.one;
            if (walletIcon != null)
            {
                walletIcon.localEulerAngles = new Vector3(0f, 0f, walletTilt);
                walletIcon.localScale = Vector3.one;
            }
            walletMotion = null;
        }

        float ComboMultiplier() { return Mathf.Min(3f, 1f + 0.5f * Mathf.Max(0, combo - 1)); }

        void EndlessPenalty()
        {
            score = Mathf.Max(0, score - Penalty);
            RefreshAll();
        }

        void PenalizeShift(string reason)
        {
            int previous = MetaService.RunCoins(score);
            EndlessPenalty();
            int deducted = previous - MetaService.RunCoins(score);
            ShellToast(deducted > 0 ? $"{reason}  −{deducted}" : reason);
        }

        void RestockShiftJugs()
        {
            var needs = new List<char[]>();
            for (int i = 0; i < board.Recipe.Length; i++) needs.Add(Remaining(i));
            var layout = Arrange(needs, null, -1, 0);
            board.Jugs.Clear();
            foreach (var codes in layout)
            {
                var jug = new List<Portion>();
                for (int i = 0; i < codes.Count; i++)
                    jug.Add(new Portion { Code = codes[i], Id = board.NextId++, Revealed = !board.HiddenLayers || i == codes.Count - 1 });
                board.Jugs.Add(jug);
            }

            selected = -1;
            hint = null;
            history.Clear();
            LayoutJugs();
            RefreshAll();
            ShellToast(Strings.ShiftJugsRestocked);
        }

        void EndlessFinishTurn()
        {
            if (board.OrderFailed()) { EndlessOver(Strings.WrongDrink); return; }
            if (refilling) return;
            if (!board.HasAnyMove()) Deadlock();
        }

        // ---------- serving ----------

        bool serveBusy;

        IEnumerator EndlessServe(int cup)
        {
            refilling = true;
            float frac = Mathf.Clamp01(patience[cup] / Mathf.Max(0.01f, patienceMax[cup]));
            int zone = frac > 2f / 3f ? 3 : frac > 1f / 3f ? 2 : 1;
            if (zone == 3) combo++; else combo = 0;
            int gain = Mathf.RoundToInt(LayerPoints * board.Recipe[cup].Length * zone * ComboMultiplier());
            int previousCoins = MetaService.RunCoins(score);
            score += gain;
            servedCount++;
            int guest = faces[cup];
            servedByGuest.TryGetValue(guest, out int timesServed);
            servedByGuest[guest] = timesServed + 1;
            App.Save.drinksServed++;
            App.Save.layersPoured += board.Recipe[cup].Length;
            SaveService.AddDrink(App.Save, board.DrinkIds[cup]);
            int tip = MetaService.RecordService(guest, board.DrinkIds[cup], zone);
            runTips += tip;
            FloatScore(cup, MetaService.RunCoins(score) - previousCoins, tip);
            if (combo >= 2) ShellToast(Strings.ComboLabel(ComboMultiplier()));
            RefreshAll();
            yield return new WaitForSecondsRealtime(1.1f);
            while (active && serveBusy) yield return null;
            if (!active || !endless) { refilling = false; yield break; }
            serveBusy = true;
            while (lockedJugs.Count > 0 || lockedCups.Count > 0) yield return null;

            int want = GuestsFor(DifficultyServed);
            var others = new List<string>();
            for (int i = 0; i < board.DrinkIds.Length; i++) if (i != cup) others.Add(board.DrinkIds[i]);
            string nextId = PickDrink(others);
            string extraId = null;
            if (want > board.Recipe.Length) { others.Add(nextId); extraId = PickDrink(others); }

            // Work out where the new ingredients go, off the main thread (the solver checks it is winnable).
            var needs = new List<char[]>();
            var keep = new List<List<Portion>>();
            foreach (var j in board.Jugs) keep.Add(j);
            for (int i = 0; i < board.Recipe.Length; i++)
            {
                var r = i == cup ? App.Catalog.Recipes[nextId] : Remaining(i);
                needs.Add(r);
            }
            if (extraId != null) needs.Add(App.Catalog.Recipes[extraId]);
            var added = new List<char[]>();
            added.Add(App.Catalog.Recipes[nextId]);
            if (extraId != null) added.Add(App.Catalog.Recipes[extraId]);
            // New ingredients only go into EMPTY jugs (or brand-new jugs). Jugs that hold something
            // are never touched. The plan is made off the main thread and re-checked before applying,
            // in case the player poured something meanwhile.
            bool hidden = HiddenFor(DifficultyServed);
            Dictionary<int, List<char>> plan = null;
            for (int tries = 0; tries < 3 && plan == null; tries++)
            {
                var snapshot = SnapshotJugs(false);
                var needsNow = new List<char[]>();
                for (int i = 0; i < needs.Count; i++)
                    needsNow.Add(i == cup || i >= board.Recipe.Length ? needs[i] : Remaining(i));
                Dictionary<int, List<char>> candidate = null;
                var task = System.Threading.Tasks.Task.Run(() => { candidate = PlanRefill(snapshot, needsNow, added, hidden); });
                while (active && !task.IsCompleted) yield return null;
                while (active && (lockedJugs.Count > 0 || lockedCups.Count > 0)) yield return null;
                if (!active) yield break;
                if (task.IsFaulted || candidate == null) continue;
                bool stillEmpty = true;
                foreach (var pair in candidate)
                    if (pair.Key < board.Jugs.Count && board.Jugs[pair.Key].Count > 0) stillEmpty = false;
                if (stillEmpty) plan = candidate;
            }
            if (plan == null) plan = SafePlan(SnapshotJugs(false), added);
            board.HiddenLayers = hidden;
            int jugsBefore = board.Jugs.Count;
            foreach (var pair in plan)
            {
                while (board.Jugs.Count <= pair.Key) board.Jugs.Add(new List<Portion>());
                var stack = board.Jugs[pair.Key];
                for (int k = 0; k < pair.Value.Count; k++)
                    stack.Add(new Portion { Code = pair.Value[k], Id = board.NextId++, Revealed = !hidden });
                if (stack.Count > 0) stack[stack.Count - 1].Revealed = true;
            }
            bool jugsChanged = board.Jugs.Count != jugsBefore;
            int count = needs.Count;
            var recipe = new char[count][];
            var ids = new string[count];
            var filled = new int[count];
            var poured = new char[count][];
            for (int i = 0; i < count; i++)
            {
                bool fresh = i == cup || i >= board.Recipe.Length;
                recipe[i] = i == cup ? App.Catalog.Recipes[nextId] : i >= board.Recipe.Length ? App.Catalog.Recipes[extraId] : board.Recipe[i];
                ids[i] = i == cup ? nextId : i >= board.Recipe.Length ? extraId : board.DrinkIds[i];
                filled[i] = fresh ? 0 : board.Filled[i];
                poured[i] = fresh ? new char[recipe[i].Length] : (char[])board.Poured[i].Clone();
            }
            bool grow = count > board.Recipe.Length;
            board.Recipe = recipe;
            board.DrinkIds = ids;
            board.Filled = filled;
            board.Poured = poured;
            history.Clear();
            hint = null;

            if (grow)
            {
                var oldPatience = patience;
                var oldMax = patienceMax;
                var oldFaces = faces;
                // Remember where everyone stood so the table can rearrange smoothly instead of jumping.
                var oldCards = new Placement[count];
                var oldCups = new Placement[count];
                for (int i = 0; i < count && i < guests.Length; i++)
                {
                    if (i == cup || guests[i] == null || cups[i] == null) continue;
                    oldCards[i] = Placement.Of(guests[i].Root);
                    oldCups[i] = Placement.Of(cups[i].Root);
                }
                var oldJugs = JugPlacements();
                // The served guest walks away instead of vanishing.
                if (cup >= 0 && cup < guests.Length && guests[cup] != null && cups[cup] != null)
                {
                    Vector2 away = ExitDirection(PickGuestSlots(guests.Length)[cup]);
                    var leavingCard = guests[cup].Root;
                    var leavingCup = cups[cup].Root;
                    leavingCard.SetParent(transform, true);
                    leavingCup.SetParent(transform, true);
                    StartCoroutine(FlyOut(leavingCard, away, 0f));
                    StartCoroutine(FlyOut(leavingCup, away, 0.05f));
                }
                BuildPeople();
                patience = new float[count];
                patienceMax = new float[count];
                faces = new int[count];
                for (int i = 0; i < count; i++)
                {
                    bool retained = i < oldFaces.Length && i != cup;
                    faces[i] = retained ? oldFaces[i] : -1;
                    if (!retained) continue;
                    patience[i] = oldPatience[i];
                    patienceMax[i] = oldMax[i];
                }
                for (int i = 0; i < count; i++)
                {
                    if (faces[i] >= 0) continue;
                    faces[i] = FreeFace(i, i == cup ? oldFaces[cup] : -1);
                    ResetPatience(i);
                }
                for (int i = 0; i < count; i++) guests[i].Present(faces[i], board.DrinkIds[i], board.Recipe[i], i * 0.4f);
                Canvas.ForceUpdateCanvases();
                var newSlots = PickGuestSlots(count);
                for (int i = 0; i < count; i++)
                {
                    if (oldCards[i].Valid)
                    {
                        StartCoroutine(SlideFrom(guests[i].Root, oldCards[i], 0f));
                        StartCoroutine(SlideFrom(cups[i].Root, oldCups[i], 0.04f));
                    }
                    else
                    {
                        Vector2 from = ExitDirection(newSlots[i]);
                        StartCoroutine(FlyIn(guests[i].Root, from, 0.3f));
                        StartCoroutine(FlyIn(cups[i].Root, from, 0.37f));
                    }
                }
                AnimateJugs(oldJugs);
            }
            else
            {
                if (jugsChanged)
                {
                    var oldJugs = JugPlacements();
                    LayoutJugs();
                    Canvas.ForceUpdateCanvases();
                    AnimateJugs(oldJugs);
                }
                int leaving = faces[cup];
                faces[cup] = FreeFace(cup, leaving);
                SpawnGuest(cup);
                ResetPatience(cup);
            }
            serveBusy = false;
            refilling = false;
            for (int i = 0; i < board.Recipe.Length; i++) if (board.CupDone(i)) refilling = true;
            RefreshAll();
            if (!refilling && !board.HasAnyMove()) Deadlock();
        }

        char[] Remaining(int cup)
        {
            int f = Mathf.Clamp(board.Filled[cup], 0, board.Recipe[cup].Length);
            var rest = new char[board.Recipe[cup].Length - f];
            for (int k = 0; k < rest.Length; k++) rest[k] = board.Recipe[cup][f + k];
            return rest;
        }

        // Never two of the same guest on screen, and not someone who just left.
        readonly List<int> recentFaces = new List<int>();

        int FreeFace(int slot, int leaving)
        {
            var used = new HashSet<int>();
            for (int i = 0; i < faces.Length; i++) if (i != slot && faces[i] >= 0) used.Add(faces[i]);
            if (leaving >= 0) used.Add(leaving);
            var free = new List<int>();
            var open = MetaService.UnlockedGuests();
            foreach (int f in open) if (!used.Contains(f) && !recentFaces.Contains(f)) free.Add(f);
            if (free.Count == 0) foreach (int f in open) if (!used.Contains(f)) free.Add(f);
            int pick = free.Count > 0 ? free[rng.Next(free.Count)] : open[rng.Next(open.Count)];
            recentFaces.Add(pick);
            while (recentFaces.Count > 3) recentFaces.RemoveAt(0);
            return pick;
        }

        void SpawnGuest(int i)
        {
            var slots = PickGuestSlots(cups.Length);
            var slot = slots[i];
            Vector2 dir = ExitDirection(slot);
            if (guests[i] != null) StartCoroutine(FlyOut(guests[i].Root, dir, 0f));
            if (cups[i] != null) StartCoroutine(FlyOut(cups[i].Root, dir, 0.05f));
            var card = Instantiate(guestPrefab, CardMountFor(slot));
            int captured = i;
            card.Present(faces[i], board.DrinkIds[i], board.Recipe[i], 0f);
            card.Tap = () => OnCup(captured);
            guests[i] = card;
            var prefab = board.Recipe[i].Length >= 5 && xlCupPrefab != null ? xlCupPrefab : cupPrefab;
            var cupWidget = Instantiate(prefab, slot);
            cupWidget.Index = i;
            cupWidget.Home = cupWidget.Root.anchoredPosition;
            cupWidget.OnTap = widget => OnCup(widget.Index);
            cups[i] = cupWidget;
            StartCoroutine(FlyIn(card.Root, dir, 0.25f));
            StartCoroutine(FlyIn(cupWidget.Root, dir, 0.32f));
        }

        // Left guests leave to the left, right ones to the right, the middle one goes up.
        Vector2 ExitDirection(RectTransform slot)
        {
            var screen = (RectTransform)transform;
            Vector3 local = screen.InverseTransformPoint(slot.position);
            float x = local.x - screen.rect.center.x;
            if (Mathf.Abs(x) < screen.rect.width * 0.12f) return Vector2.up;
            return x < 0f ? Vector2.left : Vector2.right;
        }

        float FlyDistance { get { return ((RectTransform)transform).rect.width * 0.85f; } }

        IEnumerator FlyOut(RectTransform rt, Vector2 dir, float delay)
        {
            if (rt == null) yield break;
            var go = rt.gameObject;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            Vector2 from = rt.anchoredPosition;
            Vector2 to = from + dir * FlyDistance;
            float spin = dir == Vector2.up ? 0f : -dir.x * 18f;
            float t = 0f;
            while (t < 0.38f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.38f);
                float e = u * u;
                rt.anchoredPosition = Vector2.Lerp(from, to, e) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 40f);
                rt.localEulerAngles = new Vector3(0f, 0f, spin * e);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        struct Placement
        {
            public bool Valid;
            public Vector3 Position;
            public float Scale;

            public static Placement Of(RectTransform rt)
            {
                return new Placement { Valid = rt != null, Position = rt != null ? rt.position : Vector3.zero, Scale = rt != null ? rt.lossyScale.x : 1f };
            }
        }

        Placement[] JugPlacements()
        {
            var list = new Placement[jugs != null ? jugs.Length : 0];
            for (int i = 0; i < list.Length; i++) if (jugs[i] != null) list[i] = Placement.Of(jugs[i].Root);
            return list;
        }

        // Jugs that existed glide to their new spots, new ones pop in.
        void AnimateJugs(Placement[] before)
        {
            if (jugs == null) return;
            for (int i = 0; i < jugs.Length; i++)
            {
                if (jugs[i] == null) continue;
                if (i < before.Length && before[i].Valid) StartCoroutine(SlideFrom(jugs[i].Root, before[i], 0.02f * i));
                else StartCoroutine(PopIn(jugs[i].Root, 0.25f + 0.05f * i));
            }
        }

        // Moves a freshly placed widget from where its predecessor stood to its own home.
        IEnumerator SlideFrom(RectTransform rt, Placement from, float delay)
        {
            if (rt == null) yield break;
            Vector2 home = rt.anchoredPosition;
            Vector3 baseScale = rt.localScale;
            float ratio = rt.lossyScale.x > 0.0001f ? from.Scale / rt.lossyScale.x : 1f;
            rt.position = from.Position;
            Vector2 start = rt.anchoredPosition;
            rt.localScale = baseScale * ratio;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            const float duration = 0.45f;
            float t = 0f;
            while (t < duration && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                rt.anchoredPosition = Vector2.LerpUnclamped(start, home, e);
                rt.localScale = baseScale * Mathf.Lerp(ratio, 1f, e);
                yield return null;
            }
            if (rt != null) { rt.anchoredPosition = home; rt.localScale = baseScale; }
        }

        IEnumerator PopIn(RectTransform rt, float delay)
        {
            if (rt == null) yield break;
            Vector3 baseScale = rt.localScale;
            rt.localScale = Vector3.zero;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            float t = 0f;
            while (t < 0.35f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = baseScale * Tweens.OutBack(Mathf.Clamp01(t / 0.35f));
                yield return null;
            }
            if (rt != null) rt.localScale = baseScale;
        }

        IEnumerator FlyIn(RectTransform rt, Vector2 dir, float delay)
        {
            if (rt == null) yield break;
            Vector2 home = rt.anchoredPosition;
            Vector2 from = home + dir * FlyDistance;
            float spin = dir == Vector2.up ? 0f : dir.x * 14f;
            rt.anchoredPosition = from;
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            float t = 0f;
            while (t < 0.45f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.45f);
                float e = Tweens.OutBack(u);
                rt.anchoredPosition = Vector2.LerpUnclamped(from, home, e);
                rt.localEulerAngles = new Vector3(0f, 0f, spin * (1f - u));
                yield return null;
            }
            if (rt != null) { rt.anchoredPosition = home; rt.localEulerAngles = Vector3.zero; }
        }

        void FloatScore(int cup, int gain, int tip)
        {
            if (coinFlyout == null || cup >= guests.Length || guests[cup] == null) return;
            Vector3 position = guests[cup].Root.position;
            if (gain > 0) Instantiate(coinFlyout, transform).Show(position, gain, Palette.Caramel);
            if (tip > 0)
                Instantiate(coinFlyout, transform).Show(position + transform.TransformVector(Vector3.right * 55f), tip, Palette.Caramel, 0.15f);
        }

        // ---------- game over ----------

        void EndlessOver(string reason, bool timeExpired = false)
        {
            if (!active || (timedShift && !timeExpired)) return;
            serviceEndReason = reason;
            AudioManager.I.SlowMusicOnLoss();
            if (!timedShift) AudioManager.I.Play(Synth.Lose);
            FinishService(ShowRunSummary);
        }

        internal void FinishService(Action complete)
        {
            if (serviceClaimed) { complete(); return; }
            active = false;
            busy = true;
            serviceClaimed = true;
            ShellHide();
            previousServiceBest = timedShift ? App.Save.shiftBest : App.Save.endlessBest;
            var cards = MetaService.CompleteService(timedShift, score, runTips, servedCount, servedByGuest, out serviceRecord);
            if (cards.Count > 0 && PresentCards != null) PresentCards(cards, complete);
            else complete();
        }

        void ShowRunSummary()
        {
            Popup.PendingArt = timedShift ? null : Sprites.LoseSpill;
            string body = serviceEndReason;
            if (timedShift) body += "\n" + Strings.ShiftOrdersServed(servedCount);
            body += "\n" + (serviceRecord ? Strings.NewRecord : Strings.BestLabel(MetaService.RunCoins(previousServiceBest)));
            PresentRunReward?.Invoke(MetaService.RunCoins(score, runTips));
            ShellPopup(Strings.ShiftOver, body, () => { if (RequestMenu != null) RequestMenu(); },
                new PopupButton { Label = Strings.TryAgain, Primary = true, Handler = RestartNow },
                new PopupButton { Label = Strings.MainMenu, Primary = false, Handler = () => { ShellHide(); if (RequestMenu != null) RequestMenu(); } });
        }

        // ---------- generator ----------

        static string Codes(List<char> jug) { return new string(jug.ToArray()); }

        List<List<char>> SnapshotJugs(bool pad = true)
        {
            var list = new List<List<char>>();
            foreach (var j in board.Jugs)
            {
                var l = new List<char>();
                // Lowercase preserves hidden layers in the background solver snapshot.
                foreach (var p in j) l.Add(p.Revealed ? p.Code : char.ToLowerInvariant(p.Code));
                list.Add(l);
            }
            if (pad) while (list.Count < EndlessJugCount) list.Add(new List<char>());
            return list;
        }

        List<List<Portion>> ToPortions(List<List<char>> jugs, List<List<char>> before, bool hidden)
        {
            var result = new List<List<Portion>>();
            for (int j = 0; j < jugs.Count; j++)
            {
                var stack = new List<Portion>();
                for (int k = 0; k < jugs[j].Count; k++)
                {
                    bool old = before != null && j < before.Count && k < before[j].Count && before[j][k] == jugs[j][k]
                        && j < board.Jugs.Count && k < board.Jugs[j].Count;
                    var portion = old ? board.Jugs[j][k] : new Portion { Code = jugs[j][k], Id = board.NextId++, Revealed = !hidden };
                    if (!old && !hidden) portion.Revealed = true;
                    stack.Add(portion);
                }
                if (stack.Count > 0) stack[stack.Count - 1].Revealed = true;
                result.Add(stack);
            }
            return result;
        }

        // Keep current jugs, drop the new recipes' layers on top of random jugs; must stay solvable.
        List<List<char>> Refill(List<List<char>> current, List<char[]> needs, List<char[]> added)
        {
            var random = new System.Random(rng.Next());
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var jugs = new List<List<char>>();
                foreach (var j in current) jugs.Add(new List<char>(j));
                bool ok = true;
                foreach (var r in added)
                {
                    for (int k = r.Length - 1; k >= 0 && ok; k--)
                    {
                        var open = new List<int>();
                        for (int j = 0; j < jugs.Count; j++) if (jugs[j].Count < EndlessCapacity) open.Add(j);
                        if (open.Count == 0) { ok = false; break; }
                        jugs[open[random.Next(open.Count)]].Add(r[k]);
                    }
                }
                if (ok && Solvable(jugs, needs)) return jugs;
            }
            return Arrange(needs, null, -1, 30);
        }

        const int MaxJugs = 7;

        // Random placement of the new layers into empty / new jugs, checked with the solver.
        Dictionary<int, List<char>> PlanRefill(List<List<char>> current, List<char[]> needs, List<char[]> added, bool hidden)
        {
            var random = new System.Random(rng.Next());
            int total = 0;
            foreach (var r in added) total += r.Length;
            var empties = new List<int>();
            for (int j = 0; j < current.Count; j++) if (current[j].Count == 0) empties.Add(j);
            for (int extra = 0; extra <= 2; extra++)
            {
                var slots = new List<int>(empties);
                for (int e = 0; e < extra && current.Count + e < MaxJugs; e++) slots.Add(current.Count + e);
                if (slots.Count * EndlessCapacity < total) continue;
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    var plan = new Dictionary<int, List<char>>();
                    var bag = new List<char>();
                    foreach (var r in added) bag.AddRange(r);
                    for (int i = bag.Count - 1; i > 0; i--) { int x = random.Next(i + 1); var t = bag[i]; bag[i] = bag[x]; bag[x] = t; }
                    // use only some of the free jugs, so there is still room to shuffle things around
                    int use = Mathf.Max((total + EndlessCapacity - 1) / EndlessCapacity, Mathf.Min(slots.Count, 2 + random.Next(2)));
                    use = Mathf.Min(use, slots.Count);
                    var chosen = new List<int>(slots);
                    for (int i = chosen.Count - 1; i > 0; i--) { int x = random.Next(i + 1); var t = chosen[i]; chosen[i] = chosen[x]; chosen[x] = t; }
                    chosen = chosen.GetRange(0, use);
                    bool ok = true;
                    foreach (var c in bag)
                    {
                        var open = new List<int>();
                        foreach (var j in chosen) if (!plan.ContainsKey(j) || plan[j].Count < EndlessCapacity) open.Add(j);
                        if (open.Count == 0) { ok = false; break; }
                        int pick = open[random.Next(open.Count)];
                        if (!plan.ContainsKey(pick)) plan[pick] = new List<char>();
                        plan[pick].Add(c);
                    }
                    if (!ok) continue;
                    var test = new List<List<char>>();
                    foreach (var j in current) test.Add(new List<char>(j));
                    foreach (var pair in plan)
                    {
                        while (test.Count <= pair.Key) test.Add(new List<char>());
                        for (int k = 0; k < pair.Value.Count; k++)
                        {
                            char code = pair.Value[k];
                            test[pair.Key].Add(hidden && k < pair.Value.Count - 1 ? char.ToLowerInvariant(code) : code);
                        }
                    }
                    foreach (var j in slots) while (test.Count <= j) test.Add(new List<char>());
                    if (Solvable(test, needs)) return plan;
                }
            }
            return null;
        }

        // Always works: each new order in its own empty/new jug(s), first layer on top.
        Dictionary<int, List<char>> SafePlan(List<List<char>> current, List<char[]> added)
        {
            var plan = new Dictionary<int, List<char>>();
            var free = new List<int>();
            for (int j = 0; j < current.Count; j++) if (current[j].Count == 0) free.Add(j);
            int next = current.Count;
            foreach (var r in added)
            {
                for (int start = 0; start < r.Length; start += EndlessCapacity)
                {
                    int jug;
                    if (free.Count > 0) { jug = free[0]; free.RemoveAt(0); }
                    else jug = next++;
                    var list = new List<char>();
                    int end = Mathf.Min(r.Length, start + EndlessCapacity);
                    for (int k = end - 1; k >= start; k--) list.Add(r[k]);
                    plan[jug] = list;
                }
            }
            return plan;
        }

        // Fresh layout for all needs: random shuffles first, then a guaranteed one-jug-per-order fallback.
        List<List<char>> Arrange(List<char[]> needs, object unused, int unusedIndex, int attempts)
        {
            var random = new System.Random(rng.Next());
            var all = new List<char>();
            foreach (var r in needs) all.AddRange(r);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                var jugs = new List<List<char>>();
                for (int j = 0; j < EndlessJugCount; j++) jugs.Add(new List<char>());
                var bag = new List<char>(all);
                for (int i = bag.Count - 1; i > 0; i--) { int s = random.Next(i + 1); var t = bag[i]; bag[i] = bag[s]; bag[s] = t; }
                bool ok = true;
                foreach (var c in bag)
                {
                    var open = new List<int>();
                    for (int j = 0; j < jugs.Count - 1; j++) if (jugs[j].Count < EndlessCapacity) open.Add(j);
                    if (open.Count == 0) { ok = false; break; }
                    jugs[open[random.Next(open.Count)]].Add(c);
                }
                if (ok && Solvable(jugs, needs)) return jugs;
            }
            var safe = new List<List<char>>();
            foreach (var r in needs)
            {
                // first layers on top of the first jug, the rest in the next one
                for (int start = 0; start < r.Length; start += EndlessCapacity)
                {
                    var jug = new List<char>();
                    int end = Mathf.Min(r.Length, start + EndlessCapacity);
                    for (int k = end - 1; k >= start; k--) jug.Add(r[k]);
                    safe.Add(jug);
                }
            }
            while (safe.Count < EndlessJugCount) safe.Add(new List<char>());
            return safe;
        }

        static bool Solvable(List<List<char>> jugs, List<char[]> needs)
        {
            var b = new BoardState();
            b.Capacity = EndlessCapacity;
            b.Recipe = needs.ToArray();
            b.Filled = new int[needs.Count];
            b.DrinkIds = new string[needs.Count];
            b.Poured = new char[needs.Count][];
            for (int i = 0; i < needs.Count; i++) b.Poured[i] = new char[needs[i].Length];
            b.MoveLimit = 99999;
            foreach (var j in jugs)
            {
                var stack = new List<Portion>();
                foreach (var c in j)
                    stack.Add(new Portion { Code = char.ToUpperInvariant(c), Revealed = !char.IsLower(c) });
                b.Jugs.Add(stack);
            }
            bool any = false;
            foreach (var r in needs) if (r.Length > 0) any = true;
            if (!any) return true;
            PourMove move;
            return Solver.TryBestMove(b, out move);
        }
    }
}
