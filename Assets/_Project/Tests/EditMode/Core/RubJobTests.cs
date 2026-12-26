using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The two jobs that are rubbed clean: dishes, against the clock, and the floor.
    public class RubJobTests
    {
        const float Tick = 1f / 60f;
        // A calm thumb: its speed in the concept's pixels a second, and the wait before each spot.
        const float ThumbSpeed = 1600f;
        const float ReachSeconds = 0.4f;

        static RubSpots One(float passes = 3f) => new RubSpots(new[] { new Vec2(0f, 0f) }, new[] { 50f }, 50f, passes);

        [Test]
        public void SoManyStrokesAcross_RemoveASpot_InHoweverManySteps()
        {
            RubSpots whole = One();
            RubSpots steps = One();
            for (int pass = 0; pass < 3; pass++)
            {
                Assert.AreEqual(0, whole.Gone);
                Assert.AreEqual(1f - pass / 3f, whole.Left(0), 1e-3f);
                whole.Rub(new Vec2(-500f, 0f), new Vec2(500f, 0f));
                for (int i = 0; i < 100; i++) steps.Rub(new Vec2(-500f + 10f * i, 0f), new Vec2(-490f + 10f * i, 0f));
                Assert.AreEqual(whole.Left(0), steps.Left(0), 1e-3f);
            }
            Assert.AreEqual(1, whole.Gone);
            Assert.AreEqual(1, steps.Gone);
            Assert.AreEqual(0f, whole.Left(0));
            whole.Rub(new Vec2(-500f, 0f), new Vec2(500f, 0f));
            Assert.AreEqual(1, whole.Gone, "gone only once");
        }

        [Test]
        public void MissingTheSpot_OrStandingStill_DoesNothing()
        {
            RubSpots spots = One();
            spots.Rub(new Vec2(-500f, 101f), new Vec2(500f, 101f));
            spots.Rub(new Vec2(200f, 0f), new Vec2(500f, 0f));
            for (int i = 0; i < 100; i++) spots.Rub(new Vec2(0f, 0f), new Vec2(0f, 0f));
            Assert.AreEqual(1f, spots.Left(0));
        }

        [Test]
        public void EverySpot_LiesOnItsPlate_AndOnTheFloor_ApartFromTheOthers()
        {
            var config = new JobsConfig();
            for (ulong seed = 0; seed < 200; seed++)
            {
                var dishes = new DishWash(config.dishes, seed);
                Assert.AreEqual(config.dishes.spots, dishes.Plate.Total);
                for (int i = 0; i < dishes.Plate.Total; i++) Assert.LessOrEqual(dishes.Plate.At(i).Length + dishes.Plate.Radius(i), DishWash.PlateRadius);

                RubSpots floor = new FloorMop(config.cleaning, seed).Spots;
                for (int i = 0; i < floor.Total; i++)
                {
                    float r = floor.Radius(i);
                    Assert.IsTrue(floor.At(i).X >= r && floor.At(i).Y >= r && floor.At(i).X <= FloorMop.Width - r && floor.At(i).Y <= FloorMop.Height - r);
                    for (int j = 0; j < i; j++) Assert.Greater(Vec2.Distance(floor.At(i), floor.At(j)), r, "seed " + seed);
                }
            }
        }

        static string Places(RubSpots spots) => string.Join(";", Enumerable.Range(0, spots.Total).Select(i => spots.At(i).X + "," + spots.At(i).Y));

        [Test]
        public void TheSeed_DecidesTheSpots()
        {
            var config = new JobsConfig();
            Assert.AreEqual(Places(new FloorMop(config.cleaning, 1).Spots), Places(new FloorMop(config.cleaning, 1).Spots));
            Assert.AreNotEqual(Places(new FloorMop(config.cleaning, 1).Spots), Places(new FloorMop(config.cleaning, 2).Spots));
            Assert.AreEqual(Places(new DishWash(config.dishes, 1).Plate), Places(new DishWash(config.dishes, 1).Plate));
            Assert.AreNotEqual(Places(new DishWash(config.dishes, 1).Plate), Places(new DishWash(config.dishes, 2).Plate));
        }

        // Rubs each spot left and right at the thumb's speed; returns the seconds it took.
        static float Work(JobTask task, Func<RubSpots> spots, Action<Vec2, Vec2> rub, float reach)
        {
            while (!task.Over)
            {
                RubSpots now = spots();
                int spot = Enumerable.Range(0, now.Total).First(i => now.Left(i) > 0f);
                for (float t = 0f; t < ReachSeconds; t += Tick) task.Tick(Tick);
                float half = now.Radius(spot) + reach;
                Vec2 middle = now.At(spot);
                float x = -half;
                float way = 1f;
                while (!task.Over && spots() == now && now.Left(spot) > 0f)
                {
                    float next = x + way * ThumbSpeed * Tick;
                    if (Math.Abs(next) >= half) way = -way;
                    next = Math.Max(-half, Math.Min(half, next));
                    rub(new Vec2(middle.X + x, middle.Y), new Vec2(middle.X + next, middle.Y));
                    x = next;
                    task.Tick(Tick);
                }
            }
            return task.Seconds;
        }

        [Test]
        public void ACalmThumb_WashesEverything_InTime_AndAnIdleOneDoesNot()
        {
            var config = new JobsConfig().dishes;
            float slowest = 0f;
            for (ulong seed = 0; seed < 50; seed++)
            {
                var dishes = new DishWash(config, seed);
                slowest = Math.Max(slowest, Work(dishes, () => dishes.Plate, (a, b) => dishes.Rub(a, b), config.reach));
                Assert.IsTrue(dishes.Done, "seed " + seed);
            }
            Assert.That(slowest, Is.InRange(18f, config.seconds - 3f));
            Console.WriteLine("dishes, slowest calm thumb: " + slowest);

            var idle = new DishWash(config, 1);
            Assert.AreEqual((int)config.seconds, idle.ClockSeconds);
            for (float t = 0f; t < config.seconds + 1f; t += Tick) idle.Tick(Tick);
            Assert.IsTrue(idle.TimeUp && !idle.Done);
            Assert.AreEqual(0, idle.ClockSeconds);
            for (int pass = 0; pass < 100; pass++)
                for (int i = 0; i < idle.Plate.Total; i++) idle.Rub(idle.Plate.At(i) + new Vec2(-200f, 0f), idle.Plate.At(i) + new Vec2(200f, 0f));
            Assert.AreEqual(0, idle.Count, "too late to wash");
            Assert.AreEqual(1f, idle.Plate.Left(0));
            float ended = idle.Seconds;
            idle.Tick(1f);
            Assert.AreEqual(ended, idle.Seconds);
        }

        [Test]
        public void TheLastPlate_BeatsTheClock()
        {
            var dishes = new DishWash(new DishesConfig { plates = 1, seconds = 1f }, 3);
            RubSpots plate = dishes.Plate;
            for (int pass = 0; pass < 100 && !dishes.Done; pass++)
                for (int i = 0; i < plate.Total; i++) dishes.Rub(plate.At(i) + new Vec2(-200f, 0f), plate.At(i) + new Vec2(200f, 0f));
            Assert.IsTrue(dishes.Done);
            dishes.Tick(5f);
            Assert.IsFalse(dishes.TimeUp);
        }

        [Test]
        public void TheFloor_TakesACalmThumbAboutHalfAMinute_AndNeverRunsOut()
        {
            var config = new JobsConfig().cleaning;
            for (ulong seed = 0; seed < 50; seed++)
            {
                var floor = new FloorMop(config, seed);
                float seconds = Work(floor, () => floor.Spots, floor.Rub, config.reach);
                Assert.IsTrue(floor.Done);
                Assert.That(seconds, Is.InRange(15f, 35f));
                if (seed == 0) Console.WriteLine("floor, a calm thumb: " + seconds);
            }
            var idle = new FloorMop(config, 1);
            idle.Tick(1000f);
            Assert.IsFalse(idle.Over);
            Assert.Throws<ArgumentException>(() => new FloorMop(new CleaningConfig { spots = FloorMop.MostSpots + 1 }, 1));
        }
    }
}
