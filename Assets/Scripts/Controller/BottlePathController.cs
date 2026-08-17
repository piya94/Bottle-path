using System;
using System.Collections;
using System.Collections.Generic;
using BottlePath.Data;
using BottlePath.Events;
using BottlePath.Model;
using BottlePath.View;
using DG.Tweening;
using UnityEngine;

namespace BottlePath.Controller
{
    /// <summary>
    /// Rolls bottles one at a time from the entry point along a clear path into the
    /// nearest empty, color-matched hole. A bottle that arrives stays in its hole and
    /// the next bottle targets another hole. When no clear path exists the queue waits
    /// until the player moves a holder piece to open a route.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class BottlePathController : MonoBehaviour
    {
        [SerializeField] private GridController gridController;
        [Tooltip("Extra height added on top of the grid piece surface height while a bottle rolls/rests.")]
        [SerializeField] private float heightOffset = 0f;
        [SerializeField] private float moveDelay = 0.25f;
        [SerializeField] private float delayBetweenBottles = 0.4f;

        private readonly Dictionary<int, BottleView> _bottleViews = new Dictionary<int, BottleView>();

        // Tracks slots reserved by in-flight bottles without touching LevelModel state prematurely!
        private readonly HashSet<int> _reservedSlotIds = new HashSet<int>();
        private Coroutine _moveRoutine;

        private float TravelHeight =>
            (gridController != null ? gridController.PieceSurfaceHeight : 0.5f) + heightOffset;


        public bool IsAnyBottleMoving => _moveRoutine != null;

        private void Awake()
        {
            if (gridController == null)
                gridController = FindFirstObjectByType<GridController>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LevelLoadedEvent>(OnLevelLoaded);
            EventBus.Subscribe<PiecePlacedEvent>(OnPiecePlaced);
            EventBus.Subscribe<LevelStartEvent>(OnLevelStart);
            EventBus.Subscribe<LevelFailedEvent>(OnLevelFailed);
        }

       


        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelLoadedEvent>(OnLevelLoaded);
            EventBus.Unsubscribe<PiecePlacedEvent>(OnPiecePlaced);
            EventBus.Unsubscribe<LevelStartEvent>(OnLevelStart);
            EventBus.Unsubscribe<LevelFailedEvent>(OnLevelFailed);
        }

        private void OnLevelLoaded(LevelLoadedEvent evt)
        {
            CacheBottleViews();
            RepositionQueue();
            //TryMoveBottles();
        }
        private void OnLevelStart(LevelStartEvent evt)
        {
            PublishUnblockedHoles();
            TryMoveBottles();
        }
        private void StopAllBottleMovement()
        {
            if (_moveRoutine != null)
            {
                StopCoroutine(_moveRoutine);
            }
            _moveRoutine = null;
            StopAllCoroutines();
        }
        private void OnLevelFailed(LevelFailedEvent evt)
        {
            // Halt all movement logic immediately!
            StopAllBottleMovement();
        }
        private void OnPiecePlaced(PiecePlacedEvent evt)
        {            
            
            // A holder moved: a previously blocked path may now be open.
           TryMoveBottles();
           
        }
        private void PublishUnblockedHoles()
        {
            if (gridController?.Level == null || gridController.LevelData == null)
                return;
            var activeBottle = GetNextActiveBottle();
            if (activeBottle == null)
            {
                // No bottles left to highlight holes for
                EventBus.Publish(new UnblockedHolesChangedEvent(new List<int>()));
                return;
            }
            // Call the color-agnostic route calculator we designed in the previous step[cite: 4]
            var clearRoutes = PathValidator.FindAllClearRoutes(gridController.Level, gridController.LevelData.BottleEntry);
            
            List<int> unblockedIds = new List<int>();
            foreach (var route in clearRoutes)
            {
                // Check slot color matches active bottle
                if (gridController.Level.TryGetHolderSlot(route.TargetSlotId, out var slot) &&
                    gridController.Level.TryGetPiece(slot.PieceId, out var piece) &&
                    piece.ColorId == activeBottle.BottleTypeId)
                {
                    // KEEP THE HIGHLIGHT VISIBLE even if a bottle is currently traveling towards it!
                    unblockedIds.Add(route.TargetSlotId);
                }
            }

            // Broadcast the calculated list to the rendering layer safely
            EventBus.Publish(new UnblockedHolesChangedEvent(unblockedIds));
        }
        private void CacheBottleViews()
        {
            _bottleViews.Clear();

            var views = FindObjectsByType<BottleView>(FindObjectsSortMode.None);
            for (var i = 0; i < views.Length; i++)
            {
                var view = views[i];
                if (view.Model == null)
                    continue;

                _bottleViews[view.Model.Id] = view;
            }
        }

