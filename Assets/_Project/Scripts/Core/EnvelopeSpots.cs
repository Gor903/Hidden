using System.Collections.Generic;

namespace Hidden.Core
{
    // Where a level may hide its envelope: open floor or shadow the player can walk to without crossing the exit, some way from the start.
    public static class EnvelopeSpots
    {
        // A stream of its own, so the envelope never changes the enemies a seed gives.
        const ulong Salt = 0x454E56454C4F5045UL;

        public static Cell[] In(GridMap map, int minSteps)
        {
            var spots = new List<Cell>();
            var path = new List<Cell>();
            var scratch = new GridPath.Scratch(map);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    TileKind kind = map.At(cell);
                    if (kind != TileKind.Floor && kind != TileKind.Shadow) continue;
                    if (GridPath.Find(map, map.Start, cell, path, scratch) && path.Count > minSteps && !path.Exists(map.IsExit)) spots.Add(cell);
                }
            }
            return spots.ToArray();
        }

        // Null on a map with no such place, where the level simply has no envelope.
        public static Cell? Pick(Cell[] spots, ulong seed)
        {
            if (spots.Length == 0) return null;
            return spots[new Rng(seed ^ Salt).Next(spots.Length)];
        }
    }
}
