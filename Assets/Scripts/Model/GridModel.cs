using System;

namespace BottlePath.Model
{
    public class GridModel
    {
        private readonly Cell[] _cells;

        public int Width { get; }
        public int Height { get; }

        public GridModel(int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            _cells = new Cell[width * height];

            Clear();
        }

        public bool IsInBounds(int x, int y) =>
            x >= 0 && x < Width && y >= 0 && y < Height;

        public bool IsInBounds(GridPos position) =>
            IsInBounds(position.X, position.Y);

        public ref Cell Get(int x, int y)
        {
            if (!IsInBounds(x, y))
                throw new ArgumentOutOfRangeException($"Cell ({x}, {y}) is outside the grid.");

            return ref _cells[ToIndex(x, y)];
        }

        public ref Cell Get(GridPos position)
        {
            return ref Get(position.X, position.Y);
        }

        public bool TryGet(int x, int y, out Cell cell)
        {
            if (!IsInBounds(x, y))
            {
                cell = default;
                return false;
            }

            cell = _cells[ToIndex(x, y)];
            return true;
        }

        public bool TryGet(GridPos position, out Cell cell) =>
            TryGet(position.X, position.Y, out cell);

        public void Set(int x, int y, Cell cell)
        {
            if (!IsInBounds(x, y))
                throw new ArgumentOutOfRangeException($"Cell ({x}, {y}) is outside the grid.");

            _cells[ToIndex(x, y)] = cell;
        }

        public void Set(GridPos position, Cell cell) => Set(position.X, position.Y, cell);

        public void Clear()
        {
            var emptyCell = Cell.CreateEmpty();

            for (var i = 0; i < _cells.Length; i++)
                _cells[i] = emptyCell;
        }

        public int ToIndex(int x, int y) => y * Width + x;

        public GridPos ToPosition(int index) =>
            new GridPos(index % Width, index / Width);
    }
}
