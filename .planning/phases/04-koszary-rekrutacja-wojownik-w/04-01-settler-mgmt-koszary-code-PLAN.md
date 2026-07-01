---
phase: 04-koszary-rekrutacja-wojownik-w
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  - Assets/Scripts/Buildings/WorkerRole.cs
  - Assets/Scripts/Buildings/WorkerSlots.cs
  - Assets/Scripts/Buildings/BuildingData.cs
  - Assets/Scripts/Buildings/Building.cs
  - Assets/Scripts/Buildings/BuildingSystem.cs
  - Assets/Scripts/Core/PopulationManager.cs
  - Assets/Scripts/Production/ProductionBuilding.cs
  - Assets/Scripts/Units/Unit.cs
  - Assets/Scripts/Units/Warrior.cs
  - Assets/Scripts/UI/BuildingSelector.cs
  - Assets/Scripts/UI/BuildingPanelController.cs
  - Assets/Scripts/UI/PopulationRolesDisplay.cs
autonomous: true
requirements: [DEF-01, DEF-02, DEF-03, UI-06, COMBAT-04]
requirements_addressed: [DEF-01, DEF-02, DEF-03, UI-06, COMBAT-04]

must_haves:
  truths:
    - "Production buildings NO LONGER auto-assign workers; player assigns 0..maxWorkers manually via WorkerSlots (D-01)"
    - "Production scales with assignedWorkers (0 = no production; effectiveInterval = productionInterval / assignedWorkers) and keeps the Drought + night pauses byte-identical (D-02)"
    - "BuildingData has maxWorkers + isBarracks (+ recruitWoodCost/recruitStoneCost) SerializeFields; WorkerSlots is attached in Building.Initialize when maxWorkers > 0 (mirror of the Health-attach pattern)"
    - "PopulationManager exposes Warriors/Workers/Unassigned/Injured read-only + RegisterAssigned/RegisterUnassigned/RegisterInjured; existing UsePopulation/FreePopulation/AddMaxPopulation math untouched (D-03/D-06)"
    - "Koszary recruitment = WorkerSlots.AssignOne with role==Warrior: consumes 1 free population (+ optional resources), increments the warrior counter, spawns NO grid unit (D-04)"
    - "Building-click selection EXISTS: left-click on a placed building (when not placing/removing) selects it and opens the assignment panel; clicking empty ground clears it (D-05 — new mechanism)"
    - "Assignment panel binds the selected WorkerSlots: +/- worker buttons (production) and Rekrutuj wojownika + cost (Koszary); buttons disabled when impossible + Polish log on blocked action (D-05/UI-06)"
    - "Population roles HUD is a SEPARATE component (PopulationRolesDisplay), NOT an edit to HUDController.cs (Win-1250) (D-03)"
    - "Unit.Die emits a static OnUnitDied(WorkerRole) for non-Enemy deaths; PopulationManager decrements active pop + increments Injured; injured do NOT return to the free pool in Phase 4 (D-06; changes COMBAT-04)"
    - "Demolishing a work building frees all its assigned workers (FreePopulation + role-counter cleanup); no leaked population"
    - "All Phase 1/2/3 invariants preserved: Unit movement+combat Update loop, OnGridChanged +=/-=, OnDestroy unregister; BuildingSystem place/remove behavior unchanged except a one-line IsPlacing accessor"
  artifacts:
    - path: "Assets/Scripts/Buildings/WorkerSlots.cs"
      provides: "Shared manual worker-assignment state for production AND Koszary"
      contains: "assignedWorkers"
      min_lines: 40
    - path: "Assets/Scripts/UI/BuildingSelector.cs"
      provides: "Click-to-select a placed building (the missing D-05 mechanism)"
      contains: "OnBuildingSelected"
      min_lines: 30
    - path: "Assets/Scripts/Production/ProductionBuilding.cs"
      provides: "Manual + scaled production reading WorkerSlots; auto-assign removed"
      contains: "assignedWorkers"
      min_lines: 50
  key_links:
    - from: "ProductionBuilding.Update"
      to: "WorkerSlots.assignedWorkers"
      via: "production gated + scaled by assigned workers (no auto-assign)"
      pattern: "assignedWorkers"
    - from: "WorkerSlots.AssignOne / UnassignOne"
      to: "PopulationManager.UsePopulation / FreePopulation"
      via: "manual assignment consumes/frees free population"
      pattern: "UsePopulation|FreePopulation"
    - from: "Building.Initialize"
      to: "WorkerSlots (AddComponent)"
      via: "seed maxWorkers + role from BuildingData when maxWorkers > 0"
      pattern: "AddComponent<WorkerSlots>|GetComponent<WorkerSlots>"
    - from: "Unit.Die"
      to: "PopulationManager.RegisterInjured"
      via: "static OnUnitDied(WorkerRole) hook for non-Enemy deaths"
      pattern: "OnUnitDied"
    - from: "BuildingSelector.Update"
      to: "BuildingSystem.IsPlacing"
      via: "defer selection while placing; reuse RemoveBuilding rectangle hit-test"
      pattern: "IsPlacing"
