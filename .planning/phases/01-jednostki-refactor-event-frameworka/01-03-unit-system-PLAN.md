---
phase: 01-jednostki-refactor-event-frameworka
plan: 03
type: execute
wave: 1
depends_on:
  - 01
files_modified:
  - Assets/Scripts/Grid/GridManager.cs
  - Assets/Scripts/Units/Unit.cs
  - Assets/Scripts/Units/Civilian.cs
  - Assets/Scripts/Units/Warrior.cs
  - Assets/Scripts/Units/Enemy.cs
  - Assets/Scripts/Units/UnitSpawner.cs
autonomous: true
requirements:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
  - UNIT-05
requirements_addressed:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
  - UNIT-05
must_haves:
  truths:
    - "Civilian / Warrior / Enemy can be spawned as visible GameObjects via UnitSpawner.Spawn<T>(gridX, gridY) — each rendered as a 32px colored square (gray/blue/red)"
    - "Warrior has maxHP=50, Civilian has maxHP=10 (visible in inspector — UNIT-02 'wyższe HP niż cywil')"
    - "Calling unit.MoveTo(target) interpolates smoothly via Update-based Vector3.Lerp at 0.6 seconds per cell"
    - "Mid-move re-MoveTo redirects from current interpolated position (no teleport)"
    - "Attempting to spawn or MoveTo onto a building-occupied cell logs a Polish warning and is blocked (UNIT-05)"
    - "Unit sortingOrder = 1000 + (gridWidth + gridHeight) - (gridX + gridY) — units always render above buildings (which use sortingOrder=0)"
    - "Unit registers itself in GridManager.unitOccupancy on Initialize and updates registration after every move tick"
  artifacts:
    - path: "Assets/Scripts/Units/Unit.cs"
      provides: "Abstract Unit MonoBehaviour with grid pos + lerp movement + sortingOrder"
      contains: "public abstract class Unit : MonoBehaviour"
    - path: "Assets/Scripts/Units/Civilian.cs"
      provides: "Concrete Civilian subclass — gray, maxHP=10"
      contains: "public class Civilian : Unit"
    - path: "Assets/Scripts/Units/Warrior.cs"
      provides: "Concrete Warrior subclass — blue, maxHP=50"
      contains: "public class Warrior : Unit"
    - path: "Assets/Scripts/Units/Enemy.cs"
      provides: "Concrete Enemy subclass — red, maxHP=20"
      contains: "public class Enemy : Unit"
    - path: "Assets/Scripts/Units/UnitSpawner.cs"
      provides: "Static factory: SpawnUnit<T>(gridX, gridY) creates GameObject + SpriteRenderer + runtime sprite + registers"
      contains: "public static T Spawn<T>(int gridX, int gridY) where T : Unit"
    - path: "Assets/Scripts/Grid/GridManager.cs"
      provides: "Forward-declaration placeholder REMOVED (real Unit class now exists)"
      contains: "Dictionary<Vector2Int, Unit> unitOccupancy"
  key_links:
    - from: "Unit.Initialize(x, y)"
      to: "GridManager.Instance.RegisterUnit + GridToWorld"
      via: "Sets transform.position, color, sortingOrder, registers cell occupancy"
      pattern: "GridManager\\.Instance\\.RegisterUnit"
    - from: "Unit.Update() lerp"
      to: "transform.position interpolation + sortingOrder recompute"
      via: "moveT += Time.deltaTime / secondsPerCell; Vector3.Lerp"
      pattern: "moveT \\+= Time\\.deltaTime / secondsPerCell"
    - from: "Unit.MoveTo(target)"
      to: "GridManager.IsCellOccupied(target.x, target.y)"
      via: "Pre-check building occupancy; log warning + return if blocked (UNIT-05)"
      pattern: "GridManager\\.Instance\\.IsCellOccupied"
    - from: "UnitSpawner.Spawn<T>"
      to: "Sprite.Create cached Texture2D"
      via: "Static cached 32×32 white sprite; per-unit color via SpriteRenderer.color = UnitColor"
      pattern: "Sprite\\.Create"
---

<objective>
Create the Unit class hierarchy (abstract Unit + Civilian/Warrior/Enemy subclasses), the UnitSpawner factory with runtime-generated sprite, and finalize the Unit forward-declaration cleanup in GridManager. This is the core of UNIT-01..05.

