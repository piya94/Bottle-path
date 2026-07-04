using System;
using System.Collections.Generic;
using BottlePath.Data;

namespace BottlePath.Model
{
    public sealed class LevelModel
    {
        private readonly Dictionary<int, PathPieceModel> _pieces = new Dictionary<int, PathPieceModel>();
        private readonly Dictionary<int, GridPos> _bottleSpawns = new Dictionary<int, GridPos>();
        private readonly Dictionary<int, GridPos> _holders = new Dictionary<int, GridPos>();
        private readonly Dictionary<int, int> _holderColorIds = new Dictionary<int, int>();
        private readonly List<BottleModel> _bottles = new List<BottleModel>();
        private readonly List<BottleHolderSlot> _bottleHolderSlots = new List<BottleHolderSlot>();
        private readonly HashSet<(int PieceId, int HoleIndex)> _filledHoles = new HashSet<(int, int)>();

        // Actual hole geometry sampled from the prefab hole transforms (handles manually placed
        // holes and multi-cell pieces where the idealized layout does not match the real prefab).
        private readonly Dictionary<(int PieceId, int HoleIndex), GridPos> _holeOwningCell =
            new Dictionary<(int, int), GridPos>();
        private readonly Dictionary<(int PieceId, int HoleIndex), Direction[]> _holeEdges =
            new Dictionary<(int, int), Direction[]>();

        public GridModel Grid { get; }
        public IReadOnlyDictionary<int, PathPieceModel> Pieces => _pieces;
        public IReadOnlyDictionary<int, GridPos> BottleSpawns => _bottleSpawns;
        public IReadOnlyDictionary<int, GridPos> Holders => _holders;
        public IReadOnlyList<BottleModel> Bottles => _bottles;
        public IReadOnlyList<BottleHolderSlot> BottleHolderSlots => _bottleHolderSlots;

        public LevelModel(int width, int height)
            : this(new GridModel(width, height))
        {
        }

        public LevelModel(GridModel grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        }

        public PathPieceModel GetPiece(int pieceId)
        {
            if (!_pieces.TryGetValue(pieceId, out var piece))
                throw new KeyNotFoundException($"Path piece with id {pieceId} does not exist.");

            return piece;
        }

        public bool TryGetPiece(int pieceId, out PathPieceModel piece) =>
            _pieces.TryGetValue(pieceId, out piece);

        public bool TryGetHolderSlot(int slotId, out BottleHolderSlot slot)
        {
            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                if (_bottleHolderSlots[i].SlotId != slotId)
                    continue;

                slot = _bottleHolderSlots[i];
                return true;
            }

            slot = default;
            return false;
        }

        public bool CanPlacePiece(PathPieceModel piece, GridPos anchorPosition) =>
            PiecePlacementValidator.CanPlacePiece(Grid, piece, anchorPosition);

