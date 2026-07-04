using BottlePath.Model;

namespace BottlePath.Events
{
    public readonly struct PiecePlacedEvent
    {
        public PathPieceModel Piece { get; }

        public PiecePlacedEvent(PathPieceModel piece)
        {
            Piece = piece;
        }
    }
}
