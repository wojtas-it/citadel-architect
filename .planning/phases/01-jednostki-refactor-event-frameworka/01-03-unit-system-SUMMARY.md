---
phase: 01-jednostki-refactor-event-frameworka
plan: 03
subsystem: units
tags: [unity, csharp, monobehaviour, abstract-class, generics, sprite-create, texture2d, isometric, lerp, sorting-order, runtime-sprite]

# Dependency graph
requires:
  - phase: 01-jednostki-refactor-event-frameworka
    provides: "GridManager.Instance singleton + Dictionary<Vector2Int, Unit> unitOccupancy + RegisterUnit/UnregisterUnit/IsCellOccupiedByUnit/GetUnitAt + IsCellOccupied (Plan 01-01, Wave 0). Forward-declaration placeholder of Unit at GridManager.cs bottom — DELETED by this plan (Task 3.4)."
provides:
  - "Abstract Unit MonoBehaviour: gridX/gridY + maxHP/currentHP placeholders + Update-based linear lerp movement (secondsPerCell=0.6f, D-01) + UpdateSortingOrder formula 1000+(gw+gh)-(gridX+gridY) + MoveTo guard via GridManager.Instance.IsCellOccupied (UNIT-05) + GridManager registration in Initialize + OnDestroy unregisters"
  - "Civilian concrete subclass — UnitColor=Color.gray, TypeName=Cywil, maxHP=10"
  - "Warrior concrete subclass — UnitColor=Color.blue, TypeName=Wojownik, maxHP=50 (UNIT-02: strictly > Civilian)"
  - "Enemy concrete subclass — UnitColor=Color.red, TypeName=Wróg, maxHP=20"
  - "UnitSpawner static factory: Spawn<T>(int gridX, int gridY) where T : Unit. Cached 32x32 white Sprite via Sprite.Create + Texture2D (tex.Apply() called per Pitfall 6). FilterMode.Point. Pre-spawn IsCellOccupied guard (UNIT-05) with Polish warning + null return."
  - "GridManager.cs cleanup: temporary 'internal abstract class Unit : MonoBehaviour { }' placeholder removed; Dictionary<Vector2Int, Unit> + RegisterUnit/UnregisterUnit/GetUnitAt now resolve to the real public abstract Unit class."
affects: [01-04-production-callsite-typed, 01-05-debug-spawn-ui, 01-06a-manual-checklist-artifact, 01-06b-human-verify-checkpoint, phase-02-pathfinding, phase-03-combat, phase-05-raid-event, phase-08-enemy-types]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Abstract MonoBehaviour base + thin concrete subclasses (Unit -> Civilian/Warrior/Enemy) — type identity via overridable UnitColor + TypeName"
    - "Update-based linear lerp interpolation (Vector3.Lerp with moveT += Time.deltaTime / secondsPerCell) — preferred over Coroutine per Pitfall 5 (silent stop on GameObject disable)"
    - "Per-tick sortingOrder recompute for isometric depth — formula 1000 + (gw + gh) - (gridX + gridY)"
    - "Runtime sprite generation: Texture2D + SetPixels + tex.Apply() + Sprite.Create (cached static) — zero asset dependency, per-unit color via SpriteRenderer.color tint"
    - "Static generic factory: public static T Spawn<T>(...) where T : Unit — single chokepoint for runtime unit creation, encapsulates GameObject + SpriteRenderer + AddComponent<T> + Initialize"

key-files:
  created:
    - "Assets/Scripts/Units/Unit.cs"
    - "Assets/Scripts/Units/Civilian.cs"
    - "Assets/Scripts/Units/Warrior.cs"
    - "Assets/Scripts/Units/Enemy.cs"
    - "Assets/Scripts/Units/UnitSpawner.cs"
  modified:
    - "Assets/Scripts/Grid/GridManager.cs"

