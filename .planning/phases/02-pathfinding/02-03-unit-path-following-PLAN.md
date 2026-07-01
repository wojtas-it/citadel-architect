---
phase: 02-pathfinding
plan: 03
type: execute
wave: 2
depends_on: ["02-01", "02-02"]
files_modified:
  - Assets/Scripts/Units/Unit.cs
autonomous: true
requirements: [PATH-01, PATH-02, PATH-03, PATH-04]
requirements_addressed: [PATH-01, PATH-02, PATH-03, PATH-04]

must_haves:
  truths:
    - "A unit told to MoveTo a cell walks a Pathfinder-computed route cell-by-cell, smoothly, avoiding buildings"
    - "When the grid changes mid-move, the unit re-paths from its current position to its remembered final target without teleporting"
    - "When no path exists, the unit walks to the nearest reachable cell, stops, and logs a Polish warning — no hang, no exception"
    - "Diagonal steps take secondsPerCell x sqrt(2) so apparent speed is uniform"
  artifacts:
    - path: "Assets/Scripts/Units/Unit.cs"
      provides: "Path-following MoveTo/Update + OnGridChanged re-path subscription"
      contains: "Pathfinder.FindPath"
      min_lines: 120
  key_links:
    - from: "Unit.MoveTo / Unit.ComputePath"
      to: "Pathfinder.FindPath"
      via: "path computation at move start (D-05a)"
      pattern: "Pathfinder\\.FindPath\\("
    - from: "Unit.OnEnable / Unit.OnDisable"
      to: "GridManager.OnGridChanged"
      via: "+= HandleGridChanged / -= HandleGridChanged (no static-event leak — Pitfall 4)"
      pattern: "GridManager\\.OnGridChanged \\+= HandleGridChanged"
    - from: "Unit.Update"
      to: "(must NOT call Pathfinder.FindPath)"
      via: "PATH-04 invariant — pathfinding only on demand, never per-frame"
      pattern: "FindPath"
---

<objective>
Refactor `Unit.cs` from Phase 1's single straight-line lerp to **cell-by-cell path following** using
`Pathfinder.FindPath` (Plan 02-01). This is the KEY integration task — it makes PATH-01/02/03 observable in
play-mode and must preserve every Phase 1 movement invariant.

Purpose: PATH-01 (units route around buildings), PATH-02 (re-path on grid change via `OnGridChanged`),
PATH-03 (graceful no-path with Polish warning), PATH-04 (NO `FindPath` inside `Update()`).
Output: rewritten movement section of `Assets/Scripts/Units/Unit.cs` (UTF-8 — confirmed Phase 1 output).

PHASE 1 INVARIANTS THAT MUST SURVIVE (STATE.md Plan 01-03 decisions — do NOT regress):
1. Update-based lerp (NOT Coroutine) — survives `Time.timeScale=0`, pauses on GameObject disable (future
   Phase 6 hide / Phase 11 sleep rely on this).
2. Per-tick `UpdateSortingOrder()` during the lerp (cheap int set — smooth iso depth).
3. `unitOccupancy` swap on cell arrival: `UnregisterUnit(old)` -> update `gridX/gridY` -> `RegisterUnit(new)`.
4. No teleport on re-target: lerp starts from `transform.position`, not a cached cell center (Pitfall 3).
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/PROJECT.md
@.planning/STATE.md
@.planning/phases/02-pathfinding/02-RESEARCH.md
@.planning/phases/02-pathfinding/02-CONTEXT.md

<interfaces>
<!-- Contracts this refactor binds to (from Plan 02-01 and Plan 02-02, both Wave 1). -->

Pathfinder (Assets/Scripts/Pathfinding/Pathfinder.cs — Plan 02-01):
  public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal);
  // Returns cells to MOVE THROUGH: start-EXCLUSIVE, goal-INCLUSIVE. path[0] = first cell to step into.
  // start == goal (or fully blocked at start) => EMPTY list. goal OOB => EMPTY list.
  // Unreachable goal => path to NEAREST-reachable cell (never null, never throws).

GridManager (Assets/Scripts/Grid/GridManager.cs — event added in Plan 02-02):
  public static event Action OnGridChanged;     // subscribe in OnEnable, unsubscribe in OnDisable
  public Vector3 GridToWorld(int x, int y);     // RENDER positioning only
  public void RegisterUnit(Unit u, Vector2Int cell);
  public void UnregisterUnit(Vector2Int cell);
  public int  GetGridWidth(); public int GetGridHeight();

