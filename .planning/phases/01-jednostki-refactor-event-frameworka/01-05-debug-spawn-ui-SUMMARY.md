---
phase: 01-jednostki-refactor-event-frameworka
plan: 05
subsystem: ui
tags: [unity-editor, menuitem, monobehaviour, unityevent, persistent-listener-fix, hot-keys, debug-spawn]

# Dependency graph
requires:
  - phase: 01
    provides: GridManager.Instance + ScreenToGrid + unit occupancy dict (Plan 01-01)
  - phase: 01
    provides: Unit/Civilian/Warrior/Enemy + UnitSpawner.Spawn<T> single chokepoint (Plan 01-03)
provides:
  - Editor MenuItem actions Tools/Citadel/Spawn Civilian|Warrior|Enemy at Mouse (camera-center fallback)
  - Runtime-cloned "Wywołaj raid" button via RaidButtonHandler (no scene YAML edits)
  - HIGH-2 persistent-listener fix pattern (btn.onClick = new Button.ButtonClickedEvent()) for future cloned UnityEvent buttons
  - Hot-keys 1/2/3 spawn Civilian/Warrior/Enemy at mouse cursor (DebugSpawnInput)
  - All 3 spawn paths converge on UnitSpawner.Spawn<T> (UNIT-05 occupancy enforcement consistent)
affects: [01-06a, 01-06b, phase-05-raid-event, phase-04-koszary]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Editor folder convention + #if UNITY_EDITOR guard for build exclusion (mirrors BuildingDataCreator)"
    - "MenuItem validate callback pattern ([MenuItem(\"path\", true)] returning Application.isPlaying)"
    - "Runtime button cloning via Instantiate(source, source.parent) instead of scene YAML edits"
    - "UnityEvent persistent-listener drop: REPLACE entire onClick with new ButtonClickedEvent (RemoveAllListeners is insufficient)"
    - "Hot-key debug input via Legacy Input system (Input.GetKeyDown / Input.mousePosition) — works alongside Input System"

key-files:
  created:
    - "Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs (71 lines — 3 MenuItem actions + camera-center spawn helper)"
    - "Assets/Scripts/UI/RaidButtonHandler.cs (125 lines — Awake clones DroughtTestButton + SpawnEnemyWave + GetRandomEdgeCell)"
    - "Assets/Scripts/Units/DebugSpawnInput.cs (51 lines — Update reads keys 1/2/3 + SpawnAtMouse<T>)"
  modified: []

key-decisions:
  - "Camera-center spawn fallback for Editor MenuItems (D-10) instead of SceneView OnGUI integration — Event.current.mousePosition is null in menu-bar callbacks; viewport center via Screen.width/2 → grid.ScreenToGrid is the simpler always-works choice."
  - "Runtime cloning of DroughtTestButton via GameObject.Find + Instantiate(source, source.parent) instead of editing GameScene.unity YAML. Avoids fragile binary-scene-asset mutations + makes the raid button a code-only addition the user can opt-in via Inspector AddComponent."
  - "HIGH-2 fix: replace entire onClick UnityEvent with new Button.ButtonClickedEvent() instead of RemoveAllListeners(). Persistent (serialized) listeners live in m_PersistentCalls and survive RemoveAllListeners — the only runtime drop is full UnityEvent reassignment. Without this fix the raid button would ALSO trigger StartDrought."
  - "FindFirstObjectByType<GridManager> in new code (Unity 6 preferred per Pitfall 7) instead of deprecated FindObjectOfType. Did not touch existing FindObjectOfType usages in BuildingDataCreator/GridDebugDisplay (out of scope for this plan)."
  - "Validate callback pattern: 3 separate [MenuItem(path, true)] attributes targeting the same ValidateSpawn() method — Unity gracefully greys-out menu items in Editor mode. Defensive EditorUtility.DisplayDialog inside SpawnAtCameraCenter is a fallback in case the validator is bypassed by Unity internals."
  - "DebugSpawnInput NOT in Editor/ folder — it ships with builds (acceptable for a debug-mode tool; user can disable the GameObject for release). Legacy Input.GetKeyDown is fine in Unity 6 alongside InputSystemUIInputModule."
  - "buttonOffset Vector2(0, -60) default places raid button BELOW the Susza button (both anchored top-right). Configurable via SerializeField for user repositioning."
  - "enemyCount=4 default (within D-09 spec of 3-5). SerializeField allows user tuning during balance testing."

