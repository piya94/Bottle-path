using System.Collections.Generic;
using BottlePath.Data;
using BottlePath.Events;
using BottlePath.Model;
using BottlePath.View;
using UnityEngine;

namespace BottlePath.Controller
{
    [DefaultExecutionOrder(-100)]
    public class GridController : MonoBehaviour
    {
        [SerializeField] private LevelData _levelData;
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private float _pieceSurfaceHeight = 0.5f;
        [SerializeField] private Vector3 _origin;

        private int _completedBottles;
        public LevelModel Level { get; private set; }
        public LevelData LevelData => _levelData;
        public GridModel Grid => Level?.Grid;
        public float CellSize => _cellSize;
        public float PieceSurfaceHeight => _pieceSurfaceHeight;

        private void Start()
        {
           // BuildLevel();
        }

        private void BuildLevel()
        {
            if (_levelData == null)
            {
                Debug.LogError("Level data is not set");
                return;
            }

            Level = new LevelModel(_levelData.Width, _levelData.Height);

            PopulateCells();
            PopulateBottleRow();
            PopulateBottleSpawns();
            PopulateHolders();
            PopulateGridPieces();

            EventBus.Publish(new GridCreatedEvent(Level.Grid));
            EventBus.Publish(new LevelLoadedEvent(_levelData, Level));
        }

        private void PopulateCells()
        {
            if (_levelData.InitialCells == null)
                return;

            foreach (var data in _levelData.InitialCells)
            {
                ref Cell cell = ref Level.Grid.Get(data.Position);
                cell = Cell.CreateEmpty();
                cell.Type = data.Type;
            }
        }

        private void PopulateBottleRow()
        {
            if (!_levelData.HasBottleRow)
                return;

            var row = _levelData.BottleRow;
            if (row.Count == 0)
                return;

            if (row.GetBottleData(0) == null)
            {
                Debug.LogWarning("GridController: Bottle row has no BottleData assigned.");
                return;
            }

            for (var i = 0; i < row.Count; i++)
            {
                var bottleData = row.GetBottleData(i);
                if (bottleData == null)
                    continue;

                var queuePosition = _levelData.HasBottleEntry
                    ? _levelData.BottleEntry.Position
                    : row.GetGridPosition(i);

                var bottle = new BottleModel(i, bottleData.BottleTypeId, i, queuePosition);
                Level.AddBottle(bottle);
            }
        }

        private void PopulateBottleSpawns()
        {
            if (_levelData.BottleSpawns == null)
                return;

            foreach (var data in _levelData.BottleSpawns)
                Level.AddBottleSpawn(data.SpawnId, data.Position);
        }

        private void PopulateHolders()
        {
            if (_levelData.Holders == null)
                return;

            foreach (var data in _levelData.Holders)
                Level.AddHolder(data.HolderId, data.Position, data.AcceptedColorId);
        }

        private void PopulateGridPieces()
        {
            if (_levelData.AvailablePieces == null)
                return;

            var nextId = 1;

            foreach (var data in _levelData.AvailablePieces)
            {
                if (data.PieceData == null)
                    continue;

                var piece = data.PieceData.CreateModel(nextId, data.Position, data.RotationSteps);

                if (!Level.TryPlacePiece(piece, data.Position))
                {
                    Debug.LogWarning(
                        $"GridController: Could not place grid piece {nextId} at {data.Position}.");
                }

                nextId++;
            }
        }

        public GridPos WorldToGrid(Vector3 worldPos)
        {
            Vector3 localPos = worldPos - _origin;
            float offsetX = (Level.Grid.Width - 1) * _cellSize * 0.5f;
            float offsetZ = (Level.Grid.Height - 1) * _cellSize * 0.5f;

            int x = Mathf.RoundToInt((localPos.x + offsetX) / _cellSize);
            int y = Mathf.RoundToInt((localPos.z + offsetZ) / _cellSize);
            return new GridPos(x, y);
        }

        public Vector3 GridToWorld(GridPos gridPos)
        {
            float offsetX = (Level.Grid.Width - 1) * _cellSize * 0.5f;
            float offsetZ = (Level.Grid.Height - 1) * _cellSize * 0.5f;
            return new Vector3(gridPos.X * _cellSize - offsetX, 0f, gridPos.Y * _cellSize - offsetZ) + _origin;
        }

        public Vector3 GetPieceWorldCenter(PathPieceData pieceData, GridPos anchorPosition, int rotationSteps)
        {
            if (pieceData == null)
                return ApplyPieceHeight(GridToWorld(anchorPosition));

            var preview = pieceData.CreateModel(Cell.None, anchorPosition, rotationSteps);
            return GetPieceWorldCenter(preview, anchorPosition, rotationSteps);
        }

        public Vector3 GetPieceWorldCenter(PathPieceModel piece, GridPos anchorPosition, int rotationSteps)
        {
            piece.SetAnchorPosition(anchorPosition);
            piece.SetRotation(rotationSteps);

            var sum = Vector3.zero;
            var count = 0;

            foreach (var cell in piece.GetOccupiedCells())
            {
                sum += GridToWorld(cell);
                count++;
            }

            var center = count == 0 ? GridToWorld(anchorPosition) : sum / count;
            return ApplyPieceHeight(center);
        }

