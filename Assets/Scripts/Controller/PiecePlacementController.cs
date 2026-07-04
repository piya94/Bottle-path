using System.Collections.Generic;
using BottlePath.Data;
using BottlePath.Events;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.Controller
{
    public readonly struct PieceSpawnInfo
    {
        public GridPos Anchor { get; }
        public int RotationSteps { get; }

        public PieceSpawnInfo(GridPos anchor, int rotationSteps)
        {
            Anchor = anchor;
            RotationSteps = rotationSteps;
        }
    }

    public sealed class PiecePlacementController : MonoBehaviour
    {
        [SerializeField] private GridController gridController;

        private int _nextInstanceId = 1;
        private readonly Dictionary<int, PieceSpawnInfo> _spawnPositions = new Dictionary<int, PieceSpawnInfo>();

        private void OnEnable()
        {
            EventBus.Subscribe<LevelLoadedEvent>(OnLevelLoaded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelLoadedEvent>(OnLevelLoaded);
        }

        private void OnLevelLoaded(LevelLoadedEvent evt)
        {
            _nextInstanceId = 1;
            _spawnPositions.Clear();

            RegisterSpawnsFromLevelData(evt.LevelData);

            foreach (var pieceId in evt.Level.Pieces.Keys)
            {
                if (pieceId >= _nextInstanceId)
                    _nextInstanceId = pieceId + 1;
            }

            PublishHolderSlots();
        }

        public void RegisterSpawn(int pieceId, GridPos anchor, int rotationSteps)
        {
            _spawnPositions[pieceId] = new PieceSpawnInfo(anchor, rotationSteps);
        }

        public bool TryGetSpawn(int pieceId, out PieceSpawnInfo spawn) =>
            _spawnPositions.TryGetValue(pieceId, out spawn);

        public bool CanPlace(PathPieceData pieceData, GridPos anchorPosition, int rotationSteps, int ignoredPieceId = Cell.None)
        {
            if (pieceData == null || gridController?.Level == null)
                return false;

            var preview = pieceData.CreateModel(ignoredPieceId, anchorPosition, rotationSteps);
            return gridController.Level.CanPlacePiece(preview, anchorPosition);
        }

        public bool TryPlace(PathPieceData pieceData, GridPos anchorPosition, int rotationSteps, out PathPieceModel placedPiece)
        {
            placedPiece = null;

            if (pieceData == null || gridController?.Level == null)
                return false;

            var instanceId = _nextInstanceId++;
            var piece = pieceData.CreateModel(instanceId, anchorPosition, rotationSteps);

            if (!gridController.Level.TryPlacePiece(piece, anchorPosition))
                return false;

            placedPiece = piece;
            NotifyPieceChanged(placedPiece);
            return true;
        }

        public bool PickUpPiece(int pieceId)
        {
            if (gridController?.Level == null)
                return false;

            if (!gridController.Level.PickUpPiece(pieceId))
                return false;

            PublishHolderSlots();
            return true;
        }

        public bool ReturnPieceToSpawn(int pieceId)
        {
            if (!_spawnPositions.TryGetValue(pieceId, out var spawn))
                return false;

            return TryRelocate(pieceId, spawn.Anchor, spawn.RotationSteps, out _);
        }

        public bool TryRelocate(int pieceId, GridPos anchorPosition, int rotationSteps, out PathPieceModel piece)
        {
            piece = null;

            if (gridController?.Level == null)
                return false;

            if (!gridController.Level.TryRelocatePiece(pieceId, anchorPosition, rotationSteps))
                return false;

            piece = gridController.Level.GetPiece(pieceId);
            NotifyPieceChanged(piece);
            return true;
        }

        public void PublishPreview(PathPieceData pieceData, GridPos anchorPosition, int rotationSteps, int ignoredPieceId = Cell.None)
        {
            if (pieceData == null || gridController?.Level == null)
                return;

            var preview = pieceData.CreateModel(ignoredPieceId, anchorPosition, rotationSteps);
            var isValid = gridController.Level.CanPlacePiece(preview, anchorPosition);
            EventBus.Publish(new PiecePlacementPreviewEvent(preview, anchorPosition, isValid));
        }

        private void RegisterSpawnsFromLevelData(LevelData levelData)
        {
            if (levelData?.AvailablePieces == null)
                return;

            var nextId = 1;

            foreach (var data in levelData.AvailablePieces)
            {
                if (data.PieceData == null)
                    continue;

                RegisterSpawn(nextId, data.Position, data.RotationSteps);
                nextId++;
            }
        }

        private void NotifyPieceChanged(PathPieceModel piece)
        {
            EventBus.Publish(new PiecePlacedEvent(piece));
            PublishHolderSlots();
        }

        private void PublishHolderSlots()
        {
            if (gridController?.Level == null)
                return;

            EventBus.Publish(new BottleHolderSlotsChangedEvent(gridController.Level.BottleHolderSlots));
        }
    }
}
