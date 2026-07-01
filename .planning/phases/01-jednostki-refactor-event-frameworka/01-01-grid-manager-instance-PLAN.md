---
phase: 01-jednostki-refactor-event-frameworka
plan: 01
type: execute
wave: 0
depends_on: []
files_modified:
  - Assets/Scripts/Grid/GridManager.cs
autonomous: true
requirements:
  - UNIT-05
requirements_addressed:
  - UNIT-05
must_haves:
  truths:
    - "Any code can call GridManager.Instance.GridToWorld(x,y) without FindFirstObjectByType"
    - "Existing GridManager.Start() behavior unchanged (grid lines still draw, camera bounds still set)"
    - "GridManager has methods to track unit-occupied cells separately from building-occupied cells"
  artifacts:
    - path: "Assets/Scripts/Grid/GridManager.cs"
      provides: "Static Instance accessor + unit occupancy dictionary + 4 unit-tracking methods"
      contains: "public static GridManager Instance"
  key_links:
    - from: "GridManager.Awake()"
      to: "Instance static field"
      via: "Null-check assignment matching existing singleton pattern (GameEventSystem.cs:17-23)"
      pattern: "Instance == null.*Instance = this"
    - from: "Any future Unit code"
      to: "GridManager"
      via: "GridManager.Instance.{GridToWorld,WorldToGrid,IsCellOccupied,RegisterUnit,UnregisterUnit,IsCellOccupiedByUnit,GetUnitAt}"
      pattern: "GridManager\\.Instance\\."
---

<objective>
Wave 0 prerequisite: Add `public static GridManager Instance` to GridManager + register/unregister/query methods for unit grid occupancy (separate Dictionary from existing building `occupiedCells`). ALL OTHER WAVES depend on this — without `GridManager.Instance` the Unit/UnitSpawner/RaidButton code requires fragile `FindFirstObjectByType<GridManager>()` calls in hot paths.

Purpose: Enable clean singleton access across new code (matches existing pattern used by `GameEventSystem.Instance`, `GameClock.Instance`, `GameManager.Instance`, `PopulationManager.Instance`, `ResourceManager.Instance`). Add unit-occupancy tracking distinct from building cells (UNIT-05).

Output: GridManager.cs with new static `Instance` field, new Awake() lifecycle, new `unitOccupancy` Dictionary, and 4 helper methods (RegisterUnit / UnregisterUnit / IsCellOccupiedByUnit / GetUnitAt).
</objective>

<execution_context>
- Project conventions: CLAUDE.md (Polish-in-UI / English-in-code, manual play-mode testing only, singleton pattern preserved)
- All wave 1+ plans require this be done first
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@Assets/Scripts/Grid/GridManager.cs

<interfaces>
<!-- Existing GridManager.cs surface (must be preserved unchanged): -->
- private fields: gridWidth=50, gridHeight=50, cellSize=1f, drawIsometricGrid=true, occupiedCells[,]
- Start(): builds occupiedCells array, draws iso grid, sets camera bounds
- public IsCellOccupied(int x, int y) → bool       // checks building-occupied + out-of-bounds
- public SetCellOccupied(int x, int y, bool occupied)
- public AreCellsOccupied(int startX, int startY, Vector2Int size)
- public SetCellsOccupied(int startX, int startY, Vector2Int size, bool occupied)
- public WorldToGrid(Vector3 worldPos) → Vector2Int
- public GridToWorld(int x, int y) → Vector3       // iso 2:1 conversion
- public ScreenToGrid(Vector3 screenPosition) → Vector2Int
- public GetCellSize() / GetGridWidth() / GetGridHeight()

