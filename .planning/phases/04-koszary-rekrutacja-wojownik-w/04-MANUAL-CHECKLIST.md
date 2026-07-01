# Phase 4 — Manual Checklist (Koszary + zarządzanie osadnikami)

**For:** the human (Piotr / Filip), in the Unity Editor.
**Branch:** `feature/phase-04-koszary-exec` (code from Plan 04-01 is committed there).
**Goal:** activate the Phase 4 code by authoring the scene/UI + the Koszary asset, then play-test
the 5 ROADMAP Phase 4 success criteria + the regression checks.

> The agent could NOT run Unity, could NOT edit `GameScene.unity` / `*.asset` YAML. Everything below
> is yours. New C# scripts expose null-safe `SerializeField`s — drag scene objects into them.

---

## PART A — Scene + asset setup (Unity Editor)

Open the project (let Unity import the new scripts: `WorkerRole`, `WorkerSlots`, `BuildingSelector`,
`BuildingPanelController`, `PopulationRolesDisplay`). Fresh `.cs.meta` GUIDs are fine.

| # | Step | Done |
|---|---|---|
| **A1** | **Backfill `maxWorkers` on existing producer `BuildingData` assets** in `Assets/Scripts/Buildings/Data/` (or wherever your assets live — search the Project for the BuildingData assets): set `maxWorkers = workersRequired` for each: **Pole Zboża / WheatField = 1, Tartak / Sawmill = 2, Kamieniołom / Quarry = 3, Zbieracze / Gatherers = 1, Dom / House = 0**. Save assets (Ctrl+S). ⚠️ **BEHAVIOR CHANGE (D-01):** after this, placed production buildings need MANUAL worker assignment to produce — they will NOT auto-produce on placement anymore. | ☐ |
| **A2** | **Create the Koszary `BuildingData` asset:** Project window → right-click → Create → **Citadel/Building Data**. Set: `buildingName = "Koszary"`, `isBarracks = true`, `maxWorkers = 5`, `gridSize = (2, 2)`, `woodCost ≈ 30`, `stoneCost ≈ 20`, `isProducer = false`, `canBeDestroyed = true`, `recruitWoodCost = 0`, `recruitStoneCost = 0`. Assign a placeholder `sprite` + `spriteScale` (copy values from Tartak). | ☐ |
| **A3** | Drag the Koszary asset into the scene `BuildingSystem` component's **`availableBuildings`** array. | ☐ |
| **A4** | **Add a "Koszary" build-menu button:** clone an existing build button in the build panel, relabel it "Koszary", set its `OnClick` to `BuildingSystem.SetBuildingType` with the string **`Koszary`** (exact spelling, matches `buildingName`). | ☐ |
| **A5** | **Attach `BuildingSelector`:** add the `BuildingSelector` component to a scene GameObject (e.g. the `BuildingSystem` object, or a new empty "Selection"). Drag the scene `BuildingSystem` into its **`Building System`** field. | ☐ |
| **A6** | **Author the assignment panel** under the HUD Canvas: a `BuildingPanel` GameObject (Image background) containing — **Title** TMP, **Slots** TMP (e.g. "Pracownicy: 0/2"), **Assign `+`** Button, **Unassign `−`** Button, **Recruit** Button (label "Rekrutuj wojownika"), **Recruit-cost** TMP. Set the **panel inactive by default**. Make sure the panel's Image has **Raycast Target ON** (so clicks hit buttons, and `BuildingSelector` ignores clicks over UI). | ☐ |
| **A7** | Add the **`BuildingPanelController`** component (to the panel or a HUD object) and drag every element into its matching SerializeField: `panelRoot`, `titleText`, `slotsText`, `assignButton`, `unassignButton`, `recruitButton`, `recruitCostText`. | ☐ |
| **A8** | **Author the roles HUD text:** make a **NEW** TMP near the existing Populacja text. ⚠️ **Do NOT edit the existing Populacja text object owned by `HUDController` (Windows-1250).** Add the **`PopulationRolesDisplay`** component and drag the NEW TMP into its **`rolesText`** field. | ☐ |
| **A9** | Save scene (Ctrl+S) + save project. | ☐ |