Purpose: Establish visible physical units on the grid with smooth 0.6s/cell linear lerp movement, distinct colors (gray/blue/red), placeholder HP fields (Warrior > Civilian for UNIT-02), and grid-occupancy blocking against buildings (UNIT-05).

Output:
- 5 NEW files under `Assets/Scripts/Units/` (Unit, Civilian, Warrior, Enemy, UnitSpawner)
- DELETION of the temporary forward declaration of `Unit` placed in GridManager.cs by Plan 01
</objective>

<execution_context>
- Wave 1 parallel sibling: Plan 02 (event refactor) — disjoint folders, no conflict
- Plan 05 (Editor MenuItems + RaidButton) depends on this plan
- Plan 06 (manual checklist + verify) depends on this plan
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@Assets/Scripts/Grid/GridManager.cs
@Assets/Scripts/Buildings/Building.cs
@Assets/Scripts/Grid/GridDebugDisplay.cs

<interfaces>
<!-- GridManager API used by Unit/UnitSpawner (added by Plan 01) -->
- public static GridManager Instance
- public Vector3 GridToWorld(int x, int y)                      // iso 2:1 — center of cell
- public Vector2Int WorldToGrid(Vector3 worldPos)
- public Vector2Int ScreenToGrid(Vector3 screenPosition)
- public bool IsCellOccupied(int x, int y)                      // building-occupied OR out-of-bounds
- public int GetGridWidth() / GetGridHeight() / GetCellSize()
- public void RegisterUnit(Unit u, Vector2Int cell)
- public void UnregisterUnit(Vector2Int cell)
- public bool IsCellOccupiedByUnit(Vector2Int cell)
- public Unit GetUnitAt(Vector2Int cell)

<!-- Reference building sortingOrder (verified by RESEARCH.md): -->
- BuildingPrefab.prefab default sortingOrder = 0 (units must render above → use 1000+ base)

<!-- Sprite generation reference: GridDebugDisplay.cs:199-214 (existing project pattern) -->
- Texture2D(32, 32) → SetPixels(Color[]) → Apply() → Sprite.Create(tex, Rect, pivot=(0.5,0.5), ppu=32f)