key-decisions:
  - "Update-based lerp (not Coroutine) — D-02 + Pitfall 5 — survives Time.timeScale pause naturally and pauses cleanly when GameObject is disabled (Phase 11 sleeping units will rely on this)"
  - "Per-tick UpdateSortingOrder mid-lerp — cheap integer assignment; gives smooth iso depth ordering as a unit crosses diagonals instead of snapping at cell boundaries"
  - "MoveTo blocks ONLY on building-occupied cells in Phase 1 (UNIT-05). Unit-vs-unit overlap is deferred to Phase 2 pathfinding — unitOccupancy dict still gets registered so Phase 2 can query 'which cells have units to avoid'"
  - "Subclasses set HP in overridden Awake() (after base.Awake() caches SpriteRenderer), NOT in Initialize. Initialize runs after AddComponent + Awake; setting HP in Awake guarantees the subclass-specific value wins for runtime-created GameObjects (UnitSpawner path) regardless of inherited SerializeField defaults."
  - "Mid-move re-MoveTo restarts lerp from CURRENT transform.position (not from gridX/gridY cell center). Phase 1 spec verbatim — 'redirects from current interpolated position (no teleport)'. moveT resets to 0 each call; startWorldPos = transform.position captured at that moment."
  - "UnitSpawner SpriteRenderer added BEFORE AddComponent<T>(). Order matters because Unit.Awake() caches GetComponent<SpriteRenderer>() — if SR is added after T, the cache is null and Initialize's spriteRenderer.color = UnitColor + UpdateSortingOrder no-op silently."
  - "Cached static Sprite shared across all units. 32x32 white texture + per-unit SpriteRenderer.color tint = one allocation total instead of per-spawn. FilterMode.Point matches GridDebugDisplay convention for crisp pixel-art look."
  - "Defensive GridManager.Instance == null guard in UnitSpawner.Spawn — logs LogError + returns null instead of cryptic NullReferenceException. Useful for Editor menu calls before scene loaded."

patterns-established:
  - "Folder convention: Assets/Scripts/Units/ for runtime unit code (analogous to existing Assets/Scripts/Buildings/, Assets/Scripts/Events/, Assets/Scripts/Grid/). One file per public class (matches Building.cs / BuildingData.cs file-per-class precedent)."
  - "Abstract Unit + thin Civilian/Warrior/Enemy subclasses — type identity through overridden UnitColor + TypeName properties. Future Phase 8 EnemyData SO will be ADDITIVE (composed onto Enemy subclass), not a refactor of this hierarchy."
  - "Polish in UI/logs (TypeName=Cywil/Wojownik/Wróg, warning 'cel ({x},{y}) zajęty przez budynek'), English in identifiers (Unit, Civilian, Warrior, Enemy, MoveTo, currentHP, gridX) — continues codebase convention from Building.cs and GameEventSystem.cs."
  - "Single-chokepoint factory pattern for runtime GameObject creation: UnitSpawner.Spawn<T> is the ONLY entry point that builds a Unit. Plan 05 Editor menu items + RaidButtonHandler both will route through this — gives one place to evolve sprite generation, occupancy guards, and Initialize semantics."

requirements-completed:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
  - UNIT-05

# Metrics
duration: 2.6min
completed: 2026-05-28
---

# Phase 01 Plan 03: Unit System Summary

**Abstract Unit MonoBehaviour hierarchy (Civilian/Warrior/Enemy as colored 32x32 placeholder sprites) with smooth 0.6s/cell Update-based lerp movement, isometric sortingOrder always above buildings, GridManager.unitOccupancy registration, UnitSpawner static factory with cached runtime sprite, and Wave-0 forward-declaration placeholder cleanup.**

## Performance

- **Duration:** 2.6 min (158 seconds)
- **Started:** 2026-05-28T21:40:30Z
- **Completed:** 2026-05-28T21:43:08Z
- **Tasks:** 4
- **Files created:** 5 (Unit.cs, Civilian.cs, Warrior.cs, Enemy.cs, UnitSpawner.cs)
- **Files modified:** 1 (GridManager.cs — placeholder removed)

## Accomplishments

