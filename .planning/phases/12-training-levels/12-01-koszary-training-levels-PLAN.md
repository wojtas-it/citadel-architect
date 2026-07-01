# Phase 12-01 — Koszary Training & Warrior Levels

> Add an over-time "Trenuj" action on the Koszary panel that pays escalating bread, runs a night-pausing
> progress bar, and on completion raises the Koszary level (max 3), scaling all its warriors' HP/damage with
> an L1/L2/L3 label.

**Status:** PLANNED
**Depends on:** Phase 4 (Koszary `BuildingData` + `WorkerSlots` + `BuildingPanelController`) — ✅ merged.
**Independent of:** Phase 5+ (only *provides* the `WorkerSlots.level` / `Warrior.RecomputeStats` contract
that 05-02 deploy consumes; does NOT edit Phase 5 code).
**Covers:** TRAIN-01, TRAIN-02, TRAIN-03, TRAIN-04 (D-01..D-07).
**Research:** see `12-RESEARCH.md` (section refs §N below).

---

## Context digest

- **Level lives on `WorkerSlots`** (per-Koszary, D-03) — recruited & healed warriors read the *current*
  Koszary level at deploy, no per-warrior identity. (§2.)
- **Over-time loop on a new `KoszaryTraining` MonoBehaviour** (mirrors `ProductionBuilding`: per-building
  `Update`, `if (IsNight) return;` freezes progress and resumes at dawn; `if (dt<=0) return;` also pauses at
  timeScale 0 like `HealingManager`). (§3.)
- **Escalating bread cost** via SerializeField `int[] trainCostPerLevel = {3,6}` (lvl1→2=3, lvl2→3=6), paid
  up-front, NOT refunded on pause. Resource key = `"chleb"` (field + switch-case exist in `ResourceManager`).
  (§4.)
- **`Warrior.RecomputeStats(level)`** derives HP/damage from level (lvl1 50/10, lvl2 60/12, lvl3 75/15 via
  multipliers {1.0,1.2,1.5}). Call site owned by 05-02 at deploy; the API is provided here. (§5.)
- **UI:** "Trenuj" button + cost text + progress bar (filled Image / non-interactable Slider) in the Koszary
  panel, shown only for Koszary, disabled when no bread / max level / already training. L1/L2/L3 world-space
  label on warrior sprite. (§6.)

**Key existing code to extend (study, do not break):**
`Buildings/WorkerSlots.cs`, `Buildings/Building.cs` (`Initialize` attach point — the `data.maxWorkers > 0`
branch), `Units/Warrior.cs` (`Awake` placeholders), `Units/Unit.cs` (HP/IDamageable seam — VERIFY),
`Core/ResourceManager.cs` (`RemoveResource("chleb")` returns bool), `Core/DayNightCycle.cs` (`IsNight`),
`Production/ProductionBuilding.cs` (night-pause pattern), `Core/HealingManager.cs` (progress01 + dt-pause),
`UI/BuildingPanelController.cs` (panel hub; `Show`/`Hide`/`Refresh`, recruit-cost helpers),
`UI/UnitHealthBar.cs` (procedural world-space bar/label pattern), `Units/UnitSpawner.cs` (`Spawn<T>`).

---

## Tasks

### TASK 12-01-01 — Koszary `level` on WorkerSlots  [CODE]  → TRAIN-02/03 (§2)
**Files:** `Assets/Scripts/Buildings/WorkerSlots.cs` (edit)
**Do:** Add `public int level = 1;`, `public int maxLevel = 3;`,
`public bool CanLevelUp => role == WorkerRole.Warrior && level < maxLevel;`,
`public event Action OnLevelChanged;`, and `public void LevelUp()` that guards `CanLevelUp`, increments
(clamped to `maxLevel`), fires `OnLevelChanged` AND `OnSlotsChanged`, and logs PL
("Koszary awansowały na poziom {level}"). Do NOT touch the existing assign/recruit/Release math.
**Acceptance:** Inspector shows level/maxLevel on a Koszary's WorkerSlots; `CanLevelUp` false at level 3 and
false for role==Worker; `LevelUp()` increments + fires both events + logs once; at max it no-ops.

