---
phase: 01-jednostki-refactor-event-frameworka
plan: 06b
subsystem: testing
tags: [manual-verification, play-mode, unity, checkpoint]

requires:
  - phase: 01-06a
    provides: 01-MANUAL-CHECKLIST.md verifier checklist
provides:
  - Human-verified PASS on all 5 Phase 1 ROADMAP success criteria
  - Two playtest-driven fixes to unit movement (per-cell lerp duration + speed tune)
affects: [phase-02-pathfinding, phase-05-enemy-ai, phase-08-enemy-types]

tech-stack:
  added: []
  patterns: [manual play-mode verification as phase gate]

key-files:
  created: []
  modified:
    - Assets/Scripts/Units/Unit.cs
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md

key-decisions:
  - "Base unit speed tuned 0.6 → 1.2 s/cell after playtest (Phase 1 baseline; EnemyData.speed overrides per-type in Phase 8)"
  - "MoveTo duration must scale by cell distance (0.6s PER cell per D-01), not a fixed per-move duration"

patterns-established:
  - "Phase gate = user walks 01-MANUAL-CHECKLIST.md in Unity Editor Play mode, all 5 criteria PASS"

requirements-completed: [UNIT-01, UNIT-02, UNIT-03, UNIT-04, UNIT-05, EVT-01, EVT-02]

duration: ~25min
completed: 2026-05-29
---

# Phase 1: Human-Verify Checkpoint Summary

**All 5 ROADMAP success criteria PASS in Unity Editor Play mode; two playtest-driven movement fixes applied during verification.**

## Performance

- **Duration:** ~25 min (interactive play-mode verification + 2 fixes)
- **Completed:** 2026-05-29
- **Tasks:** 1 (checkpoint:human-verify)
- **Files modified:** 2

## Accomplishments
- User (Piotr/Filip) walked all 5 criteria in Unity Editor Play mode — all PASS
- Confirmed spawn paths (editor menu, raid button, hot-keys 1/2/3), colors (gray/blue/red), HP differentiation
- Confirmed HIGH-2 fix: raid button does NOT trigger Susza
- Confirmed Susza regression-free (button, 120s timer, production pause, EVT-06 double-click guard)
- Found + fixed a movement bug during verification (Criterion 2)

## Task Commits

Verification was a checkpoint (no code task in the plan), but two fixes were committed during it:

1. **Fix: MoveTo per-cell duration** - `f5c6515` (fix) — lerp duration now scales by cell distance
2. **Tune: base speed 0.6 → 1.2 s/cell** - `26b3b5a` (tune) — playtest balance

## Files Created/Modified
- `Assets/Scripts/Units/Unit.cs` - movement duration scaling + speed default
- `.planning/.../01-MANUAL-CHECKLIST.md` - results recorded (all 5 PASS + notes)

## Decisions Made
- **Speed 0.6 → 1.2 s/cell:** enemies felt too fast in playtest. This revises CONTEXT D-01's 0.6s default. It's the Phase 1 baseline only — Phase 8 `EnemyData.speed` will set per-type speeds (wolf fast, swordsman slow).
- **Per-cell duration:** original code lerped the whole journey in a fixed 0.6s (instant teleport for long moves). D-01 means 0.6s PER cell, so total = secondsPerCell × cellDistance.

## Deviations from Plan

### Fixes found during verification

**1. [Correctness — UNIT-04] MoveTo did not honor "0.6s per cell"**
- **Found during:** Criterion 2 play-mode test (enemies "just appeared" — moved too fast to see)
- **Issue:** `moveT += Time.deltaTime / secondsPerCell` completed the full multi-cell journey in 0.6s regardless of distance
- **Fix:** compute `moveDuration = secondsPerCell * cellDistance` in MoveTo; Update uses `moveT += Time.deltaTime / moveDuration`
- **Files modified:** Assets/Scripts/Units/Unit.cs
- **Verification:** user re-tested — enemies now glide visibly cell-by-cell
- **Committed in:** f5c6515

**2. [Balance — playtest] Base speed too fast**
- **Found during:** Criterion 2 re-test (movement correct but "dość szybko")
- **Fix:** `secondsPerCell` default 0.6f → 1.2f
- **Committed in:** 26b3b5a

---

**Total deviations:** 2 (1 correctness fix, 1 balance tune)
**Impact on plan:** Fix #1 was a real defect against UNIT-04 acceptance; necessary. Fix #2 is iterative balance (expected per project philosophy). No scope creep — no AI/types/ranged added (those stay Phase 5/8/9).

## Issues Encountered
- User initially opened the wrong scene (saw BuildingSystem `currentBuildingData NULL` errors) — resolved by opening correct GameScene; not a Phase 1 code issue.

## User Setup Required
- One-time: attach `RaidButtonHandler` + `DebugSpawnInput` components to a HUD GameObject in GameScene and save scene (documented in 01-MANUAL-CHECKLIST.md Prep section). Done by user during verification.

## Next Phase Readiness
- Phase 1 verified and ready to mark complete.
- Unit movement, event Strategy framework, spawn paths all working — foundation ready for Phase 2 (Pathfinding).
- Note for Phase 8: per-type speed will override the 1.2 s/cell base.

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Completed: 2026-05-29*
