# Plan 13-01: Balance Audit + B1 Verify/Fix + Integration Test Scenarios

**Phase:** 13-balance-integration-test (FINAL)
**Plan:** 13-01
**Status:** Ready
**Requirements:** BAL-01, BAL-02
**Depends on:** ALL prior phases (1-12 + 04.1/04.2). See 13-RESEARCH.md §5.
**Branch (this planning work):** feature/phase-13-plan

> **Allowed code touches (per CONTEXT):** balance value tuning + the **B1 fix** (already
> in code — degrades to verification). No new gameplay systems. Everything else is a
> designer-knob audit and scripted **human** play-test scenarios.

---

## Objective

1. **Audit & gap-fill** balance knobs so every key stat is inspector-editable without
   recompile (BAL-01) — the headline fix is making Civilian/Warrior/Enemy stats stop
   being overwritten in `Awake()`.
2. **Verify B1** (2×2 can't overlap the 3×3 Citadel) — already fixed in code; fall back
   to a code fix only if the play-test still fails.
3. **Deliver scripted integration-test scenarios** (S1-S6 + EC-1..EC-4) + a perf-check
   method, and run them as each upstream phase lands (BAL-02).

---

## Task Breakdown

> Tags: **[CODE]** = code edit during execution · **[HUMAN]** = manual play-test ·
> **[BLOCKED:Pn]** = cannot complete until Phase n is built.

### Task 1 — Balance-knob exposure audit & gap-fill  [CODE] (BAL-01)
Checklist source = **13-RESEARCH §1**. For each row:

1.1 **Verify exposed knobs reachable/sane** (no recompile): `Unit` fields,
   `DayNightCycle` durations, `BuildingData` assets (Citadel/House/WheatField/Quarry/
   Sawmill/Gatherers/Koszary/Hospital), `RaidConfig` component on its scene object,
   `HealingManager`/`HospitalBuilding`. Confirm `Citadel.asset` still reads maxHP=150.

1.2 **Fix knob-fidelity issues (the real BAL-01 code work):**
   - **(headline) Stop overwriting stats in `Awake()`** for `Civilian`, `Warrior`,
     `Enemy`. Today each `Awake()` hardcodes `maxHP`/`currentHP`/`damage`/`attackInterval`,
     so inspector values are ignored. Make them SerializeField defaults on each subclass
     (or per-prefab values) and only initialize `currentHP = maxHP` at spawn. Keeps the
     same starting numbers (Warrior 50/10, Civilian 10/3, Enemy 20/8) but makes them
     tunable. (O-3)
   - **Day-length single source of truth:** add public getter(s) to `DayNightCycle`
     (`dayDuration`/`nightDuration` or `FullDayLength`); have `HealingManager` read it
     instead of the local `dayLengthSeconds = 270`. (O-4)

1.3 **Record gaps owned by unbuilt phases** (do NOT implement here; ensure SerializeField
   when that phase lands):
   - **Warrior level scaling** (L1/L2/L3 mults on `Warrior.ApplyLevel`, level on
     `WorkerSlots`) → Phase 12. **[BLOCKED:P12]**
   - **Training bread cost** (`WorkerSlots.trainBreadCost`, default 1) → Phase 12. **[BLOCKED:P12]**
   - **`EnemyData` SO + 3 assets** (per-type HP/dmg/speed/interval/range/isRanged/color/
     spawnWeight) → Phase 8. **[BLOCKED:P8]**
   - **Auto-raid timing/escalation** (`firstRaidMin/Max` 60-120 s, interval, decay) →
     Phase 8 (EVT-05 deferred; not coded today). **[BLOCKED:P8]**

**Acceptance (Task 1):** A completed checklist showing every BAL-01 stat inspector-editable;
Civilian/Warrior/Enemy stats no longer overwritten in `Awake()`; `HealingManager` reads
day length from `DayNightCycle`; remaining gaps attributed to Phase 8/12 with the exact
field each must expose.

### Task 2 — B1 placement/footprint verify (fix only if needed)  [CODE/HUMAN] (EC-1, D-03)
B1 root cause (13-RESEARCH §2.2): corner-anchored check/reserve vs centered preview →
even-size (2×2) mismatch → overlap. **Already fixed** in `BuildingSystem.cs` (center-anchored
`origin = hovered - size/2` consistent across `PlaceBuilding`/`PlaceCitadel`/`UpdateGhostBuilding`).

**Step 2.0 — Verify (primary path):** Run EC-1 (Task 3). A 2×2 Koszary over/adjacent to
the 3×3 Citadel from all 4 directions must show red preview over any Citadel cell and be
refused. Confirm the Citadel registers its cells (runtime placement does via
`SetCellsOccupied`).
**Step 2.1 — Fix ONLY if EC-1 fails (fallback, 13-RESEARCH §2.3):** re-unify the three
sites on one `FootprintCells(origin,size)` helper; if a scene-placed Citadel doesn't
register cells, add a `Start()` that calls `SetCellsOccupied(gridX,gridY,gridSize,true)`.

**Files (only if fix needed):** `Assets/Scripts/Buildings/BuildingSystem.cs`,
optionally `Building.cs`/`CitadelTarget.cs`.

**Acceptance (Task 2):** EC-1 passes (preview/check/reserve agree for 1×1, 2×2, 3×3; no
Citadel overlap from any direction; no regression to normal placement).

### Task 3 — Integration-test scenario scripts  [HUMAN] (BAL-02)
Finalize the recipes from **13-RESEARCH §3** into a runnable manual checklist artifact
(produced at execution, e.g. `13-MANUAL-CHECKLIST.md`); execute each once its upstream
phase is built. Each = setup → trigger → expected → pass/fail (FPS ≥ 30, no crash).

- **S1** Raid by day, 3× warrior L1, mixed enemies. **[BLOCKED:P5(02),P6,P8]**
- **S2** Raid at night (warriors wake, civilians home). **[BLOCKED:P5,P6,P11]**
- **S3** Raid, no warriors (civilians defend). **[BLOCKED:P5,P6]**
- **S4** Raid, warriors L3 (visible delta vs S1). **[BLOCKED:P5,P12]**
- **S5** Auto-raid grace 60-120 s + escalation. **[BLOCKED:P8 — auto-raid not coded]**
- **S6** Susza-lock (EVT-06): second event blocked. **Testable once raid button wired (P5).**
- **EC-1** B1: 2×2 can't overlap 3×3 Citadel (= Task 2 verify). **Testable now.**
- **EC-2** First auto-raid ∈ [60,120] s (= S5). **[BLOCKED:P8]**
- **EC-3** 30+ enemies pathfinding, FPS ≥ 30. **[BLOCKED:P5,P8]**
- **EC-4** Population ↔ physical-settler reconciliation, no desync after recruit/death/heal/raid. **[BLOCKED:P5(02),04.2]**

**Acceptance (Task 3):** Every scenario has a written recipe; each runnable scenario
passes (FPS ≥ 30, no exceptions); blocked scenarios marked with the blocking phase and
re-run when unblocked. Final balance values tuned iteratively against outcomes (O-6 —
start from current defaults; do not pre-decide numbers).

### Task 4 — Performance check  [HUMAN] (BAL-02)
Per **13-RESEARCH §4**: Game-view Stats FPS during peak raid; if any scenario dips < 30,
open Profiler and check the documented hotspots (per-enemy defender scan over
`UnitRegistry.Defenders`; enemy re-path frequency — both already throttled/cached).

**Acceptance (Task 4):** FPS ≥ 30 recorded for S1, S2, S3 (+S4 once P12) and EC-3. Any
dip → perf follow-up filed (don't silently pass).

---

## Overall Acceptance (ties to BAL-01 / BAL-02)
- **BAL-01:** Every key stat (Civilian/Warrior/Enemy HP/dmg/speed/interval, warrior level
  scaling, day/night durations, recruit+build+training costs, raid budget/spawn/AI,
  enemy-type stats, healing rates, Citadel HP) is a SerializeField/SO field editable
  without recompile — confirmed by the Task 1 checklist; the `Awake()` stat-override and
  day-length-duplication fixes applied; Phase 8/12 gaps flagged with the exact field.
- **BAL-02:** S1-S6 + EC-1..EC-4 pass (FPS ≥ 30, no crash) once upstream phases are built;
  EC-1 (B1) and S6 (EVT-06) pass as soon as the raid button is wired.
- **B1:** Verified resolved (Task 2); fallback fix only if EC-1 fails.

---

## Risks & Notes
- **Sequencing:** LAST phase by design. Task 1 fidelity fixes + B1 verify can run now;
  most of Task 3/4 is blocked until Phases 5(02), 6, 7, 8, 9, 11, 12 land.
- **Biggest deviation from CONTEXT:** auto-raid (60-120 s, S5/EC-2) is **not coded** —
  EVT-05 deferred to Phase 8. RaidConfig has no auto-raid fields today.
- **BAL-01 reality:** subclass stats are currently hardcoded in `Awake()` — the "mostly
  already SerializeField" assumption holds for the base `Unit` fields but NOT the
  effective subclass values. Fixing this is the core code task.
- **Perf:** combat scan is O(1)/unit (fixed 8 offsets); EnemyAI uses cached
  `UnitRegistry.Defenders` + throttled/staggered re-path — 30-unit target looks safe;
  verify in EC-3.
- **Don't pre-decide balance numbers** (CLAUDE.md) — tune iteratively.
- **Open questions** O-1..O-8 carried from 13-RESEARCH §6 with defaults so execution isn't
  blocked on a human decision.

---

*Plan ready: 2026-05-30 · CODE = stat-override fix + day-length getter + (conditional) B1 + value tuning · HUMAN = scenarios S1-S6 + perf.*
