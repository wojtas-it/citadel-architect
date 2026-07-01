# Phase 13 — Master Integration Test Checklist (HUMAN)

**Phase:** 13-balance-integration-test (FINAL)
**Plan:** 13-01
**Requirements:** BAL-01, BAL-02
**Generated:** 2026-05-30 (executor branch: feature/phase-13-exec)

> This is the **whole-milestone** integration test. The SDK cannot drive the Unity
> Editor, so every row below is a **HUMAN** play-test. Run each in the Unity Editor
> (Play mode) — and, for FPS rows, ideally in a standalone **Build** (the Editor
> overstates frame cost).
>
> **Global pass bar for every scenario:** FPS >= 30 at peak, **zero** Console
> exceptions, raid/event terminates cleanly (no stuck units, no soft-lock).
>
> **Build-state note (verified by code 2026-05-30):** All gameplay systems are
> code-complete and merged — raid event + enemy AI (Phase 5), civilian hide/defend
> (Phase 6), raid UI/game-over (Phase 7), EnemyData SO + auto-raid RaidScheduler +
> type-mix (Phase 8), ranged (Phase 9), day/night (Phase 10), daily routine (Phase 11),
> training/levels (Phase 12). The remaining HUMAN work is **scene wiring** (drag
> prefabs / SO assets / the raid button into `GameScene.unity`) and **authoring the
> EnemyData assets** (Wilk / Lucznik / Tank via Assets > Create > Citadel > Enemy Data)
> and assigning them to `RaidConfig.mixSchedule` (+ `RaidConfig.fallbackType`). If the
> mix is empty AND no fallbackType is set, the raid spawns the single placeholder enemy
> (Enemy.cs fallback 20 HP / 8 dmg). So basic raids work even before typed enemies are
> authored.

---

## Common setup (do before each scenario)

1. Open `Assets/Scenes/GameScene.unity`, enter Play mode.
2. Place a **Cytadela** (3x3, 150 HP) — this also registers the raid AI's march target
   (CitadelTarget, built once per raid) and reserves its 3x3 cells.
3. Place **Koszary** (barracks) + **House(s)** as the scenario requires.
4. Trigger a raid via the **"Wywolaj najazd"** button (RaidButtonHandler), or wait for
   the auto-raid (RaidScheduler) for S5.
5. Day/night control: press **N** (DayNightCycle.skipPhaseKey) to jump phase / advance days.
6. Watch **Game view -> Stats -> FPS** during the raid; if it dips < 30 open
   **Window -> Analysis -> Profiler** (CPU track) and record the hotspot.

---

## Scenarios S1-S6

### S1 — Raid by day, 3 warriors L1, mixed enemies  (BAL-02 #1)
- [ ] **Setup:** Day phase. Koszary with 3 recruited **L1** warriors. Cytadela HP=150.
      Author EnemyData + assign to `RaidConfig.mixSchedule` (e.g. Wilk + Lucznik).
- [ ] **Trigger:** Click "Wywolaj najazd".
- [ ] **Expected:** ~4 s warning -> enemies spawn on a random map edge -> march to the
      Cytadela ring / hunt defenders inside aggro radius -> 3 warriors deploy from
      Koszary and engage -> raid ends on **kill-all** OR **Cytadela falls**.
- [ ] **Pass:** FPS >= 30; no exceptions; `UnitRegistry.EnemyCount` reaches 0 (or game
      over fires); no stuck units after the raid.
- [ ] **Balance note:** record warrior losses + Cytadela HP remaining (baseline for S4).

### S2 — Raid at night (warriors wake, civilians stay home)  (BAL-02 #2)
- [ ] **Setup:** Press **N** until Night. >= 1 warrior in Koszary; civilians assigned to
      production (so they are "home"/hidden at night).
- [ ] **Trigger:** "Wywolaj najazd" at night.
- [ ] **Expected:** Warriors **wake/deploy** (raid overrides night routine); civilians do
      **not** spawn as defenders and stay hidden; production stays paused.
- [ ] **Pass:** Warriors engage; no civilian defenders appear; no sleep/wake desync; FPS >= 30.
- [ ] **Edge (Phase 11 state-priority):** when the raid ends **at night**, deployed
      warriors / civilian-defenders go to **sleep** (state priority raid > night), not back
      to work. Confirm nobody is left awake/idle outdoors; at dawn they resume work.

### S3 — Raid with no warriors (civilians defend)  (BAL-02 #3)
- [ ] **Setup:** Zero warriors. Civilians assigned to production buildings.
- [ ] **Trigger:** "Wywolaj najazd".
- [ ] **Expected:** Civilians spawn as **defenders** (CivilianDefenderAI) with clearly
      lower HP/damage than a warrior (Civilian 20 HP / 3 dmg vs Warrior 50 HP / 10 dmg).
- [ ] **Pass:** Civilian-defenders appear and fight, visibly weaker; FPS >= 30; no exceptions.

### S4 — Raid with L3 warriors (visible difference vs S1)  (BAL-02 #4)
- [ ] **Setup:** Train Koszary to **L3** (3 chleb lvl1->2, then 6 chleb lvl2->3 via
      KoszaryTraining `trainCostPerLevel = {3, 6}`); 3 warriors -> 75 HP / 15 dmg (level
      multiplier 1.5). **Same** enemy comp as S1.
- [ ] **Trigger:** "Wywolaj najazd".
- [ ] **Expected:** Raid resolves noticeably **faster** and/or with **fewer warrior
      deaths** than S1 — training visibly pays off.
- [ ] **Pass:** Measurable delta vs the S1 baseline (HP remaining / warriors lost); FPS >= 30.

