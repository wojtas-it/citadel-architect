# Citadel Architect: Unity Guide (setup + tests)

> **Living document.** Sections are appended as phases land in `master`.
> Work through sections **in order**. Each has: SETUP (what to click in Unity) and TESTS (what to check).
> The status table at the top shows which sections are ready to work on and which are waiting on a merge.

**Last updated:** 2026-05-30

---

## Phase status (code in `master`)

| Phase | Code | Your Unity work | Status |
|------|-----|----------------------|--------|
| 1 Units | done | - | done and tested |
| 2 Pathfinding | done | - | done and tested |
| 3 Combat + Citadel HP | done | - | done and tested |
| 4 Settlers + Barracks | done | done | done (B1 deferred) |
| 4.1 Healing + Hospital | done | done | done |
| 10 Day/Night | done | done | done |
| **5 (05-01) Raid spine** | **in master** | **SECTION A below** | ready to test |
| **4.2 Physical settlers** | **in master** | **SECTION B below** | ready to test |
| **5 (05-02) Warriors defend** | **in master** | **SECTION C below** | ready to test |
| **5 (05-03) Rally flag** | **in master** | **SECTION D below** | ready to test |
| **8 Enemy types + auto-raid** | **in master** | **SECTION E below** (requires assets!) | ready to set up |
| **12 Training** | **in master** | **SECTION F below** | ready to set up |
| **6 Civilian hide/defend** | **in master** | **SECTION G below** | ready to test |
| **9 Ranged archers** | **in master** | **SECTION H below** | ready to test |
| **7 Raid UI + Game Over** | **in master** | **SECTION I below** (UI-heavy setup) | ready to set up |
| **11 Routine (residual)** | **in master** | **SECTION J below** | ready to test |
| **13 Balance + integration** | **in master** | **SECTION K below** (final) | ready to test |

> **MILESTONE CODE-COMPLETE**: all 14 phases are in `master`. What remains is your in-scene setup plus playtesting (sections A-K). Audit: 64 scripts, all with `.meta` files, zero merge conflicts.

> **Legend:** "done" = complete, "in progress" = an agent is working on it, "waiting" = blocked on a previous section, section letters point to the instructions below.

---

## General rules (reminder)

- **After every `git pull`/code change**: go back to Unity, wait for it to recompile, **check the Console** (paste any red errors back to me).
- **Left click** on a building selects it (opens the panel). **Left click** on empty ground deselects. Choosing an item from the build menu enters placement mode. **Right click** cancels placement / removes a building.
- **Debug hotkeys:** `1` = Civilian, `2` = Warrior, `3` = Enemy (spawn under the mouse). `N` = skip to the next time of day.
- **Shorten durations** for testing: `DayNightCycle.dayDuration/nightDuration` to about 10s; `HealingManager.dayLengthSeconds` to about 10s.
- Production buildings **do not produce on their own**; you must manually assign workers (click the building, open the panel, click `+`).

---

# SECTION A: Phase 5 (05-01), Raid spine - DO THIS NOW

**What this adds:** a real raid. Click "Trigger raid" and enemies spawn from the map edge, pathfind to the Citadel, and attack it (Citadel HP drops); along the way they hunt nearby defenders. The raid ends once all enemies are dead. *(Warriors from the Barracks marching out to defend is 05-02; here you test defenders with the debug spawn keys.)*

