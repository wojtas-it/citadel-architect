---
phase: 02-pathfinding
plan: 03
subsystem: pathfinding
tags: [units, pathfinding, repath, movement, PATH-01, PATH-02, PATH-03, PATH-04]
requirements: [PATH-01, PATH-02, PATH-03, PATH-04]
dependency_graph:
  requires:
    - "Pathfinder.FindPath (Plan 02-01) — static A* route over the logical square grid"
    - "GridManager.OnGridChanged (Plan 02-02) — static re-path notification event"
  provides:
    - "Unit path-following MoveTo/Update (cell-by-cell lerp consuming Pathfinder.FindPath)"
    - "Unit re-path on OnGridChanged from current cell to remembered finalTarget (Unit side of PATH-02)"
    - "Graceful no-path stop + Polish Debug.LogWarning (PATH-03)"
  affects:
    - "Plan 02-04 (BuildingSystem.RaiseGridChanged() emit makes PATH-02 fully observable; RaidButtonHandler opposite-edge target exercises long routes)"
    - "Phase 3+ combat — units route around buildings to reach targets"
tech_stack:
  added: []
  patterns:
    - "Update-based per-step lerp (NOT Coroutine) — survives Time.timeScale=0, pauses on GameObject disable (Phase 1 D-02 invariant carried forward)"
    - "Static-event subscription symmetric in OnEnable/OnDisable (Pitfall 4 — no static-event leak/NRE on destroyed units)"
    - "Event-triggered re-path (never per-frame pathfinding) — PATH-04 invariant"
    - "sqrt(2) diagonal step duration for uniform apparent speed (D-02 discretion → sqrt2; Pitfall 7)"
key_files:
  created: []
  modified:
    - "Assets/Scripts/Units/Unit.cs (path-following movement state + MoveTo/ComputePath/BeginStep/HandleGridChanged + per-step Update + OnEnable/OnDisable subscription; added using System.Collections.Generic)"
decisions:
  - "Diagonal step = secondsPerCell * 1.41421356f (sqrt2), orthogonal = secondsPerCell — D-02 discretion resolved to sqrt2 for uniform apparent speed"
  - "Removed Phase 1 building-block guard (IsCellOccupied early-return + 'cel zajety przez budynek' warning) — now D-07 (occupied goal allowed) + D-06 (nearest-reachable fallback) are handled by Pathfinder; double-handling would re-introduce the Phase 1 limitation"
  - "Removed Phase 1 'target == current cell' early-out — now naturally handled by FindPath returning an empty list (same code path as no-path)"
  - "Re-path subscription is static and symmetric (OnEnable += / OnDisable -=) — Pitfall 4 prevents leak + NRE on destroyed units; HandleGridChanged re-paths from CURRENT cell to finalTarget (not next cell, not teleport)"
  - "PATH-04 hard invariant enforced: Pathfinder.FindPath called only in ComputePath (reached via MoveTo + HandleGridChanged), never inside Update()"
metrics:
  duration: "2.7 min"
  tasks: 1
  files_created: 0
  files_modified: 1
  completed: "2026-05-29"
---

# Phase 2 Plan 02-03: Unit Path-Following Refactor Summary

Refactored `Assets/Scripts/Units/Unit.cs` from Phase 1's single straight-line lerp to **cell-by-cell path following** consuming `Pathfinder.FindPath` (Plan 02-01) and re-pathing on `GridManager.OnGridChanged` (Plan 02-02). This is the key integration task that makes PATH-01 (route around buildings) and PATH-03 (graceful no-path) observable in play-mode and wires the Unit side of PATH-02 (re-path on grid change), while enforcing the PATH-04 invariant (no per-frame pathfinding) and preserving every Phase 1 movement invariant.

## What Was Built

**Field replacement (old single-lerp → path-following).** The Phase 1 movement state was:

