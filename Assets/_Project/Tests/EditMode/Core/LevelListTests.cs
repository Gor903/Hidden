using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LevelListTests
    {
        static readonly LevelDef[] Levels = { LevelOne.Def(), LaterLevels.Two(), LaterLevels.Three(), LaterLevels.Four() };

        static LevelList List(string fields, out PlayerSave save)
        {
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|" + fields }, TestEconomy.Def());
            return new LevelList(Levels, save, 3);
        }

        static bool[] Open(LevelList list) => Enumerable.Range(0, list.Count).Select(list.IsOpen).ToArray();

        [Test]
        public void AtFirst_OnlyTheFirstLevelIsOpen_AndCostsNothing()
        {
            LevelList list = List("money=cash:0", out _);
            CollectionAssert.AreEqual(new[] { true, false, false, false }, Open(list));
            CollectionAssert.AreEqual(new[] { "level01" }, list.ThingIds);
            Assert.IsTrue(list.CanPlay(0));
            Assert.IsFalse(list.CanPlay(1));
        }

        [Test]
        public void AnOldSaveWithTheFirstLevelWon_OpensTheSecond()
        {
            LevelList list = List("money=cash:0|levels=level01.unseen", out _);
            CollectionAssert.AreEqual(new[] { true, true, false, false }, Open(list));
        }

        [Test]
        public void AWonLevel_StaysOpen_EvenIfTheOneBeforeWasNot()
        {
            CollectionAssert.AreEqual(new[] { true, false, true, true }, Open(List("money=cash:0|levels=level03", out _)));
        }

        [Test]
        public void AWin_ReachesWhoeverHoldsTheListForThings_AfterARefresh()
        {
            LevelList list = List("money=cash:0", out PlayerSave save);
            var held = list.ThingIds;
            save.Win("level01", 0, new string[0]);
            list.Refresh();
            CollectionAssert.AreEqual(new[] { "level01", "level02" }, held);
            CollectionAssert.AreEqual(Levels.Select(l => l.id), list.Ids);
        }

        [Test]
        public void MarkingLevelsWon_OpensTheNext_AndPaysNothing()
        {
            LevelList list = List("money=cash:3", out PlayerSave save);
            save.MarkWon(new[] { "level01", "level02", "level03" });
            list.Refresh();
            Assert.IsTrue(list.IsOpen(3));
            Assert.AreEqual(3, save.Money);
            Assert.AreEqual(3, list.Card(0).StillOpen.Count);
        }

        [Test]
        public void ThingIds_LeaveOutLevelsThatNeedItems()
        {
            LevelList list = List("money=cash:0|levels=level01,level02,level03,level04", out _);
            Assert.IsTrue(list.IsOpen(3));
            CollectionAssert.AreEqual(new[] { "level01", "level02", "level03" }, list.ThingIds);
        }

        [Test]
        public void TheFirstThree_AreNeverHeldBackByMoney()
        {
            LevelList list = List("money=cash:0|levels=level01,level02", out _);
            for (int i = 0; i < 3; i++)
            {
                LevelCard card = list.Card(i);
                Assert.IsTrue(card.Playable && list.CanPlay(i));
                Assert.IsEmpty(card.Needs);
                Assert.AreEqual(i + 1, card.Number);
            }
        }

        [Test]
        public void TheFourth_SaysWhatItNeeds_WhatHeHas_AndWhatTheRestCosts()
        {
            LevelList list = List("money=cash:4,bottle:2|levels=level03", out PlayerSave save);
            LevelCard card = list.Card(3);
            Assert.IsTrue(card.Open);
            Assert.IsFalse(card.Playable || list.CanPlay(3));
            CollectionAssert.AreEqual(new[] { KitItem.Bottle, KitItem.Jammer }, card.Needs.Select(n => n.Item));
            CollectionAssert.AreEqual(new[] { 2, 0 }, card.Needs.Select(n => n.Owned));
            CollectionAssert.AreEqual(new[] { true, false }, card.Needs.Select(n => n.Met));
            Assert.AreEqual(5, card.MissingPrice);
            Assert.IsFalse(card.CanBuy);

            save.Earn("test", 1);
            Assert.IsTrue(list.Card(3).CanBuy);
            Assert.IsTrue(list.BuyMissing(3));
            Assert.IsTrue(list.Card(3).Playable && list.CanPlay(3));
            Assert.AreEqual(0, save.Money);
        }

        [Test]
        public void ALockedLevel_SellsNothing()
        {
            Assert.IsFalse(List("money=cash:500", out _).BuyMissing(3));
        }

        [Test]
        public void OnceOnlyRewards_LeaveTheCardAsTheyArePaid()
        {
            LevelList list = List("money=cash:0|levels=level01.unseen.fast", out _);
            CollectionAssert.AreEqual(new[] { RewardKind.Hearts }, list.Card(0).StillOpen.Select(r => r.Kind));
            CollectionAssert.AreEqual(new[] { RewardKind.Unseen, RewardKind.Hearts, RewardKind.Fast }, list.Card(1).StillOpen.Select(r => r.Kind));
            CollectionAssert.AreEqual(new[] { 4, 5, 6 }, list.Card(1).StillOpen.Select(r => r.Amount));
        }

        [Test]
        public void APrisonersThing_ShowsOnItsLevelUntilItIsFound()
        {
            const string Asked = "money=cash:0|levels=level01,level02|help=who:nico,what:radio,where:level03,pay:13,found:";
            LevelList list = List(Asked + "0", out PlayerSave save);
            CollectionAssert.AreEqual(new[] { false, false, true, false }, Enumerable.Range(0, 4).Select(i => list.Card(i).HidesThing));
            save.Win("level03", 0, new string[0], thingFound: true);
            Assert.IsFalse(list.Card(2).HidesThing);
        }
    }
}
