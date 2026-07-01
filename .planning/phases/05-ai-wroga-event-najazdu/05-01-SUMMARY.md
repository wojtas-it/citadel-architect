# 05-01 — SUMMARY: RaidEvent + Enemy AI + Citadel Attack + Lifecycle

**Plan:** `05-01-raidevent-enemy-ai-citadel-PLAN.md` (the raid spine)
**Branch:** `feature/phase-05-01-exec`
**Scope executed:** T1–T7 (code) + deliverable docs. **NOT** 05-02 (warriors) or 05-03 (flag).
**Build status:** NOT compiled/verified (no Unity/dotnet in this environment). Compile-consistency checked by grep against the symbols used. **Human must run the play-test in `05-01-MANUAL-CHECKLIST.md`.**

---

## What was built (T1–T7)

### T1 — `BaseGameEvent.Finish()` seam
`Assets/Scripts/Events/BaseGameEvent.cs`
- Added `private bool finished;`, `protected void Finish() => finished = true;`, and changed `IsFinished` to `finished || ElapsedTime >= Duration`. `finished` is reset to `false` in `Start()`.
- **Susza (EVT-02) intact:** `DroughtEvent` never calls `Finish()`, so its `IsFinished` collapses to the old `ElapsedTime >= 120f`. The 120s timer, the `StartDrought` button binding, the production-pause poll (`ProductionBuilding.IsActive<DroughtEvent>()`), and all logs are untouched.

### T2 — `RaidConfig` singleton
`Assets/Scripts/Events/RaidConfig.cs` (+ `.meta`)
- `RaidConfig.Instance` MonoBehaviour with SerializeFields: `baseHpBudget` (60), `perDayHpBudget` (20), `dmgPerMinBudget` (0, reserved Phase 8), `warningSeconds` (4), `maxEnemiesPerRaid` (30), `defaultAggroRadius` (3), `repathInterval` (0.5). Null-safe getters.
- `RaidEvent` reads it in `OnStart`; **if absent, RaidEvent falls back to hardcoded defaults** (does not crash). All raid tunables are SerializeField (BAL-01-ready).

### T3 — Live-unit registries + `Unit.IsEngagedInMelee`
`Assets/Scripts/Units/UnitRegistry.cs` (+ `.meta`), `Assets/Scripts/Units/Unit.cs`
- `UnitRegistry`: bounded static `HashSet<Enemy>` + `HashSet<Unit>` (defenders). Units add/remove in `Unit.OnEnable`/`OnDisable` (keyed off `this is Enemy`). Exposes `EnemyCount`, `Enemies`, `Defenders`. Cleared via `[RuntimeInitializeOnLoadMethod]` (domain-reload safety, RESEARCH §8). No per-tick `FindObjectsOfType`.
- `Unit.IsEngagedInMelee` read-only getter (delegates to the existing `FindNearestHostileNeighbor()`). Additive; the Phase 3 combat/movement loop is untouched.

### T4 — `RaidEvent : BaseGameEvent`
`Assets/Scripts/Events/RaidEvent.cs` (+ `.meta`), `Assets/Scripts/Events/CitadelTarget.cs` (+ `.meta`)
- `DisplayName "Najazd"`, `Duration 9999f` sentinel — ends by condition (`Finish()`), not the timer (D-04).
- `OnStart`: caches the Citadel via `FindObjectsByType<Building>(FindObjectsSortMode.None)` (Unity 6 API) into a `CitadelTarget` (Building + Health + precomputed walkable footprint ring); computes `hpBudget = base + perDay*(DayNumber-1)` (D-03a, reads `DayNightCycle.Instance.DayNumber`); starts the `warningSeconds` countdown (spawns immediately if 0).
- `OnTick`: after the warning, `SpawnWave()` once. Then polls — Citadel `CurrentHP <= 0` → log `"Cytadela zniszczona!"` + raise `static event Action OnCitadelDestroyed` (CIT-04 hook for Phase 7) + `Finish()`; else `UnitRegistry.EnemyCount == 0` → `Finish()` (kill-all end).
- `SpawnWave()` (isolated for Phase 13): one random edge; spawns `Enemy` from `UnitSpawner` until the next would exceed `hpBudget` (with one type, `floor(budget/20)`) or `maxEnemiesPerRaid`; attaches + `Configure`s an `EnemyAI` per enemy.
- `OnEnd`: `DeployDefenders()` / `ReturnDefenders()` are **no-op stubs for 05-02** (warriors).
- `CitadelTarget`: cached footprint geometry + `IsCellAdjacentToFootprint` Chebyshev test + the ring of surrounding walkable cells.

