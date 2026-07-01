# Phase 4 — Plan 04-01 (CODE) — Summary

**Branch:** `feature/phase-04-koszary-exec`
**Executed:** 2026-05-29
**Scope:** ALL agent-doable code for Phase 4 (manual settler assignment + scaling, population
role breakdown + injured counter, Koszary recruit, building-click selection + assignment panel,
death → injured hook). Scene/UI authoring + the Koszary `.asset` + `maxWorkers` backfill are
HUMAN work (Plan 04-02 / `04-MANUAL-CHECKLIST.md`).

## What shipped (per task)

| Task | File(s) | What |
|---|---|---|
| T1 | `Buildings/WorkerRole.cs` (new), `Buildings/WorkerSlots.cs` (new), `Buildings/BuildingData.cs` | `enum WorkerRole { Worker, Warrior }`. `WorkerSlots` MonoBehaviour: `maxWorkers`/`assignedWorkers`/`role`, `CanAssign`/`CanUnassign`, `AssignOne`/`UnassignOne`/`ReleaseAll`, `Configure`, `OnSlotsChanged`. `BuildingData` gains `maxWorkers`, `isBarracks`, `recruitWoodCost`, `recruitStoneCost`. |
| T2 | `Core/PopulationManager.cs` | Additive `Warriors`/`Workers`/`Unassigned`/`Injured` read-only props + `RegisterAssigned`/`RegisterUnassigned`/`RegisterInjured`. Existing `UsePopulation`/`FreePopulation`/`AddMaxPopulation`/`RemoveMaxPopulation` math unchanged. |
| T3 | `Buildings/Building.cs`, `Buildings/BuildingSystem.cs` | `Building.Initialize` attaches `WorkerSlots` when `maxWorkers > 0` (mirrors Health attach). Demolition frees workers via `WorkerSlots.ReleaseAll()`. Added `public bool IsPlacing => currentBuildingData != null;`. |
| T4 | `Production/ProductionBuilding.cs` | Auto-assign removed. Production reads `WorkerSlots.assignedWorkers`; 0 workers = no production; `effectiveInterval = productionInterval / assignedWorkers`. Night + Drought guards preserved byte-identical. Dead `hasAssignedWorkers`/`AssignWorkers()` deleted. |
| T5 | `UI/BuildingSelector.cs` (new) | Left-click (not placing, not over UI) hit-tests building rectangles; raises static `OnBuildingSelected(Building)` / `OnSelectionCleared`. Defers to placement, ignores right-click. |
| T6 | `UI/BuildingPanelController.cs` (new) | Binds the selected building's `WorkerSlots`: +/- for production, "Rekrutuj wojownika" + cost for Koszary. Recruit pays `recruitWoodCost`/`recruitStoneCost`, calls `AssignOne(Warrior)`, spawns NO grid unit. `.interactable` from `CanAssign`/`CanUnassign` + affordability; Polish blocked-action logs. |
| T7 | `UI/PopulationRolesDisplay.cs` (new) | Separate HUD (mirrors `DayNightDisplay`): "Wolni / Wojownicy / Pracownicy / Ranni". Subscribes `OnPopulationChanged`. HUDController.cs untouched. |
| T8 | `Units/Unit.cs`, `Units/Warrior.cs`, `Core/PopulationManager.cs` | `Unit` static `event Action<WorkerRole> OnUnitDied` + `protected virtual WorkerRole DeathRole`. `Die()` raises it for non-Enemy before Destroy. `Warrior.DeathRole => Warrior`. `PopulationManager` subscribes in OnEnable / -= OnDisable. |
| T9 | this file | Summary. |

New `.cs` files each ship a 2-line `.cs.meta` (`fileFormatVersion: 2` + fresh GUID, CRLF, matching the project convention).

## Key decisions (from the recommended defaults — all tunable SerializeField for Phase 13)

1. **Recruit cost = 1 population slot + 0 resources** by default. `recruitWoodCost`/`recruitStoneCost` exist on `BuildingData`, default 0. Panel reads them from the selected Koszary's `BuildingData`.
2. **Production scaling = `productionInterval / assignedWorkers`** (linear speed-up; 0 workers = no production; `Mathf.Max(1, ...)` guards div-by-zero, though the `<= 0` early-return already covers it).
3. **Two roles in the HUD:** Wojownicy + Pracownicy (generic worker), plus Wolni (nieprzypisani) + total + Ranni.
4. **Death hook = `Unit.OnUnitDied(WorkerRole)` static event** (mirrors `GridManager.OnGridChanged`). `PopulationManager` subscribes → `RegisterInjured` increments Injured and drops active pop; does NOT return to the free pool (Phase 4.1 owns healing/return).
5. **Floating "Wojownicy: N" over Koszary deferred** — the panel always shows the count; the world-space label is optional polish (not built).

