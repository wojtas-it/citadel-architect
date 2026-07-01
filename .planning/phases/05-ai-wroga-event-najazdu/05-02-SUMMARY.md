# 05-02 Summary — Warrior Deploy / Return + Reconciliation + Default Defense

**Phase:** 5 — AI Wroga + Event Najazdu
**Plan:** 05-02 (depends on 05-01, merged)
**Branch:** `feature/phase-05-02-exec` (base = 05-01 at `2c2b81e`)
**Status:** CODE DONE — no Unity/dotnet build in this env; grep-verified for symbol/namespace consistency only. HUMAN play-test required (see `05-02-MANUAL-CHECKLIST.md`).

---

## What was built (all 6 plan tasks)

The warrior side of the raid loop, end to end:

1. **Deploy at raid start (T2)** — `RaidEvent.DeployDefenders()` finds every Koszary
   (a `WorkerSlots` with `role == WorkerRole.Warrior`), reads `assignedWorkers`, and spawns
   that many physical `Warrior` GameObjects via `UnitSpawner.Spawn<Warrior>(x, y)` on free
   cells around the building (expanding-ring search, avoids buildings + units). Each warrior
   gets a `sourceKoszary` back-ref, a home cell (`Building.GetEntranceCell()`),
   `RecomputeStats()` (Phase 12 no-op, level 1), and a `WarriorAI` (added if absent),
   configured with the **shared cached `CitadelTarget`** anchor from 05-01.

2. **Default defense AI (T3)** — `WarriorAI` is the defender mirror of `EnemyAI`: throttled
   re-path (random stagger), nearest living enemy from `UnitRegistry.Enemies` (Chebyshev),
   `MoveTo` adjacent (the existing Phase 3 melee freeze does the actual fighting), and a
   no-enemy fallback that holds the cached Citadel ring anchor. Skips re-targeting while
   `IsEngagedInMelee` (PATH-04).

3. **Survivor return (T5)** — at raid end `RaidEvent.OnEnd()` (already calls `ReturnDefenders()`
   from 05-01) issues `Warrior.BeginReturn()` on each living deployed warrior. The warrior
   walks to its home cell with `MoveIntent.ReturningHome`; `Warrior.OnArrived(ReturningHome)`
   then `Destroy`s it (dematerialize). This path does **NOT** go through `Die()` — no injured,
   no counter change.

4. **Death reconciliation (T1, T4)** — `Warrior.OnDied()` (new additive `Unit` hook) calls
   `sourceKoszary.RemoveOneSilently()`. `RemoveOneSilently()` decrements `assignedWorkers`
   (clamp ≥0) + fires `OnSlotsChanged`, with **no** population math.

5. **Phase 6 hook (T6)** — `UnitRegistry.CountLivingWarriors()` (registry membership == alive;
   filters defenders by `Warrior`).

---

## Reconciliation invariant (CRITICAL — RISK-01)

A **deployed warrior's death**:

1. `Unit.Die()` fires the static `Unit.OnUnitDied(WorkerRole.Warrior)` →
   `PopulationManager.RegisterInjured` **exactly once** (`usedPopulation--`, `warriorsCount--`,
   `injuredCount++`) — the existing Phase 4/4.1 pipeline.
2. `Unit.Die()` then calls the new `OnDied()` hook **exactly once** (both guarded by `isDead`)
   → `Warrior.OnDied()` → `sourceKoszary.RemoveOneSilently()` (decrements the visible Koszary
   counter only).
3. **Never** `FreePopulation` (the injured pipeline owns population math).
4. **Never** a return/respawn (Die already `Destroy`s).