Unit.cs CURRENT Phase 1 state to REPLACE (verified, L27-33):
  Vector2Int? targetCell;  Vector3 startWorldPos;  Vector3 endWorldPos;
  float moveT;  float moveDuration;  bool isMoving;
  // MoveTo (L68-89): single straight lerp, blocks if target IsCellOccupied, scales by Vector2Int.Distance.
  // Update (L91-114): single lerp, on moveT>=1 commits occupancy swap + UpdateSortingOrder.
  // UpdateSortingOrder (L120-126) and OnDestroy unregister (L128-132) — PRESERVE both unchanged.
  // secondsPerCell = 1.2f [SerializeField] (L22) — PRESERVE.
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Replace single-lerp movement fields with path-following state + add OnGridChanged subscription</name>
  <files>Assets/Scripts/Units/Unit.cs</files>

  <read_first>
    - Assets/Scripts/Units/Unit.cs (full file — L1-133, UTF-8; the movement section L27-114 is what changes)
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Code Examples → Unit.cs refactor (path-following...)" (lines 349-441 — the verbatim target) + §"Common Pitfalls" Pitfalls 3,4,5,7
    - .planning/STATE.md §"Phase 1 — Decisions from execution (Plan 01-03, Wave 1)" (the four invariants above)
  </read_first>

  <action>
Edit `Assets/Scripts/Units/Unit.cs` (UTF-8 — use the Edit tool; the file has Polish chars only in the warning
string, which you are ADDING as proper UTF-8). Replace the Phase 1 movement state + `MoveTo` + `Update` with
the path-following design from RESEARCH §"Code Examples → Unit.cs refactor". Keep `UpdateSortingOrder()`,
`OnDestroy()`, `Awake()`, `Initialize()`, `secondsPerCell`, and all SerializeField headers UNCHANGED.

STEP A — replace the movement state fields. Remove the Phase 1 block (currently L27-33):
```csharp
    // === Movement state (Update-based lerp — D-02) ===
    Vector2Int? targetCell;
    Vector3 startWorldPos;
    Vector3 endWorldPos;
    float moveT;        // 0..1
    float moveDuration; // total seconds for current move = secondsPerCell * cellDistance (D-01: 0.6s PER cell)
    bool isMoving;
```
with the path-following fields:
```csharp
    // === Path-following movement state (Phase 2 — replaces Phase 1 single-lerp) ===
    List<Vector2Int> path;       // remaining cells to walk (start-exclusive, goal-inclusive)
    int pathIndex;               // index into 'path' currently lerping toward
    Vector2Int finalTarget;      // D-05: remembered destination for re-path on grid change
    bool hasTarget;              // any active movement order?

    Vector3 startWorldPos;
    Vector3 endWorldPos;
    float moveT;                 // 0..1 within current cell step
    float stepDuration;          // seconds for current step (ortho vs diagonal — Pitfall 7)
    bool isStepping;             // currently lerping between two cells?
```
Add `using System.Collections.Generic;` at the top (the file currently only has `using UnityEngine;`).

STEP B — add OnEnable/OnDisable for the static-event subscription (Pitfall 4 — prevents leak/NRE on destroyed
units). Place them near `Awake()`:
```csharp
    void OnEnable()  { GridManager.OnGridChanged += HandleGridChanged; }
    void OnDisable() { GridManager.OnGridChanged -= HandleGridChanged; }
```

STEP C — replace `MoveTo` (L68-89) with the path-computing version + helpers:
```csharp
    /// <summary>
    /// Begin path-following toward target. Computes a Pathfinder route from the current cell (D-05a),
    /// remembers finalTarget for re-path (D-05). No straight-line lerp (Phase 1 behavior removed).
    /// </summary>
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
            // D-06 / PATH-03: no path (or already at nearest reachable). Stop gracefully — never throw.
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
        startWorldPos = transform.position;                       // smooth from wherever we are (Pitfall 3)
        endWorldPos   = GridManager.Instance.GridToWorld(next.x, next.y);
        bool diagonal = (next.x != gridX) && (next.y != gridY);   // Pitfall 7
        stepDuration  = Mathf.Max(0.0001f, secondsPerCell * (diagonal ? 1.41421356f : 1f));
        moveT = 0f;
        isStepping = true;
    }

    void HandleGridChanged()
    {
        // D-05 / PATH-02: recompute from current logical cell to remembered finalTarget. No teleport.
        if (!hasTarget) return;
        ComputePath(finalTarget);
    }
```

STEP D — replace `Update` (L91-114) with the per-step version (preserves occupancy swap + per-tick sorting):
```csharp
    void Update()
    {
        if (!isStepping) return;

        moveT += Time.deltaTime / stepDuration;
        if (moveT >= 1f)
        {
            // Arrived at path[pathIndex] — commit logical cell + occupancy swap (Phase 1 invariant)
            transform.position = endWorldPos;
            Vector2Int arrived = path[pathIndex];
            GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
            gridX = arrived.x; gridY = arrived.y;
            GridManager.Instance.RegisterUnit(this, new Vector2Int(gridX, gridY));
            UpdateSortingOrder();

            pathIndex++;
            if (pathIndex >= path.Count)
            {
                isStepping = false;   // reached end of path (final target OR nearest-reachable)
                hasTarget  = false;
            }
            else
            {
                BeginStep();          // next cell
            }
        }
        else
        {
            transform.position = Vector3.Lerp(startWorldPos, endWorldPos, moveT);
            UpdateSortingOrder();     // per-tick depth (Phase 1 decision — cheap int set)
        }
    }
```

Constraints / gotchas:
- The Phase 1 `if (target.x == gridX && target.y == gridY) return;` early-out is now handled by `FindPath`
  returning an empty list — do NOT re-add it (would double-handle).
