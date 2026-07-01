---
phase: 02-pathfinding
plan: 05
type: execute
wave: 3
depends_on: ["02-01", "02-02", "02-03", "02-04"]
files_modified:
  - .planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md
  - .planning/phases/02-pathfinding/02-VALIDATION.md
autonomous: true
requirements: [PATH-01, PATH-02, PATH-03, PATH-04]
requirements_addressed: [PATH-01, PATH-02, PATH-03, PATH-04]

must_haves:
  truths:
    - "A 4-criterion manual play-mode checklist maps PATH-01..04 to concrete in-editor steps"
    - "The 02-VALIDATION.md per-task verification map is fully populated (no TBD rows)"
  artifacts:
    - path: ".planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md"
      provides: "4 Criterion sections + Prep + Summary table mirroring 01-MANUAL-CHECKLIST.md"
      contains: "Criterion 1"
    - path: ".planning/phases/02-pathfinding/02-VALIDATION.md"
      provides: "Per-task verification map populated; nyquist_compliant flipped to true"
      contains: "nyquist_compliant: true"
  key_links:
    - from: "02-MANUAL-CHECKLIST.md criteria"
      to: "PATH-01..04 requirements"
      via: "goal-backward: ROADMAP 4 success criteria -> 4 checklist criteria -> per-task map"
      pattern: "PATH-0[1-4]"
---

<objective>
Author the verification deliverable for Phase 2: `02-MANUAL-CHECKLIST.md` (4-criterion play-mode checklist
mapping PATH-01..04 to concrete in-editor steps), and populate the per-task verification map in
`02-VALIDATION.md`. This mirrors Phase 1's `01-MANUAL-CHECKLIST.md` + the per-task map in `01-VALIDATION.md`.

Purpose: provide the human verifier (Plan 02-06) a precise, step-by-step play-mode script so PATH-01..04 can be
confirmed without ambiguity. This project has NO automated tests (confirmed Phase 1) — this checklist IS the
verification surface.
Output: two markdown files written/updated under `.planning/phases/02-pathfinding/`.

CRITICAL (Phase 1 BLOCKER-1 lesson, STATE.md Plan 01-06a): this plan does ONLY the autonomous markdown writes.
The human-verify checkpoint (where the user actually runs Unity) is a SEPARATE plan (02-06, autonomous: false).
Keeping them split avoids the BLOCKER-1 ambiguity Phase 1 hit. Do NOT add a human-action task here.
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/ROADMAP.md
@.planning/REQUIREMENTS.md
@.planning/phases/02-pathfinding/02-VALIDATION.md
@.planning/phases/02-pathfinding/02-RESEARCH.md

<interfaces>
<!-- Pattern source: Phase 1's checklist (READ it for structure to mirror). -->
@.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md
<!-- It has: Prep (one-time scene-attach), N Criterion sections (Goal/Steps/PASS/FAIL/Result line), -->
<!-- a Summary table mapping Criterion -> Requirements -> Result, and a "ready to commit" line. -->

<!-- The 4 PATH criteria + their manual steps + grep conditions are pre-specified in: -->
@.planning/phases/02-pathfinding/02-VALIDATION.md   (§"Manual-Only Verifications" table — 4 rows, one per PATH-0x)
<!-- and RESEARCH §"Validation Architecture → Phase Requirements -> Test Map" (lines 544-550). -->
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Write 02-MANUAL-CHECKLIST.md (4 criteria, mirrors Phase 1)</name>
  <files>.planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md</files>

  <read_first>
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md (structure to mirror — Prep section, Criterion blocks, Summary table)
    - .planning/phases/02-pathfinding/02-VALIDATION.md §"Manual-Only Verifications" (the 4 test instructions to expand into criteria)
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Validation Architecture" (lines 532-561) — the per-req manual + grep conditions
    - .planning/ROADMAP.md §"Phase 2: Pathfinding" (the 4 success criteria — verbatim source of truth)
  </read_first>

  <action>
Write `.planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md` (UTF-8, Polish chars correct) mirroring the
structure of `01-MANUAL-CHECKLIST.md`. Include:

HEADER: phase `02-pathfinding`, "For: /gsd:verify-work and human play-mode test", note "No automated tests —
Unity Editor Play mode is the only verification surface (CLAUDE.md Constraints + project convention)".

