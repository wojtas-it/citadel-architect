# Plan 12-01 SUMMARY — Koszary Training & Warrior Levels

**Phase:** 12 — Training & Levels
**Plan:** 12-01
**Branch:** `feature/phase-12-exec`
**Status:** CODE COMPLETE (Unity scene wiring + play-test = HUMAN)
**Base verified:** yes — branched off `worktree-agent-a6982f3f60017ab82` (= current master: 4.2 + Phase 5 + Phase 8 merged).

---

## What was built

Over-time training on Koszary. Player clicks "Trenuj" -> pays escalating bread up
front -> a timed training runs (progress bar, paused at night) -> on completion the
Koszary level rises (max 3). Every warrior of that Koszary derives HP + damage from
the Koszary level (recruited, deployed, or healed-and-returned all read the current
level). Warriors carry a world-space L1/L2/L3 label.

Covers TRAIN-01..04, decisions D-01..D-07.

---

## Commits (ordered)

1. `8d99f37 feat(12): Koszary level state (WorkerSlots) + Warrior stat scaling`
2. `90360c5 feat(12): KoszaryTraining over-time + night-pause, attached in Building.Initialize`
3. `96360ed feat(12): Trenuj button + progress bar in Koszary panel + WarriorLabel L1-L3`
4. `docs(12): 12-01 SUMMARY + Phase 12 manual checklist`

---

## Files

### Created
- `Assets/Scripts/Buildings/KoszaryTraining.cs` (+ `.meta`)
- `Assets/Scripts/Units/WarriorLabel.cs` (+ `.meta`)

### Modified
- `Assets/Scripts/Buildings/WorkerSlots.cs`        — level/maxLevel + Level/MaxLevel/CanLevelUp/LevelUp/OnLevelChanged.
- `Assets/Scripts/Units/Warrior.cs`                — base stats + multipliers; RecomputeStats() + RecomputeStats(int).
- `Assets/Scripts/Buildings/Building.cs`            — attach KoszaryTraining in the isBarracks branch.
- `Assets/Scripts/UI/BuildingPanelController.cs`    — Trenuj button + cost text + progress bar + disabled state.

NO `.unity` scenes, STATE, ROADMAP, or REQUIREMENTS touched.

---

## Key decisions / deviations

- **Level on Koszary (WorkerSlots), not per-warrior** (D-03). Warriors read it live.
- **Stat seam reuse instead of editing Phase 5.** Plan task 12-01-06 suggested a deploy
  hook in `UnitSpawner`. The actual deploy site is `RaidEvent.DeployDefenders`, which already
  calls the no-arg `Warrior.RecomputeStats()` (RaidEvent.cs:312). I made that no-arg overload
  read `SourceKoszary.Level` and delegate to the new `RecomputeStats(int)`. Result: deployed
  warriors scale to the current Koszary level with **zero changes to Phase 5 / UnitSpawner**
  (honors "do NOT edit Phase 5 code"). **UnitSpawner was therefore NOT modified.**
- **No `KoszaryRecruit` component exists** in this base — recruit logic is inline in
  `BuildingPanelController.OnRecruitClicked`. The Trenuj button was added next to that
  existing recruit + flag (05-03) branch, not to a non-existent KoszaryRecruit component.
- **Warrior HP path:** `Unit` exposes `maxHP`/`currentHP`/`damage` as public fields and a
  `protected RefreshHealth()` that fires `OnHealthChanged` (the same event the world-space
  `UnitHealthBar.Refresh` subscribes to). `Warrior.healthBar` is private in Unit, so
  RecomputeStats sets the public stat fields and calls `RefreshHealth()` — the HP bar updates.
- **Live buff on training completion:** `CompleteTraining` loops `FindObjectsOfType<Warrior>()`
  filtered by `SourceKoszary == slots` and re-RecomputeStats, so already-spawned warriors
  (idle/deployed) get the new stats immediately — beyond plan's spawn-time-only minimum.
- **Progress bar = filled `Image.fillAmount`** bound to `progress01` (chosen over Slider).
  Live updates because BuildingPanelController subscribes `KoszaryTraining.OnTrainingChanged`
  (fired every Update tick while training) to `Refresh`.
- **Night + timeScale-0 pause:** training advances only when `!IsNight` and `dt > 0`; bread
  paid up front, never refunded on pause.
- **Cost escalation `{3,6}`** via `trainCostPerLevel[]` (D-02), all SerializeField/tunable.

## How Phase 5/8 edits to shared files were kept intact
- **WorkerSlots:** only ADDED level fields + Level/MaxLevel/CanLevelUp/LevelUp/OnLevelChanged.
  AssignOne/UnassignOne/ActivateOne/RemoveOneSilently/ReleaseAll (Phase 4/4.2/5) untouched.
- **Warrior:** only ADDED base-stat fields + filled the existing RecomputeStats stub (kept its
  no-arg signature as the seam RaidEvent calls). SourceKoszary/HomeCell/OnDied/Dematerialize/
  ReturnHome/OnArrived (Phase 5) untouched.
- **BuildingPanelController:** only ADDED train fields/wiring/handler/Refresh-branch. Rekrutuj
  + Flaga (05-03) branches and all subscribe/unsubscribe kept; added matching unsubscribe for
  OnTrainingChanged in Show-rebind and Hide.
- **Building:** appended KoszaryTraining attach inside the existing `maxWorkers > 0` block; Health
  + WorkerSlots attach kept.
- **UnitSpawner:** NOT modified (see seam decision above) — Phase 8 visuals untouched.

---

## CODE-done vs HUMAN
- **CODE-done:** all C# — level state, training loop, night-pause, stat scaling, attach wiring,
  Trenuj handler, progress binding, disabled state, L-label component.
- **HUMAN** (see `12-MANUAL-CHECKLIST.md`): author the Trenuj button + cost text + progress-bar
  Image in the Koszary panel, assign SerializeFields, add WarriorLabel to the warrior prefab
  (or call `WarriorLabel.Attach` from a spawn site), tune SerializeFields, then play-test.

## Verification (grep-only; no Unity/dotnet compile)
- Braces balanced in all 6 edited/new C# files (open == close).
- All new API + all preserved Phase 5/8 references confirmed via grep.
- Base APIs confirmed: `DayNightCycle.Instance`/`IsNight`, `ResourceManager.RemoveResource` (bool)
  / `GetResourceAmount` (int), `Unit.RefreshHealth()` (protected), `Unit.maxHP/currentHP/damage`
  (public). NOT marked "verified" — no compiler was run.
- Encodings: modified files UTF-8 (Polish chars preserved); new files ASCII (valid UTF-8 subset);
  all CRLF. `.meta` files use the standard MonoImporter format with unique GUIDs.
