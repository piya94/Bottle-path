using BottlePath.Controller;
using BottlePath.Events;
using BottlePath.Model;
using UnityEngine;

namespace BottlePath.View
{
    public class GridCellView : MonoBehaviour
    {
        [SerializeField] private Renderer cellRenderer;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color validHighlightColor = new Color(0.5f, 1f, 0.5f, 1f);
        [SerializeField] private Color invalidHighlightColor = new Color(1f, 0.45f, 0.45f, 1f);

        private MaterialPropertyBlock _propertyBlock;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public GridPos Position { get; private set; }

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();

            if (cellRenderer == null)
                cellRenderer = GetComponentInChildren<Renderer>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PiecePlacementPreviewEvent>(OnPlacementPreview);
            EventBus.Subscribe<PiecePlacedEvent>(OnPiecePlaced);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PiecePlacementPreviewEvent>(OnPlacementPreview);
            EventBus.Unsubscribe<PiecePlacedEvent>(OnPiecePlaced);
        }

        public void Initialize(GridPos position)
        {
            Position = position;
            gameObject.name = $"Cell_{position.X}_{position.Y}";
            SetColor(normalColor);
        }

        private void OnPlacementPreview(PiecePlacementPreviewEvent evt)
        {
            var isOccupied = false;

            foreach (var occupiedCell in evt.Piece.GetOccupiedCells())
            {
                if (occupiedCell != Position)
                    continue;

                isOccupied = true;
                break;
            }

            if (!isOccupied)
            {
                SetColor(normalColor);
                return;
            }

            SetColor(evt.IsValid ? validHighlightColor : invalidHighlightColor);
        }

        private void OnPiecePlaced(PiecePlacedEvent evt)
        {
            SetColor(normalColor);
        }

        private void SetColor(Color color)
        {
            if (cellRenderer == null)
                return;

            cellRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(ColorId, color);
            cellRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
