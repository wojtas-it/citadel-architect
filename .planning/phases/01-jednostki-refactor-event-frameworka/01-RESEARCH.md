# Phase 1: Jednostki + Refactor Event Frameworka - Research

**Researched:** 2026-05-28
**Domain:** Unity 6 (6000.2.7f2) C# MonoBehaviour — 2D isometric grid, unit GameObjects, Strategy-pattern event refactor
**Confidence:** HIGH (existing code fully read; Unity 6 verified; all callsites enumerated)

## Summary

Phase 1 introduces a physical unit layer (Civilian/Warrior/Enemy as GameObjects with grid-locked positions and smooth 0.6s/cell lerp) and refactors the existing hardcoded `GameEventSystem` into a Strategy framework (`BaseGameEvent` + `DroughtEvent`) — without breaking the Susza event (regression-free). The brownfield baseline at commit `12c2f4a` is well-understood: GameEventSystem has only **two external callsites** (`ProductionBuilding` reads `isEventActive`/`currentEventName`; `EventTimerDisplay` subscribes to `OnEventStarted`/`OnEventEnded`/calls `GetEventTimerText()`), plus the `StartDrought()` UnityEvent button binding in `GameScene.unity:4133-4134` (Susza button — serialized in the scene asset, must NOT break).

**Primary recommendation:** Use a thin facade layer in `GameEventSystem`. Internally migrate to `Dictionary<Type, BaseGameEvent> activeEvents` with generic `StartEvent<T>()`/`IsActive<T>()`/`GetActive<T>()`. Preserve `StartDrought()`, `isEventActive`, `currentEventName`, `eventTimeRemaining`, `GetEventTimerText()`, and the 3 events as **public-facing compatibility wrappers** that delegate to the new Strategy API. This keeps the scene button + existing callsites working without scene edits. For Units: build one abstract `Unit` MonoBehaviour with a `UnitType` enum + 3 thin subclasses (`Civilian`/`Warrior`/`Enemy`) for Phase 1, prepared for `UnitData` SO migration in Phase 8. Movement = Update-based `Vector3.Lerp` with `float t` (NOT coroutine — simpler pause/resume for future Day/Night sleeping; D-02 explicitly recommends this). Sprites = runtime-generated `Texture2D` + `Sprite.Create` colored squares (no PNG dependency for Phase 1; PNG swap is trivial later). Unit grid tracking = `Dictionary<Vector2Int, Unit>` field added to `GridManager` (extend existing — single source of truth for grid state). Sorting order formula: `sortingOrder = 1000 + (gridWidth + gridHeight) - (gridX + gridY)` so units further "south" (toward camera) render on top, and units always render above buildings (which use default `sortingOrder = 0` per BuildingPrefab.prefab L82).

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

**Movement Style**
- **D-01:** Linear lerp 0.6 sekundy per komórka grid (jeden kierunek, brak diagonali; lub diagonal w prostej linii ale to detal). Domyślne `moveSpeed = 1f/0.6f` (komórki na sekundę).
- **D-02:** Implementacja przez Coroutine lub Update-based interpolation — Claude's discretion. Recommendation: Update-based dla łatwego pause/resume i interakcji z DayNightCycle/Raid state (sleeping units pauzują ruch).

**Event Framework Refactor**
- **D-03:** Pattern: **Strategy** — abstract `BaseGameEvent` z `OnStart()/OnTick(deltaTime)/OnEnd()` lifecycle, plus opcjonalne `string DisplayName`, `Type EventType`. Każdy event jako osobna klasa: `DroughtEvent : BaseGameEvent` (pierwsze, migracja z hardcoded), `RaidEvent : BaseGameEvent` (dodawane w Phase 5).
- **D-04:** `GameEventSystem` trzyma listę/Dictionary aktywnych eventów (np. `Dictionary<Type, BaseGameEvent> activeEvents`). API: `StartEvent<T>()`, `EndEvent<T>()`, `IsActive<T>()`, `GetActive<T>()`. Susza-specific behavior w `ProductionBuilding` (sprawdzanie czy produkcja ma stanąć) zamienia `currentEventName == "Susza"` na `GameEventSystem.Instance.IsActive<DroughtEvent>()`.
- **D-05:** EVT-06 ("tylko jedno zdarzenie aktywne naraz") wymuszone w `GameEventSystem.StartEvent<T>()` — jeśli istnieje już aktywny event, nowy zostaje zablokowany z logiem.

**Susza Compatibility**
- **D-06:** Susza działa **1:1 identycznie** po refaktoryzacji: duration = 120 sekund hardcoded w `DroughtEvent` (jako pole `[SerializeField] float duration = 120f;` ale defaultem 120). Pauza produkcji Pole Zboża i Zbieracze (resource = "zboze" lub "jagody") — ta sama logika, przeniesiona do `DroughtEvent.OnStart()/OnEnd()` callbacks albo flag sprawdzane przez ProductionBuilding.
- **D-07:** Przycisk UI "Wywołaj suszę" w GameScene **bez zmian** — nadal triggeruje Suszę, ale podpięty pod nowe API `GameEventSystem.Instance.StartEvent<DroughtEvent>()`.
- **D-08:** Logi i HUD timer (`EventTimerDisplay`) działają tak samo — adapter pattern jeśli potrzebne (komponent czyta z `GetActive<BaseGameEvent>()` zamiast `currentEventName` stringa).

**Debug Spawn UX**
- **D-09:** Hybrydowo:
  - **Runtime (in-game HUD)**: 1 nowy przycisk **"Wywołaj raid"** obok istniejącego "Wywołaj suszę". Klik = spawn N (np. 3-5, hardcoded w Phase 1) wrogich kwadratów na losowej krawędzi mapy. W Phase 1 wrogowie po spawnie wykonują `MoveTo(losowa komórka)` (test pathfindingu w Phase 2 zastąpi randomizację). Brak AI, brak walki — pure spawn + ruch demo.
  - **Editor only (Unity Menu)**: `Tools > Citadel > Spawn Civilian at Mouse`, `Tools > Citadel > Spawn Warrior at Mouse`, `Tools > Citadel > Spawn Enemy at Mouse` — działają tylko w play mode, spawnują 1 jednostkę odpowiedniego typu w komórce pod kursorem myszy. Idealnie wykorzystują `MenuItem` attribute (jak `BuildingDataCreator` w `Assets/Scripts/Buildings/Editor/`).
- **D-10:** Editor menu items mogą używać `EditorWindow.mouseOverWindow` + `Camera.main.ScreenToWorldPoint` żeby pobrać aktualną komórkę pod myszą. Alternatywa: prompt o gridX/gridY w EditorUtility.DisplayDialog. Implementation detail dla planner.

### Claude's Discretion
Planner i implementator mają swobodę w:
- **Folder structure**: prawdopodobnie `Assets/Scripts/Units/` (Unit.cs, UnitMovement.cs) + `Assets/Scripts/Events/` (BaseGameEvent.cs, DroughtEvent.cs, GameEventSystem.cs refactor)
- **Klasa abstrakcji Unit**: jedna abstract `Unit` z polami HP/damage/owner + Civilian/Warrior/Enemy subklasy, **lub** jedna konkretna `Unit` + `UnitData` ScriptableObject (analogicznie do BuildingData → Building). Recommendation: SO-pattern lepiej skaluje pod Phase 8 (EnemyData), ale dla Phase 1 może być wystarczy abstract — planner wybierze.
- **Sprite generation**: małe PNG kwadraty w `Assets/Resources/UnitSprites/` (Civilian.png/Warrior.png/Enemy.png) **lub** runtime-generated Texture2D + Sprite.Create. PNG prościej do późniejszej zamiany na finalną grafikę.
- **Unit position tracking**: `Dictionary<Vector2Int, Unit>` w GridManager **lub** osobny `UnitTracker` singleton z bool[,] + lookup. Performance: dla 50×50 i ~45 jednostek różnica marginalna.
- **Lerp implementation**: Coroutine z `yield return null` per frame, Update-based z trackowaniem `float t`, lub Mathf.Lerp interpolation. Każde działa.
- **Sorting order jednostki vs budynki**: SpriteRenderer.sortingOrder oparty na gridY (units `+10`, buildings baseline) — szczegół rendering.

