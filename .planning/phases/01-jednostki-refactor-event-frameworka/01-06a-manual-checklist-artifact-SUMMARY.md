---
phase: 01-jednostki-refactor-event-frameworka
plan: 06a
subsystem: validation-artifacts
tags: [docs, validation, manual-testing, nyquist, brownfield]
dependency_graph:
  requires:
    - 01-04-production-callsite-typed (Wave 2 — sealed EVT-01)
    - 01-05-debug-spawn-ui (Wave 2 — UI triggers exist so Spawn criteria are observable)
  provides:
    - "01-MANUAL-CHECKLIST.md — verifier-facing 5-criterion checklist (1:1 ROADMAP success criteria)"
    - "01-VALIDATION.md — populated per-task map + flipped sign-off + nyquist_compliant=true"
  affects:
    - 01-06b-human-verify-checkpoint-PLAN.md (depends on this — human-verify gate now unblocked)
tech_stack:
  added: []
  patterns:
    - Goal-backward closure (Nyquist sampling): 5 ROADMAP success criteria → 5 Criterion sections in checklist → 15-row per-task verification map → 7 sign-off checkboxes
    - Per-criterion PASS/FAIL line format for verifier scannability
    - HIGH-2 anti-regression note embedded inline in Criterion 1 (raid button ≠ Susza)
    - MEDIUM-1 UTF-8 encoding-improvement note embedded inline in Criterion 4
key_files:
  created:
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md
  modified:
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md
decisions:
  - "Single autonomous markdown-write plan (split from original Plan 06 to remove BLOCKER-1 ambiguity around plan-level autonomous: false)"
  - "Polish for in-game UI strings (Wywołaj raid / Susza / Pole Zboża) + English for structural headings (Criterion 1: Spawn checks)"
  - "Each criterion ends with 'Result: [ ] PASS / [ ] FAIL Notes:' line so verifier ticks during play"
  - "Summary table at bottom of checklist makes per-criterion status scannable + final 'Phase 1 ready to commit' line"
  - "Per-task validation map uses '| 01-XX / N.M |' Task ID format — matches ROADMAP/STATE convention"
  - "Approval line stripped of backticks (Edit-tool match safety) — text: 'planner-filled — awaiting /gsd:verify-work human play-mode confirmation.'"
metrics:
  duration_minutes: 3.1
  completed: 2026-05-28T22:08:26Z
  tasks_completed: 2
  files_created: 1
  files_modified: 1
  commits: 2
---

# Phase 1 Plan 06a: Manual Checklist + Validation Map Artifacts Summary

**One-liner:** Wrote 5-criterion verifier checklist (`01-MANUAL-CHECKLIST.md`) mapping 1:1 to ROADMAP Phase 1 success criteria, plus populated `01-VALIDATION.md` per-task verification map (15 rows) and flipped all 7 sign-off checkboxes + `nyquist_compliant: true` — Wave 3 first artifact complete, human-verify gate (06b) unblocked.

## What Was Built

Two markdown deliverables, both fully autonomous (no human input during execution):

1. **`01-MANUAL-CHECKLIST.md`** (NEW, 177 lines, UTF-8) — verifier-facing checklist for `/gsd:verify-work` and human play-mode test:
   - **Prep section** — one-time scene-attach instructions (RaidButtonHandler + DebugSpawnInput on any GameObject in GameScene, save scene)
   - **5 Criterion sections** mapped 1:1 to ROADMAP Phase 1 success criteria:
     - Criterion 1: Spawn checks (UNIT-01/02/03) — 3 spawn paths (Editor menu, runtime raid button, hot-keys 1/2/3), each with explicit observation steps; embedded HIGH-2 anti-regression note (raid button must NOT trigger Susza)
     - Criterion 2: Smooth movement at 0.6s/cell (UNIT-04) — stopwatch test (~3.0s for 5 cells), smoothness check, no-teleport check, mid-move redirect test
     - Criterion 3: Grid occupancy block (UNIT-05) — hot-key spawn over Sawmill expected to log Polish warning + no spawn
     - Criterion 4: Susza regression-free (EVT-02) — full play-through with exact Polish log strings (UTF-8: `ę`, `ż`, `ą`, `ń`), 120s countdown, EVT-06 double-click guard; embedded MEDIUM-1 encoding-improvement note
     - Criterion 5: Strategy framework (EVT-01) — read-only verification: 4 file structures + 2 project-wide greps (`currentEventName ==` = 0, `IsActive<DroughtEvent>` ≥ 1)
   - Each criterion ends with `Result: [ ] PASS / [ ] FAIL Notes:` line
   - **Summary table** at bottom: 5 rows × {Criterion, Requirements, Result} + "Phase 1 ready to commit" YES/NO

