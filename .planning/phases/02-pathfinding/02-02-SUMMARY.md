---
phase: 02-pathfinding
plan: 02
subsystem: pathfinding
tags: [grid, event, repath, PATH-02]
requirements: [PATH-02]
dependency_graph:
  requires: []
  provides:
    - "GridManager.OnGridChanged (static event Action) — re-path notification primitive"
    - "GridManager.RaiseGridChanged() — static null-safe emitter"
  affects:
    - "Plan 02-03 (Unit subscribes to OnGridChanged to re-path)"
    - "Plan 02-04 (BuildingSystem calls RaiseGridChanged() after SetCellsOccupied)"
tech_stack:
  added: []
  patterns:
    - "Static C# event (RESEARCH Pattern 4) — one grid, subscribe without a GridManager reference, zero per-frame cost"
    - "Null-conditional invocation (?.Invoke()) — no NRE with zero subscribers"
key_files:
  created: []
  modified:
    - "Assets/Scripts/Grid/GridManager.cs (added using System; + OnGridChanged event + RaiseGridChanged emitter)"
decisions:
  - "Static event over instance event — units must subscribe without holding a GridManager reference (RESEARCH Pattern 4)"
  - "Event over polled dirty-flag — polling adds per-frame work for every unit; event fires only on rare discrete player actions (build/remove)"
  - "Emitter is static + null-conditional ?.Invoke() — null-safe when there are zero subscribers"
metrics:
  duration: "0.7 min"
  tasks: 1
  files_created: 0
  files_modified: 1
  completed: "2026-05-29"
---

# Phase 2 Plan 02-02: GridManager OnGridChanged Event Summary

Added the PATH-02 re-path notification primitive to `GridManager`: a `public static event Action OnGridChanged` plus a static null-safe emitter `public static void RaiseGridChanged() => OnGridChanged?.Invoke();`. Purely additive — introduces no behavior change on its own; the emit call sites (BuildingSystem) come in Plan 02-04 and the `Unit` subscription comes in Plan 02-03.

## What Was Built

- **`using System;`** added to the top using block (required for `Action`).
- **`public static event Action OnGridChanged`** — the re-path notification primitive. Static so units can subscribe without a `GridManager` reference; fires only on rare discrete player actions (building placed/removed), so zero per-frame cost.
- **`public static void RaiseGridChanged() => OnGridChanged?.Invoke();`** — static null-safe emitter. The `?.Invoke()` null-conditional guarantees no NullReferenceException when there are zero subscribers.

Both members were placed immediately after the `Instance` property so they sit with the other static surface.

## Event Signature (contract other plans bind to)

```csharp
public static event Action OnGridChanged;
public static void RaiseGridChanged() => OnGridChanged?.Invoke();
```

- **Plan 02-03** subscribes `Unit` to `OnGridChanged` to trigger a re-path mid-move.
- **Plan 02-04** wires `BuildingSystem` (PlaceBuilding / RemoveBuilding / PlaceCitadel) to call `GridManager.RaiseGridChanged()` immediately AFTER `SetCellsOccupied(...)` so subscribers see fresh occupancy state (RESEARCH Pitfall 6 — emit AFTER state update). No emit call exists in this plan.

## Verification

All plan acceptance-criteria greps pass (each exactly 1 match in `Assets/Scripts/Grid/GridManager.cs`):

- `public static event Action OnGridChanged` → 1 match
- `public static void RaiseGridChanged() => OnGridChanged?.Invoke();` → 1 match
- `^using System;$` → 1 match
- `RaiseGridChanged()` → exactly 1 occurrence (the emitter definition; NO call site inside GridManager — correct, call sites belong to Plan 02-04)

Existing API confirmed byte-intact (grep): `IsCellOccupied` (L102), `SetCellsOccupied` (L130), `GridToWorld` (L158), `GetGridWidth` (L187), `GetGridHeight` (L192), `RegisterUnit` (L199), `UnregisterUnit` (L206), `IsCellOccupiedByUnit` (L211), `GetUnitAt` (L216), `unitOccupancy` dict (L24). None changed.

Encoding preserved: file remains UTF-8, no BOM (length 6313 → 6690 bytes, +377 for the two ASCII additions; Polish multibyte sequences in comments/strings, e.g. `ż` = 0xC5 0xBC, intact). The touched lines are pure ASCII so the Edit tool left the rest of the file's bytes unchanged.

**Compile gate (manual):** No test framework exists in this Unity project — the compile smoke test (open Unity Editor → recompile → Console clean) is a manual play-mode step, deferred to the Phase 2 verification checkpoint (Plan 02-06). The grep-verifiable substitutes above serve as the automated gate.

## Deviations from Plan

None - plan executed exactly as written.

## Known Stubs

None. This plan is intentionally a standalone primitive: the event has no subscribers and the emitter has no call sites YET, by design. This is NOT a stub — it is the contract that Plan 02-03 (subscriber) and Plan 02-04 (emitter call sites) bind to. PATH-02 is not yet behaviorally observable until those two plans land; that sequencing is explicit in the plan's `<objective>` and `<success_criteria>`.

## Commits

- `e243a7f` — feat(02-02): add GridManager.OnGridChanged static event + RaiseGridChanged emitter

## Self-Check: PASSED

- FOUND: `.planning/phases/02-pathfinding/02-02-SUMMARY.md`
- FOUND: `Assets/Scripts/Grid/GridManager.cs`
- FOUND commit: `e243a7f`
