using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    public sealed class GridMap
    {
        readonly TileKind[] tiles;
        readonly List<Cell> exits = new List<Cell>();

        public int Width { get; }
        public int Height { get; }
        // (-1, -1) when the map has no start tile.
        public Cell Start { get; private set; } = new Cell(-1, -1);
        public IReadOnlyList<Cell> Exits => exits;

        GridMap(int width, int height)
        {
            Width = width;
            Height = height;
            tiles = new TileKind[width * height];
        }

        // Rows are listed top first; '#' wall, '.' floor, 'C' crate, 's' shadow, 'P' start, 'E' exit.
        public static GridMap Parse(string[] rowsTopFirst)
        {
            if (rowsTopFirst == null || rowsTopFirst.Length == 0) throw new ArgumentException("Map has no rows.");
            int width = rowsTopFirst[0].Length;
            if (width == 0) throw new ArgumentException("Map rows are empty.");
            var map = new GridMap(width, rowsTopFirst.Length);
            for (int row = 0; row < rowsTopFirst.Length; row++)
            {
                string line = rowsTopFirst[row];
                if (line == null || line.Length != width)
                    throw new ArgumentException("Map row " + row + " is not " + width + " wide.");
                int y = map.Height - 1 - row;
                for (int x = 0; x < width; x++)
                {
                    TileKind kind = KindOf(line[x], row, x);
                    map.tiles[y * width + x] = kind;
                    if (kind == TileKind.Start) map.Start = new Cell(x, y);
                    else if (kind == TileKind.Exit) map.exits.Add(new Cell(x, y));
                }
            }
            return map;
        }

        static TileKind KindOf(char c, int row, int column)
        {
            switch (c)
            {
                case '#': return TileKind.Wall;
                case '.': return TileKind.Floor;
                case 'C': return TileKind.Crate;
                case 's': return TileKind.Shadow;
                case 'P': return TileKind.Start;
                case 'E': return TileKind.Exit;
                default: throw new ArgumentException("Unknown map character '" + c + "' at row " + row + ", column " + column + ".");
            }
        }

        public bool Contains(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        public TileKind At(Cell c) => Contains(c) ? tiles[c.Y * Width + c.X] : TileKind.Wall;

        public bool IsBlocked(Cell c)
        {
            TileKind k = At(c);
            return k == TileKind.Wall || k == TileKind.Crate;
        }

        public bool IsShadow(Cell c) => At(c) == TileKind.Shadow;

        public bool IsExit(Cell c) => Contains(c) && At(c) == TileKind.Exit;
    }
}
