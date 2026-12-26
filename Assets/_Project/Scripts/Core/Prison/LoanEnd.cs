namespace Hidden.Core
{
    // How a loan ended: what came back, or what was lost to a lie.
    public readonly struct LoanEnd
    {
        public readonly int Room;
        public readonly bool Paid;
        public readonly int Amount;

        public LoanEnd(int room, bool paid, int amount)
        {
            Room = room;
            Paid = paid;
            Amount = amount;
        }
    }
}
