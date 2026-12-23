using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PatrolScheduleTests
    {
        const float Speed = 2f;
        const float Wait = 1f;
        const float Turn = 180f;

        // Square loop, 4-cell legs: each corner costs 2 s walking, 1 s waiting, 0.5 s turning 90 degrees.
        static readonly Vec2[] Square = { new Vec2(2f, 2f), new Vec2(6f, 2f), new Vec2(6f, 6f), new Vec2(2f, 6f) };

        static PatrolSchedule Make(float phase = 0f) => new PatrolSchedule(Square, Speed, Wait, Turn, phase);

        static void AssertPose(Pose p, float x, float y, float facing)
        {
            Assert.AreEqual(x, p.Position.X, 1e-3f, "x");
            Assert.AreEqual(y, p.Position.Y, 1e-3f, "y");
            Assert.AreEqual(0f, Angles.Delta(facing, p.Facing), 1e-2f, "facing " + p.Facing);
        }

        [Test]
        public void Period_IsWalkPlusWaitPlusTurn()
        {
            Assert.AreEqual(4f * (2f + 1f + 0.5f), Make().Period, 1e-4f);
        }

        [Test]
        public void StartsAtTheFirstCornerFacingTheFirstLeg()
        {
            AssertPose(Make().PoseAt(0f), 2f, 2f, 0f);
        }

        [Test]
        public void WalksAlongTheLeg()
        {
            AssertPose(Make().PoseAt(1f), 4f, 2f, 0f);
            AssertPose(Make().PoseAt(2f), 6f, 2f, 0f);
        }

        [Test]
        public void WaitsAtTheCornerBeforeTurning()
        {
            var s = Make();
            AssertPose(s.PoseAt(2.5f), 6f, 2f, 0f);
            AssertPose(s.PoseAt(2.99f), 6f, 2f, 0f);
        }

        [Test]
        public void TurnsInPlaceAtTheTurnSpeed()
        {
            var s = Make();
            AssertPose(s.PoseAt(3.25f), 6f, 2f, 45f);
            AssertPose(s.PoseAt(3.5f), 6f, 2f, 90f);
        }

        [Test]
        public void ContinuesOnTheNextLeg()
        {
            AssertPose(Make().PoseAt(4.5f), 6f, 4f, 90f);
        }

        [Test]
        public void LastLegTurnsBackToTheStart()
        {
            var s = Make();
            AssertPose(s.PoseAt(10f), 2f, 6f, 180f);
            AssertPose(s.PoseAt(10.5f), 2f, 6f, -90f);
            AssertPose(s.PoseAt(12.5f), 2f, 2f, -90f);
            AssertPose(s.PoseAt(14f), 2f, 2f, 0f);
        }

        [Test]
        public void IsPeriodic()
        {
            var s = Make(0.7f);
            for (float t = 0f; t < 14f; t += 0.37f)
            {
                Pose a = s.PoseAt(t);
                Pose b = s.PoseAt(t + s.Period);
                Assert.AreEqual(a.Position.X, b.Position.X, 1e-3f);
                Assert.AreEqual(a.Position.Y, b.Position.Y, 1e-3f);
                Assert.AreEqual(0f, Angles.Delta(a.Facing, b.Facing), 1e-2f);
            }
        }

        [Test]
        public void NegativeTime_Works()
        {
            var s = Make();
            Pose a = s.PoseAt(-1f);
            Pose b = s.PoseAt(s.Period - 1f);
            Assert.AreEqual(b.Position.X, a.Position.X, 1e-3f);
            Assert.AreEqual(b.Position.Y, a.Position.Y, 1e-3f);
        }

        [Test]
        public void IsContinuousEverywhereIncludingTheSeam()
        {
            var s = Make(0.3f);
            const float dt = 0.01f;
            Pose prev = s.PoseAt(0f);
            for (float t = dt; t < s.Period * 2f; t += dt)
            {
                Pose cur = s.PoseAt(t);
                Assert.LessOrEqual(Vec2.Distance(prev.Position, cur.Position), Speed * dt + 1e-3f, "position jump at " + t);
                Assert.LessOrEqual(Math.Abs(Angles.Delta(prev.Facing, cur.Facing)), Turn * dt + 0.05f, "facing jump at " + t);
                prev = cur;
            }
        }

        [Test]
        public void Phase_ShiftsTheSchedule()
        {
            Pose shifted = Make(1f).PoseAt(0f);
            Pose plain = Make().PoseAt(1f);
            Assert.AreEqual(plain.Position.X, shifted.Position.X, 1e-4f);
            Assert.AreEqual(plain.Position.Y, shifted.Position.Y, 1e-4f);
        }

        [Test]
        public void TwoCornerLoop_TurnsAround()
        {
            var s = new PatrolSchedule(new[] { new Vec2(1f, 1f), new Vec2(5f, 1f) }, 2f, 0.5f, 180f, 0f);
            Assert.AreEqual(2f * (2f + 0.5f + 1f), s.Period, 1e-4f);
            AssertPose(s.PoseAt(2.4f), 5f, 1f, 0f);
            AssertPose(s.PoseAt(3.5f), 5f, 1f, 180f);
            AssertPose(s.PoseAt(4.5f), 3f, 1f, 180f);
        }

        [Test]
        public void SingleCorner_Throws()
        {
            Assert.Throws<ArgumentException>(() => new PatrolSchedule(new[] { new Vec2(1f, 1f) }, 2f, 0.5f, 180f, 0f));
        }

        [Test]
        public void NonPositiveSpeed_Throws()
        {
            Assert.Throws<ArgumentException>(() => new PatrolSchedule(Square, 0f, 0.5f, 180f, 0f));
        }
    }
}
