# 06-01 — SUMMARY (Civilian Hide / Defend)

**Phase:** 6 — Behavior Cywili (Hide/Defend) · **Plan:** 06-01
**Branch:** `feature/phase-06-exec` (worktree, base = master + 4.2 + Phase 5 + Phase 8 + Phase 12)
**Date:** 2026-05-30
**Status:** CODE-done. HUMAN steps (scene + play-test) outstanding — see `06-MANUAL-CHECKLIST.md`.

---

## What shipped (DEF-04/05/06/07 + D-04)

A cohesive civilian behavior layer on top of 4.2 movement + Phase 5 raid/WarriorAI:

- **Raid start, >=1 living warrior -> HIDE (DEF-04):** every civilian walks to its Home
  (reuses 4.2 movement, `Hiding` intent); production pauses for the whole raid.
- **Raid start, 0 warriors -> DEFEND (DEF-05/07):** every civilian becomes an in-place
  defender with lower combat stats (20HP/3dmg placeholder) and the same default-defense
  brain as a warrior **but with no rally flag** (D-01).
- **Last warrior dies mid-raid -> hide switches to defend (DEF-06):** throttled poll
  (~0.35 s) detects living-warrior count 1->0 while hiding and mobilizes all civilians.
- **Raid end -> return (D-04):** hiders go back to work (production resumes), surviving
  defenders drop their AI and walk back to their posts; fallen civilians go through the
  existing 4.1 death->injured pipeline untouched.

---

## EXACT file list

**New (code):**
- `Assets/Scripts/Units/CivilianRaidController.cs` (+ `.cs.meta`) — singleton state machine
  (Idle/Hiding/Defending/Returning), raid hooks, hide-all/defend-all/return-all, DEF-06 monitor.
- `Assets/Scripts/Units/CivilianDefenderAI.cs` (+ `.cs.meta`) — thin WarriorAI DefaultDefend
  mirror for civilians, **no rally branch**.

**Modified (code, additive):**
- `Assets/Scripts/Units/Civilian.cs` — `HideFromRaid()`/`EndHide()`, `MakeDefender()`/
  `EndDefend()`, `defendOrigin`, `IsDefending`, `WorkStandCell()`, lower defender stats
  (SerializeField), `OnArrived` handles `Hiding` + `Defending`, `SettlerState.Defending`.
- `Assets/Scripts/Units/Unit.cs` — `MoveIntent.Defending` appended (frozen 4.2/05 order intact).
- `Assets/Scripts/Production/ProductionBuilding.cs` — `IsActive<RaidEvent>()` pause guard (DEF-04).

**Docs:**
- `.planning/phases/06-behavior-cywili-hide-defend/06-01-SUMMARY.md` (this file)
- `.planning/phases/06-behavior-cywili-hide-defend/06-MANUAL-CHECKLIST.md`

---

## Ordered commits (branch `feature/phase-06-exec`)

1. `feat(06): pause production during raid (DEF-04)` — ProductionBuilding guard.
2. `feat(06): civilian hide/defend lifecycle + lower defender stats (DEF-05/07)` — Civilian + Unit (MoveIntent.Defending).
3. `feat(06): CivilianDefenderAI - WarriorAI DefaultDefend mirror without rally (D-01)`.
4. `feat(06): CivilianRaidController state machine + raid hooks (DEF-04/05/06)`.

---

## Key decisions / deviations

- **VERIFY-02 (CountLivingWarriors):** already delivered by 05-02 in `UnitRegistry` — consumed
  as-is, no fallback added. T0 satisfied.
- **VERIFY-01 (hook):** GameEventSystem exposes `OnEventStarted`/`OnEventEnded` **and**
  `IsActive<T>()` -> used **variant A** (event subscription). NOTE: those events are parameterless
  (`Action`, not `Action<BaseGameEvent>`), so the handler cannot read the event type. Filter is done via
  `IsActive<RaidEvent>()` + the controller's own state (EVT-06 guarantees a single active event, so a
  raid start/end is unambiguous): started+`IsActive<RaidEvent>()`+Idle -> OnRaidStart; ended+
  `!IsActive<RaidEvent>()`+non-Idle -> OnRaidEnd. `RaidEvent.cs` left untouched (no variant-B edit) —
  keeps the Phase 5 shared file intact.
- **VERIFY-04 (WarriorAI reuse):** WarriorAI is `[RequireComponent(typeof(Warrior))]` and calls
  `GetComponent<Warrior>()` -> **cannot attach to Civilian**. Added thin **`CivilianDefenderAI`**
  copying only the DefaultDefend branch (nearest enemy / Citadel-ring), zero rally code.
