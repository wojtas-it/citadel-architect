---
phase: 03-system-walki-hp-cytadeli
plan: 02
type: execute
wave: 2
depends_on: ["03-01"]
files_modified:
  - Assets/Scripts/UI/UnitHealthBar.cs
  - Assets/Scripts/Units/Unit.cs
  - Assets/Scripts/Units/Civilian.cs
  - Assets/Scripts/Units/Warrior.cs
  - Assets/Scripts/Units/Enemy.cs
autonomous: true
requirements: [COMBAT-01, COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-06]
requirements_addressed: [COMBAT-01, COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-06]

must_haves:
  truths:
    - "Every unit has currentHP, maxHP, damage, attackInterval as [SerializeField] visible in the inspector, set per-subclass in Awake (COMBAT-01/02)"
    - "Unit implements IDamageable; TakeDamage reduces currentHP, raises OnHealthChanged, and triggers death at <= 0 (COMBAT-04)"
    - "Combat runs inside the existing Update() via a time accumulator; each attackInterval the unit scans its 8 grid neighbors via GridManager.GetUnitAt and damages the nearest HOSTILE one (COMBAT-03/06, D-03)"
    - "Friend/foe is by class type: Enemy is hostile to Civilian/Warrior and vice versa (D-06)"
    - "A unit STOPS moving while a hostile neighbor is alive and resumes (no teleport) when none remain (D-03)"
    - "Attack works ONLY in 8-adjacency (melee) — never at distance >= 2 (COMBAT-03, success criterion 4)"
    - "On currentHP <= 0 the unit logs a Polish death line and Destroy(gameObject); NO PopulationManager hook (D-02); OnDestroy still unregisters occupancy"
    - "A reusable runtime world-space HP bar above each unit shrinks on hit with no per-frame allocations; binds to IDamageable so Phase 7 reuses it over the Citadel (D-01)"
    - "Per-attack and per-death Polish GameLog entries appear (D-01)"
    - "All Phase 1/2 invariants preserved: Update-lerp, OnGridChanged +=/-= symmetric, per-tick UpdateSortingOrder, occupancy swap on arrival, NO Pathfinder.FindPath in Update()"
  artifacts:
    - path: "Assets/Scripts/UI/UnitHealthBar.cs"
      provides: "Reusable runtime world-space HP bar bound to IDamageable"
      contains: "IDamageable"
      min_lines: 50
    - path: "Assets/Scripts/Units/Unit.cs"
      provides: "Combat tick + death + IDamageable + HP bar spawn; movement gated by hostile-neighbor"
      contains: "attackInterval"
      min_lines: 200
  key_links:
    - from: "Unit.Update / CombatTick"
      to: "GridManager.GetUnitAt"
      via: "8-adjacency scan for hostile target"
      pattern: "GetUnitAt"
    - from: "Unit (attacker)"
      to: "IDamageable.TakeDamage"
      via: "deal damage to nearest hostile neighbor"
      pattern: "TakeDamage"
    - from: "Unit.OnEnable / Unit.OnDisable"
      to: "GridManager.OnGridChanged"
      via: "+= / -= HandleGridChanged (Phase 2 invariant preserved)"
      pattern: "GridManager\\.OnGridChanged \\+= HandleGridChanged"
    - from: "Unit.Update"
      to: "(must NOT call Pathfinder.FindPath)"
      via: "PATH-04 invariant — combat adds zero pathfinding"
      pattern: "FindPath"
---

<objective>
Add **autonomous melee combat** to `Unit` (D-03/D-06/D-07), **death** (D-02/COMBAT-04), and a **reusable
runtime HP bar** (D-01) — all on top of the Phase 1/2 `Update()` loop WITHOUT regressing any movement invariant.

Purpose: COMBAT-01 (HP visible), COMBAT-02 (damage/attackInterval), COMBAT-03 (8-adjacency melee),
COMBAT-04 (death = Destroy + log, no population hook), COMBAT-06 (defender attacks nearest hostile).
Output: new `Assets/Scripts/UI/UnitHealthBar.cs`; edits to `Unit.cs` + the three subclasses (+ best-effort metas).

