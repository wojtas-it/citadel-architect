---
phase: 02-pathfinding
plan: 04
subsystem: pathfinding
tags: [unity, csharp, events, building-system, raid, repath, windows-1250, utf-8]

# Dependency graph
requires:
  - phase: 02-pathfinding (Plan 02-02)
    provides: GridManager.OnGridChanged static event + RaiseGridChanged() null-safe emitter
  - phase: 02-pathfinding (Plan 02-03)
    provides: Unit.MoveTo path-following + OnGridChanged re-path subscription (subscriber side)
provides:
  - BuildingSystem emits GridManager.RaiseGridChanged() after every SetCellsOccupied (place/remove/citadel) — PATH-02 observable end-to-end
  - RaidButtonHandler.GetOppositeEdgeCell() — raid enemies traverse the whole map (spawn edge -> opposite edge), strong PATH-01 manual test (ROADMAP crit 1)
affects: [02-05-manual-checklist-artifact, 02-06-human-verify-checkpoint, 05-raid-event]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Emit-after-state-update (Pitfall 6): RaiseGridChanged() called immediately AFTER SetCellsOccupied so subscribers re-path against fresh occupancy"
    - "Opposite-edge target selection for long cross-map path testing (edge-aware: top<->bottom, left<->right)"

key-files:
  created: []
  modified:
    - Assets/Scripts/Buildings/BuildingSystem.cs
    - Assets/Scripts/UI/RaidButtonHandler.cs

key-decisions:
  - "Targeted ASCII-anchored Edits on BuildingSystem.cs (Windows-1250) — did NOT full-rewrite; the 3 added lines are pure ASCII so the file's single-byte Polish glyphs stayed byte-intact"
  - "Static call form GridManager.RaiseGridChanged() (not via gridManager instance) for clarity, matching the static method signature from Plan 02-02"
  - "No retry-until-empty on opposite-edge cell — D-07 allows occupied targets, D-06 handles unreachable gracefully (nearest-reachable fallback)"

patterns-established:
  - "Emit-after-occupancy-update ordering (Pitfall 6) for all grid-mutating call sites"
  - "Edge-aware opposite-edge destination helper for cross-map pathfinding tests"

requirements-completed: [PATH-02, PATH-01]

# Metrics
duration: 1.4min
completed: 2026-05-29
---

# Phase 2 Plan 04: Re-path Wiring + Test Harness Summary

**BuildingSystem now fires GridManager.RaiseGridChanged() after every SetCellsOccupied (place/remove/citadel) so in-motion units re-path mid-move (PATH-02 observable end-to-end); RaidButtonHandler retargets raid enemies to the OPPOSITE edge for long cross-map path tests (PATH-01 / ROADMAP crit 1).**

## Performance

- **Duration:** 1.4 min
- **Started:** 2026-05-29T09:33:23Z
- **Completed:** 2026-05-29T09:34:46Z
- **Tasks:** 2
- **Files modified:** 2

## Accomplishments
- PATH-02 is now fully observable end-to-end: BuildingSystem emits `GridManager.RaiseGridChanged()` immediately AFTER each of its three `SetCellsOccupied(...)` sites (PlaceBuilding L128->129, RemoveBuilding L297->298, PlaceCitadel L420->421), in the correct Pitfall-6 order. The Plan 02-03 `Unit.HandleGridChanged` subscriber now receives the signal on every building placement/removal and re-paths from its current cell to the stored final target.
- Raid enemies (`RaidButtonHandler.SpawnEnemyWave`) now walk from their spawn edge to a random cell on the OPPOSITE edge via the new `GetOppositeEdgeCell(spawn, w, h)` helper — long cross-map routes that must navigate around placed buildings (ROADMAP criterion 1), a far stronger PATH-01 test than the old random-interior destination.
- BuildingSystem.cs Windows-1250 encoding preserved with zero mojibake corruption (added 3 pure-ASCII lines via targeted Edits; +323 bytes; single-byte Polish markers 0xB3/0x9C/0xBF verified still present, no BOM). RaidButtonHandler.cs UTF-8 preserved (lossless round-trip; `Wywołaj raid` glyph intact).