### Deferred Ideas (OUT OF SCOPE)
- **Wojownicy jako mieszkańcy Koszar (nie spawn-na-recruit)** → Phase 4 (DEF-02/03)
- **Trening wojowników za chleb + klikalne Koszary** → Phase 12 (TRAIN-01..04)
- **Cykl dzień/noc + ciemny tint nocą** → Phase 10 (DAYNIGHT-01..04)
- **Codzienne routine: wszyscy śpią nocą, produkcja staje, rano wracają** → Phase 11 (WORKFLOW-01..05)
- **3 typy wrogów: Wilk + Łucznik najemnik + Miecznik najemnik** → Phase 8 (ENEMY-V2-01..04)
- **Ranged combat dla łuczników (instant hit, visual line, range 4 komórki)** → Phase 9 (RANGE-01..03)
- **Mieszany skład wrogów w raidzie (randomizowane wagi)** → Phase 8 (ENEMY-V2-03)
- **Susza bez time limit, kończy się gdy raid pokonany** → poza scope, v2 event redesign
- **Upgrade Koszar (Tier 2/3 → lepsze zbroje wojowników)** → OUT OF SCOPE v1, milestone "Building Tiers" v2
- **Trening cywili / specjalizowane jednostki gracza (łucznicy gracza)** → OUT OF SCOPE v1
- **Patrolowanie wojowników po mapie** → OUT OF SCOPE v1
- **Morale bonus za obronę** → OUT OF SCOPE v1
- **Pathfinding** → Phase 2 (Phase 1 ruch to bezpośredni lerp z A do B, bez omijania budynków poza weryfikacją "nie postawisz jednostki na zajętej komórce")
- **Combat** → Phase 3 (Phase 1 — placeholder HP/damage pola SerializeField OK, ale brak attack logiki)
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| UNIT-01 | Cywil to GameObject z pozycją na grid (gridX, gridY), reprezentowany sprite'm (na razie szary kwadrat) | Architecture Pattern §"Unit Class Architecture" — abstract `Unit` + `Civilian` subclass; Sprite generation §"Runtime Texture2D" |
| UNIT-02 | Wojownik to GameObject z pozycją na grid, sprite (niebieski kwadrat), wyższe HP niż cywil | `Warrior : Unit` z `maxHP = 50` (placeholder); HP fields SerializeField (BAL-01 ready) |
| UNIT-03 | Wróg to GameObject z pozycją na grid, sprite (czerwony kwadrat — w Phase 8 dodajemy 3 typy) | `Enemy : Unit`; Phase 8 EnemyData SO będzie podstawiana — architektura przygotowana |
| UNIT-04 | Jednostka porusza się płynnie (linear lerp 0.6s/cell domyślnie) między komórkami grid, nie skoki | Movement Pattern §"Update-based Lerp"; concrete code sketch + interrupt handling |
| UNIT-05 | Jednostka zajmuje jedną komórkę grid (rozróżnione od `occupiedCells` budynków — osobne tracking jednostek) | Grid Occupancy §"Dictionary<Vector2Int, Unit> in GridManager" — extends existing, separates unit/building state |
| EVT-01 | Refactor `GameEventSystem` na framework Strategy: `BaseGameEvent` abstract + `DroughtEvent`/`RaidEvent` subclassy | Architecture Pattern §"Strategy Refactor"; full API surface inventory in §"Common Pitfalls" |
| EVT-02 | Istniejąca Susza działa identycznie po refaktoryzacji (regression-free: 120s, te same logi, ten sam przycisk, weryfikowane manualnie) | Susza Compatibility Layer §"Facade Pattern"; Scene binding preservation §"StartDrought() wrapper" |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- **Tech stack**: Unity 2D + C# — NO ECS/DOTS. Classic MonoBehaviour. (Verified: project uses Unity 6.0.2.7f2 with MonoBehaviour singletons throughout.)
- **Compatibility**: New code MUST work with existing singletons: `ResourceManager.Instance`, `PopulationManager.Instance`, `GameEventSystem.Instance`, `GameManager.Instance`, `GameClock.Instance`.
- **Performance**: 50×50 grid, ~30 enemies + 15 defenders concurrent target. Phase 1 trivial (no pathfinding yet); just ~10 units in debug spawn.
- **Graphics**: Placeholder colored squares for sprites. Final iso graphics is a separate v2 milestone.
- **Game balance**: Concrete numbers (HP/damage/costs) iterative — defer to Phase 13. Phase 1 = SerializeField placeholders.
- **GSD Workflow Enforcement**: Phase 1 file changes go through `/gsd:execute-phase` after planning.
- **Language**: Polish in UI strings/logs (`"Susza rozpoczęta!"`, `"Wywołaj raid"`); English in C# identifiers (`Unit`, `Civilian`, `BaseGameEvent`).

## Standard Stack

### Core
| Library / API | Version | Purpose | Why Standard |
|---------------|---------|---------|--------------|
| Unity Engine | 6000.2.7f2 (verified: `ProjectSettings/ProjectVersion.txt`) | Game engine, MonoBehaviour lifecycle, SpriteRenderer | Project locked to this version |
| C# generics | net standard 2.1 (Unity 6 default) | `Dictionary<Type, BaseGameEvent>`, `StartEvent<T>() where T : BaseGameEvent, new()` | Idiomatic for Strategy pattern in .NET — `typeof(T)` as Dictionary key avoids string compare |
| `UnityEditor.MenuItem` | Unity Editor 6 | Editor menu items (`Tools > Citadel > Spawn ...`) | Same pattern as existing `BuildingDataCreator.cs:7` |
| `Vector3.Lerp` | Unity built-in | Linear interpolation between world positions | Standard for grid movement — verified by Unity 6 docs |
| `Sprite.Create` + `Texture2D` | Unity built-in | Runtime-generated colored squares | No PNG asset pipeline needed; pattern already used in `GridDebugDisplay.CreateCellMarker():199-214` |

### Supporting
| Library / API | Version | Purpose | When to Use |
|---------------|---------|---------|-------------|
| `System.Action` events | net standard | OnStart/OnEnd subscribable callbacks | Already used by GameEventSystem (`OnEventStarted` event) |
| `SerializeField` attribute | Unity built-in | Inspector-exposed private fields | Standard project convention (used everywhere) |
| `[Header("...")]` attribute | Unity built-in | Inspector grouping | Used throughout existing code |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| `Vector3.Lerp` in Update | Coroutine `yield return null` | Coroutine simpler for one-shot move; Update easier to pause (sleeping units in Phase 11), interrupt (re-MoveTo while moving), and integrate with Time.timeScale (already paused via ESC) → **D-02 recommends Update, we agree** |
| Runtime `Texture2D` | PNG assets in `Assets/Resources/UnitSprites/` | PNG = easier swap to final art later; runtime Texture2D = no asset file dependency. **Recommendation: runtime for Phase 1** (zero asset setup), swap to PNG when final sprites exist. Existing project already does runtime sprite generation in `GridDebugDisplay.cs:199-214` (precedent). |
| `Dictionary<Vector2Int, Unit>` in GridManager | New `UnitTracker` singleton | Single source of truth in GridManager is cleaner (already owns `occupiedCells[,]`); UnitTracker would duplicate Awake/Instance boilerplate. **Recommendation: extend GridManager** |
| Abstract `Unit` + 3 subclasses | `Unit` + `UnitData` SO | SO better for Phase 8 (3 enemy types via SO data), but Phase 1 only has placeholder stats. **Recommendation: abstract `Unit` + subclasses for Phase 1**, structure prepared for Phase 8 SO migration (Unit holds reference to data fields that will move into SO) |
| `Dictionary<Type, BaseGameEvent>` | `List<BaseGameEvent>` | Dictionary is O(1) `IsActive<T>()` via `typeof(T)`; List requires LINQ `OfType<T>().FirstOrDefault()`. **Dictionary preferred** for D-04 |

**Installation:** No external packages. All APIs are built-in Unity.

**Version verification:** Unity version verified by `ProjectSettings/ProjectVersion.txt`:
```
m_EditorVersion: 6000.2.7f2
```
Verified 2026-05-28 against current project state. No new packages required for Phase 1.

## Architecture Patterns

### Recommended Project Structure