        public Vector3 GetPieceWorldPosition(PathPieceView view, PathPieceData pieceData, GridPos anchorPosition, int rotationSteps)
        {
            var center = GetPieceWorldCenter(pieceData, anchorPosition, rotationSteps);
            return view != null ? view.GetGridAlignedPosition(center) : center;
        }

        private Vector3 ApplyPieceHeight(Vector3 worldPosition)
        {
            worldPosition.y = _origin.y + _pieceSurfaceHeight;
            return worldPosition;
        }

        public Vector3 GetHoleWorldPosition(PathPieceModel piece, int holeIndex, float height = 0.35f)
        {
            if (TryGetHoleWorldPositionFromView(piece, holeIndex, out var viewPosition))
            {
                if (height >= 0f)
                    viewPosition.y = height;

                return viewPosition;
            }

            if (piece == null || !piece.TryGetHoleSlot(holeIndex, out var slot))
                return ApplyPieceHeight(GridToWorld(piece?.AnchorPosition ?? default));

            return GetHoleWorldPosition(slot.GridCell, slot.SlotInCell, piece.RotationSteps, height);
        }

        public bool TryGetHoleWorldPositionFromView(PathPieceModel piece, int holeIndex, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (piece == null)
                return false;

            if (TryGetPieceView(piece.Id, out var view))
                return view.TryGetHoleWorldPosition(holeIndex, out worldPosition);

            return false;
        }

        public bool TryGetPieceView(int pieceId, out PathPieceView view)
        {
            view = null;

            if (Level == null)
                return false;

            var views = FindObjectsByType<PathPieceView>(FindObjectsSortMode.None);
            for (var i = 0; i < views.Length; i++)
            {
                var candidate = views[i];
                if (candidate.PlacedModel == null || candidate.PlacedModel.Id != pieceId)
                    continue;

                view = candidate;
                return true;
            }

            return false;
        }

        public bool TryGetHoleTransform(BottleHolderSlot slot, out Transform holeTransform)
        {
            holeTransform = null;

            if (!TryGetPieceView(slot.PieceId, out var pieceView))
                return false;

            return pieceView.TryGetHoleTransform(slot.HoleIndex, out holeTransform);
        }

        public bool TryAttachBottleToSlot(BottleView bottle, int slotId)
        {
            if (bottle == null || Level == null || !Level.TryGetHolderSlot(slotId, out var slot))
                return false;

            if (!TryGetPieceView(slot.PieceId, out var pieceView))
                return false;

            pieceView.AttachBottleToHole(bottle, slot.HoleIndex);

            if(Level.IsAllSlotsFilledOnPiece(pieceView.PlacedModel))
            {
                //need to show piece lid animation in pieceview
                pieceView.ShowLidAnimation();
            }
            _completedBottles++;
            if(Level.IsAllSlotsFilled())
            {
                
                EventBus.Publish(new LevelCompletedEvent());
            }
            return true;
        }
        public void ClearAndRebuildLevel(LevelData newLevelData)
        {
           
            BuildLevel();
        }
        public void SetNextLevelData(LevelData newLevelData)
        {
            _levelData = newLevelData;
        }

        public bool TryGetHoleWorldPositionForCell(GridPos cell, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (Level == null)
                return false;

            if (Level.TryGetFirstUnfilledSlotOnCell(cell, out var slot)
                && Level.TryGetPiece(slot.PieceId, out var piece))
            {
                worldPosition = GetHoleWorldPosition(piece, slot.HoleIndex, -1f);
                return true;
            }

            if (!Level.TryGetPieceAtCell(cell, out var pieceAtCell))
                return false;

            foreach (var hole in pieceAtCell.GetHoleSlots())
            {
                if (hole.GridCell != cell)
                    continue;

                worldPosition = GetHoleWorldPosition(pieceAtCell, hole.HoleIndex, -1f);
                return true;
            }

            return false;
        }

        public bool TryGetHoleWorldPosition(BottleHolderSlot slot, float height, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (Level == null || !Level.TryGetPiece(slot.PieceId, out var piece))
                return false;

            worldPosition = GetHoleWorldPosition(piece, slot.HoleIndex, height);
            return true;
        }

