# 05-02 Manual Checklist (HUMAN — needs Unity Editor)

No Unity/dotnet was available in the execution environment, so nothing below was verified by a
build or play session. Do these in order. Prerequisite: 05-01 already play-tests (button → enemies
march → hit Citadel → all dead → raid ends).

## A. Compile

- [ ] Open the project in Unity; confirm `WarriorAI.cs` compiles (no Console errors).
- [ ] Confirm `RaidEvent.cs`, `Warrior.cs`, `WorkerSlots.cs`, `UnitRegistry.cs`, `Unit.cs` compile.
- [ ] No new warnings (deploy uses `FindObjectsByType`, not the obsolete `FindObjectsOfType`).

## B. Scene setup (prerequisites — no NEW Inspector fields were added)

- [ ] A **Koszary** building is placed (its `BuildingData.isBarracks == true`, so `Building.Initialize`
      gives its `WorkerSlots` `role == Warrior` automatically).
- [ ] Recruit ≥1 warrior on the Koszary (`WorkerSlots.assignedWorkers > 0`) before the raid.
- [ ] `UnitSpawner` works at runtime (it is a static factory; the warrior sprite is the runtime blue square).
- [ ] `RaidConfig`, `UnitRegistry` (static), `PopulationManager` are present/working from 05-01 / Phase 4.
- [ ] A `CitadelTarget` is cached at raid start (RaidEvent.OnStart from 05-01) — warriors use its ring
      as the no-enemy anchor.

## C. Play-test: deploy

- [ ] Set Koszary `assignedWorkers = N` (e.g. 3). Trigger the raid.
- [ ] **Expect:** N blue Warrior squares appear around the Koszary at raid start.
- [ ] **Expect:** Koszary `assignedWorkers` is **unchanged** by deploy (still N) — deploy adds no
      population math.

## D. Play-test: defend

- [ ] With enemies present, deployed warriors move toward the nearest enemy and fight on contact
      (Phase 3 melee does the damage — warriors do NOT attack at range).
- [ ] With no enemy in range, warriors converge on the Citadel ring (anchor) and hold.

## E. Play-test: return

- [ ] Clear all enemies (`UnitRegistry.EnemyCount == 0` → raid ends).
- [ ] **Expect:** surviving warriors walk back to the Koszary and disappear (dematerialize).
- [ ] **Expect:** Koszary `assignedWorkers` is **unchanged** by return.
- [ ] Re-recruit and re-raid still works (counts consistent).

## F. Play-test: reconciliation on death (CRITICAL — RISK-01)

Start a raid with Koszary `assignedWorkers = N`. Record `PopulationManager` counters before. Let
exactly **K** deployed warriors die (let enemies kill them).

- [ ] **Expect:** `PopulationManager.Injured` (Ranni) increased by **K**.
- [ ] **Expect:** `PopulationManager.Warriors` (warriorsCount) decreased by **K**.
- [ ] **Expect:** `PopulationManager.usedPopulation` decreased by **K**.
- [ ] **Expect:** `currentPopulation` (wolni) NOT increased by warrior deaths (injured do not return
      to the free pool until Phase 4.1 healing).
- [ ] **Expect:** Koszary `assignedWorkers` dropped from N to **N − K**.
- [ ] **No double-count:** each death moved each counter by exactly 1 (not 2).
- [ ] After the raid ends, survivors return + dematerialize, and `assignedWorkers` STAYS at **N − K**
      (return must not change it). Net: `assignedWorkers` after == initial N − (number that died).

## G. Edge cases

- [ ] Koszary `assignedWorkers = 0`: no warriors deploy; raid still resolves.
- [ ] No Koszary in the scene: no errors; raid runs enemy-only.
- [ ] Two Koszary buildings: each deploys its own count; a death decrements the **correct** source
      Koszary (back-ref `sourceKoszary`), not the other.
- [ ] Warrior dies while RETURNING at raid end: no error; `ReturnDefenders` null-checks; the death
      still reconciles its counter (via `OnDied`).
- [ ] `UnitRegistry.CountLivingWarriors()` returns the live deployed count during the raid and 0
      after all return (Phase 6 will consume this).
- [ ] Quick FPS sanity with ~15 warriors + ~30 enemies (formal BAL-02 is Phase 13).
