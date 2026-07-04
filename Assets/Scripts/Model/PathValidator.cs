using System.Collections.Generic;
using BottlePath.Data;

namespace BottlePath.Model
{
    public readonly struct PathValidationResult
    {
        public bool IsValid { get; }
        public IReadOnlyList<GridPos> Path { get; }

        public PathValidationResult(bool isValid, IReadOnlyList<GridPos> path)
        {
            IsValid = isValid;
            Path = path ?? System.Array.Empty<GridPos>();
        }

        public static PathValidationResult Invalid { get; } = new PathValidationResult(false, null);
    }

    /// <summary>
    /// Route for a single bottle: a clear path of grid cells from the entry to the source
    /// cell beside a target hole, ending on the hole's cell.
    /// </summary>
    public readonly struct BottleRoute
    {
        public bool IsValid { get; }
        public IReadOnlyList<GridPos> Path { get; }
        public int TargetSlotId { get; }
        public GridPos TargetCell { get; }

        public BottleRoute(bool isValid, IReadOnlyList<GridPos> path, int targetSlotId, GridPos targetCell)
        {
            IsValid = isValid;
            Path = path ?? System.Array.Empty<GridPos>();
            TargetSlotId = targetSlotId;
            TargetCell = targetCell;
        }

        public static BottleRoute Invalid { get; } = new BottleRoute(false, null, -1, default);
    }

    /// <summary>
    /// A hole is fillable only when it sits on a cell edge that borders an OPEN grid cell
    /// (empty and reachable from the entry). Bottles roll through empty cells only; holder
    /// pieces are obstacles. A hole facing walls or blocked cells on every edge is not open,
    /// so the player must slide pieces to expose an open edge.
    /// </summary>
    public static class PathValidator
    {
        public static BottleRoute FindRoute(LevelModel level, BottleEntryData entry, int bottleColorId)
        {
            if (level == null || !entry.IsConfigured)
                return BottleRoute.Invalid;

            if (!level.Grid.IsInBounds(entry.Position))
                return BottleRoute.Invalid;

            var reachable = BuildReachableCells(level, entry.Position, out var previous);

            var found = false;
            var bestDistance = int.MaxValue;
            BottleHolderSlot bestSlot = default;
            GridPos bestSource = default;

            foreach (var slot in level.GetUnfilledMatchingSlots(bottleColorId))
            {
                if (!TryGetNearestSource(level, slot, reachable, out var source, out var distance))
                    continue;

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestSlot = slot;
                    bestSource = source;
                    found = true;
                }
            }

            if (!found)
                return BottleRoute.Invalid;

            var path = ReconstructPath(previous, entry.Position, bestSource);
            path.Add(bestSlot.GridCell);
            return new BottleRoute(true, path, bestSlot.SlotId, bestSlot.GridCell);
        }

        /// <summary>
        /// Finds and returns all unfilled slots on the board that are currently clear 
        /// and reachable from the entry point, completely ignoring color restrictions.
        /// </summary>
        public static List<BottleRoute> FindAllClearRoutes(LevelModel level, BottleEntryData entry)
        {
            var clearRoutes = new List<BottleRoute>();

            if (level == null || !entry.IsConfigured || !level.Grid.IsInBounds(entry.Position))
                return clearRoutes;

            // 1. Map all reachable walkable grid cells via a single BFS traversal
            var reachable = BuildReachableCells(level, entry.Position, out var previous);

            // 2. Loop through EVERY single unfilled slot on the level board
            // (Assumes LevelModel exposes a list or method like level.BottleHolderSlots or level.GetAllUnfilledSlots())
            foreach (var slot in level.BottleHolderSlots) 
            {
                // Skip slots that are already occupied by a bottle
                if (slot.IsFilled)
                    continue;
                // 3. Verify if this hole can be reached via any of its adjacent edge cells
                if (!TryGetNearestSource(level, slot, reachable, out var source, out _))
                    continue; // Blocked or walled off completely

                // 4. Trace the distinct coordinate waypoint route back to the entry position
                var path = ReconstructPath(previous, entry.Position, source);
                path.Add(slot.GridCell);

                // 5. Pack it into the route structure array
                clearRoutes.Add(new BottleRoute(true, path, slot.SlotId, slot.GridCell));
            }

            return clearRoutes;
        }

        public static BottleRoute FindRouteToSlot(
            LevelModel level,
            BottleEntryData entry,
            int bottleColorId,
            int targetSlotId)
        {
            if (level == null || !entry.IsConfigured)
                return BottleRoute.Invalid;

            if (!level.TryGetHolderSlot(targetSlotId, out var targetSlot) || targetSlot.IsFilled)
                return BottleRoute.Invalid;

            if (!level.TryGetPiece(targetSlot.PieceId, out var piece) || piece.ColorId != bottleColorId)
                return BottleRoute.Invalid;

            if (!level.Grid.IsInBounds(entry.Position))
                return BottleRoute.Invalid;

            var reachable = BuildReachableCells(level, entry.Position, out var previous);

            if (!TryGetNearestSource(level, targetSlot, reachable, out var source, out _))
                return BottleRoute.Invalid;

            var path = ReconstructPath(previous, entry.Position, source);
            path.Add(targetSlot.GridCell);
            return new BottleRoute(true, path, targetSlot.SlotId, targetSlot.GridCell);
        }

        /// <summary>
        /// The nearest reachable open cell that borders one of the hole's edges. That is the
        /// cell a bottle rolls from before dropping into the hole.
        /// </summary>
        private static bool TryGetNearestSource(
            LevelModel level,
            BottleHolderSlot slot,
            IReadOnlyDictionary<GridPos, int> reachable,
            out GridPos source,
            out int distance)
        {
            source = default;
            distance = int.MaxValue;
            var found = false;

            foreach (var edge in level.GetHoleEdgeDirections(slot))
            {
                var neighbor = slot.GridCell.Offset(edge);

                if (!reachable.TryGetValue(neighbor, out var d) || d >= distance)
                    continue;

                distance = d;
                source = neighbor;
                found = true;
            }

            return found;
        }

        /// <summary>BFS over empty cells from the entry, recording distance and predecessors.</summary>
        private static Dictionary<GridPos, int> BuildReachableCells(
            LevelModel level,
            GridPos start,
            out Dictionary<GridPos, GridPos> previous)
        {
            var distance = new Dictionary<GridPos, int> { [start] = 0 };
            previous = new Dictionary<GridPos, GridPos>();

            var queue = new Queue<GridPos>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                foreach (var (neighbor, _) in current.Neighbors())
                {
                    if (distance.ContainsKey(neighbor) || !level.IsEmptyWalkable(neighbor))
                        continue;

                    distance[neighbor] = distance[current] + 1;
                    previous[neighbor] = current;
                    queue.Enqueue(neighbor);
                }
            }

            return distance;
        }

        private static List<GridPos> ReconstructPath(
            Dictionary<GridPos, GridPos> previous,
            GridPos start,
            GridPos goal)
        {
            var path = new List<GridPos>();
            var current = goal;

            while (true)
            {
                path.Add(current);

                if (current == start || !previous.TryGetValue(current, out var prev))
                    break;

                current = prev;
            }

            path.Reverse();
            return path;
        }
    }
}
