---
phase: 02-pathfinding
plan: 06
type: execute
wave: 4
depends_on: ["02-05"]
files_modified:
  - .planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md
  - .planning/phases/02-pathfinding/02-VALIDATION.md
autonomous: false
requirements: [PATH-01, PATH-02, PATH-03, PATH-04]
requirements_addressed: [PATH-01, PATH-02, PATH-03, PATH-04]

must_haves:
  truths:
    - "A human runs the 4-criterion checklist in Unity play-mode and confirms PATH-01..04 all PASS"
    - "The 30+ unit FPS check (PATH-04) is observed on the Stats panel"
  artifacts:
    - path: ".planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md"
      provides: "Result lines filled PASS/FAIL by the human verifier + Summary table completed"
      contains: "PASS"
  key_links:
    - from: "human verifier"
      to: "PATH-01..04 observable behaviors in GameScene"
      via: "walking 02-MANUAL-CHECKLIST.md in Unity Editor play-mode"
      pattern: "PASS"
---

<objective>
The Phase 2 gate: the user runs the 4-criterion checklist (`02-MANUAL-CHECKLIST.md`, authored in Plan 02-05) in
the Unity Editor and confirms PATH-01..04 are all observable and correct. This is the human-verify checkpoint —
deliberately SEPARATE from the autonomous markdown writes (Plan 02-05), per the Phase 1 BLOCKER-1 lesson
(STATE.md Plan 01-06a/06b split). No code is written here; the human tests and records results.

Purpose: close Phase 2 with empirical confirmation that pathfinding works in-game (not just grep-verified).
Output: filled Result lines + completed Summary table in `02-MANUAL-CHECKLIST.md`, and the final human-run
sign-off items ticked in `02-VALIDATION.md`.
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md
@.planning/phases/02-pathfinding/02-VALIDATION.md
@.planning/ROADMAP.md
</context>

<tasks>

<task type="checkpoint:human-verify" gate="blocking">
  <name>Task 1: Human walks the Phase 2 manual checklist in Unity</name>

  <what-built>
Phase 2 pathfinding, fully wired across Plans 02-01..02-04:
  - `Pathfinder.cs` — 8-way A* (octile heuristic, integer costs), corner-cutting prevention (D-01),
    goal-cell exemption (D-07), nearest-reachable fallback (D-06). No PriorityQueue, no iso math.
  - `GridManager.OnGridChanged` static event + `RaiseGridChanged()` emitter.
  - `Unit.cs` — cell-by-cell path following (replaces Phase 1 straight-line lerp), sqrt(2) diagonal step
    duration, `finalTarget` re-path on `OnGridChanged` (no teleport), Polish no-path warning. Phase 1
    invariants preserved (Update-lerp, per-tick sorting, occupancy swap). No `FindPath` in `Update()`.
  - `BuildingSystem.cs` — `RaiseGridChanged()` after every `SetCellsOccupied` (place/remove/citadel).
  - `RaidButtonHandler.cs` — enemies retarget to a random OPPOSITE-edge cell (long cross-map paths).

All grep-verifiable conditions were confirmed during execution of Plans 02-01..02-04. This checkpoint
confirms the BEHAVIOR in play-mode.
  </what-built>

  <how-to-verify>
Open `.planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md` and walk all 4 criteria in the Unity Editor.
Summary of what to confirm (full steps are in the checklist):

1. Open Unity → open `Assets/Scenes/GameScene.unity` → confirm `RaidButtonHandler` + `DebugSpawnInput` are
   attached (Phase 1 prep) → Save scene → Press Play → place Cytadela.

2. CRITERION 1 (PATH-01): Place a building between an edge and the map → click "Wywołaj raid" → confirm an
   enemy routes AROUND the building, never through it. Place two buildings touching at a corner → confirm a
   unit does NOT slip diagonally through the pinch. → mark Result PASS/FAIL.

3. CRITERION 2 (PATH-02): Raid-spawn enemies on long opposite-edge paths → while one moves, place a building
   directly on its remaining path → confirm smooth re-route (NO teleport). Remove a blocking building → confirm
   the unit may shorten its route. → mark Result PASS/FAIL.

4. CRITERION 3 (PATH-03): Surround a target cell fully with buildings → send a unit toward it → confirm it
   stops at the nearest reachable cell and Console logs the Polish warning `... brak ścieżki do (x,y) —
   zatrzymano przy najbliższej dostępnej komórce` (correct Polish chars), with NO freeze and NO exception.
   → mark Result PASS/FAIL.

5. CRITERION 4 (PATH-04): Enable the Game-view Stats overlay (FPS). Raise `enemyCount` to 30+ (Inspector) or
   click "Wywołaj raid" repeatedly so 30+ enemies cross the map → place/remove a building to force a 30-unit
   simultaneous re-path → confirm FPS stays >= 30 and the re-path is at most a one-frame blip.
   → mark Result PASS/FAIL.

After the run: fill every `Result: [ ] PASS / [ ] FAIL` line + Notes, complete the Summary table, and tick
"Phase 2 ready to commit: [ ] YES" if all 4 PASS. Then tick the remaining (human-run) sign-off items in
`02-VALIDATION.md`. If any criterion FAILS, record the specific observation in Notes and return to the relevant
plan (02-01 for algorithm/corner-cutting, 02-03 for re-path/no-path, 02-04 for emit/test-harness) for a fix
before re-running.
  </how-to-verify>

  <resume-signal>
Type "approved" if all 4 criteria PASS (then this plan completes the checklist + validation sign-off), OR
describe the specific failing criterion + observation so the relevant plan can be revised.
  </resume-signal>
</task>

</tasks>

<verification>
- User has run all 4 criteria in Unity play-mode.
- `02-MANUAL-CHECKLIST.md` Result lines + Summary table filled.
- `02-VALIDATION.md` human-run sign-off items ticked.
- PATH-01..04 empirically confirmed (or specific failure routed back to the owning plan).
</verification>

<success_criteria>
All 4 PATH criteria PASS in play-mode (route-around-buildings + no corner-cutting, mid-move re-path on
place/remove without teleport, nearest-reachable + Polish warning on no-path, 30+ units @ FPS >= 30). Phase 2
is ready to transition. If any FAIL, the specific criterion + observation is recorded for targeted revision.
</success_criteria>

<output>
After the human confirms, create `.planning/phases/02-pathfinding/02-06-SUMMARY.md` recording the play-mode
results (which criteria PASS/FAIL, any notes), and note that Phase 2 is ready for `/gsd:transition` to Phase 3
(System Walki + HP Cytadeli). If any criterion FAILED, the SUMMARY records the gap and the owning plan.
</output>