patterns-established:
  - "Editor MenuItem with validate callback: use [MenuItem(path)] + [MenuItem(path, true)] returning a bool. Compatible with Unity's standard menu disabling UX."
  - "Runtime UI button cloning: when scene UI has a persistent UnityEvent listener (e.g., StartDrought), Instantiate copies the binding. To drop it, REASSIGN the UnityEvent — do NOT use RemoveAllListeners."
  - "Triple-path spawn (Editor menu + Runtime button + Hot-keys) converging on a single static factory (UnitSpawner.Spawn<T>) — guarantees UNIT-05 occupancy check applied uniformly."

requirements-completed: [UNIT-01, UNIT-02, UNIT-03, UNIT-04]

# Metrics
duration: 2.5min
completed: 2026-05-28
---

# Phase 01 Plan 05: Debug Spawn UI Summary

**Triple-path unit spawn UX (Editor MenuItem + runtime cloned "Wywołaj raid" button + hot-keys 1/2/3) with HIGH-2 persistent-listener fix preventing raid-button-triggers-Susza bug.**

## Performance

- **Duration:** 2.5 min (147 seconds)
- **Started:** 2026-05-28T21:57:13Z
- **Completed:** 2026-05-28T22:00:00Z
- **Tasks:** 3
- **Files created:** 3 (no modifications)

## Accomplishments
- Editor MenuItems `Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse` with validate callbacks (disabled outside Play mode)
- Runtime "Wywołaj raid" button cloned at Awake from DroughtTestButton — zero scene YAML edits
- HIGH-2 fix: persistent StartDrought listener dropped via UnityEvent reassignment (NOT RemoveAllListeners)
- Hot-keys 1/2/3 spawn Civilian/Warrior/Enemy at mouse cursor with full occupancy enforcement
- All three spawn entry points ride on UnitSpawner.Spawn<T> single chokepoint — UNIT-05 enforcement consistent
- Polish UX strings ("Cywil/Wojownik/Wróg", "Wywołano raid", "Wyspawnowano") with correct UTF-8 glyphs

## Task Commits

Each task was committed atomically:

1. **Task 5.1: Create Editor MenuItem actions (UnitSpawnerMenu)** - `e632211` (feat)
2. **Task 5.2: Create RaidButtonHandler — runtime-cloned raid button** - `eecd7ab` (feat)
3. **Task 5.3: Create DebugSpawnInput — runtime hot-keys 1/2/3** - `6eb36e1` (feat)

**Plan metadata:** TBD (this commit — docs: complete plan)

## Files Created/Modified

- `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` - 3 `[MenuItem]` actions + camera-center spawn helper. Uses `FindFirstObjectByType<GridManager>` (Pitfall 7), camera-center fallback (D-10), validate callbacks, Polish UX. Wrapped in `#if UNITY_EDITOR ... #endif`. Folder `Editor/` excludes from builds (belt-and-suspenders).
- `Assets/Scripts/UI/RaidButtonHandler.cs` - MonoBehaviour cloning DroughtTestButton in Awake, dropping persistent StartDrought listener via `btn.onClick = new Button.ButtonClickedEvent()` (HIGH-2), adding `SpawnEnemyWave` listener, relabeling TMP child to "Wywołaj raid". SpawnEnemyWave loops `enemyCount` times: random edge cell → UnitSpawner.Spawn<Enemy> → MoveTo random interior cell (D-09 demo lerp).
- `Assets/Scripts/Units/DebugSpawnInput.cs` - MonoBehaviour reading `Input.GetKeyDown(KeyCode.Alpha1/2/3)` in Update, converting `Input.mousePosition` via `GridManager.Instance.ScreenToGrid` into grid cell, calling `UnitSpawner.Spawn<T>`. Configurable hot-keys via SerializeField KeyCode fields.

## Decisions Made

