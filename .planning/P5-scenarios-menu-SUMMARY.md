# Phase P5: Scenariusze + Menu glowne -- SUMMARY

One-liner: Code-only scenario model (4 scenarios) + a persistent ScenarioManager that
survives the MainMenu -> GameScene load + a self-bootstrapping, scene-guarded MainMenuUI
that lets the player pick a scenario and start a new game. ZERO edits to existing files.

## Status

- All 4 deliverable files CREATED (new files only). No existing .cs / .unity / planning docs touched.
- Compiles-sane: balanced braces/parens, ASCII identifiers, TMP for text (matches project convention
  in DefenseLoopSetup.cs). No duplicate type declarations (verified by content search).
- Not merged. 4 commits live in this worktree only.

## Files created

1. `Assets/Scripts/Scenarios/ScenarioData.cs`
   - `[System.Serializable]` plain class (NOT a ScriptableObject). Namespace `CitadelArchitect.Scenarios`.
   - Fields: id, displayName, description, targetDays, raidIntensityMult,
     startWood, startStone, startZboze, startChleb, sandbox. Plus a ctor.

2. `Assets/Scripts/Scenarios/ScenarioCatalog.cs`
   - Static, code-defined list of the 4 scenarios (dolina / zima / oblezenie / prototyp).
   - `All` (IReadOnlyList), `GetById(id)` (case-insensitive), `Default()` (returns prototyp).
   - All numbers are PLACEHOLDERS / tunable.

3. `Assets/Scripts/Scenarios/ScenarioManager.cs`
   - Persistent `DontDestroyOnLoad` MonoBehaviour singleton. Namespace `CitadelArchitect.Scenarios`.
   - `Selected` (instance prop, never null), static `Current` (always non-null; prototyp default),
     `EnsureExists()`, `SelectById(id)`.
   - This is THE SEAM the gameplay scene reads after the load.

