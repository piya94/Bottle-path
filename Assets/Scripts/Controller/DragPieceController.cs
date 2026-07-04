using BottlePath.Controller;
using BottlePath.Data;
using BottlePath.Model;
using BottlePath.View;
using UnityEngine;

namespace BottlePath.Controller
{
    [RequireComponent(typeof(PathPieceView))]
    public class DragPieceController : MonoBehaviour
    {
        [SerializeField] private GridController gridController;
        [SerializeField] private PiecePlacementController placementController;
        [SerializeField] private Transform gridPiecesParent;
        [SerializeField] private Camera inputCamera;
        [SerializeField] private float dragLift = 0.15f;
        [SerializeField] private LayerMask pickMask = Physics.DefaultRaycastLayers;

        private BottlePathController _bottlePathController;
        private PathPieceView _pieceView;
        private bool _isDragging;
        private Plane _dragPlane;
        private int? _movingPieceId;
        private GridPos _lastAnchor;
        private float _dragPlaneHeight;

        private int FixedRotation => _pieceView.SpawnRotation;

        private void Awake()
        {
            _pieceView = GetComponent<PathPieceView>();
        }

        private void Start()
        {
            ResolveReferences();
        }

        public void Initialize(
            GridController grid,
            PiecePlacementController placement,
            Transform placedPiecesParent = null,
            Camera camera = null)
        {
            gridController = grid;
            placementController = placement;
            gridPiecesParent = placedPiecesParent;

            if (camera != null)
                inputCamera = camera;

            ResolveReferences();
        }

        private void Update()
        {
            if (inputCamera == null)
                return;
            if(_bottlePathController != null && _bottlePathController.IsAnyBottleMoving)
                return;
            if (!_isDragging && Input.GetMouseButtonDown(0))
                TryBeginDrag();

            if (_isDragging)
            {
                if (Input.GetMouseButton(0))
                    DragToMouse();
                else
                    EndDrag();
            }
        }

        private void TryBeginDrag()
        {
            if (_pieceView == null || _pieceView.Data == null)
                return;

            if (!IsPointerOverPiece())
                return;

            _isDragging = true;
            _dragPlaneHeight = transform.position.y + dragLift;
            _dragPlane = new Plane(Vector3.up, new Vector3(0f, _dragPlaneHeight, 0f));

            if (_pieceView.IsPlaced && _pieceView.PlacedModel != null)
            {
                _movingPieceId = _pieceView.PlacedModel.Id;
                _lastAnchor = _pieceView.PlacedModel.AnchorPosition;
                placementController.PickUpPiece(_movingPieceId.Value);
                _pieceView.BeginGridDrag();
            }
            else
            {
                _movingPieceId = _pieceView.PlacedModel?.Id;
            }
        }

        private void DragToMouse()
        {
            if (!TryGetWorldPointOnPlane(out var worldPoint))
                return;

            var anchor = ClampAnchorToGrid(gridController.WorldToGrid(worldPoint));
            var ignoredPieceId = _movingPieceId ?? Cell.None;
            var center = gridController.GetPieceWorldPosition(_pieceView, _pieceView.Data, anchor, FixedRotation);
            center.y = _dragPlaneHeight;
            transform.position = center;

            placementController.PublishPreview(_pieceView.Data, anchor, FixedRotation, ignoredPieceId);
            _pieceView.SetPreviewState(
                placementController.CanPlace(_pieceView.Data, anchor, FixedRotation, ignoredPieceId));
        }

        private void EndDrag()
        {
            _isDragging = false;

            if (!TryGetWorldPointOnPlane(out var worldPoint))
            {
                CancelDrag();
                return;
            }

            var anchor = ClampAnchorToGrid(gridController.WorldToGrid(worldPoint));

            if (_movingPieceId.HasValue)
            {
                if (placementController.TryRelocate(_movingPieceId.Value, anchor, FixedRotation, out var piece))
                    FinishPlacement(piece, anchor);
                else
                    RestorePreviousPlacement();
            }
            else if (placementController.TryPlace(_pieceView.Data, anchor, FixedRotation, out var placedPiece))
            {
                FinishPlacement(placedPiece, anchor);
            }
            else
            {
                ReturnToSpawn();
            }

            _movingPieceId = null;
        }