```
Assets/Scripts/
├── Events/
│   ├── GameEventSystem.cs          # REFACTORED — facade + Strategy dictionary
│   ├── BaseGameEvent.cs            # NEW — abstract Strategy base
│   ├── DroughtEvent.cs             # NEW — Susza migration
│   └── Editor/                     # (future: event editor tools)
├── Units/
│   ├── Unit.cs                     # NEW — abstract MonoBehaviour, grid pos + movement
│   ├── Civilian.cs                 # NEW — extends Unit
│   ├── Warrior.cs                  # NEW — extends Unit
│   ├── Enemy.cs                    # NEW — extends Unit
│   ├── UnitSpawner.cs              # NEW — static helper for runtime + editor spawning
│   └── Editor/
│       └── UnitSpawnerMenu.cs      # NEW — MenuItem actions
├── UI/
│   └── RaidButtonHandler.cs        # NEW — wires "Wywołaj raid" button
├── Grid/
│   └── GridManager.cs              # EXTENDED — Dictionary<Vector2Int, Unit> unitOccupancy
└── Production/
    └── ProductionBuilding.cs       # EDITED — replace string compare with IsActive<DroughtEvent>()
```

**Justification:**
- Mirrors existing `Buildings/` + `Buildings/Editor/` separation (BuildingDataCreator precedent)
- Keeps `Events/` consolidated; subclasses next to base
- Unit subclasses + spawner all in `Units/` for cohesion
- Editor menu in `Units/Editor/` so non-editor builds compile cleanly (Editor folder excluded automatically per Unity convention)

### Pattern 1: Strategy Pattern with Facade

**What:** Refactor `GameEventSystem` internals to Strategy (D-03/D-04/D-05) while keeping legacy public surface as a compatibility facade.

**When to use:** When refactoring a singleton whose public API has external consumers (especially via Unity scene asset serialization — UnityEvent button bindings).

**Example — Inside `GameEventSystem.cs`:**

```csharp
// Source: Strategy pattern adapted for Unity singleton + UnityEvent compatibility
using System;
using System.Collections.Generic;
using UnityEngine;

public class GameEventSystem : MonoBehaviour
{
    public static GameEventSystem Instance { get; private set; }

    // === NEW Strategy storage ===
    private readonly Dictionary<Type, BaseGameEvent> activeEvents = new Dictionary<Type, BaseGameEvent>();

    // === LEGACY public fields (kept for ProductionBuilding + EventTimerDisplay) ===
    public bool isEventActive => activeEvents.Count > 0;     // computed
    public string currentEventName => GetActiveDisplayName();
    public float eventTimeRemaining => GetActiveTimeRemaining();

    public event Action OnEventStarted;
    public event Action OnEventEnded;
    public event Action OnEventTick;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Update()
    {
        // EVT-06: only one event active; foreach safe since we don't mutate inside
        BaseGameEvent toEnd = null;
        foreach (var ev in activeEvents.Values)
        {
            ev.Tick(Time.deltaTime);
            OnEventTick?.Invoke();
            if (ev.IsFinished) toEnd = ev;
        }
        if (toEnd != null) EndEvent(toEnd.GetType());
    }

    // === NEW generic API ===

    public bool StartEvent<T>() where T : BaseGameEvent, new()
    {
        if (activeEvents.Count > 0) // EVT-06: single active event
        {
            Debug.LogWarning("Zdarzenie już aktywne! Nie można uruchomić kolejnego.");
            return false;
        }
        T newEvent = new T();
        activeEvents[typeof(T)] = newEvent;
        newEvent.Start();
        Debug.Log($"{newEvent.DisplayName} rozpoczęta!");
        OnEventStarted?.Invoke();
        return true;
    }

    public void EndEvent<T>() where T : BaseGameEvent => EndEvent(typeof(T));

    void EndEvent(Type t)
    {
        if (activeEvents.TryGetValue(t, out var ev))
        {
            ev.End();
            Debug.Log($"{ev.DisplayName} zakończona!");
            activeEvents.Remove(t);
            OnEventEnded?.Invoke();
        }
    }

    public bool IsActive<T>() where T : BaseGameEvent => activeEvents.ContainsKey(typeof(T));
    public T GetActive<T>() where T : BaseGameEvent
        => activeEvents.TryGetValue(typeof(T), out var ev) ? (T)ev : null;

    // === LEGACY compatibility wrappers ===

    /// <summary>Kept for GameScene.unity UnityEvent button binding (line 4133-4134).</summary>
    public void StartDrought() => StartEvent<DroughtEvent>();

    public string GetEventTimerText()
    {
        float remaining = GetActiveTimeRemaining();
        int minutes = Mathf.FloorToInt(remaining / 60f);
        int seconds = Mathf.FloorToInt(remaining % 60f);
        return $"{minutes:00}:{seconds:00}";
    }

    string GetActiveDisplayName()
    {
        foreach (var ev in activeEvents.Values) return ev.DisplayName;
        return "";
    }

    float GetActiveTimeRemaining()
    {
        foreach (var ev in activeEvents.Values) return ev.TimeRemaining;
        return 0f;
    }
}
```

**`BaseGameEvent.cs`:**

```csharp
using UnityEngine;

public abstract class BaseGameEvent
{
    public abstract string DisplayName { get; }
    public abstract float Duration { get; }
    public float ElapsedTime { get; private set; }
    public float TimeRemaining => Mathf.Max(0f, Duration - ElapsedTime);
    public bool IsFinished => ElapsedTime >= Duration;

    public void Start()
    {
        ElapsedTime = 0f;
        OnStart();
    }
    public void Tick(float deltaTime)
    {
        ElapsedTime += deltaTime;
        OnTick(deltaTime);
    }
    public void End() => OnEnd();

    protected abstract void OnStart();
    protected abstract void OnTick(float deltaTime);
    protected abstract void OnEnd();
}
```

**`DroughtEvent.cs`:**

```csharp
public class DroughtEvent : BaseGameEvent
{
    public override string DisplayName => "Susza";
    public override float Duration => 120f;  // D-06: 120s hardcoded

    protected override void OnStart()
    {
        // No additional setup — ProductionBuilding queries IsActive<DroughtEvent>() in Update
    }

    protected override void OnTick(float deltaTime) { }

    protected override void OnEnd() { }
}
```

### Pattern 2: Unit Class Architecture (abstract + subclass)

**What:** One abstract `Unit` MonoBehaviour holding grid position + sprite + movement; thin subclasses for type identity.

**When to use:** Phase 1 has placeholder stats that will move to SO data in Phase 8 (`EnemyData`); abstract+subclass keeps the per-type identity (color, future combat) clean now without premature SO complexity.

**Example — `Unit.cs`:**

```csharp
// Source: Architecture inspired by existing Building.cs MonoBehaviour pattern
using UnityEngine;

public abstract class Unit : MonoBehaviour
{
    [Header("Grid Position")]
    public int gridX;
    public int gridY;

    [Header("Stats (placeholders — finalize Phase 3/13)")]
    [SerializeField] protected int maxHP = 10;
    [SerializeField] protected int currentHP = 10;

    [Header("Movement")]
    [SerializeField] protected float secondsPerCell = 0.6f;  // D-01

    // Movement state
    Vector2Int? targetCell;
    Vector3 startWorldPos;
    Vector3 endWorldPos;
    float moveT;       // 0..1
    bool isMoving;

    [SerializeField] protected SpriteRenderer spriteRenderer;

    protected virtual void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public abstract Color UnitColor { get; }   // Civilian gray, Warrior blue, Enemy red
    public abstract string TypeName { get; }   // For logs

    public virtual void Initialize(int x, int y)
    {
        gridX = x;
        gridY = y;
        transform.position = GridManager.Instance.GridToWorld(x, y);
        if (spriteRenderer != null) spriteRenderer.color = UnitColor;
        UpdateSortingOrder();
        GridManager.Instance.RegisterUnit(this, new Vector2Int(x, y));
    }

    public void MoveTo(Vector2Int target)
    {
        if (target.x == gridX && target.y == gridY) return;
        if (GridManager.Instance.IsCellOccupied(target.x, target.y))
        {
            Debug.LogWarning($"{TypeName}: cel ({target.x},{target.y}) zajęty przez budynek");
            return;
        }
        targetCell = target;
        startWorldPos = transform.position;
        endWorldPos = GridManager.Instance.GridToWorld(target.x, target.y);
        moveT = 0f;
        isMoving = true;
    }

    void Update()
    {
        if (!isMoving) return;
        moveT += Time.deltaTime / secondsPerCell;
        if (moveT >= 1f)
        {
            // Snap to target, commit grid pos, release/claim cell
            transform.position = endWorldPos;
            GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
            gridX = targetCell.Value.x;
            gridY = targetCell.Value.y;
            GridManager.Instance.RegisterUnit(this, new Vector2Int(gridX, gridY));
            UpdateSortingOrder();
            isMoving = false;
            targetCell = null;
        }
        else
        {
            transform.position = Vector3.Lerp(startWorldPos, endWorldPos, moveT);
            UpdateSortingOrder();   // Per-frame: smooth depth as unit travels
        }
    }

    void UpdateSortingOrder()
    {
        if (spriteRenderer == null) return;
        // Units above buildings (which use sortingOrder=0 by default per BuildingPrefab.prefab).
        // Diagonal-axis: lower (x+y) = closer to camera (south) = higher sortingOrder.
        // Constant 1000 ensures unconditional above-building rendering.
        int gw = GridManager.Instance.GetGridWidth();
        int gh = GridManager.Instance.GetGridHeight();
        spriteRenderer.sortingOrder = 1000 + (gw + gh) - (gridX + gridY);
    }

    void OnDestroy()
    {
        if (GridManager.Instance != null)
            GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
    }
}

public class Civilian : Unit
{
    public override Color UnitColor => Color.gray;
    public override string TypeName => "Cywil";
}
public class Warrior : Unit
{
    public override Color UnitColor => Color.blue;
    public override string TypeName => "Wojownik";
    protected override void Awake() { base.Awake(); maxHP = 50; currentHP = 50; }  // UNIT-02: higher HP than civ
}
public class Enemy : Unit
{
    public override Color UnitColor => Color.red;
    public override string TypeName => "Wróg";
}
```