        public bool TryPlacePiece(PathPieceModel piece, GridPos anchorPosition)
        {
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));
            if (_pieces.ContainsKey(piece.Id))
                throw new InvalidOperationException($"Path piece with id {piece.Id} already exists.");
            if (!CanPlacePiece(piece, anchorPosition))
                return false;

            piece.SetAnchorPosition(anchorPosition);
            OccupyPieceCells(piece);
            _pieces.Add(piece.Id, piece);
            RebuildBottleHolderSlots();
            return true;
        }

        public bool PickUpPiece(int pieceId)
        {
            if (!_pieces.TryGetValue(pieceId, out var piece))
                return false;

            ClearPieceCells(piece);
            RebuildBottleHolderSlots();
            return true;
        }

        public bool TryRelocatePiece(int pieceId, GridPos anchorPosition, int rotationSteps)
        {
            if (!_pieces.TryGetValue(pieceId, out var piece))
                return false;

            var previousAnchor = piece.AnchorPosition;
            var previousRotation = piece.RotationSteps;

            piece.SetAnchorPosition(anchorPosition);
            piece.SetRotation(rotationSteps);

            if (!PiecePlacementValidator.CanOccupyCells(Grid, piece.GetOccupiedCells()))
            {
                piece.SetAnchorPosition(previousAnchor);
                piece.SetRotation(previousRotation);
                OccupyPieceCells(piece);
                return false;
            }

            OccupyPieceCells(piece);
            RebuildBottleHolderSlots();
            return true;
        }

        public bool RemovePiece(int pieceId)
        {
            if (!_pieces.TryGetValue(pieceId, out var piece))
                return false;

            ClearPieceCells(piece);
            _pieces.Remove(pieceId);
            RebuildBottleHolderSlots();
            return true;
        }

        public void RebuildBottleHolderSlots()
        {
            _bottleHolderSlots.Clear();
            var slotId = 0;

            foreach (var piece in _pieces.Values)
            {
                foreach (var hole in piece.GetHoleSlots())
                {
                    // Prefer the real owning cell sampled from the prefab hole transform.
                    var gridCell = _holeOwningCell.TryGetValue((piece.Id, hole.HoleIndex), out var actualCell)
                        ? actualCell
                        : hole.GridCell;

                    _bottleHolderSlots.Add(new BottleHolderSlot(
                        slotId,
                        piece.Id,
                        hole.HoleIndex,
                        gridCell,
                        hole.SlotInCell,
                        _filledHoles.Contains((piece.Id, hole.HoleIndex))));

                    slotId++;
                }
            }
        }

        /// <summary>
        /// Registers a hole's real owning cell and touching edges, sampled from its prefab
        /// transform. Used by validation so manual / multi-cell hole layouts are handled correctly.
        /// </summary>
        public void SetHoleGeometry(int pieceId, int holeIndex, GridPos owningCell, Direction[] edges)
        {
            _holeOwningCell[(pieceId, holeIndex)] = owningCell;
            _holeEdges[(pieceId, holeIndex)] = edges ?? System.Array.Empty<Direction>();
        }

        public bool TryFillHolderSlot(int slotId)
        {
            if (!TryGetHolderSlot(slotId, out var slot))
                return false;

            if (slot.IsFilled)
                return false;

            _filledHoles.Add((slot.PieceId, slot.HoleIndex));
            RebuildBottleHolderSlots();
            return true;
        }

        /// <summary>
        /// Marks a hole filled only when a clear path exists from the entry for this bottle color.
        /// </summary>
        public bool TryFillHolderSlotWithClearPath(
            int slotId,
            BottleEntryData entry,
            int bottleColorId)
        {
            if (!TryGetHolderSlot(slotId, out var slot) || slot.IsFilled)
                return false;

            var route = PathValidator.FindRouteToSlot(this, entry, bottleColorId, slotId);
            if (!route.IsValid)
                return false;

            return TryFillHolderSlot(slotId);
        }

        public bool IsHoleFilled(int pieceId, int holeIndex) =>
            _filledHoles.Contains((pieceId, holeIndex));

        public bool IsHoleSlotFilled(BottleHolderSlot slot) =>
            IsHoleFilled(slot.PieceId, slot.HoleIndex);

        /// <summary>At least one unfilled hole on a matching-color piece cell.</summary>
        public bool HasPassableHoleOnCell(GridPos cell, int colorId)
        {
            if (!TryGetPieceAtCell(cell, out var piece) || piece.ColorId != colorId)
                return false;

            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                var slot = _bottleHolderSlots[i];
                if (slot.GridCell == cell && slot.PieceId == piece.Id && !slot.IsFilled)
                    return true;
            }

            return false;
        }

        /// <summary>True when every hole on this piece cell is occupied by a bottle.</summary>
        public bool AreAllHolesFilledOnCell(GridPos cell)
        {
            var foundAny = false;

            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                if (_bottleHolderSlots[i].GridCell != cell)
                    continue;

                foundAny = true;
                if (!_bottleHolderSlots[i].IsFilled)
                    return false;
            }

            return foundAny;
        }

        public bool TryGetUnfilledMatchingSlotOnCell(GridPos cell, int colorId, out BottleHolderSlot slot)
        {
            slot = default;

            if (!TryGetPieceAtCell(cell, out var piece) || piece.ColorId != colorId)
                return false;

            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                var candidate = _bottleHolderSlots[i];
                if (candidate.GridCell != cell || candidate.PieceId != piece.Id || candidate.IsFilled)
                    continue;

                slot = candidate;
                return true;
            }

            return false;
        }

        /// <summary>The cell edges this hole touches, in world orientation (accounts for rotation).</summary>
        public IEnumerable<Direction> GetHoleEdgeDirections(BottleHolderSlot slot)
        {
            // Real edges sampled from the prefab hole transform take priority.
            if (_holeEdges.TryGetValue((slot.PieceId, slot.HoleIndex), out var edges) && edges.Length > 0)
                return edges;

            var rotation = TryGetPiece(slot.PieceId, out var piece) ? piece.RotationSteps : 0;
            return BottleHoleLayout.GetHoleEdgeDirections(slot.SlotInCell, rotation);
        }

        /// <summary>A cell a bottle can roll across: in bounds and not occupied by a piece.</summary>
        public bool IsEmptyWalkable(GridPos cell)
        {
            return Grid.TryGet(cell, out var gridCell) && !gridCell.HasOccupant;
        }

        public IEnumerable<BottleHolderSlot> GetUnfilledMatchingSlots(int colorId)
        {
            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                var slot = _bottleHolderSlots[i];
                if (slot.IsFilled)
                    continue;

                if (!TryGetPiece(slot.PieceId, out var piece) || piece.ColorId != colorId)
                    continue;

                yield return slot;
            }
        }

        public bool TryGetFirstUnfilledSlotOnCell(GridPos cell, out BottleHolderSlot slot)
        {
            for (var i = 0; i < _bottleHolderSlots.Count; i++)
            {
                if (_bottleHolderSlots[i].GridCell != cell || _bottleHolderSlots[i].IsFilled)
                    continue;

                slot = _bottleHolderSlots[i];
                return true;
            }

            slot = default;
            return false;
        }
        public bool IsAllSlotsFilledOnPiece(PathPieceModel piece)
        {
            foreach (var cell in piece.GetOccupiedCells())
            {
                if (!AreAllHolesFilledOnCell(cell))
                    return false;
            }
            return true;
        }
        public bool IsAllSlotsFilled()
        {
            foreach (var slot in _bottleHolderSlots)
            {
                if (!slot.IsFilled)
                    return false;
            }
            return true;
        }
        public GridPos GetHolder(int holderId)
        {
            if (!_holders.TryGetValue(holderId, out var position))
                throw new KeyNotFoundException($"Holder with id {holderId} does not exist.");

            return position;
        }

        public bool TryGetHolder(int holderId, out GridPos position) =>
            _holders.TryGetValue(holderId, out position);

        public void AddHolder(int holderId, GridPos position, int acceptedColorId)
        {
            if (holderId < 0)
                throw new ArgumentOutOfRangeException(nameof(holderId));
            if (!Grid.IsInBounds(position))
                throw new ArgumentOutOfRangeException(nameof(position));
            if (_holders.ContainsKey(holderId))
                throw new InvalidOperationException($"Holder with id {holderId} already exists.");

            ref var cell = ref Grid.Get(position);
            cell.Type = CellType.Holder;
            cell.HolderId = holderId;

            _holders.Add(holderId, position);
            _holderColorIds.Add(holderId, acceptedColorId);
        }

        public bool TryGetHolderForColor(int colorId, out GridPos position)
        {
            foreach (var pair in _holderColorIds)
            {
                if (pair.Value != colorId)
                    continue;

                position = _holders[pair.Key];
                return true;
            }

            position = default;
            return false;
        }

        public bool HolderAcceptsColor(GridPos holderPosition, int colorId)
        {
            if (!Grid.TryGet(holderPosition, out var cell) || cell.Type != CellType.Holder)
                return false;

            return _holderColorIds.TryGetValue(cell.HolderId, out var accepted) && accepted == colorId;
        }

        public GridPos GetBottleSpawn(int spawnId)
        {
            if (!_bottleSpawns.TryGetValue(spawnId, out var position))
                throw new KeyNotFoundException($"Bottle spawn with id {spawnId} does not exist.");

            return position;
        }

        public bool TryGetBottleSpawn(int spawnId, out GridPos position) =>
            _bottleSpawns.TryGetValue(spawnId, out position);

        public void AddBottleSpawn(int spawnId, GridPos position)
        {
            if (spawnId < 0)
                throw new ArgumentOutOfRangeException(nameof(spawnId));
            if (!Grid.IsInBounds(position))
                throw new ArgumentOutOfRangeException(nameof(position));
            if (_bottleSpawns.ContainsKey(spawnId))
                throw new InvalidOperationException($"Bottle spawn with id {spawnId} already exists.");

            ref var cell = ref Grid.Get(position);
            cell.Type = CellType.BottleSpawn;
            cell.BottleSpawnId = spawnId;

            _bottleSpawns.Add(spawnId, position);
        }

        public void AddBottle(BottleModel bottle)
        {
            if (bottle == null)
                throw new ArgumentNullException(nameof(bottle));

            _bottles.Add(bottle);
        }

        public bool TryGetPieceAtCell(GridPos position, out PathPieceModel piece)
        {
            if (!Grid.TryGet(position, out var cell) || !cell.HasOccupant)
            {
                piece = null;
                return false;
            }

            return _pieces.TryGetValue(cell.OccupantPieceId, out piece);
        }

        private void OccupyPieceCells(PathPieceModel piece)
        {
            foreach (var position in piece.GetOccupiedCells())
            {
                ref var cell = ref Grid.Get(position);
                cell.OccupantPieceId = piece.Id;
            }
        }

        private void ClearPieceCells(PathPieceModel piece)
        {
            foreach (var position in piece.GetOccupiedCells())
            {
                ref var cell = ref Grid.Get(position);

                if (cell.OccupantPieceId == piece.Id)
                    cell.OccupantPieceId = Cell.None;
            }
        }
    }
}
