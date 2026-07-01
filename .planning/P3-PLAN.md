# P3 IMPLEMENTATION PLAN — Survival Axis (Seasons + Winter Food Crisis + Morale + Alcohol Economy)

> Branch: `piotr/dev`. Planning-only artifact. No gameplay code is changed by writing this file.
> Goal: add a survival pressure axis on top of the existing economy/defense loop:
> **Seasons** (4 × ~91 days), **Winter = continuous bread consumption** (deficit → proportional morale loss),
> **Morale recovery** (passive when housed+fed; Karczma "Swietuj" boost spending chleb+piwo),
> **Morale 0 = LOSE** (reuse GameOverOverlay), and a small **piwo (beer) economy**
> (jagody → piwo via a new Browar building).

---

## 0. Grounding facts confirmed by reading the codebase

These are the real hooks every task is built on (file:line where relevant):

- **Day counter:** `DayNightCycle.Instance.DayNumber` (`Core/DayNightCycle.cs:70`), incremented on each dawn (`FlipPhase`, line 146). `OnPhaseChanged` event fires on every Day↔Night flip (line 65). `IsNight` (line 68). Day length 150s / night 30s (tunable).
- **Morale:** global on `PopulationManager` — `public float morale` (`Core/PopulationManager.cs:14`), `ChangeMorale(float)` (line 142, clamps 0..100, fires `OnMoraleChanged`), `SetMorale(float)` (line 150), event `OnMoraleChanged` (line 17). Currently morale ONLY drops (homeless night penalty) and never recovers; **no lose at 0**.
- **Settler counts / housed-fed state:** `SettlerRegistry.Instance.Settlers` (`Core/SettlerRegistry.cs:45`) = live `Civilian` list. A settler is "housed" iff `civilian.Home != null`. There is no "fed" flag yet — feeding is computed at the resource level (bread vs settler count). Homeless night penalty: `ApplyHomelessNightMoralePenalty()` (line 269), called only from the Night branch of `HandlePhaseChanged` and skipped during raids. Settler count for consumption math: `PopulationManager.Instance.currentPopulation + usedPopulation` (mirror of `SettlerRegistry.TargetSettlerCount`, line 58) — i.e. all living settlers (injured excluded).
- **Resources:** `ResourceManager` hard-codes fields `drewno/kamien/zboze/maka/chleb/jagody` (`Core/ResourceManager.cs:9-14`) and a `switch` in `AddResource`/`RemoveResource`/`GetResourceAmount`. `SetStartingResources(wood,stone,grain,bread)` (line 78). `jagody` is already produced by the Gatherers building (`Buildings/Data/Gatherers.asset`: producedResource jagody).
- **Production input→output chain ALREADY EXISTS:** `BuildingData.inputResource`/`inputAmount` (`Buildings/BuildingData.cs:48-53`); `ProductionBuilding` consumes input in `Produce()` (`Production/ProductionBuilding.cs:95-117`) and **resolves input lazily from `Building.buildingData` in `StartProduction()`** (lines 28-37) because `BuildingSystem.PlaceBuilding` copies ONLY output fields (`BuildingSystem.cs:200-204`). **→ Browar = a BuildingData with `inputResource="jagody"`, `producedResource="piwo"`. Zero edits to BuildingSystem/ProductionBuilding required.**
- **Editor asset-creator pattern:** `Buildings/Editor/PiekarniaSetup.cs` (a `[MenuItem("Tools/Citadel/...")]` static that `AssetDatabase.CreateAsset`s/updates a `BuildingData` idempotently, generates a placeholder sprite sub-asset). `BuildingDataCreator.cs` is the multi-asset variant. Existing assets live in `Assets/Scripts/Buildings/Data/*.asset`.
- **Scenario seeding:** `ScenarioData` (plain `[Serializable]`, `Scenarios/ScenarioData.cs`), `ScenarioCatalog` (4 static scenarios), `ScenarioManager.Current` (persistent, never null), `ScenarioApplier` (persistent, applies on each gameplay scene load via `RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded` re-arm + `Update` poll guarded by `DayNightCycle.Instance != null`). Applier currently seeds Win/Raid/Resources (`ScenarioApplier.cs:47-65`).
- **Lose trigger:** `GameOverOverlay` (`UI/GameOverOverlay.cs`) is fully runtime-bootstrapped, subscribes to static `RaidEvent.OnCitadelDestroyed` (`Events/RaidEvent.cs:55`, fired line 141) AND **already polls Citadel HP in `Update()`** (`GameOverOverlay.cs:82-89`). It calls `Show()` once (guarded by `shown`).
- **Selection-panel pattern:** `BuildingPanelController` and `CitadelRepair` both subscribe to `BuildingSelector.OnBuildingSelected(Building)` / `OnSelectionCleared`. `CitadelRepair` is the cleanest template for P3: **fully self-bootstrapped** (`RuntimeInitializeOnLoadMethod` + persistent + `SceneManager.sceneLoaded` → `TryEnterGameplay`), builds its OWN Canvas + EventSystem in legacy uGUI, shows only when a specific building (`buildingName == "Cytadela"`) is selected, and performs a resource-spend action on button click. **Karczma "Swietuj" copies this pattern almost verbatim** (gate on `buildingName == "Karczma"`, spend chleb+piwo, `ChangeMorale(+boost)`).
- **Self-bootstrapped HUD pattern (NOT the buggy one):** `DayProgressHUD` / `GameSpeedController` / `WinConditionManager` use a **persistent (`DontDestroyOnLoad`) manager** created in a `RuntimeInitializeOnLoadMethod` that does NOT bail on a gameplay guard — instead it subscribes to `SceneManager.sceneLoaded` and (re)builds UI whenever `DayNightCycle.Instance` is present (`TryBuildForActiveScene`). **This is the mandatory pattern for SeasonManager + the new piwo/season HUD.** (CLAUDE.md flags the bail-guard `RuntimeInitializeOnLoadMethod` bug that "bit us twice".)
- **Timed/cost event pattern reference:** `KoszaryTraining.cs` pays `chleb` up-front (`RemoveResource`), gates on raid/night, fires `OnTrainingChanged`. Good reference for the Karczma cost/affordability/cooldown logic.
- **HUDController.cs is ISO-8859 / Windows-1250** (confirmed: `file` → "ISO-8859 text"). It shows the existing resource bar (drewno/kamien/zboze/maka/chleb/jagody) + populacja + morale. **MUST NOT be edited.** Therefore piwo + season indicator CANNOT be added to it.

