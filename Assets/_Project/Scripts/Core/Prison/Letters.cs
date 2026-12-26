namespace Hidden.Core
{
    // Which prisoners ask for something right now, and for what; only time spent on the home screen brings a new one.
    public sealed class Letters
    {
        readonly PrisonConfig config;
        readonly Rng rng;
        // Null when everyone asks for a small job.
        readonly OfferMaker maker;
        readonly bool[] open = new bool[PrisonMap.Rooms];
        readonly Offer[] offers = new Offer[PrisonMap.Rooms];
        float untilNext;

        public int Count { get; private set; }

        public Letters(PrisonConfig config, Rng rng, OfferMaker maker = null)
        {
            this.config = config;
            this.rng = rng;
            this.maker = maker;
            for (int room = 0; room < offers.Length; room++) offers[room] = new Offer();
            untilNext = config.firstLetterSeconds;
        }

        public bool Open(int room) => open[room];

        // What his open bubble is about; it means nothing while he asks for nothing.
        public Offer Offer(int room) => offers[room];

        int AtOnce => config.lettersAtOnce - (maker == null ? 0 : maker.Kept);

        // Nobody asks while the player already stands in his cell.
        public void Tick(float dt, int playerRoom)
        {
            if (Count >= AtOnce) return;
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
                maker?.Fill(offers[room], room);
                break;
            }
            Count++;
            untilNext = rng.Range(config.letterMinSeconds, config.letterMaxSeconds);
        }

        bool CanAsk(int room, int playerRoom) => !open[room] && room != playerRoom && !(maker != null && maker.Busy(room));

        public void Remove(int room)
        {
            if (!open[room]) return;
            open[room] = false;
            Count--;
        }

        // One accepted offer answers every other of its kind.
        internal void RemoveAll(LetterKind kind)
        {
            for (int room = 1; room < open.Length; room++)
                if (offers[room].Kind == kind) Remove(room);
        }

        // For the editor's menu and the captures, which cannot wait for luck; false when the rules allow no such request now.
        public bool Ask(int room, LetterKind kind, bool willPay = true, string job = null)
        {
            if (maker == null || maker.Busy(room) || !maker.Can(kind, room) || !open[room] && Count >= AtOnce) return false;
            maker.Fill(offers[room], room, kind, willPay, job);
            if (!open[room]) Count++;
            open[room] = true;
            return true;
        }
    }
}
