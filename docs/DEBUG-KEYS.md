# Debug Keys (Citadel Architect)

All keys work ONLY in the gameplay scene (GameScene). They are inactive in the
menu / scenario selection.

| Key | Action                                          | Source (script)            |
| --- | ------------------------------------------------ | --------------------------- |
| 1   | Spawn Civilian under the mouse cursor            | DebugSpawnInput.cs         |
| 2   | Spawn Warrior under the mouse cursor             | DebugSpawnInput.cs         |
| 3   | Spawn Enemy under the mouse cursor               | DebugSpawnInput.cs         |
| N   | Skip to the next time of day (day <-> night)     | DayNightCycle.cs           |
| V   | Force victory (shows VictoryScreen)              | DebugWinLoseInput.cs       |
| K   | Force defeat (Citadel HP -> 0, GameOver)         | DebugWinLoseInput.cs       |
| O   | Force a new dynamic objective (P4)               | DebugP4Input.cs            |
| P   | Force a random event (P4)                        | DebugP4Input.cs            |
| Z   | Jump to the day before winter (winter testing)   | DebugP4Input.cs            |
| G   | Toggle the isometric grid highlight               | GridManager.cs             |

## Details

- **1 / 2 / 3** - the unit appears in the grid cell under the cursor. If the mouse
  is off the grid, the action is skipped (logged to the console).
- **N** - jumps immediately to the next time of day. At dawn (day -> night -> day)
  the day counter increments (useful for testing the "/ 365" victory condition and night behavior).
- **V** - calls `WinConditionManager.TriggerVictory()`. VictoryScreen (subscribed to
  `WinConditionManager.OnVictory`) shows the victory screen and stops time.
- **K** - finds the Citadel building (buildingName == "Cytadela") and deals damage
  equal to its current HP, bringing it to 0. GameOverOverlay (which polls for HP <= 0) shows
  the defeat screen. The static `RaidEvent.OnCitadelDestroyed` event cannot be triggered
  externally, so this key uses the HP -> 0 path instead, which drives the same flow.

- **O** - `ObjectiveManager.DebugSpawnNow()` immediately creates a random dynamic objective
  (resource / population / warriors / building) with a deadline. Shows a banner at the top plus an entry in the OBJECTIVES panel on the left.
- **Z** - `DayNightCycle.SetDayNumber(FirstWinterDay-1)` jumps to the day right before winter. Then
  press **N** twice (night -> dawn) to enter winter at dawn and trigger winter bread consumption.
- **G** - toggles visibility of the `GridLines` container (the isometric diamond grid). Useful for
  seeing the terrain without the grid overlay. The key is configurable via `GridManager` (`toggleGridKey` field).
- **P** - `RandomEventScheduler.DebugFireNow()` immediately fires a random event from the pool
  (Fire / Blizzard [winter] / Rat Plague / Plague / Wild Animals / Good Harvest [non-winter] / Trader /
  Newcomers / Mild Weather). If the event slot is busy (raid/Drought), the attempt is skipped (logged).

## Note on debug buttons (Drought / Raid)

The "Trigger drought" and "Trigger raid" buttons in the HUD are visible ONLY in the
Prototype scenario (sandbox). In normal scenarios, droughts and raids trigger automatically,
so these buttons are hidden (RaidButtonHandler.cs).
