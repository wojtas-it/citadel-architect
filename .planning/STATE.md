---
gsd_state_version: 1.0
milestone: v1.0
milestone_name: milestone
status: shipped
stopped_at: v1.0 SHIPPED 2026-06-10 (tag v1.0 na master 94661a8) — Defense Loop + framework gry (P1-P7) + cele/zdarzenia + zapis + sprite'y Filipa
last_updated: "2026-06-10"
progress:
  total_phases: 13
  completed_phases: 4
  total_plans: 18
  completed_plans: 17
---

# STATE: Citadel Architect

> ✅ **v1.0 SHIPPED 2026-06-10** (tag `v1.0`, master `94661a8`). Pierwsza kompletna grywalna wersja:
> Defense Loop (fundament) + framework gry (P1-P7: czas/zwycięstwo, mapa 100×100+dzicz, pory roku/zima/morale,
> cele dynamiczne, zdarzenia losowe, scenariusze+menu, zapis/wczytywanie, naprawa Cytadeli) + sprite'y/animacje
> jednostek (Filip). **Źródło prawdy o grze: `docs/PRZEGLAD-GRY.md`.** Poniższa treść to historyczny stan
> wykonania Defense Loop (nieaktualny w szczegółach progresu).

**Last updated:** 2026-06-10 — v1.0 shipped (poprzednio: 2026-05-29 Phase 2)

## Project Reference