### TASK 12-01-02 — `KoszaryTraining` over-time loop with night-pause  [CODE]  → TRAIN-01/02 (§3,§4)
**Files:** `Assets/Scripts/Buildings/KoszaryTraining.cs` (new)
**Do:** New MonoBehaviour `[RequireComponent(typeof(WorkerSlots))]`. Fields:
`[SerializeField] float trainDuration = 10f;`, `[SerializeField] int[] trainCostPerLevel = {3,6};`,
`public bool IsTraining {get;private set;}`, `[Range(0,1)] public float progress01;`,
`public event Action OnTrainingChanged;`. Cache `WorkerSlots slots` in `Awake`.
Methods:
- `int NextTrainCost()` → `trainCostPerLevel[Mathf.Clamp(slots.level-1, 0, trainCostPerLevel.Length-1)]`
  (guard empty array → return a sane default, e.g. 3).
- `bool CanAffordTrain()` → `ResourceManager.Instance != null && GetResourceAmount("chleb") >= NextTrainCost()`.
- `bool CanTrain` → `slots != null && slots.CanLevelUp && CanAffordTrain() && !IsTraining`.
- `bool BeginTraining()` → if `!CanTrain` log the specific PL reason + return false; else
  `RemoveResource("chleb", NextTrainCost())` (bail false if it returns false); set `IsTraining=true;
  progress01=0f`; fire `OnTrainingChanged`; log PL "Rozpoczęto trening (koszt {n} chleba)"; return true.
  Bread NOT refunded later.
- `Update()` → exactly the §3.3 synthesis: `if(!IsTraining)return; if(DayNightCycle.Instance!=null &&
  DayNightCycle.Instance.IsNight)return; float dt=Time.deltaTime; if(dt<=0f)return; progress01 +=
  dt/Mathf.Max(0.0001f,trainDuration); if(progress01>=1f) CompleteTraining(); else OnTrainingChanged?.Invoke();`
- `CompleteTraining()` → `IsTraining=false; progress01=0f;` if `slots.CanLevelUp` → `slots.LevelUp()`; fire
  `OnTrainingChanged`; log PL; then refresh deployed warriors of this Koszary (TASK 12-01-04 helper, no-op
  until Phase 5 deploy exists — guard with a find/registry lookup that returns empty pre-Phase-5).
All singleton access null-guarded.
**Acceptance:** Begin pays bread once; progress01 rises 0→1 over ~`trainDuration` of *day* time; entering
night (press `N` debug skip) OR pausing (timeScale 0) freezes progress01 (no advance, no decrease) and it
resumes at dawn from the same %; on reaching 1.0 → Koszary level +1 and IsTraining false; cannot start a 2nd
training while one runs; no NRE when ResourceManager/DayNightCycle absent.

### TASK 12-01-03 — Attach KoszaryTraining in Building.Initialize  [CODE]  → (§2.2)
**Files:** `Assets/Scripts/Buildings/Building.cs` (edit)
**Do:** Inside the existing `if (data.maxWorkers > 0)` branch, AFTER the WorkerSlots `Configure` call, add:
`if (data.isBarracks && GetComponent<KoszaryTraining>() == null) gameObject.AddComponent<KoszaryTraining>();`
(it reads WorkerSlots via RequireComponent/cached `slots`). Mirrors the Health/WorkerSlots additive-attach
convention already in this method.
**Acceptance:** A built Koszary (isBarracks) has WorkerSlots(role Warrior) + KoszaryTraining at runtime; a
production building (isBarracks false) does NOT get KoszaryTraining.

