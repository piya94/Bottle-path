using System.Collections.Generic;
using BottlePath.Events;
using BottlePath.Controller;
using UnityEngine;
using DG.Tweening;

namespace BottlePath.View
{
    public class HoleHighlightView : MonoBehaviour
    {
        [SerializeField] private GridController gridController;
        [SerializeField] private GameObject highlightPrefab;
        [SerializeField] private float verticalOffset = 0.02f;
        [SerializeField] private float scaleDuration = 0.2f;

        private readonly Dictionary<int, GameObject> _activeHighlights = new Dictionary<int, GameObject>();
        private readonly Stack<GameObject> _pool = new Stack<GameObject>();

        private void Awake()
        {
            if (gridController == null)
                gridController = FindFirstObjectByType<GridController>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<UnblockedHolesChangedEvent>(OnUnblockedHolesChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<UnblockedHolesChangedEvent>(OnUnblockedHolesChanged);
            ClearAllHighlightsImmediately();
        }

        private void OnUnblockedHolesChanged(UnblockedHolesChangedEvent evt)
        {
            // Convert list to a HashSet for ultra-fast lookup checks
            HashSet<int> newUnblockedSet = new HashSet<int>(evt.UnblockedSlotIds);

            // 1. Clear out highlights for slots that are no longer reachable/blocked
            List<int> idsToRemove = new List<int>();
            foreach (var activeId in _activeHighlights.Keys)
            {
                if (!newUnblockedSet.Contains(activeId))
                {
                    idsToRemove.Add(activeId);
                }
            }

            foreach (var id in idsToRemove)
            {
                ClearHighlight(id); // Shrinks and pools the FX item
            }

            // 2. Add highlights for new slots that just opened up
            foreach (var slotId in evt.UnblockedSlotIds)
            {
                if (_activeHighlights.ContainsKey(slotId)) 
                    continue; // Already highlighted, skip

                // Lookup world space coordinate via gridController architecture[cite: 1]
                if (gridController.Level.TryGetHolderSlot(slotId, out var slot)
                    && gridController.TryGetHoleWorldPosition(slot, -1f, out Vector3 holeWorldPos))
                {
                    HighlightSlot(slotId, holeWorldPos);
                }
            }
        }


        private void ClearAllHighlightsImmediately()
        {
            List<int> activeIds = new List<int>(_activeHighlights.Keys);
            foreach (var id in activeIds)
            {
                ClearHighlight(id);
            }
        }

        public void HighlightSlot(int slotId, Vector3 targetWorldPos)
        {
            // Prevent duplicating if already highlighted
            if (_activeHighlights.ContainsKey(slotId)) return;

            GameObject highlight = GetHighlightObject();
            
            // Align perfectly over the calculated hole position
            Vector3 spawnPos = targetWorldPos;
            spawnPos.y += verticalOffset; 
            highlight.transform.position = spawnPos;

            highlight.SetActive(true);
            
            // Pop up juice animation
            Vector3 originalScale = highlightPrefab.transform.localScale;
            highlight.transform.localScale = Vector3.zero;
            highlight.transform.DOScale(originalScale, scaleDuration).SetEase(Ease.OutBack);

            _activeHighlights[slotId] = highlight;
        }

        public void ClearHighlight(int slotId)
        {
            if (!_activeHighlights.TryGetValue(slotId, out GameObject highlight)) return;

            _activeHighlights.Remove(slotId);

            // Smooth shrink down transition before pooling it back
            highlight.transform.DOKill();
            highlight.transform.DOScale(Vector3.zero, scaleDuration * 0.7f)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    highlight.SetActive(false);
                    _pool.Push(highlight);
                });
        }

        private GameObject GetHighlightObject()
        {
            if (_pool.Count > 0)
            {
                return _pool.Pop();
            }
            return Instantiate(highlightPrefab, transform);
        }
    }
}