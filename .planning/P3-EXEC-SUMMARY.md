# P3 EXECUTION SUMMARY - Survival Axis (Seasons + Winter Food Crisis + Morale + Alcohol Economy)

Branch: piotr/dev. All work done SEQUENTIALLY in the live working tree (no worktrees - they branch
from master which lacks piwo + SeasonManager). All T1-T9 implemented and committed atomically.

Build verification: brace balance confirmed for every new/edited file (open == close);
ASCII-only confirmed for the files that must stay ASCII (ResourceManager.cs, BrowarSetup.cs,
KarczmaSetup.cs); compile-deps spot-checked (GameEventSystem.IsActive<RaidEvent>, RaidEvent : BaseGameEvent,
Civilian global namespace, BuildingSelector static events, Civilian.Home, Building.buildingName/buildingData).
HUDController.cs was NOT touched. No .unity scene / STATE.md / ROADMAP / REQUIREMENTS / CLAUDE.md edited.

---

## PER-TASK CHANGES

### T1 - piwo resource  (commit 8a19018)
EDITED: Assets/Scripts/Core/ResourceManager.cs (ASCII kept)
- Added `public int piwo = 0;` under `jagody`.
- Added `case "piwo"` to AddResource (+=), RemoveResource (-=), GetResourceAmount (return piwo).
- SetStartingResources signature LEFT UNCHANGED (piwo starts at 0; R8).
Brace balance: open=16 close=16. Non-ASCII lines: 0.

### T2 - SeasonManager  (commit a669ec0)
CREATED: Assets/Scripts/Core/SeasonManager.cs (UTF-8)
- enum Season { Wiosna, Lato, Jesien, Zima }.
- Persistent self-bootstrap (RuntimeInitializeOnLoadMethod AfterSceneLoad + DontDestroyOnLoad +
  SceneManager.sceneLoaded re-arm + Update inert when DayNightCycle.Instance == null) - copies
  WinConditionManager (NOT the bail-on-guard bug).
- Derivation: seasonsElapsed = (DayNumber-1)/daysPerSeason; CurrentSeason = (Season)(((int)startSeason+
  seasonsElapsed)%4). Fires instance event OnSeasonChanged only on a real transition (caches last).
- Public API: CurrentSeason, IsWinter, DaysPerSeason, SetStartSeason(Season) (ScenarioApplier hook).
- EVENT CHOICE documented in-file: INSTANCE event (matches SeasonManager.Instance access).
Brace balance: open=17 close=17.

### T3 + T4 - SurvivalManager  (commit 76a56b0)
CREATED: Assets/Scripts/Core/SurvivalManager.cs (UTF-8) - ONE file owns BOTH behaviors (R1: single
per-dawn tick, one OnPhaseChanged subscription).
- Subscribes DayNightCycle.OnPhaseChanged; acts ONLY on the Day (dawn) branch.
- Skips during an active raid (GameEventSystem.IsActive<RaidEvent>()).
- Settler count N = currentPopulation + usedPopulation (mirrors SettlerRegistry.TargetSettlerCount).
- T3 winter: demand = N * breadPerSettlerPerDay (CeilToInt); eaten = min(demand, have) -> RemoveResource
  "chleb"; deficit -> moralePenalty = winterMaxDailyMoraleLoss * (deficit/demand); ChangeMorale(-penalty).
- T4 recovery (any season): fed = have >= demand; housed = HomelessCount()==0 (read-only scan, no
  SettlerRegistry edit per R3); if settlers>0 && housed && fed && morale<100 -> ChangeMorale(+recovery).
Brace balance: open=26 close=26.

### T5 - KarczmaPanel  (commit 5b45670)
CREATED: Assets/Scripts/UI/KarczmaPanel.cs (UTF-8) - clone of CitadelRepair.cs (legacy uGUI, own
Canvas + EventSystem, persistent self-bootstrap + SceneManager.sceneLoaded -> TryEnterGameplay).
- Gates BuildingSelector.OnBuildingSelected/OnSelectionCleared on buildingName == "Karczma".
- BOTTOM-LEFT corner (CitadelRepair owns bottom-right) - no overlap.
- "Swietuj" button: re-checks affordability, RemoveResource("chleb")+RemoveResource("piwo") (atomic with
  unwind), ChangeMorale(+boost), records lastSwietujDay; cooldown via DayNightCycle.DayNumber.
- Button interactable only when affordable && morale<100 && off-cooldown. NOT a BaseGameEvent.
Brace balance: open=44 close=44.

