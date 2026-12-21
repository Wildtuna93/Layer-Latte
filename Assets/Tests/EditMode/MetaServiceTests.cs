using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace LayerLatte
{
    public sealed class MetaServiceTests
    {
        const long Now = 1_800_000_000;

        [Test]
        public void LegacySaveRetainsStarsAndStartsWithFullEnergy()
        {
            var save = new SaveData();
            save.stars[0] = 3;
            save.stars[1] = 3;
            save.stars[2] = 2;
            save.coins = 0;
            MetaService.Prepare(save, Now);
            Assert.AreEqual(8, SaveService.TotalStars(save));
            Assert.AreEqual(8, save.guestsSeenStars);
            Assert.AreEqual(60, save.energy);
            Assert.AreEqual(12, save.guests.Count);
        }

        [Test]
        public void EnergyUsesWholePeriodsAndResetsAfterClockRollback()
        {
            var save = Fresh();
            save.energy = 55;
            Assert.IsFalse(MetaService.UpdateEnergy(save, Now + 179));
            Assert.IsTrue(MetaService.UpdateEnergy(save, Now + 365));
            Assert.AreEqual(57, save.energy);
            Assert.AreEqual(Now + 360, save.energyStamp);
            MetaService.UpdateEnergy(save, Now + 100);
            Assert.AreEqual(57, save.energy);
            Assert.AreEqual(Now + 100, save.energyStamp);
            MetaService.UpdateEnergy(save, Now + 900);
            Assert.AreEqual(60, save.energy);
            Assert.AreEqual(Now + 900, save.energyStamp);
        }

        [Test]
        public void LevelRewardsCreditOnlyNewStarsOrTheReplayAmount()
        {
            var save = Fresh();
            var level = new LevelDef { Id = 1, Drinks = new[] { "latte" } };
            var guests = new[] { 0 };
            Assert.AreEqual(20, MetaService.ApplyLevelReward(save, level, 0, 1, guests).Coins);
            Assert.AreEqual(70, MetaService.ApplyLevelReward(save, level, 1, 3, guests).Coins);
            Assert.AreEqual(5, MetaService.ApplyLevelReward(save, level, 3, 3, guests).Coins);
            Assert.AreEqual(95, save.coins);
            Assert.AreEqual(95, save.coinsEarnedTotal);
            Assert.AreEqual(32, save.guests[0].fp);
            Assert.AreEqual(3, save.stars[0]);
        }

        [Test]
        public void FriendshipPayoutsCannotRecurAfterAPenalty()
        {
            var save = Fresh();
            Assert.AreEqual(2, MetaService.ApplyFriendship(save, 0, 130, out _));
            Assert.AreEqual(3, save.beans);
            Assert.AreEqual(-1, MetaService.ApplyFriendship(save, 0, -100, out _));
            Assert.AreEqual(120, save.guests[0].fp);
            Assert.AreEqual(-1, MetaService.ApplyFriendship(save, 0, 10, out _));
            Assert.AreEqual(3, save.beans);
        }

        [Test]
        public void CardCompletesASetAndNextRollPaysForDuplicate()
        {
            var save = Fresh();
            for (int i = 0; i < 6; i++) save.guests[i].cards = i == 0 ? 7 : 15;
            var served = new Dictionary<int, int> { { 0, 5 } };
            Assert.IsEmpty(MetaService.RollCards(save, 4, served, new Random(11)));
            var cards = MetaService.RollCards(save, 12, served, new Random(11));
            Assert.AreEqual(2, cards.Count);
            Assert.AreEqual(0, cards[0].Guest);
            Assert.AreEqual(3, cards[0].Item);
            Assert.IsTrue(cards[0].SetComplete);
            Assert.IsTrue(cards[1].Duplicate);
            Assert.AreEqual(10, save.beans);
            Assert.AreEqual(15, save.coins);
            Assert.AreEqual(20, save.guests[0].fp);
            Assert.AreEqual(1, save.cardsFoundTotal);
        }

        [TestCase(true, 4, 0)]
        [TestCase(true, 12, 1)]
        [TestCase(true, 21, 1)]
        [TestCase(false, 21, 3)]
        public void ServiceAppliesCardLimitBeforeUpdatingCollection(bool timed, int served, int expected)
        {
            var save = Fresh();
            var cards = MetaService.CompleteService(save, timed, 320, 3, served,
                new Dictionary<int, int> { { 0, served } }, new Random(11), out bool record);
            Assert.AreEqual(expected, cards.Count);
            Assert.AreEqual(expected, save.cardsFoundTotal);
            Assert.AreEqual(35, save.coins);
            Assert.IsTrue(record);
        }

        static SaveData Fresh()
        {
            var save = new SaveData();
            MetaService.Prepare(save, Now);
            return save;
        }
    }
}
