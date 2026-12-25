namespace Hidden.Core
{
    // Which prisoners ask for a job right now; only time spent on the home screen brings a new one.
    public sealed class Letters
    {
        readonly PrisonConfig config;
        readonly Rng rng;
        readonly bool[] open = new bool[PrisonMap.Rooms];
        float untilNext;

        public int Count { get; private set; }

        public Letters(PrisonConfig config, Rng rng)
        {
            this.config = config;
            this.rng = rng;
            untilNext = config.firstLetterSeconds;
        }

        public bool Open(int room) => open[room];

        // Nobody asks while the player already stands in his cell.
        public void Tick(float dt, int playerRoom)
        {
            if (Count >= config.lettersAtOnce) return;
            untilNext -= dt;
            if (untilNext > 0f) return;
            int free = 0;
            for (int room = 1; room < open.Length; room++)
                if (CanAsk(room, playerRoom)) free++;
            if (free == 0) return;
            int pick = rng.Next(free);
            for (int room = 1; room < open.Length; room++)
            {
                if (!CanAsk(room, playerRoom) || pick-- > 0) continue;
                open[room] = true;
                break;
            }
            Count++;
            untilNext = rng.Range(config.letterMinSeconds, config.letterMaxSeconds);
        }

        bool CanAsk(int room, int playerRoom) => !open[room] && room != playerRoom;

        public void Remove(int room)
        {
            if (!open[room]) return;
            open[room] = false;
            Count--;
        }
    }
}