**Project:** Citadel Architect (Unity C# isometric city-builder, brownfield)
**Milestone:** Defense Loop — raid + day/night + training + enemy types + ranged combat
**Core Value:** Gracz musi reagować na presję na trzech wymiarach (ekonomicznie, militarnie, temporalnie)
**Baseline commit:** `12c2f4a` (prototyp z Etapu III)
**Current focus:** Phase 2 closed (this session). Parallel streams in flight — Phase 3 (combat) + Phase 10 (day/night).

## Current Position

> ⚠ MULTIPLE SESSIONS write this file concurrently — treat as a shared snapshot, expect races.

Phase: 02 (pathfinding) — COMPLETE ✓ (6/6 plans, verified 2026-05-29) — this session

**Parallel streams (other sessions / worktree agents):**

- Phase 03 (System Walki + HP Cytadeli) — context gathered; plan+execute delegated to background worktree `feature/phase-03-combat`
- Phase 10 (Day/Night Cycle) — context gathered (`feature/phase-10-day-night`)

**Progress:** 2/13 phases verified-complete on master (Phases 1-2); Phases 3 & 10 in progress on their own branches

```
[███░░░░░░░░░░░] Phases 1-2 complete (Units+Events, Pathfinding). Phase 3 (Combat) executing in background; Phase 10 (Day/Night) context ready.
```

## Performance Metrics

- **Phases planned:** 2/13 (Phases 1-2 planned & executed; rest pending)
- **Phases complete:** 2/13 (Phase 1 Units+Events, Phase 2 Pathfinding — both verified)
- **Plans complete:** 13/13 across planned phases (Phase 1: 7/7, Phase 2: 6/6)
- **Requirements mapped:** 65/65 ✓
- **Requirements validated:** 11/65 (UNIT-05 via Plan 01-01; EVT-01 + EVT-02 via Plan 01-02; UNIT-01..05 reaffirmed via Plan 01-03; EVT-01 final callsite migration sealed via Plan 01-04; UNIT-01..04 spawn UX wired via Plan 01-05; verifier checklist + per-task map written via Plan 01-06a — final play-mode visual verification deferred to Wave 3 Plan 01-06b; **PATH-01 + PATH-03 at algorithm level via Plan 02-01** — play-mode behavioral verification deferred to Plan 02-03 wiring + Plan 02-06 checkpoint; **PATH-02 re-path notification primitive via Plan 02-02** — `GridManager.OnGridChanged` event + `RaiseGridChanged()` emitter added; behavioral verification deferred to Plan 02-03 subscription + Plan 02-04 emit wiring + Plan 02-06 checkpoint; **PATH-01/02/03/04 wired on the Unit side via Plan 02-03** — `Unit.MoveTo` consumes `Pathfinder.FindPath` (cell-by-cell lerp), `OnGridChanged` re-path subscription (OnEnable/OnDisable), Polish no-path warning, PATH-04 invariant enforced (no `FindPath` in `Update()`); PATH-02 becomes fully observable after Plan 02-04 emit wiring; play-mode behavioral verification deferred to Plan 02-06 checkpoint)
- **Plan 01-02 duration:** 1.6 min (3 tasks, 3 files)
- **Plan 01-03 duration:** 2.6 min (4 tasks, 5 files created, 1 modified)
- **Plan 01-04 duration:** 1.6 min (1 task, 1 file modified)
- **Plan 01-05 duration:** 2.5 min (3 tasks, 3 files created)
- **Plan 01-06a duration:** 3.1 min (2 tasks, 1 file created, 1 modified)
- **Plan 02-01 duration:** 1.1 min (1 task, 1 file created)
- **Plan 02-02 duration:** 0.7 min (1 task, 1 file modified)
- **Plan 02-03 duration:** 2.7 min (1 task, 1 file modified)
- **Plan 02-04 duration:** 1.4 min (2 tasks, 2 files modified)
- **Plan 02-05 duration:** 2.5 min (2 tasks, 1 file created, 1 modified)

## Roadmap Snapshot

| Phase | Goal | Reqs | Status |
|-------|------|------|--------|
| 1. Jednostki + Refactor Event Frameworka | Fizyczne GameObjects + extensible event system | 7 | Not started |
| 2. Pathfinding | BFS/A* na grid, omija budynki | 4 | Not started |
| 3. Walka + HP Cytadeli | HP/damage/melee/death + Cytadela HP | 6 | Not started |
| 4. Koszary + Rekrutacja | Wojownik = mieszkaniec przypisany do Koszar | 4 | Not started |
| 5. AI Wroga + Raid Event | Spawn z krawędzi, target Cytadela, manual+auto trigger | 11 | Not started |
| 6. Behavior Cywili | Hide jeśli wojownicy, defend jeśli nie | 4 | Not started |
| 7. UI Raidu + Game Over | HUD raidu, HP bar Cytadeli, Game Over screen | 7 | Not started |
| 8. Enemy Types | 3 typy wrogów (Wilk/Łucznik/Miecznik) jako EnemyData SO | 4 | Not started |
| 9. Ranged Combat | Łucznicy strzelają z dystansu (range 4) | 3 | Not started |
| 10. Day/Night Cycle | Cykl 3min dzień + 1.5min noc, tint, HUD | 4 | Not started |
| 11. Daily Workforce Routine | Wszyscy śpią nocą, produkcja staje, raid wybudza wojowników | 5 | Not started |
| 12. Training & Levels | Klik Koszar → chleb → wojownicy +1 lvl (1-3) | 4 | Not started |
| 13. Balance & Integration Test | Wszystkie systemy razem, FPS check, edge cases | 2 | Not started |
| Phase 02 P01 | 1.1min | 1 tasks | 1 files |
| Phase 02 P02-02 | 0.7min | 1 tasks | 1 files |
| Phase 02 P03 | 2.7min | 1 tasks | 1 files |
| Phase 02 P04 | 1.4min | 2 tasks | 2 files |
| Phase 02 P05 | 2.5 | 2 tasks | 2 files |

### Phase 1 Plan Progress

| Plan | Goal | Status | Duration |
|------|------|--------|----------|
| 01-01-grid-manager-instance | GridManager.Instance + unit occupancy (Wave 0) | DONE (48778de) | 1.1min |
| 01-02-event-strategy-refactor | GameEventSystem refactor to Strategy (Wave 1) | DONE (6e41a81, cf8e764, 17e790a) | 1.6min |
| 01-03-unit-system | Unit / Civilian / Warrior / Enemy + UnitSpawner (Wave 1) | DONE (51dabd8, 2eafd33, ae43865, cb5bf4b) | 2.6min |
| 01-04-production-callsite-typed | ProductionBuilding uses IsActive<DroughtEvent>() (Wave 2) | DONE (3d4a8c6) | 1.6min |
| 01-05-debug-spawn-ui | Runtime "Wywołaj raid" button + Editor menu + hot-keys (Wave 2) | DONE (e632211, eecd7ab, 6eb36e1) | 2.5min |
| 01-06a-manual-checklist-artifact | Manual checklist deliverable (Wave 3) | DONE (c7fa907, 2767059) | 3.1min |
| 01-06b-human-verify-checkpoint | Final human verify checkpoint (Wave 3) | DONE (user PASS 2026-05-29) | — |

### Phase 2 Plan Progress

| Plan | Goal | Status | Duration |
|------|------|--------|----------|
| 02-01-pathfinder-astar | Static A* FindPath over logical square grid (Wave 1) | DONE (79ab39f) | 1.1min |
| 02-02-gridmanager-event | GridManager.OnGridChanged static event + RaiseGridChanged (Wave 1) | DONE (e243a7f) | 0.7min |
| 02-03-unit-path-following | Unit refactor: path-following lerp consuming Pathfinder.FindPath | DONE (9d0f9ce) | 2.7min |
| 02-04-repath-wiring-test-harness | BuildingSystem emit + RaidButtonHandler opposite-edge target | DONE (3513bab, 7a3d4d4) | 1.4min |
| 02-05-manual-checklist-artifact | 02-MANUAL-CHECKLIST.md (PATH-01..04) + 02-VALIDATION.md per-task map | DONE (ecf9ee5, 02f0478) | 2.5min |
| 02-06-human-verify-checkpoint | Phase 2 final human verify checkpoint | Not started | — |

## Accumulated Context

### Decisions Made (from PROJECT.md "Key Decisions")

- Fizyczne GameObject jednostki (nie abstrakcja) — user chce widzieć walkę
- Wojownik = mieszkaniec **przypisany do Koszar** (jak Zbieracze do Pola Zboża) — siedzi wewnątrz dopóki nie ma raidu
- Trening za chleb (1 chleb = 1 poziom dla całej Koszary) — motywuje łańcuch Pole→Młyn→Piekarnia
- Levels wojowników 1-3 (1=base, 2=+20%, 3=+50% HP/damage)
- Koszary jako nowy budynek (modular) — decyzja "ekonomia vs obrona"
- Spawn raidu hybrid: manualny przycisk + auto-losowy z eskalacją
- Cytadela pada → Game Over (restart sceny)
- Behavior cywili: hide z wojownikami, defend bez nich, defend gdy ostatni padnie
- 3 typy wrogów (Wilk fast/Łucznik ranged/Miecznik tank)
- Łucznik = ranged 4 komórki, instant hit, visual line
- Cykl dzień 3min / noc 1.5min, ciemny tint nocą
- W nocy wszystko śpi (produkcja staje, jednostki w budynkach), raid możliwy ale wybudza wojowników
- Refactor `GameEventSystem` na Strategy (BaseGameEvent + DroughtEvent/RaidEvent)
- Własny pathfinding BFS/A* zamiast NavMesh
- Defense Loop = jeden milestone (raid + day/night + training + types łączone)
- M4 (building upgrades Koszar tier 2/3) **odsunięte do v2** — user explicit decision
- Komunikacja PL, identyfikatory mixed PL/EN

### Phase 1 — Locked decisions from /gsd:discuss-phase 1 dialogue (przed scope expansion)

- Movement: Linear lerp 0.6s/cell
- Event framework: Strategy (BaseGameEvent + subclassy)
- Susza po refaktoryzacji: 1:1 identyczne (120s, regression-free)
- Spawn UX: hybrid — 1 przycisk runtime "Wywołaj raid" (spawn N wrogów na krawędzi bez AI) + editor menu Tools (Spawn Civilian/Warrior/Enemy at Mouse)
- Pomysł sezonowy "Susza bez timera" → przeniesiony do v2

### Phase 1 — Decisions from execution (Plan 01-01, Wave 0)

- **GridManager.Instance singleton** — scene-local pattern matching `GameEventSystem.Instance` (no `DontDestroyOnLoad`). `Awake()` only sets `Instance`; `Start()` keeps all existing init (occupiedCells alloc, grid drawing, camera bounds) — guarantees zero regression in init order.
- **Unit occupancy storage** — `Dictionary<Vector2Int, Unit>` in `GridManager` (separate from `bool[,] occupiedCells` for buildings). Chose Dictionary over `bool[,]` for O(1) `GetUnitAt(cell)` lookup needed in Phase 3 combat targeting.
- **Forward declaration placeholder for Unit** — `internal abstract class Unit : MonoBehaviour { }` at bottom of `GridManager.cs` (line 218). Marked `internal` so it's not part of public API; **Plan 03 Task 3.4 will DELETE it** when creating real `Assets/Scripts/Units/Unit.cs`. Documented in code comment.
- **RegisterUnit overwrite policy** — `LogWarning` (Polish message) but allow overwrite, rather than throwing or refusing. Defensive: race conditions or teleports get visible console signal without crashing the scene.

### Phase 1 — Decisions from execution (Plan 01-02, Wave 1)

- **Legacy public fields → computed read-only properties** — `isEventActive` / `currentEventName` / `eventTimeRemaining` exposed as expression-bodied get-only properties backed by `activeEvents` dictionary. Avoids dual-write hazard. Old inspector-serialized values from `GameScene.unity` become harmless orphans (per RESEARCH §"Runtime State Inventory").
- **Susza-specific log content lives inside `StartEvent<T>` via runtime is-check** — `if (newEvent is DroughtEvent) Debug.Log("SUSZA rozpoczęta! ...")` else generic `$"{DisplayName} rozpoczęta!"`. Keeps the verbatim Polish UX string for Susza without polluting `DroughtEvent` with framework/log concerns; lets future events get a sensible default for free.
- **`StartDrought()` preserved as 1-line wrapper** — `public void StartDrought() => StartEvent<DroughtEvent>();`. Scene asset `GameScene.unity:4134` binds `m_MethodName: StartDrought` by string; renaming would silently break the in-game button. The plan's RESEARCH §"Pitfall 1: scene binding preservation" called this out explicitly.
- **UTF-8 file encoding (MEDIUM-1 fix)** — old `GameEventSystem.cs` was Windows-1250, so runtime logs displayed mangled Polish characters (`SUSZA rozpocz?ta!`). New file written as UTF-8 (verified at byte level: `ż` = `0xC5 0xBC`). Accepted per D-08 — log SEMANTICS preserved, only the glyph display improves.
- **Update() loop uses defensive iteration even though EVT-06 guarantees Count ≤ 1** — `foreach + toEnd capture + break` instead of assuming single entry. Future-proofs for multi-event without restructuring; pattern is cheap because Count is normally 0 or 1.

### Phase 1 — Decisions from execution (Plan 01-03, Wave 1)

- **Update-based lerp over Coroutine (D-02 + Pitfall 5)** — `moveT += Time.deltaTime / secondsPerCell` inside `Update()`. Survives `Time.timeScale = 0` (ESC pause) and naturally pauses when GameObject is disabled (Phase 11 sleeping units + Phase 6 cywile-w-domach mechanics rely on this). Coroutines silently `StopCoroutine` on disable and don't resume on re-enable.
- **Per-tick UpdateSortingOrder mid-lerp** — `spriteRenderer.sortingOrder` is a cheap int assignment. Recomputing during the lerp gives smooth iso depth ordering as a unit crosses diagonals instead of snapping at cell boundaries. Formula: `1000 + (gridWidth + gridHeight) - (gridX + gridY)`. Constant 1000 puts units unconditionally above buildings (sortingOrder=0 default).
- **MoveTo blocks only on buildings in Phase 1 (UNIT-05)** — unit-vs-unit overlap deferred to Phase 2 pathfinding. The `unitOccupancy` dict still gets registered at Initialize + post-move tick so Phase 2 can query "cells to avoid". Phase 1 manual test: two units on same cell technically possible if both spawn there — RegisterUnit logs warning + overwrites (Plan 01-01 decision).
- **Subclass HP set in overridden Awake() AFTER base.Awake(), NOT in Initialize()** — Awake runs at `AddComponent<T>` time; base.Awake caches SpriteRenderer; subclass then writes maxHP/currentHP. This guarantees the subclass-specific value wins for runtime-spawned units regardless of inherited `[SerializeField] public int maxHP = 10` defaults from Unit. Initialize() runs after Awake — too late if a prefab path ever bypasses it.
- **Mid-move re-MoveTo restarts lerp from `transform.position`, not the cached cell center** — `startWorldPos = transform.position; moveT = 0f` on each call. A unit halfway from (5,5) to (5,6) that gets MoveTo(8,8) smoothly slides from its current world position toward (8,8) — no teleport back to (5,5).
- **UnitSpawner adds SpriteRenderer BEFORE AddComponent<T>** — Unit.Awake() runs at `AddComponent<T>` and caches `GetComponent<SpriteRenderer>()`. If SR is added after T, base.Awake caches null and Initialize's `spriteRenderer.color = UnitColor` + UpdateSortingOrder silently no-op.
- **Cached static Sprite + per-unit SpriteRenderer.color tint** — one Sprite allocation total; white 32x32 texture loaded once on first Spawn. Color differentiation entirely via `spriteRenderer.color = UnitColor` in Unit.Initialize. FilterMode.Point matches GridDebugDisplay's crisp-pixel convention.
- **Forward-declaration placeholder deletion (Task 3.4)** — Plan 01-01's `internal abstract class Unit : MonoBehaviour { }` at GridManager.cs:218 (marked `internal` so it doesn't conflict with the new `public abstract` Unit) is REMOVED. GridManager.cs ends at line 213 with the GridManager class closing brace. `Dictionary<Vector2Int, Unit>` + RegisterUnit/UnregisterUnit/GetUnitAt now resolve to the real public Unit class — assembly-level symbol resolution.

