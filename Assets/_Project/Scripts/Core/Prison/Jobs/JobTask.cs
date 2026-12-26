namespace Hidden.Core
{
    // One run of any job: what is done of how much, and the clock; a job with a limit can end unpaid and be tried again.
    public abstract class JobTask
    {
        public abstract int Total { get; }
        public int Count { get; protected set; }
        public bool Done => Count >= Total;
        // Only a job with a limit ever sets it.
        public bool TimeUp { get; protected set; }
        public bool Over => Done || TimeUp;
        public float Seconds { get; private set; }
        // The whole seconds in the corner: counting up, or down in a job with a limit.
        public virtual int ClockSeconds => (int)Seconds;

        public void Tick(float dt)
        {
            if (Over) return;
            Seconds += dt;
            Advance(dt);
        }

        protected virtual void Advance(float dt)
        {
        }
    }
}
