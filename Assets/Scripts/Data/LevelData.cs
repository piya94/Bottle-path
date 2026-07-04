using System;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.Data
{
    [CreateAssetMenu(fileName = "LevelData", menuName = "Bottle Path/Level Data")]
    public sealed class LevelData : ScriptableObject
    {
        [SerializeField] private int width = 6;
        [SerializeField] private int height = 8;
        [SerializeField] private InitialCellData[] initialCells;
        [SerializeField] private BottleSpawnData[] bottleSpawns;
        [SerializeField] private BottleRowSpawnData bottleRow;
        [SerializeField] private BottleEntryData bottleEntry;
        [SerializeField] private HolderData[] holders;
        [SerializeField] private AvailablePieceData[] availablePlaceablePieces;

        public int Width => width;
        public int Height => height;
        public InitialCellData[] InitialCells => initialCells;
        public BottleSpawnData[] BottleSpawns => bottleSpawns;
        public BottleRowSpawnData BottleRow => bottleRow;
        public bool HasBottleRow => bottleRow.Count > 0;
        public BottleEntryData BottleEntry => bottleEntry;
        public bool HasBottleEntry => bottleEntry.IsConfigured;
        public HolderData[] Holders => holders;

        /// <summary>Draggable holder pieces placed on the grid at level start.</summary>
        public AvailablePieceData[] AvailablePieces => availablePlaceablePieces;

        public AvailablePieceData[] AvailablePlaceablePieces => availablePlaceablePieces;
    }

    [Serializable]
    public struct InitialCellData
    {
        [SerializeField] private int x;
        [SerializeField] private int y;
        [SerializeField] private CellType type;

        public int X => x;
        public int Y => y;
        public CellType Type => type;
        public GridPos Position => new GridPos(x, y);
    }

    [Serializable]
    public struct BottleSpawnData
    {
        [SerializeField] private int spawnId;
        [SerializeField] private int x;
        [SerializeField] private int y;
        [SerializeField] private BottleData bottleData;
        [SerializeField] private int targetHolderId;

        public int SpawnId => spawnId;
        public int X => x;
        public int Y => y;
        public BottleData BottleData => bottleData;
        public int TargetHolderId => targetHolderId;
        public GridPos Position => new GridPos(x, y);
    }

    [Serializable]
    public struct BottleEntryData
    {
        [Tooltip("Grid cell where bottles enter the board.")]
        [SerializeField] private int x;
        [SerializeField] private int y;
        [Tooltip("Direction bottles come from (outside the grid). EnterDirection is the opposite.")]
        [SerializeField] private Direction enterFromDirection;

        public int X => x;
        public int Y => y;
        public Direction EnterFromDirection => enterFromDirection;
        public GridPos Position => new GridPos(x, y);
        public Direction EnterDirection => enterFromDirection.Opposite();
        public bool IsConfigured => x >= 0 && y >= 0;
    }

    [Serializable]
    public struct HolderData
    {
        [SerializeField] private int holderId;
        [SerializeField] private int x;
        [SerializeField] private int y;
        [SerializeField] private BottleData acceptedBottleData;

        public int HolderId => holderId;
        public int X => x;
        public int Y => y;
        public BottleData AcceptedBottleData => acceptedBottleData;
        public int AcceptedColorId => acceptedBottleData != null ? acceptedBottleData.BottleTypeId : -1;
        public GridPos Position => new GridPos(x, y);
    }

    [Serializable]
    public struct AvailablePieceData
    {
        [SerializeField] private PathPieceData pieceData;
        [SerializeField] private int x;
        [SerializeField] private int y;
        [SerializeField] private int rotationSteps;

        public PathPieceData PieceData => pieceData;
        public int X => x;
        public int Y => y;
        public int RotationSteps => rotationSteps;
        public GridPos Position => new GridPos(x, y);
    }

    public enum BottleRowAxis
    {
        Horizontal,
        Vertical
    }

    /// <summary>
    /// Bottles waiting in a line on one grid edge — like Bottle Path's start queue.
    /// </summary>
    [Serializable]
    public struct BottleRowSpawnData
    {
        [SerializeField] private int startX;
        [SerializeField] private int startY;
        [SerializeField] private BottleRowAxis axis;
        [SerializeField] private int count;
        [SerializeField] private BottleData bottleData;
        [SerializeField] private BottleQueueEntry[] queueBottles;

        public int StartX => startX;
        public int StartY => startY;
        public BottleRowAxis Axis => axis;
        public int Count => queueBottles != null && queueBottles.Length > 0 ? queueBottles.Length : count;
        public BottleData BottleData => bottleData;

        public BottleData GetBottleData(int index)
        {
            if (queueBottles != null && index >= 0 && index < queueBottles.Length)
                return queueBottles[index].BottleData;

            return bottleData;
        }

        public GridPos GetGridPosition(int rowIndex)
        {
            return axis == BottleRowAxis.Horizontal
                ? new GridPos(startX + rowIndex, startY)
                : new GridPos(startX, startY + rowIndex);
        }
    }

    [Serializable]
    public struct BottleQueueEntry
    {
        [SerializeField] private BottleData bottleData;

        public BottleData BottleData => bottleData;
    }
}