### Phase 1 — Decisions from execution (Plan 01-04, Wave 2)

- **Outer `GameEventSystem.Instance != null` null guard preserved.** Two-step legacy check was `Instance != null && isEventActive`; collapsed to `Instance != null && IsActive<DroughtEvent>()`. Removing the outer null guard would be more aggressive than the plan — defensive against scene-load order issues stays.
- **Nested ifs collapsed into single typed call.** Old `if (isEventActive) { if (currentEventName == "Susza") { ... } }` became `if (IsActive<DroughtEvent>()) { ... }`. Net: one less brace pair, indentation level decreased by 1 for the Pole/Zbieracze body. Semantically tighter — `Dictionary.ContainsKey(typeof(DroughtEvent))` is true iff DroughtEvent specifically is active, vs old `isEventActive` which would be true for ANY future event.
- **MEDIUM-1 encoding normalization as a free side-effect.** Original `ProductionBuilding.cs` was Windows-1250 (Polish chars in comments + Debug.Log strings stored as single-byte 0x9C/0x9F/etc.). Write tool emits UTF-8 by default — new file has Polish multi-byte UTF-8 sequences (`ą` = `0xC4 0x85`, `ż` = `0xC5 0xBC`, etc.) verified via Node.js byte read. Polish glyphs in Unity Console + `Debug.Log` now display correctly. Same pattern Plan 01-02 applied to GameEventSystem.cs.
- **Used Write (full rewrite) instead of Edit (targeted patch).** Original file's Win-1250 Polish chars surface as mojibake when Read decodes them as UTF-8. An Edit `old_string` would have to specify mangled glyphs, which is brittle. Full rewrite with correctly-transcribed Polish characters achieves both functional change AND encoding normalization in one atomic step, exactly as the plan's ENCODING NOTE called out.
- **Comment updated with EVT-01 breadcrumb.** Plan instruction: "Comment updated to reference EVT-01 (helpful breadcrumb for future maintenance)". `// Sprawdź czy jest Susza i budynek jest podatny` → `// Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)`. Inner comment `// Pole Zboża i Zbieracze nie produkują podczas Suszy` preserved verbatim.

