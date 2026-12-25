namespace Hidden.Core
{
    // A time the phone's owner cannot set; no member may throw, because a phone without the service is normal.
    public interface ITrustedClock
    {
        ClockState State { get; }

        void Connect();

        // Null while the service has had no signal since the phone started.
        long? UnixMillis();
    }
}
