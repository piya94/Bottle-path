using System.Collections.Generic;
using BottlePath.Data;
using BottlePath.Model;
using DG.Tweening;
using UnityEngine;

namespace BottlePath.View
{
    public class PathPieceView : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Transform holeContainer;
        [SerializeField] private List<Transform> holeTransforms = new List<Transform>();
        [SerializeField] private Color validPreviewColor = new Color(0.4f, 1f, 0.4f, 1f);
        [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color placedColor = Color.white;
        [SerializeField] private Vector3 placementOffset;

        [Header("Lid Pieces")]
        [SerializeField] private Transform flap1; // pCube1
        [SerializeField] private Transform flap2; // pCube2
        [SerializeField] private Transform tape;  // tape1
        
        [Header("Animation Settings")]
        [SerializeField] private float foldDuration = 0.3f;
        [SerializeField] private float tapeDuration = 0.2f;
        
        [SerializeField] private float hopHeight = 0.4f;
        [Tooltip("The rotation axis and angle when the flap is OPEN (e.g., pointing straight up).")]
        [SerializeField] private Vector3 flap1OpenRotation = new Vector3(0, 0, 90f);
        [SerializeField] private Vector3 flap2OpenRotation = new Vector3(0, 0, -90f);
    

        private Vector3 originalPieceScale;

        private GridPos _spawnAnchor;
        private int _spawnRotation;
        private Vector3 _meshCenterOffsetLocal;
        private bool _hasCachedOffset;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _propertyBlock;

        public PathPieceData Data { get; private set; }
        public PathPieceModel PlacedModel { get; private set; }
        public bool IsPlaced { get; private set; }
        public GridPos SpawnAnchor => _spawnAnchor;
        public int SpawnRotation => _spawnRotation;
        public IReadOnlyList<Transform> HoleTransforms => holeTransforms;

        private void Awake()
        {
            originalPieceScale = transform.localScale;
            _propertyBlock = new MaterialPropertyBlock();
            CacheHoleTransformsFromPrefab();

            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
        }

        public void Initialize(PathPieceData data, GridPos spawnAnchor, int spawnRotation)
        {
            Data = data;
            _spawnAnchor = spawnAnchor;
            _spawnRotation = spawnRotation;
            IsPlaced = false;
            PlacedModel = null;
            CacheHoleTransformsFromPrefab();
            CacheMeshCenterOffset();
            SetHolesVisible(true);
            SetPreviewState(true);
        }

        /// <summary>
        /// Shifts pivot so the visible mesh center sits on the grid target point.
        /// </summary>
        public Vector3 GetGridAlignedPosition(Vector3 gridTargetCenter)
        {
            CacheMeshCenterOffset();

            var offsetLocal = _meshCenterOffsetLocal + placementOffset;
            var offsetWorld = transform.TransformVector(new Vector3(offsetLocal.x, 0f, offsetLocal.z));

            gridTargetCenter.x -= offsetWorld.x;
            gridTargetCenter.z -= offsetWorld.z;
            return gridTargetCenter;
        }

        private void CacheMeshCenterOffset()
        {
            if (_hasCachedOffset)
                return;

            _hasCachedOffset = true;

            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();

            var hasBounds = false;
            var bounds = new Bounds();

            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || renderer.transform.name.StartsWith("Hole"))
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                _meshCenterOffsetLocal = Vector3.zero;
                return;
            }