### Phase 1 — Decisions from execution (Plan 01-05, Wave 2)

- **D-10 camera-center spawn fallback for Editor MenuItems** — `Event.current.mousePosition` is null when MenuItems are invoked from the menu bar (no SceneView mouse-over context). Used `Screen.width/2, Screen.height/2` → `grid.ScreenToGrid` as the simple always-works choice; documented limitation in the class header. True mouse-cursor spawn is the runtime hot-keys path (DebugSpawnInput).
- **Runtime cloning of DroughtTestButton over GameScene.unity YAML edits.** Scene asset is binary YAML — editing risks breaking the existing button's persistent listener serialization, layout anchoring, and other refs. `GameObject.Find("DroughtTestButton")` (uniquely named in scene) + `Instantiate(source, source.parent)` produces a sibling clone with the exact same RectTransform + Image + child TMP, then we offset `anchoredPosition += buttonOffset` to lay it just below the original.
- **HIGH-2 PERSISTENT-LISTENER FIX: REPLACE the entire `onClick` UnityEvent instead of calling `RemoveAllListeners()`.** Unity's `UnityEvent.RemoveAllListeners()` only removes RUNTIME-added listeners (via `AddListener`); the PERSISTENT bindings in `m_PersistentCalls` (serialized in scene YAML) are deep-copied by `Instantiate` and SURVIVE that call. The only way to drop them at runtime is full reassignment: `btn.onClick = new Button.ButtonClickedEvent();` Without this fix, clicking "Wywołaj raid" would ALSO trigger `StartDrought()` — a silent regression. Plan's acceptance criteria explicitly grep for the buggy approach (`RemoveAllListeners` count = 0) AND the correct fix (`btn.onClick = new Button.ButtonClickedEvent()` count = 1) to prevent regression.
- **`FindFirstObjectByType<GridManager>` (Unity 6 preferred, Pitfall 7) in new code only.** Did NOT touch existing `FindObjectOfType` usages in BuildingDataCreator/GridDebugDisplay — those are out of scope for this plan (Rule 4 boundary). New file uses the modern API; legacy files keep their existing pattern until a dedicated cleanup phase.
- **Validate callback pattern: 3 separate `[MenuItem(path, true)]` attributes targeting the same `ValidateSpawn()` method.** Unity disables menu items if the validator returns false, gracefully greying them out. Inside `SpawnAtCameraCenter` we ALSO check `Application.isPlaying` defensively — even if Unity's validator is bypassed somehow, the dialog `"Spawn niedostępny"` fires.
- **DebugSpawnInput NOT in `Editor/` folder — ships with builds.** Acceptable for a debug-mode helper; user can disable the GameObject for release. Legacy `Input.GetKeyDown` / `Input.mousePosition` work in Unity 6 alongside the New Input System (`InputSystemUIInputModule` on EventSystem). Avoids requiring an InputAction asset for a 3-keybind debug helper.
- **Triple-path spawn converges on `UnitSpawner.Spawn<T>`** — single chokepoint for UNIT-05 enforcement. Editor MenuItem (camera-center), runtime cloned button (random edge cell), hot-keys (mouse cursor) — all three ride on the same factory which logs Polish warning + returns null on building-occupied cells.
- **`enemyCount=4` default (within D-09 spec of 3-5)** + **`buttonOffset=(0,-60)` default** — SerializeField for user tuning during balance testing without code changes.

### Phase 1 — Decisions from execution (Plan 01-06a, Wave 3)

- **Goal-backward closure as the WHAT-and-HOW** — 5 ROADMAP success criteria became 5 Criterion sections in `01-MANUAL-CHECKLIST.md`, then those criteria traced back into 15 concrete rows of the per-task verification map in `01-VALIDATION.md`, then all 7 sign-off checkboxes flip to `[x]` + `nyquist_compliant: true`. Single direction of closure: roadmap → checklist → per-task map → sign-off. No ad-hoc verification logic; every entry traces both directions.
- **One-time Inspector attach pattern, NOT scene YAML edit** — The Prep section of `01-MANUAL-CHECKLIST.md` directs the verifier to `Add Component → RaidButtonHandler / DebugSpawnInput → defaults → Save scene` on any GameObject in GameScene. This is Unity-native; binary YAML edits would risk breaking serialization of the original "Wywołaj suszę" button + its persistent listener. Plan 01-05 designed the components to be drop-in (no required SerializeField wiring beyond defaults).
- **HIGH-2 anti-regression check embedded INSIDE Criterion 1, not as a separate section** — Verifier checking "raid button spawns enemies" in the same step confirms "no SUSZA log appears, no HUD timer, ResourceManager.zboze still increments". Co-located ⇒ impossible to skip. Separate "Anti-regression" section could be missed during play-mode test.
- **MEDIUM-1 UTF-8 encoding note framed as IMPROVEMENT not REGRESSION** — Criterion 4 explicitly states the prior Windows-1250 mangled glyphs (`SUSZA rozpocz?ta!`) are NOW fixed by UTF-8 source files. Per D-08 the log SEMANTICS were preserved (button click → produces equivalent message), only the glyph display improved. Avoids the verifier mis-flagging UTF-8 chars as "different from baseline = regression".
- **Per-task map uses `| 01-XX / N.M |` Task ID format** — Matches existing ROADMAP/STATE Plan vs Task ID convention. 15 rows cover every task across plans 01-01..01-06b including the two artifact-only tasks (6a.1 + 6a.2) and the final checkpoint task (6b.1). No TBD remains.
- **Backtick-free Approval line in 01-VALIDATION.md** — Original used `` `/gsd:verify-work` `` with backticks; future Edit-tool re-runs of the same OLD_STRING could mis-tokenize. Replaced with plain text: "planner-filled — awaiting /gsd:verify-work human play-mode confirmation." Functional info identical, edit-tool-safe.
- **`state add-decision` gsd-tool incompatible with this STATE.md format** — STATE.md uses "### Decisions Made" + per-plan execution decision sections (one per plan); `state add-decision` looks for a single "Decisions" header it cannot find. Documented decisions inline in this section instead of via the tool — both `state update-progress` and `state record-metric` worked (the metric was written into the wrong table at first which I cleaned up). Not a blocker for future plans; the format choice predates the tool.

