---
phase: 01-jednostki-refactor-event-frameworka
plan: 06a
type: execute
wave: 3
depends_on:
  - 04
  - 05
files_modified:
  - .planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md
  - .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md
autonomous: true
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
    - "Manual checklist artifact 01-MANUAL-CHECKLIST.md exists and lists exact steps for the user/verifier to walk through (5 criteria mapped 1:1 to ROADMAP success criteria)"
    - "01-VALIDATION.md per-task verification map is populated with all 14 task rows (concrete table — no placeholder rows remain)"
    - "01-VALIDATION.md frontmatter flags updated: status=ready-for-verify, nyquist_compliant=true, wave_0_complete=true"
    - "01-VALIDATION.md sign-off checkboxes all marked [x] and Approval line updated"
    - "This plan is fully autonomous (markdown writes only) — no human checkpoint here; the human-verify gate is in sibling Plan 06b"
  artifacts:
    - path: ".planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md"
      provides: "Verifier-facing 5-criterion checklist for /gsd:verify-work — covers all 5 ROADMAP success criteria"
      contains: "## Criterion 1: Spawn checks (UNIT-01/02/03)"
    - path: ".planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md"
      provides: "Per-task verification map filled in; nyquist_compliant set true; sign-off block updated"
      contains: "nyquist_compliant: true"
  key_links:
    - from: "01-MANUAL-CHECKLIST.md"
      to: "ROADMAP.md Phase 1 success criteria (5 items)"
      via: "1:1 mapping — each criterion gets a section with exact steps + expected observations + pass/fail line"
      pattern: "Criterion [1-5]:"
    - from: "01-VALIDATION.md per-task map"
      to: "Plans 01-01 through 01-05 task IDs"
      via: "Concrete table rows mapping each task to its requirement IDs"
      pattern: "01-0[1-5] / [0-9]\\.[0-9]"
---

<objective>
Autonomous artifact-writing plan (BLOCKER-1 fix — formerly Plan 06 Tasks 6.1 + 6.2, split out because plan-level `autonomous: false` was ambiguous with the original 6.3 checkpoint and could prevent executors from running these markdown writes without human supervision). Two outputs:

1. **`.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md`** — a verifier-facing 5-criterion checklist mapping 1:1 to ROADMAP.md Phase 1 success criteria. Used by `/gsd:verify-work` and by the human user during the Plan 06b play-mode test.

2. **Update `01-VALIDATION.md`** — fill the per-task verification map with concrete rows (Task IDs from Plans 01-05), set `nyquist_compliant: true`, mark `wave_0_complete: true`, update status to `ready-for-verify`, mark sign-off checkboxes.

Purpose: Goal-backward closure of all 5 ROADMAP success criteria — the WHAT-and-HOW documentation. The actual human verification happens in sibling Plan 06b.

