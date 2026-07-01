# Phase 10: Day/Night Cycle — Research

**Researched:** 2026-05-29
**Status:** Ready for planning
**Branch:** `feature/phase-10-day-night`

## Summary

Phase 10 adds a purely-visual time-of-day system: a `DayNightCycle` manager with its
own time accumulator, an auto-switching day↔night state machine, a smoothly fading
dark-blue fullscreen overlay, and a small HUD component (sun/moon icon + countdown).
No gameplay coupling — `IsNight` / `OnPhaseChanged` are designed for Phase 11 to
subscribe to later. The system pauses naturally under `Time.timeScale = 0`.

## Locked decisions recap (from 10-CONTEXT.md)

- **D-01** Night tint = dark-blue fullscreen UI `Image` (alpha ~0.4) with smooth fade
  in/out (~2-3s) at dusk/dawn. Alpha-max + fade duration as `SerializeField`.
- **D-02** Separate `DayNightDisplay` component (mirror of `ClockDisplay`) — sun/moon
  icon + seconds countdown. **Do NOT edit `HUDController.cs`** (Windows-1250 mojibake).
- **D-03** `DayNightCycle` has its OWN time accumulator (not synced to `GameClock`).
  Update-based (`t += Time.deltaTime`); pauses naturally at `Time.timeScale = 0`.
  Tracks a day counter ("Dzień 1/2/3…").
- **D-04** Debug hotkey (`KeyCode.N`) instantly skips day↔night; `dayDuration=180` /
  `nightDuration=90` are `SerializeField` (shortenable for fast testing).
- **D-05** `DayNightCycle.Instance` singleton + public `bool IsNight`, time-remaining,
  current phase, and `OnPhaseChanged` event/callback. State machine day↔night.
- **D-06** Raid-agnostic. Night is purely visual — no production pause, no unit sleep
  (that is Phase 11). Citadel always active.

## Chosen approach

### Manager: own-timer state machine (mirror `GameClock`)

`Assets/Scripts/Core/DayNightCycle.cs` — singleton, `Awake` guard identical to
`GameClock` / `GameManager` (`if (Instance == null) Instance = this; else
Destroy(gameObject);`).

- Two-state `enum Phase { Day, Night }`, starts at `Day`.
- `float phaseTimer` accumulates `Time.deltaTime` each `Update` while running.
- Current phase length = `dayDuration` (Day) or `nightDuration` (Night).
- When `phaseTimer >= phaseLength` → flip phase, reset timer, fire `OnPhaseChanged`.
  On a Night→Day flip, increment `dayNumber` (dawn = new day).
- Public read API for Phase 11:
  - `bool IsNight` (Phase == Night)
  - `Phase CurrentPhase`
  - `float TimeRemainingInPhase` (phaseLength - phaseTimer)
  - `int DayNumber` (starts at 1)
  - `event Action<Phase> OnPhaseChanged` (fires on every flip)

**Why own timer, not GameClock**: D-03 — the cycle must be independently configurable
(shortenable for tests, day≠night length) and decoupled from the session clock. Reusing
`GameClock.gameTime` would couple cycle length to wall-clock and complicate the debug
skip. Own accumulator is the same proven pattern with full control.

**Pause for free**: When `GameManager.Pause()` sets `Time.timeScale = 0`,
`Time.deltaTime` becomes 0, so `phaseTimer` stops advancing — no explicit pause hook
needed (same mechanism `GameClock` relies on). Consistent with the ESC pause in
`GameManager.cs`.

### Overlay: alpha driven by code, ref injected via SerializeField

Since the agent cannot author `GameScene.unity` (human-only per constraints), the
overlay is created by the human in the Editor and assigned to a `SerializeField`.
The C# only drives its alpha.

Decision: **drive the overlay inside `DayNightCycle`**. We accept EITHER a
`[SerializeField] CanvasGroup nightOverlayGroup` (preferred — cleanest fullscreen-fade
primitive, human leaves Image color fixed) OR a `[SerializeField] Image
nightOverlayImage` (fallback — fade its `color.a`). Whichever is assigned is used; if
neither is assigned, the manager logs a one-time warning and runs HUD-only (degrades
gracefully — never null-refs).

- `[SerializeField] float nightAlpha = 0.4f;` — target alpha at full night (D-01).
- `[SerializeField] float fadeDuration = 2.5f;` — dusk/dawn fade (~2-3s, D-01).
- Each frame, move current overlay alpha toward target (`nightAlpha` if Night else `0`)
  with `Mathf.MoveTowards(current, target, Time.deltaTime / fadeDuration)`. Using
  `Time.deltaTime` (not unscaled) so the fade ALSO pauses with the game — uniform with
  the cycle pausing under `Time.timeScale = 0`.