### SETUP
1. Open `Assets/Scenes/GameScene.unity`, wait for compilation, check the Console (0 errors).
2. Find the GameObject in the scene with the debug components (the one where you earlier added `RaidButtonHandler` and `DebugSpawnInput`).
3. Add the **`RaidConfig`** component to any persistent GameObject (e.g. the one with the other managers, or a new "RaidConfig" object). Leave the default values (these are budget/warning knobs; balance them later).
4. Make sure the **"Trigger raid"** button exists (from Phase 1's `RaidButtonHandler`); it now fires a real `RaidEvent` instead of the old pathfinding test.
5. Save the scene (Ctrl+S).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| A1 | Place a **Citadel**, enter Play, click **"Trigger raid"** | After a brief warning, enemies (red squares) spawn from ONE random edge |
| A2 | Watch the enemies | They pathfind to the Citadel, going around buildings |
| A3 | Click the Citadel, watch `Health` in the Inspector | Once an enemy reaches it and is adjacent, **Citadel HP drops** |
| A4 | Use hotkey `2` (Warrior) to place one in the enemies' path | Enemies **break off** and attack the nearby warrior (priority within about 3 cells), then **return** to the Citadel once it dies |
| A5 | Kill all enemies (debug-spawn warriors nearby) | The raid **ends** (log shows "Raid..."/OnEnd), and a new one can be triggered |
| A6 | Press `N` several times (advance days), then trigger a raid | The budget grows with the day number, so there are **more/stronger** enemies |
| A7 | During a raid, click "Trigger drought" (and vice versa) | **Blocked**, log shows "Event already active!" (EVT-06) |
| A8 | Trigger Drought on its own | Still runs for 120s (Phase 1 regression check, OK) |
| A9 | (optional) bring Citadel HP to 0 | Log shows "Citadel destroyed!" (the Game Over screen is Phase 7, not yet built) |

> In 05-01, warriors from the Barracks **do not yet deploy on their own**; that is 05-02. For test A4, place defenders with hotkey `2`.

---

# SECTION B: Phase 4.2, Physical settlers - TO DO

**What this adds:** workers/civilians are now **visible people** walking between home and work: on assignment they leave home and physically walk to the building (production starts **on arrival**, not immediately); at night they return home (production halts), and in the morning they go back to work; units do not overlap 1:1 (sub-cell offset). This is the foundation for warriors (05-02) and civilians (Phase 6). *(Absorbs most of Phase 11.)*

### SETUP
1. Refresh Unity (recompile, Console 0 errors).
2. Create an empty GameObject **`SettlerRegistry`**, add the **`SettlerRegistry`** component. Fields: `Settlers Per Frame` = 5 (default), **`Homeless Fallback Cell`** = e.g. `(25, 25)` (where homeless settlers stand; pick somewhere central/visible).
3. Place **1-2 Houses** (each provides slots via `populationProvided`, a House gives 5). Settlers beyond house capacity become "Homeless" and stand at the fallback cell (this is expected, not a bug).
4. *(optional)* walking speed is `Unit.secondsPerCell`; sub-cell jitter is automatic.

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| B-1 | Assign a worker (click building, then `+`) | A gray figure **physically walks** from home to the building; production starts **on arrival** (not immediately) |
| B-2 | Unassign (`-`) | The figure **walks back** toward home; the slot deactivates immediately |
| B-3 | Production rate | 1 worker = base rate; 2 = about 2x (only settlers who **arrived** count) |
| B-4 | Dusk (wait for night / press `N`) | All settlers **walk home**; production halts |
| B-5 | Dawn | Settlers **return to work**; production resumes |
| B-6 | Many units in one spot | They **do not overlap** perfectly; a slight sub-cell offset is applied |
| B-7 | Phase 4 regression | Assign/unassign still correctly updates the role counters; no desync |

> `instantActivate=false` (the new default): production waits until a worker arrives. If a figure cannot reach the building (surrounded), it stops gracefully (Phase 2 fallback). Healing (4.1) is unchanged.
> Sections A (raid spine) and B (settlers) can be tested independently. Later sections (warriors in a raid, the flag, enemy types, etc.) will be added here as their code lands.

---

# SECTION C: Phase 5 (05-02), Warriors defend - TO DO

**What this adds:** during a raid, warriors assigned to the Barracks **physically deploy** to defend, fight enemies or hold a ring around the Citadel, and after the raid **return to the Barracks and disappear**. A warrior's death correctly decrements the Barracks counter and increments "Wounded" (no double counting). *(Directing them with the flag is Section D, coming next.)*

### SETUP
- No new setup; this uses the Barracks (Phase 4 section), RaidConfig (Section A), and SettlerRegistry (Section B). Just **refresh Unity** (new `WarriorAI.cs`; Console 0 errors).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| C-1 | Recruit 2-3 warriors, click "Trigger raid" | Warriors (blue) **appear next to the Barracks**; the "Warriors: N" counter is unchanged |
| C-2 | Watch them | They move toward the nearest enemy and fight in melee; with no enemies nearby they position themselves around the Citadel |
| C-3 | Defeat all enemies | Warriors **return to the Barracks and disappear**; the counter is unchanged (if none died) |
| C-4 | Let a warrior die | "Warriors: N" drops by the number lost; "Wounded: K" increases by the same amount; `usedPopulation` drops, **no double counting** |
| C-5 | After healing (Phase 4.1) | Fallen warriors return to the pool and can be recruited again |
| C-6 | Sub-cell | Warriors/enemies do not overlap 1:1 |

> Requires: a Barracks with warriors, a Citadel, and a raid. This is the full defense loop test (without the flag, covered in Section D).

# SECTION D: Phase 5 (05-03), Rally flag - TO DO

**What this adds:** directing warriors in combat. Click the Barracks, click the **Flag** button, then place a flag on the map; warriors from **that** Barracks march there; an enemy encountered along the way triggers combat, then they return to the flag; right-clicking the flag clears it (returning to default defense). Multiple Barracks means multiple independent squads.

### SETUP
1. Refresh Unity (new `RallyController.cs`, `FlagPlacement.cs`; Console 0 errors).
2. Add the **`FlagPlacement`** component to any persistent GameObject (singleton; e.g. a new "RallySystem"). Optionally assign `flagSprite` (otherwise a magenta placeholder is used).
3. In the Barracks panel (from the Phase 4 section): duplicate the **"Recruit"** button, relabel it **"Flag"**, and assign it to the new **`BuildingPanelController.flagButton`** field (the onClick handler is wired in code; do not set it manually).
4. *(`RallyController` attaches itself to the Barracks at runtime; no manual attach needed.)*

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| D-1 | Raid plus 2+ warriors, click Barracks, then "Flag", then click a cell | The flag is placed; warriors from that Barracks **march to the flag** |
| D-2 | Place the flag past some enemies | A warrior fights an enemy along the way (within a 6-cell radius), then **resumes marching** to the flag |
| D-3 | Place a second flag for that Barracks | Warriors **redirect** to the new one |
| D-4 | Right-click the flag (or the Barracks) | The flag disappears; warriors return to **default defense** (nearest enemy / Citadel) |
| D-5 | Right-click a **building** (not a flag) | The building is still **removed** normally (the arbitration did not break demolition) |
| D-6 | 2 Barracks, 2 flags | Each squad follows **its own** flag |
| D-7 | Raid ends | All flags **disappear** |

> This completes **all of Phase 5**: the full loop of raid, enemies march on the Citadel, warriors defend, the flag directs them, then it ends. Sections A+B+C+D together form a playable defense core.

# SECTION E: Phase 8, Enemy types + auto-raid - REQUIRES SETUP (assets)

**What this adds:** 3 enemy types (fast Wolf, Archer, tanky Swordsman) with separate stats from an `EnemyData` ScriptableObject; a raid spawns a **random mix** with weights that grow over the days; the raid's **budget** (total HP / damage-per-minute) grows with the day number; **auto-raid** after a few days of grace period. *(The archer's ranged attack is Section H/Phase 9.)*

