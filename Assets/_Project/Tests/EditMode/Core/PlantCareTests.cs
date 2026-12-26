using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PlantCareTests
    {
        const float Tick = 1f / 60f;
        const int MostTurns = 100;
        const int MostTicks = 20000;

        static PlantCare New(ulong seed) => new PlantCare(new GardenConfig(), seed);

        // Goes from plant to plant with that many seconds between them; returns the seconds until it ended, or until the caps.
        static float Work(PlantCare job, float walkSeconds, Func<PlantCare, int> choose)
        {
            for (int turn = 0; turn < MostTurns && !job.Over; turn++)
            {
                job.Pour(-1);
                for (float t = 0f; t < walkSeconds && !job.Over; t += Tick) job.Tick(Tick);
                if (job.Over) break;
                int plant = choose(job);
                job.Pour(plant);
                for (int i = 0; i < MostTicks && !job.Over && !job.Watered(plant); i++) job.Tick(Tick);
            }
            return job.Seconds;
        }

        [Test]
        public void ACalmGardener_WhoGoesToTheShortestBar_SavesEveryPlant()
        {
            for (ulong seed = 0; seed < 100; seed++)
            {
                PlantCare job = New(seed);
                float seconds = Work(job, 1.2f, j => j.Next);
                Assert.IsTrue(job.Done && !job.TimeUp, "seed " + seed);
                Assert.That(seconds, Is.InRange(15f, 32f));
                if (seed == 0) Console.WriteLine("garden, a calm gardener: " + seconds);
            }
        }

        [Test]
        public void WhoeverWatersInAnyOrder_MostlyLosesOne()
        {
            int lost = 0;
            for (ulong seed = 0; seed < 100; seed++)
            {
                PlantCare job = New(seed);
                Work(job, 1.2f, j => Enumerable.Range(0, j.Total).First(i => !j.Watered(i)));
                if (job.TimeUp) lost++;
            }
            Assert.Greater(lost, 60, "the bars have to matter");
        }

        [Test]
        public void LeftAlone_TheFirstOneDries_AndEndsIt()
        {
            PlantCare job = New(4);
            int first = job.Next;
            Assert.AreEqual(6, job.ClockSeconds);
            job.Tick(5f);
            Assert.AreEqual(1, job.ClockSeconds);
            Assert.IsFalse(job.Over);
            job.Tick(1.01f);
            Assert.IsTrue(job.TimeUp && job.Dry(first));
            Assert.AreEqual(1, Enumerable.Range(0, job.Total).Count(job.Dry));
            Assert.AreEqual(0, job.Count);
        }

        [Test]
        public void WhileItIsWatered_APlantDoesNotDry_AndKeepsWhatItGot()
        {
            PlantCare job = New(4);
            int first = job.Next;
            float moist = job.Moist(first);
            job.Pour(first);
            job.Tick(0.8f);
            Assert.AreEqual(moist, job.Moist(first));
            Assert.AreEqual(0.5f, job.Water(first), 1e-3f);

            job.Pour(-1);
            job.Tick(1f);
            Assert.Less(job.Moist(first), moist);
            Assert.AreEqual(0.5f, job.Water(first), 1e-3f);

            job.Pour(first);
            job.Tick(0.81f);
            Assert.IsTrue(job.Watered(first));
            Assert.AreEqual(1, job.Count);
            Assert.AreNotEqual(first, job.Next);
            job.Tick(1f);
            Assert.AreEqual(1, job.Count, "watered only once");
        }

        [Test]
        public void TheSeed_DecidesWhoDriesWhen_AndTheShortestBarIsTheNext()
        {
            string Order(PlantCare job) => string.Join(",", Enumerable.Range(0, job.Total).OrderBy(job.Moist));
            Assert.AreEqual(Order(New(1)), Order(New(1)));
            Assert.AreNotEqual(Order(New(1)), Order(New(2)));
            PlantCare one = New(1);
            Assert.AreEqual(Enumerable.Range(0, one.Total).OrderBy(one.Moist).First(), one.Next);
            Assert.AreEqual(1f, Enumerable.Range(0, one.Total).Max(one.Moist), 1e-4f);
        }

        [Test]
        public void TheClock_ShowsWhatDriesNext_NotThePlantBeingWatered()
        {
            PlantCare job = New(4);
            job.Pour(job.Next);
            job.Tick(1f);
            Assert.AreEqual(8, job.ClockSeconds, "the second plant had nine and lost one; the watered one lost nothing");

            var alone = new PlantCare(new GardenConfig { plants = 1 }, 1);
            alone.Pour(0);
            alone.Tick(0.5f);
            Assert.AreEqual(6, alone.ClockSeconds, "nothing else can dry, so it shows the one being watered");
            alone.Tick(5f);
            Assert.IsTrue(alone.Done);
            Assert.AreEqual(6, alone.ClockSeconds, "a zero would look as if time ran out");
        }

        [Test]
        public void AfterTheTimeIsUp_OrAllAreWatered_NothingMovesAnyMore()
        {
            PlantCare dried = New(4);
            dried.Tick(100f);
            Assert.IsTrue(dried.TimeUp);
            float seconds = dried.Seconds;
            int next = dried.Next;
            float water = dried.Water(next);
            float moist = dried.Moist(next);
            dried.Pour(next);
            dried.Tick(2f);
            Assert.AreEqual(seconds, dried.Seconds);
            Assert.AreEqual(water, dried.Water(next));
            Assert.AreEqual(moist, dried.Moist(next));
            Assert.AreEqual(0, dried.Count);

            var one = new PlantCare(new GardenConfig { plants = 1, firstSeconds = 1f, waterSeconds = 1f }, 1);
            one.Pour(0);
            one.Tick(2f);
            Assert.IsTrue(one.Done && !one.TimeUp, "the last plant flowering is the end, and nothing dries after it");
            float done = one.Seconds;
            one.Tick(50f);
            Assert.AreEqual(done, one.Seconds);
            Assert.IsFalse(one.TimeUp);
        }

        // Margins far wider than any rounding, so only the rule's own slack decides.
        [Test]
        public void ATraceOfWaterOrTime_IsEnough_ToCountAsWateredOrDry()
        {
            var watered = new PlantCare(new GardenConfig { plants = 1, firstSeconds = 5f, waterSeconds = 1f }, 1);
            watered.Pour(0);
            watered.Tick(0.99995f);
            Assert.IsTrue(watered.Watered(0) && watered.Done);

            var dry = new PlantCare(new GardenConfig { plants = 1, firstSeconds = 1f, waterSeconds = 1f }, 1);
            dry.Tick(0.99995f);
            Assert.IsTrue(dry.Dry(0) && dry.TimeUp);
        }

        [Test]
        public void ACanOverNoPlant_OrOneThatIsNotThere_DoesNothing()
        {
            PlantCare job = New(4);
            job.Pour(job.Total);
            Assert.DoesNotThrow(() => job.Tick(1f));
            job.Pour(-7);
            Assert.DoesNotThrow(() => job.Tick(1f));
            for (int i = 0; i < job.Total; i++) Assert.AreEqual(0f, job.Water(i));
        }
    }
}
