using System;

namespace Hidden.Core
{
    // The ten cells along the corridor; room 0 is the player's, even rooms are on the left and the rows run from the top.
    public sealed class PrisonMap
    {
        public const int Rooms = 10;
        public const int Corridor = -1;
        // From the corridor's column to the free place inside the door and to whoever lives there.
        const int SpotSteps = 2;
        const int PrisonerSteps = 3;
        const int BedSteps = 5;

        readonly int column;
        readonly float halfWidth;
        readonly int[] doorRows = new int[Rooms / 2];

        // Where people walk.
        public GridMap Floor { get; }
        // What the guard knows: the corridor alone, so he never looks or walks into a cell.
        public GridMap Sight { get; }
        public float CorridorX => column + 0.5f;
        // Drawn corridor width over the sight map's single column.
        public float Widening => halfWidth * 2f;
        public Vec2 Home => Floor.Start.Center;
        // The player's bed fills the whole outer wall of his cell, so its column says where it is.
        public float BedX => column - BedSteps + 0.5f;
        public Vec2 PatrolTop { get; }
        public Vec2 PatrolBottom { get; }

        public PrisonMap(PrisonConfig config)
        {
            Floor = GridMap.Parse(config.map);
            column = Floor.Width / 2;
            halfWidth = config.corridorHalfWidth;
            int rows = 0;
            int top = -1;
            int bottom = -1;
            for (int y = Floor.Height - 1; y >= 0; y--)
            {
                if (Floor.IsBlocked(new Cell(column, y))) continue;
                if (top < 0) top = y;
                bottom = y;
                bool left = !Floor.IsBlocked(new Cell(column - 1, y));
                if (left != !Floor.IsBlocked(new Cell(column + 1, y))) throw new ArgumentException("Prison doors come in pairs.");
                if (!left) continue;
                if (rows == doorRows.Length) throw new ArgumentException("The prison has too many doors.");
                doorRows[rows++] = y;
            }
            if (rows != doorRows.Length) throw new ArgumentException("The prison needs " + Rooms + " cells.");
            if (RoomAt(Home) != 0) throw new ArgumentException("The player lives in the first cell.");
            PatrolTop = new Cell(column, top).Center;
            PatrolBottom = new Cell(column, bottom).Center;
            Sight = GridMap.Parse(CorridorOnly(config.map, column));
        }

        static string[] CorridorOnly(string[] map, int column)
        {
            var rows = new string[map.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = new string('#', column) + map[i][column] + new string('#', map[i].Length - column - 1);
            return rows;
        }

        // The cell a place belongs to, its doorway included, or Corridor.
        public int RoomAt(Vec2 at)
        {
            if (Math.Abs(at.X - CorridorX) < halfWidth) return Corridor;
            int row = 0;
            while (row < doorRows.Length - 1 && at.Y < doorRows[row]) row++;
            return row * 2 + (at.X < CorridorX ? 0 : 1);
        }

        // The free place just inside a cell's door.
        public Vec2 Spot(int room) => Beside(room, SpotSteps);

        public Vec2 Prisoner(int room) => Beside(room, PrisonerSteps);

        public Vec2 Door(int room) => Beside(room, 1);

        Vec2 Beside(int room, int steps) => new Cell(column + (room % 2 == 0 ? -steps : steps), doorRows[room / 2]).Center;

        // The drawn corridor is wider than the guard's one column, so a place in it is squeezed to match what is drawn.
        public Vec2 ToSight(Vec2 at) => new Vec2(CorridorX + (at.X - CorridorX) / Widening, at.Y);
    }
}