        private void FinishPlacement(PathPieceModel piece, GridPos anchor)
        {
            _pieceView.MarkPlaced(gridController.GetPieceWorldPosition(_pieceView, _pieceView.Data, anchor, FixedRotation));
            _pieceView.BindPlacedModel(piece);

            if (gridPiecesParent != null)
                transform.SetParent(gridPiecesParent, true);
        }

        private void RestorePreviousPlacement()
        {
            if (!_movingPieceId.HasValue)
            {
                ReturnToSpawn();
                return;
            }

            if (placementController.TryRelocate(_movingPieceId.Value, _lastAnchor, FixedRotation, out var piece))
            {
                FinishPlacement(piece, _lastAnchor);
                return;
            }

            ReturnToSpawn();
        }

        private void ReturnToSpawn()
        {
            if (_movingPieceId.HasValue)
            {
                placementController.ReturnPieceToSpawn(_movingPieceId.Value);

                if (placementController.TryGetSpawn(_movingPieceId.Value, out var spawn))
                {
                    _pieceView.ResetToSpawn();
                    _pieceView.MarkPlaced(
                        gridController.GetPieceWorldPosition(_pieceView, _pieceView.Data, spawn.Anchor, FixedRotation));

                    if (gridController.Level.TryGetPiece(_movingPieceId.Value, out var piece))
                        _pieceView.BindPlacedModel(piece);
                }
                else
                {
                    _pieceView.ResetToSpawn();
                }
            }
            else
            {
                _pieceView.ResetToSpawn();
            }
        }

        private void CancelDrag()
        {
            if (_movingPieceId.HasValue)
                RestorePreviousPlacement();
            else
                ReturnToSpawn();

            _movingPieceId = null;
        }

        /// <summary>Keeps every cell the piece would occupy inside the grid so it can't be dragged off-board.</summary>
        private GridPos ClampAnchorToGrid(GridPos anchor)
        {
            if (gridController?.Level == null || _pieceView?.Data == null)
                return anchor;

            var width = gridController.Grid.Width;
            var height = gridController.Grid.Height;

            var minX = int.MaxValue;
            var maxX = int.MinValue;
            var minY = int.MaxValue;
            var maxY = int.MinValue;

            foreach (var cell in _pieceView.Data.GetOccupiedCells(anchor, FixedRotation))
            {
                if (cell.X < minX) minX = cell.X;
                if (cell.X > maxX) maxX = cell.X;
                if (cell.Y < minY) minY = cell.Y;
                if (cell.Y > maxY) maxY = cell.Y;
            }

            if (minX == int.MaxValue)
                return anchor;

            var shiftX = 0;
            var shiftY = 0;

            if (minX < 0) shiftX = -minX;
            else if (maxX > width - 1) shiftX = width - 1 - maxX;

            if (minY < 0) shiftY = -minY;
            else if (maxY > height - 1) shiftY = height - 1 - maxY;

            return new GridPos(anchor.X + shiftX, anchor.Y + shiftY);
        }

        private bool IsPointerOverPiece()        {
            var ray = inputCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out var hit, 500f, pickMask, QueryTriggerInteraction.Ignore))
                return false;

            return hit.transform == transform || hit.transform.IsChildOf(transform);
        }

        private bool TryGetWorldPointOnPlane(out Vector3 worldPoint)
        {
            worldPoint = default;

            if (inputCamera == null)
                return false;

            var ray = inputCamera.ScreenPointToRay(Input.mousePosition);
            if (!_dragPlane.Raycast(ray, out var distance))
                return false;

            worldPoint = ray.GetPoint(distance);
            return true;
        }

        private void ResolveReferences()
        {
            if (gridController == null)
                gridController = FindFirstObjectByType<GridController>();

            if (placementController == null)
                placementController = FindFirstObjectByType<PiecePlacementController>();

            if (_bottlePathController == null)
                _bottlePathController = FindFirstObjectByType<BottlePathController>();

            if (inputCamera == null)
                inputCamera = Camera.main;
        }
    }
}
