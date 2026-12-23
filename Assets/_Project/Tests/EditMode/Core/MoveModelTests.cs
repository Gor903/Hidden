using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class MoveModelTests
    {
        static readonly MoveConfig Move = new MoveConfig();
        static readonly VisibilityConfig Vis = new VisibilityConfig();

        // Open room with a one-cell-thick wall at x=5 (y=1..4) and a crate at (2,3).
        static GridMap Room() => GridMap.Parse(new[]
        {
            "#########",
            "#....#..#",
            "#.C..#..#",
            "#....#..#",
            "#....#..#",
            "#########",
        });

        [TestCase(0f, Stance.Still)]
        [TestCase(0.05f, Stance.Still)]
        [TestCase(0.2f, Stance.Sneak)]
        [TestCase(0.5f, Stance.Walk)]
        [TestCase(0.9f, Stance.Run)]
        [TestCase(1f, Stance.Run)]
        public void StanceOf_PicksByStickFraction(float magnitude, Stance expected)
        {
            Assert.AreEqual(expected, MoveModel.StanceOf(magnitude, Move));
        }

        [Test]
        public void StanceOf_ThresholdsBelongToTheHigherStance()
        {
            Assert.AreEqual(Stance.Still, MoveModel.StanceOf(Move.deadZone - 0.001f, Move));
            Assert.AreEqual(Stance.Sneak, MoveModel.StanceOf(Move.deadZone, Move));
            Assert.AreEqual(Stance.Sneak, MoveModel.StanceOf(Move.walkFrom - 0.001f, Move));
            Assert.AreEqual(Stance.Walk, MoveModel.StanceOf(Move.walkFrom, Move));
            Assert.AreEqual(Stance.Walk, MoveModel.StanceOf(Move.runFrom - 0.001f, Move));
            Assert.AreEqual(Stance.Run, MoveModel.StanceOf(Move.runFrom, Move));
        }

        [Test]
        public void SpeedOf_FollowsTheConfig()
        {
            Assert.AreEqual(0f, MoveModel.SpeedOf(Stance.Still, Move));
            Assert.AreEqual(1.2f, MoveModel.SpeedOf(Stance.Sneak, Move), 1e-5f);
            Assert.AreEqual(2.2f, MoveModel.SpeedOf(Stance.Walk, Move), 1e-5f);
            Assert.AreEqual(3.6f, MoveModel.SpeedOf(Stance.Run, Move), 1e-5f);
        }

        [Test]
        public void SpeedOf_GrowsWithStance()
        {
            Assert.Less(MoveModel.SpeedOf(Stance.Sneak, Move), MoveModel.SpeedOf(Stance.Walk, Move));
            Assert.Less(MoveModel.SpeedOf(Stance.Walk, Move), MoveModel.SpeedOf(Stance.Run, Move));
        }

        [TestCase(Stance.Still, 1f)]
        [TestCase(Stance.Sneak, 0.8f)]
        [TestCase(Stance.Walk, 1f)]
        [TestCase(Stance.Run, 1f)]
        public void RangeMultiplier_InTheLight(Stance stance, float expected)
        {
            Assert.AreEqual(expected, MoveModel.RangeMultiplier(stance, false, Vis), 1e-5f);
        }

        [TestCase(Stance.Still, 0f)]
        [TestCase(Stance.Sneak, 0.4f)]
        [TestCase(Stance.Walk, 0.5f)]
        [TestCase(Stance.Run, 0.5f)]
        public void RangeMultiplier_InShadow(Stance stance, float expected)
        {
            Assert.AreEqual(expected, MoveModel.RangeMultiplier(stance, true, Vis), 1e-5f);
        }

        [Test]
        public void Slide_FreeMove()
        {
            Vec2 p = MoveModel.Slide(Room(), new Vec2(3.5f, 2.5f), new Vec2(0.1f, 0.2f), 0.3f);
            Assert.AreEqual(3.6f, p.X, 1e-4f);
            Assert.AreEqual(2.7f, p.Y, 1e-4f);
        }

        [Test]
        public void Slide_StopsAgainstAWall()
        {
            // Wall face at x=5, so the centre can reach 5 - radius.
            Vec2 p = MoveModel.Slide(Room(), new Vec2(4.6f, 2.5f), new Vec2(0.5f, 0f), 0.3f);
            Assert.AreEqual(4.7f, p.X, 0.01f);
            Assert.AreEqual(2.5f, p.Y, 1e-4f);
        }

        [Test]
        public void Slide_SlidesAlongTheWall()
        {
            Vec2 p = MoveModel.Slide(Room(), new Vec2(4.7f, 2.5f), new Vec2(0.2f, 0.2f), 0.3f);
            Assert.LessOrEqual(p.X, 4.7f + 0.01f);
            Assert.AreEqual(2.7f, p.Y, 1e-4f);
        }

        [Test]
        public void Slide_SlidesAlongTheOtherAxisToo()
        {
            // Along the bottom wall (y=1 face) while pushing down and right.
            Vec2 p = MoveModel.Slide(Room(), new Vec2(2.5f, 1.31f), new Vec2(0.2f, -0.2f), 0.3f);
            Assert.AreEqual(2.7f, p.X, 1e-4f);
            Assert.AreEqual(1.3f, p.Y, 0.015f);
        }

        [Test]
        public void Slide_CrateBlocks()
        {
            // The crate's lower face is at y=3, so the centre can reach 3 - radius.
            Vec2 p = MoveModel.Slide(Room(), new Vec2(2.5f, 2.4f), new Vec2(0f, 0.8f), 0.3f);
            Assert.AreEqual(2.7f, p.Y, 0.01f);
        }

        [Test]
        public void Slide_BigStep_DoesNotTunnelThroughAThinWall()
        {
            Vec2 p = MoveModel.Slide(Room(), new Vec2(4.5f, 2.5f), new Vec2(3f, 0f), 0.3f);
            Assert.LessOrEqual(p.X, 5f - 0.3f + 0.01f);
        }

        [Test]
        public void Slide_RunningAtTheWall_AtMaxTick_NeverEntersIt()
        {
            var map = Room();
            float step = Move.runSpeed * Move.maxTick;
            foreach (var dir in new[] { new Vec2(1f, 0f), new Vec2(1f, 0.3f), new Vec2(1f, -0.3f), new Vec2(0.4f, 1f) })
            {
                Vec2 p = new Vec2(3.5f, 2.5f);
                for (int i = 0; i < 200; i++)
                {
                    p = MoveModel.Slide(map, p, dir * (step / dir.Length), Move.radius);
                    Assert.LessOrEqual(p.X, 5f - Move.radius + 0.01f, "dir " + dir + " tick " + i);
                    Assert.IsFalse(map.IsBlocked(Cell.Of(p)), "dir " + dir + " tick " + i);
                }
            }
        }

        [Test]
        public void Slide_KeepsTheWholeCircleOutOfBlockedCells()
        {
            var map = Room();
            var rng = new Rng(3);
            Vec2 p = new Vec2(3.5f, 2.5f);
            for (int i = 0; i < 2000; i++)
            {
                var delta = new Vec2(rng.Range(-0.18f, 0.18f), rng.Range(-0.18f, 0.18f));
                p = MoveModel.Slide(map, p, delta, Move.radius);
                foreach (var c in new[] { Cell.Of(new Vec2(p.X - Move.radius + 0.001f, p.Y)), Cell.Of(new Vec2(p.X + Move.radius - 0.001f, p.Y)),
                                          Cell.Of(new Vec2(p.X, p.Y - Move.radius + 0.001f)), Cell.Of(new Vec2(p.X, p.Y + Move.radius - 0.001f)) })
                    Assert.IsFalse(map.IsBlocked(c), "step " + i + " at " + p);
            }
        }
    }
}
