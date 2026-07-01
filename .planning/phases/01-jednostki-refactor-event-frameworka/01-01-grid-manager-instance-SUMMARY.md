---
phase: 01-jednostki-refactor-event-frameworka
plan: 01
subsystem: infra
tags: [unity, singleton, grid, monobehaviour, csharp]

# Dependency graph
requires:
  - phase: baseline
    provides: Istniejący GridManager z bool[,] occupiedCells i izometryczną konwersją 2:1
provides:
  - "GridManager.Instance — static singleton accessor matching GameEventSystem pattern"
  - "Dictionary<Vector2Int, Unit> unitOccupancy — odseparowany od building occupiedCells"
  - "4 helper methods: RegisterUnit / UnregisterUnit / IsCellOccupiedByUnit / GetUnitAt"
  - "Tymczasowa placeholder klasa Unit (internal abstract) — usuwana w Plan 03 Task 3.4"
affects: [01-02-event-strategy-refactor, 01-03-unit-system, 01-04-production-callsite-typed, 01-05-debug-spawn-ui, all-wave-1-plus-plans]

# Tech tracking
tech-stack:
  added: [System.Collections.Generic.Dictionary]
  patterns:
    - "Singleton scene-local (Instance == null pattern, no DontDestroyOnLoad)"
    - "Forward declaration placeholder for cross-plan compile dependencies"

key-files:
  created: []
  modified:
    - "Assets/Scripts/Grid/GridManager.cs"

key-decisions:
  - "Singleton pattern mirrors GameEventSystem.cs (scene-local, no DontDestroyOnLoad)"
  - "Awake() set Instance, Start() unchanged — preserves init order (occupiedCells alloc, grid drawing, camera bounds)"
  - "Unit forward declaration as `internal abstract` (Plan 03 will overwrite to `public abstract`)"
  - "unitOccupancy is Dictionary<Vector2Int, Unit> not bool[,] — supports O(1) GetUnitAt lookup for combat targeting"
  - "RegisterUnit overwrite policy: warn but allow (Polish log message); prevents silent corruption while not blocking"

patterns-established:
  - "Singleton bootstrap: public static T Instance { get; private set; } + Awake null-check (matches existing managers)"
  - "Cross-plan placeholder convention: forward-declared classes outside the main class with deletion marker comment pointing at the future plan"

requirements-completed: [UNIT-05]

# Metrics
duration: 1.1min
completed: 2026-05-28
---

# Phase 01 Plan 01: GridManager.Instance + Unit Occupancy Tracking Summary

**Static `GridManager.Instance` accessor + `Dictionary<Vector2Int, Unit>` unit-occupancy tracking with 4 helper methods, enabling clean singleton access from all wave 1+ code without `FindFirstObjectByType` lookups.**

## Performance

- **Duration:** 1.1 min
- **Started:** 2026-05-28T21:27:53Z
- **Completed:** 2026-05-28T21:29:02Z
- **Tasks:** 1
- **Files modified:** 1

## Accomplishments

- `GridManager.Instance` static accessor added (matches `GameEventSystem.Instance` pattern exactly)
- `Awake()` lifecycle added before `Start()` — singleton registration happens early without disturbing existing init order (occupiedCells allocation, isometric grid drawing, camera bounds setup all stay in `Start()`)
- `Dictionary<Vector2Int, Unit> unitOccupancy` field added — separates unit-occupancy from existing building `occupiedCells` (UNIT-05 enabled)
- 4 helper methods added: `RegisterUnit(Unit, Vector2Int)`, `UnregisterUnit(Vector2Int)`, `IsCellOccupiedByUnit(Vector2Int)`, `GetUnitAt(Vector2Int)` — full API surface for wave 1+ Unit/UnitSpawner/RaidButton code
- Forward-declared `internal abstract class Unit : MonoBehaviour { }` placeholder at end of file — allows `Dictionary<Vector2Int, Unit>` to compile before Plan 03 lands the real `Assets/Scripts/Units/Unit.cs`
- All existing public surface preserved unchanged: `IsCellOccupied(int,int)`, `SetCellOccupied`, `AreCellsOccupied`, `SetCellsOccupied`, `WorldToGrid`, `GridToWorld`, `ScreenToGrid`, `GetCellSize`, `GetGridWidth`, `GetGridHeight`, `Start()`, `DrawIsometricGrid()`, `DrawDiamond()`, `CreateLine()` — byte-identical bodies
- `Start()` still calls `occupiedCells = new bool[gridWidth, gridHeight];` first (init order preserved)

## Task Commits

Each task was committed atomically:

1. **Task 1.1: Add static Instance + Awake + unit occupancy + 4 helper methods** — `48778de` (feat)

**Plan metadata:** `c58a156` (docs: complete grid-manager-instance plan — SUMMARY.md + STATE.md + ROADMAP.md + REQUIREMENTS.md + config.json)

## Files Created/Modified

- `Assets/Scripts/Grid/GridManager.cs` — Added `Instance` static field, `Awake()` lifecycle, `unitOccupancy` Dictionary, 4 helper methods, and forward-declared `Unit` placeholder at bottom of file

## Decisions Made