---

<objective>
Ship ALL the agent-doable code for Phase 4: rework `ProductionBuilding` from auto-assign to
**manual 0..maxWorkers with scaling** (D-01/D-02), extend `PopulationManager` with **role
breakdown + injured counter** (D-03/D-06), add **Koszary** as a `BuildingData`-driven work
building where recruit = assign-as-warrior (D-04/DEF-01..03), add the **missing
building-click selection + assignment panel** (D-05/UI-06), and wire the **death → injured
hook** deferred from Phase 3 (D-06; changes COMBAT-04).

Scene GameObjects, the assignment-panel Canvas + buttons, the roles HUD text, the Koszary
`.asset`, the build-menu button, and `maxWorkers` backfill on existing assets are HUMAN work
(see Plan 04-02 / `04-MANUAL-CHECKLIST.md`). This plan delivers code + meta + docs only.

PHASE 1/2/3 INVARIANTS THAT MUST SURVIVE (do NOT regress):
1. `Unit` Update loop (movement + combat), `OnGridChanged += / -=` symmetric, `OnDestroy` unregister.
2. `ProductionBuilding` Drought guard (`IsActive<DroughtEvent>()` for zboze/jagody) + night guard (`DayNightCycle.IsNight`).
3. `PopulationManager.UsePopulation/FreePopulation/AddMaxPopulation/RemoveMaxPopulation` math untouched.
4. `BuildingSystem` placement (left-click) + removal (right-click) behavior unchanged (only ADD a read-only `IsPlacing`).
5. `HUDController.cs` (Windows-1250) NOT edited — roles HUD is a separate component.
</objective>

<context>
@.planning/PROJECT.md
@.planning/phases/04-koszary-rekrutacja-wojownik-w/04-CONTEXT.md
@.planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md

<interfaces>
PopulationManager (existing — Assets/Scripts/Core/PopulationManager.cs):
  int currentPopulation; int usedPopulation; int maxPopulation;     // KEEP
  bool UsePopulation(int); void FreePopulation(int); bool HasFreePopulation(int);  // KEEP — used by WorkerSlots
  event Action OnPopulationChanged;                                 // KEEP — drives HUD + roles widget

BuildingData (existing — Assets/Scripts/Buildings/BuildingData.cs):
  int workersRequired; bool isProducer; string producedResource; int productionAmount;
  float productionInterval; bool canBeDestroyed; int maxHP;          // existing
  // ADD: int maxWorkers; bool isBarracks; int recruitWoodCost; int recruitStoneCost;

Building.Initialize(int x, int y, BuildingData data):  // attaches Health when maxHP>0 — ADD WorkerSlots attach when maxWorkers>0
ProductionBuilding (runtime AddComponent in BuildingSystem.PlaceBuilding) — fields copied from BuildingData.

Unit.Die() (Phase 3, Assets/Scripts/Units/Unit.cs L249-255): currently Destroy + Polish log, NO population hook.
ResourceManager.Instance.GetResourceAmount(string) / RemoveResource(string,int) — for recruit cost.
GridManager.Instance.ScreenToGrid(Vector3) — for selection hit-test (same as RemoveBuilding).
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: WorkerRole enum + WorkerSlots component + BuildingData fields (additive, no behavior change)</name>
  <files>Assets/Scripts/Buildings/WorkerRole.cs, Assets/Scripts/Buildings/WorkerSlots.cs, Assets/Scripts/Buildings/BuildingData.cs</files>
  <read_first>
    - Assets/Scripts/Buildings/BuildingData.cs (add fields near workersRequired)
    - Assets/Scripts/Core/PopulationManager.cs (UsePopulation/FreePopulation/HasFreePopulation to call)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §1, §4
  </read_first>
  <action>
