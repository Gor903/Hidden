namespace Hidden.Core
{
    // Off covers both "never asked" and "failed"; either way the next step is to connect again.
    public enum ClockState { Off, Connecting, Ready }
}
