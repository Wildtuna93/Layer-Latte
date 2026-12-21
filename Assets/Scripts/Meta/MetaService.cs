using System;
using System.Collections.Generic;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("LayerLatte.Tests")]

namespace LayerLatte
{
    public static class MetaService
    {
        static readonly Random random = new Random();
        static MetaData data;

        public static MetaData Data => data ?? (data = MetaData.Load());
        public static Balance Balance => Data.Balance;
        public static Action<int, int> FriendshipRaised;
        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        internal static void Prepare(SaveData save, long now)
        {
            if (save.energyStamp <= 0)
            {
                save.energy = Balance.EnergyMax;
                save.energyStamp = now;
                save.guestsSeenStars = SaveService.TotalStars(save);
            }

            var ordered = new List<GuestSave>(Data.Guests.Length);
            foreach (var definition in Data.Guests)
            {
                var guest = save.guests?.Find(g => g != null && g.id == definition.Id)
                    ?? new GuestSave { id = definition.Id };
                guest.level = Math.Min(Data.Friendship.Length - 1, Math.Max(0, guest.level));
                guest.fp = Math.Max(Data.Friendship[guest.level].Fp, guest.fp);
                guest.cards &= (1 << definition.Items.Length) - 1;
                ordered.Add(guest);
            }
            save.guests = ordered;
            UpdateEnergy(save, now);
        }

        internal static bool UpdateEnergy(SaveData save, long now)
        {
            int before = save.energy;
            save.energy = Math.Min(Balance.EnergyMax, Math.Max(0, save.energy));
            if (save.energy >= Balance.EnergyMax || save.energyStamp <= 0 || now < save.energyStamp)
            {
                bool resetClock = save.energy < Balance.EnergyMax && save.energyStamp != now;
                save.energyStamp = now;
                return resetClock || before != save.energy;
            }
            long gained = (now - save.energyStamp) / Balance.EnergyRegenSeconds;
            if (gained == 0) return before != save.energy;
            save.energy = (int)Math.Min(Balance.EnergyMax, save.energy + gained);
            save.energyStamp = save.energy == Balance.EnergyMax ? now : save.energyStamp + gained * Balance.EnergyRegenSeconds;
            return true;
        }

        public static void Initialize(SaveData save) => Prepare(save, Now);

        public static void TickEnergy()
        {
            if (UpdateEnergy(App.Save, Now)) App.Persist();
        }

        public static int SecondsToNextEnergy()
        {
            long now = Now;
            var save = App.Save;
            if (save.energy >= Balance.EnergyMax) return 0;
            return (int)Math.Max(0, Balance.EnergyRegenSeconds - Math.Max(0, now - save.energyStamp));
        }

        public static string EnergyTime() { int s = SecondsToNextEnergy(); return $"{s / 60}:{s % 60:00}"; }

        public static int EnergyForLevel(int level) =>
            level <= Balance.EnergyFreeUpToLevel ? 0 : Balance.EnergyLevelLoss;

        internal static int EnergyForService(ServiceMode mode) =>
            mode == ServiceMode.Shift ? Balance.EnergyShift : Balance.EnergyEndless;

        public static bool CanAfford(int energy)
        {
            TickEnergy();
            return App.Save.energy >= energy;
        }

        public static bool TrySpendEnergy(int amount)
        {
            if (!CanAfford(amount)) return false;
            if (amount > 0)
            {
                App.Save.energy -= amount;
                App.Persist();
            }
            return true;
        }

        public static int ChargeLevelLoss(int level)
        {
            TickEnergy();
            int amount = Math.Min(App.Save.energy, EnergyForLevel(level));
            TrySpendEnergy(amount);
            return amount;
        }

        static void CreditCoins(SaveData save, int amount)
        {
            save.coins += amount;
            save.coinsEarnedTotal += amount;
        }

        public static void AddCoins(int amount, string reason)
        {
            if (amount <= 0) return;
            CreditCoins(App.Save, amount);
            App.Persist();
        }

        public static void AddBeans(int amount)
        {
            if (amount <= 0) return;
            App.Save.beans += amount;
            App.Persist();
        }

        public static GuestSave GuestProgress(int guest) => App.Save.guests[guest];

        internal static float FriendshipProgress(GuestSave guest, out int earned, out int needed)
        {
            var levels = Data.Friendship;
            if (guest.level == levels.Length - 1)
            {
                earned = needed = 0;
                return 1f;
            }

            int start = levels[guest.level].Fp;
            needed = levels[guest.level + 1].Fp - start;
            earned = Math.Min(needed, Math.Max(0, guest.fp - start));
            return earned / (float)needed;
        }