- `WorkerRole.cs`: `public enum WorkerRole { Worker, Warrior }` (UTF-8, English identifier).
- `WorkerSlots.cs`: MonoBehaviour with `public int maxWorkers; public int assignedWorkers; public WorkerRole role;`
  - `public bool CanAssign => assignedWorkers < maxWorkers && PopulationManager.Instance.HasFreePopulation(1);`
  - `public bool CanUnassign => assignedWorkers > 0;`
  - `public bool AssignOne()`: if `!CanAssign` → Debug.Log Polish "Brak wolnej populacji lub brak slotów" + return false; else `UsePopulation(1)`, `assignedWorkers++`, `PopulationManager.Instance.RegisterAssigned(role)`, fire `OnSlotsChanged`, return true.
  - `public bool UnassignOne()`: if `!CanUnassign` return false; else `assignedWorkers--`, `FreePopulation(1)`, `PopulationManager.Instance.RegisterUnassigned(role)`, fire `OnSlotsChanged`, return true.
  - `public void ReleaseAll()`: free all assigned at once (for demolition) — `FreePopulation(assignedWorkers)` + N× `RegisterUnassigned(role)` (or a bulk variant), zero `assignedWorkers`, fire event.
  - `public event Action OnSlotsChanged;`
  - `void Configure(int max, WorkerRole r)` to seed from Building.Initialize.
- `BuildingData.cs`: ADD `public int maxWorkers = 0;`, `public bool isBarracks = false;`, `public int recruitWoodCost = 0;`, `public int recruitStoneCost = 0;` with Polish [Header]/[Tooltip] matching existing style. Do NOT remove `workersRequired` (used as the backfill source).
- Best-effort `.meta` (2-line) for the two new files.
  </action>
  <acceptance_criteria>
    - Grep: `WorkerSlots.cs` calls `UsePopulation` and `FreePopulation` and references `assignedWorkers` + `maxWorkers`.
    - Grep: `BuildingData.cs` declares `maxWorkers` and `isBarracks`.
    - No behavior change yet (nothing reads WorkerSlots until Task 3/4) — compiles standalone.
  </acceptance_criteria>
  <done>WorkerRole + WorkerSlots + BuildingData fields exist; WorkerSlots is the single manual-assignment primitive; existing population math is only CALLED, not changed.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 2: PopulationManager role breakdown + injured counter (additive)</name>
  <files>Assets/Scripts/Core/PopulationManager.cs</files>
  <read_first>
    - Assets/Scripts/Core/PopulationManager.cs (FULL — preserve UsePopulation/FreePopulation math)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §3, §6
  </read_first>
  <action>
Add (do NOT modify existing fields/methods):
- private counters: `int warriorsCount; int workersCount; int injuredCount;`
- read-only props: `public int Warriors => warriorsCount;` `public int Workers => workersCount;`
  `public int Unassigned => currentPopulation;` `public int Injured => injuredCount;`
- `public void RegisterAssigned(WorkerRole role)`: if Warrior `warriorsCount++` else `workersCount++`; `OnPopulationChanged?.Invoke()`.
- `public void RegisterUnassigned(WorkerRole role)`: decrement the matching counter (clamp >=0); `OnPopulationChanged?.Invoke()`.
- `public void RegisterInjured(WorkerRole role)` (D-06): `usedPopulation = Mathf.Max(0, usedPopulation - 1);` decrement the matching role counter (clamp >=0); `injuredCount++;` `OnPopulationChanged?.Invoke()`. Do NOT touch `currentPopulation` (injured are NOT free in Phase 4 — Phase 4.1 returns them). Polish Debug.Log e.g. "Osadnik ranny (ranni: {injuredCount})".
NOTE: role-counter bookkeeping is separate from the free/used arithmetic — `WorkerSlots` still calls `UsePopulation/FreePopulation` for the numeric pool; these Register* calls only maintain the per-role display counters.
  </action>
  <acceptance_criteria>
    - Grep: `PopulationManager.cs` exposes `Warriors`, `Workers`, `Injured`, `RegisterInjured`.
    - Grep: `UsePopulation`/`FreePopulation`/`AddMaxPopulation` bodies are byte-identical to before.
    - `RegisterInjured` does NOT increment `currentPopulation`.
  </acceptance_criteria>
  <done>Role + injured counters are additive read-only surface; existing population math untouched; OnPopulationChanged fires on every role/injured change.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 3: Seed WorkerSlots in Building.Initialize + free workers on demolition in BuildingSystem</name>
  <files>Assets/Scripts/Buildings/Building.cs, Assets/Scripts/Buildings/BuildingSystem.cs</files>
  <read_first>
    - Assets/Scripts/Buildings/Building.cs (Health-attach pattern L65-73 — mirror it)
    - Assets/Scripts/Buildings/BuildingSystem.cs (RemoveBuilding L263-317 — the FreePopulation(populationRequired) call to replace)
  </read_first>
  <action>
