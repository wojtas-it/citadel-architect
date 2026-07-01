# 05-02 — Warrior Deploy / Return + Reconciliation + Default Defense

**Phase:** 5 — AI Wroga + Event Najazdu
**Plan:** 05-02 (depends on 05-01)
**Spec:** `05-CONTEXT.md` D-02 (default-behavior discretion), D-04 · `05-RESEARCH.md` §3,6
**Requirements:** COMBAT-06 (reuse), D-02 (deploy/return), supports D-04 (raid end). Sets up Phase 6 "0 living warriors" detection.
**Depends on:** 05-01 (RaidEvent lifecycle + enemy/defender registries + shared "nearest target within radius / else anchor" helper + `IsEngagedInMelee`). Phase 4 (Koszary/WorkerSlots/PopulationManager).

## Goal
At raid start, every warrior counted in a Koszary's `WorkerSlots` (role==Warrior) spawns as a `Warrior` GameObject adjacent to that Koszary and defends (default: move to nearest enemy, else hold a Citadel-ring anchor). Survivors return to their home Koszary after the raid and dematerialize back into counts. Warrior deaths feed the existing Phase 4.1 injured/heal pipeline AND reconcile the Koszary counter so no double-counting occurs.

## The bookkeeping invariant (must hold — see RESEARCH §3)
After a raid: `Σ slots.assignedWorkers (over all Koszary) + (warriors-that-died-this-raid)` == warriors-before-raid; `usedPopulation` / `warriorsCount` reflect only living employed warriors; no counter goes negative.

## Tasks

### T1 — `WorkerSlots.RemoveOneSilently()` [CODE]
- Decrement `assignedWorkers` (clamp ≥0) + fire `OnSlotsChanged`, with **NO** `FreePopulation`/`RegisterUnassigned` (death already ran the population math via `OnUnitDied`→`RegisterInjured`).
- **Acceptance:** calling it leaves `PopulationManager` untouched and only adjusts the Koszary's visible count.

### T2 — Warrior deploy at raid start [CODE]
- A deploy routine (called from `RaidEvent.OnStart`, or a `WarriorDeployManager` the event invokes): find all Koszary (`FindObjectsByType<Building>` filtered by `WorkerSlots.role==Warrior`); for each, spawn `slots.assignedWorkers` `Warrior` GameObjects on free cells adjacent to that Koszary (skip occupied; spiral outward if the ring is full). Record each Warrior's **home Koszary** (field on Warrior or dict). **Do NOT touch WorkerSlots/population on deploy.**
- **Acceptance (ROADMAP crit 3, first half):** warriors appear as blue squares next to their Koszary at raid start.

### T3 — `WarriorAI` MonoBehaviour — default defense [CODE]
- Added to each deployed Warrior. Reuses 05-01's shared "nearest target within radius / else go to anchor" helper. DefaultDefend: target = nearest Enemy (enemy registry); none → `MoveTo(Citadel ring anchor)` & idle. Throttled + `IsEngagedInMelee`-gated like EnemyAI. (Rally branch is 05-03; expose a `RallyCell` read hook now that returns null until 05-03 wires `RallyController`.)
- **Acceptance (ROADMAP crit 3, COMBAT-06):** deployed warriors move toward and fight nearest enemies; melee (Phase 3) does the damage.

### T4 — Death reconciliation [CODE]
- When a deployed Warrior dies, decrement its home Koszary via `RemoveOneSilently()` (in addition to the existing `OnUnitDied`→`RegisterInjured` that already fires). Wire so it runs exactly once per death (e.g. WarriorAI/Warrior subscribes to its own death or the deploy manager listens). Avoid double-decrement.
- **Acceptance:** kill a deployed warrior mid-raid → `injuredCount`+1, `warriorsCount`-1, `usedPopulation`-1 (Phase 4.1 path), and the home Koszary's `assignedWorkers`-1, all exactly once; invariant holds.

### T5 — Survivor return at raid end [CODE]
- In `RaidEvent.OnEnd`: for each surviving deployed Warrior, `MoveTo(home-Koszary ring)`; on arrival `Destroy` with **no** population change. (Simplest acceptable: despawn on arrival; if a survivor is mid-path when the next event could start, EVT-06 prevents overlap so it's safe.)
- **Acceptance (ROADMAP crit 3, last sentence):** after all enemies die, surviving warriors walk back to their Koszary and disappear; counts equal living-survivors; re-recruiting/re-raiding still works.

### T6 — Phase 6 hook (detection only) [CODE]
- Ensure "count of living deployed warriors" is queryable (the warrior registry/count) so Phase 6 can detect "last warrior fell → civilians defend". No civilian logic here (D-04).
- **Acceptance:** a living-warrior count is exposed; no civilian behavior added.

## CODE vs HUMAN
- **CODE:** all tasks. Warrior sprite is the existing blue square (`UnitSpawner` runtime sprite) — no asset.
- **HUMAN:** none required beyond having Koszary placed + warriors recruited (Phase 4 play-test prerequisite). Tester recruits ≥1 warrior before triggering a raid.

## Risks (this plan)
- **HIGH — double-counting population.** The death path (`OnUnitDied`) and the deploy/return path must never both touch population. Deploy/return = pure GameObject lifecycle (no pop math); only death touches pop (existing), plus `RemoveOneSilently` for the visible Koszary count. Add explicit before/after counter assertions to the manual checklist.
- Edge: warrior dies WHILE returning at raid end — return path should null-check; death still reconciles.
- Edge: 0 warriors recruited → deploy spawns nothing (valid; Phase 6 will spawn civilian defenders).
