# Changelog: "Defense Loop" milestone

**Range:** baseline `12c2f4a` (Etap 3 prototype) to HEAD (2026-05-30)
**Scale:** 259 commits, **47 new C# scripts**, **9 modified** existing files, **+8274 / -195 lines** (56 .cs files), 3 new ScriptableObject assets

This milestone added a full "settlement defense" gameplay layer on top of the prototype (grid + building + resources + population + Drought). Changes are grouped by system below, with what was added in each phase and what was touched in the existing code.

---

## New files (47 scripts), by system

### Units (foundation): Phase 1
- `Units/Unit.cs` - abstract unit base: grid position, HP/damage/attackInterval, movement (lerp plus path following), melee combat (8-adjacency), death, sub-cell offset, `GoTo/ReturnHome/OnArrived`, `SetVisible` (hides when entering a building), HP bar.
- `Units/Civilian.cs` / `Warrior.cs` / `Enemy.cs` - concrete unit types (gray/blue/red); per-type stats; Civilian is a full settler (home/work state, hide/defend, enter/leave building).
- `Units/UnitSpawner.cs` - runtime unit factory (generated sprite; per-type shape, color, and label for enemies).
- `Units/DebugSpawnInput.cs` - hotkeys 1/2/3 (spawn under the mouse), debug.
- `Units/Editor/UnitSpawnerMenu.cs` - editor menu, Spawn at Mouse.

### Event framework (Strategy refactor): Phase 1
- `Events/BaseGameEvent.cs` - abstract event (OnStart/OnTick/OnEnd, Duration, Finish seam).
- `Events/DroughtEvent.cs` - Drought moved from hardcoded to Strategy (120s, regression-free).

### Pathfinding: Phase 2
- `Pathfinding/Pathfinder.cs` - 8-direction A* (octile heuristic), corner-cutting blocked, nearest-reachable fallback, performant for 30+ units.

### Raid UI: Phase 1/5/7
- `UI/RaidButtonHandler.cs` - "Trigger raid" button (runtime).
- `Units/UnitRegistry.cs` - registry of live units (enemies/defenders, counters).
- `UI/BuildingSelector.cs` - clicking a building selects it (opens panel).
- `UI/BuildingPanelController.cs` - building panel: assign/unassign workers, Recruit, Flag, Train.

### Combat + HP: Phase 3
- `Combat/IDamageable.cs` - damage contract (CurrentHP/MaxHP/TakeDamage/OnHealthChanged) shared by units and the Citadel.
- `Combat/Health.cs` - HP component for the Citadel (150).
- `UI/UnitHealthBar.cs` - reusable world-space HP bar (units and Citadel); hides along with its unit.

### Settlers + Barracks + workforce management: Phase 4
- `Buildings/WorkerRole.cs` - role enum (Worker/Warrior).
- `Buildings/WorkerSlots.cs` - manual worker assignment (0..max), activation on arrival, Barracks level (training), warrior recruitment, death reconciliation.
- `UI/PopulationRolesDisplay.cs` - population counter broken down by role (idle / warriors / workers / wounded).

### Physical settlers + home-work movement + sub-cell: Phase 4.2 (foundation)
- `Core/SettlerRegistry.cs` - ties the counter-based population model to physical civilians: spawn per house, reconcile, movement on assignment, night/dawn routine, auto-housing (homeless move into a House once placed), morale penalty for homelessness at night, "enter building" (hide).

### Healing + Hospital: Phase 4.1
- `Core/HealingManager.cs` - the wounded are not permanently lost; they heal over days (home = 2 days, Hospital = 1 day), with progress transfer and return to the pool.
- `Buildings/HospitalBuilding.cs` - Hospital (2 beds, 1 worker).
- `UI/HealingDisplay.cs` - "In treatment" HUD.

### Raid + enemy AI + rally flag: Phase 5
- `Events/RaidEvent.cs` - raid: spawns enemies from the edge based on an HP budget, attacks the Citadel, deploys/returns warriors, ends when enemies are dead, detects Game Over.
- `Events/RaidConfig.cs` - raid tuning knobs (HP/damage budget, type mix, warning, raid counter).
- `Events/CitadelTarget.cs` - caches the Citadel as a target (ring, adjacency).
- `Units/EnemyAI.cs` - enemy AI: march toward the Citadel, hunt a defender within range (~3), attack; includes a ranged branch (archer).
- `Units/WarriorAI.cs` - defender warrior AI: default defense plus rally flag targeting.
- `Units/RallyController.cs` - per-Barracks rally flag.
- `Units/FlagPlacement.cs` - place/clear the flag (ghost preview, right click).

