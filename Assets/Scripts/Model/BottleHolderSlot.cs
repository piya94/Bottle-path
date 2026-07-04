namespace BottlePath.Model
{
    /// <summary>
    /// One bottle hole on a placed holder piece. Bottles move to these positions.
    /// </summary>
    public readonly struct BottleHolderSlot
    {
        public int SlotId { get; }
        public int PieceId { get; }
        public int HoleIndex { get; }
        public GridPos GridCell { get; }
        public int SlotInCell { get; }
        public bool IsFilled { get; }

        public BottleHolderSlot(
            int slotId,
            int pieceId,
            int holeIndex,
            GridPos gridCell,
            int slotInCell,
            bool isFilled = false)
        {
            SlotId = slotId;
            PieceId = pieceId;
            HoleIndex = holeIndex;
            GridCell = gridCell;
            SlotInCell = slotInCell;
            IsFilled = isFilled;
        }
    }
}