<!-- Iso convention: GridToWorld((x-y)*0.5, (x+y)*0.25) — "south" units have smaller (x+y) sum and render IN FRONT -->
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 3.1: Create abstract Unit base class</name>
  <files>Assets/Scripts/Units/Unit.cs</files>
  <read_first>
    - Assets/Scripts/Grid/GridManager.cs (lines containing `Instance`, `GridToWorld`, `IsCellOccupied`, `RegisterUnit`, `UnregisterUnit`, `GetGridWidth`, `GetGridHeight`)
    - Assets/Scripts/Buildings/Building.cs (FULL — pattern reference for MonoBehaviour structure: gridX/gridY fields, Initialize, SpriteRenderer cached)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 2: Unit Class Architecture" lines 316-440 (full code sketch)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pitfall 3" lines 713-722 (sortingOrder formula rationale)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pitfall 5" lines 741-749 (why Update-based instead of Coroutine)
  </read_first>
  <action>
    Create folder `Assets/Scripts/Units/` if it doesn't exist (Unity will auto-detect; just create the file with that path).

    Create NEW file `Assets/Scripts/Units/Unit.cs` with EXACTLY this content:

    ```csharp
    using UnityEngine;

    /// <summary>
    /// Abstract base for all physical grid units (Civilian / Warrior / Enemy).
    /// Owns: grid position (gridX, gridY), placeholder HP fields, smooth Update-based linear lerp
    /// movement (0.6s per cell — D-01), sortingOrder management vs buildings, and registration
    /// in GridManager.unitOccupancy.
    /// Phase 1 has no combat — HP fields are SerializeField placeholders so UNIT-02 (Warrior > Civilian HP)
    /// is observable in inspector; full combat logic lands in Phase 3.
    /// </summary>
    public abstract class Unit : MonoBehaviour
    {
        [Header("Grid Position")]
        public int gridX;
        public int gridY;

        [Header("Stats (placeholder — Phase 3 combat)")]
        [SerializeField] public int maxHP = 10;
        [SerializeField] public int currentHP = 10;

        [Header("Movement (D-01)")]
        [SerializeField] protected float secondsPerCell = 0.6f;

        [Header("Rendering")]
        [SerializeField] protected SpriteRenderer spriteRenderer;

        // === Movement state (Update-based lerp — D-02) ===
        Vector2Int? targetCell;
        Vector3 startWorldPos;
        Vector3 endWorldPos;
        float moveT;        // 0..1
        bool isMoving;

        /// <summary>Color for runtime sprite tint — gray Civilian, blue Warrior, red Enemy.</summary>
        public abstract Color UnitColor { get; }

        /// <summary>Polish display name for logs (e.g. "Cywil", "Wojownik", "Wróg").</summary>
        public abstract string TypeName { get; }

        protected virtual void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Position the unit on the grid, tint sprite, register occupancy.
        /// Called by UnitSpawner after AddComponent — NOT idempotent (subsequent calls overwrite).
        /// </summary>
        public virtual void Initialize(int x, int y)
        {
            gridX = x;
            gridY = y;
            transform.position = GridManager.Instance.GridToWorld(x, y);
            if (spriteRenderer != null)
                spriteRenderer.color = UnitColor;
            UpdateSortingOrder();
            GridManager.Instance.RegisterUnit(this, new Vector2Int(x, y));
        }

        /// <summary>
        /// Begin smooth lerp from current position toward the target cell.
        /// Blocks (logs warning + returns) if target is building-occupied (UNIT-05).
        /// Phase 1 does NOT block unit-vs-unit overlap — pathfinding in Phase 2 handles that.
        /// Mid-move re-call: redirects from CURRENT interpolated position (no teleport back).
        /// </summary>
        public void MoveTo(Vector2Int target)
        {
            if (target.x == gridX && target.y == gridY) return;

            // UNIT-05: cannot enter building-occupied cell
            if (GridManager.Instance.IsCellOccupied(target.x, target.y))
            {
                Debug.LogWarning($"{TypeName}: cel ({target.x},{target.y}) zajęty przez budynek");
                return;
            }

            // Phase 1 lerp setup: start from CURRENT world pos (preserves mid-move smoothness when re-called)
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
                // Snap to target, commit grid pos, swap occupancy registration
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
                UpdateSortingOrder();  // Per-tick depth update — cheap int set
            }
        }

        /// <summary>
        /// Iso depth: smaller (gridX + gridY) = closer to south camera = renders ON TOP.
        /// Constant 1000 ensures units always render above buildings (sortingOrder=0 default per BuildingPrefab.prefab L82).
        /// </summary>
        void UpdateSortingOrder()
        {
            if (spriteRenderer == null) return;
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
    ```

    Notes:
    - **Update-based, not Coroutine** — Pitfall 5: coroutines stop silently when GameObject is disabled (Phase 11 sleeping units will rely on Update's natural pause).
    - **Per-tick UpdateSortingOrder** — cheap (int assignment). Recomputed mid-lerp to give smooth depth ordering as units cross diagonals.
    - **No unit-vs-unit blocking in MoveTo** — Phase 1 scope. UnitTracker registration exists to enable Phase 2 pathfinding queries.
    - **`maxHP`/`currentHP` exposed `public`** — Phase 3 combat will read/write these; for now they are inspector-visible placeholder fields used to satisfy UNIT-02 (Warrior > Civilian HP comparison observable in inspector).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + Unity compile + play-mode behavior covered in Plan 05 / Plan 06.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Units/Unit.cs` exists
    - `grep -c "public abstract class Unit : MonoBehaviour" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public int gridX" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public int gridY" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public int maxHP" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public int currentHP" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "protected float secondsPerCell = 0.6f" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public abstract Color UnitColor" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public abstract string TypeName" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public virtual void Initialize" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "public void MoveTo" Assets/Scripts/Units/Unit.cs` returns 1
    - `grep -c "moveT += Time.deltaTime / secondsPerCell" Assets/Scripts/Units/Unit.cs` returns 1 (lerp pattern)
    - `grep -c "GridManager.Instance.RegisterUnit" Assets/Scripts/Units/Unit.cs` returns at least 2 (Initialize + MoveTo arrival)
    - `grep -c "GridManager.Instance.UnregisterUnit" Assets/Scripts/Units/Unit.cs` returns at least 2 (MoveTo arrival swap + OnDestroy)
    - `grep -c "GridManager.Instance.IsCellOccupied" Assets/Scripts/Units/Unit.cs` returns 1 (UNIT-05 block)
    - `grep -c "zajęty przez budynek" Assets/Scripts/Units/Unit.cs` returns 1 (Polish warning string)
    - `grep -c "1000 + (gw + gh) - (gridX + gridY)" Assets/Scripts/Units/Unit.cs` returns 1 (sortingOrder formula)
    - File contains NO StartCoroutine call (Update-based per D-02, Pitfall 5)
    - Unity Editor compiles clean after this task (no errors — Civilian/Warrior/Enemy not yet created, but Unit is abstract so it compiles on its own)
  </acceptance_criteria>
  <done>
    Unit abstract base class exists with grid position, HP placeholders, Update-based 0.6s/cell lerp, sortingOrder formula, building-occupancy block, GridManager unit registration. UNIT-04 and UNIT-05 are framework-satisfied; subclasses follow in Task 3.2.
  </done>
</task>

<task type="auto">
  <name>Task 3.2: Create Civilian / Warrior / Enemy concrete subclasses</name>
  <files>Assets/Scripts/Units/Civilian.cs, Assets/Scripts/Units/Warrior.cs, Assets/Scripts/Units/Enemy.cs</files>
  <read_first>
    - Assets/Scripts/Units/Unit.cs (just created — abstract surface)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 2" lines 423-440 (subclass code sketch)
    - .planning/REQUIREMENTS.md UNIT-01..03 (color spec: gray/blue/red)
    - .planning/REQUIREMENTS.md UNIT-02 ("wyższe HP niż cywil" — Warrior > Civilian HP)
  </read_first>
  <action>
    Create THREE NEW files. Each is small but DISTINCT — DO NOT put multiple classes in one file (Unity asmdef / file-per-class convention from existing codebase — verified by Building.cs, BuildingData.cs each in own file).

    **File 1 — `Assets/Scripts/Units/Civilian.cs`:**
    ```csharp
    using UnityEngine;

    /// <summary>Cywil — szary, lower HP than Warrior (UNIT-01).</summary>
    public class Civilian : Unit
    {
        public override Color UnitColor => Color.gray;
        public override string TypeName => "Cywil";

        protected override void Awake()
        {
            base.Awake();
            maxHP = 10;
            currentHP = 10;
        }
    }
    ```

    **File 2 — `Assets/Scripts/Units/Warrior.cs`:**
    ```csharp
    using UnityEngine;

    /// <summary>Wojownik — niebieski, HP=50 (UNIT-02: wyższe HP niż cywil).</summary>
    public class Warrior : Unit
    {
        public override Color UnitColor => Color.blue;
        public override string TypeName => "Wojownik";

        protected override void Awake()
        {
            base.Awake();
            maxHP = 50;     // UNIT-02: higher than Civilian's 10
            currentHP = 50;
        }
    }
    ```

    **File 3 — `Assets/Scripts/Units/Enemy.cs`:**
    ```csharp
    using UnityEngine;

    /// <summary>Wróg — czerwony, HP=20. Phase 8 replaces this with EnemyData SO + 3 types (Wilk/Łucznik/Miecznik).</summary>
    public class Enemy : Unit
    {
        public override Color UnitColor => Color.red;
        public override string TypeName => "Wróg";

        protected override void Awake()
        {
            base.Awake();
            maxHP = 20;
            currentHP = 20;
        }
    }
    ```

    Key correctness checks:
    - **`Color.gray`** for Civilian — verified Unity built-in (RGBA 0.5, 0.5, 0.5, 1.0). Visible against light grid background.
    - **`Color.blue`** for Warrior — built-in (RGBA 0, 0, 1, 1).
    - **`Color.red`** for Enemy — built-in (RGBA 1, 0, 0, 1).
    - **`maxHP = 50` Warrior > `maxHP = 10` Civilian** — satisfies UNIT-02 observable in inspector.
    - **Each subclass overrides `Awake()`** to set HP after `base.Awake()` (caches SpriteRenderer). DO NOT set HP in Initialize — Initialize runs after AddComponent + Awake, and inspector serialization may override SerializeField values for prefab paths. Setting in Awake guarantees the subclass-specific HP wins for runtime-created GameObjects (which UnitSpawner uses).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + inspector-check in Plan 06 manual test.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Units/Civilian.cs` exists; `grep -c "public class Civilian : Unit" Assets/Scripts/Units/Civilian.cs` returns 1
    - `grep -c "Color.gray" Assets/Scripts/Units/Civilian.cs` returns 1
    - `grep -c "TypeName => \"Cywil\"" Assets/Scripts/Units/Civilian.cs` returns 1
    - `grep -c "maxHP = 10" Assets/Scripts/Units/Civilian.cs` returns 1
    - `Assets/Scripts/Units/Warrior.cs` exists; `grep -c "public class Warrior : Unit" Assets/Scripts/Units/Warrior.cs` returns 1
    - `grep -c "Color.blue" Assets/Scripts/Units/Warrior.cs` returns 1
    - `grep -c "TypeName => \"Wojownik\"" Assets/Scripts/Units/Warrior.cs` returns 1
    - `grep -c "maxHP = 50" Assets/Scripts/Units/Warrior.cs` returns 1 (UNIT-02 — higher than Civilian's 10)
    - `Assets/Scripts/Units/Enemy.cs` exists; `grep -c "public class Enemy : Unit" Assets/Scripts/Units/Enemy.cs` returns 1
    - `grep -c "Color.red" Assets/Scripts/Units/Enemy.cs` returns 1
    - `grep -c "TypeName => \"Wróg\"" Assets/Scripts/Units/Enemy.cs` returns 1
    - `grep -c "maxHP = 20" Assets/Scripts/Units/Enemy.cs` returns 1
    - Unity Editor compiles clean
  </acceptance_criteria>
  <done>
    Three concrete Unit subclasses exist, each with distinct color (gray/blue/red), Polish TypeName ("Cywil"/"Wojownik"/"Wróg"), and HP placeholder (10/50/20). UNIT-01, UNIT-02, UNIT-03 satisfied at class level.
  </done>
</task>

<task type="auto">
  <name>Task 3.3: Create UnitSpawner static factory with runtime sprite generation</name>
  <files>Assets/Scripts/Units/UnitSpawner.cs</files>
  <read_first>
    - Assets/Scripts/Units/Unit.cs (just created — Initialize signature, UnitColor property)
    - Assets/Scripts/Grid/GridDebugDisplay.cs lines 199-214 (existing runtime sprite generation pattern — REPLICATE this)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 4: Sprite generation" lines 469-520 (code sketch)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pitfall 6" lines 750-759 (tex.Apply() MUST be called before Sprite.Create)
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/Units/UnitSpawner.cs` with EXACTLY this content:

    ```csharp
    using UnityEngine;

    /// <summary>
    /// Static factory for runtime unit creation. Generates a single shared 32×32 white sprite
    /// (Sprite.Create + Texture2D — same pattern as GridDebugDisplay.cs:199-214) and reuses it
    /// across all spawned units. Per-unit color comes from SpriteRenderer.color = unit.UnitColor.
    /// Phase 8 may swap to PNG assets in Resources/UnitSprites/ — for now zero-asset runtime gen.
    /// </summary>
    public static class UnitSpawner
    {
        static Sprite cachedSprite;

        /// <summary>
        /// Spawn a unit of type T at the given grid cell. Returns the Unit (already initialized
        /// + registered in GridManager.unitOccupancy). Returns null + warning if target cell is
        /// building-occupied or out-of-bounds (UNIT-05).
        /// </summary>
        public static T Spawn<T>(int gridX, int gridY) where T : Unit
        {
            if (GridManager.Instance == null)
            {
                Debug.LogError("UnitSpawner.Spawn: GridManager.Instance == null — scena nie załadowana?");
                return null;
            }

            if (GridManager.Instance.IsCellOccupied(gridX, gridY))
            {
                Debug.LogWarning($"UnitSpawner: komórka ({gridX},{gridY}) zajęta przez budynek — nie spawnowano");
                return null;
            }

            // Build GameObject: SpriteRenderer first so Unit.Awake() can cache it
            GameObject go = new GameObject(typeof(T).Name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetUnitSprite();

            // AddComponent<T> triggers T.Awake() which sets HP placeholders + base.Awake caches SpriteRenderer
            T unit = go.AddComponent<T>();
            unit.Initialize(gridX, gridY);

            return unit;
        }

        /// <summary>
        /// Cached white 32×32 sprite. Color is applied per-unit via SpriteRenderer.color
        /// (in Unit.Initialize) — no per-type texture needed.
        /// </summary>
        static Sprite GetUnitSprite()
        {
            if (cachedSprite != null) return cachedSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Point;  // crisp pixel look (matches GridDebugDisplay convention)
            tex.Apply();                         // Pitfall 6 — required or sprite renders transparent

            // Pivot center, 32 pixels per unit world unit → sprite matches one grid cell visually
            cachedSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                32f
            );
            return cachedSprite;
        }
    }
    ```

    Key requirements:
    - **`Texture2D.Apply()` IS called** after SetPixels (Pitfall 6 — otherwise sprite is transparent and Unit appears invisible).
    - **`FilterMode.Point`** for crisp pixel-art look (matches GridDebugDisplay.cs:198 convention).
    - **`new Vector2(0.5f, 0.5f)`** pivot = center (matches Building.Initialize expectation of centered sprite).
    - **`pixelsPerUnit = 32f`** → 32px sprite = 1 world unit → spans roughly one cell visually (cellSize=1 default).
    - **Cached static sprite** — no per-spawn allocation; called once on first Spawn.
    - **Pre-check `IsCellOccupied`** — duplicate of Unit.MoveTo guard but applied at spawn time (Plan 05 editor menu + RaidButton both call Spawn; this is the single chokepoint for UNIT-05 spawn enforcement).
    - **`GridManager.Instance == null` guard** — defensive, logs error and returns null (avoids cryptic NullRef in dev).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + visual check in Plan 06 (spawn from editor menu → see colored square).</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Units/UnitSpawner.cs` exists
    - `grep -c "public static class UnitSpawner" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - `grep -c "public static T Spawn<T>(int gridX, int gridY) where T : Unit" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - `grep -c "Sprite.Create" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - `grep -c "tex.Apply()" Assets/Scripts/Units/UnitSpawner.cs` returns 1 (Pitfall 6)
    - `grep -c "FilterMode.Point" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - `grep -c "static Sprite cachedSprite" Assets/Scripts/Units/UnitSpawner.cs` returns 1 (sprite cached)
    - `grep -c "GridManager.Instance.IsCellOccupied" Assets/Scripts/Units/UnitSpawner.cs` returns 1 (UNIT-05 enforcement)
    - `grep -c "zajęta przez budynek" Assets/Scripts/Units/UnitSpawner.cs` returns 1 (Polish warning)
    - `grep -c "go.AddComponent<SpriteRenderer>" Assets/Scripts/Units/UnitSpawner.cs` returns 1 (SR added BEFORE T component so Unit.Awake caches it)
    - `grep -c "go.AddComponent<T>" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - `grep -c "unit.Initialize(gridX, gridY)" Assets/Scripts/Units/UnitSpawner.cs` returns 1
    - Unity Editor compiles clean
  </acceptance_criteria>
  <done>
    UnitSpawner static factory exists with cached runtime sprite. Spawn&lt;T&gt;(x,y) creates GameObject with SpriteRenderer + Unit subclass, blocks on building-occupied cells, returns initialized + registered Unit. Ready for Plan 05 (Editor menu + RaidButton) to call this from multiple entry points.
  </done>
</task>

<task type="auto">
  <name>Task 3.4: Remove temporary Unit forward declaration from GridManager.cs</name>
  <files>Assets/Scripts/Grid/GridManager.cs</files>
  <read_first>
    - Assets/Scripts/Grid/GridManager.cs (FULL — locate the placeholder added by Plan 01: `internal abstract class Unit : MonoBehaviour { }`)
    - Assets/Scripts/Units/Unit.cs (just created — real public abstract class Unit, takes over)
  </read_first>
  <action>
    Open `Assets/Scripts/Grid/GridManager.cs`. Find the temporary forward declaration that Plan 01 placed at the END of the file (OUTSIDE the GridManager class), which reads:

    ```csharp
    // Forward declaration so GridManager compiles before Plan 03 lands the real Unit class.
    // Will be REPLACED by full implementation in Plan 03 (Assets/Scripts/Units/Unit.cs).
    // Marked `internal` so it's not part of the public API; Plan 03 will overwrite to `public abstract`.
    internal abstract class Unit : MonoBehaviour { }
    ```

    **DELETE the entire block** (both the 3-line comment AND the 1-line class declaration). Leave the GridManager class itself untouched (closing brace + any earlier content).

    After deletion, the file should end at the GridManager class closing brace. The real `Unit` class in `Assets/Scripts/Units/Unit.cs` now satisfies the `Dictionary<Vector2Int, Unit>` reference in GridManager.

    Save the file. Unity will recompile. Confirm no compile errors — the public `Unit` from Units/Unit.cs replaces the internal placeholder seamlessly because both have the same name `Unit` in the global namespace.
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + Unity compile.</automated>
  </verify>
  <acceptance_criteria>
    - `grep -c "internal abstract class Unit : MonoBehaviour" Assets/Scripts/Grid/GridManager.cs` returns 0 (placeholder REMOVED)
    - `grep -c "Forward declaration so GridManager compiles before Plan 03" Assets/Scripts/Grid/GridManager.cs` returns 0 (comment REMOVED)
    - `grep -c "Dictionary<Vector2Int, Unit> unitOccupancy" Assets/Scripts/Grid/GridManager.cs` STILL returns 1 (field stays; now references real Unit class)
    - `grep -c "public void RegisterUnit" Assets/Scripts/Grid/GridManager.cs` STILL returns 1
    - Unity Editor compile clean (the real Unit class from Units/Unit.cs takes over — `Dictionary<Vector2Int, Unit>` now refers to the public abstract class)
    - GridManager.cs ends with the GridManager class closing brace (no trailing classes)
    - Manual play-mode smoke: Press Play → console clean → Susza button still works (proves Awake order intact; same regression test as Plan 01 + Plan 02)
  </acceptance_criteria>
  <done>
    Temporary forward declaration removed. GridManager.unitOccupancy now references the real public abstract class Unit from Units/Unit.cs. Unity compile clean. Wave 1 complete; Wave 2 can begin.
  </done>
</task>

</tasks>

<verification>
After this plan: 5 new files exist under Assets/Scripts/Units/. GridManager placeholder cleaned up. Unity Editor compiles clean. Units can be spawned programmatically via `UnitSpawner.Spawn<Civilian>(x, y)` etc. — but in Phase 1 there's no UI to trigger this yet (Plan 05 adds editor menu + runtime raid button). The spawn-blocking on building cells (UNIT-05) is enforced at both Spawn-time (UnitSpawner) and Move-time (Unit.MoveTo). Sorting order ensures units render above buildings.
</verification>

<success_criteria>
- Unit abstract class with grid pos, HP placeholders, smooth Update-based 0.6s/cell lerp, sortingOrder, building-occupancy block
- Civilian/Warrior/Enemy concrete subclasses with distinct colors (gray/blue/red) and distinct HP (10/50/20)
- Warrior maxHP (50) strictly greater than Civilian maxHP (10) — observable in inspector (UNIT-02)
- UnitSpawner factory with cached runtime sprite generation, building-occupancy guard, GridManager registration
- GridManager placeholder forward declaration of Unit DELETED
- Unity Editor compile clean
- Code grep-verifies pattern adherence: `Sprite.Create`, `tex.Apply()`, `moveT += Time.deltaTime / secondsPerCell`, `1000 + (gw + gh) - (gridX + gridY)`, `GridManager.Instance.IsCellOccupied`
- UNIT-01, UNIT-02, UNIT-03, UNIT-04, UNIT-05 framework-satisfied; observability gated on Plan 05 (UI triggers)
</success_criteria>

<output>
After completion: Unit hierarchy + factory ready for Plan 05 to wire up Editor menu + Raid button. Commit message suggestion: `feat(units): add Unit hierarchy + UnitSpawner with runtime sprite generation (UNIT-01..05)`.
</output>
