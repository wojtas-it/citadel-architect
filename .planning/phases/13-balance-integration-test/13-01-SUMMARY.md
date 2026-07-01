# Plan 13-01 — Execution Summary (Balance & Integration Test, FINAL)

**Phase:** 13-balance-integration-test (FINAL)
**Plan:** 13-01
**Branch:** feature/phase-13-exec
**Base verified:** yes — branched from `f9ee2fd` (Phase 11 merged; 4.2 + 5/6/7/8/9/10/11/12 + 4/4.1 all in master)
**Executed:** 2026-05-30
**Status:** CODE complete; integration play-test is HUMAN (see 13-MANUAL-CHECKLIST.md)

---

## Commits (ordered)

1. `feat(13): day-length single source of truth (BAL-01)` — **cc90415**
   (DayNightCycle getters + HealingManager reads them).
2. `docs(13): SUMMARY + master integration checklist (BAL-01/BAL-02)` — this commit
   (13-01-SUMMARY.md + 13-MANUAL-CHECKLIST.md).

> Task 1's headline "stat-override in Awake()" fix turned out to be **already done**
> upstream (Phases 8/12 landed after the research was written) -> verify-only, no code
> change. B1 is verify-only (already center-anchored). So the only code commit is the
> day-length getter (the one genuine knob-fidelity gap that remained).

## Exact file list

**Code changed (commit cc90415):**
- `Assets/Scripts/Core/DayNightCycle.cs` — added public getters `DayDuration`,
  `NightDuration`, `FullDayLength`.
- `Assets/Scripts/Core/HealingManager.cs` — added private `HealDayLength` property that
  reads `DayNightCycle.Instance.FullDayLength` (falls back to serialized `dayLengthSeconds`
  when no DayNightCycle); `TickHealing` now divides by `HealDayLength`; stale tooltip updated.

**Docs created:**
- `.planning/phases/13-balance-integration-test/13-01-SUMMARY.md` (this file)
- `.planning/phases/13-balance-integration-test/13-MANUAL-CHECKLIST.md`

---

## BALANCE-KNOB AUDIT result (BAL-01)

### Headline finding: the "stat-override in Awake()" gap is ALREADY FIXED upstream
The research (written before Phases 8/12 merged) flagged that `Civilian`/`Warrior`/`Enemy`
hardcode stats in `Awake()`, making them non-tunable. **In the current code all three are
inspector/SO-driven** — no code change was needed:

- **Warrior** (`Units/Warrior.cs`) — Phase 12. Effective stats come from SerializeField
  `baseMaxHP=50`, `baseDamage=10`, `levelMultiplier = {1.0, 1.2, 1.5}` via
  `RecomputeStats(level)` (level from `WorkerSlots.Level`). `Awake()` still has a one-line
  placeholder (`maxHP=50; currentHP=50; damage=10; attackInterval=1.0`) but it is
  **superseded** by `RecomputeStats()` at deploy (the seam RaidEvent / KoszaryTraining call),
  so the tunable SerializeField path wins. L1 baseline 50/10 preserved. (That Awake line is
  now functionally dead for deployed warriors — documented, not changed, to avoid risk in the
  final phase.)
- **Civilian** (`Units/Civilian.cs`) — `Awake()` assigns from SerializeField **`civilianHP=20`**,
  `civilianDamage=3`, `civilianAttackInterval=1.2`. Inspector-tunable. (NOTE: actual default
  HP is **20**, not the 10 the old research guessed.)
- **Enemy** (`Units/Enemy.cs`) — `Awake()` calls `Configure(data)` when an `EnemyData` is
  assigned; otherwise sets fallback placeholders (20/8/1.0). `Configure(EnemyData)` (called by
  the raid spawn path) is authoritative when a type is assigned. The two paths do **not**
  fight (fallback only runs when `data == null`).

### Stat source-of-truth resolution (the requested deconfliction)
| Unit type | Single source of truth | Notes |
|-----------|------------------------|-------|
| **Warrior** | `Warrior` SerializeFields (`baseMaxHP/baseDamage` + `levelMultiplier`) via `RecomputeStats(level)` | Level from `WorkerSlots.Level` at deploy; L1 baseline 50/10. Awake placeholder is overwritten by RecomputeStats. |
| **Civilian** | `Civilian` SerializeFields (`civilianHP=20 / civilianDamage=3 / civilianAttackInterval=1.2`) | Applied in `Awake()`. |
| **Enemy** | `EnemyData` SO via `Configure()` when assigned; else `Enemy` fallback placeholders (20/8/1.0) | `data != null` guard keeps the two paths from conflicting. |
| base `Unit` | public `maxHP/currentHP/damage/attackInterval`, SerializeField `secondsPerCell` | Subclasses set the effective values; base fields are the storage. |