### TASK 12-01-04 — `Warrior.RecomputeStats(level)` + `Level`  [CODE]  → TRAIN-03 (§5)
**Files:** `Assets/Scripts/Units/Warrior.cs` (edit); VERIFY `Assets/Scripts/Units/Unit.cs` HP seam first.
**Do:** Add `[SerializeField] int baseMaxHP = 50;`, `[SerializeField] int baseDamage = 10;`,
`[SerializeField] float[] levelMultiplier = {1.0f,1.2f,1.5f};`, `public int Level {get; private set;} = 1;`.
Implement `public void RecomputeStats(int level)` per §5: clamp level to 1..len, pick multiplier, set
`damage = round(baseDamage*m)`, `maxHP = round(baseMaxHP*m)`, `currentHP = maxHP`, set `Level`, then update
the L1/L2/L3 label (TASK 12-01-06) if present. **First verify** whether `Unit` mirrors HP into a `Health`/
IDamageable (used by `UnitHealthBar`) — if so, route the HP change through the setter that fires
`OnHealthChanged` so the world bar refreshes. Keep `Awake` placeholders as lvl1 defaults so an un-recomputed
warrior == lvl1 (== `RecomputeStats(1)`).
**Acceptance:** `RecomputeStats(1)`→50HP/10dmg, `(2)`→60/12, `(3)`→75/15 (inspector); `Level` reflects clamp;
out-of-range clamps to 1..3; HP bar (if HP feeds Health) reflects the new max.

### TASK 12-01-05 — "Trenuj" button + cost + progress bar in Koszary panel  [CODE]  → TRAIN-01/02 (§6.1)
**Files:** `Assets/Scripts/UI/BuildingPanelController.cs` (edit)
**Do:** Add SerializeField `Button trainButton`, `TextMeshProUGUI trainCostText`, and a progress widget
(`Image trainProgressFill` used as `type=Filled` OR a non-interactable `Slider trainProgressBar` — pick one,
document which). In `Show()`: cache the selected Koszary's `KoszaryTraining` (GetComponent), wire
`trainButton.onClick` → `OnTrainClicked`, subscribe `training.OnTrainingChanged += Refresh`; show the train
widgets only when `isBarracks` (SetActive like the recruit row). In `Hide()`/on rebind: unsubscribe
`OnTrainingChanged` (mirror the existing `OnSlotsChanged` subscribe/unsubscribe exactly). In `Refresh()`
(isBarracks branch): set `trainCostText` = level<max ? "Koszt: {NextTrainCost()} chleba" : "Maks. poziom";
`trainButton.interactable = training != null && training.CanTrain`; set fill/value = `training.progress01`.
`OnTrainClicked()` → `training?.BeginTraining()` (it logs PL on failure) then `Refresh()`.
**Acceptance:** Selecting a Koszary shows "Trenuj" + cost + a progress bar; clicking pays bread and the bar
fills over time; button greys out when no bread, when training is in progress, and at max level (cost text
shows "Maks. poziom"); switching to another building unsubscribes cleanly (no double-refresh / no leak);
non-Koszary buildings show none of the train widgets.

