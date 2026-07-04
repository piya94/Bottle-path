using BottlePath.Controller;
using BottlePath.Data;
using BottlePath.Events;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.View
{
    /// <summary>
    /// Spawns draggable holder pieces on the grid at their level start positions.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class LevelView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridController gridController;
        [SerializeField] private PiecePlacementController placementController;
        [SerializeField] private Transform gridPiecesParent;
        [SerializeField] private GameObject defaultPiecePrefab;

        [Header("Visual")]
        [SerializeField] private Color fallbackPieceColor = new Color(0.25f, 0.65f, 1f);

        private bool _hasSpawned;

        private void Awake()
        {
            ResolveReferences();
            EnsureParentTransforms();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LevelLoadedEvent>(OnLevelLoaded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelLoadedEvent>(OnLevelLoaded);
        }

        private void Start()
        {
            TrySpawnFromExistingLevel();
        }

        private void OnLevelLoaded(LevelLoadedEvent evt)
        {
            if (evt.LevelData == null || evt.Level == null)
            {
                Debug.LogError("LevelView: LevelLoadedEvent received with null data.");
                return;
            }

            _hasSpawned = false;

            SpawnLevel(evt.LevelData, evt.Level);
        }

        private void TrySpawnFromExistingLevel()
        {
            if (_hasSpawned || gridController == null || gridController.Level == null)
                return;

            SpawnLevel(gridController.LevelData, gridController.Level);
        }

        private void SpawnLevel(LevelData levelData, LevelModel level)
        {
            if (_hasSpawned)
                return;

            ResolveReferences();
            EnsureParentTransforms();

            _hasSpawned = true;
            ClearChildren(gridPiecesParent);

            var count = SpawnGridPieces(levelData, level);

            if (count == 0)
                Debug.LogError("LevelView: No grid pieces. Assign Available Pieces on LevelDataSO.");
            else
                Debug.Log($"LevelView: {count} draggable holder piece(s) on grid.");
        }

        private int SpawnGridPieces(LevelData levelData, LevelModel level)
        {
            if (levelData.AvailablePieces == null || levelData.AvailablePieces.Length == 0)
                return 0;

            var count = 0;
            var nextId = 1;
Debug.Log("SpawnGridPieces: " + levelData.Height + " " + levelData.Width);
            foreach (var spawn in levelData.AvailablePieces)
            {
                if (spawn.PieceData == null)
                    continue;
Debug.Log($"Processing piece definition: {spawn.PieceData.DisplayName} target ID: {nextId}");
                if (!level.TryGetPiece(nextId, out var pieceModel))
                {
                    Debug.LogWarning($"LevelView: Missing model for grid piece id {nextId}.");
                    nextId++;
                    continue;
                }

                CreatePlacedPieceView(spawn.PieceData, pieceModel, spawn.Position, spawn.RotationSteps);
                nextId++;
                count++;
            }

            return count;
        }

        private void CreatePlacedPieceView(
            PathPieceData pieceData,
            PathPieceModel pieceModel,
            GridPos anchor,
            int rotationSteps)
        {
            var prefab = pieceData.Prefab != null ? pieceData.Prefab : defaultPiecePrefab;
            GameObject instance=null;

            if (prefab != null)
            {
                instance = Instantiate(prefab);
                instance.transform.SetParent(gridPiecesParent, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
            }

            instance.name = string.IsNullOrWhiteSpace(pieceData.DisplayName)
                ? $"Piece_{pieceModel.Id}"
                : pieceData.DisplayName;

            var view = instance.GetComponent<PathPieceView>();
            if (view == null)
                view = instance.AddComponent<PathPieceView>();

            view.Initialize(pieceData, anchor, rotationSteps);
            EnsurePickCollider(instance);

            view.MarkPlaced(gridController.GetPieceWorldPosition(view, pieceData, anchor, rotationSteps));
            view.BindPlacedModel(pieceModel);

            var dragController = instance.GetComponent<DragPieceController>();
            if (dragController == null)
                dragController = instance.AddComponent<DragPieceController>();

            dragController.Initialize(gridController, placementController, gridPiecesParent);
        }

        private void EnsurePickCollider(GameObject instance)
        {
            if (instance.GetComponent<Collider>() != null)
                return;

            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                instance.AddComponent<BoxCollider>();
                return;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null && !renderers[i].transform.name.StartsWith("Hole"))
                    bounds.Encapsulate(renderers[i].bounds);
            }

            var box = instance.AddComponent<BoxCollider>();
            box.center = instance.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size;
        }
       

        private void ResolveReferences()
        {
            if (gridController == null)
                gridController = FindFirstObjectByType<GridController>();

            if (placementController == null)
                placementController = FindFirstObjectByType<PiecePlacementController>();
        }

        private void EnsureParentTransforms()
        {
            EnsureParent(ref gridPiecesParent, "GridPieces");
        }

        private void EnsureParent(ref Transform parent, string childName)
        {
            if (parent != null)
                return;

            var existing = transform.Find(childName);
            if (existing != null)
            {
                parent = existing;
                return;
            }

            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            parent = child.transform;
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null)
                return;

            for (var i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