<!-- Reference singleton pattern from GameEventSystem.cs:6 + :17-23: -->
public static GameEventSystem Instance { get; private set; }
void Awake() {
    if (Instance == null) Instance = this;
    else Destroy(gameObject);
}
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 1.1: Add static Instance + Awake to GridManager + unit occupancy dictionary + 4 helper methods</name>
  <files>Assets/Scripts/Grid/GridManager.cs</files>
  <read_first>
    - Assets/Scripts/Grid/GridManager.cs (FULL — current state; you are extending it without breaking existing API)
    - Assets/Scripts/Events/GameEventSystem.cs (lines 6, 17-23 — reference singleton pattern to mirror EXACTLY)
    - Assets/Scripts/Core/GameClock.cs IF it exists (alternate singleton reference); otherwise skip
  </read_first>
  <action>
    Open `Assets/Scripts/Grid/GridManager.cs`. Make EXACTLY these changes, nothing else:

    1) **Add `using System.Collections.Generic;`** at the top of the file (alongside existing `using UnityEngine;`).

    2) **Add static Instance field** immediately after the class opening brace, before the existing `[Header("Grid Settings")]` block:
    ```csharp
    public static GridManager Instance { get; private set; }
    ```

    3) **Add Awake() method** BEFORE the existing `void Start()` method. Mirror EXACTLY the GameEventSystem pattern (lines 17-23):
    ```csharp
    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    ```
    DO NOT touch the existing `Start()` method — it stays unchanged (occupiedCells init, DrawIsometricGrid, camera bounds setup all remain in Start, NOT moved to Awake).

    4) **Add unit-occupancy field** below the existing `private bool[,] occupiedCells;` line:
    ```csharp
    private Dictionary<Vector2Int, Unit> unitOccupancy = new Dictionary<Vector2Int, Unit>();
    ```
    NOTE: This references `Unit` which does not yet exist in the codebase (created in Plan 03). C# compiler will block this until Unit.cs exists. To avoid blocking the wave-0 commit:
    - **Use forward reference**: declare the field as `Dictionary<Vector2Int, Unit>` AND add a placeholder forward declaration at the END of GridManager.cs (after the closing class brace, OUTSIDE the GridManager class):
    ```csharp
    // Forward declaration so GridManager compiles before Plan 03 lands the real Unit class.
    // Will be REPLACED by full implementation in Plan 03 (Assets/Scripts/Units/Unit.cs).
    // Marked `internal` so it's not part of the public API; Plan 03 will overwrite to `public abstract`.
    internal abstract class Unit : MonoBehaviour { }
    ```
    Plan 03 will DELETE this placeholder block when it creates the real `Assets/Scripts/Units/Unit.cs`.

    5) **Add 4 helper methods** at the END of the GridManager class (after `GetGridHeight()`, BEFORE the closing brace):
    ```csharp
    // === Unit occupancy tracking (UNIT-05) — separate from building occupiedCells ===

    public void RegisterUnit(Unit u, Vector2Int cell)
    {
        if (unitOccupancy.ContainsKey(cell))
            Debug.LogWarning($"Komórka ({cell.x},{cell.y}) już zajęta przez jednostkę — nadpisuję");
        unitOccupancy[cell] = u;
    }

    public void UnregisterUnit(Vector2Int cell)
    {
        unitOccupancy.Remove(cell);
    }

    public bool IsCellOccupiedByUnit(Vector2Int cell)
    {
        return unitOccupancy.ContainsKey(cell);
    }

    public Unit GetUnitAt(Vector2Int cell)
    {
        return unitOccupancy.TryGetValue(cell, out var u) ? u : null;
    }
    ```

    DO NOT change `IsCellOccupied(int,int)`, `SetCellOccupied`, `AreCellsOccupied`, `SetCellsOccupied`, `WorldToGrid`, `GridToWorld`, `ScreenToGrid`, `GetCellSize`, `GetGridWidth`, `GetGridHeight`, `Start()`, `DrawIsometricGrid()`, `DrawDiamond()`, or `CreateLine()`. ALL existing public surface MUST remain byte-identical (other than the new Awake() / Instance / Dictionary / 4 methods being added).

    **Why a forward declaration instead of waiting**: Wave 0 must complete and commit before Wave 1 begins (parallel plans 02 + 03). Plan 02 (event refactor) doesn't need Unit either. Plan 03 (Units) will replace the forward declaration. The placeholder satisfies the compiler so Wave 0 commits standalone and the rest of the wave can proceed.
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify by: (1) Open `Assets/Scripts/Grid/GridManager.cs` in IDE, (2) Confirm structure below, (3) Open Unity Editor, let it recompile, (4) Confirm Console shows zero compile errors, (5) Press Play in Editor — GameScene loads with no NullReference errors, grid lines visible, existing "Wywołaj suszę" button still triggers Susza (smoke test that Awake addition didn't break Start order).</automated>
  </verify>
  <acceptance_criteria>
    - `grep -n "public static GridManager Instance" Assets/Scripts/Grid/GridManager.cs` returns exactly 1 match
    - `grep -n "void Awake()" Assets/Scripts/Grid/GridManager.cs` returns exactly 1 match (before Start())
    - `grep -n "using System.Collections.Generic" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "Dictionary<Vector2Int, Unit> unitOccupancy" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "public void RegisterUnit" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "public void UnregisterUnit" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "public bool IsCellOccupiedByUnit" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "public Unit GetUnitAt" Assets/Scripts/Grid/GridManager.cs` returns 1 match
    - `grep -n "internal abstract class Unit : MonoBehaviour" Assets/Scripts/Grid/GridManager.cs` returns 1 match (forward declaration placeholder)
    - Original methods still present (grep each): `public bool IsCellOccupied(int x, int y)`, `public void SetCellOccupied`, `public Vector3 GridToWorld`, `public Vector2Int WorldToGrid`, `public Vector2Int ScreenToGrid`, `public int GetGridWidth`, `public int GetGridHeight`, `public float GetCellSize`
    - Original `void Start()` still calls `occupiedCells = new bool[gridWidth, gridHeight];` (line preserved)
    - Manual play-mode smoke: Open Unity Editor → load GameScene → Press Play → Console clean (no compile errors, no NullReferenceException at scene load) → press existing "Wywołaj suszę" button → log "SUSZA rozpoczęta!" appears (proves Awake didn't break GameEventSystem singleton order). After 120s log "Susza zakończona!" appears.
  </acceptance_criteria>
  <done>
    GridManager has working `Instance` static accessor mirroring existing singleton pattern. Unit occupancy dictionary + 4 helper methods present. Forward declaration of `Unit` allows compile without Plan 03. Existing GridManager behavior 100% preserved. Susza button still triggers correctly in play mode.
  </done>
</task>

</tasks>

<verification>
After this plan: Unity Editor recompiles cleanly. Wave 1 plans (02 + 03) can begin in parallel. Plan 02 will refactor GameEventSystem internals without touching GridManager. Plan 03 will create `Assets/Scripts/Units/Unit.cs` and DELETE the placeholder forward declaration at the end of GridManager.cs.
</verification>

<success_criteria>
- `GridManager.Instance` callable from any MonoBehaviour after scene Awake
- Unit occupancy methods exist and are not yet called (will be called from Plan 03 Unit.cs)
- No regression in existing GridManager behavior (Start() unchanged)
- Unity compile clean, scene plays without errors
- UNIT-05 enabled (the actual occupancy ENFORCEMENT in `Unit.MoveTo()` happens in Plan 03; this plan provides the API surface)
</success_criteria>

<output>
After completion: scene loads cleanly in play mode, existing Susza flow works, console clean. Forward declaration of `Unit` is a temporary scaffold that Plan 03 will overwrite. Commit message suggestion: `feat(grid): add static Instance + unit occupancy tracking (Wave 0)`.
</output>