        private void TryMoveBottles()
        {
            if (gridController?.Level == null || gridController.LevelData == null)
                return;

            if (!gridController.LevelData.HasBottleEntry)
                return;

            if (_moveRoutine != null)
                return;

            _moveRoutine = StartCoroutine(ProcessBottleQueue());
        }

        private IEnumerator ProcessBottleQueue()
        {
            yield return new WaitForSeconds(moveDelay);

            while (true)
            {
                var bottle = GetNextActiveBottle();
                if (bottle == null)
                    break;

                // Sample real prefab hole positions so validation matches manual / 2-cell layouts.
                gridController.RefreshHoleGeometry();
                PublishUnblockedHoles();
                var entry = gridController.LevelData.BottleEntry;
                //var route = PathValidator.FindRoute(gridController.Level, entry, bottle.BottleTypeId);
                var route = FindUnreservedRoute(bottle, entry);

                EventBus.Publish(new PathValidationChangedEvent(
                    new PathValidationResult(route.IsValid, route.Path)));

                // Front bottle is blocked; the whole queue waits for the player.
                if (!route.IsValid)
                    break;

                _reservedSlotIds.Add(route.TargetSlotId);
                StartCoroutine(MoveBottleAlongRoute(bottle, route));
               // yield return MoveBottleAlongRoute(bottle, route);
                RepositionQueue();
                yield return new WaitForSeconds(delayBetweenBottles);
            }

            _moveRoutine = null;
        }
/// <summary>Finds a route to a slot that hasn't been targeted by an in-flight bottle.</summary>
        private BottleRoute FindUnreservedRoute(BottleModel bottle, BottleEntryData entry)
        {
            // First check standard shortest route
            var primaryRoute = PathValidator.FindRoute(gridController.Level, entry, bottle.BottleTypeId);
            if (primaryRoute.IsValid && !_reservedSlotIds.Contains(primaryRoute.TargetSlotId))
            {
                return primaryRoute;
            }

            // If primary target slot is already targeted by an in-flight bottle, find alternative clear slot
            var allRoutes = PathValidator.FindAllClearRoutes(gridController.Level, entry);
            foreach (var route in allRoutes)
            {
                if (_reservedSlotIds.Contains(route.TargetSlotId))
                    continue;

                // Verify matching color
                if (gridController.Level.TryGetHolderSlot(route.TargetSlotId, out var slot) &&
                    gridController.Level.TryGetPiece(slot.PieceId, out var piece) &&
                    piece.ColorId == bottle.BottleTypeId)
                {
                    return route;
                }
            }

            return BottleRoute.Invalid;
        }
        private IEnumerator MoveBottleAlongRoute(BottleModel bottle, BottleRoute route)
        {
            if (!TryGetView(bottle, out var view))
                yield break;

            bottle.MarkMoving();
            var moveSpeed = view.Data != null ? view.Data.MoveSpeed : 5f;
            var waypoints = BuildWaypoints(bottle, route);

            if (waypoints.Count < 2)
                    yield break;

                        
            var entry = gridController.LevelData.BottleEntry;
/*
            var liveRoute = PathValidator.FindRouteToSlot(
                            gridController.Level,
                            entry,
                            bottle.BottleTypeId,
                            route.TargetSlotId);

            if (!liveRoute.IsValid)
            {
                bottle.MarkStopped(gridController.WorldToGrid(view.transform.position));
                yield break;
            }
*/
            // Make sure bottle starts at queue position.
            view.SetWorldPosition(waypoints[0]);

            // Move through the COMPLETE path in one continuous animation.
            if (waypoints.Count > 2)
            {
                yield return MoveAlongEntirePath(view, waypoints, moveSpeed);
            }
            // JUMP INTO THE TARGET HOLE FROM THE LAST GRID WAYPOINT
            Vector3 from = view.transform.position;
            Vector3 target = waypoints[waypoints.Count - 1];


            // Final movement into the holder.
            yield return JumpTo(view,from,target,moveSpeed);                
            //  BOTTLE HAS LANDED: Now remove slot from reservation & fill model
            _reservedSlotIds.Remove(route.TargetSlotId);
           
/*
            for (var i = 1; i < waypoints.Count; i++)
            {
                // Path must stay clear while rolling; a filled hole ahead blocks movement.
                var liveRoute = PathValidator.FindRouteToSlot(
                    gridController.Level,
                    entry,
                    bottle.BottleTypeId,
                    route.TargetSlotId);

                if (!liveRoute.IsValid)
                {
                    bottle.MarkStopped(gridController.WorldToGrid(view.transform.position));
                    yield break;
                }
                if(i==waypoints.Count-1)
                {
                    //jump to the target slot
                    yield return JumpTo(view, waypoints[i - 1], waypoints[i], 10);
                    
                }else
                {
                    yield return MoveTo(view, waypoints[i - 1], waypoints[i], moveSpeed);
                }
                
            }
            */

            // Occupy the hole only when the path from the entry is still clear.
            if (!gridController.Level.TryFillHolderSlotWithClearPath(
                    route.TargetSlotId,
                    entry,
                    bottle.BottleTypeId))
            {
                bottle.MarkStopped(gridController.WorldToGrid(view.transform.position));
                yield break;
            }

            bottle.MarkCollected(route.TargetCell);
            gridController.TryAttachBottleToSlot(view, route.TargetSlotId);

            Vector3 targetLocalScale = view.transform.localScale;
            TriggerLandingJuiceLocal(view, targetLocalScale);

            PublishUnblockedHoles();//update the unblocked holes
            EventBus.Publish(new BottleHolderSlotsChangedEvent(gridController.Level.BottleHolderSlots));
        }

