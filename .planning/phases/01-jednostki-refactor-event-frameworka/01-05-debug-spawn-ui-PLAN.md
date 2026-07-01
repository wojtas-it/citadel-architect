---
phase: 01-jednostki-refactor-event-frameworka
plan: 05
type: execute
wave: 2
depends_on:
  - 03
files_modified:
  - Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs
  - Assets/Scripts/UI/RaidButtonHandler.cs
  - Assets/Scripts/Units/DebugSpawnInput.cs
autonomous: true
requirements:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
requirements_addressed:
  - UNIT-01
  - UNIT-02
  - UNIT-03
  - UNIT-04
must_haves:
  truths:
    - "Editor menu items Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse exist and only run in play mode"
    - "Editor menu spawn places a unit at the cell currently centered in the SceneView camera (camera-center fallback per RESEARCH.md D-10) — Polish log confirms position"
    - "Runtime 'Wywołaj raid' button appears in-game (cloned from existing DroughtTestButton) and spawns 3-5 enemies on a random edge with MoveTo(random destination)"
    - "Clicking 'Wywołaj raid' does NOT trigger StartDrought() (persistent listener fully replaced — HIGH-2 fix)"
    - "Optional runtime debug keys 1/2/3 spawn Civilian/Warrior/Enemy under mouse cursor (DebugSpawnInput, hot-key precision)"
    - "Editor menu validation prevents click outside play mode via [MenuItem(..., true)] validate callback — shows dialog 'Spawn niedostępny'"
    - "All spawn paths use UnitSpawner.Spawn<T>(x,y) — single chokepoint for occupancy enforcement (UNIT-05) and sprite cache reuse"
  artifacts:
    - path: "Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs"
      provides: "3 MenuItem actions for editor spawning"
      contains: "[MenuItem(\"Tools/Citadel/Spawn Civilian at Mouse\")]"
    - path: "Assets/Scripts/UI/RaidButtonHandler.cs"
      provides: "Runtime in-game button: clones DroughtTestButton, relabels 'Wywołaj raid', wires SpawnEnemyWave()"
      contains: "public class RaidButtonHandler : MonoBehaviour"
    - path: "Assets/Scripts/Units/DebugSpawnInput.cs"
      provides: "Hot-key runtime spawn (keys 1/2/3) at mouse cursor for editor convenience"
      contains: "public class DebugSpawnInput : MonoBehaviour"
  key_links:
    - from: "Tools menu MenuItem"
      to: "UnitSpawner.Spawn<T>(cell.x, cell.y)"
      via: "Camera-center -> ScreenToGrid -> Spawn"
      pattern: "UnitSpawner\\.Spawn<"
    - from: "RaidButtonHandler.Awake() runtime button clone"
      to: "existing DroughtTestButton in GameScene"
      via: "GameObject.Find('DroughtTestButton') then Instantiate as sibling + offset position + relabel + REASSIGN onClick UnityEvent (drops persistent StartDrought listener)"
      pattern: "GameObject\\.Find\\(\"DroughtTestButton\"\\)"
    - from: "DebugSpawnInput.Update()"
      to: "UnitSpawner.Spawn<T>(cell.x, cell.y) at mouse"
      via: "Keys 1/2/3 + GridManager.Instance.ScreenToGrid(Input.mousePosition)"
      pattern: "GridManager\\.Instance\\.ScreenToGrid\\(Input\\.mousePosition\\)"
---

<objective>
Wire the three spawn entry points from RESEARCH.md D-09 / D-10:
1. **Editor MenuItems** (`Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse`) using camera-center spawn (D-10 simpler fallback)
2. **Runtime in-game "Wywołaj raid" button** — cloned at runtime from DroughtTestButton to avoid fragile scene asset edits
3. **Optional runtime hot-keys 1/2/3** — true mouse-cursor spawn in Play mode (DebugSpawnInput MonoBehaviour, attach to any GameObject for convenience)

Purpose: Enable manual testing of UNIT-01 (Civilian), UNIT-02 (Warrior — verify higher HP in inspector), UNIT-03 (Enemy — red), UNIT-04 (smooth lerp via hot-key 1/2/3 + click another cell to MoveTo). The raid button also exercises UNIT-04 (enemies lerp to random cell after spawn) and prepares Phase 5 trigger UX.