- `Building.Initialize`: after the Health block, add:
  `if (data.maxWorkers > 0) { WorkerSlots ws = GetComponent<WorkerSlots>() ?? gameObject.AddComponent<WorkerSlots>(); ws.Configure(data.maxWorkers, data.isBarracks ? WorkerRole.Warrior : WorkerRole.Worker); }`
- `BuildingSystem.RemoveBuilding`: REPLACE the `if (building.populationRequired > 0) FreePopulation(building.populationRequired);` block with: free via `WorkerSlots` if present — `var ws = building.GetComponent<WorkerSlots>(); if (ws != null) ws.ReleaseAll();` (this frees population AND cleans role counters). Keep the `populationProvided`/`RemoveMaxPopulation` (Houses) handling unchanged.
- Add the one-line accessor to `BuildingSystem` for Task 5: `public bool IsPlacing => currentBuildingData != null;` (place near the field; do NOT change any other logic).
  </action>
  <acceptance_criteria>
    - Grep: `Building.cs` attaches `WorkerSlots` when `data.maxWorkers > 0` and calls `Configure`.
    - Grep: `BuildingSystem.cs` demolition path calls `ReleaseAll()` (or frees via WorkerSlots) and has `public bool IsPlacing`.
    - Existing placement (PlaceBuilding) + Houses population handling unchanged.
  </acceptance_criteria>
  <done>WorkerSlots is seeded from BuildingData at placement; demolition frees all assigned workers + role counters; IsPlacing exposed for the selector.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 4: Rework ProductionBuilding — manual + scaled (remove auto-assign)</name>
  <files>Assets/Scripts/Production/ProductionBuilding.cs</files>
  <read_first>
    - Assets/Scripts/Production/ProductionBuilding.cs (FULL — auto-assign block L44-64 is what changes)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §2
  </read_first>
  <action>
In `Update()`:
- KEEP the night guard (`DayNightCycle.IsNight`) and the Drought guard (`IsActive<DroughtEvent>()` for zboze/jagody) BYTE-IDENTICAL.
- REPLACE the auto-assign block (`hasAssignedWorkers`/`UsePopulation`/`AssignWorkers`) with a WorkerSlots read:
  `WorkerSlots slots = GetComponent<WorkerSlots>();`
  `if (slots == null || slots.assignedWorkers <= 0) { productionTimer = 0f; return; }`  // D-02: 0 workers = no production
  `float effectiveInterval = productionInterval / Mathf.Max(1, slots.assignedWorkers);`  // D-02 scaling (placeholder)
  `productionTimer += Time.deltaTime;`
  `if (productionTimer >= effectiveInterval) { Produce(); productionTimer = 0f; }`
- Remove the now-dead `hasAssignedWorkers` field and `AssignWorkers()` method (no callers after this).
- Keep `StartProduction()`/`isProducing`/`Produce()` as-is.
  </action>
  <acceptance_criteria>
    - Grep: `ProductionBuilding.cs` references `WorkerSlots` + `assignedWorkers` and computes `effectiveInterval`.
    - Grep: NO `UsePopulation` / `hasAssignedWorkers` / `AssignWorkers` remain in `ProductionBuilding.cs`.
    - Grep: Drought (`IsActive<DroughtEvent>`) + night (`DayNightCycle.Instance.IsNight`) guards still present.
    - Manual: 0 workers → no production; +1 worker → produces at base rate; +2 → ~2× faster.
  </acceptance_criteria>
  <done>Production is manual + scaled by assigned workers; auto-assign gone; Drought + night pauses intact.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 5: Building-click selection (BuildingSelector) — the missing D-05 mechanism</name>
  <files>Assets/Scripts/UI/BuildingSelector.cs</files>
  <read_first>
    - Assets/Scripts/Buildings/BuildingSystem.cs (RemoveBuilding rectangle hit-test to reuse; IsPlacing from Task 3)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §5
  </read_first>
  <action>