PREP (one-time, before first test):
1. Open Unity Editor, open `Assets/Scenes/GameScene.unity`.
2. Confirm `RaidButtonHandler` + `DebugSpawnInput` are attached to a GameObject (from Phase 1 prep). If not,
   Add Component each with defaults, Save scene. (Re-use Phase 1's prep wording.)
3. Save scene.

Then 4 Criterion sections (Goal / Steps / PASS / FAIL / `Result: [ ] PASS / [ ] FAIL  Notes:` line), one per PATH:

Criterion 1 — PATH-01: A* avoids buildings + no corner-cutting.
  Steps: Play → place Cytadela → place a building (e.g. Sawmill 2x2 at (10,10)) directly between a spawn edge
  and a target → click "Wywołaj raid" (enemies now target opposite edge per Plan 02-04) → observe an enemy
  visibly route AROUND the building, never through it. Corner test: place two 1x1 buildings touching at a
  corner (e.g. (12,12) and (13,13)) → confirm a unit does NOT slip diagonally through the (12,13)/(13,12) pinch.
  Grep aside: `Pathfinder.cs` exists, has `IsCellOccupied` in neighbor gen + the corner-cutting shoulder check.

Criterion 2 — PATH-02: re-path on grid change mid-move (no teleport).
  Steps: Play → place Cytadela → raid-spawn enemies (long opposite-edge paths) → while one is moving, place a
  building directly on its remaining path → confirm it RE-ROUTES smoothly (no snap/teleport) and continues.
  Then remove a building that was blocking → confirm the unit may take a shorter route. No Console errors.
  Grep aside: `GridManager` has `OnGridChanged`; `BuildingSystem` calls `RaiseGridChanged()` after
  `SetCellsOccupied` (place+remove); `Unit` subscribes in OnEnable / unsubscribes in OnDisable, stores `finalTarget`.

Criterion 3 — PATH-03: no-path → nearest-reachable + Polish warning, no hang.
  Steps: Play → fully surround a target cell with buildings (a ring around e.g. (25,25)) → move a unit toward
  it (hot-key spawn near it, or rely on a raid enemy targeting that area) → confirm the unit walks to the
  NEAREST reachable cell and STOPS, and Console shows the Polish warning
  `{Typ}: brak ścieżki do (25,25) — zatrzymano przy najbliższej dostępnej komórce`. No freeze, no exception.
  Edge: wall in the unit's OWN cell → it stops in place + warns. Confirm Polish chars render correctly (UTF-8).

Criterion 4 — PATH-04: 30+ units pathfinding @ FPS >= 30.
  Steps: Game view → enable Stats overlay (FPS readout). Temporarily raise `RaidButtonHandler.enemyCount` to
  30+ in the Inspector (or click "Wywołaj raid" multiple times) so 30+ enemies cross the map on opposite-edge
  paths. Place/remove a building to force a simultaneous 30-unit re-path. Confirm FPS stays >= 30 and the
  re-path is at most a one-frame blip. Grep aside: no `FindPath` call inside any `Update()` (only in
  MoveTo/ComputePath/HandleGridChanged).

SUMMARY table: Criterion | Requirements | Result (leave Result cells as `[ ]` — the human fills them in Plan
02-06). Add a "Phase 2 ready to commit: [ ] YES (all 4 PASS)" line, unchecked.

Note: Polish chars (ś, ż, ó, ł) must render correctly — write the file as UTF-8.
  </action>

  <verify>
    <automated>MISSING — this is a doc artifact. Grep-verifiable substitute: file `.planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md` exists; Grep `Criterion [1-4]` returns 4 matches; Grep `PATH-01` and `PATH-04` each return &gt;=1 match; Grep `brak ścieżki do` returns &gt;=1 match (PATH-03 expected log, correct Polish chars); Grep `Result: \[ \] PASS` returns 4 matches (unfilled — human fills in 02-06).</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `02-MANUAL-CHECKLIST.md` exists with exactly 4 `Criterion N:` sections, one mapped to each of PATH-01, PATH-02, PATH-03, PATH-04.
    - Grep-verifiable: contains a Prep section, a Summary table, and 4 unfilled `Result: [ ] PASS / [ ] FAIL` lines.
    - Grep-verifiable: contains the PATH-03 expected Polish warning text `brak ścieżki do` with correct UTF-8 chars.
    - Content check: Criterion 1 includes the corner-cutting sub-test; Criterion 2 includes both place AND remove re-path; Criterion 4 includes the Stats-panel FPS check with 30+ units.
  </acceptance_criteria>

  <done>
`02-MANUAL-CHECKLIST.md` exists, mirrors Phase 1's structure (Prep + 4 Criterion blocks + Summary), maps each
criterion to one PATH requirement with concrete play-mode steps, includes corner-cutting and re-path-on-remove
sub-tests, and leaves Result lines unfilled for the human verifier.
  </done>
</task>

<task type="auto" tdd="false">
  <name>Task 2: Populate 02-VALIDATION.md per-task verification map + flip nyquist_compliant</name>
  <files>.planning/phases/02-pathfinding/02-VALIDATION.md</files>

  <read_first>
    - .planning/phases/02-pathfinding/02-VALIDATION.md (full file — the TBD per-task map at L41-46, the sign-off checkboxes L72-78, the frontmatter L1-8)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md (if present — the populated per-task map format `| 01-XX / N.M |` to mirror)
    - All four Plan PLAN.md files (02-01..02-04) to enumerate their tasks for the map rows
  </read_first>

  <action>
Edit `.planning/phases/02-pathfinding/02-VALIDATION.md`:

EDIT 1 — replace the placeholder per-task map row (the single `| TBD by planner | ... |` row at L43) with one
row PER TASK across plans 02-01..02-06, using the `| 02-XX / N.M |` Task ID format. Columns:
`Task ID | Plan | Wave | Requirement | Test Type | Verification | File Exists | Status`. Rows to add:
  - 02-01 / 1.1 — Pathfinder.cs — Wave 1 — PATH-01, PATH-03 — grep+manual — "FindPath + corner-cutting + nearest-reachable present; routes around building in play-mode" — N/A (creates) — ⬜ pending
  - 02-02 / 2.1 — GridManager event — Wave 1 — PATH-02 — grep — "OnGridChanged + RaiseGridChanged present" — N/A — ⬜ pending
  - 02-03 / 3.1 — Unit path-following — Wave 2 — PATH-01,02,03,04 — grep+manual — "FindPath in ComputePath only (not Update); OnEnable/OnDisable subscribe; finalTarget re-path; Polish no-path warning; routes around building" — N/A — ⬜ pending
  - 02-04 / 4.1 — BuildingSystem emit — Wave 2 — PATH-02 — grep+manual — "3x RaiseGridChanged after SetCellsOccupied; mid-move re-path observed" — N/A — ⬜ pending
  - 02-04 / 4.2 — RaidButtonHandler opposite-edge — Wave 2 — PATH-01 — grep+manual — "GetOppositeEdgeCell present; enemies cross map around buildings" — N/A — ⬜ pending
  - 02-05 / 5.1 — 02-MANUAL-CHECKLIST.md — Wave 3 — PATH-01..04 — artifact — "4-criterion checklist authored" — yes (this file) — ⬜ pending
  - 02-05 / 5.2 — 02-VALIDATION.md map — Wave 3 — PATH-01..04 — artifact — "per-task map populated" — yes — ⬜ pending
  - 02-06 / 6.1 — human-verify checkpoint — Wave 4 — PATH-01..04 — manual — "user walks full checklist incl. 30+ unit FPS" — N/A — ⬜ pending

EDIT 2 — flip the frontmatter:
  `status: draft` → `status: ready`
  `nyquist_compliant: false` → `nyquist_compliant: true`   (planner has filled the map; verifier confirms in 02-06)
  `wave_0_complete: false` → `wave_0_complete: true`        (the checklist deliverable now exists)

EDIT 3 — tick the first sign-off checkbox(es) that are now satisfied by THIS plan:
  - "[ ] All tasks have manual verification steps ... OR grep-verifiable code conditions" → `[x]`
  - "[ ] Wave 0 produces 02-MANUAL-CHECKLIST.md ..." → `[x]`
  - "[ ] nyquist_compliant: true set in frontmatter once planner fills the verification map ..." → `[x]`
  Leave the remaining sign-off items (the ones requiring the actual human play-mode run) unchecked — those flip
  in Plan 02-06. Update the "Approval:" line to plain text: "planner-filled — awaiting /gsd:verify-work human
  play-mode confirmation (Plan 02-06)." (backtick-free, per Phase 1 Plan 01-06a edit-safety decision.)
  </action>

  <verify>
    <automated>MISSING — doc artifact. Grep-verifiable substitute: in 02-VALIDATION.md — Grep `nyquist_compliant: true` returns 1; Grep `02-0[1-6] /` (Task ID rows) returns &gt;=8 matches; Grep `TBD by planner` returns 0 matches (placeholder row replaced); Grep `wave_0_complete: true` returns 1.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: the placeholder `| TBD by planner |` row is gone (0 matches); ≥8 `02-0X / N.M` task rows present.
    - Grep-verifiable: frontmatter now has `nyquist_compliant: true`, `status: ready`, `wave_0_complete: true`.
    - Grep-verifiable: the three planner-satisfiable sign-off checkboxes are `[x]`; the human-run ones remain `[ ]`.
    - Content check: every row's Requirement column references a real PATH-0x ID; every row has a non-empty Verification description.
  </acceptance_criteria>

  <done>
`02-VALIDATION.md` per-task map is fully populated (no TBD), frontmatter flipped to ready/nyquist_compliant=true/
wave_0_complete=true, planner-satisfiable sign-off items ticked, human-run items left for Plan 02-06, Approval
line edit-safe and backtick-free.
  </done>
</task>

</tasks>

<verification>
- `02-MANUAL-CHECKLIST.md` exists with 4 criteria mapping PATH-01..04 + Prep + Summary.
- `02-VALIDATION.md` per-task map populated; frontmatter flipped; sign-off partially ticked.
- No code touched — pure documentation/verification artifacts.
</verification>

<success_criteria>
The verification deliverable (02-MANUAL-CHECKLIST.md) exists and the per-task map traces every Phase 2 task to
a PATH requirement and a verification method (grep and/or manual). The human verifier (Plan 02-06) has an
unambiguous script to walk.
</success_criteria>

<output>
After completion, create `.planning/phases/02-pathfinding/02-05-SUMMARY.md` documenting the 4 criteria authored,
the per-task map rows, and the frontmatter flips. (This is autonomous; Plan 02-06 is the human gate.)
</output>
