using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LevelNeedsDefTests
    {
        static void Refused(LevelDef def, string because) => StringAssert.Contains(because, string.Join("; ", def.Validate()));

        static LevelDef Needing(params NeedDef[] needs)
        {
            LevelDef def = LaterLevels.Four();
            def.needs = needs;
            return def;
        }

        [Test]
        public void WhatTheLevelCheckCannotPlay_IsRefused()
        {
            var bottle = new NeedDef { id = "bottle", count = 1 };
            Refused(Needing(new NeedDef { id = "ladder", count = 1 }), "unknown item 'ladder'");
            Refused(Needing(bottle, new NeedDef { id = "gun", count = 1 }), "cannot use");
            Refused(Needing(bottle, bottle), "twice");
            Refused(Needing(new NeedDef { id = "bottle", count = 2 }), "exactly one");
            Refused(Needing(new NeedDef { id = "jammer", count = 1 }), "no bottle");
            CollectionAssert.IsEmpty(Needing(bottle).Validate());
        }

        [Test]
        public void ALure_IsNeeded_AndMustBeOpenFloor()
        {
            LevelDef def = LaterLevels.Four();
            def.lures = null;
            Refused(def, "no lure");
            def.lures = new[] { new CellDef { x = 0, y = 0 } };
            Refused(def, "lure " + new Cell(0, 0) + " is blocked");
        }

        [Test]
        public void ANegativeSweep_IsRefused()
        {
            LevelDef def = LaterLevels.Four();
            def.slots[2].mounts[0].sweep = -1f;
            Refused(def, "negative sweep");
        }

        [Test]
        public void ACameraWithItsOwnSweep_StaysInsideIt_AndTheOthersKeepTheConfigs()
        {
            var config = new StealthConfig();
            Assert.IsTrue(FourProof.Generator().TryGenerate(1, out GeneratedLevel four));
            Assert.AreEqual(6f, WidestSwing(four.Enemies[2], -108f), 0.1f);
            Assert.IsTrue(new LevelGenerator(LevelOne.Def(), config).TryGenerate(1, out GeneratedLevel one));
            foreach (MountDef mount in LevelOne.Def().slots[1].mounts)
                if (new Vec2(mount.x, mount.y).Equals(one.Enemies[1].Motion.PoseAt(0f).Position))
                    Assert.AreEqual(config.camera.sweepDegrees, WidestSwing(one.Enemies[1], mount.facing), 0.2f);
        }

        static float WidestSwing(EnemySpec camera, float middle)
        {
            float widest = 0f;
            for (float t = 0f; t < 20f; t += 0.02f) widest = System.Math.Max(widest, System.Math.Abs(Angles.Delta(middle, camera.Motion.PoseAt(t).Facing)));
            return widest;
        }
    }
}
