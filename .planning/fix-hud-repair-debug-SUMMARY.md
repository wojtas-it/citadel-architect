# Fix Summary: HUD / Citadel Repair / Debug Keys

Branch: piotr/dev (worked directly in the working tree, NON-isolated). All changes LEFT
UNCOMMITTED for the orchestrator to review/verify/commit.

## ROOT CAUSE (B2a + B2b: invisible speed buttons AND missing "/ 365")

The speed buttons (x1/x2/x4) and the "Dzien X / 365" label were BOTH driven by self-
bootstrapping components (GameSpeedController, DayProgressHUD) that used a SINGLE
[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] which returned early when
`DayNightCycle.Instance == null`.

RuntimeInitializeOnLoadMethod fires EXACTLY ONCE, after the FIRST scene loads. The first
scene in Build Settings (EditorBuildSettings.asset) is build index 0 = MainMenu.unity. At
that moment there is no DayNightCycle, so the guard returned and the components were NEVER
created when GameScene loaded later (via the menu). The hook does not re-run per scene load.

Result in the normal MainMenu -> GameScene flow: the speed UI and the progress label were
never built. The player only saw "Dzien 1" from the scene-wired DayNightDisplay (which is
a different, properly-wired HUD that shows the day number but NOT the target).

It is NOT a sortingOrder / anchoring / EventSystem problem (those were already correct).
WinConditionManager.cs had the IDENTICAL broken guard, so victory could also never fire in
the menu->game flow (and the new V debug key would have had nothing to call).

FIX (mirrors the proven GameOverOverlay / VictoryScreen pattern): turn each into a PERSISTENT
(DontDestroyOnLoad) manager created once at startup that subscribes to
SceneManager.sceneLoaded and (re)builds its gameplay UI whenever a gameplay scene
(DayNightCycle present) becomes active, tearing it down when leaving. Works in BOTH launch
flows (direct-Play on GameScene AND via the menu). Canvas sortingOrder aligned to 31000
(above the HUD at default 0, below end-screens at 32000) to be safe.

## Files changed

### Modified: Assets/Scripts/UI/RaidButtonHandler.cs  (B1)
- Gated the manual debug triggers (Susza / Najazd) to the Prototyp sandbox scenario only.
- In CreateRaidButton(): after finding "DroughtTestButton", if `!IsSandbox()` we SetActive(false)
  on the drought button AND return early (so the cloned "Wywolaj najazd" button is never created).
- Added static `IsSandbox()` reading `CitadelArchitect.Scenarios.ScenarioManager.Current.sandbox`
  (Current is always non-null; defaults to prototyp sandbox on direct GameScene launch, so debug
  buttons stay available when testing the scene directly).
- Verified ScenarioCatalog: only "prototyp" has sandbox:true; the 3 real scenarios have sandbox:false.
- ASCII-only additions (file is Windows-1250; existing Polish strings untouched).

### Modified: Assets/Scripts/Core/GameSpeedController.cs  (B2b)
- Rewrote Bootstrap to a persistent DontDestroyOnLoad manager (no longer bails on MainMenu).
- Added SceneManager.sceneLoaded subscription (OnEnable/OnDisable), OnSceneLoaded, TryBuildForActiveScene,
  DestroyUI. UI is built in Awake if already in a gameplay scene, and (re)built on each gameplay scene load.
- BuildUI now stores the canvas in `canvasRoot` and uses sortingOrder 31000.
- Kept the existing pause-safe speed logic (Time.timeScale set only on click/build; never per frame).
- ASCII-only additions.

### Modified: Assets/Scripts/UI/DayProgressHUD.cs  (B2a)
- Same persistent-manager rewrite as GameSpeedController (this was the same root cause).
- Now the label reads "Dzien {DayNumber} / {target}" where target =
  `WinConditionManager.Instance != null ? TargetDays : 365` (CurrentTarget()), so it shows "/ 365".
- canvasRoot stored; sortingOrder 31000. New UTF-8 file: display string keeps the Polish "Dzien" with
  diacritics as before.

### Modified: Assets/Scripts/Core/WinConditionManager.cs  (supports B2a + B5)
- Same persistent-manager rewrite (identical broken guard). Now exists in the gameplay scene reached
  via the menu, so victory can actually fire and the V debug key / VictoryScreen have a valid target.
- Re-arms the one-shot (fired=false) on each scene load via SceneManager.sceneLoaded.
- ASCII-only additions.

