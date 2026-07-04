using System;
using System.Collections.Generic;

namespace BottlePath.Model
{
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public int X { get; }
        public int Y { get; }

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPos Offset(Direction direction) =>
            new GridPos(X + direction.DeltaX(), Y + direction.DeltaY());

        public GridPos Offset(Direction direction, int steps) =>
            new GridPos(X + direction.DeltaX() * steps, Y + direction.DeltaY() * steps);

        public IEnumerable<(GridPos Position, Direction Direction)> Neighbors()
        {
            yield return (Offset(Direction.North), Direction.North);
            yield return (Offset(Direction.East), Direction.East);
            yield return (Offset(Direction.South), Direction.South);
            yield return (Offset(Direction.West), Direction.West);
        }

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPos other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(X, Y);

        public static bool operator ==(GridPos left, GridPos right) => left.Equals(right);

        public static bool operator !=(GridPos left, GridPos right) => !left.Equals(right);

        public override string ToString() => $"({X}, {Y})";
    }
}