```csharp
Vector2Int? targetCell; Vector3 startWorldPos; Vector3 endWorldPos;
float moveT; float moveDuration; bool isMoving;
```

replaced with path-following state:

```csharp
List<Vector2Int> path;   int pathIndex;   Vector2Int finalTarget;   bool hasTarget;
Vector3 startWorldPos;    Vector3 endWorldPos;
float moveT;              float stepDuration;   bool isStepping;
```

`using System.Collections.Generic;` was added (file previously had only `using UnityEngine;`).

**Movement flow:**
- `MoveTo(target)` — stores `finalTarget`, sets `hasTarget`, calls `ComputePath(target)` (D-05a: path computed at move start, no straight-line lerp).
- `ComputePath(target)` — `path = Pathfinder.FindPath(currentCell, target)`, `pathIndex = 0`. Empty/null path → graceful stop + Polish `Debug.LogWarning("... brak ścieżki do ...")`, no throw (D-06/PATH-03). Otherwise `BeginStep()`.
- `BeginStep()` — lerp toward `path[pathIndex]` from `transform.position` (no teleport). Diagonal detected by `(next.x != gridX) && (next.y != gridY)`; `stepDuration = secondsPerCell * (diagonal ? 1.41421356f : 1f)` (sqrt2 — D-02).
- `Update()` — advances `moveT`; on arrival commits the occupancy swap (Unregister old → update gridX/gridY → Register new), `UpdateSortingOrder()`, advances `pathIndex`; ends path (`isStepping=false; hasTarget=false`) or `BeginStep()` for the next cell. Per-tick `UpdateSortingOrder()` mid-lerp preserved.
- `OnEnable() { OnGridChanged += HandleGridChanged; }` / `OnDisable() { OnGridChanged -= HandleGridChanged; }` (Pitfall 4 — symmetric, no leak).
- `HandleGridChanged()` — `if (!hasTarget) return; ComputePath(finalTarget);` — re-paths from the CURRENT logical cell to the remembered destination, never teleports (D-05/PATH-02).

`Awake()`, `Initialize()`, `UpdateSortingOrder()`, `OnDestroy()`, `secondsPerCell` SerializeField, and all `[Header]`/`[SerializeField]` declarations are byte-identical to Phase 1.

## Four Preserved Phase 1 Invariants

1. **Update-based lerp (NOT Coroutine)** — `moveT += Time.deltaTime / stepDuration` inside `Update()`; survives `Time.timeScale=0` and pauses on GameObject disable (Phase 6 hide / Phase 11 sleep rely on this).
2. **Per-tick `UpdateSortingOrder()` during the lerp** — cheap int set giving smooth iso depth as the unit crosses cells; called both mid-lerp and on arrival.
3. **`unitOccupancy` swap on cell arrival** — `UnregisterUnit(old) → gridX/gridY = arrived → RegisterUnit(new)` on each cell commit (UNIT-05 occupancy maintained every step, not just at the final destination).
4. **No teleport on (re-)path** — every `BeginStep()` sets `startWorldPos = transform.position`, so a mid-step re-path or re-target slides smoothly from wherever the unit currently is.

## sqrt(2) Diagonal Decision (D-02)

D-02 left the diagonal step duration to Claude's discretion (flat `secondsPerCell` vs `×√2`). Resolved to **`×√2`** (`secondsPerCell * 1.41421356f`): a diagonal cell-step covers √2× the world distance of an orthogonal step, so scaling its duration by √2 keeps apparent movement speed uniform across orthogonal and diagonal segments — no visible speed-up on diagonals. This matches the Pathfinder's integer cost model (ortho=10 / diag=14 ≈ 10√2).

## Removal of the Phase 1 Building-Block Guard

