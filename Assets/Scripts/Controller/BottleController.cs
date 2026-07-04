using BottlePath.Data;
using BottlePath.Events;
using BottlePath.Model;
using BottlePath.View;
using UnityEngine;

namespace BottlePath.Controller
{
    [DefaultExecutionOrder(50)]
    public sealed class BottleController : MonoBehaviour
    {
        [SerializeField] private GridController gridController;
        [SerializeField] private Transform bottleParent;
        [SerializeField] private float bottleHeight = 0.5f;

        [Header("Track Settings")]
        [SerializeField] private GameObject straightMeshPrefab; // Assign your straight mesh asset here
        [SerializeField] private Transform trackParent;

        private bool _hasSpawned;

        private void Awake()
        {
            if (gridController == null)
                gridController = FindFirstObjectByType<GridController>();

            if (bottleParent == null)
            {
                var parentObject = new GameObject("Bottles");
                parentObject.transform.SetParent(transform, false);
                bottleParent = parentObject.transform;
            }
            if (trackParent == null)
            {
                var trackObject = new GameObject("ConveyorTracks");
                trackObject.transform.SetParent(transform, false);
                trackParent = trackObject.transform;
            }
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
            _hasSpawned = false;
            SpawnBottles(evt.Level);
        }

        private void TrySpawnFromExistingLevel()
        {
            if (_hasSpawned || gridController?.Level == null)
                return;

            SpawnBottles(gridController.Level);
        }

        private void SpawnBottles(LevelModel level)
        {
            if (_hasSpawned || level == null || level.Bottles.Count == 0)
                return;

            _hasSpawned = true;
            ClearChildren(bottleParent);
            ClearChildren(trackParent);

            var rowData = gridController.LevelData.BottleRow;

            // Build the static physical track under the queue layout
            GenerateTrackLayout(level.Bottles.Count);

            foreach (var bottle in level.Bottles)
            {
                var data = rowData.GetBottleData(bottle.RowIndex);
                if (data == null)
                    continue;

                var instance = Instantiate(data.Prefab);
                instance.transform.SetParent(bottleParent, false);
                instance.transform.position = gridController.GetBottleQueueWorldPosition(
                    bottle.RowIndex,
                    gridController.PieceSurfaceHeight + bottleHeight);

                var view = instance.GetComponent<BottleView>();
                if (view == null)
                    view = instance.AddComponent<BottleView>();

                view.Initialize(bottle, data);
            }

            Debug.Log($"BottleController: Spawned {level.Bottles.Count} bottle(s) in start row.");
        }
       
        /// <summary>
        /// Generates straight track meshes beneath the coordinate points where bottles sit.
        /// </summary>
        private void GenerateTrackLayout(int totalQueueSlots)
        {
            if (straightMeshPrefab == null) return;

            float surfaceHeight = gridController.PieceSurfaceHeight;

            // 1. Spawn straight pieces for the vertical queue lineup
            for (int i = 0; i < totalQueueSlots; i++)
            {
                Vector3 slotWorldPos = gridController.GetBottleQueueWorldPosition(i, -surfaceHeight-0.1f);
                
                GameObject trackPiece = Instantiate(straightMeshPrefab, trackParent);
                trackPiece.transform.position = slotWorldPos;
                
                // Align rotation to match the vertical lineup direction
                trackPiece.transform.rotation = Quaternion.Euler(gridController.GetTrackOrientation()); 
            }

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
