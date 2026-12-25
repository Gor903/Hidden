using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class TrustedDaysTests
    {
        const long Day = 86400000;

        sealed class Clock : ITrustedClock
        {
            public ClockState Now;
            public ClockState AfterConnect = ClockState.Connecting;
            public long? Millis;
            public int Connects, Asks;

            public ClockState State => Now;

            public void Connect()
            {
                Connects++;
                Now = AfterConnect;
            }

            public long? UnixMillis()
            {
                Asks++;
                return Millis;
            }
        }

        Clock clock;
        double seconds;
        TrustedDays days;

        [SetUp]
        public void Make()
        {
            clock = new Clock();
            seconds = 0;
            days = new TrustedDays(clock, () => seconds);
        }

        // Asked on every frame of that many seconds, as home does.
        int? After(double wait)
        {
            double end = seconds + wait;
            int? last = days.Today;
            while (seconds < end)
            {
                seconds += 1.0 / 60;
                last = days.Today;
            }
            return last;
        }

        [Test]
        public void TheDay_IsKnownSoonAfterTheServiceAnswers()
        {
            Assert.IsNull(After(5));
            Assert.AreEqual(1, clock.Connects);
            clock.Now = ClockState.Ready;
            Assert.IsNull(After(5), "connected, but no signal since the phone started");
            clock.Millis = 20813 * Day + 5;
            Assert.AreEqual(20813, After(1));
        }

        [Test]
        public void Midnight_IsUtc_AndIsNoticedWhileTheGameRuns()
        {
            clock.Now = ClockState.Ready;
            clock.Millis = 20813 * Day + Day - 1;
            Assert.AreEqual(20813, days.Today);
            clock.Millis++;
            Assert.AreEqual(20814, After(TrustedDays.KnownAskSeconds + 1));
        }

        [Test]
        public void ADay_IsNeverTakenBack()
        {
            clock.Now = ClockState.Ready;
            clock.Millis = 20813 * Day;
            Assert.AreEqual(20813, days.Today);
            clock.Millis = 20000 * Day;
            Assert.AreEqual(20813, After(20));
            clock.Millis = null;
            Assert.AreEqual(20813, After(20));
            clock.Now = clock.AfterConnect = ClockState.Off;
            Assert.AreEqual(20813, After(20));
        }

        [TestCase(0L)]
        [TestCase(-5L)]
        public void ATimeThatCannotBe_IsNoDay(long millis)
        {
            clock.Now = ClockState.Ready;
            clock.Millis = millis;
            Assert.IsNull(After(3));
        }

        [Test]
        public void AFailedService_IsTriedAgain_NowAndThen()
        {
            clock.AfterConnect = ClockState.Off;
            Assert.IsNull(After(TrustedDays.ReconnectSeconds - 1));
            Assert.AreEqual(1, clock.Connects);
            After(2);
            Assert.AreEqual(2, clock.Connects);
            clock.AfterConnect = ClockState.Ready;
            clock.Millis = 7 * Day;
            Assert.AreEqual(7, After(TrustedDays.ReconnectSeconds + 1));
        }

        [Test]
        public void AServiceThatNeverAnswers_IsAskedAgain()
        {
            Assert.IsNull(After(TrustedDays.ReconnectSeconds - 1));
            Assert.AreEqual(1, clock.Connects, "a slow answer gets its time");
            After(2);
            Assert.AreEqual(2, clock.Connects);
        }

        [Test]
        public void ReadingItEveryFrame_AsksTheServiceRarely_AndAllocatesNothing()
        {
            clock.Now = ClockState.Ready;
            clock.Millis = 9 * Day;
            After(1);
            clock.Asks = 0;
            Assert.AreEqual(0L, Allocations.During(() => After(60)));
            Assert.LessOrEqual(clock.Asks, 60 / TrustedDays.KnownAskSeconds + 1);
        }
    }
}