        /// <summary>
        /// Samples every placed piece's actual prefab hole transforms to determine each hole's
        /// real owning grid cell and the cell edges it touches, then re-bakes the holder slots.
        /// This makes path validation correct for manually placed holes and multi-cell pieces.
        /// </summary>
        public void RefreshHoleGeometry()
        {
            if (Level == null)
                return;

            var edgeEps = _cellSize * 0.1f;

            foreach (var piece in Level.Pieces.Values)
            {
                if (!TryGetPieceView(piece.Id, out var view))
                    continue;

                var occupied = new List<GridPos>(piece.GetOccupiedCells());

                for (var holeIndex = 0; holeIndex < piece.HoleCount; holeIndex++)
                {
                    if (!view.TryGetHoleWorldPosition(holeIndex, out var holeWorld))
                        continue;

                    var owningCell = NearestCell(occupied, holeWorld);
                    var cellCenter = GridToWorld(owningCell);

                    var dx = holeWorld.x - cellCenter.x;
                    var dz = holeWorld.z - cellCenter.z;

                    var edges = new List<Direction>(2);
                    if (dx < -edgeEps) edges.Add(Direction.West);
                    if (dx > edgeEps) edges.Add(Direction.East);
                    if (dz > edgeEps) edges.Add(Direction.North);
                    if (dz < -edgeEps) edges.Add(Direction.South);
                    
                    Level.SetHoleGeometry(piece.Id, holeIndex, owningCell, edges.ToArray());
                }
            }

            Level.RebuildBottleHolderSlots();
        }

   
        private GridPos NearestCell(List<GridPos> cells, Vector3 world)
        {
            var best = cells.Count > 0 ? cells[0] : default;
            var bestSqr = float.MaxValue;

            for (var i = 0; i < cells.Count; i++)
            {
                var center = GridToWorld(cells[i]);
                var dx = center.x - world.x;
                var dz = center.z - world.z;
                var sqr = dx * dx + dz * dz;

                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = cells[i];
                }
            }

            return best;
        }

        public Vector3 GetHolderSlotWorldPosition(BottleHolderSlot holderSlot, float height = 0.35f)
        {
            if (Level == null || !Level.TryGetPiece(holderSlot.PieceId, out var piece))
                return GridToWorld(holderSlot.GridCell);

            return GetHoleWorldPosition(holderSlot.GridCell, holderSlot.SlotInCell, piece.RotationSteps, height);
        }

        private Vector3 GetHoleWorldPosition(GridPos gridCell, int slotInCell, int rotationSteps, float height)
        {
            var cellCenter = GridToWorld(gridCell);
            var localOffset = BottleHoleLayout.GetLocalOffsetInCell(slotInCell, _cellSize);
            var rotated = RotateLocalOffset(localOffset, rotationSteps);

            return new Vector3(cellCenter.x + rotated.x, height, cellCenter.z + rotated.y);
        }

        /// <summary>World position for a bottle waiting in the queue outside the entry point.</summary>
        public Vector3 GetBottleQueueWorldPosition(int queueIndex, float height = 0.5f)
        {
            if (_levelData.HasBottleEntry)
            {
                var entry = _levelData.BottleEntry.Position;
                var world = GridToWorld(entry);
                world.y = height;

                switch (_levelData.BottleEntry.EnterFromDirection)
                {
                    case Direction.West:
                        world.x -= _cellSize * (0.85f + queueIndex * 0.6f);
                        break;
                    case Direction.East:
                        world.x += _cellSize * (0.85f + queueIndex * 0.6f);
                        break;
                    case Direction.North:
                        world.z += _cellSize * (0.85f + queueIndex * 0.6f);
                        break;
                    case Direction.South:
                        world.z -= _cellSize * (0.85f + queueIndex * 0.6f);
                        break;
                }

                return world;
            }

            return GetBottleRowWorldPosition(queueIndex, height);
        }
        public Vector3 GetTrackOrientation()
        {
            switch (_levelData.BottleEntry.EnterFromDirection)
            {
                case Direction.West:
                    return new Vector3(0, 90, 0);
                case Direction.East:
                    return new Vector3(0, 90, 0);
                case Direction.North:
                    return new Vector3(1, 180, 0);
                case Direction.South:
                    return new Vector3(-1, 180, 0);
                default:
                    return new Vector3(0, 90, 0);
            }
        }
        public Vector3 GetBottleEntryWorldPosition(float height = 0.5f)
        {
            if (!_levelData.HasBottleEntry)
                return Vector3.zero;

            var world = GridToWorld(_levelData.BottleEntry.Position);
            world.y = height;
            return world;
        }

        /// <summary>World position for a bottle waiting in the start row (slightly outside the grid edge).</summary>
        public Vector3 GetBottleRowWorldPosition(int rowIndex, float height = 0.5f)
        {
            if (!_levelData.HasBottleRow)
                return Vector3.zero;

            var gridPos = _levelData.BottleRow.GetGridPosition(rowIndex);
            var world = GridToWorld(gridPos);
            world.y = height;

            if (_levelData.BottleRow.Axis == BottleRowAxis.Vertical)
                world.x -= _cellSize * 0.85f;
            else
                world.z -= _cellSize * 0.85f;

            return world;
        }

        private static Vector2 RotateLocalOffset(Vector2 offset, int rotationSteps)
        {
            return rotationSteps switch
            {
                1 => new Vector2(offset.y, -offset.x),
                2 => new Vector2(-offset.x, -offset.y),
                3 => new Vector2(-offset.y, offset.x),
                _ => offset
            };
        }
    }
}