        public static bool IsUnlocked(int guest) =>
            Data.Guests[guest].UnlockStars <= (App.Save == null ? 0 : SaveService.TotalStars(App.Save));

        public static List<int> UnlockedGuests()
        {
            int stars = App.Save == null ? 0 : SaveService.TotalStars(App.Save);
            var open = new List<int>();
            for (int i = 0; i < Data.Guests.Length; i++)
                if (Data.Guests[i].UnlockStars <= stars) open.Add(i);
            return open;
        }

        internal static List<int> NewGuests(int before, int after)
        {
            var result = new List<int>();
            for (int i = 0; i < Data.Guests.Length; i++)
                if (Data.Guests[i].UnlockStars > before && Data.Guests[i].UnlockStars <= after) result.Add(i);
            return result;
        }

        public static bool HasUnseenGuest() =>
            NewGuests(App.Save.guestsSeenStars, SaveService.TotalStars(App.Save)).Count != 0;

        public static void MarkGuestsSeen()
        {
            int stars = SaveService.TotalStars(App.Save);
            if (App.Save.guestsSeenStars == stars) return;
            App.Save.guestsSeenStars = stars;
            App.Persist();
        }

        internal static int ApplyFriendship(SaveData save, int guest, int fp, out int gained)
        {
            var progress = save.guests[guest];
            int oldFp = progress.fp;
            int oldLevel = progress.level;
            progress.fp = Math.Max(Data.Friendship[oldLevel].Fp, oldFp + fp);
            while (progress.level + 1 < Data.Friendship.Length && progress.fp >= Data.Friendship[progress.level + 1].Fp)
            {
                progress.level++;
                save.beans += Data.Friendship[progress.level].Beans;
            }
            gained = progress.fp - oldFp;
            return progress.level > oldLevel ? progress.level : -1;
        }

        public static int AddFriendship(int guest, int fp)
        {
            int level = ApplyFriendship(App.Save, guest, fp, out int gained);
            if (gained != 0 || level >= 0) App.Persist();
            NotifyFriendship(guest, level);
            return level;
        }

        public static void NotifyFriendship(int guest, int level)
        {
            if (level >= 0) FriendshipRaised?.Invoke(guest, level);
        }

        public static int FavoriteFp(int guest, string drink, int fp) =>
            Data.Guests[guest].Favorite == drink ? fp * Balance.FpFavoriteMultiplier : fp;

        public static int TipFor(int guest, string drink) => TipFor(App.Save, guest, drink);

        static int TipFor(SaveData save, int guest, string drink)
        {
            int level = save.guests[guest].level;
            int tip = level >= 3 ? Balance.TipClose : level >= 1 ? Balance.TipRegular : 0;
            return level == Data.Friendship.Length - 1 && Data.Guests[guest].Favorite == drink
                ? tip * Balance.FpFavoriteMultiplier : tip;
        }

        public static float PatienceMultiplier(int guest)
        {
            int level = GuestProgress(guest).level;
            return 1f + (level == Data.Friendship.Length - 1 ? Balance.PatienceBest : level >= 2 ? Balance.PatienceFriend : 0f);
        }

        public static int RecordService(int guest, string drink, int zone)
        {
            var save = App.Save;
            int tip = TipFor(save, guest, drink);
            save.guests[guest].served++;
            int fp = zone == 3 ? Balance.FpServeGreen : zone == 2 ? Balance.FpServeYellow : Balance.FpServeRed;
            int level = ApplyFriendship(save, guest, FavoriteFp(guest, drink, fp), out _);
            App.Persist();
            NotifyFriendship(guest, level);
            return tip;
        }

        public static LevelMetaReward LevelReward(LevelDef level, int oldStars, int newStars, int[] guestIndices)
        {
            var reward = ApplyLevelReward(App.Save, level, oldStars, newStars, guestIndices);
            App.Persist();
            return reward;
        }