**Wiring coverage (every Plan 04-01 SerializeField):** `BuildingSelector.buildingSystem` (A5) ·
`BuildingPanelController.{panelRoot,titleText,slotsText,assignButton,unassignButton,recruitButton,recruitCostText}` (A7) ·
`PopulationRolesDisplay.rolesText` (A8). `WorkerSlots` is added at runtime by `Building.Initialize`
(no scene wiring needed).

---

## PART B — Play-test (5 ROADMAP criteria + regressions)

Enter Play mode after placing a Cytadela + at least one Dom (for population). Fill the Result cell
with **pass** or **fail + note**.

| # | Maps to | How to test | Result |
|---|---|---|---|
| **B1** | crit 1 / DEF-01 | Koszary appears in the build menu with cost; placing it drops a 2×2 footprint. | |
| **B2** | crit 2 / UI-06 / DEF-02 | Click a placed Koszary → panel opens showing "Wojownicy: 0/5", "Rekrutuj wojownika" button + cost ("Koszt: 1 osadnik" when costs are 0). | |
| **B3** | crit 3 / DEF-02 / DEF-03 | With ≥1 free settler (+ resources if costs set), click Rekrutuj → free pop drops (usedPopulation rises), "Wojownicy: N" rises in the panel AND the roles HUD, and **NO unit sprite appears on the grid**. | |
| **B4** | crit 4 | Recruit with no free pop (assign everyone elsewhere) or insufficient resources → Recruit button is disabled / clicking logs Polish "Brak…" and nothing is recruited. | |
| **B5** | crit 5 / DEF-03 | During peace the recruited warrior is NOT visible on the grid — only the counter increased. (Warrior sortie during a raid = Phase 5, out of scope.) | |
| **B6** | regression D-01 | Place a production building (e.g. Tartak) → free population does **NOT** drop on placement; it only drops when you press `+` in the panel. | |
| **B7** | regression D-02 | Select a production building, assign 0 → no production; assign 1 → produces at base rate; assign 2 → ~2× faster (watch the resource counter / Console logs). | |
| **B8** | regression Susza/noc/demolish | During Susza, Pole Zboża / Zbieracze still pause; at night (DayNightCycle) all production still pauses; demolishing a building returns its assigned workers to free pop (Wolni rises back). | |
| **B9** | D-06 / COMBAT-04 change | In the debug sandbox (hot-keys 1/2/3 via `DebugSpawnInput`) spawn a Civilian/Warrior next to an Enemy; when the defender dies → active population drops + "Ranni: N" rises in the roles HUD; the injured does **NOT** return to free pop; killing the **Enemy** changes population by nothing. | |
| **B10** | D-03 | Roles HUD shows "Wolni / Wojownicy / Pracownicy / Ranni"; numbers move correctly as you assign (Wolni→Pracownicy), recruit (Wolni→Wojownicy), unassign (back to Wolni), and demolish. | |

---

## Notes for the tester

- **maxWorkers backfill is a real behavior change (D-01):** existing producers no longer auto-staff.
  After placing one, click it and press `+` to assign workers — otherwise it sits idle (this is correct).
- **Balance knobs** (all SerializeField, tune freely — Phase 13 owns final balance):
  - `BuildingData.maxWorkers` — staff cap per building.
  - `BuildingData.recruitWoodCost` / `recruitStoneCost` — extra recruit cost beyond 1 population (default 0).
  - `BuildingData.productionInterval` — base production speed (scaled by `/ assignedWorkers`).
  - `Koszary.maxWorkers` — max warriors per Koszary.
- **Out of scope here (do not expect):** warriors leaving Koszary to fight a raid → **Phase 5**;
  healing injured back to the pool + Szpital → **Phase 4.1**; warrior-death ↔ Koszary-counter
  reconciliation → **Phase 5**. In Phase 4 the injured counter only goes UP.
- The recruited warrior is intentionally **off-grid** (just a counter) in Phase 4.

**Phase 4 is "done"** when B1–B10 all pass (or deviations are logged and accepted by the team).
