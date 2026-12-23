using System.Collections.Generic;

namespace Hidden.Core
{
    public static class GridPath
    {
        const int Unvisited = -1;

        static readonly int[] Dx = { 1, -1, 0, 0 };
        static readonly int[] Dy = { 0, 0, 1, -1 };

        // Search buffers a caller keeps, so looking for a path every frame allocates nothing.
        public sealed class Scratch
        {
            internal readonly int[] CameFrom;
            internal readonly int[] Queue;

            public Scratch(GridMap map)
            {
                CameFrom = new int[map.Width * map.Height];
                Queue = new int[map.Width * map.Height];
            }
        }

        // Shortest 4-neighbour path from `from` to `to`, both included; false (and an empty result) when there is none.
        public static bool Find(GridMap map, Cell from, Cell to, List<Cell> result) =>
            Find(map, from, to, result, new Scratch(map));

        public static bool Find(GridMap map, Cell from, Cell to, List<Cell> result, Scratch scratch)
        {
            result.Clear();
            if (map.IsBlocked(from) || map.IsBlocked(to)) return false;

            int width = map.Width;
            int[] cameFrom = scratch.CameFrom;
            int[] queue = scratch.Queue;
            for (int i = 0; i < cameFrom.Length; i++) cameFrom[i] = Unvisited;
            int start = from.Y * width + from.X;
            int goal = to.Y * width + to.X;
            int head = 0;
            int tail = 0;
            cameFrom[start] = start;
            queue[tail++] = start;
            while (head < tail && cameFrom[goal] == Unvisited)
            {
                int cur = queue[head++];
                for (int i = 0; i < Dx.Length; i++)
                {
                    var next = new Cell(cur % width + Dx[i], cur / width + Dy[i]);
                    int index = next.Y * width + next.X;
                    if (map.IsBlocked(next) || cameFrom[index] != Unvisited) continue;
                    cameFrom[index] = cur;
                    queue[tail++] = index;
                }
            }
            if (cameFrom[goal] == Unvisited) return false;

            for (int c = goal; c != start; c = cameFrom[c]) result.Add(new Cell(c % width, c / width));
            result.Add(from);
            result.Reverse();
            return true;
        }
    }
}
