# 05-01 — RaidEvent + Enemy AI + Citadel Attack + Lifecycle

**Phase:** 5 — AI Wroga + Event Najazdu
**Plan:** 05-01 (the visible spine — build first)
**Branch (code):** authorized separately by orchestrator
**Spec:** `05-CONTEXT.md` D-01, D-03, D-03a, D-04, D-05 · `05-RESEARCH.md` §0,1,2,5,6,7
**Requirements:** ENEMY-01, ENEMY-02, ENEMY-03, ENEMY-04 (→budget), ENEMY-05 (single wave), COMBAT-05, CIT-02, EVT-03, EVT-04, EVT-06, CIT-04 (detection-only hook)
**Depends on:** Phase 1 (event framework), Phase 2 (pathfinding), Phase 3 (combat + Citadel Health), Phase 10 (DayNumber). NOT on 05-02/03.

## Goal
Click "Wywołaj najazd" → after a short warning, N enemies spawn on one random map edge (count from a HP budget that scales with DayNumber), march to the Citadel via pathfinding, prioritize hunting nearby defenders, attack the Citadel (its HP visibly drops), and when all enemies die the raid ends. A raid cannot start while Drought is active (and vice versa). Citadel HP==0 is detected and a hook fires (no Game Over screen — Phase 7).

## Tasks

### T1 — `BaseGameEvent.Finish()` seam [CODE]
- Add `private bool finished;` + `protected void Finish() => finished = true;` + change `IsFinished => finished || ElapsedTime >= Duration`. Reset `finished=false` in `Start()`.
- **Acceptance:** DroughtEvent behavior unchanged — Susza still lasts exactly 120 s, same logs, same button (EVT-02 regression). RaidEvent (T4) can end itself via `Finish()`.

### T2 — `RaidConfig` MonoBehaviour singleton [CODE] + scene attach [HUMAN]
- `RaidConfig.Instance` with SerializeFields: `baseHpBudget`, `perDayHpBudget`, `dmgPerMinBudget` (reserved for Phase 8), `warningSeconds` (default ~4, 0=instant), `enemiesPerCellSpacing`/spawn knobs, `defaultAggroRadius`. Null-safe; RaidEvent falls back to hardcoded defaults if absent.
- **Acceptance:** all raid tunables are SerializeField (BAL-01-ready); RaidEvent reads them; absence does not crash.
- **HUMAN:** add a `RaidConfig` component to a scene GameObject (e.g. the existing event/HUD manager object).

### T3 — Enemy/defender registries + `Unit.IsEngagedInMelee` [CODE]
- Add a bounded registry for live enemies (static add/remove in `Enemy.OnEnable/OnDisable`) exposing live count + enumeration; and a defender registry (Warriors+Civilians add/remove in `OnEnable/OnDisable` — add the hooks in `Unit` keyed off `this is Enemy`, or in subclasses). Clear statics via `[RuntimeInitializeOnLoadMethod]` (domain-reload safety, RESEARCH §8).
- Add `public bool IsEngagedInMelee => FindNearestHostileNeighbor() != null;` to `Unit` (additive, read-only).
- **Acceptance:** registries reflect exactly the living units on grid; no leak across play sessions; no per-tick `FindObjectsOfType`.

### T4 — `RaidEvent : BaseGameEvent` [CODE]
- `DisplayName="Najazd"`, `Duration=9999f`. `OnStart`: cache Citadel (Building+Health+footprint ring) via `FindObjectsByType`; compute `hpBudget = base + perDay*(DayNumber-1)`; `SpawnWave()` (one random edge, spawn enemies until next would exceed budget; honor `warningSeconds` delay); deploy hook (calls into 05-02's deploy — for 05-01 alone, a no-op stub is fine). `OnTick`: if live-enemy-count==0 → `Finish()`; if `citadelHealth.CurrentHP<=0` → log "Cytadela zniszczona!" + raise `static event OnCitadelDestroyed` + `Finish()`. `OnEnd`: cleanup; (warrior return is 05-02).
- `SpawnWave()` isolated for Phase 13 wave-timing reuse.
- **Acceptance (ROADMAP crit 1):** click → after warning, enemies appear on ONE random edge; count derives from budget; budget grows with DayNumber.

### T5 — `EnemyAI` MonoBehaviour [CODE]
- Added to each spawned enemy. SerializeField `aggroRadius` (~3, from RaidConfig default) + `repathInterval` (~0.5 s) with random initial offset (stagger, RESEARCH §7). Tick (throttled, skipped while `IsEngagedInMelee`): nearest defender within `aggroRadius` (Chebyshev, from defender registry) → `MoveTo(cellAdjacentTo(defender))`; else if adjacent to Citadel footprint → run own attack-timer → `citadelHealth.TakeDamage(damage)` every `attackInterval`; else → `MoveTo(cellAdjacentTo(Citadel ring))`.
- `cellAdjacentTo` picks nearest reachable neighbor cell (A* nearest-reachable fallback covers blocked goals).
- **Acceptance (ROADMAP crit 2 + 4, COMBAT-05/CIT-02/ENEMY-02/03):** enemies path to Citadel and damage it (HP drops in inspector); a defender within ~3 cells flips the enemy to hunt-and-fight, then it returns to the Citadel after the kill.

### T6 — Repurpose `RaidButtonHandler` [CODE]
- Replace `SpawnEnemyWave` onClick with `=> GameEventSystem.Instance.StartEvent<RaidEvent>()`; keep the clone+relabel-"Wywołaj najazd" scaffolding; retire opposite-edge spawn.
- **Acceptance (EVT-04):** the button triggers a real RaidEvent.

### T7 — EVT-06 verification [CODE/TEST]
- No new code (lock exists in `StartEvent`). Add explicit acceptance: starting a raid during Susza is blocked + logged; starting Susza during a raid is blocked.
- **Acceptance (ROADMAP crit 6 / EVT-06).**

## CODE vs HUMAN
- **CODE:** T1, T2(script), T3, T4, T5, T6, T7.
- **HUMAN:** attach `RaidConfig` to a scene object (T2). Enemy sprite already exists (red square via `UnitSpawner` runtime sprite) — no new asset. No new UI (button is runtime-cloned).

## Risks (this plan)
- `BaseGameEvent` seam must not regress Drought (EVT-02) — verify timer path.
- AI must not pathfind per-frame (PATH-04) — enforce throttle + stagger + `IsEngagedInMelee` skip.
- Citadel ref caching: if no Citadel exists (shouldn't happen post-placement), guard null.
