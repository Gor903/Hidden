namespace Hidden.Core
{
    // One thrown thing on its way; it is reused once it is down, so a second throw allocates nothing.
    public sealed class Flight
    {
        float seconds;
        float duration;

        public KitItem Item { get; private set; }
        public Vec2 From { get; private set; }
        public Vec2 To { get; private set; }
        public bool Flying { get; private set; }
        // Goes up by one each time it comes down, which tells a view that it did.
        public int Landings { get; private set; }
        public float Progress => duration > 0f ? seconds / duration : 1f;

        internal void Start(KitItem item, Vec2 from, Vec2 to, float duration)
        {
            Item = item;
            From = from;
            To = to;
            this.duration = duration;
            seconds = 0f;
            Flying = true;
        }

        // True on the tick it comes down.
        internal bool Tick(float dt)
        {
            if (!Flying) return false;
            seconds += dt;
            if (seconds < duration) return false;
            seconds = duration;
            Flying = false;
            Landings++;
            return true;
        }
    }
}