PHASE 1/2 INVARIANTS THAT MUST SURVIVE (verified in Unit.cs L52-172 — do NOT regress):
1. Update-based lerp (NOT Coroutine) — combat tick goes in the SAME Update().
2. `GridManager.OnGridChanged += HandleGridChanged` (OnEnable) / `-=` (OnDisable) — symmetric, no leak.
3. Per-tick `UpdateSortingOrder()` during the lerp.
4. `unitOccupancy` swap on arrival: UnregisterUnit(old) → set gridX/gridY → RegisterUnit(new).
5. NO `Pathfinder.FindPath` inside `Update()` (PATH-04) — combat adds zero pathfinding.
6. No teleport — lerp resumes from `transform.position` (also when a fight ends).
7. `OnDestroy()` still unregisters occupancy.
</objective>

<context>
@.planning/PROJECT.md
@.planning/phases/03-system-walki-hp-cytadeli/03-CONTEXT.md
@.planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md

<interfaces>
IDamageable (Assets/Scripts/Combat/IDamageable.cs — Plan 03-01):
  int CurrentHP { get; }  int MaxHP { get; }  void TakeDamage(int amount);  event Action OnHealthChanged;

GridManager (Assets/Scripts/Grid/GridManager.cs — existing):
  public Unit GetUnitAt(Vector2Int cell);          // O(1), null if empty — the 8-cell scan core (Plan 01-01)
  public Vector3 GridToWorld(int x, int y);
  public static event Action OnGridChanged;         // Unit already subscribes (Phase 2)

Unit.cs CURRENT state (verified, UTF-8) — what changes:
  [SerializeField] public int maxHP = 10; [SerializeField] public int currentHP = 10;   // KEEP (COMBAT-01)
  [SerializeField] protected float secondsPerCell = 1.2f;  protected SpriteRenderer spriteRenderer;
  abstract Color UnitColor; abstract string TypeName;
  Awake() caches spriteRenderer; OnEnable/OnDisable subscribe OnGridChanged; Initialize(x,y) registers.
  MoveTo/ComputePath/BeginStep/HandleGridChanged + Update() lerp + UpdateSortingOrder + OnDestroy unregister.

UnitSpawner (Assets/Scripts/Units/UnitSpawner.cs — existing):
  has a cached 32x32 white Sprite via GetUnitSprite() (private). The HP bar should create its OWN small
  cached white sprite (or a local Texture2D) to stay self-contained — do NOT make GetUnitSprite public.
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Reusable runtime world-space HP bar (UnitHealthBar) bound to IDamageable (D-01)</name>
  <files>Assets/Scripts/UI/UnitHealthBar.cs</files>

  <read_first>
    - .planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md §"HP bar approach (D-01)"
    - Assets/Scripts/Units/UnitSpawner.cs (white-sprite-from-Texture2D pattern to mirror)
    - Assets/Scripts/Units/Unit.cs §UpdateSortingOrder (sorting-order convention to render above the body)
  </read_first>

  <action>
Create `Assets/Scripts/UI/UnitHealthBar.cs` — a self-contained, reusable, allocation-light world-space bar:
- A `MonoBehaviour` added to a child GameObject (or built by a static factory `Create(IDamageable, Transform owner, Vector3 offset, int width)`).
- Builds TWO child `SpriteRenderer`s ONCE (in Awake/Create): a dark background quad and a green fill quad,
  both using a cached white sprite created locally (Texture2D 1x1 or small, `tex.Apply()` — mirror
  UnitSpawner.GetUnitSprite; cache it `static` so all bars share it — zero per-bar texture alloc).
- `Bind(IDamageable target, Transform follow, Vector3 worldOffset)`: store refs, subscribe
  `target.OnHealthChanged += Refresh`, call `Refresh()` once.
- `Refresh()`: set `fill.transform.localScale.x = Mathf.Clamp01((float)target.CurrentHP / target.MaxHP)`
  with the fill LEFT-anchored (offset the fill's localPosition by half-width so it shrinks rightward, not
  from center). Optionally tint fill green→red by ratio (cheap). NO `new` here.
- `LateUpdate()`: position the bar at `follow.position + worldOffset`; set both renderers' `sortingOrder`
  above the owner body (e.g. follow-unit order + 5 — reuse the same iso formula or just read the owner
  SpriteRenderer order +5). Keep it billboard-flat (world XY; 2D iso — no rotation needed).
- `OnDisable()/OnDestroy()`: `target.OnHealthChanged -= Refresh` (symmetric, no leak — Pitfall 4 analogue).
- Reusability note in the XML doc: "Bind to ANY IDamageable — Phase 7 binds this over the Citadel's Health
  (CIT-03)."

