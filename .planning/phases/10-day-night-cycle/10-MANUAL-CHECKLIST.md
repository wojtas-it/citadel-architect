# Phase 10 — Manual Checklist (Day/Night Cycle)

**Branch:** `feature/phase-10-day-night`
**Why manual:** the agent cannot run Unity or edit `GameScene.unity` (scene YAML hand-edits
forbidden). All scene GameObjects + `SerializeField` wiring are authored by a human in the
Unity Editor; then the human play-tests the 5 ROADMAP success criteria. Leave the Result
cells blank until you actually do each step.

Scripts shipped (already committed on this branch):
- `Assets/Scripts/Core/DayNightCycle.cs` — manager (attach to a GameObject).
- `Assets/Scripts/UI/DayNightDisplay.cs` — HUD component (attach to a HUD GameObject).

> Note: open the project in Unity once so it imports the two new scripts. If Unity
> regenerates the `.cs.meta` GUIDs, that is harmless (fresh files, no existing references).
> Do all wiring in `Assets/Scenes/GameScene.unity` (the canonical build scene — NOT
> `Assets/GameScene.unity`).

---

## Part A — Scene setup (Unity Editor, human)

### A1. Create the DayNightCycle manager GameObject
| # | Step | Result |
|---|------|--------|
| A1.1 | In `GameScene.unity` Hierarchy, create an empty GameObject named `DayNightCycle` (right-click → Create Empty). | |
| A1.2 | Add Component → `Day Night Cycle` (the `DayNightCycle` script). | |
| A1.3 | In its inspector confirm `Day Duration = 180`, `Night Duration = 90`, `Is Running = true`, `Night Alpha = 0.4`, `Fade Duration = 2.5`, `Skip Phase Key = N`. | |
| A1.4 | (Testing convenience) Temporarily set `Day Duration = 10` and `Night Duration = 10` so a full cycle runs in ~20s. Restore to 180/90 after testing. | |

### A2. Create the fullscreen night overlay (DAYNIGHT-02)
| # | Step | Result |
|---|------|--------|
| A2.1 | Find the existing UI `Canvas` in the scene (the one holding the HUD). | |
| A2.2 | Under that Canvas (or a dedicated Canvas with a higher Sort Order if you want it above HUD — your call; above the game world but ideally below interactive HUD text), create a UI → Image named `NightOverlay`. | |
| A2.3 | Set its `RectTransform` anchors to stretch full-screen: anchor min (0,0), max (1,1), left/right/top/bottom = 0 (use the anchor preset "stretch-stretch" with Alt+click). | |
| A2.4 | Set the Image `Color` to a dark blue, e.g. RGB ≈ (20, 30, 70). Leave alpha as-is — the script controls alpha. | |
| A2.5 | On the `NightOverlay` Image, set `Raycast Target = OFF` (so it does not block HUD button clicks). | |
| A2.6 | **Preferred:** Add a `Canvas Group` component to `NightOverlay` (Add Component → Canvas Group). On `DayNightCycle`, drag `NightOverlay` into the `Night Overlay Group` field. **OR** (alternative) drag the `NightOverlay`'s Image component into the `Night Overlay Image` field instead. Assign only ONE. | |
| A2.7 | If `Canvas Group` is used, set its `Interactable = false` and `Blocks Raycasts = false`. | |

### A3. Create the HUD icon + countdown (DAYNIGHT-03) and wire DayNightDisplay
> Keep this OUT of `HUDController` — it is Windows-1250 encoded and must not be edited.
> Put the day/night HUD elements under the Canvas alongside the existing clock, then drive
> them with a `DayNightDisplay` component.