### T6 - Editor asset creators  (commits f2d09bd, 18b9178 ASCII fix)
CREATED: Assets/Scripts/Buildings/Editor/BrowarSetup.cs (ASCII)  - Tools/Citadel/Create Browar Asset
CREATED: Assets/Scripts/Buildings/Editor/KarczmaSetup.cs (ASCII) - Tools/Citadel/Create Karczma Asset
- Both clone PiekarniaSetup (idempotent AssetDatabase.CreateAsset/update + placeholder sprite sub-asset),
  wrapped in #if UNITY_EDITOR.
- Browar: buildingName="Browar", 2x2, spriteScale 0.25, isProducer=true, producedResource="piwo",
  productionAmount=1, inputResource="jagody", inputAmount=1, maxWorkers=2, canBeDestroyed=true, maxHP=0.
  Sprite color amber/gold (0.85,0.65,0.15).
- Karczma: buildingName="Karczma", 2x2, spriteScale 0.25, maxWorkers=0 (no WorkerSlots -> only
  KarczmaPanel reacts), isProducer=false, isBarracks=false, isHealer=false, canBeDestroyed=true, maxHP=0.
  Sprite color deep red/brown (0.55,0.18,0.15).
- NOTE: the agent did NOT run the menus (no Unity). The USER creates the two .asset files later.
Brace balance: Browar open=12 close=12, Karczma open=10 close=10. Non-ASCII lines: 0 (em-dashes fixed).

### T7 - Scenario startSeason  (commit a8e352c) - INLINE shared serialization points
EDITED: Assets/Scripts/Scenarios/ScenarioData.cs   - add `public string startSeason = "Wiosna";` (ASCII
  string, no enum dependency) + optional ctor param `string startSeason = "Wiosna"`.
EDITED: Assets/Scripts/Scenarios/ScenarioCatalog.cs - Surowa Zima -> startSeason "Zima";
  Oblezenie -> "Jesien"; Spokojna Dolina + Prototyp keep default "Wiosna".
EDITED: Assets/Scripts/Scenarios/ScenarioApplier.cs - after existing seeds: if SeasonManager.Instance !=
  null call sm.SetStartSeason(ParseSeason(s.startSeason)); ParseSeason maps string->enum (default Wiosna).
Brace balance: Data open=4 close=4, Catalog open=9 close=9, Applier open=18 close=18.

### T8 - SurvivalHUD  (commit 31bd770)
CREATED: Assets/Scripts/UI/SurvivalHUD.cs (UTF-8) - clone of DayProgressHUD.cs (persistent self-bootstrap,
own Canvas sortingOrder 31000, non-interactive TMP labels, poll+diff to avoid string churn).
- Season label top-center at anchoredPosition (0,-34); piwo label top-center at (0,-66). DayProgressHUD
  owns (0,-2), so the three labels stack without colliding (R5).
- Season text maps enum -> Polish ("Wiosna/Lato/Jesien/Zima"); winter tinted light-blue. piwo polls
  ResourceManager.Instance.piwo. Shows nothing in menus (DayNightCycle absent).
Brace balance: open=26 close=26.

### T9 - morale<=0 LOSE hook  (commit 4b16c5e) - INLINE
EDITED: Assets/Scripts/UI/GameOverOverlay.cs - added ONE poll in Update() next to the existing Citadel-HP
  check: `if (PopulationManager.Instance != null && PopulationManager.Instance.morale <= 0f) Show();`.
  Reuses the `shown` guard; no PopulationManager edit, no new event. Added code/comment ASCII-only.
Brace balance: open=38 close=38.

---

## PLACEHOLDER CONSTANTS USED (all [SerializeField], tune iteratively per CLAUDE.md)

SurvivalManager.cs (T3/T4):
- breadPerSettlerPerDay   = 1   (also the "fed" threshold for recovery)
- winterMaxDailyMoraleLoss = 15 (morale lost on a zero-bread winter day; partial deficit is proportional)
- passiveRecoveryPerDay   = 2

KarczmaPanel.cs (T5):
- karczmaChlebCost   = 5
- karczmaPiwoCost    = 3
- karczmaMoraleBoost = 20
- karczmaCooldownDays = 3   (0 = no cooldown)
- refreshInterval    = 0.2

SeasonManager.cs (T2):
- daysPerSeason = 91   (4x91 = 364 ~ year; lower it, e.g. 2-3, to exercise winter quickly in testing)