Allocation discipline: children + sprite created once; per-change work is a localScale set + color tint.
No LINQ, no per-frame `new`.

Create best-effort `.meta` (2-line format) for `UnitHealthBar.cs`.
  </action>

  <acceptance_criteria>
    - Grep-verifiable: `UnitHealthBar.cs` references `IDamageable`, subscribes `OnHealthChanged += ` and unsubscribes `OnHealthChanged -= ` (symmetric).
    - Grep-verifiable: it scales a fill renderer by `CurrentHP` / `MaxHP` (e.g. `(float)` cast + `/ target.MaxHP` or `.MaxHP`).
    - Uses a STATIC cached sprite (no per-bar/per-frame texture or List allocation).
    - XML doc states it is reusable over the Citadel (Phase 7 / CIT-03).
  </acceptance_criteria>

  <done>
A reusable world-space HP bar binds to an `IDamageable`, shrinks its fill on `OnHealthChanged` with no
per-frame allocation, renders above the owner, and unsubscribes cleanly. Ready for both units and Citadel.
  </done>
</task>

<task type="auto" tdd="false">
  <name>Task 2: Combat tick + death + IDamageable + HP bar spawn in Unit (movement gated by hostile neighbor)</name>
  <files>Assets/Scripts/Units/Unit.cs</files>

  <read_first>
    - Assets/Scripts/Units/Unit.cs (FULL file L1-173 — UTF-8; the Update()/movement section L123-154 is gated, NOT rewritten)
    - .planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md §"Combat tick model" + §"Friend/foe" + §"Phase 1/2 invariants that MUST survive"
    - Assets/Scripts/Combat/IDamageable.cs (Plan 03-01 contract)
  </read_first>

  <action>
Edit `Assets/Scripts/Units/Unit.cs` (UTF-8). Make `Unit` implement `IDamageable`. Keep `maxHP`/`currentHP`
fields exactly where they are (COMBAT-01 — visible on the unit). PRESERVE every method body listed in the
invariants; the ONLY change to the existing movement code is a one-line GATE at the top of `Update()`'s
movement work.

STEP A — class declaration + new SerializeField stats (next to the existing HP fields). Add
`using System;` for `event Action`:
```csharp
public abstract class Unit : MonoBehaviour, IDamageable
```
Under the existing `[Header("Stats (placeholder — Phase 3 combat)")]` block (keep maxHP/currentHP), add:
```csharp
    [SerializeField] public int damage = 5;            // COMBAT-02 — per-subclass in Awake (D-07)
    [SerializeField] public float attackInterval = 1f; // COMBAT-02 — seconds between attacks (D-07)
```

STEP B — IDamageable implementation (HP stays on the unit):
```csharp
    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public event Action OnHealthChanged;

    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
        OnHealthChanged?.Invoke();
        if (currentHP <= 0) Die();
    }
```

STEP C — combat state fields + death guard:
```csharp
    // === Combat state (Phase 3) ===
    float attackTimer;     // accumulates dt; fires an attack at >= attackInterval (D-03)
    bool isDead;           // guards against double-death / acting after Destroy queued
    UnitHealthBar healthBar;

    static readonly Vector2Int[] Neighbors8 =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };
```

STEP D — friend/foe (D-06):
```csharp
    /// <summary>D-06: Enemy is hostile to Civilian/Warrior and vice versa (by class type, no Faction enum in v1).</summary>
    protected bool IsHostileTo(Unit other)
        => other != null && !other.isDead && (this is Enemy) != (other is Enemy);
```

STEP E — 8-cell scan (allocation-free, shared by gate + targeting):
```csharp
    /// <summary>Nearest hostile unit on one of the 8 adjacent cells, or null. Melee only (COMBAT-03).</summary>
    Unit FindNearestHostileNeighbor()
    {
        Unit best = null;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < Neighbors8.Length; i++)
        {
            var cell = new Vector2Int(gridX + Neighbors8[i].x, gridY + Neighbors8[i].y);
            Unit u = GridManager.Instance.GetUnitAt(cell);
            if (!IsHostileTo(u)) continue;
            float dsq = Neighbors8[i].x * Neighbors8[i].x + Neighbors8[i].y * Neighbors8[i].y; // 1 (ortho) or 2 (diag)
            if (dsq < bestDistSq) { bestDistSq = dsq; best = u; }
        }
        return best;
    }

    bool HasHostileNeighbor() => FindNearestHostileNeighbor() != null;
```

