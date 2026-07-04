using System.Collections.Generic;
using UnityEngine;

namespace BottlePath.Model
{
    public static class BottleHoleLayout
    {
        public const int HolesPerCell = 4;

        public static int GetHoleCount(int cellCount) => cellCount * HolesPerCell;

        /// <summary>
        /// Local XZ offsets inside one grid cell for the 4 bottle holes (2x2 layout).
        /// Index 0..3: top-left, top-right, bottom-left, bottom-right.
        /// </summary>
        public static Vector2 GetLocalOffsetInCell(int slotInCell, float cellSize)
        {
            var quarter = cellSize * 0.25f;
            return slotInCell switch
            {
                0 => new Vector2(-quarter, quarter),
                1 => new Vector2(quarter, quarter),
                2 => new Vector2(-quarter, -quarter),
                3 => new Vector2(quarter, -quarter),
                _ => Vector2.zero
            };
        }

        public static int GetCellIndex(int holeIndex) => holeIndex / HolesPerCell;

        public static int GetSlotInCell(int holeIndex) => holeIndex % HolesPerCell;

        /// <summary>
        /// The one or two cell edges a hole touches, derived from its actual local offset
        /// (and the piece rotation). A bottle can only drop into a hole by crossing one of
        /// these edges from the neighbouring grid cell on that side.
        /// </summary>
        public static IEnumerable<Direction> GetHoleEdgeDirections(int slotInCell, int rotationSteps)
        {
            var offset = RotateLocalOffset(GetLocalOffsetInCell(slotInCell, 1f), rotationSteps);
            const float eps = 0.001f;

            if (offset.x < -eps) yield return Direction.West;
            if (offset.x > eps) yield return Direction.East;
            if (offset.y > eps) yield return Direction.North;
            if (offset.y < -eps) yield return Direction.South;
        }

        private static Vector2 RotateLocalOffset(Vector2 offset, int rotationSteps)
        {
            var normalized = ((rotationSteps % 4) + 4) % 4;
            return normalized switch
            {
                1 => new Vector2(offset.y, -offset.x),
                2 => new Vector2(-offset.x, -offset.y),
                3 => new Vector2(-offset.y, offset.x),
                _ => offset
            };
        }

        public static IEnumerable<PieceHoleSlot> GetHoleSlots(PathPieceModel piece)
        {
            var holeCount = GetHoleCount(piece.CellCount);
            var cellIndex = 0;
            var extensionDirection = piece.GetExtensionDirection();

            foreach (var gridCell in piece.GetOccupiedCells())
            {
                for (var slot = 0; slot < HolesPerCell; slot++)
                {
                    var holeIndex = cellIndex * HolesPerCell + slot;
                    if (holeIndex >= holeCount)
                        yield break;

                    yield return new PieceHoleSlot(holeIndex, cellIndex, slot, gridCell, extensionDirection);
                }

                cellIndex++;
            }
        }
    }

    public readonly struct PieceHoleSlot
    {
        public int HoleIndex { get; }
        public int CellIndex { get; }
        public int SlotInCell { get; }
        public GridPos GridCell { get; }
        public Direction PieceExtensionDirection { get; }

        public PieceHoleSlot(
            int holeIndex,
            int cellIndex,
            int slotInCell,
            GridPos gridCell,
            Direction pieceExtensionDirection)
        {
            HoleIndex = holeIndex;
            CellIndex = cellIndex;
            SlotInCell = slotInCell;
            GridCell = gridCell;
            PieceExtensionDirection = pieceExtensionDirection;
        }
    }
}
