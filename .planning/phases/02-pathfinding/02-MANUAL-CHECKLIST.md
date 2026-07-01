# Phase 2 — Manual Verification Checklist

**Phase:** 02-pathfinding
**For:** `/gsd:verify-work` and human play-mode test
**Project convention:** No automated tests — Unity Editor Play mode is the only verification surface (per CLAUDE.md Constraints + project convention; confirmed Phase 1). This checklist IS the verification surface for PATH-01..04.

## Prep (one-time, before first test)

1. Open Unity Editor with this project.
2. Open `Assets/Scenes/GameScene.unity`.
3. In Hierarchy, find any GameObject (e.g., `HUDController` or `GameManager`) — in Inspector click **Add Component** → search `RaidButtonHandler` → add it with defaults (`enemyCount=4`, `buttonOffset=(0,-60)`). (Same one-time attach as Phase 1 prep — re-use the existing attach if it is still on the scene GameObject.)
4. On the SAME or another GameObject, click **Add Component** → search `DebugSpawnInput` → add it with defaults (`Alpha1`/`Alpha2`/`Alpha3` for Civilian/Warrior/Enemy at the mouse cursor).
5. **Save scene** (`Ctrl+S`).

**How to spawn units (two paths):**
- **Raid button** — in Play mode, click the in-game **"Wywołaj raid"** button (top-right HUD, below "Wywołaj suszę"). Spawns `enemyCount` enemies on a random edge; each now targets a cell on the **OPPOSITE edge** (Plan 02-04) so they cross the whole map and must route around buildings.
- **Hot-keys 1 / 2 / 3** — hover the mouse over an empty grid cell, press `1` (Civilian / gray), `2` (Warrior / blue), or `3` (Enemy / red) to spawn a single unit at that exact cell. Useful for single-unit path tests near a specific target.

**How to read FPS (Criterion 4):** In the **Game** view (Play mode), click the **Stats** button in the top-right of the Game view toolbar. The Stats overlay shows a live **FPS / frame-time** readout — watch the FPS number while units cross the map.

*(One-time scene-attach via Unity Inspector is standard project workflow — NOT a scene YAML edit.)*

---

## Criterion 1: A* paths around buildings + no corner-cutting (PATH-01)

> ROADMAP success criterion 1: *Spawnowany debug enemy z jednej krawędzi mapy znajduje ścieżkę do losowej komórki na drugiej krawędzi i przechodzi tę ścieżkę, omijając wszystkie postawione budynki.*

**Goal:** An enemy spawned at one edge finds a path to a cell on the opposite edge and walks it, routing AROUND every placed building — never through one. A diagonal corner pinch between two buildings does NOT let a unit slip through.

**Steps:**

1. Press **Play** (Ctrl+P). Console must be CLEAN at scene load (no compile errors, no NullReferenceExceptions).
2. Place the Cytadela (click a grid cell) → game enters `Playing`.
3. Open the build menu, select a **Tartak (Sawmill, 2×2)** and place it at e.g. **(10,10)** so it sits **directly between** a likely spawn edge and the opposite edge — i.e. roughly in the corridor enemies will cross.
4. Click **"Wywołaj raid"**. Enemies spawn on a random edge and head toward the OPPOSITE edge (Plan 02-04 `GetOppositeEdgeCell`).
5. **Watch one enemy approach the Sawmill:** it must visibly **route AROUND** the building (step around its 2×2 footprint), NEVER overlap or pass through the building's cells. Continue watching until it reaches (or stops near) its opposite-edge target.
6. **Corner-cutting sub-test (D-01 hot spot):** Pause/keep playing, place **two 1×1 buildings touching at a corner** — e.g. one at **(12,12)** and one at **(13,13)** (they touch only at the (12,12)/(13,13) corner). Spawn or steer a unit so its shortest route would cut diagonally through the **(12,13) / (13,12) pinch**. Confirm the unit does **NOT** slip diagonally through that corner gap — it must go around the orthogonal way.

**Grep aside (code condition for PATH-01):** `Assets/Scripts/Pathfinding/Pathfinder.cs` exists; calls `IsCellOccupied` in neighbor generation; contains the corner-cutting shoulder check (`IsCellOccupied(current.x + d.x, current.y)` AND `IsCellOccupied(current.x, current.y + d.y)`).

