# Hardening pass: raid / combat system

Focused fixes to the raid spawn + setup path. ASCII-only additions (encoding trap). No scene/
STATE/ROADMAP/REQUIREMENTS files touched. Allow-list files only.

## Files changed

### Assets/Scripts/Events/RaidEvent.cs (Fix 1 + Fix 2)
- Added constants `FALLBACK_ENEMY_LABEL = "wrog"` and `FALLBACK_ENEMY_SHAPE = EnemyShape.Diamond`
  -- the hard-coded last-resort visual.
- SpawnWave() now:
  - Fix 1: if `cfg.PickType(...)` returns null, it falls back to `cfg.FallbackType` explicitly.
    If the type is STILL null (no config / empty mix / null fallbackType), the enemy now gets a
    visual anyway via the new `UnitSpawner.ApplyEnemyFallbackVisual(...)` (RED diamond + "wrog"
    label). Result: every spawned enemy is always shaped + colored + labeled -- never a shapeless
    white square that reads as a civilian.
  - Fix 2: instead of re-rolling a random edge cell each iteration, it pre-builds a list of
    DISTINCT free cells on the chosen edge via the new `BuildFreeEdgeCells(...)` helper (filters
    building- AND unit-occupied cells, Fisher-Yates shuffled), then consumes them in order. Two
    enemies in the same wave can no longer land on the same cell. A defensive re-check of occupancy
    is kept right before spawn.
- Added helper `BuildFreeEdgeCells(grid, edge, w, h)`.
- Note: the old `RandomCellOnEdge(...)` is now unused but left in place (harmless private method;
  removing it would expand the diff). Not an error/warning.

### Assets/Scripts/Units/UnitSpawner.cs (Fix 1 + Fix 2)
- Fix 2: `Spawn<T>` now rejects a cell already occupied by a UNIT (new `IsCellOccupiedByUnit`
  guard), mirroring the existing building-occupancy guard. Previously only buildings were checked
  and `GridManager.RegisterUnit` would silently overwrite an existing unit. Verified all callers
  (SettlerRegistry spiral, RaidEvent edge/deploy cells, debug spawn tools) pre-pick free cells, so
  this only rejects genuine collisions -- it does not break civilians/warriors.
- Fix 1: added `ApplyEnemyFallbackVisual(enemy, shape, color, label)` -- applies a generated shape
  sprite + color + label directly (no EnemyData asset needed). Used by RaidEvent when no EnemyData
  exists at all.

### Assets/Scripts/Events/RaidConfig.cs (Fix 1)
- Added public getter `FallbackType => fallbackType` so RaidEvent can read the configured fallback
  EnemyData and guarantee a non-null type whenever the inspector field is set.

### Assets/Scripts/Editor/DefenseLoopSetup.cs (Fix 3 + Fix 4)
- Fix 3: changed the DEFAULT mix schedule (only written when `mixSchedule` is empty at edit time).
  Raid #1 bracket changed from 100% Wilk to 70% Wilk / 20% Lucznik / 10% Miecznik. Raid #3 bracket
  softened to 50/30/20. Raid 5+ and 7+ brackets unchanged (40/35/25 and 25/40/35). Gentle ramp,
  raid #1 still easy (HP budget ~60) but no longer single-type.
- Fix 4: Group E ("Koszary panel buttons") no longer silently SKIPS when no BuildingPanelController
  exists. It now auto-creates a full host via the new `CreateBuildingPanelController()` (reuses the
  existing Canvas/button/TMP helpers): panelRoot card + title + slots label + assign/unassign/
  recruit buttons + recruit cost, all wired through SerializedObject (private SerializeFields). The
  caller then wires Trenuj/Flaga/progress/cost as before. The controller wires its own onClick
  handlers + Show/Hide at runtime, so we only create + serialize references. Idempotent (re-finds
  the "BuildingPanel" child). `BuildingPanelController.cs` itself was NOT touched (out of allow-list).

## UNITY STEPS FOR USER

These code changes compile on import. The Fix 3 default mix and (some of) Fix 4 only take effect on
a FRESH setup run, because your existing scene already has authored data.

1. Fix 3 (enemy mix from raid #1): the new default mix is only WRITTEN when `RaidConfig.mixSchedule`
   is empty. Your scene already has an authored schedule, so do ONE of:
   - In the Inspector on the `RaidManager` GameObject -> `RaidConfig` -> `mixSchedule`, set Size to
     0, then run `Tools > Citadel > Setup Defense Loop` (it will rebuild the 4 brackets with the new
     raid-#1 70/20/10 mix), OR
   - Hand-edit the first bracket (`fromRaidNumber = 1`) directly: set its weights to
     Wilk = 70, Lucznik = 20, Miecznik = 10 (add the Lucznik/Miecznik EnemyData refs if the bracket
     currently only has Wilk).
   Also confirm `RaidConfig.fallbackType` is set to the Wilk EnemyData (Fix 1 reads it).

2. Fix 4 (Trenuj/Flaga always created): run `Tools > Citadel > Setup Defense Loop` (or
   `Tools > Citadel > Setup Raid UI`). If a `BuildingPanelController` already exists in your scene,
   nothing changes (Trenuj/Flaga wired as before). If one does NOT exist, the setup now auto-creates
   a "BuildingPanel" card on the HUD Canvas with the controller + all buttons wired, so the Trenuj
   button is always present. If you already have a hand-built assignment panel, KEEP using it -- the
   auto-create only fires when none is found.

3. Press Ctrl+S to save the scene after running the setup menu.

4. Fix 1 + Fix 2 (visuals + no stacking) need no manual step -- they are pure runtime logic. Trigger
   a raid and confirm enemies are red/shaped/labeled and spread along one edge (not stacked).

## Skipped / not done
- Nothing skipped. All four fixes implemented inside the allow-list. `BuildingPanelController.cs` was
  deliberately not edited (out of allow-list); Fix 4 wires it from the editor setup only.
