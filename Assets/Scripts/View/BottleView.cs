using BottlePath.Data;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.View
{
    public sealed class BottleView : MonoBehaviour
    {
        public BottleModel Model { get; private set; }
        public BottleData Data { get; private set; }

        public void Initialize(BottleModel model, BottleData data)
        {
            Model = model;
            Data = data;
            gameObject.name = $"Bottle_{model.RowIndex}";
        }

        public void SetWorldPosition(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }

        /// <summary>
        /// Snap into a holder hole and parent under the piece root so the bottle follows drag.
        /// Uses the prefab hole transform for world placement, then parents to the piece.
        /// </summary>
        public void SettleOnPiece(Transform pieceRoot, Transform holeAnchor)
        {
            if (pieceRoot == null || holeAnchor == null)
                return;

            transform.SetParent(pieceRoot, true);
            transform.position = holeAnchor.position;
            transform.rotation = holeAnchor.rotation;
        }
    }
}
