---
phase: 01-jednostki-refactor-event-frameworka
plan: 06b
type: execute
wave: 3
depends_on:
  - 06a
files_modified: []
autonomous: false
requirements:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
  - UNIT-05
  - EVT-01
  - EVT-02
requirements_addressed:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
  - UNIT-05
  - EVT-01
  - EVT-02
must_haves:
  truths:
    - "All 5 ROADMAP Phase 1 success criteria are observable in Unity Editor Play mode"
    - "User has walked through 01-MANUAL-CHECKLIST.md and confirmed PASS on all 5 criteria"
    - "Phase 1 is ready for atomic git commit per CLAUDE.md GSD Workflow Enforcement"
  artifacts: []
  key_links:
    - from: "Checkpoint task gate"
      to: "User play-mode confirmation"
      via: "User runs through 01-MANUAL-CHECKLIST.md and types 'approved' or describes failing criterion"
      pattern: "checkpoint:human-verify"
---

<objective>
Human-verify gate (BLOCKER-1 fix — this plan was split out from the original Plan 06 to keep the autonomous markdown writes in 06a separate from this blocking checkpoint). The user walks through `01-MANUAL-CHECKLIST.md` in Unity Editor Play mode and confirms all 5 ROADMAP Phase 1 success criteria PASS. This is the human verification gate before phase commit.

Purpose: Final visual confirmation that the implemented features behave as designed. Cannot be automated — Unity Play mode is the only verification surface (project convention).

Output: User approval signal ("approved") or failing-criterion description that triggers a fix-iteration loop.
</objective>

<execution_context>
- Depends on Plan 06a (01-MANUAL-CHECKLIST.md artifact must exist before user can walk it)
- Indirectly depends on Plans 04 + 05 (the features being verified)
- After this plan: phase can be committed (atomic commit per CLAUDE.md GSD Workflow Enforcement)
- This is the LEAF plan of Phase 1 — no plans depend on it
- **`autonomous: false`** — contains a single `checkpoint:human-verify` task
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md
@.planning/ROADMAP.md
</context>

<tasks>

<task type="checkpoint:human-verify" gate="blocking">
  <name>Task 6b.1: Human verification — walk through 01-MANUAL-CHECKLIST.md in Unity Play mode</name>
  <what-built>
    The complete Phase 1 implementation:
    - GridManager.Instance + unit occupancy methods (Plan 01)
    - BaseGameEvent + DroughtEvent + refactored GameEventSystem with facade (Plan 02 — UTF-8 encoded, Polish chars render correctly)
    - Unit / Civilian / Warrior / Enemy + UnitSpawner with runtime sprite gen (Plan 03)
    - ProductionBuilding typed IsActive&lt;DroughtEvent&gt;() (Plan 04 — UTF-8 normalized)
    - UnitSpawnerMenu (3 editor MenuItems) + RaidButtonHandler (clone with persistent-listener drop via UnityEvent reassignment — HIGH-2 fix) + DebugSpawnInput (hot-keys 1/2/3) (Plan 05)
    - 01-MANUAL-CHECKLIST.md verifier artifact (Plan 06a Task 6a.1)
    - 01-VALIDATION.md updated with per-task map (Plan 06a Task 6a.2)
  </what-built>
  <how-to-verify>
    Open `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` and walk through ALL 5 criteria. The checklist contains exact steps for each. Total expected time: ~10-15 minutes including the 120s Susza wait for Criterion 4.

    Key things to confirm (the checklist has full detail):

    1. **Prep done:** RaidButtonHandler + DebugSpawnInput attached to a GameObject in GameScene via Inspector, scene saved.
    2. **Criterion 1 (Spawn — UNIT-01/02/03):** Editor menu spawns gray/blue/red squares; Warrior inspector shows maxHP=50 vs Civilian maxHP=10; runtime "Wywołaj raid" button appears and works; hot-keys 1/2/3 spawn at mouse. **CRITICAL anti-regression (HIGH-2):** clicking "Wywołaj raid" does NOT also trigger Susza (no `SUSZA rozpoczęta` log, no HUD timer panel, zboże continues incrementing).
    3. **Criterion 2 (Lerp — UNIT-04):** Spawned enemies smoothly glide at ~0.6s/cell; no teleport; mid-spawn does not break existing units.
    4. **Criterion 3 (Occupancy block — UNIT-05):** Spawn attempt over building cell logs Polish warning + no GO created.
    5. **Criterion 4 (Susza — EVT-02):** Click "Wywołaj suszę" → exact log content `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` with CORRECT Polish chars (`ę`, `ż`, `ą` visible, not `?` or `�` — MEDIUM-1 encoding improvement). HUD timer `SUSZA 02:00 (brak produkcji!)` counts down. Pole Zboża stops producing for 120s. `Susza zakończona!` appears (correct chars). Resumes. EVT-06: double-click → `Zdarzenie już aktywne!` warning (correct `ż`).
    6. **Criterion 5 (Strategy + grep — EVT-01):** Code shape confirmed in 4 files; `grep -rn "currentEventName ==" Assets/Scripts/` returns 0 matches.

    After walking all 5, fill in the PASS/FAIL boxes in `01-MANUAL-CHECKLIST.md` and the summary table at the bottom. If ANY criterion fails, describe it briefly and we'll fix it before committing the phase.
  </how-to-verify>
  <resume-signal>Type "approved" if all 5 criteria PASS, or describe the failing criterion(a) and we'll iterate (no commit until all green per CLAUDE.md "commit per phase atomically").</resume-signal>
