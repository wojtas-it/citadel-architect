# Citadel Architect

Isometric (2:1) city-builder in Unity (C#) with a settlement defense layer (Defense Loop): build a settlement on a grid, manage settlers and production chains, and defend the Citadel at night and during raids.

Coursework project for "Game Development II" 2025/2026 - team: **Filip Wojtasinski (37747)**, **Piotr Mol (36395)**.

![Main menu](screenshots/menu.jpg)

---

## Contribution

Team project built by two people.

**Filip Wojtasinski:**
- Grid, building system, resources, population, and the event system
- Main menu and the survival/consumption system
- Worker assignment, icon-based HUD, debug panel, mission briefing, objective/raid progress bar, population growth, music
- Visual art (unit sprites and animations, building and terrain art) and audio

**Piotr Mol:**
- Raid and combat system
- Barracks and Hospital
- Economy and production chains
- Save/load system
- Scenarios
- Project architecture documentation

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
| ![Developed settlement](screenshots/settlement_developed.jpg) | ![Raid in progress](screenshots/invasion.jpg) |
| A developed settlement in spring | A raid in progress - defending the Citadel |
| ![Desert siege scenario](screenshots/desert.jpg) | ![Winter scenario](screenshots/winter.jpg) |
| Desert siege scenario, with watchtowers | Winter scenario - food consumption increases |
| ![Victory screen](screenshots/victory.jpg) | |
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

## More

Portfolio: [wojtas.it](https://wojtas.it)
