# Phase 12: Training & Levels — Research

**Researched:** 2026-05-30
**Branch:** `feature/phase-12-plan`
**Status:** Planning input (PLANNING ONLY — no `Assets/**` edits)

> Goal: pin down *where* Koszary level + training-progress state lives, *how* the over-time training loop
> pauses at night (mirroring production/healing), *what* the escalating bread-cost model should be (concrete
> tunable numbers), *how* Warrior HP/damage derive from the Koszary level so deploy (05-02) and heal-return
> (4.1) read consistent stats, and *how* the progress bar + L1/L2/L3 label are wired. Maps to TRAIN-01..04.

---

## 1. Requirement mapping

From `.planning/REQUIREMENTS.md` (lines 109-117) and `12-CONTEXT.md` (D-01..D-07):

| Req | Meaning (this phase) | Decision refs |
|-----|----------------------|---------------|
| TRAIN-01 | "Trenuj" button in Koszary panel (obok "Rekrutuj"); cost shown; pay bread on start | D-01, D-02, D-07 |
| TRAIN-02 | Training is OVER-TIME with a progress bar (NOT instant); night pauses + resumes; on done → Koszary lvl+1 (max 3); all its warriors gain the level | D-07, D-02b, D-03 |
| TRAIN-03 | Levels 1-3 scale HP/damage: lvl1 50/10, lvl2 60/12 (+20%), lvl3 75/15 (+50%) | D-04 |
| TRAIN-04 | L1/L2/L3 label on warrior sprite; "Trenuj" disabled when no bread or max level | D-05, D-06 |

> NOTE: REQUIREMENTS.md still says "konsumuje 1 chleb" / "wszyscy wojownicy awansują o 1 poziom" (the OLD
> instant model). `12-CONTEXT.md` D-07 + D-03 SUPERSEDE it: training is OVER-TIME with escalating cost, and
> level is a property of the KOSZARY (not per-warrior). This phase follows the CONTEXT, not the stale req text.
> Final balance numbers are Phase 13 (BAL-01) — everything here is a tunable SerializeField.

Out of scope (deferred): civilian/archer training, building-tier upgrades (TIER-xx, v2), per-warrior level
(rejected in favour of level-on-Koszary), final balance numbers (Phase 13).

---

## 2. Where the state lives

### 2.1 Koszary `level` → field on `WorkerSlots`  (`Assets/Scripts/Buildings/WorkerSlots.cs`)

`WorkerSlots` is the single per-Koszary component that already:
- is attached at runtime by `Building.Initialize` when `BuildingData.maxWorkers > 0` (verified in
  `Building.cs` — same additive branch as the `Health` attach),
- carries `role` (`WorkerRole.Warrior` for Koszary, set via `data.isBarracks ? Warrior : Worker`),
- owns the warrior counter `assignedWorkers`,
- fires `OnSlotsChanged` that `BuildingPanelController` already subscribes to.

It is the natural, minimal home for the Koszary level. **Recommendation — add to `WorkerSlots`:**
```csharp
[Header("Koszary level (Phase 12 — training)")]
[Tooltip("Poziom Koszar (1..maxLevel). Wpływa na staty wojowników tych Koszar.")]
public int level = 1;          // baseline lvl1 (= 50HP/10dmg)
public int maxLevel = 3;       // D-04 max level 3
public bool CanLevelUp => role == WorkerRole.Warrior && level < maxLevel;
public event Action OnLevelChanged;   // panel/label/deployed warriors refresh
public void LevelUp() { if (!CanLevelUp) return; level = Mathf.Min(level+1, maxLevel);
                        OnLevelChanged?.Invoke(); OnSlotsChanged?.Invoke(); }
```