### Pattern 3: GridManager extension for unit occupancy

**What:** Add `Dictionary<Vector2Int, Unit> unitOccupancy` to existing GridManager. Distinct from `bool[,] occupiedCells` (buildings).

**Code (additions to `GridManager.cs`):**

```csharp
// In GridManager.cs — add fields + 4 methods
private Dictionary<Vector2Int, Unit> unitOccupancy = new Dictionary<Vector2Int, Unit>();

public void RegisterUnit(Unit u, Vector2Int cell)
{
    if (unitOccupancy.ContainsKey(cell))
        Debug.LogWarning($"Komórka ({cell.x},{cell.y}) już zajęta przez jednostkę — nadpisuję");
    unitOccupancy[cell] = u;
}

public void UnregisterUnit(Vector2Int cell) => unitOccupancy.Remove(cell);

public bool IsCellOccupiedByUnit(Vector2Int cell) => unitOccupancy.ContainsKey(cell);

public Unit GetUnitAt(Vector2Int cell)
    => unitOccupancy.TryGetValue(cell, out var u) ? u : null;
```

**Key decision:** Phase 1 acceptance criterion #3 says "nie nakłada się z budynkami". This is enforced by `IsCellOccupied(x, y)` check in `MoveTo` (returns true if building-occupied — existing field). Unit-vs-unit overlap is NOT required by Phase 1 success criteria (CONTEXT explicitly defers pathfinding to Phase 2). The `unitOccupancy` dict exists for **Phase 2 pathfinding to query** ("which cells have units to avoid") and for editor menu spawn validation ("don't spawn on top of existing unit"). Phase 1 manual test: two units on same cell technically possible if both spawn → register overwrites with warning, but pathfinding will resolve in Phase 2.

### Pattern 4: Sprite generation (runtime Texture2D + Sprite.Create)

**What:** Generate colored square sprites at runtime — no PNG asset dependency.

**Example — in `UnitSpawner.cs`:**

```csharp
using UnityEngine;

public static class UnitSpawner
{
    static Sprite cachedSprite;

    public static T Spawn<T>(int gridX, int gridY) where T : Unit
    {
        GameObject go = new GameObject(typeof(T).Name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetUnitSprite();
        sr.sortingLayerName = "Default";   // Or "Units" if user adds layer

        T unit = go.AddComponent<T>();
        unit.Initialize(gridX, gridY);
        return unit;
    }

    static Sprite GetUnitSprite()
    {
        if (cachedSprite != null) return cachedSprite;

        // 32x32 white square; runtime color tint via SpriteRenderer.color = UnitColor
        int size = 32;
        Texture2D tex = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.filterMode = FilterMode.Point;  // Crisp pixel art look
        tex.Apply();

        // Pivot = center; pixelsPerUnit = 32 → 1 unit cell wide
        cachedSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                                     new Vector2(0.5f, 0.5f), 32f);
        return cachedSprite;
    }
}
```

**Sprite dimensions rationale:**
- 32 pixels at 32 PPU = 1 world unit wide
- GridManager.cellSize defaults to `1f` → sprite matches one cell visually
- `FilterMode.Point` = no blurring, crisp pixel look (matches debug aesthetic)
- Cached static sprite = no per-spawn allocation
- Color via `SpriteRenderer.color` (not per-texture) = same sprite reused across all types

### Pattern 5: Editor MenuItem (Spawn at Mouse)

**Code — `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs`:**

```csharp
// Source: Pattern from BuildingDataCreator.cs (existing MenuItem precedent)
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class UnitSpawnerMenu
{
    [MenuItem("Tools/Citadel/Spawn Civilian at Mouse")]
    public static void SpawnCivilianAtMouse() => SpawnAtMouse<Civilian>("Cywil");

    [MenuItem("Tools/Citadel/Spawn Warrior at Mouse")]
    public static void SpawnWarriorAtMouse() => SpawnAtMouse<Warrior>("Wojownik");

    [MenuItem("Tools/Citadel/Spawn Enemy at Mouse")]
    public static void SpawnEnemyAtMouse() => SpawnAtMouse<Enemy>("Wróg");

    [MenuItem("Tools/Citadel/Spawn Civilian at Mouse", true)]
    [MenuItem("Tools/Citadel/Spawn Warrior at Mouse", true)]
    [MenuItem("Tools/Citadel/Spawn Enemy at Mouse", true)]
    static bool ValidateSpawn() => Application.isPlaying;

    static void SpawnAtMouse<T>(string typeName) where T : Unit
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Spawn niedostępny",
                "Editor menu działa tylko w play mode (Press Play first)", "OK");
            return;
        }
        var grid = Object.FindFirstObjectByType<GridManager>();
        if (grid == null)
        {
            Debug.LogError("GridManager nie znaleziony w scenie");
            return;
        }

        // Get mouse position in the SceneView (where user moved mouse last)
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            Debug.LogError("Brak SceneView — otwórz Scene window");
            return;
        }

        // D-10: convert SceneView screen mouse to world
        Vector2 mouseScreen = Event.current != null
            ? Event.current.mousePosition
            : new Vector2(Screen.width / 2f, Screen.height / 2f);

        // Fallback: ask user for grid coords if mouse position unreliable
        // (Phase 1: simple — just use camera center via ScreenToGrid)
        Vector2Int cell = grid.ScreenToGrid(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));

        if (grid.IsCellOccupied(cell.x, cell.y))
        {
            Debug.LogWarning($"Komórka ({cell.x},{cell.y}) zajęta przez budynek");
            return;
        }
        UnitSpawner.Spawn<T>(cell.x, cell.y);
        Debug.Log($"Wyspawnowano {typeName} na ({cell.x},{cell.y})");
    }
}
#endif
```

**IMPORTANT — Editor MenuItem mouse pickup pitfall:** Unity's `MenuItem` actions run from the **Editor menu bar**, NOT from the SceneView context. `Event.current.mousePosition` only exists during `OnGUI`/`OnSceneGUI` callbacks — it's null when MenuItem is triggered. For reliable mouse-at-cursor behavior, you have two options:

1. **Practical (recommended for Phase 1)**: MenuItem spawns at camera center (`Camera.main.transform.position` → WorldToGrid). User clicks menu when camera is over the target area. Simple, no edge cases. Code above uses this.
2. **Full SceneView integration**: Implement an `EditorWindow` (like BuildingDataCreator) or a `[Shortcut(...)]` with `MouseOverWindow` query. More code, more edge cases. Phase 1 doesn't need this.

If the planner wants true mouse-cursor spawn, the alternative is a runtime debug spawn key (e.g., press `1`/`2`/`3` while in Play mode and the unit spawns under the mouse cursor via `Camera.main.ScreenPointToRay` — same as `GridManager.ScreenToGrid` already does for BuildingSystem at `BuildingSystem.cs:86`). Recommend exposing this path as an in-play `DebugSpawnInput` MonoBehaviour to complement the menu items, since the latter loses mouse context.

### Pattern 6: Runtime Raid button