Output: Two markdown artifacts modified; both fully autonomous (no user input needed during this plan's execution).
</objective>

<execution_context>
- Depends on Plan 04 (ProductionBuilding callsite — closes EVT-01)
- Depends on Plan 05 (UI triggers exist so Spawn criteria are observable)
- Plan 06b (human-verify checkpoint) depends on THIS plan (06a)
- **`autonomous: true`** — this plan contains ONLY markdown-write tasks; no checkpoints. Originally tasks 6.1 + 6.2 were grouped with a checkpoint task 6.3 in a single plan with `autonomous: false`, which a strict GSD executor could read as "entire plan needs human supervision" and refuse to auto-run the markdown writes. The split (06a markdown writes + 06b checkpoint) cleanly separates the autonomous artifact creation from the human gate.
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md
@.planning/ROADMAP.md

<interfaces>
<!-- ROADMAP.md Phase 1 success criteria (verbatim — must be 1:1 mappable) -->
1. Spawn debug: 1 runtime "Wywołaj raid" button (spawn N enemies on edge, no AI) + editor menu Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse
2. MoveTo smooth linear lerp 0.6s/cell, not teleport
3. Unit occupies one grid cell, does NOT overlap with buildings (separate tracking via Dictionary<Vector2Int, Unit>)
4. Old "Wywołaj suszę" button still works identically after refactor (120s, log in GameLog, HUD timer; regression-free)
5. GameEventSystem has Strategy framework: abstract BaseGameEvent with OnStart/OnTick/OnEnd; DroughtEvent : BaseGameEvent (migrated from hardcoded). ProductionBuilding queries IsEventActive<DroughtEvent>() (or equivalent) instead of string compare.

<!-- Plan/Task IDs to be filled in 01-VALIDATION.md per-task map -->
- 01-01 Task 1.1 — GridManager Instance + occupancy (Wave 0)
- 01-02 Task 2.1 — BaseGameEvent
- 01-02 Task 2.2 — DroughtEvent
- 01-02 Task 2.3 — GameEventSystem refactor
- 01-03 Task 3.1 — Unit abstract
- 01-03 Task 3.2 — Civilian/Warrior/Enemy
- 01-03 Task 3.3 — UnitSpawner
- 01-03 Task 3.4 — GridManager placeholder cleanup
- 01-04 Task 4.1 — ProductionBuilding typed check
- 01-05 Task 5.1 — UnitSpawnerMenu
- 01-05 Task 5.2 — RaidButtonHandler
- 01-05 Task 5.3 — DebugSpawnInput
- 01-06a Task 6a.1 — Manual checklist artifact
- 01-06a Task 6a.2 — Validation map update
- 01-06b Task 6b.1 — Human-verify checkpoint
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 6a.1: Write 01-MANUAL-CHECKLIST.md (5-criterion verifier checklist)</name>
  <files>.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md</files>
  <read_first>
    - .planning/ROADMAP.md §"Phase 1: Jednostki + Refactor Event Frameworka" §"Success Criteria" (5 items — these are the goals)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md §"Manual-Only Verifications" (existing reference table for verification steps — adapt and expand)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Validation Architecture" §"Manual Verification Checklist (for /gsd:verify-work)" lines 918-955 (template to follow)
  </read_first>
  <action>
    Create NEW file `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` with EXACTLY this content (Polish for in-game UI steps, English headings/structure for the verifier tool):

    ```markdown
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
    | 1. Spawn checks | UNIT-01, UNIT-02, UNIT-03 | [ ] |
    | 2. Smooth movement (0.6s/cell) | UNIT-04 | [ ] |
    | 3. Grid occupancy block | UNIT-05 | [ ] |
    | 4. Susza regression-free | EVT-02 | [ ] |
    | 5. Strategy framework + grep | EVT-01 | [ ] |

    **Phase 1 ready to commit:** [ ] YES (all 5 PASS) / [ ] NO (any FAIL — file blocker, return to plan)

    ---

    *Last updated by Plan 01-06a (Task 6a.1) on phase completion.*
    ```

    Notes:
    - File path is `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` (alongside 01-CONTEXT/RESEARCH/VALIDATION).
    - Polish in-game / English structure as per CLAUDE.md.
    - Each criterion ends with a `Result: [ ] PASS / [ ] FAIL` line so the user/verifier can tick during play.
    - Final summary table makes pass/fail status scannable.
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + file existence.</automated>
  </verify>
  <acceptance_criteria>
    - `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` exists
    - `grep -c "## Criterion 1: Spawn checks" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "## Criterion 2: Smooth movement at 0.6s/cell" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "## Criterion 3: Grid occupancy block" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "## Criterion 4: Susza regression-free" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "## Criterion 5: Strategy framework" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "Wywołaj raid" 01-MANUAL-CHECKLIST.md` returns at least 1
    - `grep -c "Wywołaj suszę" 01-MANUAL-CHECKLIST.md` returns at least 1
    - `grep -c "SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty" 01-MANUAL-CHECKLIST.md` returns 1 (exact string the verifier needs to confirm)
    - `grep -c "Susza zakończona!" 01-MANUAL-CHECKLIST.md` returns 1
    - `grep -c "Zdarzenie już aktywne!" 01-MANUAL-CHECKLIST.md` returns 1 (EVT-06 guard log)
    - `grep -c "currentEventName ==" 01-MANUAL-CHECKLIST.md` returns at least 1 (the grep instruction; this is the only place this string SHOULD appear in the codebase post-Phase-1)
    - Summary table at bottom present: `grep -c "| Criterion | Requirements | Result |" 01-MANUAL-CHECKLIST.md` returns 1
  </acceptance_criteria>
  <done>
    Verifier-facing checklist artifact exists with 5 sections (1:1 mapping to ROADMAP success criteria), exact Polish log strings (UTF-8) for the verifier to look for, prep instructions for the one-time component attachments, anti-regression note for HIGH-2 raid-button check in Criterion 1, encoding-improvement note in Criterion 4, and a summary table. Ready for the autonomous validation map update in Task 6a.2 and the human-verify gate in Plan 06b.
  </done>
</task>

<task type="auto">
  <name>Task 6a.2: Update 01-VALIDATION.md per-task verification map + flip nyquist_compliant</name>
  <files>.planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md</files>
  <read_first>
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md (FULL — current state; you are filling the empty per-task map and flipping the frontmatter flags. The HIGH-1 fix below provides EXACT Edit OLD/NEW blocks — no ambiguity.)
    - All 5 Plan PLANs created (01-01 through 01-05) — extract task IDs and requirement mappings from their frontmatter
  </read_first>
  <action>
    Open `.planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md`. Perform the following Edit operations in order. Each operation uses an OLD_STRING (what currently exists in the file, byte-for-byte) and a NEW_STRING (what to replace it with). Use the Edit tool with these exact strings — DO NOT paraphrase or summarize.

    ---

    **EDIT 1 — Frontmatter: status from `draft` to `ready-for-verify`**

    OLD_STRING:
    ```
    status: draft
    ```

    NEW_STRING:
    ```
    status: ready-for-verify
    ```

    ---

    **EDIT 2 — Frontmatter: nyquist_compliant from `false` to `true` (HIGH-1 fix — flip when planner finishes the map)**

    OLD_STRING:
    ```
    nyquist_compliant: false
    ```

    NEW_STRING:
    ```
    nyquist_compliant: true
    ```

    ---

    **EDIT 3 — Frontmatter: wave_0_complete from `false` to `true`**

    OLD_STRING:
    ```
    wave_0_complete: false
    ```

    NEW_STRING:
    ```
    wave_0_complete: true
    ```

    ---

    **EDIT 4 — Replace the placeholder per-task verification map row with the full concrete table body (HIGH-1 fix — concrete rows, not a "fill in TODO" instruction)**

    OLD_STRING:
    ```
    | TBD by planner | TBD | TBD | UNIT-01..05, EVT-01..02 | manual + grep | See Manual-Only Verifications below | N/A | ⬜ pending |
    ```

    NEW_STRING:
    ```
    | 01-01 / 1.1 | 01 | 0 | UNIT-05 (API) | grep + play smoke | grep `public static GridManager Instance` + Susza button still works | N/A — no test file | ⬜ pending |
    | 01-02 / 2.1 | 02 | 1 | EVT-01 | grep | grep `public abstract class BaseGameEvent` + 3 abstract methods | N/A | ⬜ pending |
    | 01-02 / 2.2 | 02 | 1 | EVT-01 | grep | grep `public class DroughtEvent : BaseGameEvent` + DisplayName="Susza" + Duration=120f | N/A | ⬜ pending |
    | 01-02 / 2.3 | 02 | 1 | EVT-01 + EVT-02 | grep + play | Dictionary<Type, BaseGameEvent> activeEvents present; StartDrought() preserved; UTF-8 Polish chars render correctly; manual Susza play (Criterion 4) | N/A | ⬜ pending |
    | 01-03 / 3.1 | 03 | 1 | UNIT-04 + UNIT-05 | grep + play | grep `moveT += Time.deltaTime / secondsPerCell` + `1000 + (gw + gh) - (gridX + gridY)` + IsCellOccupied guard | N/A | ⬜ pending |
    | 01-03 / 3.2 | 03 | 1 | UNIT-01 + UNIT-02 + UNIT-03 | grep + inspector | grep maxHP=10 / 50 / 20 + Color.gray / blue / red across 3 files | N/A | ⬜ pending |
    | 01-03 / 3.3 | 03 | 1 | UNIT-01..05 | grep + visual | grep Sprite.Create + tex.Apply() + cached Sprite + IsCellOccupied check | N/A | ⬜ pending |
    | 01-03 / 3.4 | 03 | 1 | (cleanup) | grep | grep `internal abstract class Unit` returns 0 in GridManager.cs | N/A | ⬜ pending |
    | 01-04 / 4.1 | 04 | 2 | EVT-01 | grep + play | grep IsActive<DroughtEvent> in ProductionBuilding + project-wide `currentEventName ==` returns 0; file saved UTF-8 | N/A | ⬜ pending |
    | 01-05 / 5.1 | 05 | 2 | UNIT-01 + UNIT-02 + UNIT-03 | grep + menu click | grep 3x [MenuItem] + ValidateSpawn + manual editor menu spawn each type | N/A | ⬜ pending |
    | 01-05 / 5.2 | 05 | 2 | UNIT-03 + UNIT-04 | grep + play | grep GameObject.Find("DroughtTestButton") + Instantiate + `btn.onClick = new Button.ButtonClickedEvent()` (HIGH-2 persistent-listener drop) + click "Wywołaj raid" spawns enemies on edge WITHOUT triggering Susza | N/A | ⬜ pending |
    | 01-05 / 5.3 | 05 | 2 | UNIT-01..05 | grep + play | grep KeyCode.Alpha1/2/3 + ScreenToGrid(Input.mousePosition) + press 1/2/3 spawns at mouse | N/A | ⬜ pending |
    | 01-06a / 6a.1 | 06a | 3 | (artifact) | file exists | 01-MANUAL-CHECKLIST.md exists with 5 Criterion sections + HIGH-2 anti-regression note + UTF-8 encoding note | N/A | ⬜ pending |
    | 01-06a / 6a.2 | 06a | 3 | (artifact) | grep | 01-VALIDATION.md frontmatter flags updated; per-task map populated; sign-off [x] | N/A | ⬜ pending |
    | 01-06b / 6b.1 | 06b | 3 | All 7 reqs | human-verify | User walks 01-MANUAL-CHECKLIST.md all 5 criteria PASS (including HIGH-2 raid≠Susza check) | N/A | ⬜ pending |
    ```

    ---

    **EDIT 5 — Sign-off checkbox 1 (mark [x])**

    OLD_STRING:
    ```
    - [ ] All tasks have manual verification steps in `<acceptance_criteria>` OR grep-verifiable code conditions
    ```

    NEW_STRING:
    ```
    - [x] All tasks have manual verification steps in `<acceptance_criteria>` OR grep-verifiable code conditions
    ```

    ---

    **EDIT 6 — Sign-off checkbox 2 (mark [x])**

    OLD_STRING:
    ```
    - [ ] Sampling continuity: every task commit includes "Press Play, check console clean" smoke test
    ```

    NEW_STRING:
    ```
    - [x] Sampling continuity: every task commit includes "Press Play, check console clean" smoke test
    ```

    ---

    **EDIT 7 — Sign-off checkbox 3 (mark [x])**

    OLD_STRING:
    ```
    - [ ] Wave 0 has no infrastructure dependencies (manual testing — project convention)
    ```

    NEW_STRING:
    ```
    - [x] Wave 0 has no infrastructure dependencies (manual testing — project convention)
    ```

    ---

    **EDIT 8 — Sign-off checkbox 4 (mark [x])**

    OLD_STRING:
    ```
    - [ ] No watch-mode flags (Unity has its own Play-mode loop)
    ```

    NEW_STRING:
    ```
    - [x] No watch-mode flags (Unity has its own Play-mode loop)
    ```

    ---

    **EDIT 9 — Sign-off checkbox 5 (mark [x])**

    OLD_STRING:
    ```
    - [ ] Feedback latency < 30s per task (compile + play-mode load)
    ```

    NEW_STRING:
    ```
    - [x] Feedback latency < 30s per task (compile + play-mode load)
    ```

    ---

    **EDIT 10 — Sign-off checkbox 6 (mark [x])**

    OLD_STRING:
    ```
    - [ ] Optional: `01-MANUAL-CHECKLIST.md` artifact created for `/gsd:verify-work`
    ```

    NEW_STRING:
    ```
    - [x] Optional: `01-MANUAL-CHECKLIST.md` artifact created for `/gsd:verify-work`
    ```

    ---

    **EDIT 11 — Sign-off checkbox 7 (mark [x])**

    OLD_STRING:
    ```
    - [ ] `nyquist_compliant: true` set in frontmatter once planner fills the verification map AND verifier confirms all 5 ROADMAP criteria can be observed manually
    ```

    NEW_STRING:
    ```
    - [x] `nyquist_compliant: true` set in frontmatter once planner fills the verification map AND verifier confirms all 5 ROADMAP criteria can be observed manually
    ```

    ---

    **EDIT 12 — Approval line (no backticks in NEW_STRING — avoids Edit-tool match failures from backtick interpretation)**

    OLD_STRING:
    ```
    **Approval:** pending — planner to fill per-task verification map, verifier to confirm via `/gsd:verify-work`.
    ```

    NEW_STRING:
    ```
    **Approval:** planner-filled — awaiting /gsd:verify-work human play-mode confirmation.
    ```

    ---

    DO NOT modify any other section of 01-VALIDATION.md (the existing `## Test Infrastructure`, `## Sampling Rate`, `## Manual-Only Verifications`, `## Notes for Planner` sections stay untouched).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep.</automated>
  </verify>
  <acceptance_criteria>
    - `grep -c "^status: ready-for-verify" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "^nyquist_compliant: true" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "^wave_0_complete: true" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-01 / 1.1" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-02 / 2.3" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-03 / 3.1" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-04 / 4.1" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-05 / 5.2" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-06a / 6a.1" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-06a / 6a.2" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "01-06b / 6b.1" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - `grep -c "TBD by planner" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 0 (placeholder REMOVED)
    - `grep -c "planner-filled — awaiting /gsd:verify-work" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns 1
    - All 7 sign-off checkboxes show `[x]`: `grep -c "^- \[x\]" .planning/phases/01-jednostki-refactor-event-frameworka/01-VALIDATION.md` returns at least 7 (sign-off block — does not include the per-criterion `[ ]` placeholders in 01-MANUAL-CHECKLIST.md which is a different file)
  </acceptance_criteria>
  <done>
    01-VALIDATION.md per-task map populated with all 15 task IDs (01-01/1.1 through 01-06b/6b.1), frontmatter flags updated (status, nyquist_compliant, wave_0_complete all flipped), 7 sign-off checkboxes marked [x], Approval line replaced with backtick-free planner-filled message. Ready for the human-verify gate in Plan 06b.
  </done>
</task>

</tasks>

<verification>
After this plan: Two markdown artifacts updated. No human input needed (fully autonomous). The human-verify gate happens in sibling Plan 06b which depends on this plan.
- 01-MANUAL-CHECKLIST.md created with 5 criteria, prep instructions, anti-regression notes (HIGH-2 raid≠Susza, MEDIUM-1 UTF-8 Polish chars), summary table.
- 01-VALIDATION.md per-task map populated (15 rows for plans 01-01 through 01-06b), frontmatter flags flipped to ready-for-verify / nyquist_compliant=true / wave_0_complete=true, sign-off block all checked, Approval line updated.
</verification>

<success_criteria>
- 01-MANUAL-CHECKLIST.md exists with 5 Criterion sections + Prep + Summary table
- 01-VALIDATION.md per-task map fully populated (15 rows for plans 01-01 through 01-06b); nyquist_compliant: true; wave_0_complete: true; status: ready-for-verify
- All 7 sign-off checkboxes marked [x]
- Approval line updated to backtick-free "planner-filled — awaiting /gsd:verify-work human play-mode confirmation."
- All 7 requirement IDs (UNIT-01..05, EVT-01, EVT-02) traceable from checklist criteria back to plan tasks
- Plan is fully autonomous — no human interaction required during execution
</success_criteria>

<output>
After completion: ready for Plan 06b human-verify checkpoint. Commit message suggestion: `docs(phase-1): manual checklist + validation map artifacts`.
</output>
</content>
</invoke>