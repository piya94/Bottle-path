using System;
using System.Collections.Generic;

namespace BottlePath.Model
{
    public sealed class BottleModel
    {
        public int Id { get; }
        public int BottleTypeId { get; }
        public int RowIndex { get; }
        public GridPos QueuePosition { get; private set; }
        public int TargetHoleIndex { get; private set; } = -1;
        public int TargetPieceId { get; private set; } = Cell.None;
        public GridPos CurrentPosition { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsCollected { get; private set; }

        public BottleModel(int id, int bottleTypeId, int rowIndex, GridPos queuePosition)
        {
            if (id < 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            Id = id;
            BottleTypeId = bottleTypeId;
            RowIndex = rowIndex;
            QueuePosition = queuePosition;
            CurrentPosition = queuePosition;
        }

        public void SetQueuePosition(GridPos position)
        {
            QueuePosition = position;
            if (!IsMoving && !IsCollected)
                CurrentPosition = position;
        }

        public void AssignTargetHole(int pieceId, int holeIndex)
        {
            TargetPieceId = pieceId;
            TargetHoleIndex = holeIndex;
        }

        public void SetPosition(GridPos position)
        {
            CurrentPosition = position;
        }

        public void MarkMoving()
        {
            if (IsCollected)
                return;

            IsMoving = true;
        }

        public void MarkStopped(GridPos position)
        {
            CurrentPosition = position;
            IsMoving = false;
        }

        public void MarkCollected(GridPos holeGridCell)
        {
            CurrentPosition = holeGridCell;
            IsMoving = false;
            IsCollected = true;
        }

        public void ResetToQueue()
        {
            CurrentPosition = QueuePosition;
            IsMoving = false;
            IsCollected = false;
            TargetHoleIndex = -1;
            TargetPieceId = Cell.None;
        }
    }
}
