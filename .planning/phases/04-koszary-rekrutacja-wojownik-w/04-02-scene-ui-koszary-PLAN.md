---
phase: 04-koszary-rekrutacja-wojownik-w
plan: 02
type: manual
wave: 2
depends_on: ["04-01"]
files_modified:
  - .planning/phases/04-koszary-rekrutacja-wojownik-w/04-MANUAL-CHECKLIST.md
autonomous: false
requirements: [DEF-01, DEF-02, DEF-03, UI-06]
requirements_addressed: [DEF-01, DEF-02, DEF-03, UI-06]
---

<objective>
HUMAN-only Unity Editor work that activates the Phase 4 code from Plan 04-01: create the
**Koszary** `BuildingData` asset + build-menu button, **backfill `maxWorkers`** on existing
producer assets, author the **assignment panel** Canvas + buttons + labels and wire
`BuildingPanelController`, author the **roles-population HUD text** and wire
`PopulationRolesDisplay`, and attach `BuildingSelector` to a scene object. Then play-test the
5 ROADMAP Phase 4 success criteria + the regression checks.

The agent cannot run Unity, cannot edit `GameScene.unity` / `Assets/GameScene.unity` (scene
YAML hand-edits forbidden), and does not hand-edit `.asset` YAML. This plan IS the manual
checklist authored as a doc; a human executes it. Mirrors the Phase 10 split (code shipped on
the branch; human does scene + play-test).
</objective>

<tasks>

<task type="manual" tdd="false">
  <name>Task 1: Author 04-MANUAL-CHECKLIST.md (scene setup + play-test for the human)</name>
  <files>.planning/phases/04-koszary-rekrutacja-wojownik-w/04-MANUAL-CHECKLIST.md</files>
  <action>
Write `04-MANUAL-CHECKLIST.md` with the structure below (mirror Phase 10's checklist: Part A
scene setup, Part B play-test, blank Result cells). Content sections (the agent writes the doc;
the HUMAN later fills Result cells and does the Unity work):

PART A — Scene + asset setup (Unity Editor):
- A1. Backfill `maxWorkers` on existing producer BuildingData assets in
  `Assets/Scripts/Buildings/Data/`: WheatField=1, Sawmill=2, Quarry=3, Gatherers=1, House=0.
  (= the old `workersRequired`.) Save assets. After this, those buildings need MANUAL workers
  to produce (the D-01 behavior change — call this out so the tester expects it).
- A2. Create the **Koszary** `BuildingData` asset (right-click → Create → Citadel/Building Data,
  OR use the optional editor helper if Plan 04-01 shipped one): `buildingName = "Koszary"`,
  `isBarracks = true`, `maxWorkers = 5`, `gridSize = 2×2`, `woodCost ≈ 30`, `stoneCost ≈ 20`,
  `isProducer = false`, `canBeDestroyed = true`, `recruitWoodCost = 0`, `recruitStoneCost = 0`,
  assign a placeholder sprite + `spriteScale` (copy from Tartak). Drag into
  `BuildingSystem.availableBuildings`.
- A3. Add a **"Koszary" build-menu button** in the build panel that calls
  `BuildingSystem.SetBuildingType("Koszary")` (clone an existing build button + relabel + set
  its OnClick to SetBuildingType with the "Koszary" string — same as other build buttons).
- A4. Attach **`BuildingSelector`** to a scene GameObject (e.g. the BuildingSystem object or a
  new "Selection" object); drag the scene `BuildingSystem` into its `Building System` field.
- A5. Author the **assignment panel** under the HUD Canvas: a `BuildingPanel` GameObject
  (Image background) containing: a Title TMP, a Slots TMP ("Pracownicy: 0/2"), an Assign `+`
  Button, an Unassign `−` Button, a Recruit Button ("Rekrutuj wojownika"), a Recruit-cost TMP.
  Set the panel inactive by default. Add `BuildingPanelController` (to the panel or a HUD
  object) and drag every element into its matching SerializeField (`panelRoot`, `titleText`,
  `slotsText`, `assignButton`, `unassignButton`, `recruitButton`, `recruitCostText`). Ensure
  the panel's Image has Raycast Target ON so clicks hit buttons, and that `BuildingSelector`
  ignores clicks over UI (it checks `IsPointerOverGameObject`).
- A6. Author the **roles HUD text**: a TMP near the existing Populacja text (do NOT touch the
  Win-1250 `HUDController` text object — make a NEW TMP). Add `PopulationRolesDisplay` and drag
  the TMP into its `rolesText` field.
