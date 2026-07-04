# AI Chat Log — Bottle Path Unity Project

**Project:** Recreate [Bottle Path](https://play.google.com/store/apps/details?id=com.serenico.labs.bottle.path.jam.puzzle) core mechanics in Unity  
**Workspace:** `D:\Unity\Projects\Assignments\Bottle-path`  
**Test scene:** `Assets/Scenes/test.unity`  
**Transcript source:** [9c799f75-779c-4ffe-9356-e7e326d42337](agent-transcripts/9c799f75-779c-4ffe-9356-e7e326d42337.jsonl)

---

## Table of Contents

1. [Project Goal](#1-project-goal)
2. [Full Chat History (Chronological)](#2-full-chat-history-chronological)
3. [Step-by-Step Build Instructions](#3-step-by-step-build-instructions)
4. [Architecture](#4-architecture)
5. [Script Reference](#5-script-reference)
6. [Core Game Logic](#6-core-game-logic)
7. [Unity Scene Setup](#7-unity-scene-setup)
8. [Data Asset Setup](#8-data-asset-setup)
9. [Prefab Setup](#9-prefab-setup)
10. [Bugs Fixed During Development](#10-bugs-fixed-during-development)
11. [Current State](#11-current-state)

---

## 1. Project Goal

Build a grid-based puzzle where:

- **Holder pieces** sit on the grid and can be **dragged** (no rotation).
- Each piece has **4 holes per grid cell** (1-cell = 4 holes, 2-cell = 8 holes).
- **Bottles** queue outside the grid at a per-level **entry point**.
- When a **clear path** exists from entry to an **open hole** (matching color), bottles roll in automatically.
- A filled hole **occupies** that slot; the next bottle needs another open hole with a clear path.
- Player slides pieces to open routes — this is the puzzle.

---

## 2. Full Chat History (Chronological)

### Phase 1 — Architecture & Foundation

| # | User Request | What Was Done |
|---|-------------|---------------|
| 1 | Recreate Bottle Path; suggest class architecture, grid, BFS/DFS, bottle movement, juice | Proposed clean architecture: Model / Controller / View / Data / Events folders |
| 2 | Create GridModel script | Added `GridModel`, `Cell`, `GridPos`, `Direction`, `CellType` |
| 3 | Create other scripts in Model folder | Added `LevelModel`, `PathPieceModel`, `BottleModel`, etc. |
| 4 | Bottle script | Added `BottleModel`, `BottleData`, `BottleView`, `BottleController` |
| 5 | Pieces on grid (1/2/3 grid via PieceLength enum) | Added `PathPieceData`, `PathPieceModel`, `PieceLength` enum, placement validators |

### Phase 2 — Level Data & Spawning

| # | User Request | What Was Done |
|---|-------------|---------------|
| 6 | Arrange ScriptableObjects so level plays with pieces on grid | Added `LevelData`, `LevelDataSO`, `Level_1.asset`, `LevelView` spawning |
| 7 | After play, no pieces show | Fixed `LevelView` spawn flow, wired `GridController` + level data |
| 8 | Review Play Store / video reference | Aligned mechanics with reference game screenshots |
| 9 | Game logic: movable pieces, bottle goes to hole; 1-grid=4 holes, 2-grid=8 holes, bottle row | Added `BottleHoleLayout`, `BottleHolderSlot`, bottle row spawn |
| 10 | All pieces on grid, path validation, bottle movement, drag | Added `PathValidator`, `BottlePathController`, `DragPieceController`, `PiecePlacementController` |

### Phase 3 — Visual & Interaction Fixes

| # | User Request | What Was Done |
|---|-------------|---------------|
| 11 | Bottle move to hole when path clear | Implemented `BottlePathController` with waypoint movement |

### Phase 4 — Color Matching & Entry Point

| # | User Request | What Was Done |
|---|-------------|---------------|
| 12 | Screenshots: per-level entry point, color IDs for path validation | Added `GameColorId`, `BottleEntryData`, `colorId` on pieces, `bottleTypeId` on bottles |
| 13 | Bottle to hole; occupied holes block; queue waits; no drag off grid | Rewrote bottle queue logic; `ClampAnchorToGrid()` in drag; hole fill tracking |

### Phase 5 — Path Validation Refinement

| # | User Request | What Was Done |
|---|-------------|---------------|
| 14 | Hole slots in path validation; filled holes block; fill only with clear path | Added corridor checks, `TryFillHolderSlotWithClearPath()` |
| 15 | (0,4) top-left hole filled but not open — wrong hole targeted | First fix: direction-based slot priority (`GetSlotPriority`) — later replaced |
| 16 | Direction approach wrong; corner piece example at (4,0) | **Replaced direction model** with geometric edge-adjacency: hole fillable only if it borders a reachable empty cell |
| 17 | Export chat history to AI_CHAT_LOG.md | This file |

---

## 3. Step-by-Step Build Instructions

### Step 1 — Folder Structure

Create under `Assets/Scripts/`:

```
Assets/Scripts/
├── Model/       Grid, pieces, bottles, path validation
├── Controller/  Game flow, input, placement, bottle movement
├── View/        MonoBehaviour visuals
├── Data/        ScriptableObjects
├── Events/      EventBus + event structs
└── Utills/      Helpers (TransformExtensions, etc.)
```

### Step 2 — Grid Foundation

1. **`GridPos.cs`** — `(X, Y)` struct with `Offset`, `Neighbors()`.
2. **`Direction.cs`** — `North, East, South, West` + `DeltaX/DeltaY`, `Opposite()`.
3. **`CellType.cs`** — `Empty`, `Holder`, `BottleSpawn`, etc.
4. **`Cell.cs`** — `Type`, `OccupantPieceId`, `HolderId`, `HasOccupant`.
5. **`GridModel.cs`** — flat `Cell[]` array, `Width/Height`, `Get/TryGet`, bounds checks.

### Step 3 — Piece Model

1. **`PathPieceModel.cs`** — id, colorId, anchor, cellCount (1 or 2), rotation, connections.
2. **`BottleHoleLayout.cs`** — 4 holes per cell (2×2), `GetHoleSlots()`, edge direction helpers.
3. **`PathPieceData.cs`** (ScriptableObject) — prefab, `colorId`, `baseConnections`, `PieceLength`.
4. **`PiecePlacementValidator.cs`** — can piece occupy cells without overlap.

### Step 4 — Level Model

1. **`LevelModel.cs`** — owns grid, pieces, bottles, holder slots, filled holes.
2. Methods: `TryPlacePiece`, `PickUpPiece`, `TryRelocatePiece`, `RebuildBottleHolderSlots`, `TryFillHolderSlot`, `SetHoleGeometry`, `GetHoleEdgeDirections`, `IsEmptyWalkable`.
3. Track filled holes as `(pieceId, holeIndex)` so occupancy survives piece moves.

### Step 5 — Color System

1. **`GameColorId.cs`** — `Red=0, Green=1, Blue=2, Yellow=3`.
2. **`BottleData.bottleTypeId`** must match **`PathPieceData.colorId`** for validation.
3. **`LevelData.bottleEntry`** — entry cell `(x,y)` + `enterFromDirection` (where bottles come from outside).

### Step 6 — Path Validation

1. **`PathValidator.cs`**:
   - BFS from entry over **empty cells only** (pieces are obstacles).
   - For each unfilled matching hole, check if any **edge** of its cell borders a reachable empty neighbor.
   - Pick nearest reachable hole → build path: `entry → … → source cell → hole cell`.
2. **`FindRouteToSlot()`** — validate a specific slot before filling.
3. **`FindAllClearRoutes()`** — all reachable unfilled holes (for highlights/UI).

### Step 7 — Hole Geometry (Critical for 2-Cell Pieces)

1. Place hole transforms manually in prefab under `Holes/Hole_0…Hole_N`.
2. Assign list on **`PathPieceView.holeTransforms`** (Inspector).
3. **`GridController.RefreshHoleGeometry()`** runs before pathfinding:
   - For each hole world position → find nearest occupied cell of that piece.
   - Compute touching edges from offset vs cell center.
   - Store via **`LevelModel.SetHoleGeometry(pieceId, holeIndex, owningCell, edges)`**.
4. **`RebuildBottleHolderSlots()`** uses real owning cell, not idealized index mapping.

### Step 8 — Bottle Movement

1. **`BottleController`** — spawns bottle queue from `LevelData.BottleRow` at entry.
2. **`BottlePathController`**:
   - On level load / piece placed → `RefreshHoleGeometry()` → `FindRoute()`.
   - Front bottle moves along waypoints (queue → empty cells → hole transform).
   - On arrival: `TryFillHolderSlotWithClearPath()` → `TryAttachBottleToSlot()`.
   - Queue waits if no valid route; retries when player moves a piece.

### Step 9 — Bottle Parenting to Piece

After fill:

```csharp
// BottleView.SettleOnPiece(pieceRoot, holeAnchor)
transform.SetParent(pieceRoot, true);
transform.position = holeAnchor.position;
```

Parent to **piece root** (not hole GameObject) so bottle stays visible when holes are hidden during drag.

### Step 10 — Piece Drag

1. **`DragPieceController`** — raycast pick, drag on plane, snap to grid anchor.
2. **`ClampAnchorToGrid()`** — keeps all occupied cells inside grid bounds.
3. **`PiecePlacementController`** — preview, place, relocate, pickup, spawn registry.
4. On drop → `PiecePlacedEvent` → bottle path recheck.

### Step 11 — Views & Events

1. **`LevelView`** — spawns grid pieces from `LevelData.AvailablePieces`.
2. **`GridView` / `GridCellView`** — visual grid.
3. **`PathPieceView`** — hole list, mesh alignment, attach bottle, preview colors.
4. **`EventBus`** — `LevelLoadedEvent`, `PiecePlacedEvent`, `PathValidationChangedEvent`, `BottleHolderSlotsChangedEvent`, `UnblockedHolesChangedEvent`, `LevelCompletedEvent`.

### Step 12 — UI & Win (Later Additions)

- **`GameController`**, **`UIController`**, **`LevelWinView`**, **`CameraController`**, **`HoleHighlightView`**.

---

## 4. Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Data (SO)                            │
│  LevelData, PathPieceData, BottleData                       │
└──────────────────────────┬──────────────────────────────────┘
                           │ load
┌──────────────────────────▼──────────────────────────────────┐
│                     GridController                          │
│  BuildLevel → LevelModel, populate pieces/bottles/entry     │
└──────────┬───────────────────────────────┬──────────────────┘
           │                               │
┌──────────▼──────────┐         ┌──────────▼──────────────────┐
│  PiecePlacement     │         │  BottlePathController       │
│  DragPieceController│         │  PathValidator + geometry   │
└──────────┬──────────┘         └──────────┬──────────────────┘
           │                               │
           └─────────── EventBus ──────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│  View: LevelView, PathPieceView, BottleView, GridView       │
└─────────────────────────────────────────────────────────────┘
```

---

## 5. Script Reference

### Model (`Assets/Scripts/Model/`)

| File | Purpose |
|------|---------|
| `GridModel.cs` | 2D cell array |
| `GridPos.cs` | Integer grid coordinates |
| `Cell.cs` / `CellType.cs` | Cell state |
| `Direction.cs` | Cardinal directions |
| `LevelModel.cs` | Runtime level state, pieces, slots, fill tracking |
| `PathPieceModel.cs` | Piece instance: cells, holes, connections, color |
| `BottleModel.cs` | Bottle queue state (moving, collected) |
| `BottleHolderSlot.cs` | One hole slot on a piece |
| `BottleHoleLayout.cs` | Hole count/layout per cell |
| `PathValidator.cs` | BFS pathfinding to open holes |
| `PathPieceModel.cs` | Piece logic |
| `PiecePlacementValidator.cs` | Placement rules |
| `GameColorId.cs` | Shared color constants |

### Controller (`Assets/Scripts/Controller/`)

| File | Purpose |
|------|---------|
| `GridController.cs` | Level build, world/grid conversion, hole geometry refresh |
| `DragPieceController.cs` | Raycast drag, grid clamp |
| `PiecePlacementController.cs` | Place/relocate/pickup pieces |
| `BottleController.cs` | Spawn bottle queue |
| `BottlePathController.cs` | Auto-move bottles when path valid |
| `GameController.cs` | Game flow |
| `UIController.cs` | UI wiring |
| `CameraController.cs` | Camera |

### View (`Assets/Scripts/View/`)

| File | Purpose |
|------|---------|
| `LevelView.cs` | Spawn level visuals |
| `PathPieceView.cs` | Piece mesh, holes list, bottle attach |
| `BottleView.cs` | Bottle visual + settle on piece |
| `GridView.cs` / `GridCellView.cs` | Grid rendering |
| `LevelWinView.cs` | Win screen |
| `HoleHighlightView.cs` | Highlight reachable holes |

### Data (`Assets/Scripts/Data/`)

| File | Purpose |
|------|---------|
| `LevelData.cs` | Grid size, entry, bottle row, available pieces |
| `PathPieceData.cs` | Piece SO: prefab, color, connections, length |
| `BottleData.cs` | Bottle SO: color id, prefab, move speed |
| `Level_1.asset` | Example level |

### Events (`Assets/Scripts/Events/`)

| File | Purpose |
|------|---------|
| `EventBus.cs` | Pub/sub |
| `LevelLoadedEvent.cs` | Level ready |
| `PiecePlacedEvent.cs` | Piece moved/placed |
| `PathValidationChangedEvent.cs` | Route valid/invalid |
| `BottleHolderSlotsChangedEvent.cs` | Slots updated |
| `UnblockedHolesChangedEvent.cs` | Clear routes changed |
| `LevelEvent.cs` / `LevelCompletedEvent` | Win |

---

## 6. Core Game Logic

### When is a hole "open"?

A hole is fillable when:

1. It is **not already filled**.
2. Its **color matches** the bottle (`PathPieceData.colorId == BottleData.bottleTypeId`).
3. At least one **cell edge** it touches borders an **empty grid cell** that is **reachable from the entry** via BFS through empty cells only.

### Hole edge rules (idealized 2×2 per cell)

| Quadrant | Slot index | Touches edges |
|----------|------------|---------------|
| Top-left | 0 | West, North |
| Top-right | 1 | East, North |
| Bottom-left | 2 | West, South |
| Bottom-right | 3 | East, South |

For **2-cell pieces**, use **`RefreshHoleGeometry()`** from actual prefab transforms instead of assuming holes 0–3 = cell 0 and 4–7 = cell 1.

### Example: Corner piece at (4,0) on 5×5 grid

- Open neighbors: `(3,0)` west, `(4,1)` north.
- Holes on west edge → fillable from `(3,0)`.
- Holes on north edge → fillable from `(4,1)`.
- Hole in SE quadrant (touches east + south = walls) → **never fillable**.

### Bottle queue behavior

1. Process **front bottle first**.
2. If no route → **entire queue waits**.
3. Player moves piece → `PiecePlacedEvent` → retry pathfinding.
4. After fill → bottle parents to piece → moves with drag.

---

## 7. Unity Scene Setup

1. Create scene `Assets/Scenes/test.unity`.
2. Add GameObject **`GridController`** with:
   - `Level Data` → `Level_1.asset`
   - `Cell Size` → e.g. `5`
   - `Piece Surface Height` → tune Y (e.g. `3`)
3. Add components on same or child objects:
   - `PiecePlacementController`
   - `BottleController`
   - `BottlePathController`
   - `LevelView`
4. Assign **`GridController`** references in drag/placement scripts.
5. Camera + UI as needed (`GameController`, `UIController`).

---

## 8. Data Asset Setup

### LevelData (`Level_1.asset`)

```yaml
width: 5
height: 5
bottleEntry:
  x: 0
  y: 2
  enterFromDirection: West   # bottles come from left
bottleRow:
  count: N
  bottleData: <BottleDataSO>
holders: []                  # optional legacy holders
availablePlaceablePieces:
  - pieceData: <PathPieceData>
    x: 2
    y: 2
    rotationSteps: 0
```

### PathPieceData

- `colorId` → match bottle color (`GameColorId`)
- `length` → `One` (4 holes) or `Two` (8 holes)
- `baseConnections` → e.g. West + East for horizontal path
- `prefab` → piece with hole transforms

### BottleData

- `bottleTypeId` → same as piece `colorId`
- `prefab` → bottle mesh
- `moveSpeed` → roll speed

---

## 9. Prefab Setup

### Path piece prefab

1. Root: piece mesh (collider on mesh or child for raycast drag).
2. Child folder **`Holes/`** with transforms `Hole_0`, `Hole_1`, … (or assign manually in Inspector list).
3. **1-cell piece:** 4 hole transforms.
4. **2-cell piece:** 8 hole transforms (order in list = `holeIndex` 0–7).
5. On prefab instance: **`PathPieceView`**
   - Drag hole transforms into **`holeTransforms`** list in Inspector order.
   - Tune **`placementOffset`** if needed for grid centering.

### Bottle prefab

- Simple mesh; **`BottleView`** added at runtime by `BottleController`.

---

## 10. Bugs Fixed During Development

| Issue | Fix |
|-------|-----|
| Invalid `.meta` GUID (33 chars) | Regenerated 32-char GUIDs |
| Pieces not spawning | Fixed `LevelView` + `GridController.PopulateGridPieces` |
| Drag broken (collider on child) | Raycast in `DragPieceController` instead of `OnMouseDown` on root |
| Piece off-center (FBX pivot) | `PathPieceView.GetGridAlignedPosition()` mesh bounds offset |
| Bottle not reaching holes | Waypoints use prefab `holeTransforms` world positions |
| Wrong hole filled (direction priority) | Replaced with edge-adjacency + prefab geometry sampling |
| 2-cell validation wrong | `RefreshHoleGeometry()` from real hole positions |
| Bottle doesn't move with piece | Parent bottle to piece root after fill |
| Piece draggable off grid | `ClampAnchorToGrid()` in drag controller |
| Queue doesn't wait when blocked | Front bottle blocks; retry on `PiecePlacedEvent` |

---

## 11. Current State

**Working:**

- Grid-based level load from ScriptableObjects
- Draggable 1-cell and 2-cell pieces on grid (no rotation)
- Color-matched bottle queue from entry point
- Path validation via BFS + hole edge geometry
- Bottles roll into holes and parent to piece
- Filled holes persist; queue advances when paths open
- Win/UI/camera additions in progress

**Tuning in Inspector:**

- `GridController`: `_cellSize`, `_pieceSurfaceHeight`
- `BottlePathController`: `heightOffset`, `moveDelay`, `delayBetweenBottles`
- `PathPieceView`: `holeTransforms`, `placementOffset`

**Important for 2-cell pieces:**

- Set `PathPieceData.length = Two`
- Assign all 8 hole transforms in `PathPieceView.holeTransforms`
- Ensure `RefreshHoleGeometry()` runs before each path check (already in `BottlePathController`)

---

## Quick Reference — Key Methods

```csharp
// Pathfinding
PathValidator.FindRoute(level, entry, bottleColorId)
PathValidator.FindRouteToSlot(level, entry, colorId, slotId)
PathValidator.FindAllClearRoutes(level, entry)

// Hole geometry
gridController.RefreshHoleGeometry()
level.SetHoleGeometry(pieceId, holeIndex, owningCell, edges)
level.GetHoleEdgeDirections(slot)

// Bottle fill
level.TryFillHolderSlotWithClearPath(slotId, entry, colorId)
gridController.TryAttachBottleToSlot(bottleView, slotId)

// Piece drag
DragPieceController.ClampAnchorToGrid(anchor)
placementController.TryRelocate(pieceId, anchor, rotation)
```

---

*Generated from AI pair-programming session. Last updated: July 4, 2026.*
