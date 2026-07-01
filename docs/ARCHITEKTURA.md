# Citadel Architect code guide

## 1. Tech stack

| Layer | Technology | Notes |
|---|---|---|
| Engine | **Unity 6000.2.7f2** | 2D, coursework project |
| Language | **C#** | classic **MonoBehaviour**, no ECS/DOTS |
| Rendering | **URP 17.2** (Universal Render Pipeline) | 2D sprites with sortingOrder for iso depth |
| UI | **uGUI** (`Canvas`) + **TextMeshPro** (TMP, part of `com.unity.ugui` 2.0) | all HUDs are built in code |
| Static data | **ScriptableObject** | `BuildingData`, `EnemyData`, `UnitVisualSet` |
| Save system | **JsonUtility + System.IO.File** | JSON in `Application.persistentDataPath` |
| Input | **Legacy Input Manager** (`Input.GetKeyDown`, `Input.mousePosition`) | even though the Input System package is installed, the project uses the old API ("Both" mode) |
| Pathfinding | **custom A\*** | not Unity NavMesh |
| Assembly | **single** (`Assembly-CSharp`) | no `.asmdef`, so all 107 scripts can see each other without namespace `using` (except `Scenarios`) |

**What this means for learning the codebase:** almost everything is singletons plus MonoBehaviour components talking through **C# events**. There is no framework magic - just read `Update()` and the events.

---

## 2. Folder structure (`Assets/Scripts/`)