BrowarSetup.cs (T6): woodCost 15, stoneCost 10, maxWorkers 2, productionAmount 1, productionInterval 14,
  inputAmount 1.
KarczmaSetup.cs (T6): woodCost 20, stoneCost 15, maxWorkers 0.

Scenario start seasons (T7): Spokojna Dolina = Wiosna, Surowa Zima = Zima, Oblezenie = Jesien,
  Prototyp = Wiosna.

---

## FILES CREATED
- Assets/Scripts/Core/SeasonManager.cs            (T2)
- Assets/Scripts/Core/SurvivalManager.cs          (T3+T4)
- Assets/Scripts/UI/KarczmaPanel.cs               (T5)
- Assets/Scripts/UI/SurvivalHUD.cs                (T8)
- Assets/Scripts/Buildings/Editor/BrowarSetup.cs  (T6)
- Assets/Scripts/Buildings/Editor/KarczmaSetup.cs (T6)

## FILES EDITED
- Assets/Scripts/Core/ResourceManager.cs          (T1 - piwo field + 3 switch cases; ASCII)
- Assets/Scripts/Scenarios/ScenarioData.cs        (T7 - startSeason field + ctor param)
- Assets/Scripts/Scenarios/ScenarioCatalog.cs     (T7 - per-scenario startSeason)
- Assets/Scripts/Scenarios/ScenarioApplier.cs     (T7 - SetStartSeason wiring + ParseSeason)
- Assets/Scripts/UI/GameOverOverlay.cs            (T9 - morale<=0 poll)

## FILES NOT TOUCHED (as required)
- Assets/Scripts/UI/HUDController.cs (Windows-1250)
- Any .unity scene, .planning/STATE.md, ROADMAP*, REQUIREMENTS*, CLAUDE.md
- BuildingSystem / ProductionBuilding / Building / PopulationManager / SettlerRegistry / DayNightCycle

## COMMIT HASHES (chronological)
- 8a19018  feat(P3-T1): piwo resource in ResourceManager
- a669ec0  feat(P3-T2): SeasonManager season state machine
- 76a56b0  feat(P3-T3/T4): SurvivalManager winter consumption + passive morale recovery
- 5b45670  feat(P3-T5): KarczmaPanel Swietuj morale-boost panel
- f2d09bd  feat(P3-T6): BrowarSetup + KarczmaSetup editor asset creators
- 31bd770  feat(P3-T8): SurvivalHUD season + piwo display
- a8e352c  feat(P3-T7): scenario startSeason field + catalog values + applier wiring
- 4b16c5e  feat(P3-T9): morale<=0 lose hook in GameOverOverlay
- 18b9178  fix(P3-T6): keep editor setup files ASCII-only (em-dash -> hyphen)

(NOT pushed - the orchestrator verifies then pushes.)

---

## UNITY STEPS FOR USER (with GameScene open; agents cannot edit the scene)

1. Run menu  Tools/Citadel/Create Browar Asset   -> creates Assets/Scripts/Buildings/Data/Browar.asset
   (+ .meta + placeholder amber sprite). Idempotent (re-run updates in place).
2. Run menu  Tools/Citadel/Create Karczma Asset  -> creates Assets/Scripts/Buildings/Data/Karczma.asset
   (+ .meta + placeholder red-brown sprite).
3. Select  BuildingSystem  in the scene -> in the Inspector add  Browar.asset  AND  Karczma.asset  to its
   "Available Buildings" array (same onboarding as Piekarnia).
4. In the build-menu UI add two buttons wired to:
     BuildingSystem.SetBuildingType("Browar")
     BuildingSystem.SetBuildingType("Karczma")
   (same wiring pattern as the existing build buttons).
5. (Optional) Replace the placeholder sprites with final art later.

NOTHING ELSE is needed: SeasonManager, SurvivalManager, SurvivalHUD, KarczmaPanel and the GameOverOverlay
morale hook ALL self-bootstrap at runtime (no Inspector references, no scene wiring).

Optional tuning note: the runtime-created managers have no scene presence, so their [SerializeField]
placeholders are tuned in code (defaults above) - same as DayProgressHUD/WinConditionManager. For fast
winter testing, lower SeasonManager.daysPerSeason (e.g. 2-3) in code.

Gameplay chain reminders:
- Browar needs jagody upstream (Gatherers building), exactly like Piekarnia needs zboze. No jagody =
  "brak jagody" throttle log, intended chain pressure (R9), not a bug.
- piwo starts at 0 (build a Browar to produce it); Karczma "Swietuj" needs both chleb and piwo.
