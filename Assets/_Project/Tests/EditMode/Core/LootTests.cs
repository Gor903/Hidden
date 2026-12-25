using Hidden.Core;
using NUnit.Framework;
using static Hidden.Tests.Core.LootYard;

namespace Hidden.Tests.Core
{
    public class LootTests
    {
        MemoryWardrobeStore store;
        PlayerSave save;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryWardrobeStore();
            save = new PlayerSave(store, Economy());
        }

        [Test]
        public void WalkingUpBehindAGuard_StealsOnce()
        {
            Run run = Start(Level(1, null, Robbable()), save);
            Assert.AreEqual(0, run.Loot.Thefts);

            WalkUntilRobbed(run, ExitSpot);

            Assert.AreEqual(1, run.Loot.Thefts);
            Assert.AreEqual(0, run.Loot.LastGuard);
            Assert.That(run.Loot.LastAmount, Is.InRange(3, 9));
            Assert.AreEqual(run.Loot.LastAmount, run.Loot.Stolen);

            int amount = run.Loot.Stolen;
            for (int i = 0; i < 100; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(1, run.Loot.Thefts);
            Assert.AreEqual(amount, run.Loot.Stolen);
            Assert.AreEqual(0, store.Saves, "nothing is paid before the escape");
        }

        [Test]
        public void TheSameSeed_CarriesTheSameMoney()
        {
            int Robbed(ulong seed)
            {
                Run run = Start(Level(seed, null, Robbable()), save);
                WalkUntilRobbed(run, ExitSpot);
                return run.Loot.Stolen;
            }

            Assert.AreEqual(Robbed(5), Robbed(5));
            var seen = new System.Collections.Generic.HashSet<int>();
            for (ulong seed = 1; seed <= 20; seed++) seen.Add(Robbed(seed));
            Assert.Greater(seen.Count, 2, "the seed should change what he carries");
        }

        [Test]
        public void TwoGuardsInReach_AreRobbedOneTickApart()
        {
            Run run = Start(Level(1, null, Guard(3.5f, 2.5f, 90f), Guard(3.5f, 2.5f, 90f)), save);

            WalkUntilRobbed(run, ExitSpot);
            Assert.AreEqual(1, run.Loot.Thefts);
            Assert.AreEqual(0, run.Loot.LastGuard);
            int first = run.Loot.Stolen;

            run.Tick(new Vec2(0.5f, 0f), Dt);

            Assert.AreEqual(2, run.Loot.Thefts);
            Assert.AreEqual(1, run.Loot.LastGuard);
            Assert.AreEqual(first + run.Loot.LastAmount, run.Loot.Stolen);
        }

        [Test]
        public void ALostLife_KeepsTheLoot_AndTheGuardStaysEmpty()
        {
            Run run = Start(Level(1, null, Robbable(), Shooter()), save);
            WalkUntilRobbed(run, ExitSpot);
            int stolen = run.Loot.Stolen;

            LoseALife(run);
            Assert.AreEqual(2, run.Lives);
            Assert.AreEqual(1, run.Loot.Thefts);
            Assert.AreEqual(stolen, run.Loot.Stolen);

            WalkTo(run, new Vec2(6.5f, 1.5f));
            Assert.Greater(run.Sim.PlayerPosition.X, 6f, "he walked past the empty guard");
            Assert.AreEqual(1, run.Loot.Thefts);
            Assert.AreEqual(stolen, run.Loot.Stolen);
        }

        [Test]
        public void ALostRun_PaysNothing()
        {
            Run run = Start(Level(1, null, Robbable(), Shooter()), save, lives: 1);
            WalkUntilRobbed(run, ExitSpot);
            Assert.AreEqual(1, run.Loot.Thefts);

            LoseALife(run);

            Assert.IsTrue(run.Over);
            Assert.IsNull(run.Reward);
            Assert.AreEqual(0, store.Saves);
            Assert.AreEqual(0, save.Money);
            Assert.IsFalse(save.HasWon(LevelId));
        }

        [Test]
        public void TheEnvelope_IsTakenOnItsCell_AndOutlivesALife()
        {
            Run run = Start(Level(1, new Cell(5, 1), Shooter()), save);
            Assert.IsTrue(run.Loot.EnvelopeWaits);
            Assert.AreEqual(Economy().rewards.envelope, run.Loot.EnvelopeWorth);

            WalkTo(run, new Vec2(4.4f, 1.5f));
            Assert.IsTrue(run.Loot.EnvelopeWaits, "next to it is not on it");

            WalkTo(run, new Vec2(5.5f, 1.5f));
            Assert.IsTrue(run.Loot.EnvelopeTaken);
            Assert.IsFalse(run.Loot.EnvelopeWaits);

            LoseALife(run);
            Assert.AreEqual(2, run.Lives);
            Assert.IsTrue(run.Loot.EnvelopeTaken);
            WalkTo(run, new Vec2(5.5f, 1.5f));
            Assert.IsFalse(run.Loot.EnvelopeWaits);
        }

        [Test]
        public void ARunWithoutPay_StealsNothing()
        {
            var run = new Run(Level(1, new Cell(5, 1), Robbable()), Config, 3);

            WalkTo(run, ExitSpot);

            Assert.AreEqual(Outcome.Won, run.Sim.Outcome);
            Assert.AreEqual(0, run.Loot.Thefts);
            Assert.AreEqual(0, run.Loot.Stolen);
            Assert.IsFalse(run.Loot.EnvelopeTaken);
            Assert.IsFalse(run.Loot.EnvelopeWaits);
            Assert.IsNull(run.Reward);
        }

        [Test]
        public void ATickThatSteals_DoesNotAllocate()
        {
            Run run = Start(Level(1, new Cell(5, 1), Robbable()), save);
            for (int i = 0; i < 10; i++) run.Tick(new Vec2(0.5f, 0f), Dt);
            Assert.AreEqual(0, run.Loot.Thefts);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 200 && run.Loot.Thefts == 0; i++) run.Tick(new Vec2(0.5f, 0f), Dt);
            });

            Assert.AreEqual(1, run.Loot.Thefts, "the measured ticks included the theft");
            Assert.AreEqual(0L, bytes);
        }
    }
}