- MoveTowards (no overshoot) gives the smooth dusk/dawn transition requested in D-01.

Rationale for folding overlay control into the manager (vs a separate `NightOverlay.cs`):
the manager already knows the phase; folding the ~10-line fade into `Update` avoids an
extra wiring point for the human and an extra inter-component dependency. **Decision:
overlay logic lives in `DayNightCycle`; no separate `NightOverlay.cs` shipped** (keeps
human scene wiring minimal — one component, one overlay ref).

### HUD: separate `DayNightDisplay` (mirror `ClockDisplay`), dodges Win-1250

`Assets/Scripts/UI/DayNightDisplay.cs` — small MonoBehaviour, reads
`DayNightCycle.Instance` in `Update` and writes a `TextMeshProUGUI` countdown +
swaps a sun/moon visual. Deliberately mirrors `ClockDisplay.cs` and lives OUTSIDE
`HUDController.cs` (Windows-1250 — editing risks mojibake, per D-02).

Icon strategy — support BOTH so the human picks the easiest in-Editor:
- **Option A (Image + sprites)**: `[SerializeField] Image iconImage; [SerializeField]
  Sprite sunSprite; [SerializeField] Sprite moonSprite;` — swap sprite on phase.
- **Option B (TMP glyph)**: `[SerializeField] TextMeshProUGUI iconText;` — set to a sun
  glyph (day) or moon glyph (night). Simplest; no sprite asset needed.

All icon refs are optional; whichever the human assigns is used. The countdown text
field is the only "expected" ref. Countdown format: glyph + whole seconds remaining
(e.g. `"Slonce 132s"` / `"Ksiezyc 47s"` rendered with sun/moon glyph). Optionally show
`"Dzień N"` in a separate optional field.

Reads in `Update` (polling) — exactly like `ClockDisplay`/`EventTimerDisplay`; the icon
swap is done in `Update` comparing against the last-seen phase, so no `OnPhaseChanged`
subscription is needed in the HUD — keeps the component dependency-free and null-safe.

### Debug hotkey + shortenable durations (D-04)

- Legacy input (`Input.GetKeyDown(KeyCode.N)`), consistent with `DebugSpawnInput`'s
  legacy `Input` usage (project keys are on the legacy Input Manager).
- `[SerializeField] KeyCode skipPhaseKey = KeyCode.N;` — rebindable + discoverable.
- Exposes `public void SkipToNextPhase()` performing the flip immediately (also callable
  from a future debug button); the hotkey calls it.
- `dayDuration` / `nightDuration` are `SerializeField` (default 180 / 90), shortenable
  to e.g. 10s in the inspector for fast iteration — no recompile.

## Unity 6 API notes

- `UnityEngine.UI.Image` and `CanvasGroup` are standard uGUI; `.color` / `.alpha`
  unchanged in Unity 6. `using UnityEngine.UI;` required for `Image`.
- `TMPro.TextMeshProUGUI` unchanged; `using TMPro;` as in `ClockDisplay`.
- Legacy `Input.GetKeyDown` works in Unity 6 (existing `DebugSpawnInput`/`GameManager`
  use it, so Active Input Handling is "Both" or "Input Manager (Old)"). Safe.
- `Mathf.MoveTowards(current, target, maxDelta)` — clean fade primitive, no overshoot.
- `Time.deltaTime == 0` while `Time.timeScale == 0` — the pause-for-free mechanism.

## Scene authoring is human-only (constraint)

The agent does NOT touch `Assets/Scenes/GameScene.unity` or `Assets/GameScene.unity`
(hand-editing scene YAML forbidden; no Unity available). All GameObject creation +
`SerializeField` wiring (DayNightCycle GameObject, fullscreen overlay, HUD icon +
countdown TMP) is done by the human per `10-MANUAL-CHECKLIST.md`. The C# is written so
every scene ref is a clearly-named `SerializeField` with null-safe handling.

## .meta files

Unity `.cs.meta` files in this repo are 2 lines:
```
fileFormatVersion: 2
guid: <32 lowercase hex>
```
New scripts ship with a generated `.meta` using a fresh random GUID in this exact format
(matches `GameClock.cs.meta`, `ClockDisplay.cs.meta`). If Unity regenerates a different
GUID on first import that is harmless for fresh files (no existing references).

## Risks / mitigations

- **Null refs from un-wired SerializeField** → every scene ref is null-checked; manager
  logs one-time warnings and degrades (HUD-only / no overlay) rather than throwing.
- **Mojibake** → all new files written UTF-8; `HUDController.cs` untouched.
- **Cannot compile/play-test** → code mirrors proven existing patterns 1:1; human
  play-tests via the manual checklist. No human-verify checkpoint marked passed here.
