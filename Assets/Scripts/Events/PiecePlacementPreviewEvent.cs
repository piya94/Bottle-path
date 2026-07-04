using BottlePath.Model;

namespace BottlePath.Events
{
    public readonly struct PiecePlacementPreviewEvent
    {
        public PathPieceModel Piece { get; }
        public GridPos AnchorPosition { get; }
        public bool IsValid { get; }

        public PiecePlacementPreviewEvent(PathPieceModel piece, GridPos anchorPosition, bool isValid)
        {
            Piece = piece;
            AnchorPosition = anchorPosition;
            IsValid = isValid;
        }
    }
}