---

## 1. TASK BREAKDOWN (T1..T9)

Each task lists: WHAT, files to CREATE/EDIT (real names), and ISOLATION class:
- **piotr/dev-only (INLINE)** = edits a file that diverges from master / is shared mutable state → must be edited in this branch directly, NOT in an isolated worktree (merge-conflict risk).
- **master-same (WORKTREE-OK)** = creates a brand-new file OR edits a file identical to master with a self-contained change → a worktree agent can safely produce it.

> NOTE on "master-same": even new files can collide if two agents touch the SAME new file; the waves (Section 2) keep file sets disjoint. The only genuinely shared *edited* files are `ResourceManager.cs`, `ScenarioData.cs`, `ScenarioCatalog.cs`, `ScenarioApplier.cs` — treat those as INLINE serialization points.

---

### T1 — `piwo` resource in ResourceManager
**What:** Add the beer resource so it can be produced, spent, and queried by string key.
**Edit:** `Assets/Scripts/Core/ResourceManager.cs`
- Add field `public int piwo = 0;` (under `jagody`).
- Add `case "piwo": piwo += amount; break;` to `AddResource`, `case "piwo": piwo -= amount; break;` to `RemoveResource`, `case "piwo": return piwo;` to `GetResourceAmount`.
- (Optional, only if scenarios should seed starting beer) leave `SetStartingResources` signature alone for now — beer starts at 0; see T7 note.
**Isolation:** **INLINE (piotr/dev-only).** Shared single-file hot spot; T8 (Browar) and T5 (Karczma) depend on the `"piwo"` key existing but do NOT edit this file.
**Why minimal:** mirrors the exact 3-case pattern already used for `jagody`.

---

### T2 — SeasonManager (model + season state machine)
**What:** New persistent manager that derives the current season from `DayNightCycle.DayNumber` and a configurable **starting season**, exposes `CurrentSeason` + `OnSeasonChanged`, and is the single source of truth other systems read.
**Create:** `Assets/Scripts/Core/SeasonManager.cs`
- `public enum Season { Wiosna, Lato, Jesien, Zima }` (order = Spring→Summer→Autumn→Winter).
- Persistent bootstrap **exactly like WinConditionManager**: `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` → create `DontDestroyOnLoad` GO; `Awake` enforces singleton; `OnEnable` subscribes `SceneManager.sceneLoaded` (re-arm); `Update` reads `DayNightCycle.Instance` (inert in menus when null).
- `[SerializeField] int daysPerSeason = 91;` (4×91 = 364 ≈ 365-day year; tunable).
- `Season startSeason = Season.Wiosna;` settable via `public void SetStartSeason(Season s)` (called by ScenarioApplier, T7).
- **Derivation:** `int seasonsElapsed = (DayNumber - 1) / daysPerSeason; CurrentSeason = (Season)(((int)startSeason + seasonsElapsed) % 4);` Fire `OnSeasonChanged(Season)` only when the computed season changes (cache `lastSeason`).
- Public read API: `Season CurrentSeason`, `bool IsWinter => CurrentSeason == Season.Zima`, `int DaysPerSeason`, `static event Action<Season> OnSeasonChanged` (mirror static-event style of `WinConditionManager.OnVictory` so HUD can subscribe before instance exists, OR instance event — pick instance event to match SeasonManager.Instance access; document choice in file).
**Isolation:** **WORKTREE-OK (new file).** No other P3 file is edited; consumers reference `SeasonManager.Instance` / `SeasonManager.OnSeasonChanged`.
**Depends on:** nothing in P3 (only existing `DayNightCycle`). Foundation for T3, T6, T7.