- **UNIT-01 (Civilian/Warrior/Enemy as GameObject + movement):** Three concrete subclasses with distinct colors (gray/blue/red) and Polish TypeName labels. Each runs the same Update-based linear lerp (Vector3.Lerp with `moveT += Time.deltaTime / secondsPerCell`) for smooth 0.6s/cell traversal. Mid-move re-MoveTo redirects from the current interpolated world position (no teleport back to the source cell).
- **UNIT-02 (Warrior > Civilian HP, inspector-observable):** Warrior.maxHP = 50 strictly greater than Civilian.maxHP = 10. HP fields are `[SerializeField] public int` placeholders — Phase 3 combat will read/write them. Subclass Awake() (after base.Awake() caches SpriteRenderer) sets the per-type HP so runtime-spawned units get the correct value regardless of inherited SerializeField defaults.
- **UNIT-03 (Enemy renders as red square):** Enemy.UnitColor => Color.red. Per-unit SpriteRenderer.color tint applied in Unit.Initialize. Cached 32x32 white Sprite is shared across all spawned units (one allocation total).
- **UNIT-04 (units render above buildings):** Sorting order formula `1000 + (gridWidth + gridHeight) - (gridX + gridY)` recomputed per Update tick. Constant 1000 guarantees units always render above buildings (BuildingPrefab default sortingOrder = 0 — verified by RESEARCH). Subtracting (gridX + gridY) reverses iso depth: lower sum = closer to the south camera = renders ON TOP, which matches iso 2:1 convention.
- **UNIT-05 (spawn + move blocked by building-occupied cells):** Enforced at BOTH chokepoints — `UnitSpawner.Spawn<T>` checks GridManager.Instance.IsCellOccupied before instantiating, and `Unit.MoveTo` checks before starting a lerp. Both emit Polish warnings (`UnitSpawner: komórka (x,y) zajęta przez budynek — nie spawnowano` / `{TypeName}: cel (x,y) zajęty przez budynek`) and return early without side effects.
- **Wave-0 cleanup:** Plan 01-01's temporary `internal abstract class Unit : MonoBehaviour { }` forward-declaration at the bottom of GridManager.cs is REMOVED. `Dictionary<Vector2Int, Unit>` + RegisterUnit/UnregisterUnit/GetUnitAt now resolve to the real public abstract Unit class — assembly-level symbol resolution. GridManager.cs ends cleanly at the GridManager class closing brace; no trailing types.

## Task Commits

Each task was committed atomically:

1. **Task 3.1: Create abstract Unit base class** — `51dabd8` (feat)
2. **Task 3.2: Create Civilian/Warrior/Enemy concrete Unit subclasses** — `2eafd33` (feat)
3. **Task 3.3: Create UnitSpawner static factory with runtime sprite generation** — `ae43865` (feat)
4. **Task 3.4: Remove Unit forward-declaration placeholder from GridManager.cs** — `cb5bf4b` (refactor)

**Plan metadata:** _pending — committed after SUMMARY write + STATE/ROADMAP updates_

## Files Created/Modified

- `Assets/Scripts/Units/Unit.cs` (NEW, 128 lines) — Abstract MonoBehaviour. Grid position (gridX/gridY), SerializeField maxHP/currentHP placeholders, `secondsPerCell = 0.6f`, SpriteRenderer cached in Awake(). Abstract `Color UnitColor { get; }` + `string TypeName { get; }`. Virtual `Initialize(int, int)` positions on grid via GridManager.Instance.GridToWorld, tints sprite, calls UpdateSortingOrder, calls GridManager.Instance.RegisterUnit. `MoveTo(Vector2Int)` checks IsCellOccupied → Polish warning + return; else captures startWorldPos=transform.position (mid-move smoothness), endWorldPos, moveT=0, isMoving=true. `Update()` advances `moveT += Time.deltaTime / secondsPerCell`; on completion snaps to endWorldPos, swaps unitOccupancy registration, commits gridX/gridY, recomputes sortingOrder; mid-lerp lerps transform.position + recomputes sortingOrder per tick. `UpdateSortingOrder()` formula: `1000 + (gw + gh) - (gridX + gridY)`. `OnDestroy()` calls GridManager.Instance.UnregisterUnit (with null guard).
- `Assets/Scripts/Units/Civilian.cs` (NEW, 15 lines) — `public class Civilian : Unit`. `UnitColor => Color.gray`, `TypeName => "Cywil"`, overrides Awake() to set maxHP=10/currentHP=10 after base.Awake().
- `Assets/Scripts/Units/Warrior.cs` (NEW, 16 lines) — `public class Warrior : Unit`. `UnitColor => Color.blue`, `TypeName => "Wojownik"`, overrides Awake() to set maxHP=50/currentHP=50 after base.Awake() — UNIT-02 (strictly higher than Civilian).
- `Assets/Scripts/Units/Enemy.cs` (NEW, 15 lines) — `public class Enemy : Unit`. `UnitColor => Color.red`, `TypeName => "Wróg"`, overrides Awake() to set maxHP=20/currentHP=20 after base.Awake().
- `Assets/Scripts/Units/UnitSpawner.cs` (NEW, 70 lines) — `public static class UnitSpawner`. Cached `static Sprite cachedSprite`. `public static T Spawn<T>(int gridX, int gridY) where T : Unit`: defensive GridManager.Instance null guard (LogError + null return), IsCellOccupied guard (Polish warning + null return), builds new GameObject(typeof(T).Name), adds SpriteRenderer FIRST (so Unit.Awake caches it) and sets sr.sprite = GetUnitSprite(), adds T component which triggers T.Awake() → base.Awake() caches SpriteRenderer, calls unit.Initialize(gridX, gridY). `GetUnitSprite()`: returns cached sprite if present, else builds 32x32 Texture2D with all-white pixels via SetPixels, FilterMode.Point, tex.Apply() (Pitfall 6 — required or sprite is transparent), Sprite.Create with pivot (0.5, 0.5) + 32 pixelsPerUnit, caches, returns.
- `Assets/Scripts/Grid/GridManager.cs` (MODIFIED, -5 lines) — Lines 215-218 removed (the `// PLACEHOLDER: deleted by Plan 03 Task 3.4` comment block and `internal abstract class Unit : MonoBehaviour { }` declaration). File ends at line 213 with GridManager class closing brace. `Dictionary<Vector2Int, Unit> unitOccupancy` + `RegisterUnit(Unit u, Vector2Int cell)` + `UnregisterUnit(Vector2Int cell)` + `IsCellOccupiedByUnit(Vector2Int cell)` + `GetUnitAt(Vector2Int cell)` are unchanged — they now reference the real public abstract Unit class from Assets/Scripts/Units/Unit.cs.