### Mechanism notes

- **WorkerSlots is the single manual-assignment primitive** for BOTH production and Koszary (uniform model). `assignedWorkers` is the source of truth. It calls `UsePopulation`/`FreePopulation` for the numeric pool and `RegisterAssigned`/`RegisterUnassigned` for the per-role display counters (kept separate so the proven Use/Free math is untouched).
- **Building-selection mechanism added** (`BuildingSelector`): left-click in the otherwise-idle non-placement case → rectangle hit-test (same as `RemoveBuilding`) → static selection events. `BuildingSystem.IsPlacing` is the only addition to `BuildingSystem` placement logic.
- **Recruit = assign-as-warrior, off-grid:** `BuildingPanelController.OnRecruitClicked` pays cost then `currentSlots.AssignOne()` with `role == Warrior`. No `Unit` is instantiated (warrior sortie is Phase 5).

## Preserved invariants (Phase 1/2/3)

- `Unit` Update loop (movement + combat), `OnGridChanged +=/-=`, `OnDestroy` unregister — untouched.
- `ProductionBuilding` night (`DayNightCycle.IsNight`) + Drought (`IsActive<DroughtEvent>` for `zboze`/`jagody`) guards — byte-identical.
- `PopulationManager.UsePopulation/FreePopulation/AddMaxPopulation/RemoveMaxPopulation` — math unchanged.
- `BuildingSystem` place (left-click) + remove (right-click) — unchanged except the demolition free path (now `ReleaseAll()`) and the one-line `IsPlacing` accessor.
- `HUDController.cs` (Windows-1250) — NOT edited; roles HUD is the separate `PopulationRolesDisplay`.

## Encoding handling (PopulationManager.cs)

`PopulationManager.cs` was **Windows-1250** (cp1250: `0xF3` ó, `0xEA` ę). A targeted Edit re-encoded the
whole file to UTF-8 and corrupted those bytes to U+FFFD. It was reverted (`git checkout`) and instead
**fully rewritten as UTF-8 with correctly-transcribed Polish** (`budynków`, `Zajęta`, `zginęła`,
`czekają`, `śmierć`), CRLF, no trailing newline. Verified 0 × U+FFFD post-edit and that all existing
Use/Free/AddMax method bodies are behavior-identical. `BuildingSystem.cs` already contained 10
pre-existing U+FFFD bytes in dead legacy switch code (untouched; count stayed 10 after edits).
All other edited files (`Building.cs`, `ProductionBuilding.cs`, `Unit.cs`, `Warrior.cs`) and all new
files are UTF-8.

## Deviations from the plan

- **None functional.** Minor additions to the BuildingPanelController beyond the literal plan text:
  - The panel shows/hides the +/- buttons vs the Recruit row based on `role` (Koszary hides +/-, production hides Recruit) for a cleaner UX. The plan said "show recruit row only when role == Warrior"; this extends the same idea to the production buttons.
  - `AssignOne` already logs the Polish blocked-action message, so the panel adds an extra explicit guard log only in the recruit path (cost vs population) per the plan's "log on blocked action".
- The death-hook subscription in `PopulationManager.OnEnable/OnDisable` was added in **T8** (not T2) so each commit compiles in order (`Unit.OnUnitDied` only exists after T8).

## CODE done vs HUMAN still-needed

**CODE done (this plan):** all 12 C# files + metas, atomic commits on `feature/phase-04-koszary-exec`.

**HUMAN still-needed (Plan 04-02 — see `04-MANUAL-CHECKLIST.md`):**
- Backfill `maxWorkers` on existing producer `BuildingData` assets (WheatField=1, Sawmill=2, Quarry=3, Gatherers=1, House=0).
- Create the **Koszary** `BuildingData` asset (`isBarracks=true`, `maxWorkers=5`, 2×2, costs, sprite) + add to `BuildingSystem.availableBuildings` + a **"Koszary" build-menu button** (`SetBuildingType("Koszary")`).
- Attach **`BuildingSelector`** to a scene object; wire its `buildingSystem`.
- Author the **assignment panel** Canvas (Title/Slots TMP, +/- buttons, Recruit button, cost TMP) + add `BuildingPanelController` and wire all SerializeFields; panel inactive by default; Image Raycast Target ON.
- Author the **roles HUD** TMP (NEW object, not HUDController) + add `PopulationRolesDisplay` and wire `rolesText`.
- Play-test B1–B10 (DEF-01/02/03, UI-06 + D-01/D-02/D-03/D-06 regressions).
