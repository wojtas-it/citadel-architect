# Phase 10 — Plan 01 Summary: Day/Night Cycle

**Completed (code):** 2026-05-29
**Branch:** `feature/phase-10-day-night`
**Status:** Code + docs complete. Scene authoring + play-test are HUMAN follow-ups
(see `10-MANUAL-CHECKLIST.md`). No human-verify checkpoint marked passed.

## What shipped

| File | Type | Purpose |
|------|------|---------|
| `Assets/Scripts/Core/DayNightCycle.cs` (+ `.meta`) | new | Singleton manager: own timer, Day↔Night state machine, overlay fade, debug hotkey. |
| `Assets/Scripts/UI/DayNightDisplay.cs` (+ `.meta`) | new | HUD component: sun/moon icon + countdown, reads `DayNightCycle.Instance`. |
| `.planning/phases/10-day-night-cycle/10-RESEARCH.md` | new | Approach + Unity 6 API notes. |
| `.planning/phases/10-day-night-cycle/10-01-day-night-cycle-PLAN.md` | new | Tasks + acceptance. |
| `.planning/phases/10-day-night-cycle/10-MANUAL-CHECKLIST.md` | new | Human scene-setup + play-test steps. |

No existing files modified. `HUDController.cs` (Win-1250) untouched; `GameScene.unity`
untouched.

## Requirement coverage

- **DAYNIGHT-01** — `DayNightCycle` manager, own `Time.deltaTime` accumulator, auto
  Day↔Night switch, `dayDuration=180`/`nightDuration=90` SerializeField (shortenable). ✓ code
- **DAYNIGHT-02** — code-driven fullscreen night overlay alpha (`MoveTowards` toward
  `nightAlpha~0.4` over `fadeDuration~2.5s`) via injected `CanvasGroup`/`Image` ref. ✓ code
  (overlay GameObject authored by human).
- **DAYNIGHT-03** — `DayNightDisplay` HUD: sun/moon icon (sprite OR TMP glyph) +
  seconds countdown + optional "Dzień N". ✓ code (HUD GameObjects authored by human).
- **DAYNIGHT-04** — raid-agnostic: zero coupling to time-of-day; night purely visual,
  nothing pauses/sleeps (D-06). ✓ by design; real raid-in-night test deferred to Phase 5.

## Key decisions / deviations

- **Overlay folded into `DayNightCycle`, no separate `NightOverlay.cs`.** Per D-05 the
  form was planner's discretion; folding the ~15-line fade into the manager removes an
  extra human wiring point and inter-component dependency. The optional `NightOverlay.cs`
  was therefore NOT shipped.
- **Accepts BOTH `CanvasGroup` and `Image` overlay refs** (assign one). CanvasGroup is
  preferred (cleanest fullscreen fade). Whichever is assigned wins; neither → one-time
  warning, cycle still runs (graceful degradation, no null-ref).
- **HUD icon supports BOTH sprite-swap Image and TMP glyph** so the human picks the
  easiest authoring path; all icon refs optional, only countdown text expected.
- **Fade uses `Time.deltaTime` (scaled), not unscaled** — so the fade pauses with the
  game, uniform with the cycle pausing under `Time.timeScale=0`.
- **`SkipToNextPhase()` is public** — debug hotkey `N` calls it; also reusable by a
  future debug button.
- **`.meta` GUIDs generated fresh** (`033d9317…`, `854a47de…`) in the repo's 2-line
  format. New `.cs.meta` use LF where existing ones use CRLF — cosmetic only; Unity reads
  either and Git autocrlf normalizes. If Unity regenerates GUIDs on import it is harmless
  (fresh files, no inbound references).

## Cannot self-verify (no Unity/dotnet in env)

Code was not compiled or play-tested. It mirrors proven existing patterns 1:1
(`GameClock`, `ClockDisplay`, `EventTimerDisplay`, `GameManager`). Human play-test per
`10-MANUAL-CHECKLIST.md` Part B is the verification gate.

## Forward (NOT in Phase 10)

Phase 11 will read `DayNightCycle.Instance.IsNight` (ProductionBuilding pause) and
subscribe to `OnPhaseChanged` (units go home / sleep). API is in place; no Phase 10 code
consumes it yet.