### Phase 2 — Decisions from execution (Plan 02-01, Wave 1)

- **`Assets/Scripts/Pathfinding/Pathfinder.cs` is a stateless `public static class`** with `public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)`. New `Pathfinding/` domain folder (matches flat `<Domain>/` convention). Consumes `GridManager.Instance.IsCellOccupied` (walkability) + `GetGridWidth()/GetGridHeight()` (bounds) only — no other state.
- **Linear-scan open list over `System.Collections.Generic.PriorityQueue`** — RESEARCH Open Question 1 (LOW confidence it resolves under Unity 6 scripting runtime). Linear scan over a small open list is fast enough for 2500 cells / typical <100-node open sets and is guaranteed to compile. Verified: grep `PriorityQueue` = 0.
- **NO isometric math in the algorithm (Pitfall 1)** — the grid is logically square; iso is render-only (`GridManager.GridToWorld`, used by `Unit`, never `Pathfinder`). Verified: grep `GridToWorld|WorldToGrid|transform|ScreenToGrid` = 0 in Pathfinder.cs. Neighbors of `(x,y)` are the 8 cells `(x±1, y±1)`.
- **A\* with octile heuristic, integer costs (ortho=10 / diag=14)** — `h = 10*(dx+dy) - 6*min(dx,dy)`. Integer costs avoid float `==` drift in open-set comparisons; admissible+consistent → optimal path, no node re-opening.
- **Corner-cutting prevention (D-01)** — a diagonal move `(x,y)→(x+dx,y+dy)` is allowed ONLY if BOTH shoulder cells `(x+dx,y)` and `(x,y+dy)` are non-building (`IsCellOccupied`). The shoulder check uses building occupancy, NOT the goal exemption — a unit cannot squeeze diagonally past a building even toward the goal (Pitfall 2). Verified: both `IsCellOccupied(current.x + d.x, current.y)` and `IsCellOccupied(current.x, current.y + d.y)` present.
- **Goal-cell exemption (D-07)** — `bool isGoal = n == goal; if (!isGoal && grid.IsCellOccupied(n.x,n.y)) continue;` The goal may lie on an occupied cell (forward-compat for Phase 11 worker-to-workplace); only INTERMEDIATE nodes must be non-building.
- **Nearest-reachable fallback (D-06 / PATH-03)** — track lowest-heuristic-to-goal explored node (`bestNode`/`bestH`); when the open set empties without reaching the goal, return `Reconstruct(cameFrom, bestNode)`. NEVER `return null`, NEVER `throw`. If `bestNode == start`, Reconstruct yields an empty list → caller (Plan 02-03 `Unit.ComputePath`) stops + logs the Polish warning.
- **Path contract: start-EXCLUSIVE, goal-INCLUSIVE.** `path[0]` = first cell to step into; `start == goal` or out-of-bounds goal => empty list. The Polish no-path warning string lives in `Unit.ComputePath` (Plan 02-03), NOT in Pathfinder — this file has zero Polish strings (UTF-8 written by Write tool regardless).
- **`state advance-plan` incompatible with this STATE.md "Plan: N of M" format** — same finding as Plan 01-06a: the tool expects a "Current Plan / Total Plans in Phase" header it cannot parse here. Advanced the Current Position block manually instead. `state update-progress`, `state record-metric`, `state record-session`, `roadmap update-plan-progress`, and `requirements mark-complete` all worked.

### Phase 2 — Decisions from execution (Plan 02-02, Wave 1)

- **STATIC event over instance event (RESEARCH Pattern 4)** — `public static event Action OnGridChanged` lives on `GridManager`. There is exactly one grid, and units must be able to subscribe without holding a `GridManager` reference (Plan 02-03 `Unit.OnEnable` subscribes statically). The event fires only on rare discrete player actions (building placed/removed), so there is zero per-frame cost — chosen over a polled dirty-flag which would add per-frame work for every unit for no benefit.
- **Null-conditional emitter `=> OnGridChanged?.Invoke()`** — static expression-bodied method. The `?.Invoke()` guarantees no NullReferenceException when there are zero subscribers (e.g. before any `Unit` subscribes, or after all units die). Required by the plan; matches RESEARCH Pattern 4.
- **Members placed immediately after `Instance` property** — sits with the other static surface at the top of the class, keeping the static API grouped. Purely additive; no existing method touched (grep-confirmed: `IsCellOccupied`, `SetCellsOccupied`, `GridToWorld`, `RegisterUnit/UnregisterUnit/GetUnitAt/IsCellOccupiedByUnit`, `GetGridWidth/GetGridHeight`, `unitOccupancy` dict all byte-intact).
- **NO emit call in this plan (Pitfall 6 deferred to 02-04)** — `RaiseGridChanged()` is defined but never called inside GridManager. The emit call sites (`BuildingSystem.PlaceBuilding/RemoveBuilding/PlaceCitadel`, immediately AFTER `SetCellsOccupied(...)` so subscribers see fresh occupancy) are owned by Plan 02-04. The `Unit` subscription is owned by Plan 02-03. Grep confirmed exactly 1 occurrence of `RaiseGridChanged()` = the definition itself.
- **UTF-8 preserved via targeted Edit (Pitfall 8 — ASCII-only edits)** — the two additions are pure ASCII; used the Edit tool (not Write) so the rest of the file's UTF-8 bytes (Polish comments/strings like `ż` = 0xC5 0xBC) stayed byte-identical. Verified no BOM, multibyte sequences intact, length 6313 → 6690 (+377 bytes).

### Phase 2 — Decisions from execution (Plan 02-03, Wave 2)

