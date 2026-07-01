# Phase 08-02 — Raid type-mix + dual budget + auto-trigger — PLAN

**Requirements:** ENEMY-V2-04 (mix), ENEMY-04 (budget), EVT-05 (auto-trigger) (+ EVT-06 lock honored)
**Depends on:** 08-01 (`EnemyData` + 3 assets), Phase 5 (05-01 ✓)
**Status:** PLANNED

---

## Goal

Raids spawn a **weighted mix** of enemy types (D-04), bounded by a **dual budget** — total HP ≤ X and total dmg/min ≤ Y, both growing with `DayNumber` (D-06, building on 05-01's HP budget). Add an **auto-trigger scheduler** (D-05, EVT-05): first raid after a grace period, then increasing frequency, honoring the EVT-06 single-event lock; the manual button keeps working.

---

## Tasks

### T1 — RaidConfig: type-mix weights + PickType [CODE]
- Add to `Events/RaidConfig.cs`:
  - `[System.Serializable] class TypeWeight { public EnemyData type; public float weight = 1f; }`
  - `[System.Serializable] class RaidMix { public int fromRaidNumber = 1; public TypeWeight[] weights; }`
  - `[SerializeField] RaidMix[] mixSchedule;`
  - `[SerializeField] EnemyData fallbackType;` (used if `mixSchedule` empty/misconfigured — never spawn nothing).
  - `public EnemyData PickType(int raidNumber)` → highest `RaidMix` with `fromRaidNumber ≤ raidNumber`, then cumulative-weight roulette over its `weights`; null-safe fallback to `fallbackType`.

**Acceptance:** With the §4 default table, `PickType(1)` returns only Wilk; `PickType(7)` returns a distribution skewed to Łucznik/Miecznik (verify via repeated calls / debug histogram).

### T2 — RaidConfig: dual budget curves + raid counter [CODE]
- Replace reserved `dmgPerMinBudget=0` with curve fields `baseDmgPerMin`, `perDayDmgPerMin` + getters.
- Add methods `int HpBudgetForDay(int d)` and `int DmgPerMinBudgetForDay(int d)` (RESEARCH §5).
- Defaults (RESEARCH §5, option A — dmg/min as soft guard rail): `baseHpBudget=60`, `perDayHpBudget=20` (keep), `baseDmgPerMin=600`, `perDayDmgPerMin=150`.
- Add a persistent raid counter on RaidConfig: `int RaidNumber` + `int NextRaidNumber()` (increment + return), reset in `Awake` (avoids static domain-reload issues — RESEARCH §8/§9). RaidEvent is `new`-ed per raid, so the counter must live on the persistent MonoBehaviour.

**Acceptance:**
- `HpBudgetForDay(1)=60`, `(2)=80`; `DmgPerMinBudgetForDay(1)=600`, `(2)=750`.
- dmg/min budget is high enough that day-1 raids are HP-bound, not zeroed (RESEARCH §5 trap).
- `NextRaidNumber()` returns 1,2,3… across successive raids within one play session.

### T3 — RaidEvent: weighted dual-budget spawn [CODE]
- In `OnStart`, obtain `raidNumber = RaidConfig.Instance?.NextRaidNumber() ?? 1` (fallback 1 when no config).
- Rewrite the `SpawnWave()` loop (RESEARCH §5) — remove the single `ENEMY_HP` const:
  - compute `hpCap = HpBudgetForDay(day)`, `dmgCap = DmgPerMinBudgetForDay(day)` (null-safe fallbacks to current constants).
  - loop while `spentHp < hpCap && spawned < maxEnemies && safety < cap`: `type = config.PickType(raidNumber)`; check fits HP **and** dmg/min; if not, re-roll up to ~4× then break.
  - per spawn: existing edge-cell pick + occupancy checks → `UnitSpawner.Spawn<Enemy>` → `AddComponent<EnemyAI>()` → `ai.Configure(citadel, aggro, repath)` (unchanged) → `e.Configure(type)` (08-01) → `UnitSpawner.ApplyEnemyVisual(e, type)` (08-01).
  - accumulate `spentHp += type.maxHP`, `spentDpm += type.DamagePerMinute`.
- Keep `maxEnemiesPerRaid`, the attempts/safety guards, single random edge, and the end-conditions (kill-all via `UnitRegistry.EnemyCount==0`; Citadel destroyed) untouched.

**Acceptance:**
- A raid spawns multiple enemy **types** once weights diversify (not all identical).
- Total spawned HP ≤ HP budget and total dmg/min ≤ dmg/min budget (within one-unit granularity).
- No regression: EVT-06 lock respected; raid ends and `OnCitadelDestroyed`/kill-all still fire.

### T4 — RaidScheduler: auto-trigger with escalation [CODE]
- New `Events/RaidScheduler.cs` MonoBehaviour (attach to the GameObject holding RaidConfig / event manager).
- `[SerializeField]`: `graceDays=3`, `firstInterval=3`, `minInterval=1`, `speedUpEveryNRaids=2`.
- Subscribe `DayNightCycle.OnPhaseChanged` in `OnEnable`, unsubscribe in `OnDisable`. Treat a flip **to `Phase.Day`** as a new day (RESEARCH §6 — there is no `OnNewDay`).
- State: `nextRaidDay = graceDays+1`, `autoRaidCount=0`, `currentInterval=firstInterval`.
- On each flip-to-Day, read `DayNightCycle.Instance.DayNumber` and apply logic (RESEARCH §6):
  1. `day <= graceDays` → return.
  2. `day < nextRaidDay` → return.
  3. `GameEventSystem.Instance.isEventActive || GameEventSystem.Instance.IsActive<RaidEvent>()` → defer (`nextRaidDay = day+1`).
  4. else `bool started = GameEventSystem.Instance.StartEvent<RaidEvent>();` if started → `autoRaidCount++`; shrink `currentInterval` by 1 every `speedUpEveryNRaids` raids (clamp `minInterval`); `nextRaidDay = day + currentInterval`. If `!started` → defer (`nextRaidDay = day+1`).
- Null-safe: if `DayNightCycle.Instance`/`GameEventSystem.Instance` null → no-op + one warning.

**Acceptance:**
- No raid before `DayNumber == graceDays+1`.
- Raids fire automatically afterward at decreasing intervals (approx the §6 table).
- If another event (e.g. Drought) is active on the due day, the raid defers one day (no crash, no double-event — EVT-06).

### T5 — Manual button coexistence [CODE — verify only]
- Confirm `RaidButtonHandler.TriggerRaid()` → `StartEvent<RaidEvent>()` still works alongside the scheduler (EVT-06 already blocks during another event). No code change expected; add a note if any conflict found.

**Acceptance:** Manual button and auto-trigger never run two simultaneous raids; manual works during grace.

### T6 — Wire assets + scheduler in scene [HUMAN — Unity Editor]
- In the `RaidConfig` component Inspector: populate `mixSchedule` (4 brackets, RESEARCH §4) referencing the 3 EnemyData assets; set `fallbackType` = Wilk; set budget curve fields (T2 defaults).
- Add the `RaidScheduler` component to the GameObject holding RaidConfig; set grace/interval fields.
- (Scene/Inspector wiring — explicitly HUMAN; the planner/agent does not edit the scene.)

**Acceptance:** Playing from day 1: grace observed, first auto-raid fires around day `graceDays+1`, waves show mixed types within budget, budget grows on later days, manual button still works.

---

## Open questions → recommended defaults (tune in Phase 13)
- **dmg/min role:** soft guard rail (option A): `baseDmgPerMin=600`, `+150/day`; never below ~2× strongest unit dmg/min (RESEARCH §5 trap).
- **Mix weights per raid#:** RESEARCH §4 (brackets at raid 1/3/5/7).
- **Auto cadence:** grace 3 days; interval 3→2→1, −1 every 2 auto-raids, floor 1.
- **EVT-06 contention:** defer to next day.
- **raidNumber storage:** counter on RaidConfig (persistent), reset in Awake.

## Boundaries
- No new AI/targeting behavior; archer shot behavior + visual = Phase 9.
- Save/load of scheduler/raid counters = out of scope.
- Multi-wave (ENEMY-05) = out of scope (single wave from 05-01).
