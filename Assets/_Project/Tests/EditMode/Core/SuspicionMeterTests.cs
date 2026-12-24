using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class SuspicionMeterTests
    {
        static readonly SuspicionConfig Config = new SuspicionConfig();

        static SuspicionMeter Meter() => new SuspicionMeter(Config);

        [Test]
        public void StartsEmpty()
        {
            Assert.AreEqual(0f, Meter().Value);
        }

        [Test]
        public void Fills_InFillSeconds()
        {
            var meter = Meter();
            for (int i = 0; i < 80; i++) meter.Tick(1f, 0.01f);
            Assert.AreEqual(1f, meter.Value, 1e-3f);
        }

        [Test]
        public void Fills_ProportionallyBeforeFull()
        {
            var meter = Meter();
            meter.Tick(1f, 0.4f);
            Assert.AreEqual(0.5f, meter.Value, 1e-4f);
        }

        [Test]
        public void Fills_InProportionToTheExposure()
        {
            var meter = Meter();
            meter.Tick(0.5f, 0.4f);
            Assert.AreEqual(0.25f, meter.Value, 1e-4f);
        }

        [Test]
        public void Fills_NoFurtherThanTheCeiling()
        {
            var meter = Meter();
            for (int i = 0; i < 100; i++) meter.Tick(1f, 0.1f, Config.suspiciousAt);
            Assert.AreEqual(Config.suspiciousAt, meter.Value);
        }

        [Test]
        public void AValueAboveTheCeiling_IsHeld_NotLowered()
        {
            var meter = Meter();
            meter.Set(0.9f);
            meter.Tick(1f, 0.1f, Config.suspiciousAt);
            Assert.AreEqual(0.9f, meter.Value);
        }

        [Test]
        public void Drains_InDrainSeconds()
        {
            var meter = Meter();
            meter.Fill();
            for (int i = 0; i < 150; i++) meter.Tick(0f, 0.01f);
            Assert.AreEqual(0f, meter.Value, 1e-3f);
        }

        [Test]
        public void Drains_ProportionallyBeforeEmpty()
        {
            var meter = Meter();
            meter.Fill();
            meter.Tick(0f, 0.75f);
            Assert.AreEqual(0.5f, meter.Value, 1e-4f);
        }

        [Test]
        public void ClampsAtOne()
        {
            var meter = Meter();
            meter.Tick(1f, 10f);
            Assert.AreEqual(1f, meter.Value);
        }

        [Test]
        public void ClampsAtZero()
        {
            var meter = Meter();
            meter.Tick(0f, 10f);
            Assert.AreEqual(0f, meter.Value);
        }

        [Test]
        public void Fill_SetsToOne()
        {
            var meter = Meter();
            meter.Fill();
            Assert.AreEqual(1f, meter.Value);
        }

        [TestCase(0.4f, 0.4f)]
        [TestCase(-3f, 0f)]
        [TestCase(7f, 1f)]
        public void Set_ClampsIntoRange(float input, float expected)
        {
            var meter = Meter();
            meter.Set(input);
            Assert.AreEqual(expected, meter.Value);
        }
    }
}