Output:
- NEW `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` (editor-only file, auto-excluded from builds via Unity's `Editor/` convention)
- NEW `Assets/Scripts/UI/RaidButtonHandler.cs` (runtime button cloning + raid spawn logic)
- NEW `Assets/Scripts/Units/DebugSpawnInput.cs` (runtime hot-key spawn helper)

**Design decision: NO direct edits to GameScene.unity.** Scene asset is binary YAML; editing risks breaking the existing DroughtTestButton binding and other refs. Instead, RaidButtonHandler creates its sibling button programmatically at runtime by cloning DroughtTestButton in Awake. This works because the existing button is already laid out correctly in the HUD canvas hierarchy.
</objective>

<execution_context>
- Depends on Plan 03 (Unit hierarchy + UnitSpawner)
- Wave 2 sibling: Plan 04 (ProductionBuilding callsite) — disjoint files
- Plan 06 (manual checklist) depends on this
- **User setup**: RaidButtonHandler.cs and DebugSpawnInput.cs are new MonoBehaviours that the user must attach to a GameObject in GameScene to take effect. The plan covers code creation; manual scene-attachment instructions are in the verification section. (Two minor manual scene edits via the Unity Inspector — NOT scene YAML edits — which is the project's normal workflow.)
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@Assets/Scripts/Units/Unit.cs
@Assets/Scripts/Units/UnitSpawner.cs
@Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs
@Assets/Scripts/Grid/GridManager.cs

<interfaces>
<!-- UnitSpawner API from Plan 03 -->
- public static T Spawn<T>(int gridX, int gridY) where T : Unit  // Returns null if cell occupied or grid null

<!-- Unit subclasses from Plan 03 -->
- Civilian (gray, HP=10)
- Warrior  (blue, HP=50)
- Enemy    (red,  HP=20)

<!-- GridManager API from Plan 01 -->
- public static GridManager Instance
- public Vector2Int ScreenToGrid(Vector3 screenPosition)
- public int GetGridWidth() / GetGridHeight()
- public bool IsCellOccupied(int x, int y)

<!-- Editor reference pattern from BuildingDataCreator.cs:1-3 -->
using UnityEditor;
#if UNITY_EDITOR
// MenuItem-decorated static methods
#endif

<!-- Existing scene UI hierarchy (verified by GameScene.unity:4049-4087) -->
- DroughtTestButton (GameObject, layer=5/UI)
  - RectTransform: anchored top-right (anchorMin/Max=(1,1)), pivot=(1,1), anchoredPosition=(-120, -100), sizeDelta=(200, 50)
  - Child: Text (TMP) with label "Wywołaj suszę"
  - Button component with OnClick → GameEventSystem.StartDrought (PERSISTENT listener — serialized in scene YAML at lines 4115-4144; Unity's `UnityEvent.RemoveAllListeners()` does NOT remove these. See HIGH-2 fix in Task 5.2.)
  - Parent: Canvas root (Father: fileID 397495573)
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 5.1: Create Editor MenuItem actions (Tools/Citadel/Spawn at Mouse)</name>
  <files>Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs</files>
  <read_first>
    - Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs (FULL — reference pattern for MenuItem + Editor folder convention + #if UNITY_EDITOR guard)
    - Assets/Scripts/Units/UnitSpawner.cs (just created — Spawn&lt;T&gt; signature)
    - Assets/Scripts/Units/Civilian.cs / Warrior.cs / Enemy.cs (just created — concrete types)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 5: Editor MenuItem" lines 522-597 (full code sketch + camera-center fallback rationale)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pitfall 7" lines 761-769 (Unity 6 `FindFirstObjectByType` over deprecated `FindObjectOfType`)
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` with EXACTLY this content. The folder `Assets/Scripts/Units/Editor/` will be auto-created on file write — Unity treats any folder named `Editor/` as editor-only and excludes from builds.

    ```csharp
    #if UNITY_EDITOR
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Editor menu items for spawning units in Play mode. Uses camera-center fallback
    /// (RESEARCH.md D-10 — simpler than SceneView mouse pickup; Event.current.mousePosition
    /// is null when invoked from menu bar). For true mouse-cursor spawn, use the
    /// DebugSpawnInput runtime helper (keys 1/2/3).
    /// </summary>
    public static class UnitSpawnerMenu
    {
        [MenuItem("Tools/Citadel/Spawn Civilian at Mouse")]
        public static void SpawnCivilian() => SpawnAtCameraCenter<Civilian>("Cywil");

        [MenuItem("Tools/Citadel/Spawn Warrior at Mouse")]
        public static void SpawnWarrior() => SpawnAtCameraCenter<Warrior>("Wojownik");

        [MenuItem("Tools/Citadel/Spawn Enemy at Mouse")]
        public static void SpawnEnemy() => SpawnAtCameraCenter<Enemy>("Wróg");

        // Validate callbacks — disable menu items outside Play mode.
        [MenuItem("Tools/Citadel/Spawn Civilian at Mouse", true)]
        [MenuItem("Tools/Citadel/Spawn Warrior at Mouse", true)]
        [MenuItem("Tools/Citadel/Spawn Enemy at Mouse", true)]
        public static bool ValidateSpawn() => Application.isPlaying;

        static void SpawnAtCameraCenter<T>(string typeName) where T : Unit
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Spawn niedostępny",
                    "Editor menu działa tylko w play mode. Naciśnij Play first.",
                    "OK");
                return;
            }

            // Use FindFirstObjectByType (Unity 6 preferred — Pitfall 7) instead of deprecated FindObjectOfType
            var grid = Object.FindFirstObjectByType<GridManager>();
            if (grid == null)
            {
                Debug.LogError("UnitSpawnerMenu: GridManager nie znaleziony w scenie");
                return;
            }

            // Camera-center spawn (D-10): main camera viewport center -> ScreenToGrid
            // (Event.current.mousePosition is null from MenuItem callbacks; camera-center is the simple always-works choice.)
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("UnitSpawnerMenu: Camera.main is null — set MainCamera tag on the scene camera");
                return;
            }

            Vector3 viewportCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
            Vector2Int cell = grid.ScreenToGrid(viewportCenter);

            if (cell.x < 0 || cell.y < 0)
            {
                Debug.LogWarning($"UnitSpawnerMenu: camera center poza siatką ({cell.x},{cell.y}) — przesuń kamerę nad grid");
                return;
            }

            // UnitSpawner.Spawn already enforces IsCellOccupied + logs warning if occupied (UNIT-05)
            T unit = UnitSpawner.Spawn<T>(cell.x, cell.y);
            if (unit != null)
                Debug.Log($"Wyspawnowano {typeName} na ({cell.x},{cell.y})");
        }
    }
    #endif
    ```

    Key requirements:
    - **`#if UNITY_EDITOR ... #endif`** wraps the WHOLE file (mirror BuildingDataCreator.cs:4 + bottom-of-file `#endif` — verified in BuildingDataCreator pattern). Folder name `Editor/` ALSO excludes from builds (belt-and-suspenders).
    - **3 separate `[MenuItem("Tools/Citadel/Spawn ... at Mouse")]`** entries — one per type. Polish in dialog text, English in identifiers per CLAUDE.md convention.
    - **Validate callbacks**: Use `[MenuItem("...", true)]` for validate — Unity disables menu item if validator returns false. Validator returns `Application.isPlaying`.
    - **Use `FindFirstObjectByType`** (Unity 6 preferred over deprecated `FindObjectOfType` — Pitfall 7). New code only — DO NOT touch existing `FindObjectOfType` usages in BuildingDataCreator/GridDebugDisplay.
    - **Camera-center spawn (D-10)** — `Screen.width/2, Screen.height/2` → `grid.ScreenToGrid()`. Simpler than SceneView mouse pickup; documented limitation in the class comment.
    - **`UnitSpawner.Spawn` is the single chokepoint** — it logs warning + returns null on occupied cells, so this method just checks `unit != null` for the success log.
    - **Polish log strings** matching project convention: "Cywil"/"Wojownik"/"Wróg", "Spawn niedostępny", "Wyspawnowano".
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + manual menu execution in Plan 06.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` exists
    - File starts with `#if UNITY_EDITOR` and ends with `#endif`: `grep -c "^#if UNITY_EDITOR" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1; `grep -c "^#endif" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c '\[MenuItem("Tools/Citadel/Spawn Civilian at Mouse")\]' Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c '\[MenuItem("Tools/Citadel/Spawn Warrior at Mouse")\]' Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c '\[MenuItem("Tools/Citadel/Spawn Enemy at Mouse")\]' Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c "ValidateSpawn() => Application.isPlaying" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c "UnitSpawner.Spawn<T>" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - `grep -c "FindFirstObjectByType<GridManager>" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1 (Pitfall 7 — modern API)
    - `grep -c "FindObjectOfType" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 0 (deprecated API not used in new code)
    - `grep -c "EditorUtility.DisplayDialog" Assets/Scripts/Units/Editor/UnitSpawnerMenu.cs` returns 1
    - Unity Editor compile clean
    - **Manual menu verification (UNIT-01/02/03)**: Open Unity → load GameScene → Press Play (in EDITOR Play mode) → open `Tools > Citadel >` menu → confirm 3 menu items visible and ENABLED → click `Spawn Civilian at Mouse` → gray 32px square appears at camera-center cell, GameLog shows "Wyspawnowano Cywil na (x,y)" → in Hierarchy panel, select the new "Civilian" GameObject and confirm Inspector shows: Civilian script, gridX=x, gridY=y, maxHP=10, currentHP=10. Repeat for Warrior (blue, maxHP=50) and Enemy (red, maxHP=20). UNIT-02 visual: Warrior's maxHP (50) is observably greater than Civilian's (10) in inspector.
    - **Validate-callback check**: STOP Play mode (Editor mode) → open Tools/Citadel menu → confirm 3 spawn items appear GRAYED OUT (disabled). Click anyway → DisplayDialog appears with title "Spawn niedostępny" and message "Editor menu działa tylko w play mode. Naciśnij Play first." (Unity may also block the click outright since validator returned false — either path is acceptable; the dialog is a defensive fallback for the validator-bypass case.)
  </acceptance_criteria>
  <done>
    Editor MenuItems work in Play mode. Spawn Civilian/Warrior/Enemy at camera-center produces colored squares with correct HP. UNIT-01, UNIT-02, UNIT-03 visually verifiable. UNIT-02 inspector-comparison evidence captured.
  </done>
</task>

<task type="auto">
  <name>Task 5.2: Create RaidButtonHandler — runtime-cloned in-game raid button</name>
  <files>Assets/Scripts/UI/RaidButtonHandler.cs</files>
  <read_first>
    - Assets/Scripts/Units/UnitSpawner.cs (Plan 03 — Spawn API)
    - Assets/Scripts/Units/Enemy.cs (Plan 03 — Enemy subclass)
    - Assets/Scripts/Grid/GridManager.cs (Plan 01 — Instance, GetGridWidth/Height, IsCellOccupied)
    - Assets/Scenes/GameScene.unity lines 4049-4143 (DroughtTestButton structure — RectTransform, Button, TMP child label, OnClick binding; this is the CLONE source. Note: lines 4115-4144 hold the PERSISTENT m_PersistentCalls binding for StartDrought() — see CRITICAL FIX note in <action>.)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 6: Runtime Raid button" lines 599-650 (RaidButtonHandler code sketch — adapted here to clone-existing-button instead of pre-binding via inspector)
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/UI/RaidButtonHandler.cs` with EXACTLY this content.

    **CRITICAL FIX (HIGH-2):** Unity's `UnityEvent.RemoveAllListeners()` does NOT remove persistent (serialized) listeners — only runtime-added ones via `AddListener`. The original DroughtTestButton has `StartDrought()` bound as a PERSISTENT listener in the scene YAML (GameScene.unity:4115-4144 — `m_PersistentCalls`). When we `Instantiate` the button, this persistent binding is DEEP-COPIED. If we naively call `onClick.RemoveAllListeners()`, the persistent StartDrought binding REMAINS and our raid button would ALSO trigger Susza on click. The fix is to REPLACE the entire `onClick` UnityEvent with a fresh instance — this drops both persistent and runtime listeners. Use the preferred approach below.

    ```csharp
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;

    /// <summary>
    /// Runtime-creates a "Wywołaj raid" button in the HUD by CLONING the existing DroughtTestButton.
    /// Approach: no scene YAML edits (scene asset is binary YAML — editing risks breaking other refs).
    /// On Awake we find DroughtTestButton, Instantiate it as a sibling, offset its position, REASSIGN its
    /// onClick UnityEvent (the original has a PERSISTENT StartDrought listener which RemoveAllListeners
    /// CANNOT remove — see HIGH-2 fix note), and relabel the child TMP/Text label to "Wywołaj raid".
    /// Attach this component to ANY GameObject in GameScene (Inspector workflow — see Plan 05 instructions).
    /// </summary>
    public class RaidButtonHandler : MonoBehaviour
    {
        [Header("Raid Spawn")]
        [Tooltip("Number of enemies to spawn per raid click (D-09: 3-5 hardcoded).")]
        [SerializeField] int enemyCount = 4;

        [Tooltip("Offset (X, Y) in pixels of the cloned button relative to DroughtTestButton position.")]
        [SerializeField] Vector2 buttonOffset = new Vector2(0, -60);

        void Awake()
        {
            CreateRaidButton();
        }

        void CreateRaidButton()
        {
            // Find the existing Susza button (verified in GameScene.unity:4062 as named "DroughtTestButton")
            GameObject droughtButtonGO = GameObject.Find("DroughtTestButton");
            if (droughtButtonGO == null)
            {
                Debug.LogError("RaidButtonHandler: nie znaleziono DroughtTestButton w scenie — nie można utworzyć przycisku raid");
                return;
            }

            // Clone as sibling under the same parent canvas
            GameObject raidButtonGO = Instantiate(droughtButtonGO, droughtButtonGO.transform.parent);
            raidButtonGO.name = "RaidTestButton";

            // Offset the position so the buttons don't overlap
            RectTransform rt = raidButtonGO.GetComponent<RectTransform>();
            if (rt != null)
                rt.anchoredPosition += buttonOffset;

            // Relabel the child text (TMP) to "Wywołaj raid"
            var labelTMP = raidButtonGO.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
            if (labelTMP != null)
                labelTMP.text = "Wywołaj raid";
            else
            {
                // Fallback for legacy UnityEngine.UI.Text (defensive — DroughtTestButton uses TMP per scene file)
                var legacyText = raidButtonGO.GetComponentInChildren<Text>(includeInactive: true);
                if (legacyText != null) legacyText.text = "Wywołaj raid";
            }

            // CRITICAL FIX (HIGH-2): The cloned button still has the PERSISTENT StartDrought listener
            // (serialized m_PersistentCalls — RemoveAllListeners does NOT remove these, only runtime listeners).
            // Solution: REPLACE the entire onClick UnityEvent with a fresh instance — drops persistent +
            // runtime listeners in one shot, then add only our raid handler.
            Button btn = raidButtonGO.GetComponent<Button>();
            if (btn == null)
            {
                Debug.LogError("RaidButtonHandler: cloned RaidTestButton has no Button component");
                return;
            }
            btn.onClick = new Button.ButtonClickedEvent();  // Drops persistent StartDrought + any runtime listeners
            btn.onClick.AddListener(SpawnEnemyWave);

            Debug.Log("RaidButtonHandler: utworzono przycisk 'Wywołaj raid'");
        }

        /// <summary>
        /// Spawn N enemies on random edge cells, each given a random interior MoveTo destination.
        /// No AI, no combat — pure spawn + demo lerp (D-09 Phase 1 scope; Phase 5 adds proper AI).
        /// </summary>
        public void SpawnEnemyWave()
        {
            if (GridManager.Instance == null)
            {
                Debug.LogError("RaidButtonHandler: GridManager.Instance == null");
                return;
            }

            int w = GridManager.Instance.GetGridWidth();
            int h = GridManager.Instance.GetGridHeight();

            int spawned = 0;
            for (int i = 0; i < enemyCount; i++)
            {
                Vector2Int edgeCell = GetRandomEdgeCell(w, h);

                // Skip if edge cell happens to be occupied (UnitSpawner will also log warning)
                if (GridManager.Instance.IsCellOccupied(edgeCell.x, edgeCell.y))
                    continue;

                Enemy e = UnitSpawner.Spawn<Enemy>(edgeCell.x, edgeCell.y);
                if (e == null) continue;

                // D-09: each enemy walks to a random interior cell (no pathfinding — direct lerp; in Phase 1
                // movement may visually "pass through" buildings since UNIT-05 only blocks the END cell;
                // Phase 2 introduces real pathfinding to avoid this)
                Vector2Int dest = new Vector2Int(
                    Random.Range(5, Mathf.Max(6, w - 5)),
                    Random.Range(5, Mathf.Max(6, h - 5))
                );
                e.MoveTo(dest);
                spawned++;
            }

            Debug.Log($"Wywołano raid: {spawned}/{enemyCount} wrogów wyspawnowanych na krawędzi");
        }

        static Vector2Int GetRandomEdgeCell(int w, int h)
        {
            int edge = Random.Range(0, 4);  // 0=top, 1=bottom, 2=left, 3=right
            return edge switch
            {
                0 => new Vector2Int(Random.Range(0, w), h - 1),
                1 => new Vector2Int(Random.Range(0, w), 0),
                2 => new Vector2Int(0, Random.Range(0, h)),
                _ => new Vector2Int(w - 1, Random.Range(0, h))
            };
        }
    }
    ```

    Key design notes:
    - **Cloning over scene editing** — avoids fragile YAML edits. `GameObject.Find("DroughtTestButton")` works because the existing button is uniquely named in the scene (verified GameScene.unity:4062).
    - **`Instantiate(droughtButtonGO, droughtButtonGO.transform.parent)`** — clones the entire button hierarchy (Button + RectTransform + Image + child TMP label) as a sibling under the same Canvas parent. Layout offset is applied via `anchoredPosition += buttonOffset` (default y=-60 so the raid button sits below the Susza button — both anchored top-right).
    - **`btn.onClick = new Button.ButtonClickedEvent()` (HIGH-2 FIX)** — this REPLACES the UnityEvent entirely, dropping the cloned persistent `StartDrought` binding (which `RemoveAllListeners()` would have LEFT INTACT — only runtime-added listeners are removed by that method). Confirmed in Unity docs: persistent listeners live in `m_PersistentCalls` (serialized), and the only way to drop them at runtime is to reassign the entire UnityEvent. Without this fix, clicking "Wywołaj raid" would ALSO start a Susza.
    - **`SpawnEnemyWave` is `public`** so it can also be invoked manually from inspector if needed.
    - **`includeInactive: true` on GetComponentInChildren** — defensive in case the cloned child label is briefly inactive during Instantiate.
    - **Edge guard `Mathf.Max(6, w - 5)`** — prevents Random.Range zero-or-negative when grid is tiny (default 50×50 makes this moot, but defensive).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + manual play-mode click test in Plan 06.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/UI/RaidButtonHandler.cs` exists
    - `grep -c "public class RaidButtonHandler : MonoBehaviour" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - `grep -c 'GameObject.Find("DroughtTestButton")' Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - `grep -c "Instantiate(droughtButtonGO" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - **`grep -c "btn.onClick = new Button.ButtonClickedEvent()" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1** (HIGH-2 fix — persistent-listener drop)
    - `grep -c "btn.onClick.RemoveAllListeners" Assets/Scripts/UI/RaidButtonHandler.cs` returns 0 (the buggy approach is NOT used)
    - `grep -c "onClick.AddListener(SpawnEnemyWave)" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - `grep -c 'labelTMP.text = "Wywołaj raid"' Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - `grep -c "UnitSpawner.Spawn<Enemy>" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1
    - `grep -c "GetRandomEdgeCell" Assets/Scripts/UI/RaidButtonHandler.cs` returns at least 2 (definition + call site)
    - `grep -c "e.MoveTo(dest)" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1 (D-09 — enemies lerp after spawn)
    - `grep -c "Wywołano raid" Assets/Scripts/UI/RaidButtonHandler.cs` returns 1 (Polish log)
    - Unity Editor compile clean
    - **Manual scene-attach + smoke test (UNIT-03 + UNIT-04 visible motion)**: In Unity Editor, create or pick any existing GameObject in GameScene (e.g., the HUDController GameObject) → in Inspector click `Add Component` → search `RaidButtonHandler` → add it → leave `Enemy Count = 4` and `Button Offset = (0, -60)` defaults → save scene → Press Play → confirm a SECOND button labeled "Wywołaj raid" appears in the HUD just below "Wywołaj suszę" → click "Wywołaj raid" → GameLog shows "Wywołano raid: N/4 wrogów wyspawnowanych na krawędzi" → on the grid, 3-5 red squares appear on a random edge → each red square smoothly drifts toward a random interior cell (UNIT-04 lerp visible).
    - **CRITICAL anti-regression check (HIGH-2 — persistent-listener fix verification)**: Click "Wywołaj raid" button → confirm that the console output shows ONLY `Wywołano raid: N/4 wrogów wyspawnowanych na krawędzi` (and possibly the `RaidButtonHandler: utworzono przycisk` from Awake). It MUST NOT show `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` → confirm that the HUD timer panel "SUSZA mm:ss (brak produkcji!)" does NOT appear → confirm that ResourceManager `zboze` value continues to INCREMENT normally during the seconds following the raid click (if a Pole Zboża was already producing, it keeps producing; Susza did NOT trigger). If the Susza log/timer/pause appears alongside the raid spawn, the persistent-listener fix was NOT applied correctly — fail this task and revisit Task 5.2 action `btn.onClick = new Button.ButtonClickedEvent()` line.
  </acceptance_criteria>
  <done>
    Runtime raid button cloned at Awake. No scene YAML edits. Clicking the button spawns N enemies that lerp to random destinations — visible test of UNIT-03 (red squares) and UNIT-04 (smooth 0.6s/cell motion). Critically, the cloned button does NOT also trigger StartDrought (persistent listener fully dropped via UnityEvent reassignment — HIGH-2 fix). User attaches RaidButtonHandler to any scene GameObject via Inspector (standard Unity workflow — NOT a YAML edit).
  </done>
</task>

<task type="auto">
  <name>Task 5.3: Create DebugSpawnInput — runtime hot-key spawn at mouse cursor</name>
  <files>Assets/Scripts/Units/DebugSpawnInput.cs</files>
  <read_first>
    - Assets/Scripts/Units/UnitSpawner.cs (Plan 03 — Spawn API)
    - Assets/Scripts/Grid/GridManager.cs (Plan 01 — ScreenToGrid uses Camera.main + ScreenPointToRay)
    - Assets/Scripts/Buildings/BuildingSystem.cs line 86 IF accessible (existing precedent for mouse-grid spawn via ScreenToGrid; OK to skip if file is large — RESEARCH.md confirms the pattern)
    - .planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md §"Pattern 5" lines 596-597 ("runtime debug spawn key 1/2/3" recommendation as complement to editor menu)
  </read_first>
  <action>
    Create NEW file `Assets/Scripts/Units/DebugSpawnInput.cs` with EXACTLY this content. This is the OPTIONAL but RECOMMENDED runtime helper for mouse-precise spawn (the editor menu uses camera-center fallback because `Event.current.mousePosition` is null from a MenuItem callback — Pitfall in RESEARCH.md).

    ```csharp
    using UnityEngine;

    /// <summary>
    /// Runtime debug helper: press 1/2/3 while in Play mode to spawn Civilian/Warrior/Enemy
    /// at the grid cell currently under the mouse cursor. Complements the editor menu
    /// (which uses camera-center fallback — D-10) by giving precise mouse positioning
    /// without needing SceneView OnGUI integration.
    ///
    /// Attach this MonoBehaviour to any GameObject in GameScene (e.g., HUDController) — Inspector workflow.
    /// </summary>
    public class DebugSpawnInput : MonoBehaviour
    {
        [Header("Debug Spawn Keys")]
        [Tooltip("Hot key 1 → Civilian spawn at mouse cursor")]
        [SerializeField] KeyCode civilianKey = KeyCode.Alpha1;

        [Tooltip("Hot key 2 → Warrior spawn at mouse cursor")]
        [SerializeField] KeyCode warriorKey = KeyCode.Alpha2;

        [Tooltip("Hot key 3 → Enemy spawn at mouse cursor")]
        [SerializeField] KeyCode enemyKey = KeyCode.Alpha3;

        void Update()
        {
            if (Input.GetKeyDown(civilianKey)) SpawnAtMouse<Civilian>("Cywil");
            else if (Input.GetKeyDown(warriorKey)) SpawnAtMouse<Warrior>("Wojownik");
            else if (Input.GetKeyDown(enemyKey))    SpawnAtMouse<Enemy>("Wróg");
        }

        void SpawnAtMouse<T>(string typeName) where T : Unit
        {
            if (GridManager.Instance == null)
            {
                Debug.LogError("DebugSpawnInput: GridManager.Instance == null");
                return;
            }

            // ScreenToGrid already does ScreenPointToRay + groundPlane.Raycast + WorldToGrid
            Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);

            if (cell.x < 0 || cell.y < 0)
            {
                Debug.LogWarning("DebugSpawnInput: mysz poza siatką — wskaż komórkę grid");
                return;
            }

            T unit = UnitSpawner.Spawn<T>(cell.x, cell.y);
            if (unit != null)
                Debug.Log($"DebugSpawnInput: {typeName} na ({cell.x},{cell.y})");
        }
    }
    ```

    Notes:
    - **Uses Unity legacy Input** (`Input.GetKeyDown`, `Input.mousePosition`) — verified by RESEARCH.md note that the project uses both legacy Input and new Input System (`InputSystemUIInputModule` on EventSystem at GameScene.unity:3999). Legacy Input is still fully functional in Unity 6 for hot-keys; using it avoids requiring an InputAction asset for a debug helper.
    - **NOT in the Editor folder** — DebugSpawnInput is runtime behavior, ships with builds (which is acceptable for a debug-mode tool; user can disable the GameObject if shipping a release build).
    - **Configurable hot-keys via SerializeField** — defaults to 1/2/3 but user can rebind in Inspector.
    - **Mouse position uses `Input.mousePosition`** (screen pixels) — `GridManager.ScreenToGrid` already handles the ray cast + iso conversion (verified in GridManager.cs:149-161).
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + manual hot-key test in Plan 06.</automated>
  </verify>
  <acceptance_criteria>
    - `Assets/Scripts/Units/DebugSpawnInput.cs` exists
    - `grep -c "public class DebugSpawnInput : MonoBehaviour" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "KeyCode civilianKey = KeyCode.Alpha1" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "KeyCode warriorKey = KeyCode.Alpha2" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "KeyCode enemyKey = KeyCode.Alpha3" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "Input.GetKeyDown(civilianKey)" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "GridManager.Instance.ScreenToGrid(Input.mousePosition)" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "UnitSpawner.Spawn<T>(cell.x, cell.y)" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "SpawnAtMouse<Civilian>" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "SpawnAtMouse<Warrior>" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - `grep -c "SpawnAtMouse<Enemy>" Assets/Scripts/Units/DebugSpawnInput.cs` returns 1
    - Unity Editor compile clean
    - **Manual hot-key test (UNIT-04 lerp via observable interactive spawn)**: In Unity Editor, attach `DebugSpawnInput` to any GameObject in GameScene via Inspector (Add Component → search DebugSpawnInput → defaults OK) → Press Play → hover mouse over a grid cell → press `1` → gray square (Civilian) spawns at that cell, GameLog "DebugSpawnInput: Cywil na (x,y)" → press `2` over another cell → blue square (Warrior, inspector maxHP=50 visible) → press `3` over another cell → red square (Enemy) → all squares visible and distinct → UNIT-01/02/03 confirmed visually + by inspector. UNIT-05 negative case: try pressing `1` over a cell occupied by an existing building (e.g., the starter Cytadela area) → GameLog warning "UnitSpawner: komórka (x,y) zajęta przez budynek — nie spawnowano" → no GameObject created.
  </acceptance_criteria>
  <done>
    DebugSpawnInput runtime helper allows precise mouse-cursor spawn. Editor menu (camera-center) and hot-keys (mouse cursor) cover both UX modes from D-10. UNIT-05 negative case is observable via hot-key attempt over building cell.
  </done>