---

### T3 — Winter food consumption + deficit morale penalty
**What:** Each WINTER day, settlers eat `breadPerSettlerPerDay` bread total; if bread < demand, drop morale **proportionally to the deficit fraction**. Hook the per-day tick to the existing dawn flip.
**Create:** `Assets/Scripts/Core/WinterConsumption.cs` (new persistent manager, same bootstrap pattern as T2/WinConditionManager).
- Subscribe to `DayNightCycle.Instance.OnPhaseChanged`; act only on the **Day (dawn)** branch = "a new winter day began" (mirrors how `SettlerRegistry` keys off `OnPhaseChanged`). Guard `SeasonManager.Instance != null && SeasonManager.Instance.IsWinter`.
- Optional: skip during active raid (mirror `SettlerRegistry`'s raid guard) so winter starvation doesn't double-punish mid-siege — **decision: skip consumption during raid** (consistent with production/morale being frozen in raids).
- Math in T3 (constants are `[SerializeField]` placeholders): see Section 3.
- Calls `ResourceManager.Instance.RemoveResource("chleb", eaten)` for the portion available, and `PopulationManager.Instance.ChangeMorale(-penalty)` for the deficit. Polish `Debug.Log` like existing managers.
**Isolation:** **WORKTREE-OK (new file).**
**Depends on:** T2 (SeasonManager). Reads existing ResourceManager/PopulationManager/DayNightCycle (no edits to them).

---

### T4 — Passive morale recovery (housed AND fed → small +morale/day)
**What:** Each NON-winter… actually each DAY (incl. winter, only if surplus), if conditions are good (all living settlers housed AND there is enough bread to feed everyone that day), add a small `passiveRecoveryPerDay` to morale.
**Where it lives — DECISION:** put it in the **same WinterConsumption.cs file/manager from T3, renamed `SurvivalManager.cs`** OR keep two managers. **Recommended: ONE manager `Assets/Scripts/Core/SurvivalManager.cs`** that owns BOTH the winter consumption (T3) and passive recovery (T4), because they share the same per-dawn tick, the same "fed" computation, and the same settler-count source. This avoids a second `OnPhaseChanged` subscription racing the first. (If T3 was already scaffolded as `WinterConsumption.cs`, fold T4 into it and name it `SurvivalManager.cs`.)
**Create/Edit:** `Assets/Scripts/Core/SurvivalManager.cs` (this supersedes the T3 filename — pick this name from the start).
- Per dawn: compute `settlers`, `demand`, `fed = chleb >= demand`, `housed = (no homeless settlers)` (homeless = `Civilian.Home == null` count, same scan as `SettlerRegistry.ApplyHomelessNightMoralePenalty`, but read-only; OR expose a helper on SettlerRegistry — see Risk R3).
- Winter branch: do consumption (T3). Non-winter branch: no consumption.
- Recovery branch (any season): if `housed && fed` → `ChangeMorale(+passiveRecoveryPerDay)`. (In winter, "fed" already implies surplus ≥ demand; recovery and a winter deficit are mutually exclusive in the same day.)
**Isolation:** **WORKTREE-OK (new file)** — provided T3 and T4 are authored as the SINGLE `SurvivalManager.cs` (they MUST be the same file to avoid double-tick). So T3+T4 collapse into one deliverable file.
**Depends on:** T2. Reads SettlerRegistry/PopulationManager/ResourceManager.

> **Consolidation note:** T3 and T4 are implemented in ONE file `SurvivalManager.cs`. Treat them as a single work unit (T3/T4) for scheduling; listed separately only to document the two behaviors + their formulas.

---

### T5 — Karczma (tavern) "Swietuj" morale-boost panel
**What:** When the player selects a placed **Karczma** building, show a small self-built panel with a **"Swietuj"** button that consumes `karczmaChlebCost` chleb + `karczmaPiwoCost` piwo for a one-time `karczmaMoraleBoost` morale gain (with an optional cooldown so it's not spammable).
**Create:** `Assets/Scripts/UI/KarczmaPanel.cs` — **clone of `CitadelRepair.cs`** structure:
- Persistent `RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded` → `TryEnterGameplay`; builds its OWN Canvas/EventSystem (legacy uGUI, no TMP, bottom-left or bottom-center so it doesn't overlap CitadelRepair's bottom-right panel — **use a different corner**).
- Subscribe `BuildingSelector.OnBuildingSelected` / `OnSelectionCleared`; gate `buildingName == "Karczma"`.
- Panel content: title "Karczma", line "Koszt: {chleb} chleba + {piwo} piwa", line "Masz: {chleb} / {piwo}", button **"Swietuj"** (interactable only when affordable + not on cooldown + morale < 100), optional cooldown line.
- On click: re-check affordability, `RemoveResource("chleb", cost)` + `RemoveResource("piwo", cost)`, `PopulationManager.Instance.ChangeMorale(+boost)`, start cooldown timer (e.g. `karczmaCooldownDays` using `DayNightCycle.DayNumber`, or a real-seconds cooldown). Polish `Debug.Log`.
- **NOT a `BaseGameEvent`.** BaseGameEvent is duration-based (Drought/Raid). The boost is an instantaneous resource→morale conversion, so a direct method on the panel (mirroring `CitadelRepair.SpendOne`) is the cleanest fit. (Keep the wording "EVENT/Swietuj" in UI only.)
**Isolation:** **WORKTREE-OK (new file).**
**Depends on:** T1 (piwo key). Reads ResourceManager/PopulationManager/BuildingSelector. Needs the Karczma asset (T6) to exist for in-game testing, but the script does not reference the asset at compile time (string name match).

---

### T6 — Editor asset creators: Browar.asset + Karczma.asset
**What:** Two `[MenuItem("Tools/Citadel/...")]` editor scripts that create/update the BuildingData assets idempotently, copying the `PiekarniaSetup.cs` pattern (incl. placeholder sprite sub-asset).
**Create:**
- `Assets/Scripts/Buildings/Editor/BrowarSetup.cs` — `Tools/Citadel/Create Browar Asset`. Sets: `buildingName="Browar"`, `gridSize=2x2`, `spriteScale=0.25`, `woodCost`/`stoneCost` (placeholder, e.g. 15/10), `maxWorkers=2`, `isProducer=true`, `producedResource="piwo"`, `productionAmount=1`, `productionInterval` (placeholder, e.g. 14), **`inputResource="jagody"`, `inputAmount=1`**, `canBeDestroyed=true`, `maxHP=0`. Placeholder sprite color: amber/gold (distinct from Piekarnia orange).
- `Assets/Scripts/Buildings/Editor/KarczmaSetup.cs` — `Tools/Citadel/Create Karczma Asset`. Sets: `buildingName="Karczma"`, `gridSize=2x2`, costs (placeholder), `maxWorkers=0` (no production/worker slots — its function is the Swietuj action via T5 panel), `isProducer=false`, `isBarracks=false`, `isHealer=false`, `canBeDestroyed=true`, `maxHP=0`. Placeholder sprite color: deep red/brown.
  - **Important:** Karczma has `maxWorkers=0` so `Building.Initialize` will NOT attach `WorkerSlots` (line 76), which means `BuildingPanelController.Show` will `Hide()` for it (no WorkerSlots → returns) — so only the T5 KarczmaPanel reacts to selecting it. Clean separation, no panel collision (same trick CitadelRepair relies on for the Citadel).
**Isolation:** **WORKTREE-OK (two new files)** — but they create new `.asset` + `.meta` files in `Assets/Scripts/Buildings/Data/`. If run by the user (not the agent) there is no merge risk; if an agent runs the menu, the generated `.asset`/`.meta` are new files (no conflict). The **editor `.cs` files are pure additions.**
**Depends on:** T1 conceptually (piwo must exist for Browar to produce something meaningful at runtime), but the editor script itself only writes a string `"piwo"` — compiles regardless.

---

### T7 — Scenario `startSeason` field + catalog values + applier wiring
**What:** Add a starting-season selector to scenarios and apply it to SeasonManager on game start.
**Edit (all INLINE / piotr/dev-only — shared serialization points):**
- `Assets/Scripts/Scenarios/ScenarioData.cs` — add `public string startSeason = "Wiosna";` (string, ASCII-safe, to keep ScenarioData free of a dependency on the `SeasonManager.Season` enum and avoid an assembly-order coupling; SeasonManager parses it). Add a constructor parameter OR (simpler, lower-churn) keep the existing constructor and set `startSeason` via object-initializer in the catalog. **Recommended: add an overload / optional param to the constructor** so all four catalog entries stay one-liners; default `"Wiosna"`.
- `Assets/Scripts/Scenarios/ScenarioCatalog.cs` — set `startSeason` per scenario: e.g. **Surowa Zima → "Zima"** (start mid-crisis), Spokojna Dolina → "Wiosna", Oblezenie → "Jesien" (placeholder), Prototyp → "Wiosna". (Tunable.)
- `Assets/Scripts/Scenarios/ScenarioApplier.cs` — in `Apply()`, after the existing seeds, add: `var sm = SeasonManager.Instance; if (sm != null) sm.SetStartSeason(ParseSeason(s.startSeason));` where `ParseSeason` maps the string → enum (default Wiosna on unknown). This requires SeasonManager (T2) to exist.
**Isolation:** **INLINE (piotr/dev-only)** for all three scenario files — they are P3-modified shared files; do them in this branch in one coherent edit. `ScenarioData`/`ScenarioCatalog` are small and self-contained but co-edited, so serialize.
**Depends on:** T2 (SeasonManager + `SetStartSeason`).

---

### T8 — piwo + season DISPLAY (self-bootstrapped survival HUD)
**What:** Because HUDController is off-limits, add a NEW self-built HUD that shows the **current season** (and optionally the day-within-season) and the **piwo** count. (Bread/chleb is already shown by HUDController; we only need to surface the NEW data: season + piwo.)
**Create:** `Assets/Scripts/UI/SurvivalHUD.cs` — **clone of `DayProgressHUD.cs`** (persistent, `RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded` → `TryBuildForActiveScene` guarded by `DayNightCycle.Instance != null`; builds own Canvas, TMP label(s), `sortingOrder` ~31000 so it sits above the HUD canvas but below end-screens, `raycastTarget=false`).
- Layout: **top-center but offset below the DayProgress label** (DayProgress is at `anchoredPosition (0,-2)` top-center; put Season at e.g. `(0,-34)` or top-left to avoid overlap). piwo can be a second small label near the season indicator (or top-left under the resource bar). **Coordinate visually with DayProgressHUD's slot** to avoid collision (Risk R5).
- Season label text: map enum → Polish display ("Wiosna"/"Lato"/"Jesien"/"Zima"); subscribe `SeasonManager.OnSeasonChanged` (or poll `SeasonManager.Instance.CurrentSeason` each frame like DayProgressHUD polls DayNumber). piwo: poll `ResourceManager.Instance.piwo` (or subscribe `OnResourceChanged`) and rewrite only on change (avoid per-frame string churn, like DayProgressHUD).
- New file = UTF-8 → Polish diacritics OK (unlike HUDController). Winter could be tinted (e.g. light-blue text) for emphasis (optional).
**Isolation:** **WORKTREE-OK (new file).**
**Depends on:** T1 (piwo), T2 (SeasonManager). Display-only; reads managers, no edits.

> **Alternative / complement (no extra task):** piwo is ALSO shown contextually in the Karczma panel (T5) "Masz: … piwa" and the Browar selection panel via BuildingPanelController's slots line — but that line shows worker slots, not resources, so the **authoritative piwo display is SurvivalHUD (T8)**. The Karczma panel showing piwo is a usability bonus, not the primary display.

---

### T9 — Morale-0 LOSE hook
**What:** Trigger the existing lose screen when `morale <= 0`.
**Approach — DECISION (cleanest, minimal):** GameOverOverlay ALREADY has an `Update()` poll (it polls Citadel HP). **Add ONE poll line** there: also check `PopulationManager.Instance != null && PopulationManager.Instance.morale <= 0` → `Show()`. Subtitle currently hard-codes "Cytadela została zniszczona." — that's acceptable for v1 (the player still sees PRZEGRAŁEŚ! + stats); a nicer cause-specific subtitle is optional polish (Risk R6).
- **Edit:** `Assets/Scripts/UI/GameOverOverlay.cs` — in `Update()`, after the existing citadel check, add a morale check that calls `Show()`.
  - This is a minimal additive change to a file that on master is the runtime-bootstrapped overlay. **Isolation: INLINE if GameOverOverlay differs from master / WORKTREE-OK if identical to master** — verify via `git diff master -- Assets/Scripts/UI/GameOverOverlay.cs`. Given it was added recently (gameover-overlay-SUMMARY.md), it likely already exists on both; the edit is a 2-line addition either way. Treat as **INLINE** to be safe (single shared UI file).
- **Rejected alternative:** firing an event from `PopulationManager.ChangeMorale` when it hits 0 and subscribing in GameOverOverlay. This is cleaner architecturally but requires editing PopulationManager (a hot shared file) AND GameOverOverlay (two edits vs one). The poll is already there for HP, so reusing it is strictly less code and matches the existing safety-net philosophy. **Prefer the poll.**
**Depends on:** nothing (morale already exists). Independent of T2-T8.

---

## 2. DEPENDENCY GRAPH + PARALLEL WAVES

```
T1 (ResourceManager: piwo)        [INLINE]
T2 (SeasonManager)                [new]
T9 (GameOverOverlay morale poll)  [INLINE, independent]
        │
   ┌────┼─────────────────────────────┐
   │    │                              │
   ▼    ▼                              ▼
T3/T4 (SurvivalManager)        T8 (SurvivalHUD)
   needs T2                    needs T1 + T2
T7 (Scenario startSeason)      T5 (KarczmaPanel)  needs T1
   needs T2                    T6 (Browar/Karczma assets) needs T1 (logical)
```

**WAVE 1 (fully parallel — file-disjoint):**
- **T1** — edit `ResourceManager.cs` (INLINE; do this first/solo if any other wave-1 task is run by a worktree agent, since worktrees branch from current HEAD — see scheduling note).
- **T2** — create `SeasonManager.cs` (new, WORKTREE-OK).
- **T9** — edit `GameOverOverlay.cs` (INLINE, independent of everything).

These three touch three disjoint files (`ResourceManager.cs`, `SeasonManager.cs`, `GameOverOverlay.cs`).

**WAVE 2 (parallel — all depend on Wave 1, file-disjoint from each other):**
- **T3/T4** — create `SurvivalManager.cs` (needs T2). WORKTREE-OK.
- **T8** — create `SurvivalHUD.cs` (needs T1 + T2). WORKTREE-OK.
- **T5** — create `KarczmaPanel.cs` (needs T1). WORKTREE-OK.
- **T6** — create `BrowarSetup.cs` + `KarczmaSetup.cs` (needs T1 logically). WORKTREE-OK.
- **T7** — edit `ScenarioData.cs` + `ScenarioCatalog.cs` + `ScenarioApplier.cs` (needs T2). **INLINE.**

**Scheduling note (worktree gotcha, from MEMORY parallel-work constraints):**
Worktree agents branch from current HEAD, so an INLINE change (T1) must be **committed on `piotr/dev` BEFORE** any worktree agent that needs the `"piwo"` key (T5/T6/T8) starts — otherwise they compile against a ResourceManager without `piwo`. Practical order:
1. Do **T1, T2, T9** inline on `piotr/dev`, commit. (T2 is new-file but trivial; keeping it inline lets Wave-2 worktrees branch from a HEAD that already has SeasonManager + piwo, eliminating ALL cross-dependencies.)
2. Launch Wave 2 worktrees for **T3/T4, T8, T5, T6** in parallel (now fully independent, each a new file).
3. Do **T7** inline on `piotr/dev` (shared scenario files) — can run concurrently with the Wave-2 worktrees since it touches none of their files.

This makes the only true serialization point "Wave 1 inline commit → everything else." No two concurrent agents ever edit the same file.

---

## 3. MORALE / WINTER MATH (formulas + placeholder constants + where they live)

All constants are `[SerializeField]` on **`SurvivalManager.cs`** (T3/T4) unless noted. Numbers are PLACEHOLDERS (CLAUDE.md: balance iteratively).

**Settler count** (single source, mirrors `SettlerRegistry.TargetSettlerCount`):
```
N = PopulationManager.Instance.currentPopulation + PopulationManager.Instance.usedPopulation   // living settlers (injured excluded)
```

**Winter daily consumption (T3)** — runs once per winter dawn:
```
breadPerSettlerPerDay = X            // placeholder, e.g. 1  (tunable SerializeField)
demand   = N * breadPerSettlerPerDay
have     = ResourceManager.GetResourceAmount("chleb")
eaten    = min(demand, have)
RemoveResource("chleb", eaten)

deficit  = max(0, demand - have)
if (demand > 0 && deficit > 0):
    deficitFraction = deficit / demand            // 0..1, PROPORTIONAL to shortfall
    moralePenalty   = winterMaxDailyMoraleLoss * deficitFraction   // winterMaxDailyMoraleLoss placeholder, e.g. 15
    PopulationManager.ChangeMorale(-moralePenalty)
```
- `winterMaxDailyMoraleLoss` = morale lost on a day with ZERO bread (full deficit). A 50% shortfall loses half that. `ChangeMorale` clamps at 0 → eventually triggers T9 lose.
- Constant lives: `SurvivalManager.breadPerSettlerPerDay`, `SurvivalManager.winterMaxDailyMoraleLoss`.

**Passive recovery (T4)** — runs once per dawn (any season):
```
housed = (number of Civilians with Home == null) == 0      // "all settlers housed"
fed    = have >= demandForRecovery
         where demandForRecovery = N * breadPerSettlerPerDay  (same per-settler rate; in non-winter no bread is consumed, only checked)
if (housed && fed && morale < 100):
    PopulationManager.ChangeMorale(+passiveRecoveryPerDay)   // passiveRecoveryPerDay placeholder, e.g. +2
```
- Constant lives: `SurvivalManager.passiveRecoveryPerDay`.
- **Non-winter "fed" is a CHECK, not a consumption** (bread is only eaten in winter per the locked decision "winter = continuous consumption"). If desired later, a year-round consumption can reuse `demand`.
- Winter interaction: in winter, if `fed` (surplus) you get recovery and no deficit penalty; if not fed you get the deficit penalty and no recovery (mutually exclusive that day).

**Karczma "Swietuj" boost (T5)** — instantaneous, on button click:
```
karczmaChlebCost   = placeholder, e.g. 5     (SerializeField on KarczmaPanel)
karczmaPiwoCost    = placeholder, e.g. 3
karczmaMoraleBoost = placeholder, e.g. +20
karczmaCooldownDays= placeholder, e.g. 3     (optional; gate via DayNightCycle.DayNumber)
if affordable(chleb,piwo) && morale < 100 && not on cooldown:
    RemoveResource("chleb", karczmaChlebCost)
    RemoveResource("piwo",  karczmaPiwoCost)
    ChangeMorale(+karczmaMoraleBoost)
    lastSwietujDay = DayNumber
```
- Constants live on `KarczmaPanel.cs`.

**Seasons (T2):**
```
daysPerSeason = 91   (SerializeField)
seasonsElapsed = (DayNumber - 1) / daysPerSeason
CurrentSeason  = (Season)(((int)startSeason + seasonsElapsed) % 4)
```

---

## 4. NEW ASSETS / RESOURCES + MANUAL UNITY STEPS

### New resource
- **piwo** (beer): code field + switch cases in `ResourceManager` (T1). No asset. Displayed by SurvivalHUD (T8) and Karczma panel (T5). Starts at 0.

### New BuildingData assets (created by editor menus — T6)
| Asset | Menu | Key fields |
|---|---|---|
| `Browar.asset` | `Tools/Citadel/Create Browar Asset` | producer: jagody → piwo (input jagody x1, output piwo x1), maxWorkers 2, 2×2 |
| `Karczma.asset` | `Tools/Citadel/Create Karczma Asset` | non-producer, maxWorkers 0, 2×2; function = Swietuj panel (T5) |

### Manual Unity steps the USER must do (agents cannot edit the scene)
After the code/menus exist, in the Unity Editor with **GameScene** open:
1. Run `Tools/Citadel/Create Browar Asset` and `Tools/Citadel/Create Karczma Asset` (creates the two `.asset` + placeholder sprites). *(An agent CAN run these via the editor if Unity is open, but normally the user does it.)*
2. Select **BuildingSystem** in the scene → add `Browar.asset` and `Karczma.asset` to its **Available Buildings** array (same as Piekarnia onboarding, see PiekarniaSetup dialog text).
3. In the build menu UI, add two buttons wired to `BuildingSystem.SetBuildingType("Browar")` and `SetBuildingType("Karczma")` (same wiring pattern as existing build buttons).
4. (Optional) Replace placeholder sprites with art later.
5. No scene wiring needed for SeasonManager / SurvivalManager / SurvivalHUD / KarczmaPanel / GameOverOverlay morale hook — they ALL self-bootstrap (no Inspector references).
6. (Optional) Tune SerializeFields on the runtime-created managers — note: self-bootstrapped managers have no scene presence, so to tune them either (a) expose values via an "Apply Config" editor script that finds the runtime object (not possible at edit-time since they don't exist in the scene), or (b) tune the defaults in code, or (c) add them as real scene components instead of pure runtime. **Recommendation:** keep them runtime + tune constants in code for now (matches DayProgressHUD/WinConditionManager which are not Inspector-tuned in-scene).

### What an "Apply Config"-style script COULD automate (optional, future)
Mirror `Assets/Scripts/Editor/ApplyGameConfig.cs`: a `Tools/Citadel/Apply P3 Config` menu that, with GameScene open:
- Runs both asset creators (BrowarSetup/KarczmaSetup) so the two assets exist.
- Uses `SerializedObject` on the scene **BuildingSystem** to APPEND Browar/Karczma to the `availableBuildings` array (the only step that touches the scene) — surgical, like ApplyGameConfig does for DayNightCycle/GridManager fields.
- It CANNOT auto-wire the build-menu buttons (those are hand-arranged UI; ApplyGameConfig explicitly avoids rebuilding UI). So buttons stay manual.

---

## 5. piwo / SEASON DISPLAY PLAN (HUDController is OFF-LIMITS)

- **HUDController.cs is Windows-1250 / ISO-8859 encoded — NEVER edit.** It owns the existing resource bar + populacja + morale. Adding piwo or a season indicator there is forbidden (would corrupt the file or require re-encoding).
- **Primary display = `SurvivalHUD.cs` (T8)**, a NEW self-bootstrapped UTF-8 HUD (clone of DayProgressHUD): own Canvas (sortingOrder ~31000, non-interactive), TMP labels for **Season** ("Wiosna/Lato/Jesien/Zima", Polish diacritics fine in UTF-8) and **piwo: N**. Positioned to NOT overlap DayProgressHUD's top-center "Dzień X / 365" label (put season top-center one row lower, or top-left; piwo near it).
- **Secondary/contextual:** the **Karczma panel (T5)** shows current chleb + piwo ("Masz: … / … piwa") so the player sees beer where they spend it. The **Browar**, when selected, shows worker slots via the existing `BuildingPanelController` (it's a producer with WorkerSlots) — that confirms production is staffed but does NOT show the piwo count (slots line only). So SurvivalHUD remains the authoritative piwo readout.
- Morale/season is read live: subscribe to `SeasonManager.OnSeasonChanged` + `ResourceManager.OnResourceChanged` (or poll + diff like DayProgressHUD) to avoid per-frame string allocation.

---

## 6. MORALE-0 LOSE HOOK (chosen approach)

- **Reuse the existing `GameOverOverlay.Update()` poll.** It already polls Citadel `Health.CurrentHP <= 0` and calls `Show()` once (guarded by `shown`). Add a sibling check: `if (PopulationManager.Instance != null && PopulationManager.Instance.morale <= 0f) Show();`
- This is the minimal, lowest-risk hook: no new event, no edit to the hot `PopulationManager` file, and it matches the overlay's existing "poll as safety net" philosophy. `morale` is clamped to ≥0 by `ChangeMorale`, so `<= 0` fires exactly when it bottoms out.
- `Show()` pauses (`Time.timeScale = 0`), builds the PRZEGRAŁEŚ! card with stats, and offers Retry/Exit — all already implemented and shared with the raid-loss path.
- **Optional polish (not required for v1):** distinguish the cause in the subtitle ("Morale spadlo do zera." vs "Cytadela zostala zniszczona.") by setting a static reason flag before `Show()`. Defer unless asked.
- **Edit:** `Assets/Scripts/UI/GameOverOverlay.cs` (one added check in `Update`). Treat as INLINE (single shared UI file).

---

## 7. OPEN RISKS / BALANCE NOTES

- **R1 — Double per-dawn tick:** if T3 (consumption) and T4 (recovery) were two managers both subscribing `OnPhaseChanged`, ordering + double work risk. **Mitigation: one `SurvivalManager.cs` owns both** (already folded in Section 1).
- **R2 — Winter starvation spiral / hard lose:** with `breadPerSettlerPerDay=1` and `winterMaxDailyMoraleLoss=15`, a full-deficit winter kills morale in ~7 days → instant-ish lose. Numbers MUST be tuned with real settler counts. Start gentle (low max loss) and raise. Consider clamping consumption to skip during raids (decided: skip) so sieges don't compound starvation.
- **R3 — "all housed" computation:** counting homeless requires scanning `SettlerRegistry.Settlers` for `Home == null`. SettlerRegistry has this logic privately (`ApplyHomelessNightMoralePenalty`). Either duplicate the read-only scan in SurvivalManager (cheap, no edit) or add a small public helper `int HomelessCount()` to SettlerRegistry. **Recommendation: duplicate the read-only scan** to keep SettlerRegistry (a hot shared file) untouched. Null-safe when SettlerRegistry.Instance is null (treat as "0 settlers, vacuously housed" → recovery still gated by `fed`/`N>0`).
- **R4 — Season vs. day-length:** seasons key off `DayNumber`, which advances in real-time (150s day). 91 days/season × 4 = a very long game; for testing, expose `daysPerSeason` low (e.g. 2-3) to exercise winter quickly (mirror DayNightCycle's "shorten for testing" ethos).
- **R5 — HUD overlap:** SurvivalHUD, DayProgressHUD, GameSpeedController all use sortingOrder ~31000 and anchor to screen edges. Must pick non-colliding anchors (DayProgress = top-center; Survival = top-center-lower or top-left; CitadelRepair = bottom-right; KarczmaPanel = bottom-left/center). Verify visually; agents can't see the layout.
- **R6 — GameOver subtitle says "Cytadela zniszczona" even on morale loss.** Acceptable v1; optional cause-specific text is deferred.
- **R7 — ScenarioData.startSeason as string vs enum:** string avoids ScenarioData depending on SeasonManager's enum (and any assembly-definition coupling). Cost: a parse in ScenarioApplier. Keep ASCII ("Wiosna","Lato","Jesien","Zima") — ScenarioData/Catalog comments already note identifiers stay ASCII while display strings may have diacritics.
- **R8 — piwo not in SetStartingResources:** scenarios can't seed starting beer without extending that signature (a shared ResourceManager edit). Beer starting at 0 is fine (player builds a Browar). If a scenario ever needs starting beer, extend `SetStartingResources` (INLINE) + add `startPiwo` to ScenarioData/Catalog/Applier — deferred, out of P3 scope unless requested.
- **R9 — Browar produces nothing if no jagody:** Browar needs Gatherers (jagody) upstream, exactly like Piekarnia needs Pole Zboża (zboze). ProductionBuilding throttles a "brak jagody" log. This is intended chain pressure, not a bug.
- **R10 — Worktree HEAD freshness:** Wave-2 worktree agents MUST branch AFTER the Wave-1 inline commit (piwo + SeasonManager) lands on `piotr/dev`, or they won't compile. Enforced by the scheduling note in Section 2.

---

## 8. DELIVERABLES CHECKLIST

New files:
- `Assets/Scripts/Core/SeasonManager.cs` (T2)
- `Assets/Scripts/Core/SurvivalManager.cs` (T3+T4)
- `Assets/Scripts/UI/SurvivalHUD.cs` (T8)
- `Assets/Scripts/UI/KarczmaPanel.cs` (T5)
- `Assets/Scripts/Buildings/Editor/BrowarSetup.cs` (T6)
- `Assets/Scripts/Buildings/Editor/KarczmaSetup.cs` (T6)
- (generated by menus) `Assets/Scripts/Buildings/Data/Browar.asset` + `.meta`, `Karczma.asset` + `.meta`

Edited files (INLINE on piotr/dev):
- `Assets/Scripts/Core/ResourceManager.cs` (T1 — piwo field + 3 switch cases)
- `Assets/Scripts/Scenarios/ScenarioData.cs` (T7 — startSeason)
- `Assets/Scripts/Scenarios/ScenarioCatalog.cs` (T7 — per-scenario startSeason)
- `Assets/Scripts/Scenarios/ScenarioApplier.cs` (T7 — SetStartSeason wiring)
- `Assets/Scripts/UI/GameOverOverlay.cs` (T9 — morale<=0 poll line)

Never touched: `Assets/Scripts/UI/HUDController.cs` (Windows-1250).