So: **inspector / EnemyData / level-scaling do not conflict.** No edit required; documented.

### Code change actually made (the one real fidelity gap left): day-length SoT
`DayNightCycle.dayDuration/nightDuration` were private with no getter, so
`HealingManager.dayLengthSeconds = 270` duplicated `180+90` and would silently drift on
rebalance. Fixed:
- `DayNightCycle`: `public float DayDuration => dayDuration;`,
  `public float NightDuration => nightDuration;`,
  `public float FullDayLength => dayDuration + nightDuration;`
- `HealingManager`: new private `HealDayLength` reads `DayNightCycle.Instance.FullDayLength`
  when present, else the serialized fallback; `TickHealing` divides by it. Behaviour
  unchanged at defaults (180+90 = 270).

### Tunable vs fixed — verdict
**Every key balance stat is inspector/SO-editable without recompile.** The only true fidelity
gap that remained was the day-length duplication (fixed above). All Phase 8/12 gaps the old
research flagged are **closed**: EnemyData SO exists, Warrior level scaling exists, auto-raid
RaidScheduler exists, training (bread) cost exists (`KoszaryTraining.trainCostPerLevel`, NOT on
WorkerSlots as the research guessed).

---

## Consolidated BALANCE-KNOB TABLE (every tunable field: file + default + meaning)

> Inspector = scene-component SerializeField/public. SO = ScriptableObject asset.

### Units
| Field | File | Default | Meaning |
|-------|------|--------:|---------|
| `maxHP` / `currentHP` / `damage` / `attackInterval` | `Units/Unit.cs` | 10/10/5/1 | base storage (subclasses set effective) |
| `secondsPerCell` | `Units/Unit.cs` | 1.2 | move speed (s per grid cell) |
| `baseMaxHP` / `baseDamage` | `Units/Warrior.cs` | 50 / 10 | warrior L1 base |
| `levelMultiplier` | `Units/Warrior.cs` | {1.0, 1.2, 1.5} | L1/L2/L3 scaling -> 50/10, 60/12, 75/15 |
| `civilianHP` / `civilianDamage` / `civilianAttackInterval` | `Units/Civilian.cs` | 20 / 3 / 1.2 | civilian-defender stats |
| Enemy fallback `maxHP/damage/attackInterval` | `Units/Enemy.cs` (Awake) | 20 / 8 / 1.0 | enemy stats when no EnemyData assigned |

### EnemyData (SO, `Units/EnemyData.cs`) — per enemy type (class defaults)
| Field | Default | Meaning |
|-------|--------:|---------|
| `enemyName` / `label` | "Wilk" / "wilk" | display name / world-space label |
| `maxHP` / `damage` | 15 / 3 | type HP / damage |
| `attackInterval` | 1.0 | s between attacks |
| `speed` | 0.4 | s per cell (lower = faster; tank ~0.8) |
| `attackRange` | 1 | tiles (1 = melee; >1 ranged, Phase 9) |
| `isRanged` | false | ranged vs melee |
| `color` / `shape` | red / Square | placeholder visuals (all enemies red) |
| `spriteOverride` | none | optional final-art sprite |
> Create instances via **Assets > Create > Citadel > Enemy Data**. **NO instance assets
> (Wilk/Lucznik/Tank) exist in the repo yet** — see "incomplete" below.

### Day/Night (`Core/DayNightCycle.cs`)
| Field | Default | Meaning |
|-------|--------:|---------|
| `dayDuration` / `nightDuration` | 180 / 90 | phase lengths (s); also exposed via getters now |
| `isRunning` | true | cycle running |
| `nightAlpha` / `fadeDuration` | 0.4 / 2.5 | overlay alpha / fade (s) |
| `skipPhaseKey` | N | debug skip key |

### Healing (`Core/HealingManager.cs` + `Buildings/HospitalBuilding.cs`)
| Field | Default | Meaning |
|-------|--------:|---------|
| `dayLengthSeconds` | 270 | **fallback only** now (live value from DayNightCycle.FullDayLength) |
| `homeRatePerDay` | 0.5 | home heal progress/day (2 days to full) |
| `hospitalRatePerDay` | 1.0 | hospital heal/day (1 day, 2x) |
| `allowBonusWithoutWorker` | false | hospital bonus without a worker |
| `patientSlots` (HospitalBuilding) | 2 | hospital beds |