</task>

</tasks>

<verification>
After this plan: Three new files. Manual attachment of `RaidButtonHandler` and `DebugSpawnInput` to scene GameObjects via the Unity Inspector — standard project workflow, NOT a scene YAML edit. All UNIT-01..04 requirements have at least one observable trigger path. UNIT-05 (occupancy block) is observable via: (a) UnitSpawner warning on edge raid spawn that happens to hit an occupied edge cell, (b) hot-key spawn attempt on building cell, (c) Unit.MoveTo to building cell (via DebugSpawnInput spawn + future UI to MoveTo — Phase 1 has no direct in-game MoveTo trigger, but the inspector-MoveTo path or the raid button enemies' MoveTo demonstrate it).

User setup required (one-time, manual, via Inspector — NOT YAML):
1. Attach `RaidButtonHandler` to any GameObject in GameScene (e.g., HUDController). Defaults work.
2. Attach `DebugSpawnInput` to any GameObject in GameScene (e.g., HUDController). Defaults work.
</verification>

<success_criteria>
- Tools/Citadel/Spawn Civilian|Warrior|Enemy at Mouse menu items appear in Editor and only run in Play mode
- "Wywołaj raid" button created at runtime by cloning DroughtTestButton (no scene YAML edits)
- Clicking "Wywołaj raid" does NOT also trigger Susza (persistent-listener bug fixed via UnityEvent reassignment — HIGH-2)
- 3-5 enemies spawn on a random edge and lerp toward random interior cell when raid button clicked
- Hot-keys 1/2/3 spawn Civilian/Warrior/Enemy at mouse cursor with grid-occupancy enforcement
- UnitSpawner is the SINGLE chokepoint for all spawn paths — UNIT-05 enforcement consistent
- All Polish log strings + identifiers follow CLAUDE.md convention
- Unity Editor compile clean across all three new files
</success_criteria>

<output>
After completion: full triple-path spawn UX (editor menu + raid button + hot-keys) ready. Commit message suggestion: `feat(ui): add editor MenuItems + runtime raid button + debug hot-keys for unit spawning`.
</output>
</content>
</invoke>