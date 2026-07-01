# Phase 08 — Enemy Types (EnemyData SO) + Auto-raid + Budget — RESEARCH

**Date:** 2026-05-30
**Branch:** `feature/phase-08-plan`
**Spec:** `08-CONTEXT.md` (D-01..D-08)
**Requirements:** ENEMY-V2-01, ENEMY-V2-02, ENEMY-V2-03, ENEMY-V2-04, ENEMY-04, EVT-05 (+ EVT-06 lock honored)
**Depends on:** Phase 5 (05-01 ✓ merged — raid fundament).

> ⚠️ **Reality-check vs CONTEXT assumptions (verified by reading the merged code):**
> - The CONTEXT and the task brief say EnemyAI "consumes speed/attackRange/isRanged" and that `AcquireTarget()/TryAttack()` exist as stubs. **Neither is true in the merged 05-01 code.** `EnemyAI.cs` is a **fully-working brain** (MarchToCitadel / HuntDefender state machine, real attack-on-Citadel timer). It has **no** `secondsPerCell`, `attackRange`, or `isRanged` fields, and **no** `AcquireTarget()/TryAttack()` methods. It reuses `Enemy.damage`/`Enemy.attackInterval` and `Unit.secondsPerCell` (movement) directly. → Phase 8 must **add** those fields/consumption, not "fill stubs".
> - `RandomEdgeWorldPos()` is **not** a stub — spawning uses `RandomCellOnEdge()` + `UnitSpawner.Spawn<Enemy>()` (grid-cell based) and works.
> - `RaidEvent.SpawnWave()` takes **no args**; it reads a private `hpBudget` field set in `OnStart`. Enemy HP is a **single `const int ENEMY_HP = 20`** today — there is no per-enemy-type HP yet.
> - `RaidConfig` budget fields are `baseHpBudget` / **`perDayHpBudget`** (not `hpBudgetPerDay`) and `dmgPerMinBudget` (reserved, `=0`). Exposed via getters `BaseHpBudget` / `PerDayHpBudget` / `DmgPerMinBudget`. There is **no `HpBudgetForDay(day)` method** — RaidEvent computes the budget inline.
> - Auto-trigger: **nothing subscribes to `DayNightCycle.OnNewDay`** — and in fact `DayNightCycle` has **no `OnNewDay` event**; it exposes `DayNumber` (int) and `event Action<Phase> OnPhaseChanged`. There is no `RaidScheduler`. EVT-05 must be built from scratch, driven off `OnPhaseChanged`/`DayNumber`.
> - `Enemy.cs` stats are hardcoded in `Awake()` (maxHP/currentHP/damage/attackInterval). `Enemy` has **no `Configure(...)` method** (the CONTEXT's claim of an existing one is wrong). `EnemyAI` is `AddComponent`-ed onto the enemy by `RaidEvent.SpawnWave`, then `ai.Configure(citadel, aggro, repath)` is called.
> - `GameEventSystem` has **no `CanStartEvent()`**; the EVT-06 lock is enforced inside `StartEvent<T>()` (returns false if any event active) and exposed read-only via `isEventActive`.

---

## 1. Existing code map (verified — study, do not edit)

| File | Verified current state | Phase 8 touch |
|------|------------------------|---------------|
| `Units/Enemy.cs` (18 ln) | `: Unit`, `UnitColor=red`, `TypeName="Wróg"`. `Awake()` hardcodes maxHP=20/currentHP=20/damage=8/attackInterval=1. **No Configure.** | Add `EnemyData data` + `Configure(EnemyData)` that sets Unit stats + configures sibling EnemyAI. |
| `Units/Unit.cs` (base) | `public int maxHP/currentHP/damage; public float attackInterval; protected float secondsPerCell=1.2f`. `MoveTo`, `CombatTick` (8-adj melee), `IsEngagedInMelee`, `Initialize(x,y)` (tints `UnitColor`, builds HP bar). Hostility = `(this is Enemy) != (other is Enemy)`. | Need `secondsPerCell` settable from EnemyData (it's `protected` — add a setter or set via Enemy/EnemyAI). |
| `Units/EnemyAI.cs` (188 ln) | **Working brain.** `Configure(CitadelTarget, float aggro, float repath)`. Fields: `aggroRadius`, `repathInterval`. Uses `self.damage`/`self.attackInterval` for the Citadel-attack timer; movement uses `Unit.MoveTo` (which uses `Unit.secondsPerCell`). **No attackRange/isRanged.** | Add `attackRange`/`isRanged` fields + a `Configure(EnemyData)` overload (or extend existing Configure) to seed `secondsPerCell` (movement), `attackRange`, `isRanged`. Ranged *behavior* stays Phase 9; Phase 8 only stores the data. |
| `Events/RaidConfig.cs` | MonoBehaviour singleton. `baseHpBudget=60`, `perDayHpBudget=20`, `dmgPerMinBudget=0` (reserved), `warningSeconds=4`, `maxEnemiesPerRaid=30`, `defaultAggroRadius=3`, `repathInterval=0.5`. Getters for each. **No mix, no per-day method, no EnemyData[].** | Add `EnemyData[]` palette / mix-schedule + per-raid weights; real dmg/min budget curve; `HpBudgetForDay`/`DmgPerMinBudgetForDay`; `PickType(raidNumber)`. |
| `Events/RaidEvent.cs` | Plain C# `: BaseGameEvent`. `OnStart` computes `hpBudget = base + perDay*(DayNumber-1)`, caches Citadel, optional warning, then `SpawnWave()` once. `SpawnWave()` loops `budgetLeft >= ENEMY_HP` spawning `Enemy` from one random edge, `AddComponent<EnemyAI>()`, `ai.Configure(citadel,aggro,repath)`. Ends on kill-all (`UnitRegistry.EnemyCount==0`) or Citadel HP≤0 (`OnCitadelDestroyed`). | Replace `ENEMY_HP` single-type loop with **weighted type pick + dual budget**; `Configure(EnemyData)` each spawn; `UnitSpawner` per-type visual; add `raidNumber` counter. |
| `Core/DayNightCycle.cs` | Singleton. `int DayNumber` (starts 1, ++ on dawn). `event Action<Phase> OnPhaseChanged`. `Phase {Day,Night}`, `IsNight`. **No OnNewDay.** | Scheduler subscribes `OnPhaseChanged`, detects Day-flip = new day, reads `DayNumber`. |
| `Events/GameEventSystem.cs` | Singleton. `StartEvent<T>()` (false if any active = EVT-06), `EndEvent<T>`, `IsActive<T>`, `bool isEventActive`. **No CanStartEvent.** | Scheduler calls `StartEvent<RaidEvent>()` (its bool return = "could it start"). |
| `Units/UnitSpawner.cs` | `static Spawn<T>(x,y)` builds GO + SpriteRenderer with one cached white 32² sprite, `AddComponent<T>`, `Initialize`. Color is applied later in `Unit.Initialize` via `UnitColor`. **No shape, no label, no `SpawnEnemyVisual`.** | Add per-type **shape sprite gen** (cached) + **world-space label** child (mirror `UnitHealthBar` follow pattern). |
| `UI/UnitHealthBar.cs` | The world-space-follow reference pattern: `Create(IDamageable, follow, offset, ownerRenderer)`, parents under owner, `LateUpdate` repositions + sets `sortingOrder = ownerRenderer.sortingOrder + N`. | **Template** for the world-space label. |
| `Units/UnitRegistry.cs` | `EnemyCount`, `Enemies`, `Defenders`. | Read-only (RaidEvent already uses it). |
| `Grid/GridManager.cs` | `Instance`, `GetGridWidth/Height`, `GridToWorld`, `IsCellOccupied`, `IsCellOccupiedByUnit`. | Read-only. |
| `Buildings/BuildingData.cs` | `[CreateAssetMenu(menuName="Citadel/Building Data")]` SO. | **Template** for `EnemyData` (note menu root is `Citadel/`, not `CitadelArchitect/` — match the existing root). |
| `UI/RaidButtonHandler.cs` | Manual button → `GameEventSystem.Instance.StartEvent<RaidEvent>()`. | Coexists with scheduler unchanged. |

### 1.1 `.asset` YAML / GUID mechanism (why asset creation is HUMAN)

A ScriptableObject `.asset` is YAML referencing the script by GUID: `m_Script: {fileID: 11500000, guid: <GUID>, type: 3}`. The GUID lives in the script's `.meta` (e.g. `BuildingData.cs.meta`). For `EnemyData`, Unity generates that GUID only when it imports the new `EnemyData.cs`. → The 3 `.asset` files **cannot be reliably hand-authored before the script is imported**; create them via the Editor menu after the CODE task compiles. (See `Buildings/Data/*.asset` for the BuildingData precedent.)

---

## 2. EnemyData ScriptableObject design (D-01, ENEMY-V2-01)

Mirror `BuildingData`. Note: store **maxHP only** (not currentHP — runtime HP lives on the `Unit` instance, like every other unit).

```csharp
public enum EnemyShape { Square, Triangle, Diamond, Hexagon, Circle }

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Citadel/Enemy Data")]  // match BuildingData's "Citadel/" root
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    public string enemyName = "Wilk";
    public string label = "wilk";                  // world-space text above the unit (D-03)

    [Header("Combat")]
    public int maxHP = 15;
    public int damage = 3;
    public float attackInterval = 1f;              // seconds between attacks
    public int attackRange = 1;                    // cells (1 = melee). Phase 8 stores it; ranged behavior = Phase 9.
    public bool isRanged = false;                  // Phase 8 stores it; shot visual = Phase 9 (D-08)

    [Header("Movement")]
    [Tooltip("SECONDS PER CELL — LOWER = FASTER. Wilk 0.4 (fast), Tank 0.8 (slow).")]
    public float speed = 0.4f;                     // maps to Unit.secondsPerCell

    [Header("Visual (placeholder — all enemies RED, D-03)")]
    public Color color = Color.red;
    public EnemyShape shape = EnemyShape.Square;
    public Sprite spriteOverride;                  // optional escape hatch for real art later

    // Used by the dmg/min budget cap (D-06).
    public float DamagePerMinute => attackInterval > 0f ? damage * (60f / attackInterval) : 0f;
}
```

### The three types (D-02, ENEMY-V2-02) — values per CONTEXT (Miecznik user-adjusted to 30/7)

| Type | enemyName / label | maxHP | damage | speed (s/cell) | attackInterval | attackRange | isRanged | shape | dmg/min |
|------|-------------------|-------|--------|----------------|----------------|-------------|----------|-------|---------|
| Wilk | "Wilk" / "wilk" | 15 | 3 | 0.4 (fast) | 1.0 | 1 | false | Triangle | 180 |
| Łucznik | "Łucznik" / "łucznik" | 20 | 5 | 0.6 | 2.0 | 4 | **true** | Diamond | 150 |
| Miecznik (tank) | "Miecznik" / "tank" | 30 | 7 | 0.8 (slow) | 1.5 | 1 | false | Hexagon | 280 |

dmg/min = `damage × 60/attackInterval`. **All `color = red`** (D-03) — differentiation is shape + label only.

> ⚠️ **Spec discrepancies to flag (resolved in favor of the most recent / user decisions):**
> - **Miecznik stats:** `REQUIREMENTS.md` ENEMY-V2-02 lists **HP=35, dmg=8**; the **08-CONTEXT D-02 + task brief use HP=30, dmg=7 (user-adjusted, more recent)**. → Plan uses **30/7**. (If the team wants 35/8, change one `.asset` field — no code impact.)
> - **Requirement-ID mapping:** `REQUIREMENTS.md` defines **ENEMY-V2-03 = random type MIX** and **ENEMY-V2-04 = visual differentiation (color + optional letter W/Ł/M)**. The 08-CONTEXT/task brief swap them (ENEMY-V2-04=mix, ENEMY-V2-03=visual). The *work* is identical either way; this plan covers BOTH (mix in 08-02, visuals in 08-01) so the numbering swap is harmless. I map: visuals→ENEMY-V2-03 (per REQUIREMENTS letter), mix→ENEMY-V2-04 (per task brief) — both items are delivered regardless.
> - **Visual:** REQUIREMENTS says "color + optional letter W/Ł/M"; the **user's final D-03 decision supersedes**: all red, distinct *shapes*, *word* labels ("wilk"/"łucznik"/"tank"). This still satisfies the requirement's intent (typy są wizualnie rozróżnialne).
> - **Color in REQUIREMENTS ENEMY-V2-01/02** (ciemnoszary/zielonkawy/ciemnoczerwony) is overridden by D-03 (all red). The `color` field still exists in EnemyData for flexibility.

---

## 3. Enemy / EnemyAI consume the SO at runtime (D-07, ENEMY-V2-01)

**Single configuration entry point** to avoid spawn-ordering bugs: `Enemy.Configure(EnemyData d)`:
1. set `data = d`;
2. set Unit stats: `maxHP = d.maxHP; currentHP = d.maxHP; damage = d.damage; attackInterval = d.attackInterval;`
3. set movement: `secondsPerCell = d.speed` — `Unit.secondsPerCell` is `protected`, so either (a) add a `protected` setter / `SetSecondsPerCell(float)` on `Unit`, or (b) make Enemy expose it. Recommend a small protected method on `Unit` (`protected void SetSecondsPerCell(float s)`) — minimal, reusable for future data-driven units.
4. configure the sibling AI: `GetComponent<EnemyAI>()?.ApplyData(d)` (range + isRanged). Note EnemyAI is `AddComponent`-ed by the spawner **before** `Configure` is called, so the component exists; still null-check.

**Call-site change in `RaidEvent.SpawnWave`** (per spawned enemy):
```
Enemy e = UnitSpawner.Spawn<Enemy>(cell.x, cell.y);
var ai = e.gameObject.AddComponent<EnemyAI>();
ai.Configure(citadel, aggroRadius, repathInterval);  // existing brain wiring (unchanged)
e.Configure(type);                                   // NEW: SO stats → Unit + ai range/ranged
UnitSpawner.ApplyEnemyVisual(e, type);               // NEW: shape sprite + label (see §7)
```
Order note: call `Configure(type)` AFTER `Initialize` (Spawn already calls Initialize, which set HP-bar from the default maxHP). Setting `maxHP/currentHP` in Configure then firing `OnHealthChanged` (or rebuilding) keeps the HP bar correct — see §7 caveat.

**Keep `Enemy.Awake()` hardcoded defaults** as Inspector fallbacks for a prefab dropped without data (null-safe; no NRE).

**EnemyAI changes (data only, no new behavior):**
```csharp
// new fields
[SerializeField] int attackRange = 1;
[SerializeField] bool isRanged = false;
public void ApplyData(EnemyData d) { attackRange = Mathf.Max(1, d.attackRange); isRanged = d.isRanged; }
```
The brain's Citadel-attack adjacency check stays melee in Phase 8 (Phase 9 will use `attackRange`/`isRanged` to shoot). Storing them now satisfies ENEMY-V2-01 (stats from data) and primes Phase 9. **Do not** change the MarchToCitadel/HuntDefender logic.

---

## 4. Type-MIX weighting (D-04, ENEMY-V2-04)

### Data model added to RaidConfig

```csharp
[System.Serializable] public class TypeWeight { public EnemyData type; public float weight = 1f; }
[System.Serializable] public class RaidMix { public int fromRaidNumber = 1; public TypeWeight[] weights; }
[SerializeField] RaidMix[] mixSchedule;     // author in the RaidConfig component Inspector

public EnemyData PickType(int raidNumber)   // highest mix whose fromRaidNumber <= raidNumber, then weighted roulette
```

Selection: choose the `RaidMix` with the greatest `fromRaidNumber ≤ raidNumber`; weighted-random a `type` (cumulative-weight roulette). Null-safe: if `mixSchedule` empty → fall back to a single default EnemyData reference (so a misconfigured scene still spawns wolves, not nothing).

### Recommended weight table (open question → default; tune in Phase 13)

| Raid # bracket | Wilk | Łucznik | Tank | Rationale |
|----------------|------|---------|------|-----------|
| `fromRaidNumber=1` (raids 1–2) | 100 | 0 | 0 | pure wolves; teach the loop |
| `fromRaidNumber=3` (raids 3–4) | 60 | 30 | 10 | introduce ranged + first tank |
| `fromRaidNumber=5` (raids 5–6) | 40 | 35 | 25 | mixed pressure |
| `fromRaidNumber=7` (raids 7+) | 25 | 40 | 35 | heavy/ranged dominant |

Weights are relative (need not sum to 100). `raidNumber` does not exist yet → **add `int raidNumber` to RaidEvent**, incremented once per raid that actually spawns. (Static field or RaidConfig-held counter so it survives across RaidEvent instances, which are `new`-ed per raid by `GameEventSystem.StartEvent`. Recommend storing the counter on `RaidConfig` (the persistent MonoBehaviour) or a static on RaidEvent; **RaidConfig is cleanest** since RaidEvent is re-instantiated each raid.)

---

## 5. Dual BUDGET spawn algorithm (D-06, ENEMY-04)

Builds on 05-01's HP-budget loop; adds the **dmg/min** cap (activates the reserved `dmgPerMinBudget` knob).

### Budget curves (both grow with DayNumber)

```csharp
// RaidConfig (rename existing perDayHpBudget kept; add dmg/min curve)
public int   BaseHpBudget;     public int PerDayHpBudget;      // existing (60 / 20)
public int   BaseDmgPerMin;    public int PerDayDmgPerMin;     // NEW (replaces reserved =0)
public int HpBudgetForDay(int d)      => BaseHpBudget  + PerDayHpBudget  * Mathf.Max(0, d-1);
public int DmgPerMinBudgetForDay(int d) => BaseDmgPerMin + PerDayDmgPerMin * Mathf.Max(0, d-1);
```

> ⚠️ **Tuning trap (from the math):** wolf dmg/min = 180, tank = 280. If `BaseDmgPerMin` is low (e.g. CONTEXT's reserved 0, or ~120), the dmg/min cap silently zeroes the very first raid — not even one enemy fits. **The dmg/min cap must be a SOFT GUARD RAIL**, generously above one strong unit's dmg/min, so the **HP budget stays the primary dial**. Recommended defaults (option A):
> - `BaseHpBudget = 60`, `PerDayHpBudget = 20` (keep 05-01).
> - `BaseDmgPerMin = 600`, `PerDayDmgPerMin = 150`.
> Day 1: HP budget 60 → e.g. 4 wolves (4×15=60). Their dmg/min = 720 > 600 → the guard trims to ~3 wolves (540 ≤ 600). That's an acceptable, intentional trim. Lower the guard later only if raids feel weak; never below ~2× the strongest unit's dmg/min.
> (Option B — dmg/min as a co-equal hard cap with a lower HP budget — risks empty raids; not recommended for MVP.)

### Loop (replaces the `ENEMY_HP` loop in `SpawnWave`)

```
day   = DayNightCycle.Instance?.DayNumber ?? 1
hpCap = config.HpBudgetForDay(day);   dmgCap = config.DmgPerMinBudgetForDay(day)
spentHp = 0; spentDpm = 0; spawned = 0; safety = 0
while (spentHp < hpCap && spawned < maxEnemies && safety < SAFETY_CAP):
    safety++
    type = config.PickType(raidNumber)
    bool fitsHp  = spentHp  + type.maxHP          <= hpCap
    bool fitsDpm = dmgCap <= 0 || spentDpm + type.DamagePerMinute <= dmgCap
    if (!fitsHp || !fitsDpm):
        reroll++; if (reroll > MAX_REROLL /*~4*/) break; else continue   // try a cheaper type before giving up
    reroll = 0
    pick free edge cell (existing RandomCellOnEdge + occupancy checks)
    Enemy e = UnitSpawner.Spawn<Enemy>(...); ai = AddComponent<EnemyAI>(); ai.Configure(...)
    e.Configure(type); UnitSpawner.ApplyEnemyVisual(e, type)
    spentHp += type.maxHP; spentDpm += type.DamagePerMinute; spawned++
    // (existing code spawns all in one frame; optional spawnStagger via coroutine is NOT in 05-01 — keep single-frame unless added)
```
Keep the existing edge-cell selection, occupancy checks, `maxEnemiesPerRaid` cap, and the `SAFETY_CAP`/attempts guard. Keep the end-on-kill-all + Citadel-destroyed conditions untouched.

---

## 6. AUTO-TRIGGER scheduler (D-05, EVT-05)

New `Events/RaidScheduler.cs` MonoBehaviour. Subscribe to `DayNightCycle.OnPhaseChanged` (there is **no** `OnNewDay`) and treat a flip **to `Phase.Day`** as a new day (matches `DayNumber++` on dawn).

```csharp
[SerializeField] int graceDays = 3;          // no auto-raid while DayNumber <= graceDays
[SerializeField] int firstInterval = 3;      // days between early auto-raids
[SerializeField] int minInterval = 1;        // floor
[SerializeField] int speedUpEveryNRaids = 2; // shrink interval by 1 every N auto-raids
int nextRaidDay, autoRaidCount, currentInterval;
```

Subscribe in `OnEnable`, unsubscribe in `OnDisable`. On each flip-to-Day, read `DayNightCycle.Instance.DayNumber` and:
1. `day <= graceDays` → return (grace, D-05).
2. `day < nextRaidDay` → return.
3. `GameEventSystem.Instance.isEventActive || RaidEvent in progress` → **defer**: `nextRaidDay = day + 1`, return (EVT-06 — never stack/double-event; defer is cleaner than dropping).
4. else `bool started = GameEventSystem.Instance.StartEvent<RaidEvent>();` if `started`: `autoRaidCount++`; every `speedUpEveryNRaids` raids `currentInterval = Mathf.Max(minInterval, currentInterval-1)`; `nextRaidDay = day + currentInterval`. If `!started` (race) → defer as in (3).

Init `currentInterval = firstInterval; nextRaidDay = graceDays + 1`.

**"Raid in progress" check:** `GameEventSystem.Instance.IsActive<RaidEvent>()` (exists) — preferred over adding a new flag.

Escalation example (grace 3, first 3, min 1, speedUp 2):

| Auto-raid # | DayNumber fired | interval applied after |
|-------------|-----------------|------------------------|
| 1 | 4 | 3 |
| 2 | 7 | 3 → (2 raids done) 2 |
| 3 | 9 | 2 |
| 4 | 11 | 2 → 1 |
| 5+ | every day | 1 |

**Manual button coexists (D-05):** `RaidButtonHandler.TriggerRaid()` → `StartEvent<RaidEvent>()` unchanged; EVT-06 already blocks a manual raid during another event. A manual raid during grace is allowed (player-initiated); the scheduler only reads state, adds no extra lock.

Persistence of `nextRaidDay`/counters across save/load = out of scope (no save system yet).

---

## 7. Per-type VISUAL: red + distinct shape + world-space label (D-03, ENEMY-V2-03)

### Shapes — recommended: runtime procedural sprite (cached)

Extend `UnitSpawner` with `static Sprite MakeShapeSprite(EnemyShape, Color, int px=32)` drawing the shape into the pixel buffer (point-in-triangle / diamond / hexagon / circle tests; Square reuses the existing fill path). Cache per `(shape,color)` in a `Dictionary` so each combo's texture is generated once (≤ 5 shapes × few colors). Rationale: zero asset dependency, matches the existing "kwadraty jako sprite" placeholder philosophy (CLAUDE.md), one code path, no per-type prefab. `EnemyData.spriteOverride` is the escape hatch for real art later.

Alternatives considered & rejected for now: pre-made PNG sprite-swap (needs HUMAN art + import friction), mesh/LineRenderer polygons (heavier, no benefit at placeholder stage), Unity built-in sprites (only square/circle).

**HP-bar interaction caveat:** `Unit.Initialize` already builds a `UnitHealthBar` bound to the default maxHP and tints the sprite to `UnitColor` (red). For enemies we (a) swap the SpriteRenderer's sprite to the shape sprite (color stays red via `UnitColor`/`data.color`), and (b) set HP **after** in `Configure`, firing `OnHealthChanged` so the bar reflects the SO maxHP. Apply the shape sprite in `ApplyEnemyVisual` (called after Spawn/Configure). Keep `data.color` == red so the existing tint is consistent.

### World-space label — recommended: mirror the UnitHealthBar follow pattern

A child "Label" GameObject parented under the enemy (so it dies with it), repositioned in `LateUpdate` at `+~0.5` cell above, sorting just above the body (like `UnitHealthBar.sortingOrder = ownerRenderer.sortingOrder + N`). Text set **once** on spawn (no per-frame string alloc).

Renderer choice — two options, PLAN makes it a confirm-in-Editor decision:
- **`TextMesh` (3D, legacy)** — zero new package dependency, simplest, fine for a small placeholder label. **Recommended default** to avoid TMP setup friction.
- **`TextMeshPro` (3D world-space, not UGUI)** — crisper; TMP is already used in the project (`RaidButtonHandler` imports `TMPro`), so the package exists, but world-space TMP may prompt "Import TMP Essentials" once. Acceptable if the team prefers crisp text.

Either way: white text, small (~0.15–0.2 world units), centered, billboard not required (fixed iso camera). Add `UnitSpawner.ApplyEnemyVisual(Enemy e, EnemyData d)` as the single visual entry point (shape sprite + label).

---

## 8. Unity 6 notes + performance

- Unity 6: `ScriptableObject` + `CreateAssetMenu` unchanged; TMP bundled; `Texture2D` runtime gen fine (`tex.Apply()` once). Reuse one sprite per shape+color via a static cache (mirrors `UnitSpawner.GetUnitSprite` / `UnitHealthBar.GetBarSprite`).
- Perf target: ~30 enemies + 5–15 defenders. Procedural sprites generated once per type (cached) → negligible. Labels: ~30 `TextMesh`/TMP objects is fine; set text once. Weighted pick is O(3) per spawn; mix-schedule lookup O(len) once per raid — trivial.
- The whole raid spawns in **one frame** today (no `spawnStagger` in 05-01). 30 instantiations + 30 sprite assigns + 30 labels in a single frame is acceptable for placeholders; if a hitch appears, a `spawnStagger` coroutine is a cheap follow-up (note it, don't require it).
- Domain-reload: `UnitRegistry.ResetStatics` already handles stale statics; if `raidNumber` is a static on RaidEvent, add it to a `[RuntimeInitializeOnLoadMethod]` reset (or store on RaidConfig, reset in `Awake`). **Recommend RaidConfig-held counter** to sidestep static-reload concerns.
- Avoid `FindObjectsByType` in hot paths — none added (RaidEvent's one-time Citadel lookup stays).

---

## 9. Decisions summary → defaults for open questions

| Open question | Recommended default |
|---------------|---------------------|
| HP budget growth | `BaseHpBudget=60`, `PerDayHpBudget=20` (keep 05-01) |
| dmg/min budget growth | soft guard rail (option A): `BaseDmgPerMin=600`, `PerDayDmgPerMin=150` |
| Type-mix weights per raid# | §4 table (brackets at raid 1/3/5/7) |
| Auto-trigger cadence | grace=3 days; interval 3→2→1, −1 every 2 auto-raids, floor 1 |
| EVT-06 contention | defer to next day (never stack/drop) |
| `raidNumber` storage | counter on RaidConfig (persistent MB), reset in Awake — avoids static-reload issues |
| Shape rendering | runtime procedural sprite in UnitSpawner (cached); `spriteOverride` escape hatch |
| Label rendering | world-space child (UnitHealthBar follow pattern); `TextMesh` default (zero-dep), TMP optional |
| Movement field | EnemyData `speed` = seconds/cell (lower=faster); maps to `Unit.secondsPerCell` via a protected setter |
| Multi-wave (ENEMY-05) | out of scope — single wave from 05-01 suffices |

## 10. Scope boundaries

- **IN:** `EnemyData` SO + 3 assets; `Enemy`/`EnemyAI` read SO (HP/dmg/atk/speed/range/isRanged); RaidConfig mix-schedule + dual-budget curves + `PickType`; RaidEvent weighted dual-budget spawn + raidNumber counter; RaidScheduler auto-trigger (EVT-05) honoring EVT-06; UnitSpawner per-type shape + world-space label.
- **OUT (Phase 9):** archer ranged-shot behavior + shot visual (line + optional hit particle, D-08) — Phase 8 only stores `isRanged`/`attackRange`.
- **OUT:** changing the EnemyAI March/Hunt logic; defender balancing; save/load of scheduler state; multi-wave; final iso art.