### Raid budget / mix / AI (`Events/RaidConfig.cs`, MonoBehaviour on a scene object)
| Field | Default | Meaning |
|-------|--------:|---------|
| `baseHpBudget` / `perDayHpBudget` | 60 / 20 | enemy HP budget = base + perDay*(DayNumber-1) |
| `dmgPerMinBudget` | 0 | legacy reserve (Phase 5) |
| `baseDmgPerMin` / `perDayDmgPerMin` | 600 / 150 | soft dmg/min guard-rail (keep high; HP budget is the lever) |
| `mixSchedule` (RaidMix[]) | empty | per-raid-number weighted enemy mix |
| `fallbackType` (EnemyData) | none | type used when mix empty/invalid |
| `warningSeconds` | 4 | warning before spawn |
| `maxEnemiesPerRaid` | 30 | hard enemy cap |
| `defaultAggroRadius` | 3 | seeds EnemyAI aggro |
| `repathInterval` | 0.5 | seeds EnemyAI re-path (s) |

### Auto-raid scheduler (`Events/RaidScheduler.cs`) — Phase 8 — **DAY-based**
| Field | Default | Meaning |
|-------|--------:|---------|
| `graceDays` | 3 | no auto-raid while DayNumber <= 3; first on Day 4 |
| `firstInterval` | 3 | initial gap (days) between auto-raids |
| `minInterval` | 1 | floor on the gap (days) |
| `speedUpEveryNRaids` | 2 | every N auto-raids the interval shrinks by 1 (3->2->1) |
> **Auto-raid counts DAYS, not seconds** — the old "[60,120] s" target does not match the
> shipped scheduler. EC-2/S5 re-scoped accordingly.

### Training (`Buildings/KoszaryTraining.cs`) + barracks (`Buildings/WorkerSlots.cs`)
| Field | Default | Meaning |
|-------|--------:|---------|
| `trainDuration` (KoszaryTraining) | 10 | training time (s game-time; night pauses) |
| `trainCostPerLevel` (KoszaryTraining) | {3, 6} | bread cost lvl1->2 (3), lvl2->3 (6) |
| `level` / `maxLevel` (WorkerSlots) | 1 / 3 | barracks level -> warrior scaling |
| `maxWorkers` / `assignedWorkers` (WorkerSlots) | 0 / 0 | seeded from BuildingData.maxWorkers |
| `instantActivate` (WorkerSlots) | false | activate slot on assign vs on settler arrival |

### Buildings (SO, `Buildings/BuildingData.cs` + `Buildings/Data/*.asset`)
| Field | Meaning |
|-------|---------|
| `gridSize`, `woodCost`, `stoneCost` | footprint + build cost |
| `populationProvided`, `maxWorkers`, `isBarracks` | housing / workers / barracks flag |
| `recruitWoodCost`, `recruitStoneCost` | recruit cost |
| `isHealer`, `isProducer`, `producedResource`, `productionAmount`, `productionInterval` | hospital / production chain |
| `maxHP`, `canBeDestroyed` | building HP |
| **Citadel.asset confirmed:** name "Cytadela", gridSize 3x3, maxHP 150, canBeDestroyed 0 | CIT-01 satisfied, inspector-editable SO |

### Economy / map
| Field | File | Default | Meaning |
|-------|------|--------:|---------|
| `drewno/kamien/zboze/maka/chleb/jagody` | `Core/ResourceManager.cs` | 50/30/20/0/0/0 | starting resources |
| `gridWidth/gridHeight/cellSize` | `Grid/GridManager.cs` | 50/50/1 | map size (perf-relevant) |

---

## B1 VERIFY result (EC-1) — VERIFIED FIXED BY CODE

`Buildings/BuildingSystem.cs` (committed HEAD) uses one **center-anchored** convention
across all three sites (check == reserve == preview), so even-size (2x2) footprints no
longer mismatch. Confirmed via grep:
- `PlaceBuilding` (L117-122, L156): `originX = gridPos.x - gridSize.x/2`,
  `originY = gridPos.y - gridSize.y/2`; refuse if `AreCellsOccupied(originX,originY,gridSize)`;
  reserve `SetCellsOccupied(originX,originY,gridSize,true)`. Comment literally says "B1 fix".
- `PlaceCitadel` (L399-403, L419): same `gridPos - gridSize/2` origin; `AreCellsOccupied`
  check + `SetCellsOccupied` -> the Citadel **does register** its 3x3 cells (closes the
  residual root-cause the research flagged).