2. **`01-VALIDATION.md`** (MODIFIED, +26/-12 lines) — 12 explicit edits in sequence:
   - **Frontmatter** (3 edits): `status: draft` → `ready-for-verify`, `nyquist_compliant: false` → `true` (HIGH-1 closure), `wave_0_complete: false` → `true`
   - **Per-Task Verification Map** (1 edit): 1 TBD placeholder row replaced with 15 concrete rows for every plan task ID (01-01/1.1 through 01-06b/6b.1), each row mapping Task ID → Plan → Wave → Requirement(s) → Test Type → Verification → File Exists → Status
   - **Sign-off block** (7 edits): all 7 `- [ ]` checkboxes flipped to `- [x]`
   - **Approval line** (1 edit): "pending — planner to fill per-task verification map, verifier to confirm via `/gsd:verify-work`." → "planner-filled — awaiting /gsd:verify-work human play-mode confirmation." (backtick-free for Edit-tool match safety)

## Architecture / Key Decisions

- **Goal-backward closure (Nyquist sampling)** — checklist is the WHAT-and-HOW for `/gsd:verify-work` and the human play-test in Plan 06b. Every ROADMAP success criterion gets a Criterion section + explicit observation steps + PASS/FAIL line. Per-task map then traces back: 7 requirements (UNIT-01..05, EVT-01..02) → 5 criteria → 15 task IDs → 5 plans.
- **One-time Inspector attach pattern** — the Prep section calls out `Add Component → search RaidButtonHandler / DebugSpawnInput → defaults → Save scene` as standard project workflow (NOT a scene YAML edit). This is the Unity-native way to attach runtime helpers to an existing scene without touching binary YAML.
- **Polish for in-game strings, English for structural headings** — Criterion N: ... (English), but the literal log strings the verifier needs to look for are quoted in UTF-8 Polish (`SUSZA rozpoczęta!`, `Susza zakończona!`, `Zdarzenie już aktywne!`, `Komórka (10,10) zajęta przez budynek`). Matches existing project convention (Cytadela/Susza/Pole Zboża in PL).
- **HIGH-2 anti-regression note inline in Criterion 1, not as separate "gotcha" section** — the verifier checking Criterion 1 (spawn checks) ALSO confirms in the same step that clicking "Wywołaj raid" does NOT trigger Susza log/timer/production-pause. Co-locating the check with the spawn observation makes it impossible to skip — a separate "Anti-regression" section could be missed.
- **MEDIUM-1 UTF-8 encoding-improvement note inline in Criterion 4** — clarifies that prior to Phase 1 Polish chars in source files were mangled (Windows-1250 → mojibake at runtime); the Phase 1 refactor saves UTF-8 → glyphs render correctly. Explicitly framed as IMPROVEMENT not REGRESSION per D-08.
- **Per-task map uses Task ID format `| 01-XX / N.M |`** — matches existing ROADMAP/STATE convention (e.g., 01-01 / 1.1 = Plan 01-01, Task 1.1). 15 rows cover every task across plans 01-01..01-06b. No TBD remains.
- **Backtick-free Approval line** — Edit tool can mis-tokenize markdown backticks; rewriting the line without inline `code` formatting prevents string-match failures on future re-runs.
- **All 7 sign-off checkboxes flipped together** — the gate to flipping `nyquist_compliant: true` was "all 7 are checkable", and after Plans 01-01..05 complete + checklist artifact exists, every condition holds.