**`RaidButtonHandler.cs`:**

```csharp
using UnityEngine;
using UnityEngine.UI;

public class RaidButtonHandler : MonoBehaviour
{
    [SerializeField] Button raidButton;
    [SerializeField] int enemyCount = 4;  // D-09: 3-5 hardcoded

    void Awake()
    {
        if (raidButton == null) raidButton = GetComponent<Button>();
        raidButton.onClick.AddListener(SpawnRaid);
    }

    void SpawnRaid()
    {
        GridManager grid = GridManager.Instance;
        int w = grid.GetGridWidth();
        int h = grid.GetGridHeight();

        for (int i = 0; i < enemyCount; i++)
        {
            Vector2Int edgeCell = GetRandomEdgeCell(w, h);
            if (grid.IsCellOccupied(edgeCell.x, edgeCell.y)) continue;  // Skip occupied
            Enemy e = UnitSpawner.Spawn<Enemy>(edgeCell.x, edgeCell.y);
            // D-09: each enemy walks to a random interior cell (no AI)
            Vector2Int dest = new Vector2Int(Random.Range(5, w - 5), Random.Range(5, h - 5));
            e.MoveTo(dest);
        }
        Debug.Log($"Wywołano raid: {enemyCount} wrogów spawned na krawędzi");
    }

    Vector2Int GetRandomEdgeCell(int w, int h)
    {
        int edge = Random.Range(0, 4);  // 0=top, 1=bottom, 2=left, 3=right
        return edge switch
        {
            0 => new Vector2Int(Random.Range(0, w), h - 1),
            1 => new Vector2Int(Random.Range(0, w), 0),
            2 => new Vector2Int(0, Random.Range(0, h)),
            _ => new Vector2Int(w - 1, Random.Range(0, h))
        };
    }
}
```

GridManager needs `public static GridManager Instance` accessor (currently a private singleton-like that needs promotion). Look at `BuildingSystem.cs:11` — GridManager is currently passed via `[SerializeField]` rather than `Instance`. The refactor should ADD a static Instance to GridManager (matching every other manager — `GameEventSystem`, `GameClock`, `GameManager`, `PopulationManager`, `ResourceManager`, `GameLog` all have it). This is a minor but important addition; current code accesses `gridManager` via field references (BuildingSystem) or `FindObjectOfType` (GridDebugDisplay, BuildingDataCreator).

### Anti-Patterns to Avoid

- **String compare for event identity (current bug).** `currentEventName == "Susza"` in ProductionBuilding.cs:33 is fragile. Replace with `IsActive<DroughtEvent>()`. Generic typing > runtime strings.
- **Removing legacy public fields without facade.** `isEventActive`/`currentEventName`/`eventTimeRemaining`/`StartDrought` are referenced by `ProductionBuilding`, `EventTimerDisplay`, AND `GameScene.unity:4133-4134` (serialized button binding). Removing them = scene asset breaks silently. Keep as computed getters/wrappers.
- **Per-frame allocation in Unit.Update.** Don't `new Vector2Int(...)` every frame — cache `targetCell` as nullable field (done in code sketch above). For 45 units this would be insignificant, but it's a project-wide pattern to avoid.
- **Storing `Type` as string for Dictionary key.** Use `typeof(T)` directly — generic constraint `where T : BaseGameEvent` is checked at compile time. `Dictionary<Type, ...>` with `typeof(T)` is the idiomatic .NET Strategy pattern.
- **Coroutines for movement when pause is needed.** Coroutines are convenient for one-shot animations but harder to interrupt or pause. Update-based with `Time.deltaTime` automatically respects `Time.timeScale = 0` (ESC pause). Phase 11 will need "sleeping" pauses too.
- **`FindObjectOfType<>` in hot paths.** Project already uses singleton `Instance` for managers. New Unit code should follow suit — call `GridManager.Instance.GridToWorld` not `FindObjectOfType<GridManager>().GridToWorld` every frame.
- **Using `FindObjectOfType` (deprecated in Unity 6).** Unity 6 deprecates `FindObjectOfType` in favor of `Object.FindFirstObjectByType<>` / `Object.FindAnyObjectByType<>`. Existing code uses `FindObjectOfType` (GridDebugDisplay.cs:21, BuildingDataCreator.cs:31). New code should use `Object.FindFirstObjectByType<>` — fixes deprecation warnings without breaking semantics. Don't change existing code in Phase 1 (out of scope), but the new editor menu code should use the modern API.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Movement interpolation | Custom math lerp | `Vector3.Lerp(start, end, t)` | Built-in, clamps t to [0,1], handles edge cases |
| Random edge cell selection | Custom edge formula struct | Switch on `Random.Range(0, 4)` + simple branch (see RaidButtonHandler) | 4 cases, no library helps |
| Singleton boilerplate | New custom singleton helper class | Follow existing pattern (`Instance` static + `Awake` null check + `Destroy(gameObject)`) | Consistency with codebase |
| Sprite generation | PNG image editor + Resources.Load | `Sprite.Create(Texture2D, Rect, pivot, ppu)` | Zero asset overhead for placeholder; existing precedent in GridDebugDisplay.cs:199 |
| Event dictionary | LINQ-heavy lookup | `Dictionary<Type, BaseGameEvent>` with `typeof(T)` key | O(1) lookup, idiomatic .NET |
| Sorting order management | Manual sortingLayer setup in inspector | Programmatic `sortingOrder = formula` per-unit in code | Auto-updates on move, no per-prefab config |

**Key insight:** Phase 1 is brownfield extension. The temptation is to introduce a beautiful new system (ECS-style component, pure SO architecture, custom event bus). DON'T. Match the existing patterns (`MonoBehaviour` + `Instance` singletons + `SerializeField`) exactly. The Strategy refactor is the ONLY new pattern this phase — minimize cognitive load on the rest.

## Runtime State Inventory

> Phase 1 is mixed: GameEventSystem refactor IS a renaming/restructuring of existing code, so a state inventory IS required.

| Category | Items Found | Action Required |
|----------|-------------|------------------|
| Stored data | None — game has no persistent storage (no Save/Load per PROJECT.md "Out of Scope") | None |
| Live service config | `GameScene.unity` (scene asset) **embeds the UnityEvent binding** to `GameEventSystem.StartDrought()` via `m_TargetAssemblyTypeName: GameEventSystem, Assembly-CSharp` and `m_MethodName: StartDrought` (lines 4133-4134). Scene asset is binary YAML referencing method by NAME, not via stable script ID. | **CODE EDIT:** Keep `public void StartDrought()` in refactored GameEventSystem.cs as compatibility wrapper. Do NOT remove. (NO data migration needed — scene asset stays untouched, just keeps working.) |
| OS-registered state | None (Unity application, no OS task registration) | None |
| Secrets/env vars | None (no env vars in scope) | None |
| Build artifacts | Unity `Library/`, `Temp/`, `Logs/` — these are auto-regenerated, but the existing `Library/` cache contains compiled assemblies referencing OLD GameEventSystem field layout (e.g., `currentEventName` as string field). After the field changes from `public string currentEventName = ""` to `public string currentEventName => GetActiveDisplayName()` (auto-property/getter), Unity will recompile and might invalidate scene asset serialization for that specific field. | **Verification step:** After refactor, open `GameScene.unity` in Editor, click on `GameEventSystem` GameObject, confirm Inspector still shows `Current Event` header — and that the button `Wywołaj suszę` works in Play mode. If Inspector shows missing field warning, the runtime is still OK (getter replaces field); explicit "Apply" of any inspector change forces reserialization. |

**Critical observation about scene binding:** Unity's UnityEvent serialization in scene assets stores `m_TargetAssemblyTypeName` (here: `GameEventSystem, Assembly-CSharp`) and `m_MethodName` (here: `StartDrought`). Both must match at runtime for the binding to resolve. If `StartDrought` is renamed, the button silently does nothing in Play mode (no error at edit time; only warning at click time if any). **Mitigation:** Keep `StartDrought()` as a compatibility wrapper — verified by code sketch above. Alternative would be to rebind the button in the scene editor manually, but that's error-prone for a 2-person team and risks breaking on git pull if one teammate forgets.