### TASK 12-01-06 — L1/L2/L3 label on warrior sprite  [CODE]  → TRAIN-04 (§6.2)
**Files:** `Assets/Scripts/Units/WarriorLabel.cs` (new), `Assets/Scripts/Units/UnitSpawner.cs` (edit)
**Do:** New `WarriorLabel` MonoBehaviour that builds a small world-space `TextMeshPro` (3D, NOT UGUI) child
(mirror `UnitHealthBar`'s procedural child creation + LateUpdate follow/sort) and exposes `SetLevel(int)` →
`text = "L"+level`. In the warrior-spawn path (`UnitSpawner` and/or wherever warriors deploy), add the
`WarriorLabel` and set its initial text from `Warrior.Level`. `Warrior.RecomputeStats` (12-01-04) calls the
label's `SetLevel(Level)` when present (GetComponent, null-safe).
**Acceptance:** A spawned warrior shows "L1"; after its source Koszary trains and the warrior is (re)deployed
at the new level (or `RecomputeStats` is called via debug), the label reads "L2"/"L3". (The deploy path itself
is Phase 5 — verify via a debug spawn + manual `RecomputeStats` call.)

### TASK 12-01-07 — Disabled-state guards + PL logs  [CODE]  → TRAIN-04 / D-06
**Files:** folded into 12-01-02 (`BeginTraining`/`CanTrain`) and 12-01-05 (`Refresh`/`OnTrainClicked`)
**Do:** Ensure each blocked cause is handled once: no bread → button disabled + PL "Brak chleba na trening"
on click; max level → button disabled + cost text "Maks. poziom"; already training → button disabled. No
exception when ResourceManager/DayNightCycle/training are null (early-return / null-guard).
**Acceptance:** Each disabled cause is reachable and logged at most once per click; no NRE with managers
absent.

---

## Manual / Human steps (Unity Editor — scene wiring; same convention as 04-MANUAL-CHECKLIST.md)

- [HUMAN] In the Koszary panel (Canvas from Phase 4), add a **"Trenuj" Button**, a **cost Text (TMP)**, and a
  **progress bar** (filled Image OR non-interactable Slider) next to the existing "Rekrutuj" row.
- [HUMAN] On the `BuildingPanelController` component, assign the new SerializeField refs: `trainButton`,
  `trainCostText`, `trainProgressFill`/`trainProgressBar`.
- [HUMAN] (Optional balance) Tune `KoszaryTraining.trainDuration` (default 10s) and `trainCostPerLevel`
  (default {3,6}); tune `Warrior.baseMaxHP`/`baseDamage`/`levelMultiplier` — all balance-Phase-13 (BAL-01).
- [HUMAN] (Optional label visuals) Adjust the world-space `WarriorLabel` offset/size if the procedural
  default needs tweaking; ensure a TMP font asset is available in the project.
- [HUMAN] Ensure the bread chain (Pole→Młyn→Piekarnia) actually registers `"chleb"` so training is affordable
  in playtest (economy concern, not part of this phase's code).

> Everything else is CODE. The planner/executor does NOT edit scene files (`GameScene.unity`) — humans author
> the Canvas widgets and assign SerializeField refs.

---

## Acceptance (phase-level)

1. **TRAIN-01:** Selecting a Koszary shows a "Trenuj" button with the bread cost; cost escalates (3 then 6).
2. **TRAIN-02:** Clicking "Trenuj" pays bread once and starts an over-time progress bar; the bar **freezes at
   night** and **resumes next day** with progress preserved (and freezes at timeScale 0). Bread not refunded.
   On completion the Koszary level rises by 1 (max 3).
3. **TRAIN-03:** Warriors of that Koszary have HP/damage from the level (lvl1 50/10, lvl2 60/12, lvl3 75/15)
   via `RecomputeStats` — consistent for freshly recruited AND healed-then-deployed warriors (both read the
   current Koszary level — D-03).
4. **TRAIN-04:** Warriors show an L1/L2/L3 label; "Trenuj" disabled (with PL log/text) when out of bread, at
   max level, or already training.

---

## Open questions (defaults chosen — confirm at execution)

- `KoszaryTraining` component vs central manager → **per-Koszary component** (chosen).
- Cost as `int[] {3,6}` vs base×level → **array** (chosen; tunable Phase 13).
- Progress bar panel vs world-space over Koszary → **panel** for v1 (world-space optional polish).
- L1/L2/L3 via code `WarriorLabel` vs prefab child → **code WarriorLabel** (chosen; placeholder-friendly).
- Warrior HP → `Health`/IDamageable or plain `Unit` ints? → **verify `Units/Unit.cs`** at execution; route HP
  change through the `OnHealthChanged`-firing setter if one exists. Spawn-time only in v1.
- Deploy-time `RecomputeStats` call site → **owned by 05-02 (Phase 5)**; Phase 12 only provides the API and
  must NOT edit Phase 5 code.