- A7. Save scene (Ctrl+S) + save project. Open the project once so Unity imports the new scripts
  (regenerated `.cs.meta` GUIDs are harmless for fresh files).

PART B — Play-test (maps the 5 ROADMAP Phase 4 success criteria + regressions). Table with
"# | criterion | how to test | Result" rows:
- B1 (criterion 1, DEF-01): Koszary appears in the build menu with cost + 2×2 footprint; can be placed.
- B2 (criterion 2, UI-06/DEF-02): click a placed Koszary → panel shows "Rekrutuj wojownika" + cost (resources + 1 pop).
- B3 (criterion 3, DEF-02/DEF-03): Recruit with ≥1 free settler + enough resources → resources drop, free pop drops (usedPopulation rises), "Wojownicy: N" rises in panel + roles HUD, NO grid unit spawns.
- B4 (criterion 4): Recruit with no free pop or no resources → button disabled / Polish log "Brak…", nothing spawns.
- B5 (criterion 5, DEF-03): recruited warrior is NOT visible on the grid during peace (only the counter increases). (Raid sortie is Phase 5 — out of scope here.)
- B6 regression (D-01): place a production building → free population does NOT drop on placement (auto-assign gone); only drops when you assign via the panel.
- B7 regression (D-02): assign 0 workers → no production; assign 1 → produces; assign 2 → ~2× faster (watch the resource counter / logs).
- B8 regression: Drought still pauses Pole/Zbieracze; night (DayNightCycle) still pauses production; demolishing a building returns its assigned workers to free pop.
- B9 (D-06 / COMBAT-04 change): in the debug sandbox (hot-keys 1/2/3) spawn a Civilian/Warrior next to an Enemy; when the defender dies → active population drops + "Ranni: N" rises; the injured does NOT return to free pop; killing the Enemy changes nothing.
- B10 (D-03): roles HUD shows "Wolni / Wojownicy / Pracownicy / Ranni"; numbers move correctly as you assign/recruit/unassign/demolish.

Add a "Notes for the tester" section: the maxWorkers-backfill behavior change, where to find
balance knobs (BuildingData.maxWorkers, recruit costs, productionInterval), and that the
warrior sortie + warrior-death↔Koszary reconciliation are Phase 5.
  </action>
  <acceptance_criteria>
    - `04-MANUAL-CHECKLIST.md` exists with Part A (A1-A7) and Part B (B1-B10) tables, Result cells blank.
    - Every SerializeField from Plan 04-01's UI components is covered by a wiring step.
    - The maxWorkers backfill + Koszary asset + build-menu button are explicit steps.
  </acceptance_criteria>
  <done>A complete human runbook: build the Koszary asset + menu button, backfill maxWorkers, author + wire the panel and roles HUD, attach the selector, then play-test the 5 criteria + regressions.</done>
</task>

<task type="manual" tdd="false">
  <name>Task 2: Human executes the checklist + records results (HUMAN-VERIFY GATE)</name>
  <files>(Unity Editor — no repo files; the human checks off 04-MANUAL-CHECKLIST.md)</files>
  <action>
HUMAN: perform Part A in `GameScene.unity`, then run Play mode and execute Part B, filling the
Result cells. This is the human-verify checkpoint — do NOT mark Phase 4 done until B1-B10 pass
(or deviations are logged for the user to accept).
  </action>
  <acceptance_criteria>
    - All Part B rows have a Result (pass / fail+note).
    - DEF-01/02/03 + UI-06 demonstrably TRUE in play-mode; regressions B6-B8 pass; D-06 hook B9 works.
  </acceptance_criteria>
  <done>The human has play-tested Phase 4 and recorded outcomes; failures (if any) captured for follow-up.</done>
</task>

</tasks>

<verification>
Human-driven, in Unity Editor, via the checklist. No automated verification (no test framework;
agent cannot run Unity). Phase 4 is "done" when the 5 ROADMAP criteria + regressions pass.
</verification>

<success_criteria>
DEF-01 (Koszary in build menu, cost + gridSize), DEF-02 (Rekrutuj consumes 1 pop + resources,
assigned not spawned), DEF-03 ("Wojownicy: N" counter, warrior off-grid in peace), UI-06
(recruit button in the selection panel) — all verified in play-mode by the human. Plus the
D-01/D-02/D-03/D-06 regression + new-behavior checks.
</success_criteria>

<output>
`.planning/phases/04-koszary-rekrutacja-wojownik-w/04-MANUAL-CHECKLIST.md` (Task 1, agent-authored;
human fills Result cells in Task 2).
</output>