**PASS:** Enemy reaches the opposite edge routing visibly around the Sawmill (never overlapping it); the two corner-touching buildings do NOT let any unit slip diagonally through the pinch.

**FAIL:** Any of: a unit passes through / overlaps a building's cells; a unit slips diagonally between two corner-touching buildings; the enemy heads straight-line ignoring the building; console error during movement.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 2: Re-path on grid change mid-move (PATH-02)

> ROADMAP success criterion 2: *Gdy gracz w trakcie ruchu jednostki postawi/usunie budynek na jej ścieżce, jednostka odświeża ścieżkę i kontynuuje ruch (re-path).*

**Goal:** When the player places OR removes a building on a moving unit's path, the unit re-computes its route and continues smoothly — no teleport, no freeze, no console error.

**Steps:**

1. Press Play. Place Cytadela.
2. Click **"Wywołaj raid"** so enemies are crossing the map on long opposite-edge paths.
3. **Place mid-move (place re-path):** While one enemy is moving across open ground, **place a building directly on its remaining path** (a Sawmill or any building, on the cells just ahead of it). Confirm the enemy **RE-ROUTES smoothly** — it slides from its current position onto a new route (NO snap back to a cell center, NO teleport) and continues toward its target.
4. **Remove a blocking building (remove re-path):** Now **right-click to remove** a building that was forcing a detour on a moving unit's route. Confirm the unit may **shorten its route** (re-paths to a now-cheaper path) and keeps moving smoothly.
5. Watch the Console throughout: **no errors / exceptions** during either re-path.

**Grep aside (code condition for PATH-02):** `GridManager` contains `public static event Action OnGridChanged`; `BuildingSystem` calls `GridManager.RaiseGridChanged()` after `SetCellsOccupied` in BOTH place AND remove (and citadel); `Unit` subscribes `OnGridChanged += HandleGridChanged` in `OnEnable` / `-=` in `OnDisable` and stores a `finalTarget` it re-paths to.

**PASS:** Placing a building on a moving unit's path makes it re-route smoothly (no teleport); removing a blocking building lets a unit take a shorter route; no console errors during either.

**FAIL:** Any of: unit teleports / snaps to a cell on re-path; unit walks through the just-placed building; unit ignores the grid change and continues into the building; freeze or console exception on place/remove.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 3: No-path → nearest-reachable + Polish warning, no hang (PATH-03)

> ROADMAP success criterion 3: *Gdy nie ma żadnej możliwej ścieżki do celu (cel otoczony budynkami), jednostka zatrzymuje się przy najbliższym dostępnym tile'u i loguje warning — nie zawiesza gry.*

**Goal:** When the target is fully unreachable (surrounded by buildings), the unit walks to the NEAREST reachable cell and STOPS there, logging a Polish warning in the Console. The game does NOT freeze and does NOT throw an exception.

**Steps:**

1. Press Play. Place Cytadela.
2. **Fully surround a target cell with buildings** — build a complete ring of buildings around e.g. **(25,25)** so there is NO open cell adjacent that connects to the outside (a solid wall enclosing (25,25)).
3. Send a unit toward (25,25): either press `3` (or `1`) to **hot-key-spawn an enemy/civilian just outside the ring** and have it move toward the enclosed cell, or rely on a raid enemy whose opposite-edge target lands inside/behind that ring.
4. Confirm the unit walks to the **NEAREST reachable cell** (just outside the wall) and **STOPS** there — it does not endlessly retry or vibrate.
5. Open `Window > General > Console` and confirm the Polish warning appears:
   `{Typ}: brak ścieżki do (25,25) — zatrzymano przy najbliższej dostępnej komórce`
   (where `{Typ}` is `Wróg` / `Cywil` / `Wojownik`). Confirm the Polish characters `ś`, `ż`, `ó` and the em-dash `—` render correctly (UTF-8) — NOT mojibake like `brak ?cie?ki`.
