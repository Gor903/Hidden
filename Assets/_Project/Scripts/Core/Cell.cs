using System;

namespace Hidden.Core
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Vec2 Center => new Vec2(X + 0.5f, Y + 0.5f);

        public static Cell Of(Vec2 p) => new Cell((int)Math.Floor(p.X), (int)Math.Floor(p.Y));

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => X * 73856093 ^ Y * 19349663;
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => "[" + X + ", " + Y + "]";
    }
}