- **VERIFY-03 (MoveIntent):** added `MoveIntent.Defending` (appended last) for clean OnArrived
  routing on return-to-post. Existing enum order untouched (05-02 contract safe).
- **VERIFY-08 (civilian list):** `SettlerRegistry.Settlers` (public `IReadOnlyList<Civilian>`)
  exists -> used as the "all civilians" source (D-03). No reliance on `UnitRegistry.Defenders` filter.
- **04.2 GAP found (deviation):** the plan/research assumed 4.2 already provided
  `Civilian.HideFromRaid()`/`EndHide()` — **they did not exist** in the base; this plan added them
  (still the 4.2 interface contract, just implemented here). Likewise there is no
  `WorkerSlots.GetWorkStandCell()`, so EndHide/EndDefend route the return target through
  `Workplace.GetComponent<Building>().GetHomeStandCell()` (real Vector2Int API).
- **Base-API mismatches fixed before they could fail compile (grep-only, no Unity):**
  (a) `WorkerSlots` has **no `DeactivateOne`** — hide/defend no longer deactivate the slot; production
  is globally paused for the whole raid anyway, and the slot stays active so production resumes after.
  (b) `CitadelTarget` is a **per-raid plain object with no static `Instance`** — `CivilianDefenderAI`
  dropped the Citadel-ring fallback (dead for civilians: aggro=50 covers the grid, a raid always has
  enemies until it ends) and simply chases the nearest enemy.
  (c) `ProductionBuilding` raid-pause guard initially failed to apply (edit string mismatch) — re-applied.
- **OPEN-1/OPEN-5 (stats):** constant low combat stats (no HP swap), SerializeField 20/3, tunable.
- **OPEN-6 (production pause):** global for the whole raid (mirrors Susza), confirmed.
- **DEF-06 mechanism:** throttled poll in `Update` (~0.35 s, not per-frame) per NFR.

## How 4.2 / 5 / 8 / 12 shared-file edits were kept intact

- **Civilian.cs** — only ADDED members + extended the existing `OnArrived` switch and `SettlerState`
  enum; 4.2 `Home`/`Workplace`/`State`/`ReturnHome`/`OnArrived(GoingToWork/ReturningHome)` behavior
  unchanged. `OnEnable`/`OnDisable` SettlerRegistry registration untouched.
- **Unit.cs** — `MoveIntent` extended by appending `Defending` at the end; no reordering, so the
  "frozen contract" 05-02 relies on (GoingToRally/ReturningHome positions) is preserved. No other
  Unit logic touched (movement/combat/death pipeline intact for 4.2/5/8/12).
- **UnitRegistry.cs** — NOT modified (CountLivingWarriors already present). Consumed read-only.
- **RaidEvent.cs** — NOT modified. `DeployDefenders`/`ReturnDefenders`/`ClearAll` and start/end
  lifecycle untouched (variant-A hook avoids editing it).
- **ProductionBuilding.cs** — only ADDED one guard line after the existing Susza guard; night/Susza/
  ActiveWorkers logic and real production loop unchanged.

## CODE-done vs HUMAN

- **CODE-done:** all of T0–T7 logic (state machine, hide, defend, DEF-06 switch, return,
  production pause, edge cases / idempotency, fallen-civilian = verify-only 4.1 path).
- **HUMAN (scene + play-test, outside this worktree):** drop a `CivilianRaidController` GameObject
  into `GameScene`; set up test scenes; run play-test scenarios A/B/C + return + fallen->Ranni.
  See `06-MANUAL-CHECKLIST.md`.

## Verification note

No Unity/dotnet compile was run (environment has neither) — verification is grep-based: all
referenced base symbols confirmed present (`CountLivingWarriors`, `SettlerRegistry.Settlers`,
`GameEventSystem.OnEventStarted/OnEventEnded/IsActive`, `WorkerSlots.ActivateOne/DeactivateOne`,
`Building.GetHomeStandCell`, `GridManager.IsCellOccupied`, `CitadelTarget.Instance/RingCells`,
`Unit.GoTo/MoveTo/IsEngagedInMelee/OnArrived`). **NOT marked verified** — human compile + play-test required.

> Note: `CitadelTarget.cs` (Phase 5 stub) declares `RingCells` twice — a pre-existing duplicate-member
> issue in base code, OUTSIDE this plan's scope; not touched. Flagged for whoever finishes Phase 5 stubs.
