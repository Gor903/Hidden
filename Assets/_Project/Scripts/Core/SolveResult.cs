using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    public sealed class SolveResult
    {
        static readonly Cell[] NoRoute = Array.Empty<Cell>();

        public bool Solvable => Route.Count > 0;
        // One cell per walking step from the start; a wait repeats the cell. Empty when there is no route.
        public IReadOnlyList<Cell> Route { get; }
        public float Seconds { get; }
        public int VisibilityTests { get; }

        public SolveResult(IReadOnlyList<Cell> route, float seconds, int visibilityTests)
        {
            Route = route ?? NoRoute;
            Seconds = seconds;
            VisibilityTests = visibilityTests;
        }
    }
}