        internal static LevelMetaReward ApplyLevelReward(SaveData save, LevelDef level, int oldStars, int newStars, int[] guests)
        {
            int before = SaveService.TotalStars(save);
            save.stars[level.Id - 1] = Math.Max(oldStars, newStars);
            var reward = new LevelMetaReward { NewGuests = NewGuests(before, SaveService.TotalStars(save)) };
            if (newStars <= oldStars) reward.BaseCoins = Balance.CoinsReplay;
            for (int i = oldStars; i < newStars; i++) reward.BaseCoins += Balance.CoinsStarSteps[i];
            for (int slot = 0; slot < guests.Length; slot++)
            {
                int guest = guests[slot];
                string drink = level.Drinks[slot];
                reward.Tips += TipFor(save, guest, drink);
                save.guests[guest].served++;
                int fp = FavoriteFp(guest, drink, oldStars == 0 ? Balance.FpWinFirst : Balance.FpWinReplay);
                int rank = ApplyFriendship(save, guest, fp, out int gained);
                reward.Guests.Add(new GuestReward { Guest = guest, Fp = gained, Level = rank });
            }
            CreditCoins(save, reward.Coins);
            return reward;
        }

        public static int RunCoins(int score, int tips = 0) => score / Balance.CoinRate + tips;

        public static List<CardReward> RollCards(int served, Dictionary<int, int> servedByGuest)
        {
            var cards = RollCards(App.Save, served, servedByGuest, random);
            App.Persist();
            return cards;
        }

        internal static List<CardReward> RollCards(SaveData save, int served, Dictionary<int, int> servedByGuest,
            Random rng, int maxCards = int.MaxValue)
        {
            var cards = new List<CardReward>();
            int stars = SaveService.TotalStars(save);
            foreach (int threshold in Balance.CardsAtServed)
            {
                if (served < threshold || cards.Count >= maxCards) break;
                var candidates = new List<int>();
                var weights = new List<int>();
                int total = 0;
                for (int i = 0; i < Data.Guests.Length; i++)
                {
                    var definition = Data.Guests[i];
                    int all = (1 << definition.Items.Length) - 1;
                    if (definition.UnlockStars > stars || save.guests[i].cards == all) continue;
                    servedByGuest.TryGetValue(i, out int guestServed);
                    total += 1 + guestServed;
                    candidates.Add(i);
                    weights.Add(total);
                }

                if (total == 0)
                {
                    CreditCoins(save, Balance.DuplicateCardCoins);
                    cards.Add(new CardReward { Guest = -1 });
                    continue;
                }

                int roll = rng.Next(total);
                int guest = candidates[weights.FindIndex(w => roll < w)];
                var progress = save.guests[guest];
                var remaining = new List<int>();
                for (int i = 0; i < Data.Guests[guest].Items.Length; i++)
                    if ((progress.cards & (1 << i)) == 0) remaining.Add(i);
                int item = remaining[rng.Next(remaining.Count)];
                progress.cards |= 1 << item;
                save.cardsFoundTotal++;
                int rank = ApplyFriendship(save, guest, Balance.FpCard, out _);
                bool complete = remaining.Count == 1;
                if (complete) save.beans += Balance.SetCompleteBeans;
                cards.Add(new CardReward
                {
                    Guest = guest, Item = item, Owned = CountCards(progress.cards), SetComplete = complete, Level = rank
                });
            }
            return cards;
        }

        internal static List<CardReward> CompleteService(bool timed, int score, int tips, int served,
            Dictionary<int, int> servedByGuest, out bool record)
        {
            var cards = CompleteService(App.Save, timed, score, tips, served, servedByGuest, random, out record);
            App.Persist();
            return cards;
        }

        internal static List<CardReward> CompleteService(SaveData save, bool timed, int score, int tips, int served,
            Dictionary<int, int> servedByGuest, Random rng, out bool record)
        {
            record = score > (timed ? save.shiftBest : save.endlessBest);
            if (timed)
            {
                if (record) save.shiftBest = score;
            }
            else
            {
                if (record) save.endlessBest = score;
                save.endlessGames++;
            }
            CreditCoins(save, RunCoins(score, tips));
            return RollCards(save, served, servedByGuest, rng, timed ? 1 : int.MaxValue);
        }

        public static int CountCards(int bits)
        {
            int n = 0;
            for (int remaining = bits; remaining > 0; remaining >>= 1) n += remaining & 1;
            return n;
        }
    }

    public sealed class LevelMetaReward
    {
        public int BaseCoins, Tips;
        public int Coins => BaseCoins + Tips;
        public List<int> NewGuests;
        public readonly List<GuestReward> Guests = new List<GuestReward>();
    }

    public struct GuestReward
    {
        public int Guest, Fp, Level;
    }

    public struct CardReward
    {
        public int Guest, Item, Owned, Level;
        public bool SetComplete;
        public bool Duplicate => Guest < 0;
    }
}
