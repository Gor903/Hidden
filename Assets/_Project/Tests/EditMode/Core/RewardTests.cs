using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;
using static Hidden.Tests.Core.LootYard;

namespace Hidden.Tests.Core
{
    public class RewardTests
    {
        static readonly Cell EnvelopeCell = new Cell(5, 1);

        MemoryWardrobeStore store;
        PlayerSave save;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryWardrobeStore();
            save = new PlayerSave(store, Economy());
        }

        static RewardKind[] Kinds(Run run) => run.Reward.Lines.Select(l => l.Kind).ToArray();

        // Robs the guard, takes the envelope on the way, and walks out.
        static Run PerfectWin(PlayerSave save, int lives = 3, LevelDef def = null)
        {
            Run run = Start(Level(1, EnvelopeCell, Robbable()), save, lives, def);
            WalkOut(run);
            Assert.IsTrue(run.Over);
            Assert.AreEqual(Outcome.Won, run.Sim.Outcome);
            return run;
        }

        [Test]
        public void AFirstPerfectWin_PaysAllFive()
        {
            RewardsDef pay = Economy().rewards;
            Run run = PerfectWin(save);

            CollectionAssert.AreEqual(new[] { RewardKind.Unseen, RewardKind.Hearts, RewardKind.Fast, RewardKind.Envelope, RewardKind.Stolen }, Kinds(run));
            Assert.AreEqual(pay.unseen + pay.hearts + pay.fast + pay.envelope + run.Loot.Stolen, run.Reward.Total);
            Assert.AreEqual(run.Reward.Total, save.Money);
            Assert.AreEqual(1, store.Saves, "the money and the marks go in one write");
            Assert.AreEqual(Economy().rewards.fast, run.Reward.Lines[2].Amount);
            Assert.AreEqual(30f, run.Reward.Lines[2].Count);
            Assert.AreEqual(3f, run.Reward.Lines[1].Count);
            Assert.AreEqual(1f, run.Reward.Lines[4].Count);
        }

        [Test]
        public void ASecondWin_PaysOnlyEnvelopeAndStealing_AtTheShare()
        {
            Run first = PerfectWin(save);
            int raw = first.Loot.Stolen;
            int moneyAfterFirst = save.Money;

            Run second = PerfectWin(save);

            CollectionAssert.AreEqual(new[] { RewardKind.Envelope, RewardKind.Stolen }, Kinds(second));
            Assert.AreEqual(3, second.Reward.Lines[0].Amount, "10 at a quarter is 2.5, which rounds up");
            Assert.AreEqual((int)Math.Round(raw * 0.25, MidpointRounding.AwayFromZero), second.Reward.Lines[1].Amount);
            Assert.AreEqual(moneyAfterFirst + second.Reward.Total, save.Money);
            Assert.AreEqual(second.Reward.Total, second.Reward.Lines[0].Amount + second.Reward.Lines[1].Amount);
        }

        [Test]
        public void AMarkMissedAtFirst_CanBeEarnedLater()
        {
            Run first = PerfectWin(save, lives: 2);
            CollectionAssert.DoesNotContain(Kinds(first), RewardKind.Hearts);
            CollectionAssert.Contains(Kinds(first), RewardKind.Unseen);

            Run second = PerfectWin(save);

            CollectionAssert.AreEqual(new[] { RewardKind.Hearts, RewardKind.Envelope, RewardKind.Stolen }, Kinds(second));
            Assert.AreEqual(Economy().rewards.hearts, second.Reward.Lines[0].Amount);
        }

        [Test]
        public void ANoticeInAnEarlierLife_Counts()
        {
            Run run = Start(Level(1, null, Shooter()), save);
            Assert.IsFalse(run.Noticed);
            LoseALife(run);
            Assert.IsTrue(run.Noticed);

            WalkOut(run);

            Assert.IsTrue(run.Over);
            Assert.IsFalse(run.Sim.Noticed, "nobody noticed him in the life he won");
            CollectionAssert.DoesNotContain(Kinds(run), RewardKind.Unseen);
        }

        // One life lost in the nook, then the walk out.
        static Run PlayTwoLives(float fastSeconds)
        {
            var local = new PlayerSave(new MemoryWardrobeStore(), Economy());
            Run run = Start(Level(1, null, Shooter()), local, 3, Def(fastSeconds));
            LoseALife(run);
            WalkOut(run);
            Assert.IsTrue(run.Over);
            return run;
        }

        [Test]
        public void TheFastTime_AddsUpLives_WithoutThePauses()
        {
            Run run = Start(Level(1, null, Shooter()), save);
            StealthSim firstLife = run.Sim;
            LoseALife(run);
            Assert.AreEqual(firstLife.Elapsed, run.PlayedSeconds, 1e-3f, "the pause after the shot is not play");

            float played = PlayTwoLives(1000f).PlayedSeconds;

            CollectionAssert.Contains(Kinds(PlayTwoLives(played)), RewardKind.Fast, "exactly on the time still counts");
            CollectionAssert.DoesNotContain(Kinds(PlayTwoLives(played - 0.1f)), RewardKind.Fast);
        }

        [Test]
        public void ALostHeart_LosesTheHeartsReward()
        {
            Run run = Start(Level(1, null, Shooter()), save);
            LoseALife(run);
            WalkOut(run);

            Assert.IsTrue(run.Over);
            Assert.AreEqual(2, run.Lives);
            CollectionAssert.DoesNotContain(Kinds(run), RewardKind.Hearts);
            CollectionAssert.Contains(Kinds(run), RewardKind.Fast);
        }
    }
}
