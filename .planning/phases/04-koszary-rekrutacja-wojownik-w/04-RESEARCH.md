# Phase 4: Zarządzanie osadnikami (przypisywanie + populacja) + Koszary — Research

**Researched:** 2026-05-29
**Status:** Ready for planning
**Branch:** `feature/phase-04-koszary-rekrutacja`

## Summary

Phase 4 reworks the settler layer from **automatic** worker assignment to **manual**
(0..maxWorkers per building, production scales with workers), reworks the population
counter to show **free + total + role breakdown**, adds the **Koszary** (barracks)
building where a recruited settler becomes an off-grid **warrior**, and wires the
**death → injured** hook deferred from Phase 3 (`Unit.Die()`).

The critical enabler is **building-click selection**, which **does NOT exist today** —
`BuildingSystem.Update()` consumes left-click for placement and right-click for removal,
with no "select a placed building → open a panel" path. This research designs a minimal
selection + assignment-panel mechanism that does not regress placement/removal.

The biggest risk is that this touches the **working economy** (`ProductionBuilding` +
`PopulationManager`). The plan de-risks by introducing a small assignment interface
(`WorkerSlots`) behind which both production scaling and the manual panel operate, and by
keeping production functional at every step (auto-assign is replaced, not removed, in a
single coherent edit that defaults `maxWorkers` from the existing `workersRequired`).

## Locked decisions recap (from 04-CONTEXT.md)

- **D-01** Production buildings no longer auto-assign. Player manually assigns N settlers
  (0..`maxWorkers`) via a click-on-building panel (D-05). Assign consumes free population
  (`UsePopulation`); unassign frees it (`FreePopulation`). Replaces the auto-assign in
  `ProductionBuilding.Update()` L44-64.
- **D-02** Production **scales** with assigned workers: 0 = no production; more workers =
  faster. Formula is Claude's discretion (placeholder; balance in Phase 13). Each building
  has `maxWorkers` (`SerializeField` in `BuildingData`).