STEP F — combat tick (called FIRST in Update()):
```csharp
    void CombatTick()
    {
        if (isDead) return;
        Unit target = FindNearestHostileNeighbor();
        if (target == null)
        {
            attackTimer = 0f;   // reset when no fight so the first hit on contact is prompt
            return;
        }
        attackTimer += Time.deltaTime;
        if (attackTimer < attackInterval) return;
        attackTimer = 0f;

        target.TakeDamage(damage);                                   // IDamageable — uniform with Citadel (Phase 5)
        Debug.Log($"{TypeName} zaatakował {target.TypeName} (-{damage} HP)");  // D-01 Polish GameLog (per attack)
    }
```
NOTE the accumulator semantics: timer only advances while a hostile neighbor exists; reset to 0 when none.
(Discretion per D-03a — prevents a "stored-up" instant hit after wandering; first contact hits after one
full interval. This is the simplest correct behavior; balance is Phase 13.)

STEP G — death (D-02 — Destroy + Polish log, NO PopulationManager):
```csharp
    void Die()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log($"{TypeName} zginął");   // D-01 Polish GameLog (per death)
        // D-02: NO PopulationManager hook in Phase 3 (Phase 4 owns recruitment/slot return).
        // OnDestroy() already unregisters grid occupancy (Phase 1 invariant).
        Destroy(gameObject);
    }
```

STEP H — wire the combat tick + movement gate into the EXISTING Update(). At the very top add:
```csharp
        CombatTick();
        if (HasHostileNeighbor()) return;   // D-03: stop to fight — freeze lerp, KEEP path/finalTarget intact (no teleport on resume)
```
Then the existing `if (!isStepping) return;` and the rest of the Phase 2 lerp body stay BYTE-IDENTICAL.
(Calling FindNearestHostileNeighbor twice per frame — once in CombatTick, once in the gate — is ≤16 O(1)
lookups per unit, trivially within PATH-04 budget for ~45 units. Acceptable for clarity; do NOT refactor into
a cached field unless trivially clean.)

STEP I — spawn the HP bar. In `Initialize(x,y)` (after `UpdateSortingOrder()`), create the bar bound to this
unit as an IDamageable:
```csharp
        healthBar = UnitHealthBar.Create(this, transform, new Vector3(0f, 0.6f, 0f), spriteRenderer);
```
(Use whatever Create signature Task 1 defined; pass `this` as the IDamageable and `transform` as the follow
target. The bar manages its own lifetime as a child and is destroyed with the unit.)

HARD CONSTRAINTS:
- Do NOT call `Pathfinder.FindPath` anywhere in `Update()`/`CombatTick()` (PATH-04 invariant).
- Do NOT convert to a Coroutine. Do NOT add a central CombatManager.
- Do NOT touch `MoveTo`/`ComputePath`/`BeginStep`/`HandleGridChanged`/`UpdateSortingOrder`/`OnDestroy` bodies
  (except adding nothing — they stay as-is). The OnEnable/OnDisable OnGridChanged subscription stays.
- Do NOT add a PopulationManager call in Die() (D-02).
- Polish log strings UTF-8 (`zaatakował`, `zginął`).
  </action>

  <acceptance_criteria>
    - Grep-verifiable: `Unit.cs` declares `class Unit : MonoBehaviour, IDamageable` and has `[SerializeField] public int damage` + `[SerializeField] public float attackInterval` next to maxHP/currentHP.
    - Grep-verifiable: `Unit.cs` contains `GetUnitAt` (8-cell scan), `TakeDamage(damage)` (deal damage via IDamageable), and the friend/foe `(this is Enemy) != (other is Enemy)`.
    - Grep-verifiable: `Update()` calls `CombatTick()` and returns early when `HasHostileNeighbor()` (D-03 stop-to-fight); the Phase 2 lerp body is unchanged below the gate.
    - Grep-verifiable: `Die()` contains `Destroy(gameObject)` + Polish `zginął` log and NO `PopulationManager`.
    - Grep-verifiable (PATH-04): `FindPath` appears ONLY in `ComputePath` (not in Update/CombatTick).
    - Grep-verifiable: `GridManager.OnGridChanged += HandleGridChanged` and `-= HandleGridChanged` still present (Phase 2 invariant).
    - Grep-verifiable: per-attack Polish log `zaatakował` and `(-{damage} HP)` pattern present.
    - Manual (COMBAT-03/06): warrior next to enemy attacks every attackInterval, enemy HP drops by damage, bar shrinks, log lines appear.
    - Manual (success criterion 4): a unit two cells away is never attacked (only 8-adjacency).
    - Manual (COMBAT-04): HP→0 destroys the GameObject + death log; occupancy freed.
  </acceptance_criteria>

  <done>