- `UpdateGhostBuilding` (L460-468): same origin; `canPlace = !AreCellsOccupied(origin,size)` —
  the ghost validity color matches the exact cells that are checked/reserved.

=> check / reserve / preview agree for 1x1, 2x2, 3x3. **No code change needed.** The actual
overlap play-test (all 4 directions) is **HUMAN** (EC-1 in the checklist).

---

## COMPILE-GATE audit findings

| Check | Result |
|-------|--------|
| `.cs` files | **64**, **all have a `.cs.meta`** (no missing meta) |
| Namespaces | **all global** (0 files declare a namespace) — consistent |
| Duplicate type names | **NONE** (73 distinct types; no name defined in >1 file) |
| Merge conflict markers (`<<<<<<<` / `=======` / `>>>>>>>`) | **NONE** in any `.cs` |
| `NotImplementedException` / throw-stubs | **NONE** |
| `.orig` merge-leftover files | **NONE** under `Assets/Scripts` |
| `CitadelTarget` (flagged possible Phase-5 stub) | **COMPLETE** — plain C# class built once per raid by `RaidEvent.OnStart`; holds `Health`/`Building`, precomputed `RingCells`, and `ChebyshevToFootprint` / `NearestFootprintCell` / `IsCellAdjacentToFootprint` helpers (used by EnemyAI + ranged Phase 9). Not a stub. |

**RISK / things for the human to confirm on first compile (none blocking):**
- **No `EnemyData.asset` instances exist** in the repo — the SO class is complete but the
  type assets (Wilk/Lucznik/Tank) are not authored. The raid picks from
  `RaidConfig.mixSchedule` / `fallbackType` (scene-wired); if both empty, `Enemy.cs` spawns
  the single fallback enemy (20/8) with a warning. So **raids still run** but **mixed/ranged
  enemies need the assets created + assigned**. HUMAN scene/asset work, not a compile error.
- Everything else is code-clean; first compile should be green.

---

## CODE-done vs HUMAN

**CODE (done this phase):**
- Day-length single-source-of-truth (DayNightCycle getters + HealingManager wiring).
- Verified (no change needed): subclass stat tunability, stat source-of-truth, B1
  center-anchor, compile-gate.

**HUMAN (cannot be done by SDK):**
- All integration scenarios S1-S6 + EC-1..EC-4 (Unity Play/Build) — see 13-MANUAL-CHECKLIST.md.
- FPS measurement (S1-S4, EC-3).
- Iterative balance tuning of the knob table against scenario outcomes.
- Scene wiring: raid button, prefabs, and authoring + assigning the EnemyData assets.

---

## Integration scenario list (delivered in 13-MANUAL-CHECKLIST.md)
S1 raid-by-day/3xL1/mixed · S2 raid-at-night · S3 raid-no-warriors · S4 raid-L3 ·
S5 auto-raid grace+escalation (DAY-based) · S6 Susza-lock · EC-1 B1 overlap ·
EC-2 first-auto-raid (Day 4) · EC-3 30+ unit FPS>=30 · EC-4 population<->settler reconciliation.

---

## Whole-milestone "looks incomplete" notes (this is the LAST phase)

1. **EnemyData type assets missing** — biggest content gap; mixed/ranged raids depend on
   them. Code degrades gracefully to a single fallback enemy (game still playable), but the
   milestone's "Wilk / Lucznik / Tank" flavour needs them authored + assigned to RaidConfig.
2. **Scene integration is the real remaining work** — all systems are code-complete but the
   milestone's value (a playable raid) needs prefabs / SO assets / the raid button wired into
   `GameScene.unity` and exercised via the S1-S6 checklist. Per CONTEXT this was always the
   human/scene part; nothing code-side blocks it.
3. **Auto-raid timing mismatch vs REQUIREMENTS** — REQUIREMENTS/CONTEXT say "first auto-raid
   60-120 s"; the shipped `RaidScheduler` is **DAY-based** (first on Day 4). Not a bug, but a
   spec-vs-impl drift the human may want to reconcile (either is defensible; document the
   chosen one).
4. **Warrior Awake placeholder line** is now functionally dead for deployed warriors
   (RecomputeStats overwrites it). Harmless; a future polish pass could reduce it to
   `currentHP = maxHP`. Left untouched to avoid risk in the final phase.
5. Everything the research flagged as "blocked on Phase 8/12" is now **unblocked**
   (RaidScheduler auto-raid, EnemyData SO, Warrior levels, training bread cost all exist).
