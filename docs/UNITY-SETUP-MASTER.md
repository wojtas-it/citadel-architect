# MASTER SETUP: everything to do in Unity (one pass)

> Complete list: every **asset to create**, **GameObject/component to add**, and **field to wire up** so the whole Defense Loop milestone works and is ready to test. Work through the groups 0 to 7. Per-phase tests: `docs/UNITY-GUIDE.md` (sections A-K).
>
> **Legend:** CREATE = create asset/object, COMPONENT = add component, WIRE = hook up a SerializeField, BUTTON = button/onClick.
> Some of this (Phase 4/4.1/10) is already done and tested; this document lists **everything**, so you can check for gaps.

---

## 0. FIRST: compilation
- [ ] Refresh Unity, wait for compilation, **Console = 0 errors**. (Fixed the `FlagPlacement.IsValidCell` bug.) If anything shows up, paste it to Claude.

---

## 1. Settlers (Phase 4.2): movement foundation
- [ ] CREATE an empty GameObject **`SettlerRegistry`**, add COMPONENT `SettlerRegistry`
  - WIRE `Homeless Fallback Cell` = `(-1,-1)` (auto-center) or a specific cell
  - WIRE `Settlers Per Frame` = `6`, `Verbose Log` = on (for testing)
- [ ] Place at least **1 House** (`House.asset` exists), it spawns civilians.

## 2. Raid (Phase 5)
- [ ] CREATE GameObject **`RaidConfig`** (or add it to an existing manager), add COMPONENT `RaidConfig` (default values are fine)
- [ ] BUTTON **"Trigger raid"** already exists from Phase 1 (`RaidButtonHandler`); it now fires a real RaidEvent (no changes needed).
- [ ] CREATE GameObject **`FlagPlacement`** (singleton), add COMPONENT `FlagPlacement` *(rally flag; optionally set `flagSprite`)*
- [ ] *(optional)* add COMPONENT `WarriorLabel` to the warrior prefab (L1/L2/L3), or skip it, it is added automatically on spawn.

## 3. Civilians during a raid (Phase 6)
- [ ] CREATE GameObject **`CivilianRaidController`**, add COMPONENT `CivilianRaidController` (no wiring needed).

## 4. Enemy types + auto-raid (Phase 8): CRITICAL, without this a raid is just 1 fallback enemy
- [ ] CREATE folder `Assets/Scripts/Units/Data/`, and inside it **3 assets** (right click, Create, **Citadel > Enemy Data**):

| field | **Wolf** | **Archer** | **Swordsman** |
|------|------|---------|------|
| enemyName | Wilk | Lucznik | Miecznik |
| label | wolf | archer | tank |
| maxHP | 15 | 20 | 30 |
| damage | 3 | 5 | 7 |
| secondsPerCell | 0.4 | 0.6 | 0.8 |
| attackInterval | 1 | 2 | 1.5 |
| attackRange | 1 | 4 | 1 |
| isRanged | off | on | off |
| color | red | red | red |
| shape | (distinct) | (distinct) | (distinct) |

- [ ] On the **`RaidConfig`** component:
  - WIRE `fallbackType` = `Wilk`
  - WIRE `mixSchedule` (Size = 4): raid 1 -> {Wilk 100}, raid 3 -> {Wilk 60, Lucznik 30, Miecznik 10}, raid 5 -> {Wilk 40, Lucznik 35, Miecznik 25}, raid 7 -> {Wilk 25, Lucznik 40, Miecznik 35}
- [ ] CREATE GameObject **`RaidScheduler`** (or add it to the RaidConfig object), add COMPONENT `RaidScheduler` (graceDays = 3, defaults are fine)

## 5. Ranged combat (Phase 9)
- [ ] Works automatically once the Archer (from step 4) has `isRanged = true`.
- [ ] *(optional)* WIRE `shotLineMaterial` (otherwise a fallback is used), `impactPrefab` (hit particle effect).

## 6. Training (Phase 12): in the Barracks panel (the one from Phase 4)
- [ ] BUTTON: add a **"Train"** button (next to Recruit/Flag), WIRE `BuildingPanelController.trainButton`
- [ ] CREATE a TMP cost/level label, WIRE `trainCostText` (or `trainingInfoText`)
- [ ] CREATE a UI **Image (Type = Filled)** progress bar, WIRE `trainProgressFill`
- [ ] BUTTON: add a **"Flag"** button (from step 2), WIRE `BuildingPanelController.flagButton` *(if not already present)*

## 7. Raid UI + Game Over (Phase 7): UI-heavy
- [ ] add COMPONENT `CitadelHealthBar` to the **Citadel** GameObject, WIRE `citadelHealth` (its `Health`), `citadelTransform`, `citadelRenderer`, `offset ~ (0,1.5,0)`
- [ ] CREATE TMP counters (HUD, sibling of HUDController) under `root`, add COMPONENT `RaidCounterDisplay`, WIRE `label` + `root`
- [ ] CREATE a large centered TMP under `root`, add COMPONENT `RaidWarningDisplay`, WIRE `label` + `root`
- [ ] add COMPONENT `RaidLogReporter` to the manager, WIRE `citadelHealth`
- [ ] CREATE a fullscreen **Canvas** "GameOver": dark background (Raycast Target on) plus text plus 2 buttons
  - add COMPONENT `GameOverPanel`, WIRE `panelRoot`, `sceneLoader`, `menuSceneName = "MainMenu"` (already in Build Settings)
  - BUTTON "Restart scenario" onClick -> `GameOverPanel.OnClickRestart`
  - BUTTON "Back to menu" onClick -> `GameOverPanel.OnClickMenu`

---

## When 0-7 are done: full integration test
Shorten these for testing: `DayNightCycle.dayDuration/nightDuration` to about 10s, `HealingManager.dayLengthSeconds` to about 10s. Hotkeys: `1/2/3` spawn, `N` skip time of day.

Scenarios (full list in `docs/UNITY-GUIDE.md` section K): raid during the day / at night / with no warriors / with lvl3 warriors / auto-raid after the grace period / Drought-lock; B1 placement; 30+ units at FPS >= 30.

**Minimum "playable" set**: steps 0 + 1 + 2 + 4 (the assets!) gives you a full raid with enemy types, warriors, and the rally flag. The rest (6, 7, 12) adds civilians, UI, and training.
