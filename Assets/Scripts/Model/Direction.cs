namespace BottlePath.Model
{
    public enum Direction
    {
        North,
        East,
        South,
        West
    }

    public static class DirectionExtensions
    {
        public static int DeltaX(this Direction direction) =>
            direction switch
            {
                Direction.East => 1,
                Direction.West => -1,
                _ => 0
            };

        public static int DeltaY(this Direction direction) =>
            direction switch
            {
                Direction.North => 1,
                Direction.South => -1,
                _ => 0
            };

        public static Direction Opposite(this Direction direction) =>
            direction switch
            {
                Direction.North => Direction.South,
                Direction.East => Direction.West,
                Direction.South => Direction.North,
                Direction.West => Direction.East,
                _ => direction
            };
    }
}
