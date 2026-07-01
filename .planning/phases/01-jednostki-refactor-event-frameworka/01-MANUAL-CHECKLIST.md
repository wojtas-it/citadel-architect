# Phase 1 — Manual Verification Checklist

**Phase:** 01-jednostki-refactor-event-frameworka
**For:** `/gsd:verify-work` and human play-mode test
**Project convention:** No automated tests — Unity Editor Play mode is the only verification surface (per CLAUDE.md Constraints + STATE.md Notes).

## Prep (one-time, before first test)

1. Open Unity Editor with this project.
2. Open `Assets/Scenes/GameScene.unity`.
3. In Hierarchy, find any GameObject (e.g., `HUDController` or `GameManager`) — in Inspector click **Add Component** → search `RaidButtonHandler` → add it with defaults (`enemyCount=4`, `buttonOffset=(0,-60)`).
4. On the SAME or another GameObject, click **Add Component** → search `DebugSpawnInput` → add it with defaults (`Alpha1`/`Alpha2`/`Alpha3` for Civilian/Warrior/Enemy).
5. **Save scene** (`Ctrl+S`).

*(One-time scene-attach via Unity Inspector is standard project workflow — NOT a scene YAML edit.)*

---

## Criterion 1: Spawn checks (UNIT-01 / UNIT-02 / UNIT-03)

**Goal:** Civilian (gray), Warrior (blue), Enemy (red) can be spawned as visible GameObjects on the grid via at least one trigger path.

**Steps:**

1. Press **Play** in Unity Editor (Ctrl+P). Wait for scene to load — Console should be CLEAN (no compile errors, no NullReferenceExceptions).
2. Place the Cytadela building if the game starts in `PlacingCitadel` state (click a grid cell to place). After Cytadela placed, game enters `Playing`.
3. **Path A — Editor menu (camera-center spawn):** Top menu → `Tools > Citadel > Spawn Civilian at Mouse`. Observe:
   - GameLog (HUD bottom): `Wyspawnowano Cywil na (x,y)` (specific cell numbers)
   - On the grid (camera center area): a **gray 32px square** appears
   - In Hierarchy: new GameObject named `Civilian`
   - Select that GameObject in Hierarchy → Inspector shows: `Civilian` script, `Grid Position: gridX=x, gridY=y`, `Stats: maxHP=10, currentHP=10`
4. Repeat menu for `Warrior` → blue square, Inspector shows `Warrior` script with `maxHP=50, currentHP=50`.
5. Repeat menu for `Enemy` → red square, Inspector shows `Enemy` script with `maxHP=20, currentHP=20`.
6. **UNIT-02 check (Warrior HP > Civilian HP):** open inspector of the Warrior GO (`maxHP=50`), then inspector of the Civilian GO (`maxHP=10`). Confirm 50 > 10 visually.
7. **Path B — Runtime raid button:** Look at the in-game HUD (top-right area). Confirm TWO buttons stacked: top one labeled "Wywołaj suszę", below it (offset y=-60) one labeled "Wywołaj raid". Click "Wywołaj raid". Observe:
   - GameLog: `Wywołano raid: N/4 wrogów wyspawnowanych na krawędzi` (N is 0-4 depending on edge cells being free)
   - On the grid: 3-5 **red squares** appear on a random edge (top/bottom/left/right) of the 50×50 map
   - The red squares immediately start moving smoothly toward a random interior cell (this is UNIT-04 visual — covered by Criterion 2)
   - **NO Susza log appears.** The HUD timer panel "SUSZA mm:ss (brak produkcji!)" does NOT appear. ResourceManager `zboze` continues incrementing normally. (This is the HIGH-2 anti-regression check — clicking "Wywołaj raid" must NOT trigger StartDrought via the persistent listener carried over from the cloned button.)
8. **Path C — Hot-keys (mouse-precise):** Hover mouse over an empty grid cell. Press `1`. Observe gray square (Civilian) at that exact cell, GameLog `DebugSpawnInput: Cywil na (x,y)`. Press `2` over another cell → blue Warrior. Press `3` over another cell → red Enemy.

