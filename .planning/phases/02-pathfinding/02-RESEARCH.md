# Phase 2: Pathfinding - Research

**Researched:** 2026-05-29
**Domain:** Grid-based pathfinding (A* on a logical square grid) in Unity 6 (6000.2.7f2), C# MonoBehaviour
**Confidence:** HIGH

## Summary

Phase 2 introduces an A* pathfinder over the **logical** 50×50 grid (`Vector2Int` cells). The most important architectural insight: the grid is logically a plain square grid — the "isometric" part of Citadel Architect is **purely a visual projection** done by `GridManager.GridToWorld()`. Pathfinding never touches isometric math. A unit at `(5,5)` has neighbors `(4,5),(6,5),(5,4),(5,6)` plus four diagonals, exactly like any 2D tile grid. The iso projection only enters when a unit *renders* its movement (lerping `transform.position` between `GridToWorld(cellA)` and `GridToWorld(cellB)`). The planner must NOT add iso-aware A*, fractional coordinates, or screen-space heuristics — that would be wasted complexity.

The recommended algorithm is **A\* with the octile heuristic** (8-directional). For a 50×50 grid (2500 nodes), with re-pathing only on discrete grid-change events (D-05), the cost is trivial: even 30+ units recomputing simultaneously on a single building placement is a one-frame spike of well under a few milliseconds. There is **no per-frame pathfinding** — units lerp along a precomputed `List<Vector2Int>` and only recompute when `MoveTo` is called or a grid-changed event fires. This makes PATH-04 (30+ units @ FPS ≥ 30) essentially free; the existing per-tick `UpdateSortingOrder` and lerp are the only per-frame work.

The work splits cleanly into three units: (1) a stateless `Pathfinder` static class (`Assets/Scripts/Pathfinding/Pathfinder.cs`) that consumes `GridManager` for walkability + bounds and returns `List<Vector2Int>`; (2) a refactor of `Unit.MoveTo`/`Unit.Update` from single straight-line lerp to **path-following** (store path + index, lerp cell-to-cell, advance on arrival); (3) a `GridManager.OnGridChanged` static event emitted by `BuildingSystem.PlaceBuilding/RemoveBuilding` so in-motion units re-path from their current cell to their stored final target.

**Primary recommendation:** Implement A* with octile heuristic + explicit corner-cutting prevention in a static `Pathfinder` class on the logical square grid; refactor `Unit` to follow a `List<Vector2Int>` cell-by-cell; add a `GridManager.OnGridChanged` C# event for re-path; on unreachable target, return the path to the lowest-heuristic explored node (nearest-reachable fallback) and stop with a Polish warning. Do not optimize beyond reusing collections — the workload is tiny.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** 8-directional pathfinding (orthogonal + diagonal) WITH corner-cutting prevention — a unit must NOT slip diagonally through the corner between two buildings on adjacent cells. (Gives smoother, more natural routes than 4-directional.)
- **D-02:** Unit moves cell-by-cell, each step lerped as in Phase 1 (`secondsPerCell`, base 1.2s). Diagonal step duration (1.2s vs 1.2×√2s ≈ 1.7s for realism) — **Claude's discretion**.
- **D-03:** Pathfinding avoids **ONLY buildings** (`GridManager.IsCellOccupied`). Other units are **NOT obstacles** — units may overlap (continuation of Phase 1). No unit-vs-unit avoidance this milestone.
- **D-04:** Building occupies full cell(s) (`gridSize`, usually 1×1 or 3×3 for Citadel) as blockage. Sub-cell collision DEFERRED. While textures are placeholders: building = full cell blockage.
- **D-05:** Re-path on **EVERY grid change** (any building placed OR removed anywhere) — each in-motion unit recomputes from its current position to its target. Rationale: grid changes are rare discrete player events, not per-frame, so a one-time spike across 30+ units is acceptable. Requires a "grid changed" event (e.g. `GridManager.OnGridChanged` / event in `BuildingSystem`) that units react to.
- **D-05a:** Re-path also at movement start (`MoveTo` computes path once, does NOT go straight-line as in Phase 1).
- **D-06:** No full path to target (target surrounded / unreachable) → unit goes to **nearest reachable cell** relative to target and stops there + **warning log** (Polish, e.g. `{TypeName}: brak ścieżki do (x,y) — zatrzymano przy najbliższej dostępnej komórce`). Does NOT hang the game, does NOT throw. Pathfinder returns path to the closest reachable point (e.g. the explored cell with lowest heuristic to target).
- **D-06a:** "Enemy destroys a building blocking its road" — that is target raid mechanics but belongs to **Phase 5** (needs building HP from Phase 3 + enemy AI). In Phase 2 the safe D-06 fallback applies.
- **D-07:** Pathfinding must **allow a building cell as a valid TARGET** (destination may lie on an occupied cell), so future Phase 11 worker-to-workplace isn't blocked. In Phase 2 units path to arbitrary empty cells for testing; full "worker enters occupied building" logic → Phase 11.

### Claude's Discretion
- **Algorithm:** BFS vs A* — recommendation **A\*** with octile/Chebyshev heuristic (fits 8-way), but BFS also suffices for 50×50. Choice after performance analysis (PATH-04).
- **Folder/files:** likely `Assets/Scripts/Pathfinding/Pathfinder.cs` (static class or service) + extension of `Unit.cs` for path-following.
- **Path representation:** `List<Vector2Int>` or `Queue<Vector2Int>`; full recompute vs incremental.
- **Diagonal step duration:** constant `secondsPerCell` or ×√2.
- **Grid-change event mechanism:** C# `event Action` in GridManager/BuildingSystem, or dirty-flag polled in Update.
- **Throttling/cache:** debounce re-path on serial changes, or cache nodes — only if profiling shows need (PATH-04).
- **"Nearest reachable cell" heuristic** for D-06.