### S5 — Auto-raid grace timing + escalation  (D-03 / EC-2)
> **NOTE — auto-raid is DAY-based, not seconds-based.** RaidScheduler subscribes to the
> day/night flip and counts in-game DAYS. The original "[60,120] s" target from research
> does NOT match the shipped scheduler. Use **press N** to advance days quickly.
- [ ] **Setup:** Fresh game. Place Cytadela. RaidScheduler in the scene with defaults
      (`graceDays=3`, `firstInterval=3`, `minInterval=1`, `speedUpEveryNRaids=2`).
- [ ] **Trigger:** Advance days (press N twice per day) and watch the Console.
- [ ] **Expected:** **No** auto-raid while DayNumber <= 3 (grace). First auto-raid on
      **Day 4** (graceDays+1). Subsequent raids escalate: interval shrinks by 1 every 2
      auto-raids (3 -> 2 -> 1, floor `minInterval`), HP budget grows
      (`baseHpBudget 60 + perDayHpBudget 20*(DayNumber-1)`). A raid already active (e.g.
      Susza) defers the auto-raid one day (EVT-06, never stacks).
- [ ] **Pass:** First auto-raid on Day 4; none during grace; cadence accelerates; no
      duplicate/stacked event.

### S6 — Susza-lock (single-event guard, EVT-06)  (BAL-02 #5 / edge)
- [ ] **Setup:** Trigger **Susza** first (active ~120 s).
- [ ] **Trigger:** Click "Wywolaj najazd" while Susza is active (then the reverse: raid
      first, then try Susza).
- [ ] **Expected:** The **second** event is blocked; `GameEventSystem.StartEvent` logs
      **"Zdarzenie juz aktywne!"**; only **one** entry in `activeEvents`. (RaidScheduler
      also respects this — it defers the auto-raid a day instead of stacking.)
- [ ] **Pass:** Block + log; no second event starts; no exception.

---

## Edge cases EC-1 .. EC-4

### EC-1 — B1: 2x2 building cannot overlap the 3x3 Cytadela  (TESTABLE NOW)
> **Code status: VERIFIED FIXED** (center-anchor — see 13-01-SUMMARY). This row is the
> human confirmation of that fix.
- [ ] Place the 3x3 Cytadela.
- [ ] Pick the 2x2 **Koszary** and move the ghost over / adjacent to the Cytadela from
      **all four** directions (N, S, E, W).
- [ ] **Expected:** Ghost shows **red** over **any** Cytadela cell and placement is
      **refused**; green + placeable only when all 4 footprint cells are free.
- [ ] Also re-check 1x1 (House) and 3x3 (another Cytadela) do **not** regress.
- [ ] **Pass:** No overlap possible from any direction; normal placement unaffected.

### EC-2 — First auto-raid timing  (= S5)
> Re-scoped to the shipped DAY-based scheduler (see S5). The "[60,120] s" REQUIREMENTS
> wording is not what was built — auto-raid fires on **Day graceDays+1 = Day 4**.
- [ ] Same as S5. Record the DayNumber of the first auto-raid.
- [ ] **Pass:** First auto-raid on Day 4 (graceDays+1); none earlier; not duplicated.

### EC-3 — 30+ enemies pathfinding simultaneously, FPS >= 30
- [ ] Drive the budget so a single raid reaches the cap (`maxEnemiesPerRaid=30`) plus
      5-15 defenders (advance several days so HP budget is high).
- [ ] Watch Game-view Stats FPS at peak.
- [ ] **Pass:** FPS >= 30 throughout. If it dips, open Profiler and check the two known
      hotspots: per-enemy defender scan over `UnitRegistry.Defenders` (throttled by
      `repathInterval=0.5` s) and enemy re-path frequency (de-duped goals). File a perf
      follow-up if a dip is real — do **not** silently pass.

### EC-4 — Population <-> physical-settler reconciliation (no desync)
- [ ] Before a raid, note `PopulationManager` counts (Warriors / Workers / Unassigned /
      Injured + used/current/max).
- [ ] Run a full raid that causes: recruit, a deploy, at least one death (-> Injured),
      a heal-return, and warrior return after the raid.
- [ ] **Pass:** After everything settles, the PopulationManager counts exactly match the
      physical units present; no double-counted, leaked, or missing settler; numbers equal
      pre-raid plus net deaths/recruits. (Reconciliation invariants in code: deployed
      warrior death = OnUnitDied(Warrior) -> RegisterInjured + WorkerSlots.RemoveOneSilently
      exactly once, NEVER FreePopulation; survivor return = Dematerialize, counts untouched.)

---

## Performance log (fill in)

| Scenario | Peak enemies | Peak defenders | FPS (Editor) | FPS (Build) | Pass? |
|----------|-------------:|---------------:|-------------:|------------:|:-----:|
| S1       |              |                |              |             |       |
| S2       |              |                |              |             |       |
| S3       |              |                |              |             |       |
| S4       |              |                |              |             |       |
| EC-3     |          30+ |          5-15  |              |             |       |

Any FPS < 30 -> open Profiler, record hotspot here, file follow-up:

> _(notes)_

---

## Sign-off

- [ ] S1  [ ] S2  [ ] S3  [ ] S4  [ ] S5  [ ] S6
- [ ] EC-1  [ ] EC-2  [ ] EC-3  [ ] EC-4
- [ ] All FPS rows >= 30 (Build)
- [ ] Zero Console exceptions across all runs
- [ ] Final balance numbers tuned iteratively (do NOT pre-decide; start from the defaults
      in the BALANCE-KNOB TABLE in 13-01-SUMMARY.md)