| Folder | Responsibility | Key files |
|---|---|---|
| **Core/** | global state managers | `ResourceManager`, `PopulationManager`, `DayNightCycle`, `GridManager` *(in Grid/)*, `SeasonManager`, `SurvivalManager`, `WinConditionManager`, `HealingManager`, `SettlerRegistry`, `GameManager`, `SaveLoadManager`/`SaveSystem`/`SaveData`, `ObjectiveManager`/`Objective` |
| **Grid/** | isometric grid | `GridManager` (grid to world, occupancy), `WildernessTerrain` (wilderness), `GridDebugDisplay` |
| **Buildings/** | buildings | `BuildingSystem` (placement), `Building`, `BuildingData` (SO), `WorkerSlots`, `HospitalBuilding`, `KoszaryTraining` (Barracks training), `Editor/*Setup.cs` (asset creators) |
| **Production/** | production | `ProductionBuilding` |
| **Events/** | events (Strategy) | `GameEventSystem`, `BaseGameEvent`, `DroughtEvent`, `RaidEvent`, `RaidConfig`, `RaidScheduler`, `RandomEventScheduler`, `*Event.cs` (P4: Fire/Plague/Blizzard...) |
| **Units/** | units and AI | `Unit`, `Civilian`, `Warrior`, `Enemy`, `EnemyAI`, `WarriorAI`, `CivilianDefenderAI`, `UnitSpawner`, `UnitRegistry`, `UnitVisualSet` (Filip's sprites), `FlagPlacement`, `DebugSpawnInput`, `DebugWinLoseInput`, `DebugP4Input` |
| **Combat/** | damage | `Health` (Citadel HP, `IDamageable`) |
| **Pathfinding/** | A* | `Pathfinder` |
| **Scenarios/** | scenarios | `ScenarioData`, `ScenarioCatalog`, `ScenarioManager`, `ScenarioApplier` (the only place using `namespace CitadelArchitect.Scenarios`) |
| **UI/** | HUDs and screens | `HUDController` (main, scene-wired), `MainMenuUI`, `GameOverOverlay`, `VictoryScreen`, `GameSpeedController`, `DayProgressHUD`, `SurvivalHUD`, `ObjectiveHUD`, `NotificationBanner`, `ActiveEventHUD`, `KarczmaPanel`, `CitadelRepair`, `CitadelHealthBar`, `BuildingPanelController`, `BuildingSelector`, `HealingDisplay`, `EventTimerDisplay` |
| **Editor/** | editor tools | `ApplyGameConfig`, `ApplyP3Config` (surgical scene setters with OK/FAIL verification) |

---

## 3. Architectural patterns (the game's backbone)

### A) Singleton manager - `Instance`
Every global system is a MonoBehaviour with a `public static X Instance`. Pattern used in `Awake()`:
```csharp
void Awake() { if (Instance == null) Instance = this; else Destroy(gameObject); }
```
The rest of the code calls it like `ResourceManager.Instance.AddResource("wood", 5)`. This is how systems talk to each other, with no dependency injection.

### B) Self-bootstrap PERSISTENT (the most important pattern in this project)
Most managers/HUDs **create themselves**; they don't need to be placed in the scene:
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
static void Bootstrap() {
    if (Instance != null) return;
    var go = new GameObject("XManager");
    DontDestroyOnLoad(go);                 // survives scene changes
    Instance = go.AddComponent<XManager>();
}
```
**Critical pitfall (bit us twice):** `AfterSceneLoad` fires **once**, on the first scene load (MainMenu). Because of this, the manager **subscribes to `SceneManager.sceneLoaded`** and re-initializes/rebuilds its UI on every entry into GameScene. Reference pattern: `Core/SurvivalManager.cs`, `Core/GameSpeedController.cs`, `UI/SurvivalHUD.cs`. Without this the HUD would appear once and disappear after returning from the menu.

### C) Event-driven (C# `event`)
Systems don't poll each other; they emit events:
| Event | Where | Who listens |
|---|---|---|
| `ResourceManager.OnResourceChanged` | after a resource change | HUDController, SurvivalHUD |
| `DayNightCycle.OnPhaseChanged(Phase)` | dawn/dusk | SurvivalManager, SettlerRegistry, RaidScheduler, ObjectiveManager, SaveLoadManager, SeasonManager |
| `PopulationManager.OnPopulationChanged` | population change | SettlerRegistry (reconciles civilians) |
| `GridManager.OnGridChanged` (**static**) | building placed/removed | Unit (re-path), SettlerRegistry (housing) |
| `WinConditionManager.OnVictory` (static) | day >= target | VictoryScreen |
| `RaidEvent.OnCitadelDestroyed` (static) | Citadel HP = 0 during a raid | GameOverOverlay |

### D) Strategy - the event system
`Events/BaseGameEvent.cs` is the abstraction (`OnStart/OnTick/OnEnd`, `Duration`, `Finish()`). `GameEventSystem` holds a `Dictionary<Type, BaseGameEvent>` and fires `StartEvent<T>()`. **Only one event runs at a time** (Drought, Raid, and the P4 events share the slot). Adding a new event means a new class `: BaseGameEvent` (see `Events/FireEvent.cs` for the simplest example).

### E) Data-driven - ScriptableObject
`BuildingData` (SO) defines a building (cost, size, whether it produces, input-to-output, maxWorkers, maxHP, etc). `BuildingSystem` is generic and reads `BuildingData`. Adding a building means a new SO asset (created via `Buildings/Editor/*Setup.cs`), with zero logic changes. The same applies to `EnemyData` (enemy types) and `UnitVisualSet` (sprites).

### F) Separation: logical model vs physical layer
**Important for understanding the population system.** `PopulationManager` is **just numbers** (`currentPopulation`, `usedPopulation`, `morale`). `SettlerRegistry` holds the **physical civilians** (GameObjects on the grid). The binding is one-directional: a counter change fires `OnPopulationChanged`, then `SettlerRegistry.Reconcile()` spawns/despawns civilians to match the numbers. This is why settlers "appear on their own" after loading a save.

---

## 4. What happens where

### Startup / scene flow
Scenes (Build Settings): `MainMenu`(0) -> `GameScene`(2). `MainMenuUI` builds the menu, sets `ScenarioManager.Selected`, and loads GameScene. In GameScene, `ScenarioApplier` seeds the game from the selected scenario (`Scenarios/ScenarioApplier.cs` -> `Apply()`). Managers self-bootstrap and hook into `sceneLoaded`.

### Isometric grid - `Grid/GridManager.cs`
- `GridToWorld(x,y)` converts the logical (square) grid into the 2:1 isometric world. **Iso is a rendering-only concept**; pathfinding and logic think in squares.
- `ScreenToGrid(mousePos)` converts the cursor position into a cell.
- Occupancy: `bool[,] occupiedCells` (buildings) and `Dictionary<Vector2Int,Unit>` (units) are tracked separately.

### Building placement - `Buildings/BuildingSystem.cs`
Flow: `Update()` reads the mouse, then `PlaceBuilding()`:
1. `ScreenToGrid` gives a cell; the origin is computed as center minus size/2.
2. Checks occupancy (`GridManager.AreCellsOccupied`), wilderness (`WildernessTerrain`), and cost (`ResourceManager`).
3. `Instantiate(buildingPrefab)` then `Building.Initialize(x,y,data)`.
4. `Building.Initialize` adds components based on `BuildingData`: `Health` (when maxHP > 0), `WorkerSlots` (when maxWorkers > 0), `KoszaryTraining` (when isBarracks).
5. If `isProducer`, `BuildingSystem` adds `ProductionBuilding`. If `isHealer`, it adds `HospitalBuilding`.
6. `GridManager.SetCellsOccupied(...)` and `RaiseGridChanged()` (re-paths units).
> The `ReconstructBuilding(name,x,y)` method (P6) rebuilds a building programmatically using the same logic when loading a save.

### Production - `Production/ProductionBuilding.cs`
`Update()` (guard order matters):
1. night (`DayNightCycle.IsNight`) -> stop.
2. raid (`GameEventSystem.IsActive<RaidEvent>()`) -> stop.
3. **Plague** (`IsActive<PlagueEvent>()`) -> stops everything.
4. **Drought** (`IsActive<DroughtEvent>()`) -> stops only `grain`/`berries`.
5. `WorkerSlots.ActiveWorkers` scales the rate; `Produce()` consumes input (e.g. grain -> bread chain) and adds output to `ResourceManager`.

### Population and settlers - `Core/PopulationManager.cs` + `Core/SettlerRegistry.cs`
Assigning a worker: `WorkerSlots.AssignOne()` calls `PopulationManager.UsePopulation(1)` (current--, used++), which fires `OnPopulationChanged`, and `SettlerRegistry` sends a physical civilian to the building; once they arrive, `WorkerSlots.ActivateOne()` activates production. At dusk/dawn, `SettlerRegistry.HandlePhaseChanged` routes civilians to home/work in a staggered queue (a few per frame).

### Time and seasons - `Core/DayNightCycle.cs` + `Core/SeasonManager.cs`
`DayNightCycle.Update()` has **its own accumulator** `phaseTimer += Time.deltaTime`; once it exceeds `dayDuration`/`nightDuration`, `FlipPhase()` fires and raises `OnPhaseChanged`. Dawn increments `dayNumber`. **Pause works for free**, since `Time.deltaTime == 0` when `Time.timeScale = 0`. `SeasonManager.Update()` derives the season from `DayNumber`: `(startSeason + (DayNumber-1)/91) % 4`.

### Events, raids, and combat
- **Raid schedule:** `Events/RaidScheduler.cs` checks at dawn whether it is time (deferring if the slot is busy), then calls `GameEventSystem.StartEvent<RaidEvent>()`.
- **`Events/RaidEvent.cs` (`OnStart`):** computes an HP budget from the day count (`RaidConfig`), spawns enemies **from the wilderness** (`WildernessTerrain.GetSpawnCells`) via `UnitSpawner.Spawn<Enemy>`, gives each an `EnemyAI` that targets the Citadel, and deploys warriors from the Barracks (`DeployDefenders`). `OnTick` ends the raid on a kill-all (`UnitRegistry.EnemyCount == 0`) or when Citadel HP reaches 0.
- **Combat:** the Citadel has `Combat/Health.cs` (`IDamageable`); units implement `IDamageable` themselves. `Units/UnitRegistry.cs` keeps live counts (so AI does not call `FindObjectsOfType` every frame). AI: `EnemyAI`/`WarriorAI`/`CivilianDefenderAI`.
- **Loss/win:** `UI/GameOverOverlay.cs` polls for Citadel HP <= 0 **or** morale <= 0 to show the screen; `UI/VictoryScreen.cs` listens for the `OnVictory` event from `WinConditionManager`.
- **Wolves (P4):** `RandomEventScheduler` sets `RaidConfig.SetNextRaidScale(0.4)` and triggers a regular `RaidEvent` (smaller budget).

### Dynamic objectives (P4) - `Core/ObjectiveManager.cs`
At dawn: resolves active objectives (success grants a reward, missing the deadline costs morale), and occasionally spawns a new one. `Core/Objective.cs` is plain data (serializable for saves). HUD: `UI/ObjectiveHUD.cs`.

### Save/load (P6) - `Core/SaveLoadManager.cs`
- **Save:** `Capture()` gathers state (resources, day, buildings with workers and HP, population/morale, objectives, raid cadence), then `SaveSystem.Save()` writes it as JSON (`SaveData.cs` is the DTO). Autosave at dawn, plus a manual save while paused.
- **Load (handshake):** the menu sets `PendingLoadScenarioId`, loads the scene, and once the scene and `ScenarioApplier.AppliedThisScene` are ready, `ApplyLoad()` overwrites state (rebuilds buildings via `BuildingSystem.ReconstructBuilding`, reassigns workers, calls `DayNightCycle.SetDayNumber`).

### UI/HUD - two styles
- **`UI/HUDController.cs`** - the main HUD (resources/population/morale), **wired into the scene** (`[SerializeField] TMP` fields), encoded in **Windows-1250, do not edit**.
- **Everything else** - self-bootstraps and builds **its own `Canvas` in code** (sortingOrder around 31000, end screens at 32000). That is why they don't need to be placed in the scene manually.

---

## 5. Conventions and pitfalls (must-know before changing anything)

1. **Encoding:** `HUDController.cs` is Windows-1250; **do not touch it** (risk of mojibake). New files use UTF-8 (Polish characters are fine). This is why beer/season display lives in a separate `SurvivalHUD` instead of being added to `HUDController`.
2. **`AfterSceneLoad` fires once**, so managers must be persistent and use `sceneLoaded` (see section 3B).
3. **Unity 6 API:** use `FindObjectsByType(FindObjectsSortMode.None)` / `FindFirstObjectByType` instead of the deprecated `FindObjectsOfType`/`FindObjectOfType`.
4. **Only one event at a time** (slot in `GameEventSystem`): a raid blocks Drought and vice versa.
5. **`Time.deltaTime`** is used everywhere, so pause and x2/x4 speed work automatically.
6. **The scene is the designer's domain:** layout changes happen in the Unity editor; code generally does not commit them (hence self-bootstrap instead of scene wiring).

---

## 6. Where to start reading (learning path)

1. `Core/GridManager.cs` - the foundation (grid, world, occupancy).
2. `Buildings/BuildingSystem.cs` + `Buildings/BuildingData.cs` - how a building comes to be.
3. `Production/ProductionBuilding.cs` + `Buildings/WorkerSlots.cs` - production and workers.
4. `Core/PopulationManager.cs` + `Core/SettlerRegistry.cs` - model vs physical layer.
5. `Core/DayNightCycle.cs` - the game's rhythm and the event pattern.
6. `Events/BaseGameEvent.cs` -> `GameEventSystem.cs` -> `RaidEvent.cs` - Strategy and raids.
7. `Core/SaveLoadManager.cs` - how the whole state is tied together.

Also see **`docs/PRZEGLAD-GRY.md`** section 20 for a map from "which mechanic" to "which file".