### SETUP: you MUST do this, or the raid falls back to a single type
1. Refresh Unity (new `EnemyData.cs`, `EnemyLabel.cs`, `RaidScheduler.cs`; Console 0 errors).
2. **Create 3 EnemyData assets**: Project window, right click, Create, **Citadel > Enemy Data**. Values:

| Field | Wolf | Archer | Swordsman (tank) |
|------|------|---------|------|
| enemyName | Wilk | Lucznik | Miecznik |
| maxHP | 15 | 20 | **30** |
| damage | 3 | 5 | **7** |
| secondsPerCell | 0.4 | 0.6 | 0.8 |
| attackInterval | 1 | 2 | 1.5 |
| attackRange | 1 | 4 | 1 |
| isRanged | off | on | off |
| **color** | **red** | **red** | **red** (all red, see decision D-03) |
| shape | (distinct) | (distinct) | (distinct) |
| label | wolf | archer | tank |

3. On the object with **`RaidConfig`** (from Section A): fill in **`mixSchedule`** (per-raid type weights, e.g. raid 1: mostly wolves; later raids: plus archers/tanks), set **`fallbackType`** (e.g. Wolf) plus the budget fields (defaults are fine).
4. Add a GameObject with the **`RaidScheduler`** component (auto-raid; grace period about 3 days).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| E-1 | "Trigger raid" | **Red enemies of different shapes** spawn, each with a label above it (wolf/archer/tank) |
| E-2 | Watch them | The wolf is noticeably **faster**, the tank is **slower with more HP** |
| E-3 | Press `N` a few days, then raid | The budget grows, giving **more/heavier** enemies |
| E-4 | Wait from the start (about day 4, shorten days for testing) | **Auto-raid** starts on its own; the manual button still works |
| E-5 | Raid during a Drought | Deferred (EVT-06) |

