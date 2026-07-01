---
phase: 02-pathfinding
plan: 01
subsystem: pathfinding
tags: [astar, octile-heuristic, grid, vector2int, unity, csharp]

# Dependency graph
requires:
  - phase: 01-jednostki-refactor-event-frameworka
    provides: "GridManager.Instance singleton with IsCellOccupied / GetGridWidth / GetGridHeight; Vector2Int cell model"
provides:
  - "Stateless A* Pathfinder.FindPath(Vector2Int start, Vector2Int goal) over the logical square 50x50 grid"
  - "Corner-cutting prevention (D-01), goal-cell exemption (D-07), nearest-reachable fallback (D-06)"
  - "Start-exclusive / goal-inclusive List<Vector2Int> path contract for all Phase 2+ unit movement"
affects: [02-03-unit-path-following, 02-04-repath-wiring-test-harness, 05-enemy-ai-raid, 11-daily-workforce-routine]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "A* on logical square grid (iso is render-only — no GridToWorld in algorithm)"
    - "Octile heuristic with integer 10/14 costs (no float drift)"
    - "Linear-scan open list (no PriorityQueue — guaranteed to compile under Unity runtime)"
    - "Nearest-reachable graceful degradation (never null / never throw)"

key-files:
  created:
    - Assets/Scripts/Pathfinding/Pathfinder.cs
  modified: []

key-decisions:
  - "Linear-scan open list over System.Collections.Generic.PriorityQueue (LOW confidence on availability under Unity 6 scripting runtime — RESEARCH Open Question 1). Fast enough for 2500 cells / <100-node open sets."
  - "Path contract: start-EXCLUSIVE, goal-INCLUSIVE. path[0] = first cell to step into. start==goal or out-of-bounds goal => empty list (caller stops + warns in Plan 02-03)."
  - "Corner-cutting shoulder check uses building occupancy (IsCellOccupied), NOT the goal exemption — a unit cannot squeeze diagonally past a building even when heading toward the goal (D-01 / Pitfall 2)."
  - "Goal cell exempt from the building-occupancy walkability check (D-07) — forward-compat for Phase 11 worker-to-workplace; intermediate nodes still must be non-building."
  - "Integer octile costs (ortho=10, diag=14) — avoids float == comparisons / open-set drift."

patterns-established:
  - "Pattern: Pathfinding domain folder Assets/Scripts/Pathfinding/ (matches flat <Domain>/ convention)"
  - "Pattern: stateless static algorithm class consuming GridManager.Instance for walkability + bounds only"

requirements-completed: [PATH-01, PATH-03]

# Metrics
duration: 1.1min
completed: 2026-05-29
---

# Phase 2 Plan 01: Pathfinder A* Static Class Summary

**8-directional A* pathfinder with octile heuristic over the logical square 50x50 grid — corner-cutting prevention (D-01), goal-cell exemption (D-07), and nearest-reachable fallback (D-06), all on plain Vector2Int cells with zero isometric math.**

## Performance

- **Duration:** 1.1 min
- **Started:** 2026-05-29T09:17:42Z
- **Completed:** 2026-05-29T09:18:45Z
- **Tasks:** 1
- **Files modified:** 1 (created)

## Accomplishments
- Created `Assets/Scripts/Pathfinding/Pathfinder.cs` — a new `Pathfinding/` domain folder + stateless static A* class.
- `public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)` implements 8-way A* with the octile heuristic and integer 10/14 step costs.
- Corner-cutting prevention (D-01): a diagonal move is forbidden unless BOTH shoulder cells are non-building.
- Goal-cell exemption (D-07): the goal may lie on an occupied cell; only intermediate nodes are required to be walkable.
- Nearest-reachable fallback (D-06 / PATH-03): tracks the lowest-heuristic explored node and returns the path to it when the goal is unreachable — never returns null, never throws.
- PATH-01 (avoid building cells) and PATH-03 (graceful no-path) satisfied at the algorithm level; PATH-04 satisfied by construction (no per-frame work in this file).

## Task Commits