**PASS:** All three units exist as distinct colored squares; Warrior maxHP (50) > Civilian maxHP (10) verifiable in inspector; raid button creates the second HUD button and spawns enemies on edge; raid click does NOT trigger Susza.

**FAIL:** Any of: no GameObject created, console error on menu click, wrong color, Warrior maxHP not greater than Civilian's, raid button not appearing or not clickable, OR clicking raid button ALSO starts Susza (persistent-listener bug — HIGH-2 fix not applied).

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 2: Smooth movement at 0.6s/cell (UNIT-04)

**Goal:** `Unit.MoveTo(target)` produces a smooth linear lerp at 0.6 seconds per cell — NOT teleport, NOT grid-snap.

**Steps:**

1. Press Play (if not already in Play mode). Place Cytadela.
2. Press `1` to spawn a Civilian at the mouse cursor (e.g., cell (15,15)).
3. With the Civilian GameObject selected in Hierarchy, in Inspector confirm `gridX=15, gridY=15`.
4. In **Hierarchy** select the Civilian GameObject; in **Inspector**, manually click `Add Component` and add a temporary helper — OR — the simpler way: use the Console and a Debug.Log injection point. **Easiest path for this test:** open `Window > General > Console`, then while the Civilian is selected, **use the runtime raid button as a proxy** — clicking "Wywołaj raid" will spawn enemies that call `e.MoveTo(dest)` internally. Observe ANY of the spawned enemies (red squares) — they should move smoothly across the grid.
5. **Stopwatch test:** Pick one enemy that's moving from a known starting cell. Count the seconds it takes to cross approximately 5 cells. Expected: **~3.0 seconds** (5 cells × 0.6s = 3.0s).
6. **Smoothness check:** During motion, observe that the enemy is rendered at INTERPOLATED world positions (not snapping cell-to-cell). The motion should look continuous, like a slow glide.
7. **No teleport check:** No frame where the enemy's `transform.position` jumps from one cell-center to another instantly — visually impossible.
8. **Mid-move redirect (optional but recommended):** Mid-motion, click the "Wywołaj raid" button again. New enemies spawn AND start moving. Original enemies continue their previous motion uninterrupted (no teleport, no freeze).

**PASS:** Smooth gliding motion; ~0.6s per cell; no teleports; mid-spawn does not disrupt existing units.

**FAIL:** Any of: jumpy teleport-style motion, dramatically different timing (e.g., 0.1s/cell or 3s/cell), units freeze when new ones spawn.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 3: Grid occupancy block — units don't overlap buildings (UNIT-05)

**Goal:** Spawning or moving a unit onto a cell already occupied by a building is BLOCKED with a Polish warning log.

**Steps:**