4. `Assets/Scripts/UI/MainMenuUI.cs`
   - Global-namespace MonoBehaviour (matches all other UI/*.cs). `using CitadelArchitect.Scenarios;`.
   - `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` bootstrap; ACTIVATES ONLY when
     `SceneManager.GetActiveScene().name == "MainMenu"`. Builds Canvas + EventSystem + 4 cards + title
     + "Nowa gra" button entirely in code (TMP). Selecting a card highlights it and sets
     `ScenarioManager.Selected`. "Nowa gra" -> `SceneManager.LoadScene("GameScene")`.

Note: Unity will generate the `.meta` files for these new .cs + the new `Assets/Scripts/Scenarios/`
folder on next import. They are NOT in this worktree (Unity was not run by the agent).

## Scenarios shipped (values are placeholders / tunable)

| id        | displayName             | targetDays | raidMult | wood | stone | zboze | chleb | sandbox |
|-----------|-------------------------|-----------:|---------:|-----:|------:|------:|------:|:-------:|
| dolina    | Spokojna Dolina         | 365        | 0.6      | 100  | 80    | 60    | 20    | false   |
| zima      | Surowa Zima             | 365        | 1.0      | 60   | 40    | 30    | 10    | false   |
| oblezenie | Oblezenie               | 365        | 1.6      | 40   | 25    | 20    | 0     | false   |
| prototyp  | Prototyp (piaskownica)  | 0          | 1.0      | 50   | 30    | 20    | 0     | true    |

prototyp is the SAFE DEFAULT: launching GameScene directly (no menu) -> ScenarioManager.Current
returns prototyp (sandbox, no day limit), preserving current behavior.

## THE SEAM: ScenarioManager.Current

`ScenarioManager.Current` is a static, always-non-null `ScenarioData`. Read it from gameplay code.
Nothing reads it yet (zero edits this phase). Wire it inline LATER at these EXACT spots:

### 1. Days-to-win  (Current.targetDays / Current.sandbox)
- IMPORTANT: there is NO WinConditionManager in the codebase yet (searched by content -- only
  appears in .planning research docs, not in Assets/Scripts). The day counter that a win-condition
  would compare against is `DayNightCycle.DayNumber` (Assets/Scripts/Core/DayNightCycle.cs:70).
- When you add a WinConditionManager (future), seed it from the scenario, e.g. in its Start():
      var s = CitadelArchitect.Scenarios.ScenarioManager.Current;
      if (!s.sandbox && s.targetDays > 0) SetTargetDays(s.targetDays);  // else: endless
  Compare against DayNightCycle.Instance.DayNumber to detect the win.

### 2. Raid intensity  (Current.raidIntensityMult)
- RaidConfig (Assets/Scripts/Events/RaidConfig.cs) has NO single "intensity" field. The intensity
  knobs are the budget curves: `baseHpBudget` (line 40) and `baseDmgPerMin` (line 50), both private
  SerializeFields read via getters/HpBudgetForDay()/DmgPerMinBudgetForDay().
- Two wiring options:
  (a) Easiest, no RaidConfig edit: scale at the call site that consumes the budget, OR
  (b) Add a public setter / multiplier field on RaidConfig (a 1-line edit you control) and, in a
      bootstrap, do:  RaidConfig.Instance.SetIntensity(ScenarioManager.Current.raidIntensityMult);
- Suggested mapping: multiply baseHpBudget (and optionally baseDmgPerMin) by raidIntensityMult.
  dolina=0.6 (lighter), oblezenie=1.6 (heavier).

### 3. Starting resources  (Current.startWood / startStone / startZboze / startChleb)
- ResourceManager (Assets/Scripts/Core/ResourceManager.cs) public int fields:
  `drewno` (l.9), `kamien` (l.11), `zboze` (l.12), `chleb` (l.13). (Also maka/jagody -- not seeded.)
- Wire once, on game start (e.g. a tiny bootstrap component in GameScene, or inside ResourceManager.Awake
  AFTER the singleton is set). Mapping:
      var s = CitadelArchitect.Scenarios.ScenarioManager.Current;
      ResourceManager.Instance.drewno = s.startWood;
      ResourceManager.Instance.kamien = s.startStone;
      ResourceManager.Instance.zboze  = s.startZboze;
      ResourceManager.Instance.chleb  = s.startChleb;
  (ResourceManager defaults today: drewno 50 / kamien 30 / zboze 20 / chleb 0 == the prototyp values,
   so the default path already matches prototyp.)

## Gameplay scene name used

- Gameplay scene = "GameScene" (confirmed: Assets/Scenes/GameScene.unity AND
  SceneLoader.LoadGameScene() loads "GameScene"). MainMenuUI.GameplaySceneName = "GameScene".
- Menu scene = "MainMenu" (confirmed: Assets/Scenes/MainMenu.unity). MainMenuUI.MenuSceneName = "MainMenu".
- NOTE: there is also Assets/Scenes/ScenarioSelect.unity present in the project. This menu targets the
  "MainMenu" scene (per the task). If you would rather host scenario selection in ScenarioSelect,
  change MainMenuUI.MenuSceneName to "ScenarioSelect" (1-line const).

## UNITY STEPS FOR USER

1. Open Unity once to let it import the new .cs files (generates .meta files). Confirm no compile
   errors in the Console.
2. Build Settings (File > Build Settings): make sure BOTH "MainMenu" AND "GameScene" are in
   "Scenes In Build". MainMenu should be the FIRST entry (index 0) so the game starts at the menu.
   ("Nowa gra" calls SceneManager.LoadScene("GameScene") BY NAME, so order beyond that does not matter,
   but a scene must be in Build Settings to load by name.)
3. Press Play on the MainMenu scene -> the runtime "ScenarioMenu (runtime)" canvas appears with the
   4 cards. Click a card (it highlights, ScenarioManager.Selected is set), then "Nowa gra" -> GameScene
   loads and ScenarioManager persists (DontDestroyOnLoad) so ScenarioManager.Current is readable there.
4. CLOBBER SAFETY -- if the MainMenu scene ALREADY has its own menu UI and you do NOT want this runtime
   one: set `MainMenuUI.Enabled = false` (a public static bool) from any early script, OR simply delete
   `Assets/Scripts/UI/MainMenuUI.cs`. The scenario model (ScenarioData/Catalog/Manager) is independent
   and stays usable -- just call `ScenarioManager.EnsureExists().SelectById("oblezenie")` (or set
   `.Selected`) from your own menu before loading GameScene.
5. Wire the 3 seams above (WinCondition/RaidConfig/ResourceManager) inline when ready. Until then,
   gameplay behaves exactly as before (prototyp default), because nothing reads ScenarioManager yet.

## Deviations from plan

- enableWordWrapping NOT set explicitly in MainMenuUI: uGUI/TMP is 2.0.0 (Unity 6), where
  `enableWordWrapping` is obsolete in favor of `textWrappingMode`. TMP word-wrap is ON by default, so
  the line was removed to avoid an obsolete-API warning while staying version-portable. [Rule 3 -
  blocking-issue avoidance / version compatibility]
- "Wznow" (resume) button: NOT implemented (correct -- it is P6). A clearly-commented placeholder spot
  with suggested layout offsets is left in MainMenuUI.BuildUI(). No save/load code added.

## Known stubs

- None that block this phase's goal. The 3 wiring seams are intentional (this phase delivers the API
  + menu; inline wiring into existing managers is the user's later step, by design / per hard
  constraint "expose a public API, I will wire it inline later"). targetDays for non-sandbox scenarios
  is a placeholder 365 and only takes effect once a WinConditionManager exists.

## Commits (this worktree, not merged)

- 4e510c2  feat(P5-scenarios): add ScenarioData serializable scenario params
- 6d85aee  feat(P5-scenarios): add ScenarioCatalog with 4 code-defined scenarios
- 50149e7  feat(P5-scenarios): add persistent ScenarioManager singleton (DontDestroyOnLoad)
- 30f53cd  feat(P5-menu): add self-bootstrapping MainMenuUI scenario picker (guarded to MainMenu)

## Self-Check: PASSED

- FOUND: Assets/Scripts/Scenarios/ScenarioData.cs
- FOUND: Assets/Scripts/Scenarios/ScenarioCatalog.cs
- FOUND: Assets/Scripts/Scenarios/ScenarioManager.cs
- FOUND: Assets/Scripts/UI/MainMenuUI.cs
- FOUND commit: 4e510c2, 6d85aee, 50149e7, 30f53cd
- VERIFIED: zero existing files modified (git diff --name-status master HEAD == all 'A')