**Inspector field changes:** Converting `public bool isEventActive` (field) to `public bool isEventActive => activeEvents.Count > 0` (read-only property) MAY remove the field from the Inspector view. If the inspector previously showed `isEventActive: 0` as initial state (line 4271-4273 of GameScene.unity), this is just initial serialized value — Unity reads it once and the runtime overwrites via the getter. **No data migration needed**, but the scene file's serialized field values for `isEventActive`, `currentEventName`, `eventTimeRemaining` will become orphaned (no-op). Recommend: leave them in the scene file (no manual edit) — Unity auto-clears on next save.

## Common Pitfalls

### Pitfall 1: Scene asset binding silently breaks after method rename

**What goes wrong:** Renaming `StartDrought()` to `StartDroughtEvent()` (or removing it in favor of `StartEvent<DroughtEvent>()` only) breaks the `Wywołaj suszę` button. Unity scene asset stores the method name as a string — at edit time there is no error, but at click time the button does nothing.

**Why it happens:** UnityEvent persistent calls serialize `m_MethodName: StartDrought` directly (verified in GameScene.unity:4134). Unity reflects this at runtime to find the method. If the method doesn't exist (or signature changes — must be `void StartDrought()`), the binding silently fails (Unity may log a warning, but it's easy to miss).

**How to avoid:** Keep `public void StartDrought()` in refactored GameEventSystem.cs as a 1-line wrapper: `=> StartEvent<DroughtEvent>();`. Verified safe in code sketch above.

**Warning signs:** Click "Wywołaj suszę" button in Play mode → nothing in GameLog, no "Susza rozpoczęta!" log → binding broken.

### Pitfall 2: Events fired before subscribers attach

**What goes wrong:** `EventTimerDisplay.Start()` subscribes to `GameEventSystem.Instance.OnEventStarted`. If GameEventSystem.Awake() runs and fires an event before EventTimerDisplay.Start() runs (or if `OnEventStarted` is fired in `Awake` of GameEventSystem), the HUD never shows.

**Why it happens:** Unity script execution order — Awake() runs before Start() across all scripts. Order between Awake() calls is undefined without explicit `Script Execution Order` setup.

**How to avoid:** Don't fire events in Awake. The current code (and the refactor) only fires events from `StartEvent<T>()` calls (triggered by user button or auto-spawn), which happens long after Start(). Safe.

**Warning signs:** HUD timer doesn't appear during Susza → check console for null-ref errors from EventTimerDisplay or missing log message.

### Pitfall 3: Sorting order = 0 for new Unit GameObjects means they render BEHIND ground tiles

**What goes wrong:** Default SpriteRenderer.sortingOrder = 0. GridManager draws grid LineRenderers at `sortingOrder = -1`. Buildings render at `sortingOrder = 0` (default from BuildingPrefab.prefab L82). New unit at order 0 = same as buildings → Z-fighting / random order. Also a unit walking "south" should render above one walking "north" of it.

**Why it happens:** Isometric 2:1 means objects with smaller (x+y) sum are closer to the camera (toward south-east corner). Without explicit sorting, Unity uses sprite transparency sort (Y-axis), which may not match isometric depth.

**How to avoid:** Set sortingOrder per-unit in code: `1000 + (gridWidth + gridHeight) - (gridX + gridY)`. Constant 1000 = always above buildings. Subtracting (gridX + gridY) reverses: smaller sum → larger order → renders on top. Update sortingOrder on every move tick (cheap operation; spriteRenderer.sortingOrder is just an int set).

**Warning signs:** Unit walks "behind" a building it should walk in front of, or two units in front of each other render in wrong order.

### Pitfall 4: GridManager has no `Instance` static — new code can't call `GridManager.Instance.GridToWorld`

**What goes wrong:** Every other manager in the project has `public static X Instance { get; private set; }` (GameEventSystem, GameClock, GameManager, etc.). GridManager doesn't (verified by reading GridManager.cs in full — no Instance declaration). New Unit/UnitSpawner code requires `GridManager.Instance` but Awake-time access will null-ref.

**Why it happens:** Original code passed GridManager via SerializeField in BuildingSystem.cs:11 + scene asset. New code from many call sites needs static accessor.

**How to avoid:** Add to GridManager.cs:
```csharp
public static GridManager Instance { get; private set; }
void Awake() {
    if (Instance == null) Instance = this;
    else Destroy(gameObject);
}
```
AND add the `Awake()` to GridManager (currently only has `Start()` at line 15 — needs new `Awake()` BEFORE Start so that Start can still do its thing). This is a small change with NO breaking impact on existing callsites.

**Warning signs:** Compile-time error `'GridManager' does not contain a definition for 'Instance'` when implementing the Unit/UnitSpawner code.

### Pitfall 5: Coroutines pause silently when GameObject is disabled

**What goes wrong:** If we use Coroutines for movement (alternative to Update-based), disabling the Unit GameObject (e.g., when "in building" during Phase 4-6 hide/defend mechanic) silently stops the coroutine. When the unit re-enables, it doesn't resume.

**Why it happens:** Unity coroutine lifecycle is tied to MonoBehaviour enabled state. `StopCoroutine` is implicit on disable.

**How to avoid:** Use Update-based interpolation (D-02 recommendation, our agreement). Update naturally doesn't run when GameObject is disabled (which is the desired behavior — paused, not lost). When re-enabled, `Update()` resumes from current `moveT` value.

**Warning signs:** Will only manifest in Phase 4+ if you'd chosen coroutines. Future-proofing now avoids the regression.

### Pitfall 6: Sprite.Create without Texture2D.Apply() shows blank

**What goes wrong:** Forgetting `tex.Apply()` after `SetPixels` results in a transparent/uninitialized sprite. Unit appears invisible.

**Why it happens:** `SetPixels` modifies CPU-side array; `Apply()` uploads to GPU. Without Apply, sprite samples uninitialized memory.

**How to avoid:** Always call `tex.Apply()` before `Sprite.Create`. Verified in code sketch above. Already done correctly in GridDebugDisplay.cs:212.

**Warning signs:** Unit GameObjects exist in hierarchy, position is correct, but nothing visible in Scene/Game view.

### Pitfall 7: Unity 6 `FindObjectOfType` deprecation

**What goes wrong:** Unity 6 marks `FindObjectOfType<T>()` as obsolete (warning, not error). New code adds more warnings to the build log, making real warnings harder to spot.

**Why it happens:** Unity 6 introduced `FindFirstObjectByType<T>()` / `FindAnyObjectByType<T>()` as faster, clearer replacements.

**How to avoid:** In NEW Phase 1 code (UnitSpawnerMenu, RaidButtonHandler), use `Object.FindFirstObjectByType<GridManager>()`. Leave existing code unchanged (out of scope to refactor those too).

**Warning signs:** `'Object.FindObjectOfType<T>()' is obsolete: 'Object.FindObjectOfType has been deprecated...'` in console.

## Code Examples

Verified patterns from official sources and existing codebase:

### Vector3.Lerp for smooth movement (Update-based)

```csharp
// Source: Unity 6 Scripting API (https://docs.unity3d.com/ScriptReference/Vector3.Lerp.html)
// Adapted with t-tracking pattern from Game Dev Beginner Lerp guide
void Update()
{
    if (!isMoving) return;
    moveT += Time.deltaTime / secondsPerCell;
    moveT = Mathf.Clamp01(moveT);
    transform.position = Vector3.Lerp(startWorldPos, endWorldPos, moveT);
    if (moveT >= 1f) { /* snap, update grid pos */ isMoving = false; }
}
```

### Sprite.Create at runtime (matches GridDebugDisplay precedent)

```csharp
// Source: existing GridDebugDisplay.cs lines 199-214 (project convention)
Texture2D tex = new Texture2D(32, 32);
Color[] pixels = new Color[32 * 32];
for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
tex.SetPixels(pixels);
tex.filterMode = FilterMode.Point;
tex.Apply();
Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
```

### MenuItem validate-callback pattern (Play-mode only)

```csharp
// Source: Unity 6 ScriptingAPI MenuItem validation overload
[MenuItem("Tools/Citadel/Spawn Civilian at Mouse", true)]
static bool ValidateSpawn() => Application.isPlaying;
// The 'true' second arg marks this as the validation method for the menu item above it
```

### Dictionary<Type, T> generic Strategy storage