| # | Step | Result |
|---|------|--------|
| A3.1 | Under the HUD Canvas, create a UI → Text - TextMeshPro named `DayNightCountdown` (place it near the existing clock display). If prompted, import TMP Essentials. | |
| A3.2 | Pick the icon approach: **Option B (simplest, recommended)** — a TMP glyph. Create another TMP text named `DayNightIcon` (or reuse the countdown's own glyph prefix). **Option A** — a UI → Image named `DayNightIcon` plus two Sprites (sun/moon). | |
| A3.3 | Create an empty GameObject named `DayNightDisplay` under the Canvas (or attach the component to an existing HUD container) and Add Component → `Day Night Display`. | |
| A3.4 | Drag `DayNightCountdown` (TMP) into the `Countdown Text` field. | |
| A3.5 | **Option B:** drag `DayNightIcon` (TMP) into the `Icon Text` field. Confirm `Sun Glyph` / `Moon Glyph` fields hold the sun/moon characters (defaults are ☀ / ☾ — if your TMP font lacks them, type a glyph your font supports, or rely on the glyph already embedded in the countdown). | |
| A3.6 | **Option A (if chosen instead):** drag the `DayNightIcon` Image into `Icon Image`, and assign your sun Sprite to `Sun Sprite` and moon Sprite to `Moon Sprite`. | |
| A3.7 | (Optional) Create a TMP text `DayNumber`, drag it into `Day Number Text` to show "Dzień N". | |
| A3.8 | Ensure the TMP font used has the chosen glyphs / Polish characters (the project ships a TMP fallback "LiberationSans SDF - Fallback"); if ☀/☾ render as boxes, switch to Option A sprites or a different glyph. | |

### A4. Save
| # | Step | Result |
|---|------|--------|
| A4.1 | Save the scene (Ctrl+S) and save the project. | |

---

## Part B — Play-test (maps the 5 ROADMAP success criteria)

Run Play mode in the Unity Editor. (Use the shortened durations from A1.4 for fast iteration.)

| # | ROADMAP success criterion | How to test | Result |
|---|---------------------------|-------------|--------|
| B1 | **(1)** `DayNightCycle` manager exists with `dayDuration`/`nightDuration` SerializeField, configurable in inspector. | Select `DayNightCycle` in Hierarchy during Play; confirm the two duration fields are editable and the cycle uses them. | |
| B2 | **(2)** State auto-switches day→night→day respecting dt. | Watch the Console logs "Zmierzch — zapada noc…" and "Świt — Dzień N." appear automatically as the timer elapses; confirm it loops day→night→day. | |
| B3 | **(3)** Dark-blue overlay (alpha ~0.4) fades in at dusk and fades OUT at dawn. | Observe the screen darken smoothly (~2.5s) when night begins and lighten back when day begins. Overlay alpha should settle near 0.4 at night, 0 by day. | |
| B4 | **(4)** HUD shows a sun/moon icon + countdown (seconds) to the next phase. | Watch the HUD: countdown text decreases each second (e.g. "☾ 47s"); icon/glyph swaps sun↔moon at each phase change; (optional) "Dzień N" updates each dawn. | |
| B5 | **(5)** Raid can start in both phases (spawn ignores time-of-day). | Phase 10 has no raid yet (Phase 5). Verify only that day/night does NOT block anything: production keeps running at night, units are unaffected, no errors. Real raid-during-night test is deferred to Phase 5. | |
| B6 | **Debug hotkey** (D-04) instantly skips day↔night. | Press `N` during Play; confirm an immediate phase flip (log + overlay/HUD update) without waiting for the timer. | |
| B7 | **Shortened durations work** (D-04). | With Day/Night = 10s (A1.4), confirm a full day→night→day cycle completes in ~20s. Restore 180/90 after. | |
| B8 | **Pause respected** (D-03). | Press `ESC` (GameManager pause → `Time.timeScale=0`); confirm the countdown freezes and the overlay fade halts; press `ESC` again to resume and confirm it continues. | |

---

## Notes for the tester
- If you see the Console warning "DayNightCycle: brak przypisanego overlay'a nocy…",
  the overlay ref (A2.6) was not assigned — the cycle still runs, just without the tint.
- If the overlay blocks HUD clicks, recheck A2.5 (Raycast Target off) / A2.7 (Blocks Raycasts off).
- Restore `Day Duration = 180` / `Night Duration = 90` before final hand-in.