1. Press Play. Place Cytadela (it's 3×3 — occupies cells around the placement point).
2. Build any other building (Sawmill is 2×2 — open the build menu, select Sawmill, place at e.g. (10,10)). Now cells (10,10), (10,11), (11,10), (11,11) are occupied.
3. **Hot-key spawn over building (positive test of UNIT-05 block):** Hover mouse over cell (10,10) (the Sawmill). Press `1` (Civilian spawn). Observe:
   - GameLog: `UnitSpawner: komórka (10,10) zajęta przez budynek — nie spawnowano`
   - NO new GameObject created in Hierarchy (no `Civilian` GO)
4. **Editor menu attempt over Cytadela (alternative path):** Center camera over a Cytadela cell. Run `Tools > Citadel > Spawn Civilian at Mouse`. Observe same warning + no spawn.
5. **MoveTo into building (covers UNIT-05 for movement path):** Spawn a Civilian on an empty cell (e.g., press `1` over (20,20)). The Civilian GO exists. Now use the Console to manually invoke MoveTo into a building cell. The simplest way is to wait for the raid button — enemies' MoveTo destination is RANDOM and may sometimes target a building cell. When this happens, observe the Console log: `Wróg: cel (x,y) zajęty przez budynek` (the Polish warning from `Unit.MoveTo`), and that specific enemy STAYS at its previous cell (does not move). (If the random destinations never hit a building, the visual demo of this case is hard to force without code injection — the grep checks in Plan 03/05 acceptance criteria already prove the code path exists.)

**PASS:** Spawn-over-building blocked with Polish log warning + no GameObject created. MoveTo-over-building logs warning (when triggered) — grep-confirmed by Plan 03 Task 3.1 acceptance criteria.

**FAIL:** Unit spawns ON TOP of a building visually (would overlap sprite), no warning logged, MoveTo proceeds into building.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 4: Susza regression-free (EVT-02)

**Goal:** Pre-refactor Susza behavior is preserved EXACTLY. 120s duration, same Polish log content (now with CORRECT Polish chars — MEDIUM-1 encoding fix improvement), HUD timer works, Pole Zboża + Zbieracze pause production.

**Steps:**

1. Press Play. Place Cytadela. Get to `Playing` state.
2. Build a Pole Zboża (Wheat Field): open build menu, select Pole Zboża, place on any free cells. It needs 1 worker — should auto-assign if population available.
3. Observe Pole Zboża **starts producing** — every 5 seconds GameLog says `Pole Zboża wyprodukował 1 zboze`, and HUD top-left "Zboże: N" counter increments.
4. (Build a Zbieracze too if you want to double-check both pause together — same flow.)
5. **Click "Wywołaj suszę" button** in HUD (the original Susza button, top-right). Observe:
   - **GameLog** shows: `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` (correct Polish chars `ę`, `ż`, `ą` visible — UTF-8 source ensures display is not mangled)
   - **HUD timer panel** appears, displaying: `SUSZA 02:00 (brak produkcji!)` — and it counts down second by second (01:59, 01:58, ..., 00:01, 00:00)
   - Pole Zboża STOPS producing — the "Zboże: N" counter does NOT increment during the next 120 seconds (any 5-second tick that would have produced is skipped)
6. **Wait for the full 120 seconds** (you can speed-watch by leaving Unity in Play; the timer is real-time). After the 120s window ends:
   - **GameLog** shows: `Susza zakończona!` (correct Polish chars `ń`, `ż` visible)
   - HUD timer panel disappears (`SetActive(false)`)
   - Pole Zboża RESUMES producing — the next 5-second tick adds 1 zboze, "Zboże: N" increments again
7. **EVT-06 single-event guard:** During the active Susza (within the 120s), click "Wywołaj suszę" button AGAIN. Observe:
   - Console shows warning: `Zdarzenie już aktywne!` (correct Polish char `ż` visible)
   - No new Susza starts, the existing timer is unaffected (still counts down from where it was)

**Note on Polish characters:** Prior to Phase 1 the source files were Windows-1250 encoded, which Unity 6 read as UTF-8 → logs displayed mangled glyphs (e.g. `rozpocz?ta`). The Phase 1 refactor saves new files in UTF-8 — the Polish characters now render correctly. This is an improvement, not a regression (D-08: log SEMANTICS preserved).

**PASS:** Polish log content preserved semantically + chars render correctly; timer counts down correctly; production pauses for full 120s; second-click guard logs warning; production resumes after end.

**FAIL:** Any of: button does nothing, log text different from expected, timer doesn't appear or shows wrong format, production continues during Susza, doesn't auto-end after 120s, no warning on double-click.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 5: Strategy framework — code shape + zero string compares (EVT-01)

**Goal:** Code structure is Strategy: `BaseGameEvent` is abstract, `DroughtEvent` is a concrete subclass, `ProductionBuilding` uses typed `IsActive<DroughtEvent>()` not string compare.

**Steps (read + grep — no Play mode needed):**

1. Open `Assets/Scripts/Events/BaseGameEvent.cs` in IDE. Verify:
   - Line contains `public abstract class BaseGameEvent`
   - Has abstract method `protected abstract void OnStart()`
   - Has abstract method `protected abstract void OnTick(float deltaTime)`
   - Has abstract method `protected abstract void OnEnd()`
   - Has abstract properties `public abstract string DisplayName { get; }` and `public abstract float Duration { get; }`
2. Open `Assets/Scripts/Events/DroughtEvent.cs`. Verify:
   - `public class DroughtEvent : BaseGameEvent`
   - `public override string DisplayName => "Susza";`
   - `public override float Duration => 120f;`
   - Has three `protected override` methods for OnStart/OnTick/OnEnd
3. Open `Assets/Scripts/Events/GameEventSystem.cs`. Verify:
   - Contains `Dictionary<Type, BaseGameEvent> activeEvents`
   - Contains `public bool StartEvent<T>() where T : BaseGameEvent, new()`
   - Contains `public bool IsActive<T>() where T : BaseGameEvent`
   - Contains `public void StartDrought() => StartEvent<DroughtEvent>();` (the LEGACY wrapper preserved for scene binding)
4. Open `Assets/Scripts/Production/ProductionBuilding.cs`. Verify:
   - The Update() Susza-check block uses `GameEventSystem.Instance.IsActive<DroughtEvent>()` (NOT `currentEventName == "Susza"`)
5. **Project-wide grep check** (from a terminal in the project root — or via the Grep tool in IDE):
   - `grep -rn "currentEventName ==" Assets/Scripts/` → expected: **ZERO matches** (the string compare has been eliminated from every callsite)
   - `grep -rn "IsActive<DroughtEvent>" Assets/Scripts/` → expected: **at least 1 match** (in ProductionBuilding.cs)

**PASS:** All four files have the expected structure; project-wide string compare = 0 matches; typed IsActive<DroughtEvent>() match present.

**FAIL:** Any of: BaseGameEvent not abstract, DroughtEvent doesn't extend it, GameEventSystem still has hardcoded StartDrought body without Strategy storage, ProductionBuilding still uses string compare, grep finds any remaining `currentEventName ==`.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Summary

| Criterion | Requirements | Result |
|-----------|--------------|--------|
| 1. Spawn checks | UNIT-01, UNIT-02, UNIT-03 | [x] PASS |
| 2. Smooth movement (per-cell lerp) | UNIT-04 | [x] PASS (after fix — see note) |
| 3. Grid occupancy block | UNIT-05 | [x] PASS |
| 4. Susza regression-free | EVT-02 | [x] PASS |
| 5. Strategy framework + grep | EVT-01 | [x] PASS |

**Phase 1 ready to commit:** [x] YES (all 5 PASS)

### Verification notes (2026-05-29 play-mode test by Piotr/Filip)

- **Criterion 2 fix:** Initial `MoveTo` lerped the entire start→target journey in a fixed 0.6s regardless of distance (whole-map move looked like an instant teleport). Fixed in `f5c6515` — total duration now scales by cell distance (`secondsPerCell * cellDistance`), so movement is a visible per-cell glide per D-01.
- **Speed tune:** base `secondsPerCell` raised 0.6 → **1.2** (`26b3b5a`) after playtest — enemies felt too fast. This is the Phase 1 baseline; per-enemy-type speeds (`EnemyData.speed`) override it in Phase 8.
- **HIGH-2 confirmed:** clicking "Wywołaj raid" spawns enemies WITHOUT triggering Susza (no `SUSZA rozpoczęta!` log, no HUD timer) — persistent-listener drop works.
- **Out-of-scope behaviors confirmed roadmapped (NOT built here):** enemy AI targeting soldiers/citadel → Phase 5; per-type speed → Phase 8; archer approach-and-shoot → Phase 9. Phase 1 enemies move to a random interior cell (no AI).

---

*Last updated by Plan 01-06a (Task 6a.1) on phase completion.*