```csharp
// Source: .NET Strategy pattern idiom (https://learn.microsoft.com/dotnet/csharp/programming-guide/generics)
private readonly Dictionary<Type, BaseGameEvent> activeEvents = new Dictionary<Type, BaseGameEvent>();
public bool IsActive<T>() where T : BaseGameEvent => activeEvents.ContainsKey(typeof(T));
public T GetActive<T>() where T : BaseGameEvent
    => activeEvents.TryGetValue(typeof(T), out var ev) ? (T)ev : null;
public bool StartEvent<T>() where T : BaseGameEvent, new()
{
    if (activeEvents.Count > 0) return false;  // EVT-06
    var ev = new T();
    activeEvents[typeof(T)] = ev;
    return true;
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `GameEventSystem.StartDrought()` hardcoded | Generic `StartEvent<DroughtEvent>()` Strategy | This Phase 1 refactor | EVT-01 satisfied; Phase 5 adds RaidEvent trivially |
| `currentEventName == "Susza"` string compare | `IsActive<DroughtEvent>()` typed check | This Phase 1 refactor | Refactor target — D-04 |
| `FindObjectOfType<T>()` | `Object.FindFirstObjectByType<T>()` | Unity 6 (released 2024) | Project uses FindObjectOfType (existing code); we use FindFirstObjectByType for NEW code only |
| Population as abstract number (no GameObject) | Cywil as GameObject (Phase 1+) | This milestone | UNIT-01 satisfied; PopulationManager numbers persist for now (cywile w/o GameObject = work pool; cywile w/ GameObject = visible defenders/workers in defense scenarios — full integration is Phase 6) |
| Hardcoded production pause logic with strings | Typed query on event system | This Phase 1 refactor | ProductionBuilding.cs:31-41 → 1-2 lines using IsActive<DroughtEvent>() |

**Deprecated/outdated:**
- `FindObjectOfType<T>()` — Unity 6 prefers `FindFirstObjectByType<T>()` for new code
- `GameEventSystem.StartDrought()` direct interface — kept as compatibility wrapper only; new code uses `StartEvent<DroughtEvent>()`
- String-based event identification — replaced by Type-based

## Open Questions

1. **Should the editor MenuItem use SceneView mouse or fall back to camera center?**
   - What we know: `Event.current.mousePosition` only valid in OnGUI/OnSceneGUI, not from a global MenuItem.
   - What's unclear: Whether the team prefers a clunkier always-works fallback (camera center) or a more elegant SceneView integration (more code).
   - Recommendation: **Camera center for Phase 1** (simple). If the team wants mouse-precise, add a parallel runtime debug spawn (press `1`/`2`/`3` to spawn under mouse cursor in Play mode). Defer the polished editor experience to a Phase 13 "developer tools polish" task.

2. **Should `GridManager.Instance` be added now (touches existing files) or scope this only to additions?**
   - What we know: Every other manager has `Instance`; GridManager doesn't.
   - What's unclear: Strict policy on touching existing files.
   - Recommendation: **Add `Instance` to GridManager** (3 lines: static field + Awake init). Phase 1 needs it for Unit code to be clean. This is a minimal, well-bounded change that makes everything downstream simpler. Alternative (pass GridManager via SerializeField on every Unit) is significantly worse for Phase 1.

3. **Should `Unit` HP/damage fields exist in Phase 1 even though combat is Phase 3?**
   - What we know: Success criteria 5 doesn't require working combat, but BAL-01 (Phase 13) demands SerializeField stats.
   - What's unclear: Whether placeholder fields create code rot.
   - Recommendation: **Add `maxHP`/`currentHP` SerializeField placeholders now** (initial values 10/10 default, 50/50 for Warrior to satisfy UNIT-02 "wyższe HP niż cywil"). No attack logic. Warrior > Civilian HP delta is observable in inspector. Future-proof and satisfies UNIT-02 acceptance criterion.

4. **GameLog.cs catches ALL Debug.Log calls (line 28-34) — refactor logs survive?**
   - What we know: GameLog hooks `Application.logMessageReceived` and shows the LAST log line in UI (line 41-43).
   - What's unclear: Do refactored Debug.Log strings ("Susza rozpoczęta!", "Susza zakończona!") need to be byte-identical? CONTEXT D-08 says "ten same logi".
   - Recommendation: **Preserve exact strings** in DroughtEvent.cs lifecycle and in GameEventSystem.StartEvent / EndEvent generic methods. Log format from old code: `"SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty."` and `"Susza zakończona!"`. New: emit BOTH the generic `$"{ev.DisplayName} rozpoczęta!"` AND a per-event detail log from DroughtEvent.OnStart(). Or accept slight wording change — user verification in /gsd:execute-phase 1 manual test will catch.

5. **Unity 6 deprecation: `Object.FindObjectOfType` warnings appear after Phase 1 commits?**
   - What we know: New code uses `FindFirstObjectByType`. Existing code (GridDebugDisplay, BuildingDataCreator) uses `FindObjectOfType`.
   - What's unclear: Whether the warnings will burden the team.
   - Recommendation: **Accept warnings in existing code for Phase 1**. Add a TODO in CONTEXT.md (or as a deferred chore) to migrate in a separate refactor pass. Not Phase 1 scope.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| Unity Editor | All Phase 1 work (Editor + Play mode testing) | ✓ (verified by `ProjectSettings/ProjectVersion.txt`) | 6000.2.7f2 | — |
| C# compiler (mono/IL2CPP via Unity) | All script compilation | ✓ (bundled with Unity) | net standard 2.1 | — |
| Existing scene `GameScene.unity` | Manual testing of Susza button, raid button | ✓ (verified at `Assets/Scenes/GameScene.unity`) | — | — |
| Existing `BuildingPrefab.prefab` | Reference for sprite sorting order baseline | ✓ (`Assets/Prefabs/BuildingPrefab.prefab`) | — | — |

**Missing dependencies with no fallback:** None.

**Missing dependencies with fallback:** None.

**No external services or PNG assets required for Phase 1.** Runtime sprite generation eliminates the need for new PNG files in Assets. Optional: if team prefers PNGs, create `Assets/Resources/UnitSprites/{Civilian,Warrior,Enemy}.png` (32×32, white, pivot center). Code can fall back to runtime if `Resources.Load<Sprite>` returns null.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | **None** — no Unity Test Framework set up; project uses manual Editor Play-mode testing exclusively (verified by absence of `Assets/Tests/` directory and no NUnit refs in `Assets/Scripts`) |
| Config file | None — see Wave 0 |
| Quick run command | `Manual: Press Play in Unity Editor; observe GameScene` |
| Full suite command | `Manual: 5-criterion checklist below in /gsd:verify-work` |

### Phase Requirements → Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| UNIT-01 | Cywil GameObject visible on grid with grid position fields | manual-only | `Editor: Tools > Citadel > Spawn Civilian at Mouse; observe gray square spawn` | N/A (no automation) |
| UNIT-02 | Wojownik GameObject (blue) with higher HP than civilian (inspector check) | manual-only | `Spawn Warrior, inspector shows maxHP=50; spawn Civilian, inspector shows maxHP=10` | N/A |
| UNIT-03 | Enemy GameObject (red) visible on grid | manual-only | `Editor menu Spawn Enemy at Mouse, observe red square` | N/A |
| UNIT-04 | Movement is smooth linear lerp 0.6s/cell | manual-only | `In Play: spawn unit, call MoveTo via debug → stopwatch ~0.6s per cell; visually smooth, no teleport` | N/A |
| UNIT-05 | Unit cannot spawn/move onto building-occupied cell | manual-only | `Build a Sawmill at (10,10), try editor menu spawn at (10,10) → warning + no spawn` | N/A |
| EVT-01 | Strategy pattern present: BaseGameEvent abstract, DroughtEvent subclass | manual-only | `Open Events/BaseGameEvent.cs and Events/DroughtEvent.cs in IDE; verify abstract class + override OnStart/Tick/End` | N/A |
| EVT-02 | Susza regression-free: 120s, log, HUD timer, button works | manual-only | `Press "Wywołaj suszę" button in GameScene Play mode; HUD timer counts 02:00→00:00; GameLog shows "Susza rozpoczęta!"; Pole Zboża stops producing for full 120s` | N/A |

### Sampling Rate
- **Per task commit:** Unity Editor → File > Save Project → Press Play → smoke check (no console errors at scene load)
- **Per wave merge:** Manual play-through of affected features (e.g., Susza button still works after event refactor)
- **Phase gate:** Full 5-criterion checklist from ROADMAP.md §"Phase 1 Success Criteria" green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] **No automated test infrastructure exists.** Setting up Unity Test Framework is OUT OF SCOPE for Phase 1 (would be a separate phase if desired). Project relies on manual Play-mode testing per CLAUDE.md Constraints ("Manualnie testowane w Unity Editor (play mode), brak automated tests" — STATE.md Notes).
- [ ] **Recommend**: create `tests/phase-1-manual-checklist.md` artifact during `/gsd:plan-phase` listing the 5 ROADMAP success criteria as a verifier checklist for `/gsd:verify-work`. NOT a code test file — just a structured checklist the verifier walks through.

*(Note: No Unity Test Framework gaps because the project explicitly chose manual testing. If the planner wants to introduce UTF in a future phase, it would be a dedicated task — for Phase 1, accept the project convention.)*

### Manual Verification Checklist (for /gsd:verify-work)

These 5 verifications correspond to ROADMAP success criteria. The verifier MUST observe all 5 in Unity Editor Play mode before marking Phase 1 complete:

1. **Spawn checks (covers UNIT-01/02/03):**
   - In Play mode: `Tools > Citadel > Spawn Civilian at Mouse` → gray square GameObject appears (inspector shows Civilian, gridX/Y set, maxHP/currentHP placeholder)
   - Repeat for Warrior (blue, higher maxHP than civilian) and Enemy (red)
   - Press "Wywołaj raid" button (new) → N (3-5) red squares spawn at random edge of map

2. **Movement smooth lerp (covers UNIT-04):**
   - Spawn one Civilian. Via debug means (e.g., second key/button), call `MoveTo(new Vector2Int(x, y))` where target is 5 cells away
   - Observe smooth interpolated motion (NO teleport)
   - Time the per-cell duration with stopwatch: should be ≈ 0.6s per cell (5 cells = ~3s)
   - Mid-move: trigger another MoveTo to a different cell → unit smoothly redirects from current interpolated position (no teleport back to grid-snap)

3. **Grid occupancy (covers UNIT-05):**
   - Build a Sawmill at grid (10,10) (existing building system)
   - Try `Tools > Citadel > Spawn Civilian at Mouse` with camera centered on (10,10) → see warning "Komórka (10,10) zajęta przez budynek" + no GameObject spawned
   - Move existing Civilian via MoveTo(10, 10) → similarly blocked with warning

4. **Susza regression (covers EVT-02):**
   - Press existing "Wywołaj suszę" button in Game UI
   - GameLog (bottom of HUD) shows "Susza rozpoczęta!" (or equivalent — exact wording per D-08 may vary slightly but must be human-readable and mention Susza)
   - HUD timer displays `SUSZA 02:00 (brak produkcji!)` and counts down second by second
   - Pole Zboża that was producing stops; check ResourceManager.zboze field — value should NOT increase for 120s
   - After 120s: GameLog shows "Susza zakończona!"; HUD timer hides; Pole Zboża resumes production
   - Production resumes naturally (no scene reload needed)

5. **Strategy framework correctness (covers EVT-01):**
   - Open `Assets/Scripts/Events/BaseGameEvent.cs` in IDE → verify it is an abstract class with abstract methods `OnStart()`, `OnTick(float)`, `OnEnd()`
   - Open `Assets/Scripts/Events/DroughtEvent.cs` → verify it extends `BaseGameEvent` and overrides the lifecycle methods
   - Open `Assets/Scripts/Production/ProductionBuilding.cs` → verify the string compare `currentEventName == "Susza"` is REPLACED with `GameEventSystem.Instance.IsActive<DroughtEvent>()`
   - Optional grep check: `Grep "currentEventName ==" Assets/Scripts` should return zero matches (no string compares remain)

### Acceptance evidence
- 5-criterion checklist all-green = ready for `/gsd:verify-work` and commit `feat: phase 1 - units + event framework refactor` (per STATE.md Notes line 122).
- Screenshots (optional but useful): 1 of unit spawning, 1 of unit mid-move (smooth pos), 1 of Susza HUD timer, 1 of inspector showing Warrior with maxHP=50 vs Civilian with maxHP=10.

## Sources

### Primary (HIGH confidence)
- **Existing project code** (read in full, verified at commit 12c2f4a):
  - `Assets/Scripts/Events/GameEventSystem.cs` (72 lines)
  - `Assets/Scripts/Production/ProductionBuilding.cs` (79 lines)
  - `Assets/Scripts/UI/EventTimerDisplay.cs` (57 lines)
  - `Assets/Scripts/Grid/GridManager.cs` (177 lines)
  - `Assets/Scripts/Buildings/Building.cs` (79 lines)
  - `Assets/Scripts/Buildings/BuildingData.cs` (34 lines)
  - `Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs` (169 lines)
  - `Assets/Scripts/Buildings/BuildingSystem.cs` (509 lines)
  - `Assets/Scripts/UI/HUDController.cs`, `GameLog.cs`, `ClockDisplay.cs`
  - `Assets/Scripts/Core/PopulationManager.cs`, `ResourceManager.cs`, `GameClock.cs`, `GameManager.cs`, `CameraController.cs`
  - `Assets/Scripts/Grid/GridDebugDisplay.cs` (235 lines — sprite generation reference)
- **`Assets/Scenes/GameScene.unity`** lines 4115-4275 — verified UnityEvent button binding to `StartDrought` method
- **`Assets/Prefabs/BuildingPrefab.prefab`** lines 80-93 — verified default `m_SortingOrder: 0` for buildings
- **`ProjectSettings/ProjectVersion.txt`** — Unity 6000.2.7f2 verified
- **Phase planning artifacts:**
  - `.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md`
  - `.planning/REQUIREMENTS.md`
  - `.planning/ROADMAP.md`
  - `.planning/STATE.md`
  - `.planning/PROJECT.md`
  - `.planning/config.json`
- **CLAUDE.md** — project constraints

### Secondary (MEDIUM confidence)
- [Unity 6.2 Manual — 2D renderer sorting](https://docs.unity3d.com/6000.2/Documentation/Manual/2d-renderer-sorting.html) — confirmed sortingOrder behavior for 2D
- [Unity 6.2 Manual — Custom Sorting Axis for Isometric Tilemaps](https://docs.unity3d.com/6000.2/Documentation/Manual/tilemaps/work-with-tilemaps/isometric-tilemaps/renderer/sort-sprites-custom-sorting-axis.html) — isometric sort axis = (1, 1, 0) or (1, -0.26, 0); we use programmatic per-unit sortingOrder which is independent of axis settings
- [Game Dev Beginner — The right way to Lerp in Unity (with examples)](https://gamedevbeginner.com/the-right-way-to-lerp-in-unity-with-examples/) — confirmed Update-based + t-tracking is canonical for grid movement
- [Unity ScriptReference — Vector3.Lerp](https://docs.unity3d.com/ScriptReference/Vector3.Lerp.html) — API signature + clamp behavior

### Tertiary (LOW confidence)
- [Unity Discussions — Lerp vs Coroutine](https://forum.unity.com/threads/lerp-vs-coroutine.213138/) — community forum; consensus matches our recommendation but not authoritative

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — Unity 6 verified by ProjectVersion.txt; all APIs in code sketches are built-in and verified against existing project usage
- Architecture: HIGH — All patterns shown in code sketches map directly to existing project patterns (MonoBehaviour singletons + SerializeField + Editor MenuItem); brownfield baseline read in full
- Pitfalls: HIGH — Scene asset binding pitfall verified by reading `GameScene.unity:4115-4144` directly; sorting order pitfall verified by reading BuildingPrefab.prefab default values

**Negative claims verified:**
- "No test framework exists" — verified by `Glob: Assets/**/Tests/**/*.cs` returning no files AND `Glob: Assets/Tests/**/*` returning no files
- "GridManager has no Instance" — verified by full read of GridManager.cs (177 lines, no `static Instance` declaration)
- "Only 2 external callsites for GameEventSystem state fields" — verified by grep of `currentEventName|isEventActive|StartDrought|OnEventStarted|OnEventEnded|OnEventTick|eventTimeRemaining|GetEventTimerText` across `Assets/Scripts/` — only matches in: GameEventSystem.cs (self), ProductionBuilding.cs (lines 31, 33), EventTimerDisplay.cs (lines 13-14, 22, 44, 53-54), AND the scene asset (StartDrought button binding)
- "Project skills directory does not exist" — verified by `Glob: .claude/skills/**/*` and `.agents/skills/**/*` returning no files

**Research date:** 2026-05-28
**Valid until:** 2026-06-27 (30 days — stable Unity 6 platform, codebase frozen at 12c2f4a)