**Rationale (D-03):** level is a property of the **Koszary**, not the individual warrior. Warriors are a
counter (`assignedWorkers`); injured ones are an anonymous counter in `HealingManager` (a `Patient` record
with NO grid identity — confirmed: patients are plain C# records, the unit was `Destroy`-ed on death).
Storing level on the Koszary means a freshly recruited OR freshly healed warrior simply reads the *current*
Koszary level at deploy — no identity tracking, no per-warrior bookkeeping. This is exactly why 4.1's
"ranni to licznik, nie osoby" composes for free with training.

> Discretion: `level` could live on a dedicated `Barracks` MonoBehaviour instead. Not recommended — it would
> need its own attach/lookup/demolish wiring that `WorkerSlots` already has. Keep `level` (data) on
> `WorkerSlots`; put the over-time loop (behavior) on a separate component (next).

### 2.2 Training progress (the over-time loop) → new `KoszaryTraining` MonoBehaviour

The loop (timer, in-progress flag, night-pause, completion) is behavior, not data. Two layouts considered:

- **(A) Per-Koszary `KoszaryTraining` MonoBehaviour** — mirrors `ProductionBuilding` (a behavior component
  next to `WorkerSlots`, own `Update`, freezes at night). **Recommended.**
- **(B) Central `TrainingManager` singleton** — mirrors `HealingManager`. Heavier than needed: usually ≤1
  active training, no cross-Koszary reconciliation (unlike hospital beds), and the panel already binds to a
  specific Koszary's components.

**Recommendation: (A).** State on `KoszaryTraining`:
```csharp
public bool IsTraining { get; private set; }
[Range(0,1)] public float progress01;          // 0..1, frozen at night, persists across nights
[SerializeField] float trainDuration = 10f;    // D-07 "kilka sekund" (8-15s), tunable Phase 13
[SerializeField] int[] trainCostPerLevel = {3,6};
public event Action OnTrainingChanged;          // panel/bar subscribe
```
Attach it the same way `WorkerSlots`/`ProductionBuilding` are — in `Building.Initialize`, gated on Koszary
(`maxWorkers > 0 && isBarracks`). `level`/`maxLevel` stay on `WorkerSlots`; `KoszaryTraining` only
reads/writes `slots.level` at completion.

---

## 3. The over-time training loop with night-pause (mirror production / healing)

Two established "over-time" patterns exist in the codebase. Phase 12 should follow the **ProductionBuilding**
one because training has an explicit *night freeze* (not merely a timeScale pause):

### 3.1 `ProductionBuilding.Update()` — the NIGHT-PAUSE reference
```csharp
void Update() {
    if (!isProducing) return;
    // Noc: cała produkcja stoi (uses DayNightCycle.IsNight)
    if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight) return;  // <-- freeze + early return
    ...
    productionTimer += Time.deltaTime;
    if (productionTimer >= effectiveInterval) { Produce(); productionTimer = 0f; }
}
```
Critical mechanic: **`if (IsNight) return;` BEFORE advancing the timer.** Because nothing is added during
night, the accumulated value is preserved automatically and advancing resumes at dawn — *no save/restore code
needed*, the field just sits frozen. This is precisely D-07's "progres się ZAPISUJE i trening kończy się
następnego dnia."

### 3.2 `HealingManager.TickHealing()` — the progress01 + dt-PAUSE reference
```csharp
float dt = Time.deltaTime;   // 0 while paused (timeScale == 0) → natural pause
if (dt <= 0f) return;
p.progress01 += ratePerDay * dt / dayLengthSeconds;
if (p.progress01 >= 1f) { ...complete... }
```
Healing accrues a normalized `progress01` and pauses for free at `timeScale == 0`. Training should ALSO use
`progress01` (so the bar fill = `progress01` directly), but advance by **`Time.deltaTime / trainDuration`**
(seconds-based, matching the user's "kilka sekund"), AND apply the explicit `IsNight` freeze from
ProductionBuilding (training must pause at night specifically, not only at timeScale 0).

### 3.3 Recommended `KoszaryTraining.Update()` (synthesis)
```csharp
void Update() {
    if (!IsTraining) return;

    // D-07: noc pauzuje trening — progress01 zamarza, wznawia o świcie (mirror ProductionBuilding).
    if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight) return;

    float dt = Time.deltaTime;
    if (dt <= 0f) return;                          // timeScale 0 → pauza za darmo (mirror HealingManager)

    progress01 += dt / Mathf.Max(0.0001f, trainDuration);
    if (progress01 >= 1f) CompleteTraining();
    else OnTrainingChanged?.Invoke();              // pasek odświeża się co frame podczas treningu
}
```

### 3.4 Start / pause / complete semantics (D-07)
- **Start (`BeginTraining`)** — guard `slots.CanLevelUp && CanAffordTrain() && !IsTraining`. Pay bread
  *up front*: `ResourceManager.Instance.RemoveResource("chleb", NextTrainCost())` (returns bool; bail if
  false — race-safe, mirrors `PayRecruit`). Set `IsTraining = true; progress01 = 0f;` fire
  `OnTrainingChanged`, log PL "Rozpoczęto trening (koszt {n} chleba)".
- **Pause** = night OR timeScale 0 → loop early-returns, `progress01` untouched, `IsTraining` stays true.
  The bar "freezes." No explicit save/restore.
- **Complete (`progress01 >= 1`)** — `IsTraining = false; progress01 = 0f;` re-check `slots.CanLevelUp`
  (defensive), `slots.LevelUp()`, fire `OnTrainingChanged`, log PL "Koszary awansowały na poziom {level}",
  then refresh stats of any already-deployed warriors of this Koszary (§5).
- **Bread is NOT refunded** if interrupted — D-07: night/timeScale is a *pause*, never a *cancel*. No cancel
  path in v1.
- **Max-level edge** — cannot start a 2nd run while one is active (`!IsTraining` guard); cannot start at
  level 3 (`CanLevelUp` false). Re-check at completion before incrementing.

### 3.5 Night-boundary correctness
`DayNightCycle.IsNight` is derived every frame from the phase state machine (`currentPhase == Night`), and
`OnPhaseChanged` fires on transitions. The per-frame `if (IsNight) return;` is sufficient — we do NOT need
`OnPhaseChanged` (ProductionBuilding doesn't subscribe either). OPTIONAL polish: subscribe to
`OnPhaseChanged` only to log "Trening wstrzymany (noc)" / "Trening wznowiony (świt)" (nice-to-have).

---

## 4. Escalating bread-cost model

### Decision (D-02): cost rises with the Koszary's *current* level; bread is the end of the
Pole→Młyn→Piekarnia chain (the expensive resource). Cost is per-Koszary-level, independent of how many
warriors are inside (D-02 explicit recommendation — simpler).

### Shape: SerializeField array (recommended) vs base×level
- **Array `trainCostPerLevel[]`** (one entry per upgrade step). Cleanest, fully tunable, matches the CONTEXT
  placeholder exactly: `lvl1→2 = 3`, `lvl2→3 = 6`. **Recommended.**
- Base × level (`baseCost * level` → 3,6,9…) couples the curve to one number; less flexible for Phase 13.

```csharp
[Header("Koszt treningu (chleb) — tuning Phase 13")]
[Tooltip("Koszt chleba dla awansu z poziomu i→i+1. Index 0 = lvl1→2, index 1 = lvl2→3.")]
[SerializeField] int[] trainCostPerLevel = new int[] { 3, 6 };   // placeholder, D-02
```
Lookup: `cost = trainCostPerLevel[ Mathf.Clamp(slots.level - 1, 0, trainCostPerLevel.Length - 1) ]`
- `slots.level == 1` → index 0 → **3** bread (lvl1→2)
- `slots.level == 2` → index 1 → **6** bread (lvl2→3)
- `slots.level == 3` → `CanLevelUp == false` → button disabled, cost never queried.

### Affordability + payment (mirror existing `BuildingPanelController` recruit code)
```csharp
bool CanAffordTrain() =>
    ResourceManager.Instance != null &&
    ResourceManager.Instance.GetResourceAmount("chleb") >= NextTrainCost();
```
`RemoveResource("chleb", cost)` returns bool (false if insufficient — verified in `ResourceManager.cs`) —
pay defensively and bail on false.

> Resource key string is Polish `"chleb"` (consistent with `"drewno"`/`"kamien"`/`"zboze"`). `ResourceManager`
> already has a `chleb` field (default 0) and switch-cases for it — confirmed. The bread chain
> (Pole→Młyn→Piekarnia) must register `"chleb"` for training to be affordable in playtest; that's an economy
> concern outside this phase.

---

## 5. Warrior stats derived from Koszary level (RecomputeStats) — consistency for 05-02 + 4.1

### Current `Warrior` (`Assets/Scripts/Units/Warrior.cs`)
Sets placeholders in `Awake()`: `maxHP = 50; currentHP = 50; damage = 10; attackInterval = 1.0f;` (HP fields
live on the base `Unit`). No level awareness yet. The class is the intended hook for level-derived stats.

### D-04 scaling table (placeholder, tuned Phase 13)
| Level | HP | Damage | Multiplier |
|-------|----|--------|-----------|
| 1 | 50 | 10 | baseline (1.0) |
| 2 | 60 | 12 | +20% (1.2) |
| 3 | 75 | 15 | +50% (1.5) |

### Recommended `Warrior.RecomputeStats(int level)`
```csharp
[Header("Bazowe staty lvl1 (balans Phase 13)")]
[SerializeField] int baseMaxHP = 50;
[SerializeField] int baseDamage = 10;
[SerializeField] float[] levelMultiplier = new float[] { 1.0f, 1.2f, 1.5f };  // index 0=lvl1..2=lvl3

public int Level { get; private set; } = 1;

public void RecomputeStats(int level) {
    Level = Mathf.Clamp(level, 1, levelMultiplier.Length);
    float m = levelMultiplier[Level - 1];
    damage = Mathf.RoundToInt(baseDamage * m);
    maxHP  = Mathf.RoundToInt(baseMaxHP * m);
    currentHP = maxHP;          // fresh deploy = full HP (spawn-time only in v1)
    // update L1/L2/L3 label if present (see §6.2)
}
```
> The current Warrior uses base-`Unit` int fields `maxHP`/`currentHP`/`damage` directly (set in `Awake`).
> `RecomputeStats` simply overwrites them. **Verification item for execution:** confirm in `Units/Unit.cs`
> whether HP is mirrored into a `Health` component (the IDamageable used by `UnitHealthBar`) or kept as plain
> ints on `Unit` — if `Unit` exposes a `Configure`/setter that also notifies `OnHealthChanged`, call that so
> the world HP bar refreshes. (`Building` uses `Health.Configure(maxHP)`; units may differ — check before
> wiring.) For v1 RecomputeStats is spawn-time only, so full-HP-on-spawn is correct regardless.

### Who calls RecomputeStats — three consistency points (all read `slots.level`, D-03)
1. **05-02 deploy (Phase 5)** — the warrior-deploy plan owns the call. It already intends to keep a
   back-reference from each deployed warrior to its source Koszary/WorkerSlots and call
   `warrior.RecomputeStats(slots.level)` at spawn. **Phase 12 only PROVIDES `WorkerSlots.level` +
   `Warrior.RecomputeStats`/`Level`; the call site is owned by 05-02.** Do NOT edit Phase 5 code in Phase 12.
   (If 05-02 ships before 12, warriors use `Awake` defaults = lvl1 = `RecomputeStats(1)` — graceful.)
2. **4.1 heal-return** — healed settlers are an anonymous counter returned via
   `PopulationManager.ReturnHealed()`; they are NOT grid units (Destroy-ed on death). A "returning" warrior
   only re-materializes through the same 05-02 deploy path, which reads the *current* Koszary level. So a
   warrior injured at lvl2 and healed after the Koszary reached lvl3 correctly returns at lvl3 — and there is
   no identity to mismatch. This is the clean interaction D-03 was chosen for. **No 4.1 code change needed.**
3. **Recruit (Phase 4, existing)** — recruiting only bumps the counter (no grid unit); the warrior gets its
   level when deployed (point 1). Nothing to stat at recruit time.

**Net:** Phase 12 = define `WorkerSlots.level` + `Warrior.RecomputeStats(level)` + `Warrior.Level`. Both
05-02 and 4.1 become consistent for free because both resolve a warrior's stats from `slots.level` at spawn.

---

## 6. Progress bar UI + L1/L2/L3 label

### 6.1 Training progress bar — panel (recommended) vs world-space

- **(A) Panel bar in the Koszary panel** — a non-interactable `Slider` or a filled `Image`
  (`Image.type = Filled`, `fillAmount = progress01`) next to the "Trenuj" button, driven by
  `KoszaryTraining.progress01` via `OnTrainingChanged`. `BuildingPanelController` is already the
  subscribe/refresh hub and is only visible when the Koszary is selected. **Recommended for v1** — simplest,
  no new prefab, matches how `HealingDisplay` surfaces over-time state in the HUD. The cost text "Koszt: N
  chleba" + the bar live in the same panel row as "Trenuj".
- **(B) World-space bar over the Koszary** — reuse the `UnitHealthBar` approach (procedural two-sprite world
  bar, fill scaled by a 0..1 value; built entirely in code, parented under the owner). Bind it to
  `progress01` instead of `Health`. More visible during play (you see training with the panel closed) but
  needs a new `BuildingProgressBar` component. **Optional polish.**

**Recommendation:** ship (A) panel bar in v1; note (B) as an easy follow-up reusing `UnitHealthBar`'s
`MakeQuad`/`Refresh` code. The bar freezes for free because `progress01` stops advancing at night.

Panel wiring extends the existing `BuildingPanelController.Refresh()` (which already special-cases
`isBarracks`): add a "Trenuj" `Button` + cost `TextMeshProUGUI` + progress widget, all SerializeField, shown
only when `isBarracks`, interactable only when `training.CanTrain`. Subscribe `KoszaryTraining.
OnTrainingChanged` in `Show()`, unsubscribe in `Hide()`/on rebind — exactly mirroring the existing
`OnSlotsChanged` subscribe/unsubscribe (verified in `BuildingPanelController.cs` Show/Hide).

### 6.2 L1/L2/L3 label on warrior sprite (D-05)

`UnitSpawner.Spawn<T>` builds the warrior GameObject (a `SpriteRenderer` with a cached white square; color
applied via `Unit.Initialize`). No text on units today. Options:
- **World-space `TextMeshPro` (the 3D variant, NOT `TextMeshProUGUI`) child** showing `"L"+level`. Mirrors
  how `UnitHealthBar` attaches a code-built world-space child under the owner. **Recommended** — readable,
  `text` set in `RecomputeStats`/at spawn, placeholder-friendly (no Canvas, no prefab).
- Color tint / outline per level (D-05 alt) — cheaper but the warrior already uses color to encode role
  (blue); 3 levels are hard to read by tint. Not recommended as primary.

**Recommendation: a small code-built `WarriorLabel` component** (procedural world-space `TextMeshPro` child,
like `UnitHealthBar`) with `SetLevel(int)` → `text = "L"+level`. Created in the warrior-spawn path
(`UnitSpawner` / wherever warriors deploy in Phase 5) and updated by `Warrior.RecomputeStats`. Phase 12
provides `Warrior.Level` + the label component + the `SetLevel` call inside `RecomputeStats`; the *creation*
of the label happens wherever warriors are spawned. **CODE** (procedural), with a **HUMAN** fallback if
warriors later become prefab-based (add the TMP child to the prefab + assign font).

---

## 7. Unity 6 notes / gotchas

- **`Time.deltaTime == 0` at `timeScale == 0`** gives a free pause (HealingManager relies on this) — keep the
  `if (dt <= 0f) return;` guard so a paused game also freezes training (in addition to the night freeze).
- **Filled `Image` vs `Slider`:** a filled `Image` (`type = Filled`, set `fillAmount = progress01`) avoids a
  draggable handle (don't let the player scrub training). Prefer filled Image or a non-interactable Slider.
- **World-space `TextMeshPro`** (3D) is the right label type over a unit, NOT `TextMeshProUGUI` (needs a
  Canvas). Same world-space distinction as `UnitHealthBar`'s sprites. A TMP font asset must exist.
- **Component attach order:** `Building.Initialize` runs the WorkerSlots attach inside the `data.maxWorkers >
  0` branch. Add the `KoszaryTraining` attach AFTER that block (gated on `isBarracks`) so its
  `GetComponent<WorkerSlots>()`/`[RequireComponent]` resolves.
- **Null-safety convention:** every singleton access here is `X.Instance != null` guarded
  (`ResourceManager`, `DayNightCycle`, `GridManager`). Follow it.
- **Symmetric event unsubscribe:** `BuildingPanelController` already unsubscribes `OnSlotsChanged` on
  Hide/rebind (Pitfall-4 convention) — replicate exactly for `OnTrainingChanged` to avoid leaks when
  switching buildings.
- **`OnSlotsChanged` reuse:** `LevelUp()` should fire BOTH a new `OnLevelChanged` (for label/deployed
  warriors) and the existing `OnSlotsChanged` (so the panel's "Wojownicy: a/max" row + any level label in the
  panel refresh through the path the panel already listens on).

---

## 8. Dependency analysis

- **Hard dependency: Phase 4** (Koszary `BuildingData` + `WorkerSlots` + `BuildingPanelController` panel) —
  ✅ merged (code present in repo). Phase 12 extends these.
- **Independent of Phase 5+.** Phase 12 only *defines the contract* (`WorkerSlots.level`,
  `Warrior.RecomputeStats`, `Warrior.Level`) that 05-02 deploy consumes. Either order works:
  - **12 before 5:** 05-02 wires the `RecomputeStats(slots.level)` call when it lands.
  - **5 before 12:** warriors use `Awake` defaults (= lvl1 = `RecomputeStats(1)`); 12 then adds the call site
    via 05-02's plan (NOT by editing Phase 5 in Phase 12).
- **Interaction with 4.1 (healing):** none required — healed warriors are an anonymous counter; they
  re-materialize through 05-02 deploy reading the current Koszary level (§5 point 2). D-03 (level-on-Koszary)
  is what makes this trivially clean — no identity, no per-warrior level to lose during injury.
- **Phase 5 plan note:** the 05-ai-wroga-event-najazdu dir contains
  `05-02-warrior-deploy-return-reconciliation-PLAN.md` — that plan is the natural owner of the deploy-time
  `RecomputeStats` call. Phase 12 must reference, not edit, it.

---

## 9. Open questions (with recommended defaults)

1. **`KoszaryTraining` component vs central `TrainingManager`?** → per-Koszary `KoszaryTraining` (mirrors
   ProductionBuilding; no cross-Koszary reconciliation needed).
2. **Cost shape: array vs base×level?** → `int[] trainCostPerLevel = {3,6}` (matches CONTEXT placeholder;
   tunable Phase 13).
3. **Progress bar: panel vs world-space?** → panel filled-Image/Slider for v1; world-space over Koszary as
   optional polish (reuse UnitHealthBar build code).
4. **L1/L2/L3 label: code-built TMP child vs prefab child?** → code `WarriorLabel` (placeholder-friendly).
   HUMAN alt if warriors become prefab.
5. **Does Warrior HP feed a `Health`/IDamageable, or plain `Unit` ints?** → **verify in `Units/Unit.cs`**
   during execution; call whatever setter notifies `OnHealthChanged` so the world HP bar refreshes. Spawn-time
   only in v1 → full-HP-on-spawn correct regardless.
6. **`trainDuration` value?** → 10s placeholder (D-07 range 8-15s), SerializeField, tuned Phase 13.
7. **Who owns the deploy-time `RecomputeStats` call?** → 05-02 (Phase 5). Phase 12 must NOT edit Phase 5 code
   — only provide the API + document the contract.
8. **Night-freeze log UX?** → optional; subscribe to `DayNightCycle.OnPhaseChanged` only if the team wants
   "Trening wstrzymany/wznowiony" logs. Not required for acceptance.

---

*Phase: 12-training-levels — research complete. See 12-01-koszary-training-levels-PLAN.md for tasks.*
