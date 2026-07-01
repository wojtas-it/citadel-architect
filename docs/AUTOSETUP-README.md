# Defense Loop auto-setup (`Tools > Citadel > Setup Defense Loop`)

One editor script — `Assets/Scripts/Editor/DefenseLoopSetup.cs` — builds the entire Phase 1..13
"Defense Loop" scene scaffolding from a menu item, so you run it once instead of ~40 manual
inspector steps. It edits the **currently open scene at the moment you click the menu** (it never
edits the `.unity` YAML directly).

## Run order (do this exactly)

1. **Compile clean FIRST.** Make sure the project has no compile errors in the Console. The menu
   item only appears once `DefenseLoopSetup.cs` compiles.
2. Open **`Assets/Scenes/GameScene.unity`**.
3. (Recommended) Place / have present the **Cytadela** and at least one **Koszary** building so the
   Citadel-bound and Koszary-bound steps can wire up. See the timing note below — these two groups
   gracefully skip-and-log if those objects are not in the scene yet.
4. Run **`Tools > Citadel > Setup Defense Loop`**.
5. Read the Console summary (CREATED / ALREADY PRESENT / SKIPPED-NEEDS-HUMAN).
6. **Press Ctrl+S** to save the scene. (The script marks the scene dirty + saves assets, but Unity
   still needs you to save the scene file.)

Sub-menu items let you run pieces:

- `Tools > Citadel > Setup Enemy Data Assets` — only the `EnemyData` ScriptableObjects.
- `Tools > Citadel > Setup Scene Objects` — manager GameObjects + Citadel HP bar.
- `Tools > Citadel > Setup Raid UI` — Canvas/EventSystem + raid HUD + Koszary panel buttons.

## What it does (idempotent — safe to re-run)

Every step is **find-or-create** (by GameObject name or asset path), so re-running never duplicates
objects or assets.

- **A. EnemyData assets** in `Assets/Scripts/Units/Data/` (creates the folder if missing):
  - `Wilk.asset` — HP 15, dmg 3, atk 1s, range 1 (melee), speed 0.4, Square, red, label "wilk".
  - `Lucznik.asset` — HP 20, dmg 5, atk 2s, range 4, **isRanged**, speed 0.6, Triangle, red, label "łucznik".
  - `Miecznik.asset` — HP 30, dmg 7, atk 1.5s, range 1 (melee), speed 0.8, Diamond, red, label "tank".
- **B. Manager GameObjects**:
  - `SettlerRegistry` (homelessFallbackCell = (-1,-1), settlersPerFrame = 6, verboseLog = true).
  - `RaidManager` carrying `RaidConfig` (fallbackType = Wilk + a 4-bracket `mixSchedule`:
    raid1 = Wilk 100; raid3 = Wilk 60 / Łucznik 30 / Miecznik 10; raid5 = 40/35/25; raid7 = 25/40/35)
    **and** `RaidScheduler` (left at its inspector defaults: grace 3, interval 3→min 1, speed-up every 2).
  - `FlagPlacement`, `CivilianRaidController`, and a `SceneLoader` (if none exists).
  - The `mixSchedule` is only filled when empty — a schedule you tuned by hand is never overwritten.
- **C. Citadel HP bar** — finds the Citadel (by `Building.buildingData.buildingName == "Cytadela"`,
  else a GameObject whose name contains "Cytadela"/"Citadel"), attaches `CitadelHealthBar`, and wires
  `citadelHealth` / `citadelTransform` / `citadelRenderer`.
- **D. Raid UI** under a Canvas (reuses an existing Screen-Space-Overlay canvas, else creates
  `HUD Canvas` + an `EventSystem`):
  - `RaidCounter` (TMP + `RaidCounterDisplay`, top-left).
  - `RaidWarning` (big centered red TMP + `RaidWarningDisplay`, starts hidden).
  - `PopulationRoles` (TMP + `PopulationRolesDisplay`, top-right).
  - `GameOverPanel` — fullscreen dim Image (raycast target on) + title + two buttons
    "Restart scenariusza" / "Powrót do menu", wired via persistent `onClick` to
    `GameOverPanel.OnClickRestart` / `OnClickMenu`. Starts inactive.
  - `RaidLogReporter` on `RaidManager` (citadelHealth wired if the Citadel was found).
- **E. Koszary panel buttons** — if a `BuildingPanelController` exists in the scene, find-or-create
  the `Trenuj` button (Phase 12), `Flaga` button (Phase 5), a Filled progress Image, and a cost TMP,
  and wire `trainButton` / `trainCostText` / `trainProgressFill` / `flagButton`.
  > Note: the panel's button `onClick` handlers (`OnTrainClicked` / `OnFlagClicked`) are private and
  > are wired by `BuildingPanelController.Show()` at runtime — this tool only creates the buttons and
  > assigns the serialized references; it does NOT add persistent listeners for them.

## What it CANNOT do (graceful skip-and-log — never crashes)

These depend on objects that may only exist after you place/spawn them:

- **Citadel HP bar + RaidLogReporter.citadelHealth** — if no Cytadela is in the scene when you run
  the menu (it is usually placed at runtime in Play setup), the tool logs a skip. Place the Cytadela,
  then re-run `Tools > Citadel > Setup Scene Objects` (or `Setup Raid UI`) to wire the HP bar / reporter.
- **Koszary panel buttons** — if there is no `BuildingPanelController` in the scene, the tool logs a
  skip and asks you to build the Koszary assignment panel first (per `UNITY-SETUP-MASTER.md`), then
  re-run `Tools > Citadel > Setup Raid UI`.

## Caveats

- **UI layout is functional, not pretty.** Anchors/positions are reasonable but not polished — the
  goal is correct wiring you can verify in Play mode, then nudge the rects by hand if you like.
- **TextMeshPro Essentials.** All HUD text uses `TextMeshProUGUI`. If text is invisible the first
  time, import TMP Essentials via `Window > TextMeshPro > Import TMP Essential Resources`.
- **EventSystem.** The tool creates one (with `StandaloneInputModule`) if the scene lacks it, so the
  buttons are clickable.
- Always **Ctrl+S** after running — the scene must be saved to persist the new objects/wiring.