> Without creating the assets and filling in `mixSchedule`, the raid falls back to a single enemy type (HP=20); it still works, just without variety. The archer currently fights in melee for now (shooting is Section H/Phase 9).

# SECTION F: Phase 12, Warrior training - REQUIRES SETUP (UI panel)

**What this adds:** click the Barracks, then **Train**, pay bread, and a **progress bar** runs (about 10s, pauses at night); Barracks level +1 (max 3). Warriors from that Barracks get higher HP/damage (L1 -> 50/10, L2 -> 60/12, L3 -> 75/15) plus an L1/L2/L3 label. Cost **increases** (3 to 6 bread). The level is a property of the Barracks (freshly recruited or healed warriors get the current level).

### SETUP (in the Barracks panel from the Phase 4 section)
1. Refresh Unity (new `KoszaryTraining.cs`, `WarriorLabel.cs`; Console 0 errors).
2. In the Barracks panel add: a **"Train"** button (next to Recruit/Flag), wired to `trainButton`; a **filled-type Image** progress bar, wired to `trainingProgressBar`; a **TMP** cost/level label, wired to `trainingInfoText`. (onClick is wired in code.)
3. *(L1-3 label)* add `WarriorLabel` to the warrior prefab, or skip it (optional for testing).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| F-1 | Select the Barracks | the panel shows "Train" plus "Cost: 3 bread" |
| F-2 | Have 3+ bread, click Train | bread -3, **the bar fills over about 10s** |
| F-3 | Press `N` (night) mid-training | the bar **pauses**; it resumes from the saved % at dawn |
| F-4 | After it completes | "Level 2", warriors have higher HP/damage, label L2 |
| F-5 | Second training run | cost is **6 bread** (escalation) |
| F-6 | Level 3 | button is **disabled** ("Max level") |
| F-7 | No bread | disabled / log "Not enough bread to train" |
| F-8 | Raid after training | deployed warriors are **stronger** (Barracks level) |

# SECTION G: Phase 6, Civilian hide/defend - TO DO

**What this adds:** during a raid civilians react: while at least 1 warrior is alive they **hide** (go home, production halts); with **no warriors** (or once the last one falls) they **come out to fight** (weaker: 20HP/3dmg, no flag). After the raid they return to work; casualties become "Wounded" (healed per Phase 4.1).

### SETUP
1. Refresh Unity (new `CivilianRaidController.cs`, `CivilianDefenderAI.cs`; Console 0 errors).
2. Add an empty GameObject **`CivilianRaidController`**, add the `CivilianRaidController` component (singleton; no additional wiring).

### TESTS (needs: a House with civilians, a production building, ideally a Barracks)
| # | Scenario | Expected |
|---|-----------|------------|
| G-1 (A) | **1+ warrior** in the Barracks plus a raid | Civilians **go home** (hide); production **halts** for the raid |
| G-2 (B) | **0 warriors** (no Barracks/recruitment) plus a raid | Civilians **come out to fight** (weaker, no flag) against the nearest enemy |
| G-3 (C) | Raid with warriors, then the **last warrior dies** | Civilians **come out to defend** at that point |
| G-4 | Raid ends | Defending civilians **return to work**; production resumes |
| G-5 | A defending civilian dies | "Wounded" increases; after healing (Phase 4.1) they return to the pool |