        private IEnumerator MoveAlongEntirePath(BottleView view,List<Vector3> waypoints,float speed)
        {
            // -----------------------------------------
            // Calculate total path length
            // -----------------------------------------
            int finalIndex = waypoints.Count - 1;

                if (finalIndex <= 1)
                    yield break;
            float totalDistance = 0f;

            for (int i = 1; i < finalIndex; i++)
            {
                totalDistance += Vector3.Distance(
                    waypoints[i - 1],
                    waypoints[i]);
            }

            if (totalDistance <= 0.001f)
            {
                view.SetWorldPosition(
                    waypoints[finalIndex-1]);

                yield break;
            }

            // Total animation duration.
            float duration =
                totalDistance /
                Mathf.Max(speed, 0.01f);

            float elapsed = 0f;

            // -----------------------------------------
            // Move continuously through the ENTIRE path
            // -----------------------------------------

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        elapsed / duration);

                // Smooth acceleration/deceleration.
                float distanceAlongPath =
                    SmoothStep(t) * totalDistance;

                Vector3 position =
                    GetPositionAlongPath(
                        waypoints,
                        distanceAlongPath);

                view.SetWorldPosition(position);

                yield return null;
            }

            // Make sure we finish exactly at target.
            view.SetWorldPosition(
                waypoints[finalIndex-1]);
        }

        private Vector3 GetPositionAlongPath(List<Vector3> waypoints,float distance)
        {
            float remainingDistance = distance;

            for (int i = 1; i < waypoints.Count; i++)
            {
                Vector3 from = waypoints[i - 1];

                Vector3 to = waypoints[i];

                float segmentDistance = Vector3.Distance(from,to);

                if (remainingDistance <= segmentDistance)
                {
                    float segmentT = remainingDistance / Mathf.Max(segmentDistance,0.0001f);

                    return Vector3.Lerp(from,to,segmentT);
                }

                remainingDistance -=segmentDistance;
            }

            return waypoints[waypoints.Count - 1];
        }
        private float SmoothStep(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private List<Vector3> BuildWaypoints(BottleModel bottle, BottleRoute route)
        { 
            var waypoints = new List<Vector3>
            {
                gridController.GetBottleQueueWorldPosition(0, TravelHeight)
            };

            var path = route.Path;
            for (var i = 0; i < path.Count; i++)
            {
                var isLast = i == path.Count - 1;

                if (isLast
                    && gridController.Level.TryGetHolderSlot(route.TargetSlotId, out var slot)
                    && gridController.TryGetHoleWorldPosition(slot, -1f, out var holePos))
                {
                    waypoints.Add(holePos);
                }
                else
                {
                    var world = gridController.GridToWorld(path[i]);
                    world.y = TravelHeight;
                    waypoints.Add(world);
                }
            }

            return waypoints;
        }

        private BottleModel GetNextActiveBottle()
        {
            var bottles = gridController.Level.Bottles;
            for (var i = 0; i < bottles.Count; i++)
            {
                if (!bottles[i].IsCollected && !bottles[i].IsMoving)
                    return bottles[i];
            }

            return null;
        }

        /// <summary>Shifts waiting bottles forward so the queue visibly advances.</summary>
        private void RepositionQueue()
        {
            var bottles = gridController.Level.Bottles;
            var order = 0;

            for (var i = 0; i < bottles.Count; i++)
            {
                var bottle = bottles[i];
                if (bottle.IsCollected || bottle.IsMoving)
                    continue;

                if (TryGetView(bottle, out var view))
                {
                    Vector3 targetPosition = gridController.GetBottleQueueWorldPosition(order, TravelHeight);
                    
                    // Smoothly slide to the new queue position
                    view.transform.DOMove(targetPosition, 0.3f).SetEase(Ease.OutQuad);
                }

                order++;
            }
        }

        private bool TryGetView(BottleModel bottle, out BottleView view)
        {
            if (_bottleViews.TryGetValue(bottle.Id, out view) && view != null)
                return true;

            CacheBottleViews();
            return _bottleViews.TryGetValue(bottle.Id, out view) && view != null;
        }

        private static IEnumerator MoveTo(BottleView view, Vector3 from, Vector3 to, float speed)
        {
            var distance = Vector3.Distance(from, to);
            if (distance <= 0.01f)
            {
                view.SetWorldPosition(to);
                yield break;
            }

            var duration = distance / Mathf.Max(speed, 0.01f);
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                float easedT = t * (2f - t);
                view.SetWorldPosition(Vector3.Lerp(from, to, easedT));
                yield return null;
            }

            view.SetWorldPosition(to);
        }
        private static IEnumerator JumpTo(BottleView view,Vector3 from,Vector3 to, float speed)
        {
            const float jumpHeight = 6f;
            var distance = Vector3.Distance(view.transform.position, to);
            if (distance <= 0.01f)
            {
                view.SetWorldPosition(to);
                yield break;
            }
            var duration = distance / Mathf.Max(speed, 0.01f);
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                float horizontalT = t * (2f - t); // Ease-Out Quad
                Vector3 currentPos=Vector3.Lerp(from, to, horizontalT);
                float heightOffset = Mathf.Sin(t * Mathf.PI) * jumpHeight;
                currentPos.y += heightOffset;
                view.SetWorldPosition(currentPos);
                yield return null;
            }

            view.SetWorldPosition(to);
        }
        private void TriggerLandingJuiceLocal(BottleView view, Vector3 defaultLocalScale)
        {
            // Kill any active scale tweens on this object to prevent compounding bugs
            view.transform.DOKill(true);

            // Calculate relative local squash & stretch steps based on its true target local scale
            Vector3 squashScale = new Vector3(defaultLocalScale.x * 1.25f, defaultLocalScale.y * 0.7f, defaultLocalScale.z * 1.25f);
            Vector3 stretchScale = new Vector3(defaultLocalScale.x * 0.9f, defaultLocalScale.y * 1.15f, defaultLocalScale.z * 0.9f);

            // Force snap to base local scale to clear any previous inherited distortion
            view.transform.localScale = defaultLocalScale;

            // Use DOTween.To to explicitly animate localScale safely, or use DOScale with local settings
            view.transform.DOScale(squashScale, 0.1f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    view.transform.DOScale(stretchScale, 0.12f)
                        .SetEase(Ease.InOutQuad)
                        .OnComplete(() =>
                        {
                            // Perfectly settles back to the clean local scale
                            view.transform.DOScale(defaultLocalScale, 0.15f).SetEase(Ease.OutElastic);
                        });
                });

          
        }
    }
    
}
