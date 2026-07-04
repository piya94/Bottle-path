using System.Collections.Generic;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.Data
{
    public enum PieceLength
    {
        One = 1,
        Two = 2
    }

    [CreateAssetMenu(fileName = "PathPieceData", menuName = "Bottle Path/Path Piece Data")]
    public sealed class PathPieceData : ScriptableObject
    {
        [SerializeField] private int pieceId;
        [SerializeField] private string displayName;
        [Tooltip("Color id — use GameColorId (Red=0, Green=1, Blue=2, Yellow=3). Must match bottleTypeId on BottleData.")]
        [SerializeField] private int colorId;
        [SerializeField] private GameObject prefab;
        [SerializeField] private Direction[] baseConnections;
        [SerializeField] private PieceLength length = PieceLength.One;
        [SerializeField] private bool extendsHorizontallyAtZeroRotation = true;
        [SerializeField] private bool isRotatable = true;
        [SerializeField] private int[] allowedRotations = { 0, 1, 2, 3 };

        public int PieceId => pieceId;
        public string DisplayName => displayName;
        public int ColorId => colorId;
        public GameObject Prefab => prefab;
        public Direction[] BaseConnections => baseConnections;
        public PieceLength Length => length;
        public int HoleCount => (int)length * BottleHoleLayout.HolesPerCell;
        public bool ExtendsHorizontallyAtZeroRotation => extendsHorizontallyAtZeroRotation;
        public bool IsRotatable => isRotatable;
        public int[] AllowedRotations => allowedRotations;

        public PathPieceModel CreateModel(int instanceId, GridPos anchorPosition, int rotationSteps = 0)
        {
            return new PathPieceModel(
                instanceId,
                anchorPosition,
                baseConnections,
                (int)length,
                colorId,
                extendsHorizontallyAtZeroRotation,
                isRotatable,
                rotationSteps);
        }

        public IEnumerable<GridPos> GetOccupiedCells(GridPos anchorPosition, int rotationSteps)
        {
            var model = CreateModel(Cell.None, anchorPosition, rotationSteps);
            return model.GetOccupiedCells();
        }

        public bool AllowsRotation(int rotationSteps)
        {
            if (!isRotatable)
                return rotationSteps == 0;

            var normalizedRotation = NormalizeRotation(rotationSteps);

            for (var i = 0; i < allowedRotations.Length; i++)
            {
                if (NormalizeRotation(allowedRotations[i]) == normalizedRotation)
                    return true;
            }

            return false;
        }

        private static int NormalizeRotation(int rotationSteps)
        {
            var normalized = rotationSteps % 4;
            return normalized < 0 ? normalized + 4 : normalized;
        }
    }
}
