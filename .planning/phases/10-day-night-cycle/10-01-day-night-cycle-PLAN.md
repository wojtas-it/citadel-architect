# Phase 10 — Plan 01: Day/Night Cycle (manager + overlay + HUD + debug)

**Created:** 2026-05-29
**Branch:** `feature/phase-10-day-night`
**Covers:** DAYNIGHT-01, DAYNIGHT-02, DAYNIGHT-03, DAYNIGHT-04
**Depends on:** `GameClock` / `GameManager` patterns (read-only references).

## Goal

Ship the C# for a purely-visual day/night cycle: a singleton manager with its own
timer + auto-switching state machine, a code-driven fullscreen night overlay fade, a
separate HUD display (sun/moon + countdown), and a debug skip hotkey + shortenable
durations. Scene GameObjects + `SerializeField` wiring are authored by a human in Unity
(see `10-MANUAL-CHECKLIST.md`); this plan delivers only code + meta + docs.

## Tasks

### T1 — `DayNightCycle.cs` manager (DAYNIGHT-01, partial DAYNIGHT-02/04)
`Assets/Scripts/Core/DayNightCycle.cs`, UTF-8, mirror `GameClock`/`GameManager`.
- Singleton `Instance` with `Awake` guard (`if (Instance == null) Instance = this; else
  Destroy(gameObject);`).
- `enum Phase { Day, Night }`; field `Phase currentPhase = Phase.Day`.
- `[SerializeField] float dayDuration = 180f;` `[SerializeField] float nightDuration =
  90f;` (configurable, shortenable — DAYNIGHT-01 / D-04).
- `float phaseTimer` accumulates `Time.deltaTime` in `Update` while running
  (`[SerializeField] bool isRunning = true;` mirroring `GameClock.isRunning`).
- Auto-switch: when `phaseTimer >= CurrentPhaseLength` → flip phase, carry remainder /
  reset timer, fire `OnPhaseChanged`; on Night→Day flip increment `dayNumber`
  (DAYNIGHT-01/02 — "stan zmienia się automatycznie ... z respektowaniem dt").
- Public API (DAYNIGHT-03 + Phase 11 forward): `bool IsNight`, `Phase CurrentPhase`,
  `float CurrentPhaseLength`, `float TimeRemainingInPhase`, `int DayNumber` (starts 1),
  `event Action<Phase> OnPhaseChanged`.
- Overlay drive (DAYNIGHT-02): `[SerializeField] CanvasGroup nightOverlayGroup;`
  `[SerializeField] Image nightOverlayImage;` (`using UnityEngine.UI;`),
  `[SerializeField] float nightAlpha = 0.4f;` `[SerializeField] float fadeDuration =
  2.5f;`. Each `Update`, `Mathf.MoveTowards` current overlay alpha toward target
  (`nightAlpha` if Night else 0) by `Time.deltaTime / fadeDuration`; apply to whichever
  ref is assigned; one-time warning if neither assigned (graceful, no null-ref).
- Debug (DAYNIGHT-04 testability / D-04): `[SerializeField] KeyCode skipPhaseKey =
  KeyCode.N;`; in `Update`, `if (Input.GetKeyDown(skipPhaseKey)) SkipToNextPhase();`.
  `public void SkipToNextPhase()` flips immediately + fires event (+ day increment if
  Night→Day).
- Polish in logs (e.g. "Świt — Dzień {n}", "Zmierzch — noc"); English identifiers.

**Acceptance**: matches `DayNightCycle` success criteria 1–3; `IsNight`/`OnPhaseChanged`
public; overlay alpha lerps to ~0.4 at night / 0 at day; debug key flips instantly;
durations editable in inspector; no production/unit coupling (DAYNIGHT-04 / D-06).

### T2 — `DayNightDisplay.cs` HUD component (DAYNIGHT-03)
`Assets/Scripts/UI/DayNightDisplay.cs`, UTF-8, mirror `ClockDisplay`. Do NOT touch
`HUDController.cs` (D-02).
- `[SerializeField] TextMeshProUGUI countdownText;` (`using TMPro;`).
- Optional icon refs: `[SerializeField] Image iconImage; [SerializeField] Sprite
  sunSprite; [SerializeField] Sprite moonSprite;` AND `[SerializeField] TextMeshProUGUI
  iconText;` with `[SerializeField] string sunGlyph` / `moonGlyph`. All optional.
- Optional `[SerializeField] TextMeshProUGUI dayNumberText;` ("Dzień N").
- `Update`: read `DayNightCycle.Instance` (null-guarded like `ClockDisplay`); set
  countdown to glyph + whole-seconds remaining; swap icon sprite/glyph on phase; set
  "Dzień N" if assigned.

**Acceptance**: `DayNightCycle` success criterion 4 — HUD shows sun/moon + countdown to
next phase; works with at least the countdown field alone; null-safe for unassigned refs.

### T3 — `.meta` files
Create `DayNightCycle.cs.meta` and `DayNightDisplay.cs.meta` in the 2-line repo format
(`fileFormatVersion: 2` + fresh `guid:`), matching `GameClock.cs.meta`. Note in summary
if Unity may regenerate.

### T4 — Manual checklist + summary docs
- `10-MANUAL-CHECKLIST.md` — Part A scene-setup (human authors GameObject + overlay +
  HUD refs in Unity), Part B play-test (5 ROADMAP criteria), Result cells blank.
- `10-01-day-night-cycle-SUMMARY.md` — what shipped, deviations, human follow-ups.

## Acceptance — mapped to the 5 ROADMAP success criteria (DEFINES DONE)

1. `DayNightCycle` manager with `dayDuration=180` / `nightDuration=90` SerializeField →
   **T1** (code; human attaches component per checklist).
2. State auto-switches day→night→day respecting dt → **T1**.
3. Dark-blue overlay (alpha ~0.4) fades out at dawn → **T1** (code-driven alpha; human
   creates the overlay Image).
4. HUD sun/moon icon + countdown to next phase → **T2** (code; human wires TMP/Image).
5. Raid can start in both phases (spawn ignores time) → **T1/D-06** raid-agnostic by
   design (no coupling); fully testable only once raid exists (Phase 5) — documented.

## Out of scope (per 10-CONTEXT deferred)
Production pause / unit sleep / go-home (Phase 11); real raid auto-spawn (Phase 5);
final cycle graphics — gradient, stars, real sprites (v2 GFX-04). Phase 10 night is
purely tint + HUD.