- **D-03** HUD shows **free/unassigned + total + role breakdown** ("Wolni: Z | Wojownicy:
  X | Zbieracze: Y …"). `HUDController.cs` is **Windows-1250** — the roles counter is a
  **separate component** (like `DayNightDisplay`), not an edit to `HUDController`.
- **D-04** Koszary = new `BuildingData` asset (cost wood+stone, gridSize ~2×2, `maxWorkers`
  = max warriors). "Recruit" = `UsePopulation(1)` + resources → settler assigned as a
  **warrior** to those Koszary (counter "Wojownicy: N"), **not spawned on the grid** (spawns
  only during a raid — Phase 5). Multiple Koszary OK, each its own counter + limit.
- **D-05** Click a **placed** building → panel (near building or in HUD) with worker
  assign (+/-) and — for Koszary — "Rekrutuj wojownika" + cost. Selection mechanism is to
  be designed here (likely missing). Feedback on insufficient resources/population:
  disabled button OR a log (discretion).
- **D-06** Unit death (Phase 3 `Destroy`) emits an event (e.g. `OnUnitDied(role)`);
  `PopulationManager` **decrements active population** and **increments an "injured"
  counter**. In Phase 4 the injured do NOT return to the pool yet (Phase 4.1) — only the
  hook + a visible injured counter. **This changes COMBAT-04**: nobody dies permanently.

## Existing code — verified facts

### Worker assignment is automatic today (`ProductionBuilding.cs` L44-64)
`ProductionBuilding.Update()` lazily auto-assigns `building.populationRequired` workers
the first time it wants to produce (`HasFreePopulation` → `UsePopulation` → `hasAssignedWorkers
= true`). There is no UI, no scaling, no unassign — it is all-or-nothing and silent. This
is what D-01/D-02 replace.

Important: `ProductionBuilding` is **added at runtime** by `BuildingSystem.PlaceBuilding()`
(L134-141) via `AddComponent<ProductionBuilding>()` and its fields are copied from
`BuildingData` (`producedResource`, `productionAmount`, `productionInterval`). It is NOT on
a prefab. So any new worker fields must likewise be seeded at runtime from `BuildingData`.

`Building.populationRequired` is set from `BuildingData.workersRequired` in
`Building.Initialize` (L41). It is the current "required workers" number (Tartak=2, etc.).

### `PopulationManager.cs` — the assignment base already exists
- `currentPopulation` (free), `usedPopulation` (assigned), `maxPopulation` (from Houses).
- `UsePopulation(int)` / `FreePopulation(int)` / `HasFreePopulation(int)` — the exact
  primitives D-01 needs. `AddMaxPopulation` / `RemoveMaxPopulation` for Houses.
- `event Action OnPopulationChanged` fires on every change (HUDController + the new roles
  widget subscribe to it).
- **No role breakdown, no injured counter today** — these are the extensions.

### `BuildingData.cs` — has `workersRequired`, NOT `maxWorkers`
Fields: `workersRequired` (int), `populationProvided`, `isProducer`, `producedResource`,
`productionAmount`, `productionInterval`, `canBeDestroyed`, `maxHP` (Phase 3). We ADD
`maxWorkers` (and Koszary-specific flags — see below).

### `Building.Initialize` — the runtime seeding hook (mirror the Health pattern)
Phase 3 added: `if (data.maxHP > 0) { Health h = GetComponent<Health>() ?? AddComponent<Health>(); h.Configure(maxHP); }`.
This is the proven pattern to attach a per-building runtime component seeded from
`BuildingData`. Phase 4 attaches a `WorkerSlots` component the same way.

### `Unit.Die()` — the death-hook origin (Phase 3, L249-255)
```csharp
void Die() {
    if (isDead) return;
    isDead = true;
    Debug.Log($"{TypeName} zginął");   // Polish GameLog
    Destroy(gameObject);
}
```
Phase 3 deliberately added **no PopulationManager hook here** ("Phase 4 owns
recruitment/slot return"). This is exactly where D-06 plugs in. `OnDestroy()` already
unregisters grid occupancy — leave that intact.

### `BuildingSystem.cs` — placement/removal own the mouse; NO selection
- `Update()`: left-click → `PlaceBuilding()`, right-click → `RemoveBuilding()`. Both run
  every frame regardless of whether a building is under the cursor.
- `PlaceBuilding()` early-returns only if `currentBuildingData == null` (i.e. no building
  type is selected from the build menu). So when the player is NOT in "placement mode"
  (`currentBuildingData == null`), a left-click currently does **nothing** — that is the
  free slot we use for building-selection.
- `RemoveBuilding()` already scans `FindObjectsOfType<Building>()` and tests whether the
  clicked cell is inside a building's `gridX..gridX+gridSize` rectangle. **This is the
  exact hit-test we reuse to find the clicked building for selection.**
- The build menu calls `SetBuildingType(string)` (UnityEvent from a UI button) to enter
  placement mode. Koszary becomes one more entry in `availableBuildings`.

### UI patterns to mirror
- `DayNightDisplay.cs` / `ClockDisplay.cs` / `EventTimerDisplay.cs`: small MonoBehaviours,
  read a singleton in `Update` (or subscribe to an event), write `TextMeshProUGUI`, all
  scene refs are null-safe `SerializeField`. **The roles-population widget mirrors this.**
- `RaidButtonHandler.cs`: a pattern for runtime-cloning a HUD button without editing scene
  YAML — relevant if we want to avoid hand-authoring some UI, but the assignment panel is
  rich enough that **human scene authoring is the right call** (see split below).
- `GameLog.Instance` mirrors Debug.Log to a HUD line — Polish `Debug.Log` strings surface
  automatically (used for the "Brak zasobów/populacji" feedback option).

## Chosen approach

### 1. `WorkerSlots` — the assignment interface (de-risks the economy rework)

Introduce one small MonoBehaviour, `Assets/Scripts/Buildings/WorkerSlots.cs`, that owns
the manual assignment state for ANY work building (production OR Koszary). This is the
"clean interface" the brief asks for — production and recruitment share one mechanism
(per CONTEXT "Specific Ideas": uniform manual-assign model).

State + API:
```csharp
public class WorkerSlots : MonoBehaviour {
    public int maxWorkers;            // seeded from BuildingData.maxWorkers in Building.Initialize
    public int assignedWorkers;       // 0..maxWorkers
    public WorkerRole role;           // Worker (production) or Warrior (Koszary)

    public bool CanAssign  => assignedWorkers < maxWorkers && PopulationManager.Instance.HasFreePopulation(1);
    public bool CanUnassign => assignedWorkers > 0;

    public bool AssignOne();   // UsePopulation(1) → assignedWorkers++ → role counter++ → notify; false + log if cannot
    public bool UnassignOne(); // assignedWorkers-- → FreePopulation(1) → role counter-- → notify
    public event Action OnSlotsChanged;   // drives the panel refresh
}
```
- `assignedWorkers` is the single source of truth for "how many people work here".
- Production scaling reads `assignedWorkers` (see formula below).
- Recruitment to Koszary IS `AssignOne()` with `role == Warrior` (D-04: recruit = assign).
- On building demolition (`BuildingSystem.RemoveBuilding`), free all assigned
  (`FreePopulation(assignedWorkers)` + role-counter cleanup) so slots return — analogous to
  the existing `FreePopulation(populationRequired)` call (which we remove/replace).

**Why a separate component, not fields on `ProductionBuilding`:** Koszary is NOT a
producer — it has no `ProductionBuilding`. Putting assignment on a shared `WorkerSlots`
lets both producers and Koszary use one mechanism (uniform per CONTEXT), and lets the
panel and roles-widget talk to one type regardless of building kind. It mirrors how
`Health` is a separate shared component attached in `Building.Initialize`.

### 2. `ProductionBuilding` rework — manual + scaling (D-01/D-02)

Replace the auto-assign block (L44-64) with a read of the building's `WorkerSlots`:
- If `slots == null || slots.assignedWorkers == 0` → **do not produce** (D-02: 0 workers =
  nothing). Reset/hold the timer.
- Else scale production by `assignedWorkers`.

**Proposed scaling formula (placeholder, Claude's discretion — D-02; balance Phase 13):**
effective interval = `productionInterval / assignedWorkers`. So 1 worker = base rate, 2
workers = 2× faster, … capped at `maxWorkers`. Rationale: it is the simplest "more workers
= proportionally faster" model, keeps `productionAmount` per tick constant (easy to read in
logs), and degrades to the old single-worker behavior at `assignedWorkers == 1` (so a
building with exactly its old `workersRequired` assigned produces sensibly). Implementation:
```csharp
float effectiveInterval = productionInterval / Mathf.Max(1, slots.assignedWorkers);
productionTimer += Time.deltaTime;
if (productionTimer >= effectiveInterval) { Produce(); productionTimer = 0f; }
```
Keep the existing **Drought** guard (`IsActive<DroughtEvent>()` for zboze/jagody) and the
**night** guard (`DayNightCycle.IsNight`) exactly as-is — those are working features and
must not regress. The ONLY logic removed is the auto-assign `UsePopulation` block (and the
now-unused `hasAssignedWorkers`/`AssignWorkers()`).

**Regression safety:** `maxWorkers` defaults from `workersRequired` (see §4), so an
existing Tartak (workersRequired=2) becomes a 0..2 manual building. Until the player
assigns workers it won't produce — this is the intended D-01 behavior change, and the
manual checklist calls it out so the tester knows to assign workers after placing.

### 3. Population roles + injured counter (`PopulationManager`) (D-03/D-06)

Extend `PopulationManager` WITHOUT breaking existing fields/events:
- Keep `currentPopulation` (free), `usedPopulation` (assigned), `maxPopulation`.
- Add a **role breakdown**. Two viable representations:
  - **(A) Counters by role**: `int warriorsCount; int workersCount;` incremented/decremented
    when `WorkerSlots` assigns/unassigns, keyed by `role`. Simple, O(1), no scan.
  - **(B) Derive on demand**: a helper that scans all `WorkerSlots` and sums by role.
- **Decision: (A) counters maintained via `WorkerSlots`→`PopulationManager` calls**, exposed
  read-only (`Warriors`, `Workers`, `Unassigned == currentPopulation`). Reason: event-driven,
  allocation-free, matches the existing counter style; the widget just reads them on
  `OnPopulationChanged`. "Worker" = any settler assigned to a production building (CONTEXT:
  role derives from the building/unit type the settler is assigned to). To keep Phase 4
  minimal, **all production-building workers count as one generic "Zbieracze/Pracownicy"
  role**; only Warriors are a distinct role (that is all D-03's example needs). Finer
  per-resource roles are out of scope.
- Add **injured counter** (D-06): `int injuredCount;` + `void RegisterInjured(WorkerRole
  role)` called from the death hook. It decrements the active assigned count (the dead
  unit's slot is gone) and increments `injuredCount`. In Phase 4 the injured do NOT return
  to `currentPopulation` (Phase 4.1 owns healing) — `injuredCount` is display-only here.
  Fire `OnPopulationChanged` so the widget updates.

New public surface (additive — existing callers unaffected):
```csharp
public int Warriors { get; }       // assigned-as-warrior count
public int Workers  { get; }       // assigned-to-production count (a.k.a. "Zbieracze")
public int Unassigned => currentPopulation;   // free settlers
public int Injured  { get; }       // wounded, awaiting Phase 4.1 healing
public void RegisterAssigned(WorkerRole role);     // called by WorkerSlots.AssignOne
public void RegisterUnassigned(WorkerRole role);   // called by WorkerSlots.UnassignOne
public void RegisterInjured(WorkerRole role);      // called by the death hook (D-06)
```
Note: `RegisterAssigned/Unassigned` are bookkeeping for the role counters; the actual
free/used arithmetic stays in `UsePopulation/FreePopulation` (which `WorkerSlots` still
calls). Keeping them separate avoids touching the proven `Use/Free` math.

### 4. `maxWorkers` in `BuildingData` + seeding (D-02/D-04)

Add to `BuildingData`:
```csharp
[Header("Workers (Phase 4 — manual assignment)")]
[Tooltip("Maks. ręcznie przypisanych pracowników (0..N). 0 = budynek nie zatrudnia.")]
public int maxWorkers = 0;

[Header("Barracks / Koszary (Phase 4)")]
[Tooltip("Czy ten budynek to Koszary (przypisany osadnik = wojownik).")]
public bool isBarracks = false;

[Tooltip("Dodatkowy koszt rekrutacji wojownika (poza 1 populacją). 0 = za darmo.")]
public int recruitWoodCost = 0;
public int recruitStoneCost = 0;
```
- **Backfill existing assets**: set `maxWorkers = workersRequired` for the existing
  producer assets (Tartak=2, Pole Zboża=1, Kamieniołom=3, Zbieracze=1, Dom=0) so behavior
  is sane. This is a data edit on `.asset` files — best done by the human in the Editor (or
  a tiny editor menu extension). The plan flags this as a HUMAN data step (CODE-doable
  editor helper optional).
- `Building.Initialize`: after the Health block, attach `WorkerSlots` when
  `data.maxWorkers > 0`, seed `maxWorkers` + `role` (`Warrior` if `isBarracks` else
  `Worker`). Mirror the Health-seeding pattern exactly.
- Koszary asset: `isBarracks = true`, `maxWorkers = N` (e.g. 5), `woodCost`/`stoneCost`
  set, `gridSize = 2×2`, `isProducer = false`, `canBeDestroyed = true`. Author as a new
  `BuildingData` asset and add to `BuildingSystem.availableBuildings` + a build-menu
  button. (HUMAN — see split.) An editor-menu helper can scaffold the asset (CODE-doable,
  optional) mirroring `BuildingDataCreator`.

### 5. Building-click selection + assignment panel (D-05) — the missing mechanism

**Finding: there is no building-click selection today.** Design a minimal one.

**Selection (CODE — `BuildingSelector.cs`):** a new MonoBehaviour that, on left-click when
NOT in placement mode, hit-tests the clicked grid cell against placed buildings (reusing
the same rectangle test as `RemoveBuilding`) and raises a selection event. Two integration
options:

- **Option A (preferred — minimal `BuildingSystem` edit):** `BuildingSelector` runs its own
  `Update()`, and only acts when `BuildingSystem` is NOT placing. `BuildingSystem` doesn't
  expose "am I placing?" → add a tiny read-only `public bool IsPlacing =>
  currentBuildingData != null;` to `BuildingSystem` (one-line, low-risk) so the selector
  defers to placement. Also defer on right-click (let removal win). This keeps placement/
  removal byte-identical and adds selection in the otherwise-idle left-click case.
- **Option B:** fold selection into `BuildingSystem.PlaceBuilding()`'s `currentBuildingData
  == null` early-return branch. More invasive to a working file; **not chosen**.

**Decision: Option A** — new `BuildingSelector` + a single read-only accessor on
`BuildingSystem`. Selection raises `OnBuildingSelected(Building)` / `OnSelectionCleared`
(static events or a small singleton). Clicking empty ground clears selection. Hit-test uses
`gridManager.ScreenToGrid(Input.mousePosition)` + the rectangle test copied from
`RemoveBuilding`.

**Panel (HUMAN scene/UI + CODE controller):** a `BuildingPanelController` MonoBehaviour
binds the selected building's `WorkerSlots` to UI:
- Shows building name, "Pracownicy: assigned/max" (or "Wojownicy: N/max" for Koszary),
  `+` / `−` buttons (call `AssignOne`/`UnassignOne`), and for Koszary a "Rekrutuj
  wojownika" button + cost label.
- Buttons disabled (`interactable=false`) when `!CanAssign` / `!CanUnassign` (D-05 feedback
  option) AND log "Brak wolnej populacji / zasobów" via Debug.Log (surfaces in GameLog).
  Use **both**: disable when impossible, log on a blocked click for clarity.
- The panel GameObject is shown on `OnBuildingSelected`, hidden on `OnSelectionCleared`.
- Recruitment cost: D-04 says recruit consumes resources too. For Phase 4, **recruit cost =
  1 population + `recruitWoodCost`/`recruitStoneCost` from the Koszary `BuildingData`**
  (default 0 so it can be free initially; balance Phase 13). Check `ResourceManager` before
  recruiting; pay on success.

The C# controller is agent-doable; the **Canvas/panel/buttons/labels are scene/UI work the
human authors** (mirrors Phase 10's overlay+HUD split). The controller exposes clearly-named
null-safe `SerializeField`s for every UI element.

**Off-grid warrior counter (D-04):** "Wojownicy: N" can be shown two ways — (a) in the panel
when Koszary is selected, and (b) optionally a floating world-space label over the Koszary
(reuse the `UnitHealthBar`/world-space-text technique). Phase 4 ships (a) for certain; (b) is
an optional polish task. The per-Koszary count = that building's `WorkerSlots.assignedWorkers`.

### 6. Death → injured hook (`Unit.Die` → PopulationManager) (D-06)

Add a hook at the end of `Unit.Die()` (before `Destroy` so state is read while alive):
- Emit `OnUnitDied(WorkerRole role)`. **Shape decision:** a static
  `event Action<WorkerRole> Unit.OnUnitDied` is the lowest-coupling option (no manager
  reference inside `Unit`; `PopulationManager` subscribes in `OnEnable`/`OnDisable`). This
  mirrors the existing `GridManager.OnGridChanged` static-event pattern the units already
  use, and keeps `Unit` ignorant of `PopulationManager`.
- Only **defender** deaths (Civilian/Warrior) affect population; **Enemy** deaths do not.
  Gate inside `Die()` (`if (!(this is Enemy)) OnUnitDied?.Invoke(role);`). Role: `Warrior` →
  injured warrior; `Civilian` → injured worker. (In Phase 4 warriors live off-grid in
  Koszary and don't spawn until Phase 5, so warrior on-grid death is only testable via the
  debug spawn sandbox — that is fine for verifying the hook.)
- `PopulationManager.RegisterInjured(role)`: `usedPopulation--` (the slot is gone),
  `injuredCount++`, decrement the matching role counter, fire `OnPopulationChanged`. Do NOT
  touch `currentPopulation` (the injured are NOT free — Phase 4.1 returns them).
- Subscribe with a static role getter on `Unit` (e.g. `protected virtual WorkerRole
  DeathRole => WorkerRole.Worker;` overridden by `Warrior` → `Warrior`).

**Subtlety (de-risk):** a warrior assigned to Koszary has a `WorkerSlots.assignedWorkers`
entry but is NOT a live `Unit` until Phase 5. In Phase 4 the death hook fires for
debug-spawned Units only, and the Koszary counter is separate from live-unit deaths. The
plan documents that full death↔Koszary-counter reconciliation (a recruited warrior who
later dies on a raid) is **Phase 5 territory** — Phase 4 only ships the hook + counters
independently, verified via the debug sandbox. This avoids over-coupling Phase 4 to a raid
system that doesn't exist yet.

## Unity 6 API notes

- `AddComponent<T>()` in `Building.Initialize` is the established runtime-attach pattern
  (Health, ProductionBuilding) — unchanged in Unity 6.
- `FindObjectsOfType<Building>()` (used in `RemoveBuilding`) is deprecated-named in Unity 6
  in favor of `FindObjectsByType<Building>(FindObjectsSortMode.None)`, but the existing code
  uses `FindObjectsOfType` and still compiles. **Match the existing call style** in new code
  to avoid mixed conventions; do not refactor the existing call (out of scope).
- `UnityEngine.UI.Button.interactable` / `onClick.AddListener` — standard uGUI, unchanged.
  `using UnityEngine.UI;` + `using TMPro;` as in existing UI scripts.
- Legacy `Input.GetMouseButtonDown(0/1)` works (project uses legacy Input throughout:
  `BuildingSystem`, `GameManager`, `DebugSpawnInput`). Use it in `BuildingSelector`.
- Static events (`event Action<WorkerRole> OnUnitDied`) + symmetric `+=`/`-=` in
  `OnEnable`/`OnDisable` — the project's established no-leak pattern (see `Unit` ↔
  `GridManager.OnGridChanged`).
- `enum WorkerRole { Worker, Warrior }` — new tiny enum (its own file). Used by
  `WorkerSlots`, `PopulationManager`, and the death hook.

## Scene authoring is human-only (constraint)

The agent does NOT touch `Assets/Scenes/GameScene.unity` / `Assets/GameScene.unity` and does
NOT hand-edit `.asset` YAML. All GameObject creation + `SerializeField` wiring (the
assignment panel Canvas + buttons + labels, the roles-population HUD text, attaching
`BuildingSelector` to a scene object, adding the Koszary build-menu button, assigning the
Koszary asset into `availableBuildings`, and backfilling `maxWorkers` on existing assets) is
human work per the manual checklist. All new C# exposes null-safe `SerializeField`s.

## .meta files

New `.cs` ship with a 2-line `.meta` (`fileFormatVersion: 2` + fresh 32-hex `guid:`),
matching `GameClock.cs.meta` / `BuildingData.cs.meta`. If Unity regenerates GUIDs on first
import that is harmless for fresh files (no existing references).

## Risks / mitigations

- **Economy regression (highest risk)** — the rework touches `ProductionBuilding` +
  `PopulationManager`, both load-bearing. Mitigations:
  - Introduce `WorkerSlots` + `WorkerRole` + `BuildingData.maxWorkers` FIRST (additive, no
    behavior change), then flip `ProductionBuilding` to read it in one coherent edit,
    keeping Drought + night guards byte-identical.
  - `maxWorkers` defaults from `workersRequired` so existing buildings stay sensible.
  - `PopulationManager` changes are additive (new fields/methods); `UsePopulation`/
    `FreePopulation`/`AddMaxPopulation` math is untouched.
  - Order tasks: WorkerSlots+enum+BuildingData field → PopulationManager roles/injured →
    Building.Initialize seeding + BuildingSystem demolition free → ProductionBuilding flip →
    selection/panel → death hook. Economy stays runnable after each code task (production
    works once workers are assignable).
- **"Population drops when I place a building" confusion** — this was the auto-assign
  silently consuming pop. After D-01 placement no longer auto-consumes; pop only moves on
  explicit assign. The roles widget makes the free/assigned split explicit (D-03). The
  manual checklist verifies placing a building no longer drops free population.
- **Selection vs placement/removal click conflict** — `BuildingSelector` defers to
  `BuildingSystem.IsPlacing` (placement) and ignores right-click (removal). Verified the
  only idle case is left-click while `currentBuildingData == null` — safe to claim.
- **Koszary warrior is off-grid (D-04)** — no `Unit` spawned at recruit time; the warrior
  is a counter on `WorkerSlots`/`PopulationManager`. The death-hook↔counter reconciliation
  for raided warriors is Phase 5 — documented, not built here.
- **Mojibake** — all new files UTF-8; `HUDController.cs` (Win-1250) untouched; roles widget
  is a separate component (D-03). Polish log strings written UTF-8.
- **Cannot compile/play-test** — code mirrors proven patterns (Health attach, DayNightDisplay
  HUD, static-event hooks) 1:1; human play-tests via the manual checklist; no human-verify
  checkpoint marked passed here.

## Open questions for the user (non-blocking — defaults chosen)

1. **Recruit resource cost** — Phase 4 defaults recruit cost to `1 population + 0 resources`
   (free) with optional `recruitWoodCost`/`recruitStoneCost` SerializeFields. OK, or want a
   non-zero default (e.g. some wood) from the start?
2. **Production scaling formula** — chose `interval / workers` (linear speed-up). Acceptable
   as the placeholder, or prefer amount-scaling (`productionAmount * workers` per fixed
   interval)?
3. **Role granularity** — Phase 4 uses two roles only: Warrior + generic Worker
   ("Zbieracze/Pracownicy"). Fine, or per-resource roles (Drwale/Górnicy/…) in the HUD now?
   (Recommend: keep it to two for Phase 4.)
4. **Floating "Wojownicy: N" over Koszary** — Phase 4 guarantees the count in the panel;
   the world-space label over the building is optional polish. Want it in Phase 4 or defer?