> Requires `CivilianRaidController` in the scene. Sections A-G together form the full settlement-under-pressure loop (economy plus day/night plus raid plus warriors plus flag plus civilians).

# SECTION H: Phase 9, Ranged archers - TO DO

**What this adds:** enemy archers (the type from Phase 8, `isRanged`) **shoot from range** instead of closing to melee; they approach to about 4 cells, stop, and fire (instant hit plus a **LineRenderer line for about 0.3s**); the target is the nearest defender in range, otherwise the Citadel. Swordsmen/wolves still charge into melee.

### SETUP
1. Refresh Unity (new `RangedAttack.cs`; Console 0 errors).
2. **Requires the Archer asset from Section E** (`isRanged=true`, `attackRange` about 4, `attackInterval` about 2) to be present in `RaidConfig.mixSchedule` (so the raid can roll it).
3. *(optional)* assign `shotLineMaterial` on EnemyAI/RangedAttack (otherwise it falls back to `Sprites/Default`); optional `impactPrefab` (hit particle effect).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| H-1 | A raid with archers (type from Section E) | The archer **approaches to about 4 cells and stops** (does not enter melee) |
| H-2 | The archer fires | A **line for about 0.3s** appears between archer and target; the target's HP (defender/Citadel) drops |
| H-3 | No defender in range | The archer fires at the **Citadel** (if it is in range) |
| H-4 | A swordsman/wolf nearby | Still **charges into melee** (contrast case, unchanged) |
| H-5 | The target dies | The archer **retargets** the next one (no errors) |

> A pink line means a missing material; assign `shotLineMaterial` or leave the fallback. Ranged combat currently only applies to enemies (player-side ranged is a v2 item).

# SECTION I: Phase 7, Raid UI + Game Over - REQUIRES SETUP (UI-heavy)

**What this adds:** the full raid UX: an HP bar above the Citadel, Enemies/Defenders counters, a "RAID INCOMING! Xs" warning, GameLog entries, and a **Game Over** screen (Restart / Back to menu) when Citadel HP reaches 0. All of this is built from **separate components** (HUDController stays untouched).

### SETUP (5 components, wire them into the scene; full steps in `07-MANUAL-CHECKLIST.md`)
1. Refresh Unity (5 new `.cs` files; Console 0 errors).
2. **CitadelHealthBar**: add to the Citadel GameObject (Health auto-found, offset about (0,1.5,0)).
3. **RaidCounterDisplay**: a TMP label in the HUD "Enemies: N | Defenders: M" plus a `root` field.
4. **RaidWarningDisplay**: a large centered TMP plus `root` (countdown).
5. **RaidLogReporter**: on any manager GameObject; wire the `citadelHealth` field.
6. **GameOverPanel**: a fullscreen Canvas (dark background plus text plus 2 buttons, "Restart scenario"/"Back to menu"); wire `panelRoot`, `sceneLoader`, onClick to `OnClickRestart`/`OnClickMenu`. `menuSceneName="MainMenu"` (already in Build Settings).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| I-1 | Raid starts | Centered "RAID INCOMING! Xs" counts down, then disappears once enemies spawn |
| I-2 | During the raid | Enemies/Defenders counters update live; they disappear after the raid |
| I-3 | Citadel takes damage | The HP bar above the Citadel drops |
| I-4 | GameLog | "Raid started!", "Citadel under threat!" (below 50%), "Raid repelled!" |
| I-5 | Citadel HP = 0 | The **Game Over** panel shows, the game freezes; Restart reloads, Menu goes to MainMenu |
| I-6 | Regression | HUDController (resources/population/morale) works as before |

# SECTION J: Phase 11, Night routine (residual) - TO DO

**What this adds:** closing the integration gap between night and raids. A raid **overrides** the normal day/night routine: warriors deploy to defend even at night, civilians do NOT go to work at dawn while a raid is in progress, and if a raid ends **at night**, everyone goes **to sleep** (not to work). *(Most of the home/work routine was already covered in Section B/4.2; this is just a thin integration layer.)*

