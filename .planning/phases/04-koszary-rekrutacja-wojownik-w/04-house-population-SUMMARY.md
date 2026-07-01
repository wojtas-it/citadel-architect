# House Population Model — max(0, (N-2)) * 5

## What changed

Houses (`buildingName == "Dom"`) no longer contribute a flat `+5` max-population each. Instead all
Houses TOGETHER contribute **`max(0, (N-2)) * 5`**, where `N` is the current number of Houses placed.
So the 1st and 2nd House add `+0`, and every House from the 3rd onward effectively adds `+5`
(3rd -> +5, 4th -> +5, ...). The **Citadel ("Cytadela", +10)**, **Koszary**, and every other building are
**unchanged** — they still use the existing flat `BuildingData.populationProvided` path. `House.asset`
keeps `populationProvided: 5` untouched; the `(N-2)` logic lives entirely in code.

## How it stays consistent (place + remove)

All changes are in `Assets/Scripts/Buildings/BuildingSystem.cs`. A private field
`appliedHousePopulation` tracks how much max-population the Houses currently contribute. A helper
`SyncHousePopulation(int houseCount)` recomputes the desired House population
(`Mathf.Max(0, houseCount - 2) * 5`), compares it to `appliedHousePopulation`, and applies only the
**delta** via `PopulationManager.AddMaxPopulation(delta)` / `RemoveMaxPopulation(-delta)`, then stores
the new desired value. House detection uses `IsHouse(BuildingData)` (case-insensitive compare to "Dom").
`CountHouses()` counts live `Building` instances whose data is a House.

- **Place** (`PlaceBuilding()`): the new Building is already Instantiated + Initialized before the
  population block, so `CountHouses()` already includes it -> the helper is called with the correct
  post-place `N`. For a House the flat `AddMaxPopulation(populationProvided)` path is **skipped**
  (no double-add).
- **Remove** (`RemoveBuilding()`): the House being removed is still alive in the scene when the
  population block runs (`Destroy(building.gameObject)` is deferred to end of frame, so
  `FindObjectsOfType<Building>()` still returns it), so the helper is called with `CountHouses() - 1`
  (the post-remove count). This reverses the contribution correctly (4->3 removes 5, 3->2 removes 5,
  2->1 / 1->0 remove 0). The count is clamped at 0.

Because the helper always drives total House population to `max(0,(N-2))*5` and only applies deltas
through `PopulationManager`, the `OnPopulationChanged` event still fires and `SettlerRegistry`
reconciles physical civilians normally — no desync.