</task>

</tasks>

<verification>
After this plan (and the checkpoint resolves with "approved"):
- All 5 ROADMAP Phase 1 success criteria observably PASS in Unity Editor Play mode
- Phase ready for atomic commit per CLAUDE.md
- Phase status transitions: planned → executed → verified → ready-to-commit

Suggested commit message after the checkpoint approval (covering ALL of Phase 1 — atomic per CLAUDE.md):
```
feat: phase 1 - units + event framework refactor

- Add GridManager.Instance + unit occupancy tracking (UNIT-05)
- Introduce BaseGameEvent Strategy framework + DroughtEvent (EVT-01)
- Refactor GameEventSystem with Dictionary<Type, BaseGameEvent> + legacy facade (UTF-8 encoding fix)
- Add Unit hierarchy (Civilian/Warrior/Enemy) with runtime sprite gen (UNIT-01..04)
- Replace string compare in ProductionBuilding with IsActive<DroughtEvent>() (EVT-01)
- Add editor MenuItems + runtime raid button (with persistent-listener fix) + debug hot-keys (UI for UNIT-01..05)
- Manual verification: all 5 ROADMAP success criteria PASS (EVT-02 regression-free)

Plans: 01-01 (GridManager), 01-02 (Event Strategy), 01-03 (Units), 01-04 (Production callsite), 01-05 (UI), 01-06a (Manual checklist + Validation map), 01-06b (Human verify)
```
</verification>

<success_criteria>
- Human checkpoint task completed with "approved" signal (or iterations resolved any failure)
- All 7 requirement IDs (UNIT-01..05, EVT-01, EVT-02) traceable from checklist criteria back to plan tasks back to source files
- Phase 1 ready for atomic git commit
</success_criteria>

<output>
After completion: Phase 1 fully verified, all 5 success criteria PASS, ready for atomic git commit. The 01-MANUAL-CHECKLIST.md artifact remains in `.planning/phases/01-jednostki-refactor-event-frameworka/` as the regression contract for future phases. Commit message and structure described above. NEXT phase: `/gsd:discuss-phase 2` (Pathfinding) or `/gsd:plan-phase 2` if decisions already locked.
</output>
</content>
</invoke>