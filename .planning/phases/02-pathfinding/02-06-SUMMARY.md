---
phase: 02-pathfinding
plan: 06
subsystem: testing
tags: [manual-verification, play-mode, unity, checkpoint, pathfinding]

requires:
  - phase: 02-05
    provides: 02-MANUAL-CHECKLIST.md verifier checklist
provides:
  - Human-verified PASS on all 4 Phase 2 ROADMAP success criteria (PATH-01..04)
  - One playtest-driven fix to PATH-03 warning visibility
affects: [phase-03-combat, phase-05-enemy-ai]

tech-stack:
  added: []
  patterns: [manual play-mode verification as phase gate]

key-files:
  created: []
  modified:
    - Assets/Scripts/Units/Unit.cs
    - .planning/phases/02-pathfinding/02-MANUAL-CHECKLIST.md

key-decisions:
  - "PATH-03 warning now fires on nearest-reachable fallback (path end != target), not only when fully boxed in"

patterns-established:
  - "Phase gate = user walks 02-MANUAL-CHECKLIST.md in Unity Editor Play mode, all 4 criteria PASS"

requirements-completed: [PATH-01, PATH-02, PATH-03, PATH-04]

duration: ~15min
completed: 2026-05-29
---

# Phase 2: Human-Verify Checkpoint Summary

**All 4 ROADMAP pathfinding criteria PASS in Unity Editor Play mode; one playtest fix made PATH-03's no-path warning visible in the common nearest-reachable case.**

## Performance

- **Duration:** ~15 min (interactive play-mode verification + 1 fix)
- **Completed:** 2026-05-29
- **Tasks:** 1 (checkpoint:human-verify)
- **Files modified:** 2

## Accomplishments
- User (Piotr/Filip) walked all 4 criteria in Unity Editor Play mode — all PASS
- Criterion 1: enemies route around buildings, no corner-cutting
- Criterion 2: re-path on building place AND remove, smooth (no teleport)
- Criterion 3: unit walks to nearest reachable cell when target surrounded, no hang
- Criterion 4: 30+ enemies cross map at FPS ≥ 30
- Found + fixed PATH-03 warning visibility during verification

## Task Commits

Verification was a checkpoint (no code task in the plan), but one fix was committed during it:

1. **Fix: PATH-03 nearest-reachable warning** - `b7472e7` (fix) — `Unit.ComputePath` warns when path end ≠ target

## Files Created/Modified
- `Assets/Scripts/Units/Unit.cs` - added partial-path (nearest-reachable) warning
- `.planning/.../02-MANUAL-CHECKLIST.md` - results recorded (all 4 PASS + notes)

## Decisions Made
- **PATH-03 warning scope:** originally fired only when a unit couldn't move at all (empty path). Now also fires when the actual target is unreachable but the unit can still get closer (path end ≠ target). This matches the PATH-03 spec ("loguje warning") in the common case the user tested.

## Deviations from Plan

### Fixes found during verification

**1. [Spec compliance — PATH-03] No-path warning not visible in nearest-reachable case**
- **Found during:** Criterion 3 play-mode test (unit stopped at wall correctly, but no Console warning appeared)
- **Issue:** `Unit.ComputePath` logged the Polish warning only on empty path (fully boxed in); when the unit could still approach the surrounded target, `Pathfinder` returned a non-empty path to the nearest reachable cell → no warning
- **Fix:** added a check — if `path[last] != target`, log `brak ścieżki do (x,y) — idę do najbliższej dostępnej komórki (...)`
- **Files modified:** Assets/Scripts/Units/Unit.cs
- **Committed in:** b7472e7

---

**Total deviations:** 1 (spec-compliance fix)
**Impact on plan:** Fix makes PATH-03's required warning observable in the common case; no scope creep (no AI/combat added — enemy targeting stays Phase 5).

## Issues Encountered
- None blocking. User noted enemies "wander" to random opposite-edge cells — this is the intended Phase 2 test-harness behavior (no AI); real Cytadela/defender targeting is Phase 5.

## User Setup Required
- One-time: `RaidButtonHandler` + `DebugSpawnInput` components on a HUD GameObject (carried over from Phase 1 prep; reused).

## Next Phase Readiness
- Phase 2 verified and ready to mark complete.
- Pathfinding (A*, re-path, nearest-reachable, 30+ units) all working — foundation ready for Phase 3 (Combat) and Phase 5 (Enemy AI, which adds Cytadela/defender targeting on top of this pathfinding).

---
*Phase: 02-pathfinding*
*Completed: 2026-05-29*