### Civilian behavior: Phase 6
- `Units/CivilianRaidController.cs` - hide/defend state for the whole settlement during a raid.
- `Units/CivilianDefenderAI.cs` - civilian defender (warrior AI without a flag, lower stats).

### Enemy types + auto-raid: Phase 8
- `Units/EnemyData.cs` - ScriptableObject stats per type (Wolf/Archer/Swordsman).
- `Units/EnemyLabel.cs` - world-space label over an enemy (type).
- `Events/RaidScheduler.cs` - auto-triggers raids (grace period in days, escalation).

### Ranged combat: Phase 9
- `Combat/RangedAttack.cs` - ranged attack (instant hit plus LineRenderer).

### Day/Night: Phase 10
- `Core/DayNightCycle.cs` - 3min/1.5min cycle, IsNight, day counter, night overlay, skip hotkey.
- `UI/DayNightDisplay.cs` - time-of-day HUD plus countdown.

### Training: Phase 12
- `Buildings/KoszaryTraining.cs` - warrior training (progress bar, escalating bread cost, pauses at night).
- `Units/WarriorLabel.cs` - L1/L2/L3 level label over a warrior.

### Raid UI + Game Over: Phase 7
- `UI/CitadelHealthBar.cs` - HP bar above the Citadel.
- `UI/RaidCounterDisplay.cs` - Enemies/Defenders counters.
- `UI/RaidWarningDisplay.cs` - "RAID INCOMING!" warning.
- `UI/RaidLogReporter.cs` - raid entries in the GameLog.
- `UI/GameOverPanel.cs` - Game Over screen (restart / menu).

### Tools
- `Editor/DefenseLoopSetup.cs` - `Tools > Citadel > Setup Defense Loop` (one click: creates EnemyData assets, managers, UI).

### New assets (ScriptableObject)
- `Units/Data/Wilk.asset`, `Lucznik.asset`, `Miecznik.asset` - 3 enemy types (red, different shapes; the archer is ranged).
- *(Koszary.asset / Hospital.asset are created in-scene by the user or by auto-setup)*

---

## Modified existing files (9): what and why

| File | +/- | Change |
|------|-----|--------|
| `Events/GameEventSystem.cs` | +114 | Refactored to Strategy: `StartEvent<T>/IsActive<T>/GetActive<T>`, a dictionary of active events, one-event-at-a-time rule, legacy `StartDrought()` kept for the in-scene button. |
| `Grid/GridManager.cs` | +45 | `Instance` singleton plus `Dictionary<Vector2Int,Unit>` (unit occupancy), `GetUnitAt`, `OnGridChanged` event (re-path plus auto-rehome), bounds/world helpers. |
| `Production/ProductionBuilding.cs` | ~68 | Auto-assign replaced with **manual assignment** (production scales with worker count), pauses at night/Drought/raid, production starts once a worker arrives. |
| `Core/PopulationManager.cs` | +73 | Role counters (warriors/workers/idle/wounded), `RegisterInjured/ReturnHealed`, death hook that produces a wounded settler. |
| `Buildings/BuildingSystem.cs` | ~228 | Center-anchored footprint (fixes B1), right click cancels placement, emits OnGridChanged, House population model `(N-2)*5`. |
| `Buildings/Building.cs` | +106 | Attaches `Health` (maxHP > 0) / `WorkerSlots` (maxWorkers > 0); housing applies **only to "House"** (Citadel is not housing); entrance/stand cells. |
| `Buildings/BuildingData.cs` | +23 | New fields: `maxWorkers`, `isBarracks`, `isHealer`, `maxHP`, recruitment costs. |
| `UI/EventTimerDisplay.cs` | ~65 | Distinguishes Drought vs Raid (raid now shows "RAID!" instead of the wrong "DROUGHT"). |
| `Buildings/Editor/BuildingDataCreator.cs` | ~15 | Removed the legacy `workersRequired` field. |

*(`Pathfinding/Pathfinder.cs`, `Units/*`, `Combat/*`, `Core/SettlerRegistry.cs`, etc. are NEW files, see above. `UI/HUDController.cs` was intentionally left untouched, Windows-1250 encoding; all new HUD elements are separate components.)*

---

## What this milestone added to the game (player perspective)
Physical settlers walking between home and work (morning to work, night to home, homeless lose morale); manual worker assignment that scales production; Barracks with warrior recruitment and training; a Hospital that heals the wounded; **raids** (3 enemy types, budget grows over time, auto-triggered); enemies attacking the Citadel; warriors defending plus **rally flag control**; civilians hiding or defending; archers firing from range; a day/night cycle; a full raid UI plus a Game Over screen.

---

*Generated 2026-05-30. State confirmed by playtesting: the core loop (building, raids, settlers, day/night, combat) works.*
