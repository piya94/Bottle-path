namespace BottlePath.Model
{
    public struct Cell
    {
        public const int None = -1;

        public CellType Type;
        public int OccupantPieceId;
        public int HolderId;
        public int BottleSpawnId;

        public static Cell CreateEmpty() =>
            new Cell
            {
                Type = CellType.Empty,
                OccupantPieceId = None,
                HolderId = None,
                BottleSpawnId = None
            };

        public bool HasOccupant => OccupantPieceId != None;
    }
}