### T5 — `EnemyAI` MonoBehaviour
`Assets/Scripts/Units/EnemyAI.cs` (+ `.meta`)
- Added per spawned enemy. SerializeField `aggroRadius` + `repathInterval`; `Configure()` injects the cached `CitadelTarget` + tuned knobs and staggers the first re-path (random offset, RESEARCH §7).
- Throttled state machine (NOT per-frame pathfinding), **skipped while `IsEngagedInMelee`** (Phase 3 freeze fights for us):
  - `Decide()` (every `repathInterval`): nearest defender within `aggroRadius` (Chebyshev, from `UnitRegistry.Defenders`) → `mode=HuntDefender`, `MoveTo(cellAdjacentTo(defender))`; else `mode=MarchToCitadel`, `MoveTo(nearest reachable ring cell)`.
  - Per-frame Citadel-attack branch fires **only while `mode==MarchToCitadel` and adjacent**, on the enemy's own `attackInterval`, via `citadel.Health.TakeDamage(self.damage)`. **Defender-hunt has priority over the Citadel (D-01)** — the `mode` gate ensures a nearby defender preempts the Citadel attack.
- Only ever issues `MoveTo` (de-duped against the last goal) + ticks the Citadel attack; never re-implements unit melee.

### T6 — `RaidButtonHandler` repurposed
`Assets/Scripts/UI/RaidButtonHandler.cs` (UTF-8 preserved)
- onClick now `=> GameEventSystem.Instance.StartEvent<RaidEvent>()` (EVT-04). Removed `SpawnEnemyWave` + `GetRandomEdgeCell`/`GetOppositeEdgeCell` + `enemyCount`. Kept the button clone+relabel scaffolding; label changed to **"Wywołaj najazd"**.

### T7 — EVT-06 verification (no new code)
- The single-active-event lock lives in `GameEventSystem.StartEvent<T>()` (returns `false` + logs `"Zdarzenie już aktywne!"` when `activeEvents.Count > 0`). Because both `RaidEvent` and `DroughtEvent` go through the same path, the lock is symmetric. **Verified by code reading; must be confirmed in the play-test** (checklist items below).

---

## Key decisions / deviations
- **Defender priority via an `AiMode` gate** (deviation refinement): the first cut attacked the Citadel whenever adjacent regardless of nearby defenders. Fixed (commit `fix(05-01): give defender-hunt priority...`) so D-01 ("hunt nearest defender within ~3 cells has priority") holds: a defender within `aggroRadius` flips the mode and preempts the Citadel attack; after the defender dies the next throttle tick resumes marching/attacking.
- **`CitadelTarget` extracted as its own class** (not inlined into RaidEvent) so EnemyAI can hold a clean cached reference (Building + Health + ring + adjacency test) without re-scanning the scene — RESEARCH §0 Fact B + §7.
- **Citadel attack re-uses the Enemy's own `damage`/`attackInterval`** (not a separate config knob) so balance stays in one place; `RaidConfig.dmgPerMinBudget` is reserved for Phase 8.
- **`warningSeconds` is a minimal spawn delay** handled in `OnTick`, not a HUD (rich countdown = Phase 7 / UI-01). `0` = instant spawn.
- **Enemy HP for budgeting is a `const ENEMY_HP = 20`** matching `Enemy.Awake`. Phase 8 swaps to a per-type table; the budget SHAPE is already in place.

## How Susza (EVT-02) was kept intact
- The only framework edit is additive: `IsFinished` gained a `finished ||` prefix that is always `false` for Drought (it never calls `Finish()`), and `finished` resets in `Start()`. No change to `Duration`, `ElapsedTime`, the timer path, the `StartDrought` binding, the production poll, or any Drought log string.
- Verified by grep: `IsFinished` is read only in `GameEventSystem.Update`; `Finish()` is called only from `RaidEvent`.

## CODE done vs HUMAN (scene)
- **CODE (done):** T1–T7 — all scripts written, grep-checked for symbol/signature consistency, atomic commits.
- **HUMAN (scene — cannot be done by the agent):**
  1. Attach a `RaidConfig` component to a scene GameObject (e.g. the event/HUD manager). Optional but recommended — without it RaidEvent uses hardcoded defaults.
  2. Ensure a `RaidButtonHandler` and a `DebugSpawnInput` are present in the scene (existing components — see checklist).
  3. Run the play-test (below). **Nothing here is marked verified** — the human confirms.

## Next sequential steps (NOT in this plan)
- **05-02** — Warrior deploy/return + reconciliation + `WarriorAI` default defense (fills `DeployDefenders`/`ReturnDefenders` stubs; HIGH-risk population bookkeeping).
- **05-03** — Flag rally system (RallyController, panel "Flaga" button, FlagPlacement, click arbitration).

## Files
- `Assets/Scripts/Events/BaseGameEvent.cs` (modified — T1)
- `Assets/Scripts/Events/RaidConfig.cs` (+`.meta`) (new — T2)
- `Assets/Scripts/Units/UnitRegistry.cs` (+`.meta`) (new — T3)
- `Assets/Scripts/Units/Unit.cs` (modified — T3)
- `Assets/Scripts/Events/RaidEvent.cs` (+`.meta`) (new — T4)
- `Assets/Scripts/Events/CitadelTarget.cs` (+`.meta`) (new — T4)
- `Assets/Scripts/Units/EnemyAI.cs` (+`.meta`) (new — T5)
- `Assets/Scripts/UI/RaidButtonHandler.cs` (modified — T6)