- **sqrt(2) diagonal step duration (D-02 discretion resolved)** — `stepDuration = secondsPerCell * (diagonal ? 1.41421356f : 1f)`. A diagonal cell-step covers √2× the world distance of an orthogonal step, so scaling its duration by √2 keeps apparent speed uniform (no visible speed-up on diagonals). Matches the Pathfinder integer cost model (ortho=10 / diag=14 ≈ 10√2). Diagonal detected by `(next.x != gridX) && (next.y != gridY)` against the unit's CURRENT cell (Pitfall 7).
- **Removed both Phase 1 `MoveTo` early guards** — (1) the `target == current cell` early-out is now handled by `FindPath` returning an empty list (same graceful-stop code path); (2) the `IsCellOccupied(target) → "cel zajęty przez budynek" warning + return` building-block guard is GONE because D-07 allows an occupied cell as the goal (Phase 11 worker-to-workplace forward-compat) and D-06 supplies the nearest-reachable fallback. Re-adding either would double-handle and re-introduce the Phase 1 limitation. The new `brak ścieżki do …` warning is the single graceful-failure signal.
- **Symmetric static-event subscription (Pitfall 4)** — `OnEnable() { GridManager.OnGridChanged += HandleGridChanged; }` / `OnDisable() { … -= … }`. Prevents the static-event leak + NRE-on-destroyed-unit. `HandleGridChanged()` early-returns if `!hasTarget`, else re-paths via `ComputePath(finalTarget)` from the unit's CURRENT logical cell to its remembered destination — NOT next cell, NOT teleport. Smoothness preserved because `BeginStep()` always sets `startWorldPos = transform.position`.
- **PATH-04 invariant enforced structurally** — `Pathfinder.FindPath` is called ONLY inside `ComputePath` (reached from `MoveTo` and `HandleGridChanged`); `Update()` contains zero `FindPath` calls. Re-path is event-triggered (rare discrete player build/remove actions), never per-frame. Grep-confirmed: single `FindPath` occurrence at line 85, well above `Update()` (L117-148).
- **Four Phase 1 invariants carried forward verbatim** — Update-based lerp (not Coroutine; survives `timeScale=0`, pauses on disable), per-tick `UpdateSortingOrder()` mid-lerp, `unitOccupancy` Unregister→update gridX/gridY→Register swap on EVERY cell arrival (not just final dest), and no-teleport-on-(re)target via `startWorldPos = transform.position`. `Awake/Initialize/UpdateSortingOrder/OnDestroy/secondsPerCell` byte-identical.
- **Full-file UTF-8 verified at byte level** — only Polish chars in the file are in the added warning string; confirmed `ś`=C5 9B, `ż`=C5 BC, `ó`=C3 B3, em-dash `—`=E2 80 94, no BOM (6489 bytes). Used targeted Edits (STEP A–D) over Write to keep unchanged regions intact.
- **Out-of-scope `.meta` tracking gap logged (NOT fixed)** — `git status` showed many pre-existing untracked Unity `.meta` files (`Unit.cs.meta` + sibling unit/event/UI metas) from Plans 01-02/03/05, plus unrelated `GameScene.unity` + TMP font editor-session churn. Not produced by this task. Logged to `.planning/phases/02-pathfinding/deferred-items.md` for a future `chore` housekeeping commit; only `Unit.cs` staged (scope boundary).
- **STATE/ROADMAP tool quirks (same as prior plans)** — `state record-metric` appends its row to the "Roadmap Snapshot" table (`Phase 02 P03`) rather than Performance Metrics; the `Plan 02-03 duration` line + Plan Progress table row were updated manually. `state update-progress` (→77%), `state record-session`, `roadmap update-plan-progress`, and `requirements mark-complete` (PATH-04 newly checked; PATH-01/02/03 already complete from prior plans) all worked.

### Phase 2 — Decisions from execution (Plan 02-04, Wave 2)

- **Targeted ASCII-anchored Edits over full UTF-8 rewrite for BuildingSystem.cs (Win-1250).** The 3 new lines are pure ASCII and each `SetCellsOccupied(...)` anchor line is itself ASCII, so targeted Edits matched cleanly without including any mojibake in `old_string` — avoiding the Phase 1 trap. Result: the file's Windows-1250 single-byte Polish glyphs stayed byte-intact (markers 0xB3/0x9C/0xBF verified present, no BOM, +323 bytes). The Plan 01-04 full-rewrite fallback was NOT needed. A future encoding-normalization pass remains optional/out-of-scope. Same approach as Plan 02-02 took for GridManager.cs.
- **Emit-after-state-update (Pitfall 6) at all 3 SetCellsOccupied sites.** `GridManager.RaiseGridChanged();` placed on the line immediately AFTER each `SetCellsOccupied(...)`: PlaceBuilding (L128→129), RemoveBuilding (L297→298, deeper indent matched), PlaceCitadel (L420→421). Emitting AFTER occupancy update guarantees the Plan 02-03 `Unit.HandleGridChanged` subscriber re-paths against fresh state (a brand-new building is already blocking; a removed building is already freed). Static call form `GridManager.RaiseGridChanged()` (not via `gridManager` instance) for clarity, matching the Plan 02-02 static signature. Grep-confirmed: exactly 3 occurrences, each within 140 chars after a `SetCellsOccupied(` line.
- **Opposite-edge retarget replaces random-interior dest in RaidButtonHandler (UTF-8, Edit tool).** New `static Vector2Int GetOppositeEdgeCell(Vector2Int spawn, int w, int h)` is edge-aware (top↔bottom via y, left↔right via x) and placed next to `GetRandomEdgeCell`. `SpawnEnemyWave` dest is now `GetOppositeEdgeCell(edgeCell, w, h)` → enemies cross the whole map and must route around buildings (ROADMAP crit 1, strong PATH-01 test). The stale Phase-1 "may pass through buildings" comment AND the `SpawnEnemyWave` doc-comment ("random interior MoveTo") were removed/updated (that limitation was fixed by Plan 02-03). UTF-8 preserved (lossless round-trip, no BOM, `Wywołaj raid` glyph intact). Old expression `Random.Range(5, Mathf.Max(6, w - 5))` grep = 0.
- **No retry-until-empty on the opposite-edge cell.** Per plan + RESEARCH: D-07 (goal-cell exemption) allows an occupied opposite-edge target; D-06 (nearest-reachable fallback) degrades gracefully if it is unreachable. Retry logic would be unnecessary complexity.
- **STATE/ROADMAP tool quirks (same as prior plans).** `state record-metric` recorded fine; `requirements mark-complete PATH-02 PATH-01` returned `already_complete` (both checked off by Plans 02-01/02-02 — this plan made them observable end-to-end, not newly-completed); `roadmap update-plan-progress 02` (→ 4/6 summaries) and `state update-progress` (→ 85%, 11/13 plans) and `state record-session` all worked. `state advance-plan` / `state add-decision` still incompatible with this STATE.md "Plan: N of M" + per-plan-section format — Current Position block, Plan Progress table row, and this decision section updated manually (consistent with Plans 01-06a / 02-01 / 02-03).

### Phase 2 — Decisions from execution (Plan 02-05, Wave 3)

