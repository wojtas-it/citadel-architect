# Raid hardening + Bakery: test checklist (branch `piotr/dev`)

Changes merged into `piotr/dev` (2 merges): **raid robustness** (Fix 1-4) + **Bakery** (grain to bread chain).
First do the EDITOR STEPS (once), then the PLAY SCENARIOS. If something does not work, paste the Console log.

---

## A. Editor steps (do once, before testing)

1. **Open the project and wait for recompilation. Expected: 0 errors.** If there are CS errors, paste them and stop here.
2. **Create the Bakery asset:** menu `Tools > Citadel > Create Piekarnia Asset`. This creates `Assets/Scripts/Buildings/Data/Piekarnia.asset` (orange placeholder). Safe to click again.
3. **Register the Bakery in the building system (scene edit):** select the **BuildingSystem** GameObject, open the Inspector, find the **Available Buildings** field, increase the Size by 1, and drag `Piekarnia.asset` into the new slot.
4. **Add the Bakery button to the build menu (scene/UI edit):** duplicate an existing producer button (e.g. **Sawmill**), change its label to "Bakery", and set its `OnClick` to call `BuildingSystem.SetBuildingType` with the argument exactly `Piekarnia`.
5. **Auto-panel + mix:** run `Tools > Citadel > Setup Defense Loop`. Look for `BuildingPanelController auto-created...` in the Console (Fix 4); this means the panel with the Train/Flag buttons was created (or an existing one was found).
6. **Mix starting from raid #1 (Fix 3):** your scene already has a saved `mixSchedule`, so the new default will not overwrite it automatically. Either set **RaidManager -> RaidConfig -> mixSchedule -> Size = 0**, then run `Setup Defense Loop` again (rebuilds the mix with variants), OR manually set the first bracket (`fromRaidNumber = 1`) to Wolf 70 / Archer 20 / Swordsman 10. Also check that `RaidConfig.fallbackType` points to the **Wolf** EnemyData.
7. **Ctrl+S** (save the scene).

---

## B. Play scenarios

### Test 1: enemy type mix + visuals (Fix 1 + Fix 3)
- Place a Citadel and 2 Houses. Click **Trigger raid**.
- Expected (PASS): **red shapes** march in from ONE edge: Square = Wolf, Triangle = Archer, Diamond = Swordsman, each with a label, spread out along the edge.
- Failure (FAIL): only gray/blue squares visible (no enemies) / red squares WITHOUT a shape or label (mix/fallback not wired) / log says "no enemy was spawned".

### Test 2: spawn anti-clustering (Fix 2)
- Watch the moment enemies spawn.
- Expected (PASS): enemies land on DIFFERENT cells along the edge (not stacked on one tile).
- Failure (FAIL): everyone on one tile / spammed log "cell (x,y) occupied by a unit, not spawning" (occasional ones on a tight map are fine).

### Test 3: Archer fires from range
- **Requires a Citadel.** Recruit 1-2 warriors (a target for the archer). Trigger a raid (raid #1 now has a 20% chance of an Archer; or temporarily set `fallbackType = Lucznik`).
- Expected (PASS): the red **Triangle** stops about 4 tiles from its target, a **red line** flashes toward the target roughly every 2s, and the target's HP drops. Log: "Archer firing...".
- Failure (FAIL): the triangle closes to melee range and never fires (no Citadel / `Configure` was skipped) / HP drops with no visible line (cosmetic URP issue, damage still works, this is fine).

### Test 4: Bakery, grain to bread chain
- Place a **Wheat Field** and assign a worker; `grain` increases. Place a **Bakery** and assign a worker.
- Expected (PASS): each cycle `grain` decreases and `bread` increases. When `grain` runs out, log "Bakery: no grain" (throttled), and production auto-resumes once grain is available again.
- Failure (FAIL): `bread` increases WITHOUT `grain` decreasing ("free bread", input not wired) / no production at all (check the Bakery has a worker and it is not night).

### Test 5: warrior training (unlocked by bread)
- With `bread > 0` (from the Bakery), during the day, select the Barracks; the **Train** button should be active with "Cost: 3 bread". Click it.
- Expected (PASS): a progress bar runs for about 10s, then "Training complete, Barracks level 2", cost becomes 6. A second training run reaches L3, "Max level", button disabled. Warriors deployed in a raid at L2/L3 have a higher HP bar (60/75 instead of 50).
- Failure (FAIL): Train button is grayed out (no bread / night / no panel) / no Train button at all (Fix 4 did not create the panel; check the log from step A5).

### Test 6: auto BuildingPanel (Fix 4)
- After `Setup Defense Loop`, the Console should show `BuildingPanelController auto-created...` (or report finding an existing one). Clicking a building shows the panel with buttons.
- Failure (FAIL): panel does not show / buttons do not work, possibly mismatched field names in `SetObjectRef` (paste the Console log, quick fix).

---

## Known caveats (non-blocking)
- The archer's shot line may be invisible on URP; damage still lands regardless (hitscan).
- Fix 4 wires panel fields by name (`SerializedObject`); if a field name in `BuildingPanelController` differs, the panel will not wire up. This will show up in Test 6 and can be fixed from the log.

## After testing
Confirm what works and what does not (with logs). We will fix any remaining issues, and at the end of the day merge `piotr/dev` plus Filip's branch into `master`.