## Deviations from Plan

None — plan executed exactly as written. Both tasks ran their explicit Edit blocks verbatim. All 12 Edits in Task 6a.2 matched their OLD_STRINGs on the first try (no debug Read needed). All acceptance criteria greps passed on first verification pass.

No Rule 1-4 deviations applied; no auth gates; no architectural surprises.

## Verification Evidence

**Task 6a.1 acceptance criteria (all passed via Grep):**
- `## Criterion [1-5]:` = 5 matches at lines 19, 50, 73, 95, 127 ✓
- `Wywołaj raid` = 4 matches (≥1 required) ✓
- `Wywołaj suszę` = 3 matches (≥1 required) ✓
- `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty` = 1 match ✓
- `Susza zakończona!` = 1 match ✓
- `Zdarzenie już aktywne!` = 1 match (EVT-06 guard) ✓
- `currentEventName ==` = 3 matches (the grep instructions inside Criterion 5 — only place this string SHOULD appear post-Phase-1) ✓
- `| Criterion | Requirements | Result |` (summary table header) = 1 match ✓

**Task 6a.2 acceptance criteria (all passed via Grep):**
- `^status: ready-for-verify` = 1 match ✓
- `^nyquist_compliant: true` = 1 match ✓
- `^wave_0_complete: true` = 1 match ✓
- `TBD by planner` = 0 matches (placeholder REMOVED) ✓
- All 15 task ID rows present (spot-verified: 01-01/1.1 @ L43, 01-02/2.3 @ L46, 01-03/3.1 @ L47, 01-04/4.1 @ L51, 01-05/5.2 @ L53, 01-06a/6a.1 @ L55, 01-06a/6a.2 @ L56, 01-06b/6b.1 @ L57) ✓
- `planner-filled — awaiting /gsd:verify-work` = 1 match ✓
- `^- [x]` (sign-off block) = 7 matches ✓

## Commits

- `c7fa907` — docs(01-06a): add 01-MANUAL-CHECKLIST.md — 5-criterion verifier checklist
- `2767059` — docs(01-06a): populate 01-VALIDATION.md per-task map + flip sign-off

## What's Next

**Plan 01-06b (human-verify-checkpoint)** — Wave 3 final, now UNBLOCKED. Non-autonomous checkpoint plan:
1. User loads `Assets/Scenes/GameScene.unity`
2. User follows Prep section of `01-MANUAL-CHECKLIST.md` (one-time attach RaidButtonHandler + DebugSpawnInput, save scene)
3. User presses Play and walks all 5 Criterion sections, ticking PASS/FAIL + writing notes
4. If all 5 PASS → Phase 1 ready to commit + closing summary
5. If any FAIL → return to plan with specific Criterion + observations

After 01-06b passes, Phase 1 closes. Next would be `/gsd:transition` → Phase 2 (Pathfinding).

## Self-Check: PASSED

**Files created:**
- FOUND: `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` (177 lines)

**Files modified:**
- FOUND: `.planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` (+26/-12)

**Commits in history:**
- FOUND: c7fa907 docs(01-06a): add 01-MANUAL-CHECKLIST.md — 5-criterion verifier checklist
- FOUND: 2767059 docs(01-06a): populate 01-VALIDATION.md per-task map + flip sign-off

**Acceptance criteria:** all greps for both tasks return expected counts on first pass.

**No stubs.** Both files are complete deliverables — no hardcoded empty values, no placeholder text remaining, no "coming soon". The `[ ]` PASS/FAIL boxes in the checklist are intentionally empty for the human verifier to tick during play-mode test (that's the artifact's purpose, not a stub).