See `key-decisions` frontmatter for the comprehensive list. Quick summary:

- **D-10 camera-center over SceneView mouse-pickup** for Editor MenuItems (mousePosition null from menu callbacks).
- **Runtime cloning over scene YAML edits** for raid button — avoids fragile binary scene mutations.
- **HIGH-2 UnityEvent reassignment** for persistent-listener drop — `RemoveAllListeners()` would leave the serialized StartDrought binding intact.
- **`FindFirstObjectByType`** in new code (Unity 6 preferred per Pitfall 7).
- **Triple validate-callback attributes** + defensive EditorUtility.DisplayDialog inside spawn method.

## Deviations from Plan

None - plan executed exactly as written.

All three tasks completed with their EXACT code blocks as specified in the plan. Every acceptance criterion grep passed on the first write. No auto-fix rules triggered. No authentication gates encountered (no external services in this plan).

## Issues Encountered

None. Plan was unambiguous — every file's full source was embedded in the `<action>` block, every acceptance criterion had a precise grep pattern, and all upstream dependencies (UnitSpawner, GridManager.Instance, Civilian/Warrior/Enemy) were already in place from Plans 01-01 and 01-03.

## User Setup Required

The plan's verification section calls out one-time MANUAL scene-attach steps via the Unity Inspector (NOT YAML edits — standard Unity workflow):

1. **Attach `RaidButtonHandler` to any GameObject in GameScene** (e.g., HUDController). Defaults `enemyCount=4`, `buttonOffset=(0,-60)` work. Save scene.
2. **Attach `DebugSpawnInput` to any GameObject in GameScene** (e.g., HUDController). Defaults (KeyCode.Alpha1/2/3) work. Save scene.

These manual steps are explicitly part of Plan 01-06a (manual-checklist-artifact) and 01-06b (human-verify-checkpoint) — Wave 3. No external service configuration required.

## Next Phase Readiness

- **Wave 2 closed.** Plans 01-04 and 01-05 done. Editor menu + raid button + hot-keys all wired and verified by grep.
- **Wave 3 unblocked:** Plan 01-06a (manual-checklist-artifact) and 01-06b (human-verify-checkpoint) can now begin. They produce the manual smoke-test checklist + human-verify gate that confirms Plan 01-03 (Unit visuals), 01-04 (Susza regression), and 01-05 (raid button + hot-keys + persistent-listener fix) all work in actual Play mode.
- **Manual play-test deferred to Wave 3 (Plan 01-06b)** — currently all acceptance is grep-based. User play-test will:
  1. Visually verify gray/blue/red 32px squares spawn correctly from MenuItem + hot-keys + raid button
  2. Confirm UNIT-04 lerp (0.6s/cell smooth motion) visible from raid button enemies and hot-key-spawned units
  3. CRITICAL anti-regression: click "Wywołaj raid" → confirm NO Susza log/timer/production-pause (HIGH-2 fix verification)
  4. UNIT-02 inspector comparison: Warrior maxHP=50 > Civilian maxHP=10
  5. UNIT-05 negative case: hot-key spawn over building cell → Polish warning in Console, no GameObject created
- **Phase 5 (Raid event runtime) prepared:** RaidButtonHandler's `SpawnEnemyWave` API is the seed pattern for the proper raid event in Phase 5. The Phase 5 RaidEvent will likely wrap/replace this button's logic but the convergence on `UnitSpawner.Spawn<Enemy>` + `MoveTo` is already established.

## Self-Check: PASSED

**Files verified:**
- FOUND: `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs`
- FOUND: `Assets/Scripts/UI/RaidButtonHandler.cs`
- FOUND: `Assets/Scripts/Units/DebugSpawnInput.cs`
- FOUND: `.planning/phases/01-jednostki-refactor-event-frameworka/01-05-debug-spawn-ui-SUMMARY.md`

**Commits verified:**
- FOUND: `e632211` (Task 5.1 — UnitSpawnerMenu)
- FOUND: `eecd7ab` (Task 5.2 — RaidButtonHandler with HIGH-2 fix)
- FOUND: `6eb36e1` (Task 5.3 — DebugSpawnInput)

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Completed: 2026-05-29*