Each task was committed atomically:

1. **Task 1: Create Pathfinder.cs static A* class** - `79ab39f` (feat)

**Plan metadata:** committed separately (docs: complete plan)

## Files Created/Modified
- `Assets/Scripts/Pathfinding/Pathfinder.cs` - Stateless A* over the logical square grid; consumes `GridManager.Instance.IsCellOccupied` (walkability) + `GetGridWidth()/GetGridHeight()` (bounds). Returns a start-exclusive / goal-inclusive `List<Vector2Int>`.

## Decisions Made
- **Linear-scan open list (no PriorityQueue).** `System.Collections.Generic.PriorityQueue` may not resolve under Unity 6's scripting runtime (RESEARCH Open Question 1, LOW confidence). A linear scan over a small open list is fast enough for 2500 cells and is guaranteed to compile. Verified: grep `PriorityQueue` = 0 matches.
- **No isometric math in the algorithm.** The grid is logically square; iso is render-only (`GridManager.GridToWorld`, used by `Unit`, never by `Pathfinder`). Verified: grep `GridToWorld|WorldToGrid|transform|ScreenToGrid` = 0 matches.
- **Path contract documented in the XML summary:** start-exclusive, goal-inclusive; `start == goal` or out-of-bounds goal => empty list. The Polish no-path warning log lives in `Unit.ComputePath` (Plan 02-03), not here — this file has no Polish strings.
- **Integer octile costs (10 ortho / 14 diag)** to keep A* deterministic and avoid float drift in open-set comparisons.

## Deviations from Plan

None - plan executed exactly as written. The implementation is a verbatim copy of the verified RESEARCH §"Code Examples" sketch, which was cross-checked against the real `GridManager` API (`IsCellOccupied(int,int)`, `GetGridWidth()`, `GetGridHeight()` all confirmed present with matching signatures).

## Issues Encountered
None. Git emitted the usual `LF will be replaced by CRLF` warning on commit (Windows line-ending normalization) — cosmetic, not an error.

## Verification

All grep-verifiable acceptance criteria pass:
- `public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)` → 1 match ✓
- Corner-cutting shoulders `IsCellOccupied(current.x + d.x, current.y)` AND `IsCellOccupied(current.x, current.y + d.y)` → 1 each ✓ (D-01)
- Goal exemption `bool isGoal = n == goal;` → 1 match ✓ (D-07)
- Nearest-reachable `Reconstruct(cameFrom, bestNode)` final return → 1 match ✓ (D-06)
- `PriorityQueue` → 0 matches ✓
- `GridToWorld|WorldToGrid|transform|ScreenToGrid` → 0 matches ✓ (no iso math)
- `return null` / `throw` → 0 matches ✓ (never throws / never returns null)

**Compile smoke test (manual, deferred):** open Unity Editor → wait for recompile → Console has no errors. `FindPath` is not yet called by anything; Plan 02-03 wires it into `Unit`. The code is a verbatim verified sketch against the confirmed API, so a clean compile is expected.

## Known Stubs
None. `Pathfinder.FindPath` is a complete, self-contained algorithm. It is not yet *consumed* (Plan 02-03 refactors `Unit.MoveTo` to call it), but the function itself is fully implemented — this is sequencing, not a stub.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- `Pathfinder.FindPath` is ready for Plan 02-03 (Unit path-following refactor) to consume.
- Plan 02-02 (GridManager.OnGridChanged event) and Plan 02-04 (re-path wiring + test harness) are unblocked at the algorithm level.
- Manual compile verification + play-mode behavioral verification of pathfinding happens once Plan 02-03 makes `FindPath` observable (it is wired into `Unit` there), gated by the Phase 2 human-verify checkpoint (Plan 02-06).

## Self-Check: PASSED

- FOUND: `Assets/Scripts/Pathfinding/Pathfinder.cs`
- FOUND: `.planning/phases/02-pathfinding/02-01-SUMMARY.md`
- FOUND: commit `79ab39f`

---
*Phase: 02-pathfinding*
*Completed: 2026-05-29*