New MonoBehaviour `BuildingSelector` (attach to a scene object — human, per checklist):
- `[SerializeField] BuildingSystem buildingSystem;` (null-safe).
- `public static event Action<Building> OnBuildingSelected;` `public static event Action OnSelectionCleared;`
- `void Update()`: on `Input.GetMouseButtonDown(0)`:
  - if `buildingSystem != null && buildingSystem.IsPlacing` → return (let placement win);
  - `Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);`
  - find the Building whose rectangle (`gridX..gridX+gridSize.x`, `gridY..gridY+gridSize.y`) contains `cell` (reuse the RemoveBuilding test via `FindObjectsOfType<Building>()`);
  - if found → `OnBuildingSelected?.Invoke(building)`; else → `OnSelectionCleared?.Invoke()`.
  - Do NOT handle right-click (removal stays with BuildingSystem).
- Guard against UI clicks: if `EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()` → return (so clicking the panel/build-menu doesn't reselect/clear). `using UnityEngine.EventSystems;`.
- Best-effort `.meta`.
  </action>
  <acceptance_criteria>
    - Grep: `BuildingSelector.cs` has `OnBuildingSelected`, reads `IsPlacing`, uses `GetMouseButtonDown(0)` + `ScreenToGrid`.
    - Grep: rectangle hit-test against `gridX`/`gridSize` present.
    - Manual: click a placed building → selected; click empty ground → cleared; placement/removal unaffected.
  </acceptance_criteria>
  <done>Clicking a placed building selects it (events fire); deferring to placement + ignoring right-click keeps existing build/remove intact.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 6: BuildingPanelController — assign +/- and Koszary recruit (UI-06 / D-05)</name>
  <files>Assets/Scripts/UI/BuildingPanelController.cs</files>
  <read_first>
    - Assets/Scripts/Buildings/WorkerSlots.cs (Assign/UnassignOne, CanAssign/CanUnassign, OnSlotsChanged)
    - Assets/Scripts/UI/BuildingSelector.cs (OnBuildingSelected/OnSelectionCleared)
    - Assets/Scripts/Core/ResourceManager.cs (GetResourceAmount/RemoveResource for recruit cost)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §5
  </read_first>
  <action>
New MonoBehaviour `BuildingPanelController` (panel GameObject + buttons are human-authored; this binds them):
- Null-safe `[SerializeField]`: `GameObject panelRoot;` `TextMeshProUGUI titleText;` `TextMeshProUGUI slotsText;` `Button assignButton;` `Button unassignButton;` `Button recruitButton;` `TextMeshProUGUI recruitCostText;` (`using UnityEngine.UI; using TMPro;`).
- Subscribe `BuildingSelector.OnBuildingSelected += Show;` / `OnSelectionCleared += Hide;` in OnEnable; `-=` in OnDisable.
- `Show(Building b)`: store `currentSlots = b.GetComponent<WorkerSlots>();`; if null → Hide (non-work building); else `panelRoot.SetActive(true)`, wire button onClick (RemoveAllListeners + AddListener) to `AssignOne`/`UnassignOne`/`Recruit`, set title, subscribe `currentSlots.OnSlotsChanged += Refresh`, call `Refresh()`. Show recruit row only when `role == Warrior` (Koszary).
- `Hide()`: unsubscribe `currentSlots.OnSlotsChanged`, `panelRoot.SetActive(false)`, clear `currentSlots`.
- `Refresh()`: set `slotsText` to "Pracownicy: a/max" (or "Wojownicy: a/max" when Warrior); set `assignButton.interactable = currentSlots.CanAssign`; `unassignButton.interactable = currentSlots.CanUnassign`; for Koszary set `recruitButton.interactable = CanAssign && CanAffordRecruit()` and `recruitCostText` to the cost.
- `Recruit()` (Koszary, UI-06/D-04): if `!CanAffordRecruit()` → Debug.Log Polish "Brak zasobów na rekrutację" + return; pay `recruitWoodCost`/`recruitStoneCost` (read from the building's BuildingData); call `currentSlots.AssignOne()` (which consumes 1 pop + bumps the warrior counter); NO grid unit spawned (D-04). Polish log "Zrekrutowano wojownika (Wojownicy: {a})".
- Button onClick handlers call the WorkerSlots methods then `Refresh()` (OnSlotsChanged also triggers Refresh — fine, idempotent).
- Best-effort `.meta`.
  </action>
  <acceptance_criteria>
    - Grep: `BuildingPanelController.cs` subscribes `BuildingSelector.OnBuildingSelected` and calls `AssignOne`/`UnassignOne`.
    - Grep: a `Recruit` path calls `AssignOne` with the Koszary slots and references `recruitWoodCost`/`recruitStoneCost` (or BuildingData recruit cost) and spawns NO unit.
    - Grep: buttons set `.interactable` from `CanAssign`/`CanUnassign`; Polish blocked-action logs present.
    - Manual (UI-06/DEF-02/DEF-03): select Koszary → Rekrutuj enabled when ≥1 free pop + resources → click → free pop drops, "Wojownicy: N" rises, no grid unit; disabled/log when no pop/resources.
  </acceptance_criteria>
  <done>Selecting a work building shows an assign panel; +/- moves population to/from the building; Koszary "Rekrutuj wojownika" assigns an off-grid warrior with cost + disabled/log feedback; no unit spawns.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 7: PopulationRolesDisplay — roles HUD widget (separate from HUDController) (D-03)</name>
  <files>Assets/Scripts/UI/PopulationRolesDisplay.cs</files>
  <read_first>
    - Assets/Scripts/UI/DayNightDisplay.cs (the separate-HUD-component pattern to mirror)
    - Assets/Scripts/UI/HUDController.cs (DO NOT EDIT — Windows-1250)
    - Assets/Scripts/Core/PopulationManager.cs (Warriors/Workers/Unassigned/Injured props from Task 2)
  </read_first>
  <action>
New MonoBehaviour `PopulationRolesDisplay` mirroring `DayNightDisplay` (UTF-8, null-safe):
- `[SerializeField] TextMeshProUGUI rolesText;` (`using TMPro;`).
- Subscribe `PopulationManager.Instance.OnPopulationChanged += Refresh` in Start (null-guard like ClockDisplay); `-=` in OnDestroy; call `Refresh()` once.
- `Refresh()`: if `rolesText == null` return; set text to e.g. `"Wolni: {Unassigned} / {maxPopulation}  |  Wojownicy: {Warriors}  |  Pracownicy: {Workers}  |  Ranni: {Injured}"` (Polish, UTF-8). Show "Ranni" segment always (0 is fine) — it is the Phase 4.1 forward-looking counter.
- Do NOT touch `HUDController.cs`.
- Best-effort `.meta`.
  </action>
  <acceptance_criteria>
    - Grep: `PopulationRolesDisplay.cs` reads `Warriors`/`Workers`/`Unassigned`/`Injured` and subscribes `OnPopulationChanged`.
    - Grep: `HUDController.cs` is NOT in this task's diff.
    - Manual (D-03): HUD shows free + total + Wojownicy/Pracownicy + Ranni; assigning a worker moves it Wolni→Pracownicy; recruiting moves it Wolni→Wojownicy; placing a building does NOT drop Wolni.
  </acceptance_criteria>
  <done>A separate roles HUD component shows the free/role/injured breakdown, updates on every population change, and never edits the Win-1250 HUDController.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 8: Death → injured hook in Unit.Die + Warrior death role (D-06 / changes COMBAT-04)</name>
  <files>Assets/Scripts/Units/Unit.cs, Assets/Scripts/Units/Warrior.cs</files>
  <read_first>
    - Assets/Scripts/Units/Unit.cs (Die L249-255, OnEnable/OnDisable static-event pattern L81-82)
    - Assets/Scripts/Core/PopulationManager.cs (RegisterInjured from Task 2)
    - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-RESEARCH.md §6
  </read_first>
  <action>
- `Unit.cs`:
  - Add `public static event Action<WorkerRole> OnUnitDied;` (uses `using System;` already present).
  - Add `protected virtual WorkerRole DeathRole => WorkerRole.Worker;` (Civilian uses default).
  - In `Die()` BEFORE `Destroy(gameObject)`: `if (!(this is Enemy)) OnUnitDied?.Invoke(DeathRole);` (Enemy deaths do not touch population). Keep the existing Polish "zginął" log + Destroy unchanged.
- `Warrior.cs`: override `protected override WorkerRole DeathRole => WorkerRole.Warrior;`.
- `PopulationManager.cs`: subscribe `Unit.OnUnitDied += RegisterInjured` in `OnEnable` (or Awake) and `-=` in `OnDisable`/OnDestroy (symmetric, no leak — mirror the Unit↔GridManager pattern). `RegisterInjured` was added in Task 2.
  NOTE: add `OnEnable/OnDisable` to PopulationManager if absent (it currently only has Awake) — keep the Awake singleton guard intact.
  </action>
  <acceptance_criteria>
    - Grep: `Unit.cs` declares `static event Action<WorkerRole> OnUnitDied` and invokes it in `Die()` only for non-Enemy.
    - Grep: `Warrior.cs` overrides `DeathRole => WorkerRole.Warrior`.
    - Grep: `PopulationManager.cs` subscribes `Unit.OnUnitDied += ` and `-= ` symmetrically.
    - Grep: existing `Die()` Polish `zginął` log + `Destroy(gameObject)` preserved; Enemy death does NOT invoke the hook.
    - Manual (COMBAT-04 change / D-06): debug-spawn a Civilian/Warrior, kill it → active population drops, "Ranni: N" rises, injured does NOT return to free pool (Phase 4.1); killing an Enemy does nothing to population.
  </acceptance_criteria>
  <done>Non-Enemy death raises OnUnitDied(role); PopulationManager decrements active pop + increments Injured; nobody dies permanently (Phase 4.1 will heal); Enemy deaths are population-neutral; no event leak.</done>
</task>

<task type="auto" tdd="false">
  <name>Task 9: Summary doc</name>
  <files>.planning/phases/04-koszary-rekrutacja-wojownik-w/04-01-SUMMARY.md</files>
  <action>
Write `04-01-SUMMARY.md`: what shipped (per task), the chosen scaling formula + recruit-cost
default, the WorkerSlots interface decision, the building-selection mechanism added, the
death-hook shape (static event + RegisterInjured), preserved invariants, and the HUMAN
follow-ups handed to Plan 04-02 (Koszary asset, maxWorkers backfill, panel/HUD scene wiring,
build-menu button). List any deviation from this plan.
  </action>
  <acceptance_criteria>
    - File exists and names every code file shipped + every human follow-up.
  </acceptance_criteria>
  <done>Summary captures decisions, invariants, and the handoff to the manual checklist.</done>
</task>

</tasks>

<verification>
- All files compile (manual Unity check — no test framework).
- ProductionBuilding: 0 workers = no production, scales with assigned, Drought + night guards intact, auto-assign gone.
- PopulationManager: role + injured counters additive; Use/Free math untouched; OnPopulationChanged fires.
- WorkerSlots seeded at placement; demolition frees all workers; recruit = assign-as-warrior, no grid unit.
- BuildingSelector selects a placed building without breaking place/remove; panel assigns +/- and recruits with feedback.
- Unit.Die raises OnUnitDied for non-Enemy; PopulationManager increments Injured; injured stay out of the free pool.
- HUDController.cs untouched; roles widget is a separate component.
</verification>

<success_criteria>
DEF-01 (Koszary as BuildingData), DEF-02 (recruit = 1 pop + resources, assigned not spawned),
DEF-03 ("Wojownicy: N" counter), UI-06 (recruit button in selection panel), COMBAT-04 changed
(death → injured, not permanent) — all observable in play-mode after the human completes the
scene wiring in Plan 04-02. ROADMAP Phase 4 criteria 1-5 mapped: 1→Koszary asset (human, T1
fields enable it), 2→panel recruit button (T5/T6), 3→recruit assigns off-grid warrior + counter
(T1/T6/T7), 4→disabled/log feedback (T6), 5→no grid spawn at recruit (T6, by design).
</success_criteria>

<output>
Create `.planning/phases/04-koszary-rekrutacja-wojownik-w/04-01-SUMMARY.md` (Task 9).
</output>