### SETUP
- Nothing new; this uses existing systems (DayNightCycle, SettlerRegistry, RaidEvent, CivilianRaidController). Just **refresh Unity** (Console 0 errors).

### TESTS
| # | Do this | Expected |
|---|-----------|------------|
| J-1 | A raid **at night** (with warriors) | Warriors deploy/defend (they do not sleep); civilians stay home |
| J-2 | Dawn **during** a raid | Civilians do **NOT** go to work; production stays halted; warriors keep defending |
| J-3 | A raid ends **at night** | Everyone goes **to sleep** (civilians home, warriors to the Barracks), not to work |
| J-4 | A raid ends **during the day** | Civilians **return to work**; production resumes |
| J-5 | A raid at night with **0 warriors** | Civilians come out to defend despite it being night |

# SECTION K: Phase 13, Balance + integration - FINAL

**What this adds:** every stat is tunable (SerializeField / EnemyData / levels), day length has a single source of truth, and B1 (2x2 placement) is fixed. This is where you run the **big integration test** of the whole game at once and tune the numbers.

### SETUP
- Nothing new; this is a test phase. Requires the earlier sections (especially **E**, the EnemyData assets) to be done.

### INTEGRATION SCENARIOS (full steps in `13-MANUAL-CHECKLIST.md`)
| # | Scenario | What to check |
|---|-----------|-----------|
| S1 | Daytime raid, 3 L1 warriors, mixed enemies | the full loop works, FPS >= 30 |
| S2 | Nighttime raid | warriors wake up/defend, civilians sleep at home |
| S3 | Raid with no warriors | civilians defend (weaker) |
| S4 | Raid with L3 warriors | a visible difference vs S1 (training works) |
| S5 | Auto-raid (grace period about 3 days) | starts on its own and escalates the budget |
| S6 | Raid during a Drought | blocked (EVT-06) |
| EC-1 | 2x2 building on the Citadel | red ghost preview plus rejection (B1) |
| EC-3 | 30+ units | FPS >= 30 |
| EC-4 | Many assign/raid/heal cycles | counters match physical units (no desync) |

### Tuning (knobs, see the table in `13-MANUAL-CHECKLIST.md`)
EnemyData (per type), Warrior `baseMaxHP/baseDamage` plus `levelMultiplier`, Civilian HP/damage, DayNightCycle durations, RaidConfig budget/mix, RaidScheduler grace/interval, HealingManager rates, KoszaryTraining `trainDuration`/`trainCostPerLevel`. All tunable without a recompile.

---

# MILESTONE "Defense Loop": COMPLETE (code)

**All 14 phases are merged into `master`.** Recommended order for the Unity work (each section is setup plus tests, above):
**A** raid spine -> **B** settlers -> **C** warriors -> **D** flag -> **E** enemy types *(assets!)* -> **F** training -> **G** civilians -> **H** ranged -> **I** UI+GameOver -> **J** night routine -> **K** balance/integration.

**Do this first (blocking):** **compile** (refresh Unity, paste back any errors; the agents did not have a dotnet toolchain available), then **Section E's EnemyData assets** (without them the raid falls back to a single type), then the rest of the scene wiring.

**Non-obvious decisions (for your sign-off):** auto-raid is **day-based** (3 day grace period), not "60-120s"; the Swordsman is **30/7** (not 35/8); the rally flag, physical settlers, and Hospital are extensions beyond the original plan (your design call).

---

## What's next (landing order): ALL MERGED

1. **Now:** Section A (raid spine), ready to test.
2. **Soon:** the 4.2 foundation (Section B), then 05-02 (warriors deploy plus rally flag), 05-03.
3. **Planned in parallel:** 8 (enemy types plus auto-raid), 12 (training).
4. **Then:** 6 (civilians), 7 (raid UI plus Game Over), 9 (ranged), 11 (residual), 13 (balance).

Each section gets its own SETUP and TESTS here before it is ready to try. If something does not work, paste the Console output/a description and it will get fixed.
