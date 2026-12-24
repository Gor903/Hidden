using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class RunTests
    {
        const float Dt = 0.02f;
        const int GuardTicks = 2000;

        static readonly Vec2 Right = new Vec2(0.5f, 0f);

        static readonly string[] Corridor =
        {
            "########################",
            "#......................#",
            "#P....................E#",
            "########################",
        };

        static EnemySpec OfficerAt(float x, float y, float facing, StealthConfig config) => new EnemySpec(EnemyKind.Patrol,
            new FixedPose(x, y, facing), config.officer.View());

        // The officer stands three cells away and faces the start, so standing still ends every life in a shot.
        static Run Shooter(StealthConfig config, int lives) => Make(Corridor, config, lives, OfficerAt(4.5f, 1.5f, 180f, config));

        static Run Make(string[] map, StealthConfig config, int lives, params EnemySpec[] enemies) =>
            new Run(new GeneratedLevel(1, GridMap.Parse(map), enemies, null, 1), config, lives);

        static void TickWhilePlaying(Run run)
        {
            StealthSim sim = run.Sim;
            for (int i = 0; i < GuardTicks && sim.Outcome == Outcome.Playing; i++) run.Tick(Vec2.Zero, Dt);
        }

        static void TickUntilNewSim(Run run, Vec2 stick)
        {
            StealthSim sim = run.Sim;
            for (int i = 0; i < GuardTicks && run.Sim == sim; i++) run.Tick(stick, Dt);
        }

        [Test]
        public void StartsWithTheConfiguredLives()
        {
            var config = new StealthConfig();
            var run = Shooter(config, config.lives.count);
            Assert.AreEqual(3, run.Lives);
            Assert.AreEqual(Weapon.Taser, run.Weapon);
            Assert.IsFalse(run.Over);
            Assert.AreEqual(Outcome.Playing, run.Sim.Outcome);
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void ARunStartedWithoutLives_IsOverAtOnce(int lives)
        {
            var config = new StealthConfig();
            var run = Shooter(config, lives);
            Assert.IsTrue(run.Over);
            Assert.AreEqual(0, run.Lives);
            StealthSim sim = run.Sim;
            for (int i = 0; i < 100; i++) run.Tick(Vec2.Zero, Dt);
            Assert.AreSame(sim, run.Sim);
            Assert.AreEqual(0, run.Lives);
        }

        [Test]
        public void ASingleLife_EndsTheRunOnTheFirstShot()
        {
            var run = Shooter(new StealthConfig(), 1);
            Assert.IsFalse(run.Over);
            Assert.AreEqual(Weapon.Gun, run.Weapon);
            TickWhilePlaying(run);
            Assert.IsTrue(run.Over);
            Assert.AreEqual(0, run.Lives);
        }

        [Test]
        public void AShockCostsALife_ThenReturnsToTheStart()
        {
            var config = new StealthConfig();
            var run = Shooter(config, 3);
            StealthSim first = run.Sim;
            TickWhilePlaying(run);
            Assert.AreEqual(Outcome.Shot, first.Outcome);
            Assert.AreEqual(2, run.Lives);
            Assert.AreEqual(Weapon.Taser, run.Weapon);
            Assert.AreSame(first, run.Sim);
            Assert.IsFalse(run.Over);

            int stunTicks = 0;
            while (run.Sim == first && stunTicks < GuardTicks)
            {
                run.Tick(Right, Dt);
                stunTicks++;
            }
            Assert.AreEqual(config.lives.shockStunSeconds, stunTicks * Dt, 2 * Dt);
            Assert.AreNotSame(first, run.Sim);
            Assert.AreEqual(Outcome.Playing, run.Sim.Outcome);
            Assert.AreEqual(0f, run.Sim.Elapsed);
            Assert.AreEqual(1.5f, run.Sim.PlayerPosition.X);
            Assert.AreEqual(1.5f, run.Sim.PlayerPosition.Y);
            Assert.AreEqual(2, run.Lives);
        }

        [Test]
        public void InputIsIgnoredDuringTheStun()
        {
            var config = new StealthConfig();
            var run = Shooter(config, 3);
            TickWhilePlaying(run);
            StealthSim sim = run.Sim;
            Vec2 at = sim.PlayerPosition;
            Vec2 officerAt = sim.Officers[0].Pose.Position;
            float officerFacing = sim.Officers[0].Pose.Facing;
            float elapsed = sim.Elapsed;
            for (int i = 0; i < 20; i++) run.Tick(new Vec2(-1f, 0.5f), Dt);
            Assert.AreSame(sim, run.Sim);
            Assert.AreEqual(at.X, sim.PlayerPosition.X);
            Assert.AreEqual(at.Y, sim.PlayerPosition.Y);
            Assert.AreEqual(officerAt.X, sim.Officers[0].Pose.Position.X);
            Assert.AreEqual(officerFacing, sim.Officers[0].Pose.Facing);
            Assert.AreEqual(elapsed, sim.Elapsed);
        }

        [Test]
        public void TheLastLifeDrawsTheGun_AndEndsTheRun()
        {
            var config = new StealthConfig();
            var run = Shooter(config, 3);
            var weapons = new System.Collections.Generic.List<Weapon>();
            for (int life = 0; life < 3; life++)
            {
                weapons.Add(run.Weapon);
                TickWhilePlaying(run);
                Assert.AreEqual(Outcome.Shot, run.Sim.Outcome);
                if (life < 2) TickUntilNewSim(run, Vec2.Zero);
            }
            CollectionAssert.AreEqual(new[] { Weapon.Taser, Weapon.Taser, Weapon.Gun }, weapons);
            Assert.AreEqual(0, run.Lives);
            Assert.IsTrue(run.Over);
            Assert.AreEqual(Weapon.Gun, run.Weapon);

            StealthSim sim = run.Sim;
            float elapsed = sim.Elapsed;
            for (int i = 0; i < 200; i++) run.Tick(Right, Dt);
            Assert.AreSame(sim, run.Sim);
            Assert.AreEqual(elapsed, sim.Elapsed);
            Assert.AreEqual(0, run.Lives);
            Assert.IsTrue(run.Over);
        }

        static Run Toucher(StealthConfig config, int lives)
        {
            var run = Make(Corridor, config, lives, OfficerAt(2.15f, 1.5f, 0f, config));
            run.Sim.Officers[0].RaiseAlert(run.Sim.PlayerPosition);
            return run;
        }

        [Test]
        public void ATouchCostsALife()
        {
            var config = new StealthConfig();
            var run = Toucher(config, 3);
            StealthSim first = run.Sim;
            TickWhilePlaying(run);
            Assert.AreEqual(Outcome.Caught, first.Outcome);
            Assert.AreEqual(2, run.Lives);
            Assert.IsFalse(run.Over);

            int pauseTicks = 0;
            while (run.Sim == first && pauseTicks < GuardTicks)
            {
                run.Tick(Vec2.Zero, Dt);
                pauseTicks++;
            }
            Assert.AreEqual(config.lives.caughtPauseSeconds, pauseTicks * Dt, 2 * Dt);
            Assert.AreEqual(Outcome.Playing, run.Sim.Outcome);
        }

        [Test]
        public void ATouchEndsTheRun_WhenConfigured()
        {
            var config = new StealthConfig();
            config.lives.touchCostsLife = false;
            var run = Toucher(config, 3);
            TickWhilePlaying(run);
            Assert.AreEqual(Outcome.Caught, run.Sim.Outcome);
            Assert.AreEqual(0, run.Lives);
            Assert.IsTrue(run.Over);
        }

        [Test]
        public void Winning_EndsTheRunAndKeepsTheLives()
        {
            var config = new StealthConfig();
            var run = Make(new[] { "######", "#P.E.#", "######" }, config, 3);
            for (int i = 0; i < 200 && !run.Over; i++) run.Tick(Right, Dt);
            Assert.AreEqual(Outcome.Won, run.Sim.Outcome);
            Assert.IsTrue(run.Over);
            Assert.AreEqual(3, run.Lives);
        }

        [Test]
        public void Tick_DoesNotAllocate_BetweenLives()
        {
            var config = new StealthConfig();
            var run = Shooter(config, 3);
            long playing = Allocations.During(() => TickWhilePlaying(run));
            Assert.AreEqual(Outcome.Shot, run.Sim.Outcome);
            int stunTicks = (int)(config.lives.shockStunSeconds / Dt) - 3;
            long stunned = Allocations.During(() =>
            {
                for (int i = 0; i < stunTicks; i++) run.Tick(Right, Dt);
            });
            Assert.AreEqual(0L, playing);
            Assert.AreEqual(0L, stunned);
            Assert.AreEqual(2, run.Lives);
        }
    }
}
