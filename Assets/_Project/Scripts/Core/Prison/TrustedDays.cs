using System;

namespace Hidden.Core
{
    // Days since 1970 in UTC, the same for every time zone, because the zone is the phone owner's to change.
    public sealed class TrustedDays : IDaySource
    {
        // Asking crosses into Java, so it is done now and then, not on every frame that reads the day.
        public const double UnknownAskSeconds = 0.5;
        public const double KnownAskSeconds = 5;
        public const double ReconnectSeconds = 30;

        const long MillisPerDay = 86400000;

        readonly ITrustedClock clock;
        // Only spaces the questions out; no day is ever made from it.
        readonly Func<double> elapsedSeconds;
        double nextAsk = double.NegativeInfinity;
        double nextConnect = double.NegativeInfinity;
        int? day;

        public TrustedDays(ITrustedClock clock, Func<double> elapsedSeconds)
        {
            this.clock = clock;
            this.elapsedSeconds = elapsedSeconds;
        }

        public int? Today
        {
            get
            {
                double now = elapsedSeconds();
                if (now < nextAsk) return day;
                Ask(now);
                nextAsk = now + (day.HasValue ? KnownAskSeconds : UnknownAskSeconds);
                return day;
            }
        }

        void Ask(double now)
        {
            ClockState state = clock.State;
            // A connection that is still not there by now may never answer, so it is dropped for a new one.
            if (state != ClockState.Ready && now >= nextConnect)
            {
                nextConnect = now + ReconnectSeconds;
                clock.Connect();
            }
            if (state != ClockState.Ready) return;
            long? millis = clock.UnixMillis();
            if (!(millis > 0)) return;
            long found = Math.Min(millis.Value / MillisPerDay, int.MaxValue);
            // A day once reached stays reached, even if the service falls silent or corrects itself backwards.
            if (!day.HasValue || found > day.Value) day = (int)found;
        }
    }
}
