# Piekarnia (Bakery) - Implementation Summary

Adds a chain-production building: Piekarnia consumes wheat (zboze) and produces
bread (chleb), making warrior training (which costs chleb) usable and turning
bread into a real economic resource.

ASCII only (Buildings files are Windows-1250; new code uses no Polish diacritics).

## Resource keys used (exact)

- Input  (wheat / zboze): "zboze"  -- same key Pole Zboza produces; confirmed in ResourceManager
- Output (bread / chleb): "chleb"  -- same key warrior recruitment/training consumes
- (Note: ResourceManager also has "maka" (flour); NOT used. Piekarnia goes zboze -> chleb directly.)

All keys are matched case-insensitively by ResourceManager (Add/Remove/GetResourceAmount use ToLower()).

## Per-file changes

### Assets/Scripts/Buildings/BuildingData.cs  (MODIFIED)
Added two serialized fields after the existing Production block:
- `public string inputResource = "";`  -- empty = no input (legacy behavior)
- `public int inputAmount = 0;`         -- input units consumed per cycle
Backward compatible: all existing assets keep empty inputResource.

### Assets/Scripts/Production/ProductionBuilding.cs  (MODIFIED)
- Added `inputResource` / `inputAmount` serialized fields (mirror BuildingData).
- `StartProduction()`: if its own inputResource is empty, lazily pulls input from
  `GetComponent<Building>().buildingData` (BuildingSystem.PlaceBuilding copies only
  the OUTPUT fields onto the component, so input is resolved here -- this is why no
  edit to BuildingSystem.cs was needed).
- `Produce()` now returns bool: when inputResource is set, it first tries
  `ResourceManager.RemoveResource(inputResource, inputAmount)`. If that fails
  (not enough input) it skips the cycle and returns false; the Update timer is
  therefore NOT reset, so production resumes the instant input becomes available.
  A throttled log ("<building>: brak <input> ...", every 3s) avoids console spam.
- Reuses ALL existing pause logic unchanged: night (DayNightCycle.IsNight),
  raid (RaidEvent active), drought (DroughtEvent), and worker scaling
  (effectiveInterval = productionInterval / ActiveWorkers).
- Backward compatible: empty inputResource -> Produce() always returns true ->
  identical to previous behavior for Tartak / Pole Zboza / Kamieniolom / Zbieracze.

### Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs  (MODIFIED)
- `CreateAsset(...)` helper extended with optional `inputResource` / `inputAmount`
  params (default "" / 0) and now sets them on created BuildingData. Existing
  callers unchanged (defaults preserve behavior).

### Assets/Scripts/Buildings/Editor/PiekarniaSetup.cs  (NEW, + .meta)
- Menu: `Tools > Citadel > Create Piekarnia Asset`.
- Creates/updates `Assets/Scripts/Buildings/Data/Piekarnia.asset` via
  `ScriptableObject.CreateInstance<BuildingData>()` + `AssetDatabase.CreateAsset`
  (proper GUID + .meta, exactly like Tartak/Pole Zboza). Re-running updates in
  place (idempotent, no duplicate).
- Generates a procedural placeholder sprite (orange 64x64) stored as a sub-asset
  of the BuildingData, so there is no separate PNG to import. If a sprite is later
  assigned by hand, the menu will not overwrite it.
- Piekarnia values (placeholder balance, tune during testing):
  name "Piekarnia"; gridSize 2x2; spriteScale 0.25; woodCost 15; stoneCost 10;
  maxWorkers 2; isProducer true; producedResource "chleb"; productionAmount 1;
  productionInterval 6; inputResource "zboze"; inputAmount 1; canBeDestroyed true.

## Why BuildingSystem.cs / the scene were NOT edited

BuildingSystem.cs (the runtime placer) and GameScene.unity are outside the
allow-list / forbidden. BuildingSystem.PlaceBuilding adds ProductionBuilding and
copies only the output fields; input is instead resolved at runtime from
Building.buildingData, so the chain works WITHOUT touching BuildingSystem.
Adding Piekarnia to the build menu IS a scene edit and is left to the user (below).

## Compile sanity

- Braces balanced in all four files (verified).
- No duplicate field declarations (verified).
- New code is pure ASCII; encoding of existing Windows-1250 files unchanged
  (no BOM added, original high bytes preserved).

## Commits (in this worktree, branch worktree-agent-a4fd00be5f410e824)

1. feat(production): optional input resource (chain production)
   -- BuildingData.cs, ProductionBuilding.cs
2. feat(buildings): Piekarnia asset creator (zboze -> chleb)
   -- PiekarniaSetup.cs (+ .meta), BuildingDataCreator.cs

==================================================================
## UNITY STEPS FOR USER (manual, cannot be scripted from here)
==================================================================

1. Open the project in Unity and let it recompile (no errors expected).

2. Create the asset:
   Menu: Tools > Citadel > Create Piekarnia Asset
   -> creates Assets/Scripts/Buildings/Data/Piekarnia.asset (with placeholder
      orange sprite). Re-running is safe (updates in place).

3. Register Piekarnia in the build system (SCENE EDIT - must be done by you):
   a. Open scene GameScene.unity.
   b. Select the BuildingSystem GameObject in the Hierarchy.
   c. In the Inspector, find "Building Data - ScriptableObjects" >
      "Available Buildings" (array). Increase its Size by 1 and drag
      Piekarnia.asset into the new slot.

4. Add a build-menu button for Piekarnia (SCENE/UI EDIT - by you):
   - Wherever the existing build buttons live, add a button whose onClick calls
     BuildingSystem.SetBuildingType("Piekarnia")  (exact string "Piekarnia",
     matched case-insensitively against BuildingData.buildingName).
   - Copy an existing producer button (e.g. Tartak) and just change the string
     argument to "Piekarnia".

5. (Optional) Replace the placeholder sprite:
   - Select Piekarnia.asset, assign a real Sprite to its "Sprite" field
     (the menu will not overwrite a hand-set sprite).

6. Test the chain in Play mode:
   a. Place the Citadel, then build at least one Pole Zboza and assign a worker
      so wheat (zboze) accumulates.
   b. Build a Piekarnia and assign 1-2 workers.
   c. Watch resources: zboze should decrease while chleb increases each cycle.
      If wheat runs out, Piekarnia pauses and logs "Piekarnia: brak zboze ..."
      (throttled), then resumes automatically once wheat is available again.
   d. Confirm warrior training in Koszary can now spend the produced chleb.

7. Balance pass (numbers are placeholders): adjust on Piekarnia.asset in the
   Inspector -- inputAmount, productionAmount, productionInterval, woodCost,
   stoneCost, maxWorkers -- to taste. No code change required.

Note: the asset itself (Piekarnia.asset) is intentionally NOT committed here --
it must be generated inside Unity (step 2) so Unity assigns a valid GUID/.meta.