## Task Commits

Each task was committed atomically:

1. **Task 1: Emit RaiseGridChanged() after every SetCellsOccupied in BuildingSystem** - `3513bab` (feat)
2. **Task 2: Retarget raid enemies to the OPPOSITE edge (long cross-map path test)** - `7a3d4d4` (feat)

**Plan metadata:** (docs commit — see final commit)

## Files Created/Modified
- `Assets/Scripts/Buildings/BuildingSystem.cs` - Added `GridManager.RaiseGridChanged();` immediately after each of the 3 `SetCellsOccupied(...)` calls (place/remove/citadel). No other behavior changed; Windows-1250 encoding untouched.
- `Assets/Scripts/UI/RaidButtonHandler.cs` - `SpawnEnemyWave` dest now `GetOppositeEdgeCell(edgeCell, w, h)` (was random interior); added `static Vector2Int GetOppositeEdgeCell(...)` helper next to `GetRandomEdgeCell`; removed the stale Phase-1 "may pass through buildings" comment and updated the `SpawnEnemyWave` doc-comment to describe opposite-edge path-following.

## Decisions Made
- **Targeted ASCII-anchored Edits over a full UTF-8 rewrite for BuildingSystem.cs.** The plan offered a full-rewrite fallback (Plan 01-04 precedent), but the three new lines are pure ASCII and each `SetCellsOccupied(...)` anchor line is itself ASCII, so targeted Edits succeeded cleanly without ever including mojibake in `old_string`. This is the lower-risk choice (no chance of mis-transcribing Polish comments) and matches Plan 02-02's approach for GridManager.cs. The file's Win-1250 encoding is therefore unchanged (a future encoding-normalization pass remains optional and out of scope).
- **Static call form `GridManager.RaiseGridChanged()`** (not `gridManager.RaiseGridChanged()` via the cached instance) — both compile, but the static form is clearer and matches the `public static void RaiseGridChanged()` signature added in Plan 02-02.
- **No retry-until-empty loop for the opposite-edge target.** Per the plan and RESEARCH note, if the chosen opposite-edge cell is building-occupied or unreachable, D-07 (goal-cell exemption) allows it as a target and D-06 (nearest-reachable fallback) degrades gracefully — adding retry logic would be unnecessary complexity.

## Deviations from Plan

None - plan executed exactly as written. Both tasks used the plan's primary approach (targeted ASCII Edits for the Win-1250 file; Edit tool for the UTF-8 file); the full-rewrite fallback was not needed.

## Issues Encountered
- Git emitted a benign `LF will be replaced by CRLF` warning when staging RaidButtonHandler.cs (standard Windows autocrlf note, not an error — commit succeeded).
- Pre-existing untracked Unity `.meta` files (Units/, Events/, UI scripts) and modified scene/font assets remain in the working tree. These are editor-session churn already logged in `.planning/phases/02-pathfinding/deferred-items.md` (Plan 02-03 decision) — NOT produced by this plan. Left for the deferred `chore` housekeeping pass per scope boundary.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- **PATH-01/02/03/04 are now all demonstrable in play-mode** (combined with Plans 02-01 algorithm + 02-03 Unit wiring). PATH-02 in particular is fully closed end-to-end: emit (this plan) -> subscribe + re-path (02-03).
- Ready for Plan 02-05 (manual-checklist-artifact: 02-MANUAL-CHECKLIST.md covering PATH-01..04) and Plan 02-06 (human-verify-checkpoint) to close Phase 2.
- No new blockers. Compile gate is manual (Unity Console) — no automated test framework in this project; grep-verifiable acceptance criteria all pass.

## Self-Check: PASSED

- FOUND: `.planning/phases/02-pathfinding/02-04-SUMMARY.md`
- FOUND: `Assets/Scripts/Buildings/BuildingSystem.cs`
- FOUND: `Assets/Scripts/UI/RaidButtonHandler.cs`
- FOUND: commit `3513bab` (Task 1)
- FOUND: commit `7a3d4d4` (Task 2)

---
*Phase: 02-pathfinding*
*Completed: 2026-05-29*