A **surviving warrior's return** goes through `BeginReturn → OnArrived(ReturningHome) →
Destroy`, a **separate path** that never touches `Die()`, `OnUnitDied`, injured, or the Koszary
counter.

Net invariant across a raid: `assignedWorkers` after == before − (warriors that died).
`usedPopulation`/`warriorsCount` reflect only living employed warriors; no counter goes negative.

**Why the new `Unit.OnDied()` hook (not static-event subscription):** subscribing each warrior
to the static `Unit.OnUnitDied` would fire every warrior's handler on every defender death and
needs careful `this`-filtering + symmetric unsubscribe. A per-instance virtual called once inside
`Die()` (already guarded by `isDead`) is simpler and impossible to double-fire. It is purely
additive — the frozen public `Unit` API (`GoTo`/`ReturnHome`/`OnArrived`/`IsEngagedInMelee`) is
unchanged.

---

## RallyCell seam left for 05-03

`WarriorAI.RallyCell` (`Vector2Int?`, default `null` = default defense). 05-02 **consults** it
but **never sets** it:

- `null` → default defense (chase nearest enemy / hold Citadel ring).
- set → warrior marches to the rally cell instead of chasing. An enemy already in melee range is
  still fought (the Phase 3 freeze gates `Decide()` via `IsEngagedInMelee`).

05-03 only needs a RallyController that sets `WarriorAI.RallyCell` on deployed warriors —
no further `WarriorAI` changes.

---

## Key decisions / deviations from the plan text

- **Koszary identification = `role == WorkerRole.Warrior`** (NOT a new `isBarracks`/`isKoszary`
  flag). `Building.Initialize` already sets `WorkerSlots.role = Warrior` for Koszary
  (`data.isBarracks`). No new serialized field needed; production buildings (`role == Worker`)
  are naturally excluded. **No Inspector action required for this.**
- **Return-arrival via `OnArrived`, not distance polling.** Reuses the frozen 04.2 movement
  callback contract (`MoveIntent.ReturningHome`), so dematerialize fires exactly when the warrior
  reaches the Koszary.
- **End-detection untouched.** 05-01's `OnTick` already guards the pre-wave window (`waveSpawned`)
  and handles kill-all / Citadel-destroyed. I added nothing there.
- **Deploy spawn placement** uses an expanding-ring search (`FreeDeployCell`) around
  `GetEntranceCell()`; per-warrior `UnitSpawner.Spawn` registers occupancy immediately, so the
  next warrior in the same Koszary sees it and picks a different cell.
- **WarriorAI default aggro radius = 50** (large) so deployed warriors actively seek enemies
  across the map rather than idling at the Citadel — matches "move to nearest enemy" default (D-02).

---

## Files created / modified (cherry-pick list)

**Modified:**
- `Assets/Scripts/Units/Unit.cs` — additive `protected virtual void OnDied()` + call site in `Die()`
- `Assets/Scripts/Units/UnitRegistry.cs` — `CountLivingWarriors()`
- `Assets/Scripts/Buildings/WorkerSlots.cs` — `RemoveOneSilently()`
- `Assets/Scripts/Units/Warrior.cs` — sourceKoszary/home back-refs, `OnDied`, `BeginReturn`/`Dematerialize`, `OnArrived`, `ReturnHome`, `RecomputeStats`
- `Assets/Scripts/Events/RaidEvent.cs` — `DeployDefenders`/`ReturnDefenders`/`FreeDeployCell` (+ `System.Collections.Generic` using, deployedWarriors field)

**Created:**
- `Assets/Scripts/Units/WarriorAI.cs`
- `Assets/Scripts/Units/WarriorAI.cs.meta` (guid `5d2eb7d8642a4cdc91897ad8d7d7d63a`, verified unique)
- `.planning/phases/05-ai-wroga-event-najazdu/05-02-SUMMARY.md`
- `.planning/phases/05-ai-wroga-event-najazdu/05-02-MANUAL-CHECKLIST.md`

Ordered commits on `feature/phase-05-02-exec`:
1. `feat(05-02): reconciliation primitives - Unit.OnDied hook, UnitRegistry.CountLivingWarriors, WorkerSlots.RemoveOneSilently`
2. `feat(05-02): Warrior deploy state - sourceKoszary back-ref, death reconciliation, return/dematerialize`
3. `feat(05-02): WarriorAI default-defense brain (defender mirror of EnemyAI) + RallyCell seam`
4. `feat(05-02): RaidEvent DeployDefenders/ReturnDefenders fills the 05-01 stubs`
5. `docs(05-02): summary + manual play-test checklist`

---

## CODE-done vs HUMAN

- **CODE done:** all 6 tasks; grep-verified for symbol/namespace consistency. No `namespace`
  declarations (global, matches the merged codebase). No new warnings introduced
  (`FindObjectsByType` used, not the obsolete `FindObjectsOfType`).
- **HUMAN must:** open in Unity to compile + run the play-tests (no compiler/runtime available
  in this Win32 env without Unity/dotnet). Prerequisite: place a Koszary and recruit ≥1 warrior
  before triggering a raid. No Inspector wiring of new fields is required.