`Unit` implements `IDamageable`; combat runs in the existing Update via an attackInterval accumulator scanning
the 8 neighbors through `GetUnitAt`; nearest hostile (Enemy-vs-defender) takes `damage`; the unit freezes its
lerp while a hostile neighbor lives and resumes without teleporting; HP≤0 → Polish log + Destroy (no population
hook); an HP bar spawns over the unit; all Phase 1/2 invariants intact; no FindPath in Update; file compiles.
  </done>
</task>

<task type="auto" tdd="false">
  <name>Task 3: Set damage/attackInterval per subclass in Awake (D-07 placeholders)</name>
  <files>Assets/Scripts/Units/Civilian.cs, Assets/Scripts/Units/Warrior.cs, Assets/Scripts/Units/Enemy.cs</files>

  <read_first>
    - Assets/Scripts/Units/Civilian.cs, Warrior.cs, Enemy.cs (each Awake sets maxHP/currentHP — add 2 lines)
    - .planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md §"Suggested placeholder stats"
  </read_first>

  <action>
In each subclass `Awake()` (after the existing HP lines, before nothing else), add the placeholder combat stats
(all tunable — balance is Phase 13 / BAL-01):
- `Warrior.Awake`: `damage = 10; attackInterval = 1.0f;`   (HP already 50)
- `Civilian.Awake`: `damage = 3;  attackInterval = 1.2f;`   (HP already 10)
- `Enemy.Awake`:    `damage = 8;  attackInterval = 1.0f;`   (HP already 20)
Keep the existing `base.Awake()` + maxHP/currentHP lines unchanged. Update the XML summary comment to mention
the new stats if natural; not required.
  </action>

  <acceptance_criteria>
    - Grep-verifiable: `Warrior.cs` sets `damage = 10` and `attackInterval = 1`; `Civilian.cs` sets `damage = 3` and `attackInterval = 1.2`; `Enemy.cs` sets `damage = 8` and `attackInterval = 1`.
    - Existing `base.Awake()` + maxHP/currentHP lines preserved in each.
    - Manual (COMBAT-01/02 + success criterion 1): each of Civilian/Warrior/Enemy shows currentHP, maxHP, damage, attackInterval in the inspector.
  </acceptance_criteria>

  <done>
Per-subclass placeholder damage/attackInterval set in Awake; HP lines preserved; all four stats inspector-visible.
  </done>
</task>

</tasks>

<verification>
- All files compile (manual Unity check — no test framework).
- Combat runs in the existing Update accumulator; 8-adjacency scan via GetUnitAt; nearest hostile takes damage.
- Friend/foe by class type; movement freezes while a hostile neighbor lives and resumes without teleport.
- Death = Destroy + Polish log, no PopulationManager; occupancy freed via existing OnDestroy.
- HP bar shrinks on hit, no per-frame alloc, reusable via IDamageable; per-attack/per-death Polish GameLog.
- Phase 1/2 invariants intact; no FindPath in Update; OnGridChanged subscription symmetric.
</verification>

<success_criteria>
COMBAT-01 (HP visible), COMBAT-02 (damage/attackInterval), COMBAT-03 (8-adjacency melee, no distance-2 attack),
COMBAT-04 (death Destroy + log, no population hook), COMBAT-06 (defender attacks nearest hostile) — all
observable in play-mode via the debug-spawn sandbox (hot-keys 1/2/3 + "Wywołaj raid").
</success_criteria>

<output>
Create `.planning/phases/03-system-walki-hp-cytadeli/03-02-SUMMARY.md`: the combat-tick accumulator model,
the movement-gate (freeze-not-teardown) choice, nearest-neighbor target selection, the reset-timer-when-no-fight
semantics, the HP-bar design, why HP stays on Unit, the no-population-hook decision, preserved invariants, and
any deviation.
</output>
