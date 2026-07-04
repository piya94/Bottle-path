using System.Collections.Generic;

namespace BottlePath.Model
{
    public static class PiecePlacementValidator
    {
        public static bool IsPlaceableCell(in Cell cell) =>
            cell.Type == CellType.Empty && !cell.HasOccupant;

        public static bool CanOccupyCells(
            GridModel grid,
            IEnumerable<GridPos> cells,
            int ignoredPieceId = Cell.None)
        {
            foreach (var position in cells)
            {
                if (!grid.TryGet(position, out Cell cell))
                    return false;

                if (!IsPlaceableCell(in cell))
                    return false;

                if (cell.HasOccupant && cell.OccupantPieceId != ignoredPieceId)
                    return false;
            }

            return true;
        }

        public static bool CanPlacePiece(GridModel grid, PathPieceModel piece, GridPos anchorPosition)
        {
            piece.SetAnchorPosition(anchorPosition);
            return CanOccupyCells(grid, piece.GetOccupiedCells(), piece.Id);
        }
    }
}
