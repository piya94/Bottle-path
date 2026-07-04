using BottlePath.Controller;
using BottlePath.Events;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.View
{
    public class GridView : MonoBehaviour
    {
        [SerializeField] private GridCellView cellPrefab;
        [SerializeField] private Transform cellParent;
        [SerializeField] private GridController gridController;

        private bool _gridBuilt;

        private void OnEnable()
        {
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Subscribe<GridCreatedEvent>(OnGridCreated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<GridCreatedEvent>(OnGridCreated);
        }

        private void Start()
        {
            if (_gridBuilt || gridController == null || gridController.Grid == null)
                return;

          //  OnGridCreated(new GridCreatedEvent(gridController.Grid));
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            _gridBuilt = false;
        }

        private void OnGridCreated(GridCreatedEvent evt)
        {
            if (_gridBuilt)
                return;

            _gridBuilt = true;
            CreateGrid(evt.Grid);
        }

        private void CreateGrid(GridModel grid)
        {
            ClearChildren(cellParent);

            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    var pos = new GridPos(x, y);
                    var worldPos = gridController.GridToWorld(pos);

                    var cell = Instantiate(cellPrefab, worldPos, Quaternion.identity, cellParent);
                    cell.Initialize(pos);
                }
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