            _meshCenterOffsetLocal = transform.InverseTransformPoint(bounds.center);
            _meshCenterOffsetLocal.y = 0f;
        }

        public void CacheHoleTransformsFromPrefab()
        {
            if (holeTransforms != null && holeTransforms.Count > 0)
                return;

            holeTransforms = new List<Transform>();
            var holesRoot = transform.Find("Holes");
            if (holesRoot == null)
                return;

            for (var i = 0; i < holesRoot.childCount; i++)
            {
                var child = holesRoot.GetChild(i);
                if (child.name.StartsWith("Hole"))
                    holeTransforms.Add(child);
            }

            holeTransforms.Sort((a, b) => GetHoleSortKey(a.name).CompareTo(GetHoleSortKey(b.name)));
        }

        public bool TryGetHoleWorldPosition(int holeIndex, out Vector3 worldPosition)
        {
            worldPosition = default;

            if (holeTransforms == null || holeIndex < 0 || holeIndex >= holeTransforms.Count)
                return false;

            var hole = holeTransforms[holeIndex];
            if (hole == null)
                return false;

            worldPosition = hole.position;
            return true;
        }

        public bool TryGetHoleTransform(int holeIndex, out Transform holeTransform)
        {
            holeTransform = null;

            if (holeTransforms == null || holeIndex < 0 || holeIndex >= holeTransforms.Count)
                return false;

            holeTransform = holeTransforms[holeIndex];
            return holeTransform != null;
        }

        /// <summary>Parents the bottle under this piece so it moves when the holder is dragged.</summary>
        public void AttachBottleToHole(BottleView bottle, int holeIndex)
        {
            if (bottle == null || !TryGetHoleTransform(holeIndex, out var hole) || hole == null)
                return;

            bottle.SettleOnPiece(holeContainer, hole);
            hole.GetChild(0).gameObject.SetActive(true);
            hole.GetChild(0).GetComponent<ParticleSystem>().Play();
        }

        public void SetPreviewState(bool isValid)
        {
            ApplyColor(isValid ? validPreviewColor : invalidPreviewColor);
        }

        public void MarkPlaced(Vector3 worldPosition)
        {
            IsPlaced = true;
            transform.position = worldPosition;
            ApplyColor(placedColor);
            SetHolesVisible(true);
        }

        public void BindPlacedModel(PathPieceModel model)
        {
            PlacedModel = model;
            SetHolesVisible(model != null);
        }

        public void BeginGridDrag()
        {
            IsPlaced = false;
            PlacedModel = null;
            SetHolesVisible(false);
            SetPreviewState(true);
        }

        public void ResetToSpawn()
        {
            IsPlaced = false;
            PlacedModel = null;
            SetHolesVisible(true);
            SetPreviewState(true);
        }

        public void SetHolesVisible(bool visible)
        {
            if (holeTransforms == null)
                return;

            for (var i = 0; i < holeTransforms.Count; i++)
            {
                if (holeTransforms[i] != null)
                    holeTransforms[i].gameObject.SetActive(visible);
            }
        }

        public void ShowLidAnimation()
        {            

            Vector3 basePosition = transform.localPosition;
            // 2. Create the sequence
            Sequence sealSequence = DOTween.Sequence();
            // STEP A: Wait for the bottle to finish moving down the path
            sealSequence.AppendInterval(0.3f);

            // STEP B: The moment the delay ends, make the flaps pop into existence and set their rotations
            sealSequence.AppendCallback(() =>
            {
                flap1.gameObject.SetActive(true);
                flap2.gameObject.SetActive(true);
                
                flap1.localEulerAngles = flap1OpenRotation;
                flap2.localEulerAngles = flap2OpenRotation;

                // Hide the tape initially by squashing it on its localized axis
                tape.localScale = new Vector3(0f, 1f, 1f);
                tape.gameObject.SetActive(true);
            });
            float totalCloseDuration = 0.3f;

            Vector3 launchStretchScale = new Vector3(originalPieceScale.x * 0.85f, originalPieceScale.y * 1.3f, originalPieceScale.z * 0.85f);

            // Move the entire box up, then snap it right back down when the flaps slam shut
            sealSequence.Append(transform.DOLocalMoveY(basePosition.y + hopHeight, totalCloseDuration * 0.4f).SetEase(Ease.OutCubic));
            // sealSequence.Join(transform.DOScale(launchStretchScale, totalCloseDuration).SetEase(Ease.OutCubic));        // 3. HIDE BOTTLES + FOLD FLAPS
            float bottleHideDuration = foldDuration * 0.7f; 
            sealSequence.Join(holeContainer.DOScale(Vector3.zero, bottleHideDuration).SetEase(Ease.InQuad));
            // We use DOLocalRotate to ensure it ignores the parent's world rotation
            sealSequence.Join(flap1.DOLocalRotate(Vector3.zero, foldDuration).SetEase(Ease.OutBounce));
            sealSequence.Join(flap2.DOLocalRotate(Vector3.zero, foldDuration).SetEase(Ease.OutBounce));

            sealSequence.AppendCallback(() => holeContainer.gameObject.SetActive(false));

            sealSequence.Append(transform.DOLocalMoveY(basePosition.y, totalCloseDuration * 0.8f).SetEase(Ease.InQuad));
            // 4. After flaps are down, pop/stretch the tape into existence
            sealSequence.Append(tape.DOScale(Vector3.one, tapeDuration).SetEase(Ease.OutBack));

            Vector3 squashScale = new Vector3(originalPieceScale.x * 1.15f, originalPieceScale.y * 0.8f, originalPieceScale.z * 1.15f);
            sealSequence.Append(transform.DOScale(squashScale, 0.08f).SetEase(Ease.OutQuad));
            sealSequence.Append(transform.DOScale(originalPieceScale, 0.1f).SetEase(Ease.OutBack));
        }

        private static int GetHoleSortKey(string holeName)
        {
            var underscore = holeName.LastIndexOf('_');
            if (underscore < 0 || underscore >= holeName.Length - 1)
                return int.MaxValue;

            return int.TryParse(holeName.Substring(underscore + 1), out var value) ? value : int.MaxValue;
        }

        private void ApplyColor(Color color)
        {
            if (renderers == null)
                return;

            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;

                renderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(ColorId, color);
                renderers[i].SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