- The Phase 1 "block if target IsCellOccupied" guard is REMOVED — D-07 allows occupied targets and the
  Pathfinder + D-06 fallback handle unreachable targets gracefully. Do NOT keep the old building-block guard.
- DO NOT call `Pathfinder.FindPath` anywhere inside `Update()` (PATH-04 invariant — only in MoveTo /
  ComputePath / HandleGridChanged). This is a hard acceptance check.
- DO NOT convert to a Coroutine (RESEARCH anti-pattern; STATE.md Plan 01-03 chose Update-based deliberately).
- Keep `UpdateSortingOrder()`, `OnDestroy()` (unregister), `Awake()`, `Initialize()` byte-identical.
- The Polish warning string must be UTF-8 (`ś`, `ż`, `ó` correct) — the Write/Edit tool emits UTF-8 by default.
  </action>

  <verify>
    <automated>MISSING — no test framework (manual play-mode only). Grep-verifiable substitute: in Assets/Scripts/Units/Unit.cs — Grep `Pathfinder\.FindPath\(` returns &gt;=1 match (in ComputePath); Grep `GridManager\.OnGridChanged \+= HandleGridChanged` and `GridManager\.OnGridChanged -= HandleGridChanged` each return 1 match; Grep `secondsPerCell \* \(diagonal \? 1\.41421356f : 1f\)` returns 1 match (sqrt2 diagonal — Pitfall 7); Grep `brak ścieżki do` returns 1 match (Polish no-path warning). PATH-04 invariant grep: confirm `FindPath` does NOT appear inside the `Update()` method body (it appears only in ComputePath). Compile gate: Unity Console clean.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `Unit.cs` contains `Pathfinder.FindPath(` (path computed at move start — D-05a).
    - Grep-verifiable: `Unit.cs` contains BOTH `GridManager.OnGridChanged += HandleGridChanged` (in OnEnable) and `GridManager.OnGridChanged -= HandleGridChanged` (in OnDisable) — no static-event leak (Pitfall 4).
    - Grep-verifiable: `Unit.cs` contains a `finalTarget` field and `HandleGridChanged()` calls `ComputePath(finalTarget)` (re-path to remembered destination, not next cell).
    - Grep-verifiable: `Unit.cs` contains the sqrt(2) diagonal scaling `secondsPerCell * (diagonal ? 1.41421356f : 1f)` (Pitfall 7, D-02 discretion → sqrt2).
    - Grep-verifiable: `Unit.cs` contains the Polish no-path warning `brak ścieżki do` and `Debug.LogWarning` (PATH-03), and `ComputePath` does NOT throw on empty path.
    - Grep-verifiable (PATH-04 invariant): `FindPath` appears ONLY in `ComputePath` — confirm it does not appear inside the `Update()` method.
    - Manual play-mode (PATH-01): Press Play, place Cytadela, place a building between a spawned unit and a target cell, MoveTo across it (e.g. via the raid button after Plan 02-04, or hot-key spawn + manual move) → unit visibly routes AROUND the building, never through it. Corner test: two buildings touching at a corner → unit does NOT slip diagonally through the gap.
    - Manual play-mode (smoke): no Console errors at scene load; existing units still register occupancy on arrival.
  </acceptance_criteria>

  <done>
`Unit.MoveTo` computes a Pathfinder route and follows it cell-by-cell with per-step lerp; diagonal steps take
secondsPerCell*sqrt(2); the unit re-paths on `OnGridChanged` from its current cell to `finalTarget` without
teleporting; no path → walks to nearest reachable + Polish `Debug.LogWarning`, no throw; subscription is added
in OnEnable and removed in OnDisable; `FindPath` is never called in `Update()`; all four Phase 1 invariants
(Update-lerp, per-tick sorting, occupancy swap, no-teleport-on-retarget) are preserved; the file compiles.
  </done>
</task>

</tasks>

<verification>
- `Unit.cs` compiles; units follow Pathfinder routes around buildings (PATH-01 observable).
- Re-path subscription present and symmetric (OnEnable/OnDisable) — no leak.
- No-path path logs Polish warning and stops; never throws (PATH-03).
- No `FindPath` in `Update()` (PATH-04 invariant).
- Phase 1 invariants preserved (Update-lerp, per-tick sorting, occupancy swap, smooth re-target).
</verification>

<success_criteria>
PATH-01 (route around buildings) and PATH-03 (graceful no-path) are observable in play-mode. PATH-02 is wired
on the Unit side (subscription + re-path handler); it becomes fully observable once Plan 02-04 makes
`BuildingSystem` call `RaiseGridChanged()`. PATH-04 invariant (no per-frame pathfinding) is enforced.
</success_criteria>

<output>
After completion, create `.planning/phases/02-pathfinding/02-03-SUMMARY.md` documenting the field replacement
(old single-lerp → path-following), the four preserved Phase 1 invariants, the sqrt(2) diagonal decision, the
removal of the Phase 1 building-block guard (now D-07/D-06 handled), and any deviation.
</output>
