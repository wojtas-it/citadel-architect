# Citadel Architect

Isometric (2:1) city-builder in Unity (C#) with a settlement defense layer (Defense Loop): build a settlement on a grid, manage settlers and production chains, and defend the Citadel at night and during raids.

Coursework project for "Game Development II" 2025/2026 - team: **Filip Wojtasinski (37747)**, **Piotr Mol (36395)**.

![Main menu](screenshots/menu.png)

---

## Contribution

The project started from an Etap III prototype, designed and written entirely by me (Filip Wojtasinski): grid, building system, resources, population, first event (Drought). This prototype was committed into the shared team repo as the first commit (`12c2f4a`, authored under Piotr's account) and is identical in code content to the [`prototyp/`](prototyp/) folder in this repository.

Further development (Defense Loop milestone, 2026-05-28 to 2026-06-11) was a joint effort. The full commit history is preserved in the original team repository, [piotrmol2002/tworzenie-gier-2026](https://github.com/piotrmol2002/tworzenie-gier-2026); this repository presents the same codebase with a small number of clean commits under my own account, plus documentation cleanup for a public portfolio.

**Filip Wojtasinski:**
- The base prototype (see above): grid, building, resources, population, first event.
- Rewrote the main menu (`MainMenuUI.cs`) and the survival/consumption system (`SurvivalManager.cs`) from Piotr's original implementation, and made smaller fixes across several other core scripts (`WarriorAI.cs`, `GameSpeedController.cs`, `RaidEvent.cs`, `CameraController.cs`).
- Added several new systems and UI: worker assignment (`WorkerSlots.cs`), the icon-based HUD (`ResourceBarHUD.cs`, `BuildBarHUD.cs`, `BuildingInfoPanel.cs`), the debug panel, the mission briefing and objective/raid progress bar, population growth, music playback (`MusicManager.cs`), and terrain backgrounds per scenario.
- Art and audio: generated the large majority of the game's visual assets (338 image/sprite files across the project) using AI image-generation models, including the 8-direction unit sprites and walk/attack animations (via PixelLab), building and terrain art, and sourced/integrated the music.
- General balance tuning and hands-on scene setup in the Unity editor (GameObject wiring, HUD layout, prefab configuration).

**Piotr Mol:**
- The raid and combat system, Barracks/Hospital, economy and production chains, save/load, scenarios, and project architecture documentation, with the support of automated development tooling.

Rough code volume (`.cs` files, full history): Piotr's own commits added about 8,700 lines across 352 commits (~25 lines/commit, many of them small incremental or workflow-generated changes); my own commits added about 3,600 lines across 5 commits (~725 lines/commit) plus the ~3,200-line prototype baseline above (~6,800 lines total) - a comparable volume of code, produced in fewer, larger passes. Commit count alone is not a reliable measure of contribution here.

---

## Environment / how to run

| | |
|---|---|
| **Engine** | Unity **6000.2.7f2** (Unity 6) - this exact version (see `ProjectSettings/ProjectVersion.txt`) |
| **Language** | C# (classic MonoBehaviour, no ECS/DOTS) |
| **Rendering** | 2D, 2:1 isometric |
| **Dev platform** | Windows (project built on Win 11) |

### Steps
1. Install **Unity Hub** + editor **6000.2.7f2** (Unity 6). A different version may force a project upgrade.
2. In Unity Hub, click **Add** and point it at the repo directory (the one with the `Assets/`, `ProjectSettings/`, `Packages/` folders).
3. Open the project. Unity will rebuild the `Library/` folder itself (not included in the repo; it is in `.gitignore`).
4. Open the scene **`Assets/Scenes/GameScene.unity`**.
5. Press **Play**.
   - First step in the game: place the **Citadel** (ghost preview, left click). Then use the build menu to place House / Wheat Field / Sawmill / Quarry / Barracks / Hospital.

> If TMP text is invisible: **Window -> TextMeshPro -> Import TMP Essential Resources**.

### Controls (quick reference)
- **Left click** - place a building (while in placement mode) / select a placed building (opens panel).
- **Right click** - cancel placement / remove building / clear rally flag.
- Click **Barracks** to open panel: *Recruit* a warrior, *Train*, *Flag* (rally point).
- Click a production building to open panel: **+/-** assign workers (production scales with worker count).
- **"Trigger raid"** button - manual raid. **"Trigger drought"** button - Drought event.
- Debug: **1/2/3** spawn Civilian/Warrior/Enemy under the mouse cursor; **N** skip to the next time of day.

### Quick scene setup tool
`Tools -> Citadel -> Setup Defense Loop` - one click creates enemy assets (EnemyData), managers, and raid UI. Details: `docs/AUTOSETUP-README.md`.

---

## What is in the game (Defense Loop milestone)

- **Physical settlers** - walk between home and work; morning to work, night to home (sleep); homeless settlers lose morale.
- **Economy** - manual worker assignment (scales production); resource chain; House = housing capacity.
- **Barracks** - warrior recruitment, **training** (levels 1-3, costs bread), **rally flag** (directs the defense).
- **Hospital** - heals the wounded (no permanent deaths; home = 2 days, Hospital = 1 day).
- **Raids** - 3 enemy types (Wolf / Archer / Swordsman), budget grows over time, auto-triggered; enemies attack the Citadel.
- **Defense** - warriors defend; civilians hide or fight if no warriors are available; archers fire from range.
- **Day/night cycle** - production halts at night; a raid can happen at any time.
- **Raid UI + Game Over** - Citadel HP bar, counters, end screen.

---

## Screenshots

| | |
|---|---|
| ![Developed settlement](screenshots/settlement_developed.png) | ![Raid in progress](screenshots/invasion.png) |
| A developed settlement in spring | A raid in progress - defending the Citadel |
| ![Desert siege scenario](screenshots/desert.png) | ![Winter scenario](screenshots/winter.png) |
| Desert siege scenario, with watchtowers | Winter scenario - food consumption increases |
| ![Victory screen](screenshots/victory.png) | |
| Victory after surviving the objective | |

---

## Structure

```
Assets/Scripts/
├── Buildings/    buildings, WorkerSlots (jobs), Barracks/Hospital, panels
├── Combat/       IDamageable, Health, RangedAttack
├── Core/         managers: Population, DayNightCycle, Healing, SettlerRegistry, GameManager, SceneLoader
├── Events/       GameEventSystem (Strategy), Drought/Raid, RaidConfig, RaidScheduler
├── Grid/         GridManager (grid + occupancy)
├── Pathfinding/  Pathfinder (A*)
├── Production/   ProductionBuilding
├── UI/           HUD, HP bars, raid panels, Game Over
├── Units/        Unit + Civilian/Warrior/Enemy, AI, spawner, rally flag
└── Editor/       DefenseLoopSetup (Tools menu)
```

## Documentation in this repo
- `docs/CHANGELOG.md` - full milestone changelog (47 new + 9 modified scripts).
- `docs/UNITY-GUIDE.md` / `docs/UNITY-SETUP-MASTER.md` - scene setup and test scenarios.

---

## Status
The core game loop (building, settler economy, day/night, raids, combat, defense) is tested and working. Some elements (enemy type mix, ranged combat, training, Game Over UI) are **code-complete** and need in-scene wiring/testing; see `docs/UNITY-GUIDE.md`. Number balance (HP/damage/costs) uses placeholder values, exposed as SerializeFields for tuning.

---

## License
This is a coursework and personal portfolio project, shared for review purposes - not licensed for reuse or redistribution. Third-party assets (fonts, sprite packs, etc.) remain the property of their respective owners.