Phase 1 `MoveTo` had two early guards now intentionally removed:
- `if (target.x == gridX && target.y == gridY) return;` — now handled by `FindPath` returning an empty list (same graceful-stop path).
- `if (IsCellOccupied(target)) { LogWarning("cel zajęty przez budynek"); return; }` — removed because **D-07** allows an occupied cell as the goal (forward-compat for Phase 11 worker-to-workplace) and **D-06** provides the nearest-reachable fallback. Keeping the old guard would double-handle and re-introduce the Phase 1 limitation. The new no-path warning (`brak ścieżki do ...`) replaces it as the single graceful-failure signal.

## Verification

All plan acceptance-criteria greps pass against `Assets/Scripts/Units/Unit.cs`:

- `Pathfinder.FindPath(` → 1 match (line 85, inside `ComputePath`).
- `GridManager.OnGridChanged += HandleGridChanged` → 1 match (line 53, `OnEnable`); `GridManager.OnGridChanged -= HandleGridChanged` → 1 match (line 54, `OnDisable`). Symmetric — no static-event leak (Pitfall 4).
- `finalTarget` field present; `HandleGridChanged()` calls `ComputePath(finalTarget)` (line 114) — re-path to remembered destination, not next cell.
- `secondsPerCell * (diagonal ? 1.41421356f : 1f)` → 1 match (line 105) — sqrt2 diagonal (D-02/Pitfall 7).
- Polish no-path warning `brak ścieżki do` with `Debug.LogWarning` (line 93); `ComputePath` returns gracefully on empty path — no throw (PATH-03).
- **PATH-04 invariant:** `Pathfinder.FindPath` appears ONLY at line 85 (in `ComputePath`); `Update()` is lines 117–148 and contains no `FindPath` call. Pathfinding is event/MoveTo-triggered, never per-frame.

**Encoding:** file remains UTF-8 with no BOM (6489 bytes). Byte-level verification of the Polish warning line confirms `ś`=C5 9B, `ż`=C5 BC, `ó`=C3 B3, em-dash `—`=E2 80 94 — all correct multibyte UTF-8 (the only Polish chars in the file are in the added warning string).

**Compile gate (manual):** No test framework exists in this Unity project. The compile smoke test (open Unity Editor → recompile → Console clean) and the play-mode behavioral checks (PATH-01 route-around-building, corner-cut prevention, smooth re-target) are manual steps deferred to the Phase 2 verification checkpoint (Plan 02-06). The grep-verifiable + byte-level checks above serve as the automated gate. PATH-02 becomes fully observable once Plan 02-04 wires `BuildingSystem` to call `RaiseGridChanged()`.

## Deviations from Plan

None — plan executed exactly as written (the `<action>` STEP A–D were applied verbatim via targeted Edits to preserve the unchanged sections byte-identically and keep UTF-8).

**Out-of-scope discovery (logged, NOT fixed):** `git status` revealed pre-existing untracked Unity `.meta` files (e.g. `Assets/Scripts/Units/Unit.cs.meta`, sibling unit/event/UI metas) plus unrelated editor-session churn in `GameScene.unity` and a TMP font asset. These are NOT produced by this task (which modified one already-tracked file). Logged to `.planning/phases/02-pathfinding/deferred-items.md` for a future `chore` housekeeping commit; only `Assets/Scripts/Units/Unit.cs` was staged for this task's commit (scope boundary).

## Known Stubs

None. The Unit refactor is functionally complete: units follow Pathfinder routes, re-path on grid change, and stop gracefully with a Polish warning when no path exists. PATH-02's behavioral observability depends on Plan 02-04 supplying the `RaiseGridChanged()` emit call sites — that is a documented cross-plan sequencing dependency, not a stub in this file.

## Commits

- `9d0f9ce` — refactor(02-03): Unit follows Pathfinder route cell-by-cell + OnGridChanged re-path

## Self-Check: PASSED

- FOUND: `.planning/phases/02-pathfinding/02-03-SUMMARY.md`
- FOUND: `Assets/Scripts/Units/Unit.cs`
- FOUND commit: `9d0f9ce`