- **Goal-backward closure (same as Phase 1 Plan 01-06a)** — the 4 ROADMAP Phase 2 success criteria (ROADMAP.md L73-76) became 4 Criterion sections in `02-MANUAL-CHECKLIST.md`, which trace into 8 rows of the per-task verification map in `02-VALIDATION.md`, then the planner-satisfiable sign-off boxes flip `[x]` + `nyquist_compliant: true`. Single direction: ROADMAP → checklist → per-task map → sign-off; every entry traces both ways. The 4 criteria map 1:1 to PATH-01 (A* around buildings + corner-cutting), PATH-02 (place+remove re-path), PATH-03 (no-path → nearest-reachable + Polish warning), PATH-04 (30+ units FPS ≥ 30).
- **Autonomous markdown writes ONLY — human-verify is the SEPARATE Plan 02-06.** Per the plan objective (Phase 1 BLOCKER-1 lesson): this plan does NOT add a human-action task. Result cells + "Phase 2 ready to commit" line in the checklist + the 3 human-run sign-off boxes in `02-VALIDATION.md` are left unfilled — the user flips them during Plan 02-06's play-mode gate.
- **Per-task map = 8 rows in `| 02-XX / N.M |` Task ID format** — one per task across Plans 02-01..02-06, including the two artifact tasks (5.1 + 5.2) and the 02-06 checkpoint (6.1). Placeholder `| TBD by planner |` row replaced (grep `TBD by planner` = 0). Frontmatter flipped `status: ready`, `nyquist_compliant: true`, `wave_0_complete: true`.
- **Backtick-free Approval line (Phase 1 Plan 01-06a edit-safety decision)** — "planner-filled — awaiting /gsd:verify-work human play-mode confirmation (Plan 02-06)." Keeps future Edit-tool OLD_STRING matches stable.
- **UTF-8 verified at byte level for both files** — `brak ścieżki do` round-trips correctly (Polish `ś`/`ż`/`ó` + em-dash), no BOM (`02-MANUAL-CHECKLIST.md` 11778 bytes; `02-VALIDATION.md` 7725 bytes). Both written/edited cleanly (Write tool for the new checklist; targeted ASCII-anchored Edits for the validation file).
- **STATE/ROADMAP tool quirks (same as prior plans)** — `state record-metric` appended its row to the "Roadmap Snapshot" table (`Phase 02 P05`); `state update-progress` (→ 92%, 12/13 plans), `state record-session`, `roadmap update-plan-progress 02` (→ 5/6 summaries) all worked; `requirements mark-complete PATH-01..04` returned `already_complete` (all four checked off by Plans 02-01..04 — this plan authored the verification surface, not new functionality). `state advance-plan` / `state add-decision` still incompatible with this STATE.md "Plan: N of M" + per-plan-section format — Current Position block, Plan Progress table row, Plan 02-05 duration line, and this decision section updated manually (consistent with Plans 01-06a / 02-01 / 02-03 / 02-04).

### Open TODOs

- [x] Plan 01-01 (Wave 0: GridManager.Instance + unit occupancy) — DONE (commit 48778de)
- [x] Plan 01-02 (Wave 1: event-strategy-refactor) — DONE (commits 6e41a81, cf8e764, 17e790a)
- [x] Plan 01-03 (Wave 1: unit-system) — DONE (commits 51dabd8, 2eafd33, ae43865, cb5bf4b). **Wave 1 closed.**
- [x] Plan 01-04 (Wave 2: production-callsite-typed) — DONE (commit 3d4a8c6). EVT-01 last callsite migration sealed; grep `currentEventName ==` Assets/Scripts/ = 0 matches.
- [x] Plan 01-05 (Wave 2: debug-spawn-ui) — DONE (commits e632211, eecd7ab, 6eb36e1). **Wave 2 closed.** UnitSpawnerMenu + RaidButtonHandler (with HIGH-2 fix) + DebugSpawnInput. All three spawn paths ride on UnitSpawner.Spawn<T>.
- [x] Plan 01-06a (Wave 3: manual-checklist-artifact) — DONE (commits c7fa907, 2767059). 01-MANUAL-CHECKLIST.md (5 Criterion sections + Prep + Summary table) + 01-VALIDATION.md per-task map populated (15 rows), all 7 sign-off checkboxes flipped [x], nyquist_compliant=true, Approval line replaced.
- [x] **Wave 3 final:** Plan 01-06b (human-verify-checkpoint) — DONE (user marked PASS 2026-05-29; Phase 1 closed)
- [x] Plan 02-01 (Wave 1: pathfinder-astar) — DONE (commit 79ab39f). Static A* `Pathfinder.FindPath` over logical square grid; corner-cutting prevention (D-01), goal-cell exemption (D-07), nearest-reachable fallback (D-06/PATH-03).
- [x] Plan 02-02 (Wave 1: gridmanager-event) — DONE (commit e243a7f). `GridManager.OnGridChanged` static event + `RaiseGridChanged()` null-safe emitter (PATH-02 re-path primitive). Additive; no emit call sites yet (Plan 02-04) and no subscriber yet (Plan 02-03).
- [x] Plan 02-03 (Wave 2: unit-path-following) — DONE (commit 9d0f9ce). `Unit.MoveTo` computes a `Pathfinder.FindPath` route + follows it cell-by-cell (sqrt2 diagonal step), subscribes `OnGridChanged += HandleGridChanged` in OnEnable / `-=` in OnDisable, re-paths from current cell to `finalTarget`, Polish `brak ścieżki do …` warning on empty path (no throw). PATH-04 invariant enforced (no `FindPath` in `Update()`). All four Phase 1 invariants preserved.
- [x] Plan 02-04 (Wave 2: repath-wiring-test-harness) — DONE (commits 3513bab, 7a3d4d4). `GridManager.RaiseGridChanged()` emitted after all 3 `SetCellsOccupied` sites in BuildingSystem (place/remove/citadel; Pitfall 6 ordering; Win-1250 preserved via ASCII Edits). RaidButtonHandler retargets enemies to a random OPPOSITE-edge cell via `GetOppositeEdgeCell` (long cross-map PATH-01 test, ROADMAP crit 1). **PATH-02 now observable end-to-end (emit → 02-03 subscribe/re-path); PATH-01/02/03/04 all demonstrable in play-mode.**
- [x] Plan 02-05 (Wave 3: manual-checklist-artifact) — DONE (commits ecf9ee5, 02f0478). `02-MANUAL-CHECKLIST.md` (4 Criterion sections mapping PATH-01..04 1:1 to ROADMAP success criteria + Prep + Summary table; corner-cutting, place+remove re-path, 30+ unit FPS sub-tests; Polish `brak ścieżki do` UTF-8) + `02-VALIDATION.md` per-task map populated (8 rows, no TBD), frontmatter flipped (ready/nyquist_compliant=true/wave_0_complete=true), 3 planner sign-off boxes ticked, Approval line backtick-free.
- [ ] **Phase 2 final:** Plan 02-06 (human-verify-checkpoint) — UNBLOCKED (02-05 deliverables ready). User walks `02-MANUAL-CHECKLIST.md` all 4 criteria in Unity Play mode (incl. 30+ unit FPS) + flips Result cells / "ready to commit" line / remaining 3 sign-off boxes. Closes Phase 2.
- [ ] User play-test po każdej fazie + feedback przed kolejną (manual smoke test from Plan 01-01 + 01-02 + 01-03 + 01-04 + 01-05 acceptance criteria still pending: load GameScene → attach RaidButtonHandler + DebugSpawnInput to a GameObject → Press Play → confirm UNIT-04 lerp + UNIT-01/02/03 colored squares + HIGH-2 anti-regression (raid button does NOT trigger Susza) + UNIT-05 occupancy refusal. Wave 3 Plan 01-06b gates this.)
- [ ] Game balance numbers (HP, damage, koszty rekrutacji, długość cykli) — ustalone iteracyjnie w Phase 13

