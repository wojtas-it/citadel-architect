# Citadel Architect: Game Overview (state as of 2026-06-10)

Reference document for the team (Filip + Piotr). Describes **all mechanics, debug keys, and implementation
state** after integration into `master` (commit `25a7e11`). `master == piotr/dev` (contains P1-P7 plus
objectives/events plus save/load plus unit sprites/animations).

> **Note on numbers:** numeric values (event effects, rewards/penalties, rates, costs) are **placeholders**
> meant for tuning. Most are `[SerializeField]` on the relevant manager (editable in the Inspector) or
> constants in code. Each mechanic's section notes where to look.

---

## 1. What the game is and the goal

Isometric (2:1) city-builder in Unity (C#, classic MonoBehaviour). The player manages a colony: places
buildings on a grid, runs production chains, and **defends the Citadel from raids**.

**Goal of a single playthrough:** SURVIVE until the end (default **365 days = 1 year**). Along the way,
**objectives** (with penalties for failure) and **random events** appear. The pressure is twofold:
**economic** (production, winter, morale) and **military** (raids).

**Two independent LOSS conditions (OR):**
- Citadel HP **drops to 0**, or
- **Morale drops to 0**.

**VICTORY:** surviving to the target day (`targetDays`, default 365). The "sandbox" scenario
(Prototype) has no limit (endless game).

---

## 2. Time, time of day, speed

| Element | Value | Where |
|---|---|---|
| Day length | **150 s** | `DayNightCycle.dayDuration` |
| Night length | **30 s** | `DayNightCycle.nightDuration` |
| Day counter | "Day X / 365" (top center) | `DayProgressHUD` |
| Game speed | **x1 / x2 / x4** (top right) | `GameSpeedController` (Time.timeScale) |
| Pause | **II** button opens "PAUSED" plus "Resume" plus "Save game" | `GameSpeedController` |

- At night: **production halts**, settlers return home (unless a raid is in progress).
- Time naturally stops on pause (Time.timeScale = 0); all systems use `Time.deltaTime`.

---

## 3. Year and seasons (seasonal axis, P3)

- A year is **4 seasons x 91 days** (`SeasonManager.daysPerSeason = 91`).
- Order: **Spring -> Summer -> Autumn -> Winter** (cyclic). The season is derived from the day number plus the starting season.
- The starting season depends on the scenario (see section 15).
- HUD: "Season: ..." (top center; winter shown in blue) via `SurvivalHUD`.

**Winter (`SurvivalManager`, ticks every dawn):**
- Each settler **eats 1 bread/day** (`breadPerSettlerPerDay`). A shortage causes a **morale drop proportional**
  to the deficit (max `winterMaxDailyMoraleLoss = 15`/day at zero bread).
- Stockpile bread before winter to avoid the penalty.

**Passive morale recovery (any season):** when everyone is housed and fed, **+2 morale/day**
(`passiveRecoveryPerDay`).

---

## 4. Resources and production chains

Resources (`ResourceManager`): **wood, stone, grain, flour, bread, berries, beer**.

**Chains (a building with an input to output, `ProductionBuilding`):**
- **Bakery:** grain -> **bread** (interval ~12 s; bread is produced slower than grain arrives).
- **Brewery:** berries -> **beer** (interval ~14 s).

Base resources are gathered by production buildings (Sawmill = wood, Quarry = stone, Wheat Field = grain,
Gatherers = berries); production scales with the number of **active** workers.

Resource HUD: top left corner (`HUDController`, wood/stone/grain/flour/bread/berries plus population and morale).
**Beer** is added as a separate label (`SurvivalHUD`, top left) because `HUDController` is left untouched
(Windows-1250 encoding). *If the beer label overlaps other resources, adjust `anchoredPosition` in `SurvivalHUD`.*

---

## 5. Buildings

Placement: pick from the menu, see a ghost preview (green = valid, red = invalid), left click places, right click cancels (except the Citadel).
Cannot build on wilderness (forest/mountain). Costs: wood/stone. 50% refund on demolition.

| Building | Role | Notes |
|---|---|---|
| **Citadel** | the colony's heart; has HP, is the raid target | mandatory first building, cannot be demolished, right click does not cancel its placement |
| **House** | population plus housing for settlers | model: 1st-2nd House = +0, each subsequent House = +5 population |
| **Sawmill / Quarry / Wheat Field / Gatherers** | resource production | require workers |
| **Bakery** | grain -> bread | chain |
| **Brewery** | berries -> beer | chain (2x2, wood 15/stone 10, 2 workers) |
| **Tavern** | "Celebrate" event, morale boost | 2x2, wood 20/stone 15, no workers (see section 8) |
| **Barracks** | warrior recruitment plus training (levels) | warriors are deployed during a raid |
| **Hospital** | heals the wounded (2x faster) | 2 patient beds plus 1 worker (see section 10) |

---

## 6. Population, settlers, workers, roles

- **Population** (`PopulationManager`): `currentPopulation` (idle), `usedPopulation` (assigned),
  `maxPopulation` (from buildings plus event bonuses). Role counters: Warriors / Workers / Wounded.
- **Physical settlers** (`SettlerRegistry`): civilians on the grid, automatically reconciled to match the
  population counters (spawn/despawn). At dawn they go to work, at dusk they go home.
- **Assigning a worker** (building panel, `WorkerSlots.AssignOne/UnassignOne`): consumes idle
  population; production starts once the settler arrives (or immediately if the physical layer is absent).
- **Homeless** (a settler with no House): at dusk, **-2 morale per homeless settler** (`SettlerRegistry.homelessMoralePenalty`).
  Place a House and the homeless are housed immediately.

---

## 7. Morale (0-100)

Global value, `PopulationManager.morale`. **0 = loss.**

**Decreases:** winter without bread; homeless settlers at dusk; missed objectives; negative events (Fire, Rat Plague,
Plague, Blizzard).
**Increases:** passive recovery (+2/day when everyone is housed and fed); completed objectives;
positive events (Trader/Newcomers give no morale, but Mild Weather gives +8); **Tavern "Celebrate"**.

---

## 8. Tavern: "Celebrate" (P3)

Click the Tavern to open a panel with a **"Celebrate"** button: costs **5 bread + 3 beer** for **+20 morale**,
with a **3 day** cooldown (`KarczmaPanel`). This creates demand for the beer economy (Brewery) as morale support.

---

## 9. Raids (defense)

- **Schedule** (`RaidScheduler`): no raid for the first few days (grace period, about 3 days), then every few days,
  with the interval shrinking over time. Only 1 event can be active at a time (a raid blocks other events and vice versa).
- **Spawn:** enemies come **from the wilderness** (forest/mountain at the map edge; `WildernessTerrain`), spread out.
- **Strength budget** grows with the day number (`RaidConfig`: base HP 60 + 20/day). The enemy type mix grows
  with the raid number.
- **Defense:** warriors from the Barracks are physically deployed for the duration of the raid (and return afterward); civilians
  hide or fight. A rally flag can be set for the Barracks.
- The **Citadel** has an HP bar (shown during raids). HP = 0 means a loss.
- **Map:** 100x100 with a wilderness border (thickness 8). Mountains block paths.

**Unit sprites/animations (Filip):** units have 8-direction sprites plus walk/attack animations
(`UnitVisualSet` plus `Assets/Resources/UnitVisuals/*` and `Assets/Characters/*`). Visual types: Villager,
Warrior, Archer, Swordsman, Wolf.

---

## 10. Citadel repair (P7)

Click the Citadel to open a panel with **+Wood / +Stone** (`CitadelRepair`): each unit of resource gives +1 HP
(proportionally). **Blocked during a raid.** `Health.Heal` does not revive the Citadel from 0 HP.

---

## 11. Healing the wounded (HealingManager)

When a settler/warrior is **defeated** in a raid, they become **wounded** (`PopulationManager.RegisterInjured`):
**no body remains on the map and they do nothing** until healed. Once healed, they return to the idle pool.

**Healing rate depends on location:**
| Location | Rate | Time to full |
|---|---|---|
| Hospital (with a worker) | `hospitalRatePerDay = 1.0`/day | ~1 day (2x faster) |
| A free bed in a House | `homeRatePerDay = 0.5`/day | ~2 days |
| **Homeless** (no free bed) | `0.5 x homelessRateMultiplier(0.5)` = 0.25/day | ~4 days (2x slower) |

Hospital: 2 patient beds plus 1 worker slot; without a worker it only heals at the home rate. Free beds
are counted via `Building.HousingFree` (Houses). HUD: "Wounded in treatment: N, hospital X/Y, homeless M (2x slower)"
(`HealingDisplay`).

---

## 12. Dynamic objectives (P4)

`ObjectiveManager` (the OBJECTIVES panel on the left, `ObjectiveHUD`). Objectives appear **randomly** (the first around day 5,
every 12-22 days after that, max 3 at once), each with a **deadline** (8-16 days) and a weight of 1-3.

**Types:** resource ("Collect X wood"), population ("Reach X settlers"), military ("Have X
warriors"), construction ("Build a: House/Sawmill/Gatherers/Bakery/Brewery/Barracks").

- **Success within the deadline:** **+morale (5 x weight)** plus resources (wood 15 x weight, stone 10 x weight).
- **Missed (past the deadline):** **-morale (6 x weight)**, proportional to the weight.

---

## 13. Random events (P4)

`RandomEventScheduler` fires them randomly (about every 90-220 s of game time, starting day 3, when the event slot is free), filtered
by season. Each shows a **banner** (`NotificationBanner`, top center), and timed events show a **countdown
bar** "Name: Xs" (`ActiveEventHUD`).

| Event | Type | Effect | Duration |
|---|---|---|---|
| **Fire** | negative | -30 wood, -5 morale | instant |
| **Rat Plague** | negative | -25 grain, -15 bread | instant |
| **Blizzard** (winter only) | negative | -10 morale, -10 bread | ~30 s |
| **Plague** | negative | **all production (and gathering) halts**, -12 morale | ~45 s |
| **Wild Animals** | negative | a light wolf raid (0.4x budget scale) | until defeated |
| **Good Harvest** (non-winter) | positive | +40 grain, +25 berries | instant |
| **Trader** | positive | +20 wood, +20 stone | instant |
| **Newcomers** | positive | +3 population | instant |
| **Mild Weather** | positive | +8 morale | instant |

> **Drought** (pre-existing) pauses **only gathering** (grain/berries). **Plague** pauses **everything**.
> Manual Drought/raid buttons are only available in the Prototype scenario.

---

## 14. Notifications and HUDs (self-bootstrap, own Canvases)

- `NotificationBanner`: a toast at the top (Good/green, Bad/red, Info/yellow), reused by objectives and events.
- `ActiveEventHUD`: progress bar for the active timed event, with a countdown.
- `ObjectiveHUD`: the OBJECTIVES panel (left side).
- `SurvivalHUD`: season (top center) plus beer (top left).
- `DayProgressHUD`: "Day X / 365" (top center).
- End screens: `VictoryScreen` ("YOU WIN!"), `GameOverOverlay` ("YOU LOSE!", shown when Citadel HP hits 0 OR morale hits 0).

---

## 15. Scenarios and menu

The main menu (`MainMenuUI`, scene **MainMenu**) is built in code, showing **4 scenario cards**. The menu is
**persistent and rebuilds itself on every entry** (including after a game ends), so the 4 scenarios are
always visible (the previous screen is covered).

| Scenario | Raid x | Start (wood/stone/grain/bread) | Starting season | Goal |
|---|---|---|---|---|
| **Peaceful Valley** | 0.6 | 100/80/60/20 | Spring | 365 days |
| **Harsh Winter** | 1.0 | 60/40/30/10 | **Winter** | 365 days |
| **Siege** | 1.6 | 40/25/20/0 | Autumn | 365 days |
| **Prototype** (sandbox) | 1.0 | 50/30/20/0 | Spring | no limit, plus debug buttons (drought/raid) |

`ScenarioApplier` seeds the game on entering GameScene (target days, raid intensity, resources, starting season).

---

## 16. Save / load (P6)

- **One slot per scenario:** `save_{scenarioId}.json` in `Application.persistentDataPath`. Starting a new game
  on a different scenario **does not erase** saves for other scenarios.
- **Autosave at dawn** (outside of a raid, while the game is running) plus a **manual save** ("Save game" button while paused; blocked
  during a raid).
- **Menu:** "Resume" (active when a save exists for the selected scenario) loads the state; "New game" with an existing
  save asks for **overwrite confirmation**.
- **What is saved:** resources, day (hence season), target day, buildings (type, position, workers, HP, Barracks level),
  population plus morale, objectives, raid cadence. Raid units are **not persistent** (saves only happen between raids).
  Loading resumes at dawn of the saved day.

---

## 17. Debug keys (in-game only; full list: `docs/DEBUG-KEYS.md`)

| Key | Action |
|---|---|
| **1 / 2 / 3** | spawn under the cursor: Civilian / Warrior / Enemy |
| **N** | skip to the next time of day (day <-> night; dawn = +1 day) |
| **V** | force VICTORY |
| **K** | force LOSS (Citadel HP -> 0) |
| **O** | force a new dynamic OBJECTIVE |
| **P** | force a random EVENT (skipped if the slot is busy) |
| **Z** | jump to the day before winter (winter testing); then **N x2** to enter winter at dawn |

---

## 18. Architecture / patterns (for Filip)

- **Self-bootstrap PERSISTENT** plus `SceneManager.sceneLoaded`: most managers/HUDs create themselves
  (`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` plus DontDestroyOnLoad), so they **do not need to be wired into the
  scene**. IMPORTANT: `AfterSceneLoad` fires **once** (in MainMenu), so everything re-arms on every
  `sceneLoaded` event (otherwise it would disappear after returning to the menu or re-entering GameScene).
- **No ECS/DOTS**: classic MonoBehaviour. No `.asmdef` (a single default assembly).
- **Singletons:** `ResourceManager`, `PopulationManager`, `GameEventSystem`, `DayNightCycle`, `GridManager`,
  `SeasonManager`, `WinConditionManager`, `RaidConfig`, `HealingManager`, `SettlerRegistry`, `ScenarioManager`.
- **Events** (Strategy): `BaseGameEvent` plus `GameEventSystem.StartEvent<T>()`; 1 active at a time (raid/drought/
  P4 events share the slot).
- **Encoding:** `HUDController.cs` is Windows-1250; **do not edit it** (risk of mojibake). New files use UTF-8
  (Polish characters are fine in UI strings).
- **Unity 6 API:** use `FindObjectsByType(FindObjectsSortMode.None)` / `FindFirstObjectByType`
  (the old `FindObjectsOfType`/`FindObjectOfType` are deprecated).

---

## 19. Implementation state

**Done and on master (`25a7e11`):**
- P1: time/time of day, x1/x2/x4 speed, pause, victory condition (365 days), Victory screen.
- P2: 100x100 map plus wilderness plus enemy spawn from the wilderness.
- P3: seasons, winter bread consumption to morale, passive recovery, Tavern, beer chain (Brewery),
  loss at 0 morale.
- P4: dynamic objectives plus random events plus notification banner plus active event bar.
- P5: scenarios (4) plus main menu.
- P6: save/load (per-scenario slot, autosave plus manual, Resume/New game).
- P7: Citadel repair.
- Healing the wounded (home/hospital/homeless), fixed loss conditions, post-game menu.
- **Filip:** 8-direction sprites plus walk/attack animations for units.

**Needs tuning (placeholders):** event effects, objective rewards/penalties, healing rates, raid intensity,
winter consumption, objective/event frequency, beer label position.

**Possible next steps:** balance, more content (enemy types/buildings), **final isometric art** (separate
milestone, backgrounds/tiles/buildings), more complete end-to-end tests.

---

## 20. Where to find things (file map)

| Area | File(s) |
|---|---|
| Time/time of day | `Core/DayNightCycle.cs`, `UI/DayProgressHUD.cs` |
| Speed/pause/save button | `Core/GameSpeedController.cs` |
| Seasons | `Core/SeasonManager.cs`, `UI/SurvivalHUD.cs` |
| Winter/morale recovery | `Core/SurvivalManager.cs` |
| Resources | `Core/ResourceManager.cs` |
| Production/chains | `Production/ProductionBuilding.cs`, `Buildings/Editor/{Browar,Karczma,Piekarnia}Setup.cs` |
| Buildings/placement | `Buildings/BuildingSystem.cs`, `Buildings/Building.cs`, `Buildings/BuildingData.cs` |
| Population/settlers | `Core/PopulationManager.cs`, `Core/SettlerRegistry.cs`, `Buildings/WorkerSlots.cs` |
| Morale/Tavern | `UI/KarczmaPanel.cs` |
| Raids | `Events/{RaidEvent,RaidConfig,RaidScheduler}.cs`, `Grid/WildernessTerrain.cs` |
| Citadel HP/repair | `Combat/Health.cs`, `UI/CitadelHealthBar.cs`, `UI/CitadelRepair.cs` |
| Healing | `Core/HealingManager.cs`, `Buildings/HospitalBuilding.cs`, `UI/HealingDisplay.cs` |
| Objectives | `Core/ObjectiveManager.cs`, `Core/Objective.cs`, `UI/ObjectiveHUD.cs` |
| Events | `Events/GameEventSystem.cs`, `Events/BaseGameEvent.cs`, `Events/*Event.cs`, `Events/RandomEventScheduler.cs` |
| Notifications | `UI/NotificationBanner.cs`, `UI/ActiveEventHUD.cs` |
| Victory/loss | `Core/WinConditionManager.cs`, `UI/VictoryScreen.cs`, `UI/GameOverOverlay.cs` |
| Scenarios/menu | `Scenarios/{ScenarioData,ScenarioCatalog,ScenarioManager,ScenarioApplier}.cs`, `UI/MainMenuUI.cs` |
| Save/load | `Core/{SaveData,SaveSystem,SaveLoadManager}.cs` |
| Units/sprites (Filip) | `Units/{Unit,EnemyAI,UnitSpawner,UnitVisualSet}.cs`, `Resources/UnitVisuals/*` |
| Debug | `Units/DebugWinLoseInput.cs`, `Units/DebugP4Input.cs`, `docs/DEBUG-KEYS.md` |
