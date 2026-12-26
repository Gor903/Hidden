using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Items a level cannot be won without come along by themselves, and come back with every life of the run.
    public class KitNeedsTests
    {
        static readonly NeedDef[] Both = { new NeedDef { id = "jammer", count = 1 }, new NeedDef { id = "bottle", count = 1 } };
        static readonly NeedDef[] Bottle = { new NeedDef { id = "bottle", count = 1 } };

        static PlayerSave Save(string money, out MemoryWardrobeStore store)
        {
            store = new MemoryWardrobeStore { Text = "1|money=" + money };
            return new PlayerSave(store, TestEconomy.Def());
        }

        static Run Start(PlayerSave save, NeedDef[] needs) =>
            new Run(LootYard.Level(1, null, LootYard.Shooter()), LootYard.Config, 3, new Kit(save, needs));

        [Test]
        public void NeededItems_ComeUnpicked_ThrownFirst_AndHisPicksStay()
        {
            PlayerSave save = Save("cash:0,bottle:3,jammer:1,gun:1,knife:1,take:gun.knife", out MemoryWardrobeStore store);
            var kit = new Kit(save, Both);

            Assert.AreEqual(2, kit.Count);
            Assert.AreEqual(KitItem.Bottle, kit.ItemIn(0));
            Assert.AreEqual(1, kit.Left(0), "the count the level names, not all he has");
            Assert.AreEqual(KitItem.Jammer, kit.ItemIn(1));
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(save.Takes(KitItem.Gun) && save.Takes(KitItem.Knife));
        }

        [Test]
        public void ALeftoverSlot_TakesOneOfHisPicks()
        {
            var kit = new Kit(Save("cash:0,bottle:1,gun:2,knife:1,take:gun.knife", out _), Bottle);
            Assert.AreEqual(2, kit.Count);
            Assert.AreEqual(KitItem.Knife, kit.ItemIn(1), "the first in the kit screen's order");
        }

        [Test]
        public void ANeededItem_IsPaidOnce_AndComesBackWithEachLife()
        {
            PlayerSave save = Save("cash:0,bottle:2,take:bottle", out MemoryWardrobeStore store);
            Run run = Start(save, Bottle);

            Assert.IsTrue(run.Throw(0, new Vec2(0.1f, 0f)));
            Assert.AreEqual(1, save.Owned(KitItem.Bottle));
            Assert.AreEqual(0, run.Kit.Left(0));
            Assert.IsFalse(run.Throw(0, new Vec2(0.1f, 0f)), "one a life");
            int saves = store.Saves;
            LootYard.LoseALife(run);
            Assert.AreEqual(2, run.Lives);
            Assert.AreEqual(1, run.Kit.Left(0));
            Assert.IsTrue(run.Throw(0, new Vec2(0.1f, 0f)));
            Assert.AreEqual(1, save.Owned(KitItem.Bottle), "this one was paid for in the first life");
            Assert.AreEqual(saves, store.Saves);
        }

        [Test]
        public void ANeededItemNeverUsed_IsKept()
        {
            PlayerSave save = Save("cash:0,bottle:1", out _);
            Run run = Start(save, Bottle);
            LootYard.LoseALife(run);
            Assert.AreEqual(1, save.Owned(KitItem.Bottle));
        }

        [Test]
        public void ClosingTheGameMidRun_GivesNothingBack()
        {
            PlayerSave save = Save("cash:0,bottle:1", out MemoryWardrobeStore store);
            Start(save, Bottle).Throw(0, new Vec2(0.1f, 0f));
            var again = new PlayerSave(store, TestEconomy.Def());
            Assert.AreEqual(0, again.Owned(KitItem.Bottle));
            Assert.IsFalse(again.HasAll(Bottle));
        }

        [Test]
        public void HisOwnPick_StaysSpentAfterALostLife()
        {
            PlayerSave save = Save("cash:0,bottle:1,smoke:1,take:smoke", out _);
            Run run = Start(save, Bottle);
            Assert.AreEqual(KitItem.Smoke, run.Kit.ItemIn(1));
            Assert.IsTrue(run.Throw(1, new Vec2(0.1f, 0f)));
            LootYard.LoseALife(run);
            Assert.AreEqual(0, run.Kit.Left(1));
        }

        [Test]
        public void BuyMissing_BuysOnlyWhatLacks_InOneWrite_AndPacksNothing()
        {
            PlayerSave save = Save("cash:20,bottle:1", out MemoryWardrobeStore store);
            Assert.AreEqual(5, save.MissingPrice(Both));
            Assert.IsTrue(save.BuyMissing(Both));
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(15, save.Money);
            Assert.AreEqual(1, save.Owned(KitItem.Bottle));
            Assert.IsTrue(save.HasAll(Both));
            Assert.IsFalse(save.Takes(KitItem.Jammer));
            Assert.IsFalse(save.BuyMissing(Both), "nothing is missing any more");
        }

        [Test]
        public void BuyMissing_BuysAllOrNothing()
        {
            PlayerSave save = Save("cash:11", out MemoryWardrobeStore store);
            Assert.AreEqual(12, save.MissingPrice(Both));
            Assert.IsFalse(save.BuyMissing(Both));
            Assert.AreEqual(11, save.Money);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void ALevelWithoutNeeds_LacksNothing()
        {
            PlayerSave save = Save("cash:0", out _);
            Assert.IsTrue(save.HasAll(null) && save.HasAll(new NeedDef[0]));
            Assert.AreEqual(0, save.MissingPrice(null));
        }

        [Test]
        public void ANoiseAlone_IsNoticedButNotSeen_UntilHeSeesThePlayer()
        {
            var sim = new StealthSim(LootYard.Level(1, null, LootYard.Guard(6.5f, 2.5f, 0f)), LootYard.Config);
            sim.MakeNoise(new Vec2(9.5f, 2.5f), 20f);
            sim.Tick(Vec2.Zero, LootYard.Dt);
            Assert.IsTrue(sim.Noticed);
            Assert.IsFalse(sim.Seen);
            sim.MakeNoise(new Vec2(2.5f, 2.5f), 20f);
            for (int i = 0; i < 400 && !sim.Seen && sim.Outcome == Outcome.Playing; i++) sim.Tick(Vec2.Zero, LootYard.Dt);
            Assert.IsTrue(sim.Seen, "he turned to the second noise and saw the player there");
        }
    }
}