### Blockers

None.

### Notes

- Brownfield: nowy kod musi działać z istniejącymi singletonami (`ResourceManager.Instance`, `PopulationManager.Instance`, `GameEventSystem.Instance`, `GameManager.Instance`, `GameClock.Instance`)
- `BuildingData` to ScriptableObject — Koszary dodajemy jako nowy asset; podobnie `EnemyData` w Phase 8 (nowy SO pattern dla wrogów)
- Cytadela ma `canBeDestroyed=false` (gracz nie może usunąć) ale raid może ją uszkodzić — rozróżnienie ważne w Phase 3/5
- Sprite jednostek = kolorowe kwadraty + opcjonalne litery typu (W/Ł/M dla wrogów, L1/L2/L3 dla wojowników). Finalna grafika to GFX milestone (v2)
- Performance target: 50×50 grid, ~30 wrogów + ~15 obrońców jednocześnie, FPS ≥ 30
- Scope rozszerzony 2026-05-28 z 7→13 faz po dialogu z userem o pełnej wizji (Koszary z treningiem, dzień/noc, typy wrogów, ranged)

## Session Continuity

**Last session ended:** 2026-05-29T09:41:14Z (completed 02-05-manual-checklist-artifact-PLAN.md)
**Stopped at:** Phase 1/2/3/10 ukonczone; Phase 4+4.1 KOD zmergowany (scena/UI+test pending); Phase 5 zdyskutowana; roadmap zformalizowana
**Resumes at:** Phase 2 — Plan 02-06 (human-verify-checkpoint, non-autonomous). The verification deliverable is ready: `02-MANUAL-CHECKLIST.md` (4 criteria PATH-01..04 mapped 1:1 to ROADMAP) + `02-VALIDATION.md` per-task map populated (nyquist_compliant=true). User walks the checklist in Unity Play mode (incl. 30+ unit FPS) and flips Result cells; that closes Phase 2.

**To resume:**

1. Run Plan 02-06 (human-verify-checkpoint, non-autonomous): user opens Unity, walks the 4 criteria in `02-MANUAL-CHECKLIST.md` (Prep: attach RaidButtonHandler + DebugSpawnInput; then PATH-01 around-building + corner-cutting, PATH-02 place+remove re-path, PATH-03 no-path Polish warning, PATH-04 30+ unit FPS ≥ 30 via Stats panel), flips Result cells + "ready to commit" line + remaining 3 sign-off boxes in `02-VALIDATION.md`. Closes Phase 2.
3. Note: Phase 1 final checkpoint Plan 01-06b (human-verify) is still UNBLOCKED but not yet run — does not gate Phase 2 execution; user play-test pending.
4. Housekeeping (deferred, see `.planning/phases/02-pathfinding/deferred-items.md`): commit the untracked Unity `.meta` files (Unit/event/UI scripts) in a `chore` pass so GUIDs stay stable.

---
*State initialized: 2026-05-28*
*Updated 2026-05-28 after Defense Loop scope expansion (7 → 13 phases, 43 → 65 reqs)*
*Updated 2026-05-28T21:29:02Z after completing Plan 01-01 (Wave 0)*
*Updated 2026-05-28T21:35:16Z after completing Plan 01-02 (Wave 1 — event Strategy refactor)*
*Updated 2026-05-28T21:43:08Z after completing Plan 01-03 (Wave 1 — unit-system; Wave 1 closed)*
*Updated 2026-05-28T21:51:17Z after completing Plan 01-04 (Wave 2 — production callsite typed; EVT-01 last callsite sealed)*
*Updated 2026-05-29T00:01:00Z after completing Plan 01-05 (Wave 2 — debug-spawn-ui; Editor menu + raid button + hot-keys; HIGH-2 persistent-listener fix; Wave 2 closed)*
*Updated 2026-05-29T22:08:26Z after completing Plan 01-06a (Wave 3 — manual checklist artifact + validation map populated + nyquist_compliant=true)*
*Updated 2026-05-29T09:23:22Z after completing Plan 02-02 (Wave 1 — GridManager.OnGridChanged static event + RaiseGridChanged emitter; PATH-02 re-path primitive)*
*Updated 2026-05-29T09:29:56Z after completing Plan 02-03 (Wave 2 — Unit path-following refactor; consumes Pathfinder.FindPath, OnGridChanged re-path subscription, sqrt2 diagonal, Polish no-path warning, PATH-04 invariant)*
*Updated 2026-05-29T09:34:46Z after completing Plan 02-04 (Wave 2 — re-path wiring: BuildingSystem emits RaiseGridChanged() after all 3 SetCellsOccupied sites (Win-1250 preserved via ASCII Edits) + RaidButtonHandler opposite-edge retarget; PATH-02 observable end-to-end; PATH-01/02/03/04 demonstrable)*
*Updated 2026-05-29T09:41:14Z after completing Plan 02-05 (Wave 3 — manual-checklist-artifact: 02-MANUAL-CHECKLIST.md 4 criteria PATH-01..04 (1:1 with ROADMAP) + 02-VALIDATION.md per-task map populated (8 rows, no TBD), frontmatter flipped nyquist_compliant=true/ready/wave_0_complete=true; Plan 02-06 human-verify checkpoint UNBLOCKED — closes Phase 2)*