6. **Edge sub-test (wall in the unit's OWN cell):** Surround the unit itself (a building wall in every neighbor of its current cell) → it **stops in place** and logs the same Polish warning. No freeze, no exception.

**Grep aside (code condition for PATH-03):** `Pathfinder.FindPath` returns the nearest-reachable path (`Reconstruct(cameFrom, bestNode)`) — never `null`, never `throw`; `Unit.ComputePath` logs `Debug.LogWarning($"{TypeName}: brak ścieżki do ...")` on an empty path.

**PASS:** Unit stops at the nearest reachable cell; Polish warning `brak ścieżki do (25,25) — zatrzymano przy najbliższej dostępnej komórce` appears with correct UTF-8 glyphs; no freeze, no exception; surround-self edge case stops in place + warns.

**FAIL:** Any of: game freezes / hangs; an exception is thrown (NullReference, etc.); no warning logged; warning glyphs are mangled (mojibake); unit keeps trying forever or teleports onto a building.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 4: 30+ units pathfinding @ FPS ≥ 30 (PATH-04)

> ROADMAP success criterion 4: *Spawn 30+ jednostek z różnych krawędzi do różnych celów jednocześnie nie powoduje dropu FPS poniżej 30 (test w editor).*

**Goal:** With 30+ enemies crossing the map simultaneously (each pathfinding to an opposite-edge target), FPS stays ≥ 30. Forcing a simultaneous 30-unit re-path (place/remove a building) produces at most a one-frame blip, not a sustained drop below 30.

**Steps:**

1. Press Play. Place Cytadela.
2. In the **Game** view toolbar, click **Stats** to show the FPS readout overlay.
3. Get 30+ enemies on the map crossing it: either select the GameObject with `RaidButtonHandler` and temporarily raise its **`enemyCount`** field in the Inspector to **30+**, OR click **"Wywołaj raid"** multiple times until 30+ red squares are crossing the map on opposite-edge paths.
4. **Read the Stats FPS while they cross:** confirm FPS stays **≥ 30** during the simultaneous traversal (there is no per-frame pathfinding — units only lerp and only re-path on discrete grid changes).
5. **Force a 30-unit simultaneous re-path:** with 30+ units in motion, **place** a building on the shared corridor (then **remove** it). This raises `OnGridChanged` → every in-motion unit re-paths in the same frame. Confirm the re-path is **at most a one-frame blip** on the FPS counter — FPS does NOT settle below 30.

**Grep aside (code condition for PATH-04):** NO `FindPath` call inside any `Update()` — `FindPath` appears only in `MoveTo` / `ComputePath` / `HandleGridChanged`, never per-frame.

**PASS:** 30+ units cross the map with FPS ≥ 30 on the Stats panel; a forced simultaneous 30-unit re-path causes at most a one-frame blip (FPS does not sustain below 30).

**FAIL:** Any of: FPS drops and stays below 30 with 30+ units moving; a place/remove causes a sustained (multi-second) FPS drop; stutter/freeze; console errors under load.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Summary

| Criterion | Requirements | Result |
|-----------|--------------|--------|
| 1. A* paths around buildings + no corner-cutting | PATH-01 | [x] PASS |
| 2. Re-path on grid change mid-move (place + remove) | PATH-02 | [x] PASS |
| 3. No-path → nearest-reachable + Polish warning, no hang | PATH-03 | [x] PASS (see note) |
| 4. 30+ units pathfinding @ FPS ≥ 30 | PATH-04 | [x] PASS |

**Phase 2 ready to commit:** [x] YES (all 4 PASS)

### Verification notes (2026-05-29 play-mode test by Piotr/Filip)

- **Criterion 3:** nearest-reachable behavior confirmed (unit walks to the wall and stops, never hangs). The Polish warning originally only fired in the boxed-in (can't-move-at-all) case, so it wasn't visible when the unit could still get closer. Fixed in `b7472e7` — `Unit.ComputePath` now also logs `brak ścieżki do (x,y) — idę do najbliższej dostępnej komórki (...)` when the path's end ≠ the actual target.
- **Observed (expected Phase 2 behavior):** raid enemies spawn on a random edge and path to a random cell on the OPPOSITE edge with NO AI — they cross the map and stop at the edge (looks like aimless wandering). Real enemy targeting of Cytadela / defenders is **Phase 5 (AI Wroga + Event Najazdu)** — not in Phase 2 scope.

---

*Authored by Plan 02-05 (Task 5.1). Human play-mode walk-through is Plan 02-06 (the verification gate).*