- **Singleton style: scene-local, no DontDestroyOnLoad** — matches `GameEventSystem` pattern. GridManager lives in `GameScene`, not persisted across scene loads (consistent with existing project convention).
- **Awake() vs Start() split** — `Awake()` only sets `Instance` (so any other `Awake()` in scene can already call `GridManager.Instance`). `Start()` keeps all existing init (occupiedCells alloc, grid drawing, camera bounds) — guarantees no regression in init order.
- **Forward declaration placeholder for `Unit`** — chosen over alternatives (deferring this plan until Plan 03; using `object` in the Dictionary; using a generic constraint). Rationale: Wave 0 must commit standalone so Wave 1 (parallel plans 02 + 03) can begin. The placeholder is marked `internal abstract` (deliberately not part of public API) and explicitly commented with the deletion plan reference (Plan 03 Task 3.4).
- **RegisterUnit overwrite policy** — `LogWarning` but allow overwrite (rather than throwing or refusing). Reason: defensive — if a unit teleports or two units race to register the same cell, we want a visible warning in console (Polish message for consistency with GameLog conventions) without crashing the scene.
- **Dictionary<Vector2Int, Unit> vs bool[,] + lookup** — Dictionary gives O(1) `GetUnitAt(cell)` directly (needed for combat targeting in Phase 3). A `bool[,]` would require a separate lookup structure anyway.

## Deviations from Plan

None - plan executed exactly as written.

The plan's instructions for Task 1.1 were followed byte-for-byte:
1. `using System.Collections.Generic;` added at top (line 2)
2. `public static GridManager Instance { get; private set; }` added right after class opening brace (line 6)
3. `void Awake()` added before existing `void Start()` (lines 19-25)
4. `private Dictionary<Vector2Int, Unit> unitOccupancy = ...` added below `private bool[,] occupiedCells;` (line 17)
5. 4 helper methods added at end of GridManager class (lines 190-212)
6. `internal abstract class Unit : MonoBehaviour { }` placeholder added OUTSIDE the GridManager class, after the closing brace (line 218), with deletion marker comment pointing at "Plan 03 Task 3.4 — real Unit class lives in Assets/Scripts/Units/Unit.cs"

No bug fixes, no missing critical functionality, no blocking issues, no architectural changes. The existing GridManager was clean and the task was a pure additive extension.

## Issues Encountered

None.

## Manual Verification (deferred)

The plan acceptance criteria include a play-mode smoke test in Unity Editor that cannot be executed by the agent (Unity Editor not available in this environment). This was understood from the start — the project explicitly opted for manual testing (CLAUDE.md: "manual play-mode testing only", "No automated tests in project — acceptance criteria are met via grep-verifiable code conditions and inspector visibility").

All **grep-verifiable** acceptance criteria PASS (verified at execution time):

- `public static GridManager Instance` → 1 match (line 6) ✓
- `void Awake()` → 1 match (line 19, before Start at line 28) ✓
- `using System.Collections.Generic` → 1 match (line 2) ✓
- `Dictionary<Vector2Int, Unit> unitOccupancy` → 1 match (line 17) ✓
- `public void RegisterUnit` → 1 match (line 192) ✓
- `public void UnregisterUnit` → 1 match (line 199) ✓
- `public bool IsCellOccupiedByUnit` → 1 match (line 204) ✓
- `public Unit GetUnitAt` → 1 match (line 209) ✓
- `internal abstract class Unit : MonoBehaviour` → 1 match (line 218) ✓
- Original methods all present: `IsCellOccupied(int,int)` (95), `SetCellOccupied` (102), `GridToWorld` (151), `WorldToGrid` (136), `ScreenToGrid` (161), `GetGridWidth` (180), `GetGridHeight` (185), `GetCellSize` (175) ✓
- Original `occupiedCells = new bool[gridWidth, gridHeight];` preserved at line 29 ✓

**Deferred to user (Filip / Piotr):** Open Unity Editor → load GameScene → Press Play → confirm Console clean → press "Wywołaj suszę" → confirm "SUSZA rozpoczęta!" log appears and after 120s "Susza zakończona!" log appears. This is the manual smoke test from acceptance criteria.

## User Setup Required

None - no external service configuration required. Existing GridManager is extended in-place; no new GameObjects, no Inspector wiring needed for the Instance/Dictionary changes (the singleton field assignment happens automatically in Awake).

## Next Phase Readiness

**Wave 0 complete.** Wave 1 plans can now begin in parallel:

- **Plan 01-02 (Event Strategy Refactor)** — refactors `GameEventSystem` internals. Does NOT touch GridManager, so no conflict with this plan.
- **Plan 01-03 (Unit System)** — creates `Assets/Scripts/Units/Unit.cs` with the real public abstract `Unit` class. Plan 03 Task 3.4 will DELETE the placeholder `internal abstract class Unit : MonoBehaviour { }` at line 218 of GridManager.cs when it lands the real `Unit.cs`. The `Dictionary<Vector2Int, Unit>` field will then bind to the real class without any GridManager edit.
- All `GridManager.Instance.{GridToWorld, WorldToGrid, IsCellOccupied, RegisterUnit, UnregisterUnit, IsCellOccupiedByUnit, GetUnitAt}` calls from Wave 1+ code now have a clean compile-time-resolved singleton path — no `FindFirstObjectByType<GridManager>()` in hot paths.

**Note for Plan 03 Task 3.4 author:** When creating `Assets/Scripts/Units/Unit.cs`, also delete lines 215-218 of `Assets/Scripts/Grid/GridManager.cs` (the placeholder block at the bottom of the file). The placeholder is marked `internal` so it's not part of the public API; the real `Unit` class will be `public abstract` in its own file.

## Self-Check: PASSED

- File `Assets/Scripts/Grid/GridManager.cs` exists and contains all required additions (verified by grep at execution time)
- Commit `48778de` exists in git log (verified at commit time)
- All 10 grep acceptance criteria pass (listed above)
- All original public surface preserved (verified by grep enumeration)

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Completed: 2026-05-28*