### Deferred Ideas (OUT OF SCOPE)
- **Sub-cell collision** — unit passes *beside* a building within a cell when the building sprite doesn't fill the full 1×1. Needs precise iso textures → separate "graphics" milestone. While placeholders: building = full cell blockage.
- **Enemy destroys a road-blocking building** → **Phase 5** (raid AI). Needs building HP + damage (Phase 3) + enemy AI targeting the obstacle.
- **Workers reach/pass into their own workplace buildings even when blocked by other buildings** → **Phase 11** (daily routine) + **Phase 4** (Koszary, worker assignment). In Phase 2 pathfinding only *allows* a building cell as target (D-07); it does not implement worker logic.
- **Unit-vs-unit avoidance / crowd pushing** — units treat each other as obstacles. Out of scope (continuation of Phase 1: they overlap).
- **Enemies targeting Citadel / nearest defender** → **Phase 5** (AI). In Phase 2 targets are random (test harness).
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| PATH-01 | BFS/A* on the iso 50×50 grid, avoids cells occupied by buildings | §"Architecture Patterns" (A* on logical square grid, octile heuristic) + §"Code Examples" (full `Pathfinder.FindPath` sketch using `GridManager.IsCellOccupied`). Iso is render-only — see Pitfall 1. |
| PATH-02 | Unit requests path at move start + re-paths when a building is placed/removed mid-move | §"Pattern 4: Grid-changed event + re-path" + §"Code Examples" (`GridManager.OnGridChanged` static event, emit in `BuildingSystem.PlaceBuilding/RemoveBuilding`, `Unit` subscribes in OnEnable/OnDisable, recompute from current cell to stored `finalTarget`). D-05a covers move-start path. |
| PATH-03 | Handle no-path (unit stops, logs warning, doesn't hang) | §"Pattern 5: Nearest-reachable fallback" + §"Code Examples" (track lowest-heuristic explored node, return its path; `Unit` handles empty/already-at-closest path → stop + Polish warning, no throw). |
| PATH-04 | Performance — 30+ units pathfinding simultaneously without FPS drop below 30 | §"Performance" (2500 nodes, worst case 30 simultaneous A* runs on one discrete grid change = sub-millisecond-to-few-ms one-frame spike; NO per-frame pathfinding). §"Validation Architecture" PATH-04 manual FPS check via Unity Stats panel. |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- **Tech stack:** Unity 2D + C# — NO ECS/DOTS, classic MonoBehaviour. (REQUIREMENTS.md "Out of Scope" also explicitly forbids NavMesh: *"Własne BFS/A* wystarczy dla 50×50"* and *"ECS/DOTS — Klasyczny MonoBehaviour"*.) → Pathfinder must be hand-rolled A*, not `UnityEngine.AI.NavMesh`.
- **Compatibility:** new code must work with existing singletons (`ResourceManager.Instance`, `PopulationManager.Instance`, `GameEventSystem.Instance`, `GridManager.Instance`, `GameManager.Instance`, `GameClock.Instance`). Pathfinder reads `GridManager.Instance` only.
- **Performance:** 50×50 grid, up to ~20-30 enemies + 5-15 civilians/warriors during a raid. Re-pathing on grid change, not every frame.
- **Graphics:** colored squares as placeholder unit sprites; final iso graphics later (separate milestone). → reinforces D-04 full-cell blockage.
- **GSD workflow enforcement:** all edits go through a GSD command (this phase is `/gsd:execute-phase` work).
- **Localization:** Polish in UI/logs, English in C# identifiers. → warning strings in Polish, class/method/field names in English. (Confirmed by every existing file: `Debug.LogWarning($"{TypeName}: cel ... zajęty przez budynek")` etc.)
- **Game balance numbers** (HP, costs, durations) set iteratively in Phase 13 — not relevant to Phase 2 except `secondsPerCell` already exists (1.2f) as a `[SerializeField]`.

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Unity Engine (built-in) | 6000.2.7f2 | MonoBehaviour, `Vector2Int`, `Vector3.Lerp`, `Time.deltaTime` | Already the project's engine; confirmed in `ProjectSettings/ProjectVersion.txt` |
| `System.Collections.Generic` | .NET (bundled) | `List<Vector2Int>`, `Dictionary<>`, `HashSet<>` for A* open/closed/came-from | Standard C# collections; already used in `GridManager` |

**No new packages.** This is a pure-algorithm phase implemented with built-in C# + Unity types. Do NOT add A* Pathfinding Project (asset store), NavMesh, or any third-party package — REQUIREMENTS.md "Out of Scope" forbids NavMesh and the workload doesn't justify a dependency.

### Supporting
| Type | Purpose | When to Use |
|------|---------|-------------|
| `List<Vector2Int>` | Path representation (ordered cells from start→goal) | Recommended over `Queue` — units need index-based access for re-path bookkeeping and the planner can debug-draw it easily. Excludes the start cell; includes the goal (or nearest-reachable). |
| `Dictionary<Vector2Int, Vector2Int>` | A* `cameFrom` (path reconstruction) | Per FindPath call |
| `Dictionary<Vector2Int, int>` | A* `gScore` (cost from start) | Per FindPath call |
| `HashSet<Vector2Int>` | A* closed set | Per FindPath call |
| A simple binary min-heap **or** linear scan over a `List` | A* open set priority queue | For 2500 nodes a linear-scan open list is acceptable; a tiny binary heap is cleaner. See §"Performance". `System.Collections.Generic.PriorityQueue` IS available in the .NET runtime Unity 6 ships (verify in editor — see note). |

> **Version verification note:** This phase adds no NuGet/npm packages, so there is nothing to verify against a registry. The only "version" facts are (a) Unity 6000.2.7f2 (verified from `ProjectVersion.txt`) and (b) whether .NET's `System.Collections.Generic.PriorityQueue<TElement,TPriority>` is usable under Unity's scripting runtime. **LOW confidence on PriorityQueue availability** — Unity 6 defaults to .NET Standard 2.1 API compatibility for many projects, and `PriorityQueue` shipped in .NET 6 (not in netstandard2.1). The planner should NOT depend on it; instead use a hand-rolled binary heap or a linear-scan open list (both trivial, both guaranteed to compile). This avoids a build-config rabbit hole.

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| A* | BFS (breadth-first) | BFS is simpler (no heuristic, no priority queue) and on 2500 cells is also fast. **But:** BFS on an 8-way grid with non-uniform diagonal cost (√2) is awkward — uniform-cost BFS would treat diagonal = orthogonal = 1 step, producing visually "blocky"/greedy diagonals and ignoring D-02's √2 cost. A* with octile heuristic naturally produces clean shortest paths with correct diagonal weighting. Recommend A*. |
| A* | Dijkstra (uniform-cost search) | Dijkstra = A* with heuristic 0; explores far more nodes. No reason to drop the heuristic when the grid metric is known. |
| Hand-rolled A* | Unity NavMesh | Forbidden by REQUIREMENTS.md Out of Scope; also NavMesh is poorly suited to a discrete cell grid where buildings snap to whole cells. |
| Hand-rolled A* | A* Pathfinding Project (3rd-party asset) | Overkill for 2500 cells; adds a dependency and learning curve; course is a teaching exercise in hand-rolling. |

**Installation:** none. New file(s) only.

## Architecture Patterns

### Recommended Project Structure
The project uses a flat `Assets/Scripts/<Domain>/` layout with `Editor/` subfolders for editor-only code (confirmed via Glob — e.g. `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs`, `Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs`). Add a new domain folder:

```
Assets/Scripts/
├── Pathfinding/
│   └── Pathfinder.cs          # NEW — static class: List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
├── Grid/
│   └── GridManager.cs         # MODIFY — add `public static event Action OnGridChanged;` + RaiseGridChanged()
├── Buildings/
│   └── BuildingSystem.cs      # MODIFY — emit GridManager.RaiseGridChanged() after SetCellsOccupied in Place/Remove
├── Units/
│   ├── Unit.cs                # MODIFY — refactor MoveTo/Update to path-following + subscribe to OnGridChanged
│   └── DebugSpawnInput.cs     # (optional) unchanged; hot-keys still spawn single units for manual path tests
└── UI/
    └── RaidButtonHandler.cs   # MODIFY — target a random cell on the OPPOSITE edge (long-path test, ROADMAP crit 1)
```

This matches the existing convention exactly. No `Pathfinding/` folder exists yet (verified). A `Pathfinder.cs.meta` will be auto-generated by Unity on next focus — the executor only writes the `.cs`.

### Pattern 1: The grid is LOGICALLY square — iso is render-only
**What:** Pathfinding operates on integer cell coordinates `(x, y)` in `[0, gridWidth) × [0, gridHeight)`. The 2:1 isometric look comes ONLY from `GridManager.GridToWorld(x,y)` (which computes `worldX=(x-y)*0.5`, `worldY=(x+y)*0.25`). The pathfinder, neighbor generation, heuristic, and corner-cutting rule all work on the plain square `(x,y)` lattice.
**When to use:** Always, for every pathfinding computation in this project.
**Why it matters:** A common trap is to "make the A* isometric." There is no such thing here — the search space is a square grid. Iso only affects *where the sprite is drawn*, handled by the existing `GridToWorld` lerp in `Unit.Update`. Keep the algorithm coordinate-system-agnostic.

### Pattern 2: A* with octile heuristic (8-way)
**What:** Standard grid A*. Orthogonal step cost = 10, diagonal step cost = 14 (integer approximation of 1 and √2≈1.414, scaled ×10 to stay in `int` and avoid float comparison noise). Heuristic = octile distance:
```
dx = |goal.x - node.x|; dy = |goal.y - node.y|
h = 10 * (dx + dy) + (14 - 2*10) * min(dx, dy)
  = 10*(dx+dy) - 6*min(dx,dy)
```
This heuristic is admissible and consistent for 8-way movement → A* returns an optimal path and never re-opens closed nodes.
**When to use:** The single `FindPath` implementation.

### Pattern 3: Walkability predicate with goal exemption (D-07)
**What:** A cell is walkable for an *intermediate* node iff in-bounds AND `!GridManager.IsCellOccupied(x,y)`. The **goal cell is exempt** from the occupancy check (D-07: destination may be a building). So: `IsCellOccupied` already returns `true` for out-of-bounds (see `GridManager.cs:97-99`), which conveniently means in-bounds + not-building in one call — but for the goal we must bypass the building part while still rejecting out-of-bounds.
**Recommendation for Phase 2:** Allow the goal even if occupied (cleaner than "stop at nearest walkable neighbor", and it's exactly what Phase 11 will want). Concretely: when generating neighbors, a neighbor is walkable if `neighbor == goal || !IsCellOccupied(neighbor)`. The start and goal are always pushed into the search regardless of occupancy (but still must be in-bounds). In Phase 2 tests target empty cells, so this path is mostly forward-compat — but implementing it now costs one extra boolean and unblocks Phase 11.

### Pattern 4: Grid-changed event + re-path (D-05, PATH-02)
**What:** A `static event Action OnGridChanged` on `GridManager`. `BuildingSystem.PlaceBuilding` and `BuildingSystem.RemoveBuilding` call `GridManager.RaiseGridChanged()` **after** their `SetCellsOccupied(...)` call (so the occupancy grid is already up to date when units re-path). Each `Unit` subscribes in `OnEnable` and unsubscribes in `OnDisable`. The handler recomputes a path from the unit's **current cell** to its **stored final target** — preserving smooth motion (no teleport): keep lerping toward the current step's world position, but replace the remaining path.
**When to use:** Whenever the walkable grid changes.
**Why static event over polling a version counter:** The event fires only on discrete player actions (a few times per minute at most), so there's zero per-frame cost and no missed-update window. Polling a dirty counter in `Update` would add per-frame work for every unit for no benefit. Static (not instance) event because there's exactly one grid and units shouldn't need a `GridManager` reference to subscribe.
**Critical:** the unit must remember its **final target**, not just "next cell." Phase 1's `Unit` only stored `targetCell` (the immediate lerp endpoint). Phase 2 adds a separate `finalTarget` field. On re-path: `FindPath(currentCell, finalTarget)`.

### Pattern 5: Nearest-reachable fallback (D-06, PATH-03)
**What:** During A*, track the explored node with the **lowest heuristic-to-goal** seen so far (`bestNode`/`bestH`). If the open set empties without reaching the goal (target unreachable), reconstruct and return the path to `bestNode` instead of returning null/throwing. The caller (`Unit`) walks to that nearest cell and stops + logs a Polish warning. If `bestNode == start` (unit already at the closest reachable cell, e.g. completely walled in at its own position), `FindPath` returns an empty list → `Unit` stops immediately, logs the warning, does not error.
**When to use:** Always inside `FindPath` — it's the same code path; you simply decide what to return when the goal wasn't dequeued.

### Anti-Patterns to Avoid
- **Iso-aware A*:** computing neighbors or heuristics in world/screen space. The grid is logically square — see Pattern 1.
- **Per-frame pathfinding:** calling `FindPath` in `Update`. Only call on `MoveTo` and on `OnGridChanged`.
- **Float costs / float heuristic with `==` comparisons:** use integer 10/14 weights to keep A* deterministic and avoid float drift in the open-set comparisons.
- **Storing only the next cell:** loses the ability to re-path to the real destination (Pattern 4).
- **Coroutine-based movement:** Phase 1 deliberately chose Update-based lerp (STATE.md: survives `Time.timeScale=0`, pauses on disable for future sleeping-units/hide mechanics). Phase 2 must keep Update-based — do NOT convert to coroutines.
- **Throwing on no-path:** D-06/PATH-03 require a graceful stop, never an exception.
- **Allocating new collections every frame:** A* allocates per *call* (fine — calls are rare). Do NOT allocate inside `Update`'s lerp.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Grid bounds + building blockage check | A second occupancy array | `GridManager.IsCellOccupied(x,y)` | Already returns `true` for OOB AND building cells (`GridManager.cs:95-100`). Single source of truth; updated by `SetCellsOccupied`. |
| Cell ↔ world conversion | Custom iso math in Unit/Pathfinder | `GridManager.GridToWorld(x,y)` | Already implements the 2:1 projection (`GridManager.cs:151-159`). Pathfinder never needs it; Unit uses it only for rendering. |
| Grid dimensions | Hardcoded 50 | `GridManager.GetGridWidth()/GetGridHeight()` | SerializeField-driven; respects inspector changes. |
| Unit occupancy (NOT needed for pathfinding) | Treating units as obstacles | (nothing — D-03 says units don't block) | `unitOccupancy` dict exists for Phase 3 combat targeting, NOT for Phase 2 walkability. |
| Priority queue | Risk depending on `System.Collections.Generic.PriorityQueue` | Hand-rolled binary min-heap OR linear-scan over a `List` | `PriorityQueue` may not exist under Unity's scripting runtime (LOW confidence). A 30-line binary heap or a linear scan over <100 open nodes is guaranteed to compile and is fast enough. |

**Key insight:** Almost everything pathfinding needs already exists in `GridManager`. The phase is mostly *new algorithm code* (Pathfinder) + *refactor of movement* (Unit) + *one event wire-up* (GridManager/BuildingSystem). Resist building parallel grid state.

## Common Pitfalls

### Pitfall 1: Treating the grid as isometric in the algorithm
**What goes wrong:** Developer adds iso projection/inverse-projection inside neighbor generation or the heuristic, producing wrong neighbors and bizarre paths.
**Why it happens:** "Isometric city-builder" makes people think the search space is diamond-shaped.
**How to avoid:** State explicitly in the plan: *Pathfinder works on the logical square `Vector2Int` grid; iso is only `GridToWorld` at render time.* Neighbors of `(x,y)` are the 8 cells `(x±1, y±1)`. No iso math in `Pathfinder.cs`.
**Warning signs:** `GridToWorld`/`WorldToGrid` calls inside `Pathfinder`; fractional cell coordinates; heuristic using `transform.position`.

### Pitfall 2: Corner-cutting (the D-01 hot spot)
**What goes wrong:** A unit slips diagonally between two buildings that touch at a corner, visually clipping through the gap. This is THE most error-prone part of 8-way pathfinding.
**Why it happens:** Naive neighbor generation adds all 4 diagonals unconditionally.
**How to avoid:** A diagonal move from `(x,y)` to `(x+dx, y+dy)` (dx,dy ∈ {−1,+1}) is allowed ONLY if BOTH orthogonal "shoulder" cells `(x+dx, y)` and `(x, y+dy)` are walkable. If either is a building, the diagonal is forbidden. Exact code in §"Code Examples" (`GetNeighbors`). Note the shoulder check uses the *building* occupancy (not the goal exemption) — you can't corner-cut past a building even toward the goal.
**Warning signs:** Units visibly clipping through a 2-building diagonal pinch; the corner-cutting `if` missing from neighbor generation.

### Pitfall 3: Re-path teleports the unit
**What goes wrong:** On `OnGridChanged`, the unit snaps back to its last cell center before continuing.
**Why it happens:** Re-path resets the lerp start to the cell center instead of `transform.position`.
**How to avoid:** Follow Phase 1's established pattern (STATE.md, Plan 01-03 decision): on re-path, set `startWorldPos = transform.position; moveT = 0f` and lerp toward the *next* cell of the NEW path. The unit slides smoothly from wherever it currently is. Compute the new path from the unit's **current logical cell** (`new Vector2Int(gridX, gridY)`) to `finalTarget`. (Note: `gridX/gridY` only update on cell arrival, so mid-lerp the "current cell" is the cell it's leaving — acceptable; the unit finishes the current micro-step then follows the new path. Alternatively snap the logical cell to the nearer of start/end before re-pathing — see Open Questions.)
**Warning signs:** Visible jump when placing a building near a moving unit.

### Pitfall 4: Forgetting to unsubscribe from the static event
**What goes wrong:** Destroyed units' handlers stay subscribed → `MissingReferenceException` or `NullReferenceException` when the event fires; memory leak; "ghost" units re-pathing.
**Why it happens:** Static C# events hold strong references; a destroyed MonoBehaviour subscribed to a static event is NOT garbage-collected and its handler still runs.
**How to avoid:** Subscribe in `OnEnable`, unsubscribe in `OnDisable` (Unity calls `OnDisable` before `OnDestroy` and on deactivation). This also dovetails with future Phase 6/11 (units disabled while hiding/sleeping correctly stop re-pathing).
**Warning signs:** Console exceptions referencing destroyed units after building placement; growing handler count.

### Pitfall 5: Path includes (or excludes) the start cell inconsistently
**What goes wrong:** Off-by-one — unit lerps to its own current cell first (stutter) or skips the first real step.
**Why it happens:** Path reconstruction conventions vary on whether to include the start node.
**How to avoid:** Decide once: **`FindPath` returns the list of cells to MOVE THROUGH, EXCLUDING the start cell, INCLUDING the goal** (or nearest-reachable). So `path[0]` is the first cell to step into. If start == goal, return empty list. `Unit` follows `path[currentIndex]` starting at index 0. Document this contract in the `Pathfinder` XML summary.
**Warning signs:** Unit "jiggles" at start; first move appears skipped.

### Pitfall 6: Building placement vs occupancy-grid timing
**What goes wrong:** Units re-path against stale occupancy and walk through the just-placed building (or fail to route around a just-removed one).
**Why it happens:** `OnGridChanged` raised before `SetCellsOccupied` ran.
**How to avoid:** In `BuildingSystem.PlaceBuilding`, the call order must be `SetCellsOccupied(...)` → then `GridManager.RaiseGridChanged()`. Same in `RemoveBuilding` (free cells first, then raise). In the current code, `SetCellsOccupied` is at `BuildingSystem.cs:128` (place) and `:296` (remove) — raise immediately after each.
**Warning signs:** Re-path routes through a brand-new building.

### Pitfall 7: Diagonal lerp speed feels inconsistent
**What goes wrong:** If a diagonal cell-step takes the same wall-clock time as an orthogonal step, units visually *speed up* on diagonals (they cover √2× the world distance in the same time).
**Why it happens:** Diagonal world distance between cell centers is √2× the orthogonal distance, but iso projection complicates the raw pixel distance.
**How to avoid (D-02 recommendation):** Scale the diagonal step duration by √2 → `stepDuration = secondsPerCell * (isDiagonal ? 1.41421356f : 1f)`. This makes apparent speed uniform. **Simpler alternative that's also correct:** compute `stepDuration` from the actual world distance between the two cell centers: `moveDuration = secondsPerCell * Vector3.Distance(startWorldPos, endWorldPos) / cellSize`-style scaling — but because the iso projection is anisotropic (a diagonal grid step can map to a purely vertical or horizontal world move), the cleanest *visually uniform* rule is the explicit √2 factor on logical-diagonal steps. **Recommend the explicit √2 factor** (matches the A* cost weighting and is trivial). Phase 1's `Unit.MoveTo` already scaled `moveDuration` by `Vector2Int.Distance` for the whole straight move — Phase 2 moves that scaling to the per-step level.

### Pitfall 8: File encoding for Polish characters
**What goes wrong:** Polish glyphs in warning logs render as mojibake (`zatrzymano przy najbli?szej`).
**Why it happens:** Several legacy files are Windows-1250 (documented in STATE.md, Plans 01-02/01-04).
**How to avoid:** New files (`Pathfinder.cs`) written via the Write tool are UTF-8 by default — correct. For *edits* to existing files (`Unit.cs`, `GridManager.cs`, `BuildingSystem.cs`, `RaidButtonHandler.cs`), check current encoding: `Unit.cs`, `GridManager.cs`, `UnitSpawner.cs`, `DebugSpawnInput.cs`, `RaidButtonHandler.cs` are already UTF-8 (Phase 1 output). `BuildingSystem.cs` contains mojibake (`Pole Zbo�a`, `Kamienio�om`, `poza siatk�`) → it is **Windows-1250**. Editing it risks the same mojibake-in-old_string problem Phase 1 hit. Prefer a minimal Edit that touches only ASCII lines (the `SetCellsOccupied` call sites + a new `GridManager.RaiseGridChanged();` line, all ASCII), OR full UTF-8 rewrite as Plan 01-04 did for `ProductionBuilding.cs`. Flag this for the planner.

## Code Examples

> All examples are algorithmic patterns (standard grid A*) adapted to this project's exact API surface (`GridManager.IsCellOccupied`, `GetGridWidth/Height`, `GridToWorld`). **Confidence: HIGH** — these are well-established, version-independent algorithms verified against the read source files, not library-API claims.

### Pathfinder.cs (new file)
```csharp
// Assets/Scripts/Pathfinding/Pathfinder.cs
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stateless A* over the LOGICAL square 50x50 grid (Vector2Int cells).
/// Isometric look is render-only (GridManager.GridToWorld) — pathfinding is plain square-grid.
/// 8-directional with corner-cutting prevention (D-01). Avoids ONLY buildings (D-03)
/// via GridManager.IsCellOccupied. Goal cell may be a building (D-07). On unreachable
/// goal, returns path to the nearest-reachable explored cell (D-06).
///
/// Contract: returned List excludes the START cell, includes the GOAL (or nearest reachable).
/// path[0] = first cell to step into. start == goal (or fully blocked at start) => empty list.
/// </summary>
public static class Pathfinder
{
    const int COST_ORTHO = 10;
    const int COST_DIAG  = 14; // ~10*sqrt(2)

    static readonly Vector2Int[] Dirs =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0),
        new Vector2Int( 0, 1), new Vector2Int( 0,-1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1),
        new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
    {
        var path = new List<Vector2Int>();
        if (start == goal) return path;

        var grid = GridManager.Instance;
        int w = grid.GetGridWidth();
        int h = grid.GetGridHeight();

        // Out-of-bounds goal: nothing sensible to do — return empty (caller stops + warns).
        if (goal.x < 0 || goal.x >= w || goal.y < 0 || goal.y >= h) return path;

        var open     = new List<Vector2Int> { start };           // tiny — linear scan is fine on 50x50
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gScore   = new Dictionary<Vector2Int, int> { [start] = 0 };
        var closed   = new HashSet<Vector2Int>();

        Vector2Int bestNode = start;          // D-06: nearest-reachable tracking
        int bestH = Heuristic(start, goal);

        while (open.Count > 0)
        {
            // pop lowest f = g + h (linear scan; swap for a binary heap if profiling demands)
            int bi = 0; int bestF = int.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                int g = gScore[open[i]];
                int f = g + Heuristic(open[i], goal);
                if (f < bestF) { bestF = f; bi = i; }
            }
            Vector2Int current = open[bi];
            open.RemoveAt(bi);

            if (current == goal)
                return Reconstruct(cameFrom, current);   // includes goal, excludes start

            closed.Add(current);

            int curH = Heuristic(current, goal);
            if (curH < bestH) { bestH = curH; bestNode = current; }

            foreach (var d in Dirs)
            {
                var n = current + d;
                if (n.x < 0 || n.x >= w || n.y < 0 || n.y >= h) continue;
                if (closed.Contains(n)) continue;

                bool diagonal = d.x != 0 && d.y != 0;

                // Walkable: buildings block, EXCEPT the goal cell is allowed (D-07).
                bool isGoal = n == goal;
                if (!isGoal && grid.IsCellOccupied(n.x, n.y)) continue;

                // D-01 corner-cutting prevention: both shoulder cells must be free
                // (shoulders use building occupancy — cannot squeeze past a building toward the goal)
                if (diagonal)
                {
                    if (grid.IsCellOccupied(current.x + d.x, current.y) ||
                        grid.IsCellOccupied(current.x, current.y + d.y))
                        continue;
                }

                int tentative = gScore[current] + (diagonal ? COST_DIAG : COST_ORTHO);
                if (!gScore.TryGetValue(n, out int gn) || tentative < gn)
                {
                    cameFrom[n] = current;
                    gScore[n] = tentative;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
        }

        // Goal unreachable (D-06): return path to nearest explored cell. If that's the
        // start itself, Reconstruct yields an empty list (caller stops + warns).
        return Reconstruct(cameFrom, bestNode);
    }

    static int Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        // octile: 10*(dx+dy) - 6*min(dx,dy)
        return COST_ORTHO * (dx + dy) - (2 * COST_ORTHO - COST_DIAG) * Mathf.Min(dx, dy);
    }

    static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
    {
        var path = new List<Vector2Int>();
        var cur = end;
        while (cameFrom.ContainsKey(cur)) { path.Add(cur); cur = cameFrom[cur]; }
        path.Reverse();              // start-exclusive, goal-inclusive
        return path;                 // empty if end == start (no cameFrom entry)
    }
}
```

### Unit.cs refactor (path-following, replaces single straight lerp)
```csharp
// New/changed state fields (replace Phase 1's single-lerp fields)
List<Vector2Int> path;            // remaining cells to walk (start-exclusive)
int pathIndex;                    // index into 'path' currently lerping toward
Vector2Int finalTarget;          // D-05: remembered destination for re-path
bool hasTarget;                  // any active movement order?

Vector3 startWorldPos;
Vector3 endWorldPos;
float moveT;                     // 0..1 within current cell step
float stepDuration;              // seconds for the current step (ortho vs diagonal — Pitfall 7)
bool isStepping;                 // currently lerping between two cells?

void OnEnable()  { GridManager.OnGridChanged += HandleGridChanged; }
void OnDisable() { GridManager.OnGridChanged -= HandleGridChanged; }

public void MoveTo(Vector2Int target)
{
    finalTarget = target;
    hasTarget = true;
    ComputePath(target);
}

void ComputePath(Vector2Int target)
{
    var start = new Vector2Int(gridX, gridY);
    path = Pathfinder.FindPath(start, target);
    pathIndex = 0;

    if (path == null || path.Count == 0)
    {
        // D-06 / PATH-03: no path (or already at nearest reachable). Stop gracefully.
        isStepping = false;
        hasTarget = false;
        Debug.LogWarning($"{TypeName}: brak ścieżki do ({target.x},{target.y}) — zatrzymano przy najbliższej dostępnej komórce");
        return;
    }
    BeginStep();   // start lerping toward path[0] from current world pos (no teleport)
}

void BeginStep()
{
    Vector2Int next = path[pathIndex];
    startWorldPos = transform.position;                       // smooth from wherever we are
    endWorldPos   = GridManager.Instance.GridToWorld(next.x, next.y);
    bool diagonal = (next.x != gridX) && (next.y != gridY);   // Pitfall 7
    stepDuration  = Mathf.Max(0.0001f, secondsPerCell * (diagonal ? 1.41421356f : 1f));
    moveT = 0f;
    isStepping = true;
}

void HandleGridChanged()
{
    // D-05 / PATH-02: recompute from current logical cell to remembered finalTarget.
    if (!hasTarget) return;
    ComputePath(finalTarget);   // preserves transform.position via BeginStep -> startWorldPos
}

void Update()
{
    if (!isStepping) return;

    moveT += Time.deltaTime / stepDuration;
    if (moveT >= 1f)
    {
        // Arrived at path[pathIndex] — commit logical cell + occupancy swap (Phase 1 pattern)
        transform.position = endWorldPos;
        Vector2Int arrived = path[pathIndex];
        GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
        gridX = arrived.x; gridY = arrived.y;
        GridManager.Instance.RegisterUnit(this, new Vector2Int(gridX, gridY));
        UpdateSortingOrder();

        pathIndex++;
        if (pathIndex >= path.Count)
        {
            isStepping = false;     // reached end of path
            hasTarget = false;      // arrived (final target OR nearest-reachable)
        }
        else
        {
            BeginStep();            // next cell
        }
    }
    else
    {
        transform.position = Vector3.Lerp(startWorldPos, endWorldPos, moveT);
        UpdateSortingOrder();       // per-tick depth (Phase 1 decision — cheap int set)
    }
}
```
*Notes:* This preserves every Phase 1 invariant (UNIT-05 occupancy swap on arrival, per-tick `UpdateSortingOrder`, Update-based lerp surviving `timeScale=0`). The `if (target == gridX,gridY) return` early-out from Phase 1 is now naturally handled by `FindPath` returning an empty list. The old fields `targetCell`, `moveDuration`, `isMoving` are replaced.

### GridManager.cs additions
```csharp
using System;   // add to existing usings

// inside GridManager class:
/// <summary>Raised after the walkable grid changes (building placed/removed). Units re-path (D-05/PATH-02).</summary>
public static event Action OnGridChanged;

/// <summary>Call AFTER occupancy is updated (SetCellsOccupied) so subscribers see fresh state (Pitfall 6).</summary>
public static void RaiseGridChanged() => OnGridChanged?.Invoke();
```

### BuildingSystem.cs emit points (ASCII-only edits — Pitfall 8)
```csharp
// In PlaceBuilding(), immediately AFTER line 128:
gridManager.SetCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize, true);
GridManager.RaiseGridChanged();   // <-- add (PATH-02 re-path)

// In RemoveBuilding(), immediately AFTER line 296:
gridManager.SetCellsOccupied(building.gridX, building.gridY, building.gridSize, false);
GridManager.RaiseGridChanged();   // <-- add (PATH-02 re-path)
```
*(Also the citadel-only `PlaceCitadel()` at line 418 calls `SetCellsOccupied` — add `RaiseGridChanged()` there too for completeness, though the citadel is placed before units typically move.)*

### RaidButtonHandler.cs — opposite-edge target (ROADMAP criterion 1)
```csharp
// Replace the random-interior dest (current lines 103-107) with an opposite-edge target,
// so the path crosses the whole map and must route around placed buildings.
Vector2Int dest = GetOppositeEdgeCell(edgeCell, w, h);
e.MoveTo(dest);

static Vector2Int GetOppositeEdgeCell(Vector2Int spawn, int w, int h)
{
    // Determine which edge 'spawn' is on, pick a random cell on the opposite edge.
    if (spawn.y == h - 1) return new Vector2Int(Random.Range(0, w), 0);        // top  -> bottom
    if (spawn.y == 0)     return new Vector2Int(Random.Range(0, w), h - 1);    // bottom -> top
    if (spawn.x == 0)     return new Vector2Int(w - 1, Random.Range(0, h));    // left -> right
    return new Vector2Int(0, Random.Range(0, h));                              // right -> left
}
```
*Note:* if the chosen opposite-edge cell is building-occupied, that's fine — D-07 allows occupied targets, and D-06 handles "no full path" gracefully. For cleaner long-path tests the planner may prefer to retry until an empty cell is found, but it isn't required.

### DebugSpawnInput.cs — unchanged
Hot-keys 1/2/3 already spawn a single Civilian/Warrior/Enemy at the mouse cell and call `UnitSpawner.Spawn<T>`. They do NOT call `MoveTo`, so they remain useful for manual single-unit path testing: spawn a unit, then (manual) trigger movement. The planner may optionally add a 4th key that calls `MoveTo(mouseCell)` on the most-recently-spawned unit to make single-unit path testing one-handed — optional, not required by any PATH requirement.

## State of the Art

| Old Approach (Phase 1) | Current Approach (Phase 2) | When Changed | Impact |
|------------------------|----------------------------|--------------|--------|
| `Unit.MoveTo` = single straight-line lerp (`startWorldPos`→`endWorldPos` over `moveDuration`) | Path-following: `FindPath` → `List<Vector2Int>` → lerp cell-to-cell, advance index on arrival | This phase | Units route around buildings instead of clipping through (PATH-01) |
| No re-path; `MoveTo` blocks only if the END cell is a building | `OnGridChanged` event → re-path from current cell to stored `finalTarget` | This phase | Mid-move re-routing (PATH-02) |
| No-path handling = `MoveTo` early-returns with a warning if target occupied | Nearest-reachable fallback inside `FindPath` (lowest-heuristic explored node) | This phase | Graceful degradation, no hang (PATH-03) |
| Movement straight-line could pass through buildings (acknowledged in `RaidButtonHandler` comment) | Real avoidance | This phase | Fixes the known Phase 1 limitation |

**Deprecated/outdated:** none introduced. This phase is additive + a movement refactor; it does not deprecate any external API. Unity's `FindObjectOfType` → `FindFirstObjectByType` modernization (noted in STATE.md Plan 01-05) is irrelevant here — Pathfinder uses `GridManager.Instance` directly.

## Open Questions

1. **`System.Collections.Generic.PriorityQueue` availability under Unity 6 scripting runtime**
   - What we know: `PriorityQueue<TElement,TPriority>` shipped in .NET 6; Unity 6 can target different API compatibility levels (.NET Standard 2.1 vs .NET Framework). It may or may not resolve.
   - What's unclear: the exact `Api Compatibility Level` set in this project's Player Settings (not read).
   - Recommendation: **Do not use `PriorityQueue`.** Use the linear-scan open list shown above (fine for 2500 cells / typical <100-node open sets) or a tiny hand-rolled binary heap. Guaranteed to compile regardless of API level. Confidence: LOW on availability, HIGH on the workaround.

2. **Mid-lerp "current cell" for re-path (Pitfall 3 nuance)**
   - What we know: `gridX/gridY` only update on cell arrival, so during a step the unit's logical cell is the cell it's leaving. Re-pathing from that cell is correct and smooth (it finishes the micro-step then follows the new path).
   - What's unclear: whether the planner wants to snap the logical cell to the *nearer* endpoint (start vs end of the current step) before re-pathing, for marginally tighter routes.
   - Recommendation: re-path from the leaving cell (simplest, visually fine). Revisit only if testing shows a unit briefly heading the "wrong" way after a re-path. Confidence: MEDIUM.

3. **Serial grid changes (rapid place/remove) causing redundant re-paths**
   - What we know: D-05 says re-path on every change; each is a discrete click. A player can't realistically place buildings faster than a few per second.
   - What's unclear: whether a stress test (holding placement) ever stutters with 30+ units.
   - Recommendation: ship without debounce. If profiling (PATH-04 manual check) ever shows a spike, add a one-frame debounce: on `OnGridChanged`, set a `dirty` flag and re-path at most once in `LateUpdate`. Mention as optional, not required. Confidence: HIGH that no debounce is needed.

4. **`BuildingSystem.cs` encoding for the edit**
   - What we know: the file is Windows-1250 (mojibake confirmed in read). The lines to edit (`SetCellsOccupied` + new `RaiseGridChanged`) are pure ASCII.
   - Recommendation: prefer a targeted Edit on the ASCII lines, OR a full UTF-8 rewrite (as Plan 01-04 did for `ProductionBuilding.cs`) if the Edit tool struggles with surrounding mojibake. Planner decides; flag in the plan. Confidence: HIGH.

## Environment Availability

> Skipping detailed external-dependency probing: this phase is pure C# + built-in Unity, **no external tools/services/runtimes** beyond the Unity install already used in Phase 1. Step 2.6 SKIP condition (code-only changes) applies.

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| Unity Editor | Compile + manual play-mode test | ✓ (Phase 1 used it) | 6000.2.7f2 | — |
| C# / .NET runtime (bundled) | Pathfinder, collections | ✓ | bundled with Unity 6 | — |

**Missing dependencies with no fallback:** none.
**Missing dependencies with fallback:** `System.Collections.Generic.PriorityQueue` may be unavailable (LOW confidence) → fallback = linear-scan open list or hand-rolled binary heap (see Open Question 1). Not blocking.

## Validation Architecture

> `workflow.nyquist_validation` is `true` in `.planning/config.json` → section included. **This project has NO automated test framework** — verified across Phase 1 (STATE.md: "Brak automated tests — testy manualne w Unity Editor (play mode)"; `01-MANUAL-CHECKLIST.md` is the established verification artifact). All PATH-01..04 validation is **manual Unity Editor play-mode** testing. A 5-criterion-style manual checklist (`02-MANUAL-CHECKLIST.md`) will be produced during planning, mirroring Phase 1's `01-MANUAL-CHECKLIST.md`.

### Test Framework
| Property | Value |
|----------|-------|
| Framework | NONE (no Unity Test Runner / EditMode / PlayMode test assemblies in project) |
| Config file | none |
| Quick run command | n/a — manual play-mode in Unity Editor |
| Full suite command | n/a — manual checklist walk-through (`02-MANUAL-CHECKLIST.md`, to be authored) |

### Phase Requirements → Test Map (manual + grep-verifiable code conditions)
| Req ID | Behavior | Test Type | Manual Verification | Grep-Verifiable Code Condition |
|--------|----------|-----------|---------------------|--------------------------------|
| PATH-01 | A* avoids buildings on 50×50 | manual play-mode | Place a building between a unit and its target → spawn/move unit → it visibly routes AROUND the building, never through it. Test corner-cutting: place two buildings touching at a corner → unit does NOT slip through the diagonal gap. | `Pathfinder.cs` exists; contains `IsCellOccupied` call in neighbor gen; contains the corner-cutting shoulder check (`IsCellOccupied(current.x + d.x, current.y)` + `(current.x, current.y + d.y)`). |
| PATH-02 | Re-path on grid change mid-move | manual play-mode | Start a unit on a long path → while it's moving, place a building directly on its remaining path → unit re-routes smoothly (no teleport) and continues. Then remove a building that was blocking → unit may take a shorter route. | `GridManager` contains `public static event Action OnGridChanged`; `BuildingSystem` calls `GridManager.RaiseGridChanged()` after `SetCellsOccupied` in both Place and Remove; `Unit` has `OnGridChanged += / -=` in OnEnable/OnDisable and a `finalTarget` field. |
| PATH-03 | No-path → nearest-reachable + warning, no hang | manual play-mode | Fully surround a target cell with buildings → move a unit toward it → unit walks to the nearest reachable cell, stops, and a Polish warning appears in Console (`brak ścieżki do (x,y) — zatrzymano...`). No freeze, no exception. Edge: surround the unit itself → it stops in place + warns. | `Unit.ComputePath` logs `Debug.LogWarning($"{TypeName}: brak ścieżki do ...")` on empty path; `Pathfinder.FindPath` returns `Reconstruct(cameFrom, bestNode)` (nearest-reachable) instead of null/throw. |
| PATH-04 | 30+ units pathfinding @ FPS ≥ 30 | manual play-mode (Stats panel) | Open Game view → Stats overlay (FPS). Raid-spawn 30+ enemies crossing the map (opposite-edge targets). Place/remove a building to force a 30-unit simultaneous re-path. FPS stays ≥ 30; the re-path produces at most a one-frame blip. | No `FindPath` call inside any `Update()` (grep: `FindPath` appears only in `MoveTo`/`ComputePath`/`HandleGridChanged`, never per-frame). |

### Sampling Rate
- **Per task commit:** open the scene, Press Play, run the single relevant manual check (e.g. after Pathfinder task → spawn one unit + one building, confirm it routes around).
- **Per wave merge:** walk the affected subset of `02-MANUAL-CHECKLIST.md`.
- **Phase gate:** full `02-MANUAL-CHECKLIST.md` (all 4 criteria PASS) before `/gsd:verify-work`, same as Phase 1's human-verify checkpoint (Plan 01-06b pattern).

### Wave 0 Gaps
- [ ] `02-MANUAL-CHECKLIST.md` — 4-criterion manual play-mode checklist mapping PATH-01..04 to concrete in-editor steps (authored during planning, mirrors `01-MANUAL-CHECKLIST.md`). This is the verification deliverable.
- [ ] No automated-test framework install — **intentional**; project convention is manual testing (confirmed Phase 1). Do NOT introduce Unity Test Runner for this phase.

*(No code-test gaps to fill — there is no test harness by design.)*

## Sources

### Primary (HIGH confidence)
- Read source files (ground truth for this codebase):
  - `Assets/Scripts/Grid/GridManager.cs` — confirmed `IsCellOccupied(x,y)` returns true for OOB+building (L95-100), `GridToWorld` (L151-159), `GetGridWidth/Height` (L180-188), `SetCellsOccupied` (L123-132), `unitOccupancy` Dict + Register/Unregister/GetUnitAt (L190-212). No existing event.
  - `Assets/Scripts/Units/Unit.cs` — confirmed Phase 1 single-lerp `MoveTo` (L68-89) + `Update` (L91-114) + `UpdateSortingOrder` (L120-126) + `OnDestroy` unregister (L128-132); `secondsPerCell=1.2f` (L22).
  - `Assets/Scripts/Buildings/BuildingSystem.cs` — confirmed `SetCellsOccupied` call sites: place L128, remove L296, citadel L418. File is Windows-1250 (mojibake present).
  - `Assets/Scripts/UI/RaidButtonHandler.cs` — confirmed current random-interior `MoveTo` (L103-107), edge-cell helper (L114-124).
  - `Assets/Scripts/Units/DebugSpawnInput.cs`, `Assets/Scripts/Units/UnitSpawner.cs` — confirmed spawn pipeline.
  - `ProjectSettings/ProjectVersion.txt` — Unity 6000.2.7f2.
  - Glob `Assets/Scripts/**/*.cs` — confirmed flat `<Domain>/` + `Editor/` layout; no `Pathfinding/` folder exists.
- `.planning/phases/02-pathfinding/02-CONTEXT.md` — D-01..D-07 locked decisions (verbatim in User Constraints).
- `.planning/REQUIREMENTS.md`, `.planning/ROADMAP.md`, `.planning/STATE.md` — PATH-01..04, success criteria, Phase 1 execution decisions.
- A* algorithm (octile heuristic, integer 10/14 weights, corner-cutting rule) — established, version-independent computer-science material; cross-checked against the project's exact API. No external library claim is being made.

### Secondary (MEDIUM confidence)
- None required — phase relies on first-party code + standard algorithm.

### Tertiary (LOW confidence)
- `System.Collections.Generic.PriorityQueue` availability under Unity 6's scripting runtime (see Open Question 1). **Marked for validation / avoided by recommendation.**

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — no new dependencies; built-in C#/Unity verified against read source.
- Architecture (A* on logical grid, corner-cutting, re-path event, nearest-reachable): HIGH — standard algorithms mapped onto the exact existing API (`GridManager` methods confirmed by reading the file).
- Unit refactor design: HIGH — directly extends the read Phase 1 `Unit.cs` lerp pattern and preserves its documented invariants (STATE.md decisions).
- Pitfalls: HIGH — corner-cutting, re-path teleport, static-event unsubscribe, encoding are all concrete and grounded in this codebase's history.
- `PriorityQueue` availability: LOW — hence the recommendation to avoid it.

**Research date:** 2026-05-29
**Valid until:** stable (~30 days) — algorithm + first-party API; the only volatile item (PriorityQueue) is sidestepped by design.

## RESEARCH COMPLETE

**Phase:** 2 - Pathfinding
**Confidence:** HIGH

### Key recommendations
- **The grid is logically square; isometric is render-only** (`GridToWorld`). Pathfind on plain `Vector2Int` cells — no iso math in the algorithm. This is the #1 thing to keep the plan from overcomplicating.
- **Algorithm: A\* with octile heuristic** (integer ortho=10 / diag=14 weights), 8-directional, in a new `Assets/Scripts/Pathfinding/Pathfinder.cs` static class returning `List<Vector2Int>` (start-exclusive, goal-inclusive). BFS rejected (mishandles √2 diagonal cost). NavMesh forbidden by requirements.
- **Corner-cutting prevention (D-01):** diagonal `(x,y)→(x+dx,y+dy)` allowed only if BOTH shoulder cells `(x+dx,y)` and `(x,y+dy)` are non-building. Exact code provided — this is the most error-prone part.
- **Unit refactor:** replace single straight-line lerp with cell-by-cell path following (`path` list + `pathIndex` + remembered `finalTarget`), keeping Phase 1's Update-based lerp, per-tick sorting, and occupancy swap. Diagonal step duration ×√2 for uniform visual speed (D-02 discretion → recommend √2).
- **Re-path (D-05/PATH-02):** new `static event Action GridManager.OnGridChanged` raised by `BuildingSystem` AFTER `SetCellsOccupied` (place/remove); `Unit` subscribes in OnEnable / unsubscribes in OnDisable (avoid static-event leak), re-paths from current cell to `finalTarget` without teleporting.
- **No-path (D-06/PATH-03):** `FindPath` tracks the lowest-heuristic explored node and returns the path to it when the goal is unreachable; empty path → unit stops in place + Polish warning. Never throws.
- **Performance (PATH-04):** trivial. 2500 nodes, no per-frame pathfinding; worst case = 30 simultaneous A* runs on a single discrete grid change = one-frame sub-few-ms blip. No premature optimization; debounce only if a manual FPS check ever stutters.
- **Test harness:** `RaidButtonHandler` retargets to a random cell on the OPPOSITE edge (long cross-map paths, ROADMAP crit 1). Validation is manual play-mode only (no test framework, per project convention) → a `02-MANUAL-CHECKLIST.md` (4 criteria) is the Wave 0 deliverable.
- **Two gotchas for the planner:** (1) `BuildingSystem.cs` is Windows-1250 — prefer ASCII-only Edits or full UTF-8 rewrite; the new `RaiseGridChanged()` line is ASCII. (2) Avoid `System.Collections.Generic.PriorityQueue` (may not compile under this Unity runtime) — use linear-scan open list or a hand-rolled binary heap.

File created: `.planning/phases/02-pathfinding/02-RESEARCH.md`
