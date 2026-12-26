using System.Collections.Generic;

namespace Hidden.Core
{
    // What one open bubble holds, all of it fixed when the bubble is raised; made once per prisoner and filled anew, so raising one allocates nothing.
    public sealed class Offer
    {
        public const int ClueCount = 3;

        internal readonly Clue[] ClueList = new Clue[ClueCount];

        public LetterKind Kind { get; internal set; }
        // A small job: which one. He learns it only when it opens.
        public string Job { get; internal set; } = JobCatalogue.Laundry;
        // Help: the thing, the level it is hidden in and what bringing it pays.
        public string Thing { get; internal set; }
        public string Level { get; internal set; }
        public int Pay { get; internal set; }
        // Loan: the outcome is decided here, before any money is given, and the clues point to it.
        internal bool WillPay { get; set; }
        public IReadOnlyList<Clue> Clues => ClueList;
    }
}