### Modified: Assets/Scripts/UI/CitadelRepair.cs  (B4 rework)
- Reworked from an auto corner panel into a CLICK-ON-CITADEL panel like other building panels.
- Subscribes to BuildingSelector.OnBuildingSelected / OnSelectionCleared (same selection events used by
  BuildingPanelController). Panel shows ONLY when the selected Building is the Citadel
  (buildingName == "Cytadela"); hidden on any other / cleared selection.
- Repair model now per-click incremental: SerializeField `hpPerWood = 1`, `hpPerStone = 1` (1 resource
  unit -> that many HP). Rows:
    "Cytadela HP: {cur}/{max}", "Brakuje: {missing} HP",
    "Drewno (masz {D})" + [+]  -> RemoveResource("drewno",1) + Health.Heal(hpPerWood)
    "Kamien (masz {K})" + [+]  -> RemoveResource("kamien",1) + Health.Heal(hpPerStone)
  plus a "Napraw max" convenience button (spends 1 unit at a time until full / out of resources).
- Rows refresh live (HP, missing, current resources, button interactability).
- RAID HARD-BLOCK (double guard): panel hidden during an active raid AND every action rejected via
  CanRepairNow()/TrySpendOne() (GameEventSystem.IsActive<RaidEvent>()).
- Citadel Health found exactly as before (RaidEvent.FindCitadel mirror); caches the clicked Citadel's
  Health. Did NOT edit Health.cs (Heal already exists). Self-contained legacy uGUI, no TMP, no scene wiring.
- ASCII-only (display strings use ASCII "Kamien" etc. since this file builds legacy uGUI Text with the
  built-in font; matches prior behavior).

### Created: Assets/Scripts/Units/DebugWinLoseInput.cs  (B5)
- New self-bootstrapped persistent manager (acts gameplay-scene only: DayNightCycle.Instance != null).
- V -> WinConditionManager.Instance?.TriggerVictory() (VictoryScreen subscribes).
- K -> finds Citadel Health and TakeDamage(CurrentHP) to drive HP to 0; GameOverOverlay (polls HP <= 0)
  shows the lose screen. Did not attempt the static RaidEvent.OnCitadelDestroyed from outside.
- ASCII-only.

### Created: docs/DEBUG-KEYS.md  (B5)
- Lists all debug keys, confirmed by reading code:
  1/2/3 = spawn Cywil/Wojownik/Wrog under mouse (DebugSpawnInput.cs),
  N = skip time-of-day day<->night (DayNightCycle.cs),
  V = wymus zwyciestwo, K = wymus przegrana (DebugWinLoseInput.cs).
- Also notes the sandbox-only debug trigger buttons (B1).

## Verification (compile-sanity)

- Balanced braces/parens confirmed in all six code files.
- No external code depended on the removed CitadelRepair members (only a doc comment in Health.cs
  mentions CitadelRepair; no code dependency).
- Confirmed APIs used: ResourceManager.RemoveResource (bool) / AddResource / GetResourceAmount,
  Health.Heal / TakeDamage / CurrentHP / MaxHP, GameEventSystem.IsActive<RaidEvent>(),
  Building.buildingName / buildingData.buildingName, BuildingSelector.OnBuildingSelected/OnSelectionCleared,
  WinConditionManager.TriggerVictory / TargetDays, ScenarioManager.Current.sandbox.
- ASCII verified: WinConditionManager.cs, CitadelRepair.cs, DebugWinLoseInput.cs,
  GameSpeedController.cs contain zero non-ASCII bytes. RaidButtonHandler.cs additions are ASCII
  (remaining non-ASCII lines are pre-existing Polish strings, untouched).

## NOT touched (per hard constraints)

- No .unity scene files edited (GameScene.unity / aaa.unity dirty state is PRE-EXISTING, not from me).
- ProjectSettings/EditorBuildSettings.asset was only READ (to diagnose first-scene order); not written.
- STATE.md / ROADMAP* / REQUIREMENTS* / CLAUDE.md / UI/HUDController.cs not touched.
- Health.cs not edited (Heal already present).

## UNITY STEPS REQUIRED

None for the C# logic. Everything is self-bootstrapping (no scene wiring).

Caveat: the NEW file Assets/Scripts/Units/DebugWinLoseInput.cs needs Unity to generate its .meta
(happens automatically on the next Editor focus / asset import). Likewise docs/DEBUG-KEYS.md is a
plain doc. No prefab/Inspector wiring is needed for any fix.
