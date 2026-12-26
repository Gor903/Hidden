using System;

namespace Hidden.Core
{
    // The prison home: its map, the guard's walk and how often prisoners ask; distances are in cells.
    [Serializable]
    public class PrisonConfig
    {
        // Listed top first; the middle column is the corridor, C is furniture or a prisoner, and a gap beside the corridor is a door.
        public string[] map =
        {
            "#############",
            "#C..C#.#C..C#",
            "#C...#.#...C#",
            "#C.P.....C.C#",
            "######.######",
            "#C..C#.#C..C#",
            "#C...#.#...C#",
            "#C.C.....C.C#",
            "######.######",
            "#C..C#.#C..C#",
            "#C...#.#...C#",
            "#C.C.....C.C#",
            "######.######",
            "#C..C#.#C..C#",
            "#C...#.#...C#",
            "#C.C.....C.C#",
            "######.######",
            "#C..C#.#C..C#",
            "#C...#.#...C#",
            "#C.C.....C.C#",
            "#############",
        };
        // Bars are thinner than a grid cell, so the corridor looks and counts wider than its one column.
        public float corridorHalfWidth = 0.88f;
        public float patrolSpeed = 1.5f;
        public float patrolWaitSeconds = 1.5f;
        // How far along his first leg, away from the player's cell, the guard begins.
        public float patrolStart = 0.5f;
        public float reachDistance = 1.2f;
        // From the middle of the bed along the outer wall; a start inside it would open the gift by itself.
        public float bedReach = 1f;
        // How long home waits for the day before the bed says there is no internet.
        public float giftGraceSeconds = 3f;
        public float firstLetterSeconds = 3f;
        public float letterMinSeconds = 6f;
        public float letterMaxSeconds = 14f;
        public int lettersAtOnce = 5;
        // Pieces of each kind in the laundry job.
        public int laundryEach = 4;
        public JobsConfig jobs = new JobsConfig();
    }
}