## Decisions Made

See `key-decisions` in frontmatter. Eight execution-time decisions logged. Primary ones:

1. **Update-based lerp (not Coroutine)** — D-02 + Pitfall 5. When `GameObject.SetActive(false)` happens (Phase 11 sleeping units, Phase 6 cywile-w-domach), Update naturally stops AND naturally resumes — coroutines silently `StopCoroutine` on disable and don't resume. Also respects `Time.timeScale = 0` (ESC pause) for free via Time.deltaTime.
2. **Per-tick UpdateSortingOrder mid-lerp** — `spriteRenderer.sortingOrder = int` is a cheap assignment. Recomputing during the lerp gives smooth depth ordering as a unit crosses iso diagonals. The alternative (only updating at cell boundaries) would cause visible Z-fighting/snap when two units cross paths.
3. **MoveTo blocks ONLY on buildings in Phase 1** — RESEARCH Pattern 3 explicit: unit-vs-unit overlap is Phase 2 pathfinding's job. The unitOccupancy dict still gets registered (Initialize + post-move tick) so Phase 2 pathfinding can query "cells to avoid". Phase 1 manual test: two units on the same cell technically possible if both spawn there; RegisterUnit logs Polish warning + overwrites (Plan 01-01 decision).
4. **Subclasses set HP in Awake(), not Initialize().** Unit's `[SerializeField] public int maxHP = 10` field-initializer runs at default-construction. `protected override void Awake() { base.Awake(); maxHP = 50; currentHP = 50; }` in Warrior runs AFTER inherited SerializeField defaults but BEFORE Initialize. Setting HP in Initialize would work for the runtime path but fails for prefab/scene instances where Initialize isn't called.
5. **Mid-move re-MoveTo restarts from `transform.position`, not the cached gridX/gridY cell center.** Spec verbatim from plan `<action>`: "Phase 1 lerp setup: start from CURRENT world pos (preserves mid-move smoothness when re-called)". `startWorldPos = transform.position; moveT = 0f;`. So a unit halfway from (5,5) to (5,6) that suddenly gets MoveTo(8,8) smoothly slides from its current world position toward (8,8) — no teleport back to (5,5).
6. **UnitSpawner SpriteRenderer added BEFORE AddComponent<T>().** Order matters: Unit.Awake() runs at `AddComponent<T>` time, and it does `if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>()`. If we added T first, base.Awake would cache null, then Initialize's `spriteRenderer.color = UnitColor` and `UpdateSortingOrder` (which null-guards but no-ops) would silently fail.
7. **Cached static Sprite + per-unit SpriteRenderer.color tint** — one Sprite allocation total. The white texture is loaded once on first Spawn call; subsequent calls return the cached reference. Color differentiation via `spriteRenderer.color = UnitColor` in Unit.Initialize — same sprite, three tints.
8. **Defensive `GridManager.Instance == null` guard in Spawn** — Editor menu items (Plan 01-05) might fire before scene load completes; logging an error + returning null is friendlier than a NullReferenceException stack trace.

## Deviations from Plan

None — plan executed exactly as written.

All four task specs were followed verbatim. Unit.cs, Civilian.cs, Warrior.cs, Enemy.cs, and UnitSpawner.cs contain the exact source code from the plan's `<action>` blocks. GridManager.cs Task 3.4 cleanup deleted the placeholder block exactly as specified (3-line comment + 1-line class declaration). All grep acceptance criteria for every task passed on first verification.

