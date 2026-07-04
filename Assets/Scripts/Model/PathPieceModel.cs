using System;
using System.Collections.Generic;

namespace BottlePath.Model
{
    public sealed class PathPieceModel
    {
        private readonly Direction[] _baseConnections;

        public int Id { get; }
        public int ColorId { get; }
        public GridPos AnchorPosition { get; private set; }
        public int CellCount { get; }
        public int RotationSteps { get; private set; }
        public bool IsRotatable { get; }
        public bool ExtendsHorizontallyAtZeroRotation { get; }
        public IReadOnlyList<Direction> BaseConnections => _baseConnections;

        public PathPieceModel(
            int id,
            GridPos anchorPosition,
            IEnumerable<Direction> baseConnections,
            int cellCount,
            int colorId,
            bool extendsHorizontallyAtZeroRotation = true,
            bool isRotatable = true,
            int rotationSteps = 0)
        {
            if (baseConnections == null)
                throw new ArgumentNullException(nameof(baseConnections));
            if (cellCount < 1 || cellCount > 2)
                throw new ArgumentOutOfRangeException(nameof(cellCount), "Piece length must be 1 or 2.");

            Id = id;
            ColorId = colorId;
            AnchorPosition = anchorPosition;
            CellCount = cellCount;
            ExtendsHorizontallyAtZeroRotation = extendsHorizontallyAtZeroRotation;
            IsRotatable = isRotatable;
            RotationSteps = NormalizeRotation(rotationSteps);
            _baseConnections = NormalizeConnections(baseConnections);
        }

        public void SetAnchorPosition(GridPos anchorPosition)
        {
            AnchorPosition = anchorPosition;
        }

        public void RotateClockwise()
        {
            if (!IsRotatable)
                return;

            RotationSteps = NormalizeRotation(RotationSteps + 1);
        }

        public void SetRotation(int rotationSteps)
        {
            if (!IsRotatable)
                return;

            RotationSteps = NormalizeRotation(rotationSteps);
        }

        public Direction GetExtensionDirection()
        {
            var baseDirection = ExtendsHorizontallyAtZeroRotation
                ? Direction.East
                : Direction.North;

            return RotateDirection(baseDirection, RotationSteps);
        }

        public IEnumerable<GridPos> GetOccupiedCells()
        {
            var extensionDirection = GetExtensionDirection();

            for (var step = 0; step < CellCount; step++)
                yield return AnchorPosition.Offset(extensionDirection, step);
        }

        public int HoleCount => BottleHoleLayout.GetHoleCount(CellCount);

        public IEnumerable<PieceHoleSlot> GetHoleSlots() => BottleHoleLayout.GetHoleSlots(this);

        public bool TryGetHoleSlot(int holeIndex, out PieceHoleSlot slot)
        {
            foreach (var hole in GetHoleSlots())
            {
                if (hole.HoleIndex != holeIndex)
                    continue;

                slot = hole;
                return true;
            }

            slot = default;
            return false;
        }

        public bool HasConnection(Direction direction)
        {
            for (var i = 0; i < _baseConnections.Length; i++)
            {
                if (RotateDirection(_baseConnections[i], RotationSteps) == direction)
                    return true;
            }

            return false;
        }

        public IEnumerable<Direction> GetConnections()
        {
            for (var i = 0; i < _baseConnections.Length; i++)
                yield return RotateDirection(_baseConnections[i], RotationSteps);
        }

        private static Direction[] NormalizeConnections(IEnumerable<Direction> connections)
        {
            var unique = new HashSet<Direction>();

            foreach (var direction in connections)
                unique.Add(direction);

            var normalized = new Direction[unique.Count];
            unique.CopyTo(normalized);
            return normalized;
        }

        private static int NormalizeRotation(int rotationSteps)
        {
            var normalized = rotationSteps % 4;
            return normalized < 0 ? normalized + 4 : normalized;
        }

        private static Direction RotateDirection(Direction direction, int rotationSteps)
        {
            var value = ((int)direction + NormalizeRotation(rotationSteps)) % 4;
            return (Direction)value;
        }
    }
}