**Total deviations:** 0
**Impact on plan:** Clean execution. No scope creep, no auto-fixes needed.

## Issues Encountered

None during execution. One pre-existing condition was anticipated and handled:

- **GridManager.cs placeholder visibility to Plan 01-03.** Plan 01-01's `internal abstract class Unit : MonoBehaviour { }` at GridManager.cs:218 was deliberately marked `internal` (not `public`) so that adding `public abstract class Unit : MonoBehaviour` in `Assets/Scripts/Units/Unit.cs` (Task 3.1) would NOT cause a duplicate-type compile error during the brief window when both existed. After Task 3.4 removes the internal placeholder, only the real public class remains — assembly-level symbol resolution picks it up automatically.

## User Setup Required

None — no external service configuration required. All work is C# source code.

**Pending manual smoke test** (gated by Plan 01-06b):

User must verify in Unity Editor:
1. Open Unity, let the Editor refresh and auto-generate `.meta` files for the five new scripts under `Assets/Scripts/Units/`. Confirm no compile errors in Console.
2. Open GameScene → Press Play.
3. Verify "Wywołaj suszę" button still works (regression check from Plan 01-02 — Awake order intact).
4. With no spawning yet wired up (Plan 01-05 adds Editor menu + Raid button), this plan's behavior is observable only by inspecting the new files compile cleanly. Plan 01-05 will let you Spawn at Mouse (gray/blue/red squares) and click "Wywołaj raid" to spawn 3-5 red enemy squares on a map edge that walk toward random interior cells over 0.6s/cell.

## Self-Check: PASSED

Verified post-execution:
- FOUND: Assets/Scripts/Units/Unit.cs
- FOUND: Assets/Scripts/Units/Civilian.cs
- FOUND: Assets/Scripts/Units/Warrior.cs
- FOUND: Assets/Scripts/Units/Enemy.cs
- FOUND: Assets/Scripts/Units/UnitSpawner.cs
- FOUND: Assets/Scripts/Grid/GridManager.cs (modified — placeholder removed)
- FOUND: .planning/phases/01-jednostki-refactor-event-frameworka/01-03-unit-system-SUMMARY.md
- FOUND: commit 51dabd8 (Task 3.1)
- FOUND: commit 2eafd33 (Task 3.2)
- FOUND: commit ae43865 (Task 3.3)
- FOUND: commit cb5bf4b (Task 3.4)

All files exist on disk. All task commits exist in git history.

## Next Phase Readiness

**Wave 1 complete:** Plan 01-02 (event Strategy refactor) and Plan 01-03 (this — Unit hierarchy + UnitSpawner) both done. Wave 1 ran in parallel without conflict — disjoint folders (Events/ vs Units/).

**Wave 2 unblocked:**
- Plan 01-04 (production-callsite-typed) — will swap `ProductionBuilding.cs:31-33` legacy string check (`isEventActive` + `currentEventName == "Susza"`) for typed `GameEventSystem.Instance.IsActive<DroughtEvent>()` API. Independent of Unit work — only touches Production/.
- Plan 01-05 (debug-spawn-ui) — depends on this plan. Will add: (a) `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` with `[MenuItem("Tools/Citadel/Spawn Civilian|Warrior|Enemy at Mouse")]` calling `UnitSpawner.Spawn<T>(cell.x, cell.y)`; (b) `RaidButtonHandler.cs` runtime "Wywołaj raid" button — spawns N enemies on a random edge, each MoveTo(random interior cell). Both routes ride on UnitSpawner.Spawn as their single chokepoint.

**Phase 2 pathfinding ready:** `unitOccupancy` is registered + maintained per move tick (Initialize, MoveTo arrival, OnDestroy). Phase 2 BFS/A* can query `GridManager.Instance.GetUnitAt(cell)` to detect blocking jednostki and `IsCellOccupiedByUnit(cell)` for fast "is occupied" checks. The MoveTo API is preserved — Phase 2 will replace random destinations with computed paths.

**Phase 3 combat ready:** maxHP/currentHP are public `int` fields on Unit — Phase 3 will read/write them for damage application. TypeName + UnitColor give visual feedback for combat events.

**Phase 8 EnemyData ready:** Enemy subclass is structured so an `EnemyData : ScriptableObject` reference can be ADDED in Awake() / Initialize() to drive HP/damage/range/speed per enemy type (Wilk/Łucznik/Miecznik) — no need to refactor the Unit hierarchy.

**No blockers introduced.**

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Plan: 03-unit-system*
*Completed: 2026-05-28*
