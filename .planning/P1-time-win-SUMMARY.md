# Phase P1: Czas + Zwyciestwo - Summary

One-liner: Real-time speed control (x1/x2/x4), a 365-day win condition with a static OnVictory
event, a self-bootstrapping Victory overlay (twin of the Game Over screen), and a top-center
"Dzien X / 365" progress HUD - all runtime-built, gameplay-scene-guarded, zero scene edits.

## Per-file changes

### EDITED: Assets/Scripts/Core/DayNightCycle.cs
- Changed default `dayDuration` 180f -> 150f and `nightDuration` 90f -> 30f (SerializeField defaults).
- Nothing else touched. Encoding preserved (UTF-8 w/ existing Polish comments). Only ASCII digits changed.
- Commit: 584b870

### NEW: Assets/Scripts/Core/GameSpeedController.cs (+ .meta)
- Self-bootstrapping via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`. Single `Instance`.
- Guard: bootstraps ONLY when `DayNightCycle.Instance != null` (gameplay scene only; nothing in MainMenu).
- Builds its own Canvas (ScreenSpaceOverlay, sortingOrder 5000) + CanvasScaler + GraphicRaycaster in the
  top-right corner with three buttons x1 / x2 / x4. Ensures an EventSystem exists.
- Click -> sets `Time.timeScale = 1/2/4` and stores `SelectedMultiplier` (exposed public get).
- PAUSE-SAFE: never writes `Time.timeScale` every frame. `ApplySelected()` (Start/OnEnable) skips the
  write while `Time.timeScale == 0` so it does NOT fight a pause owned by end-screens / ESC. Defaults to
  x1 on every (re)load. Active button is highlighted green.
- Commit: 9d06753

### NEW: Assets/Scripts/Core/WinConditionManager.cs (+ .meta)
- Self-bootstrapping, gameplay-scene guarded (DayNightCycle.Instance). Single `Instance`.
- `targetDays` SerializeField = 365 (a future Scenario system can override via `SetTargetDays(int)`).
- `Update()` checks `DayNightCycle.Instance.DayNumber >= targetDays`; fires ONCE via a `fired` guard
  (reset in Awake for domain-reload-disabled safety).
- Exposes `public static event Action OnVictory` (mirrors the lose side `RaidEvent.OnCitadelDestroyed`).
- `TriggerVictory()` is public (test/Scenario can force a win). `TargetDays` is a public read getter.
- Commit: 3dac0fa

### NEW: Assets/Scripts/UI/VictoryScreen.cs (+ .meta)
- Same pattern as the project's Game Over screen (GameOverPanel): subscribe to a static event, freeze
  with `Time.timeScale = 0f`, two buttons that reset timeScale before loading a scene.
- Difference: FULLY self-bootstrapping. A lightweight `DontDestroyOnLoad` manager is created at runtime
  and subscribes to `WinConditionManager.OnVictory` in OnEnable / unsubscribes in OnDisable.
- On victory: ensures EventSystem; builds a DEDICATED Canvas (ScreenSpaceOverlay, sortingOrder 32000)
  + CanvasScaler + GraphicRaycaster; full-screen green-tinted dim Image (alpha 0.65); centered card;
  headline "WYGRALES!"; subtitle "Przetrwales {N} dni!"; null-safe multi-line stats (Przetrwane dni,
  Odparte najazdy = RaidConfig.RaidNumber, Populacja wolni/max, Wojownicy/Robotnicy,
  Drewno/Kamien/Zboze/Chleb - each section omitted if its manager is null); buttons
  "Powtorz rozgrywke" and "Wyjdz do menu".
- CRITICAL teardown: the overlay canvas is NOT DontDestroyOnLoad. Each button calls
  `Time.timeScale = 1f`, then `canvasRoot.SetActive(false)` THEN `Destroy(canvasRoot)`, THEN loads:
  Retry = `SceneManager.LoadScene(GetActiveScene().buildIndex)`; Exit = "MainMenu" if loadable else
  `SceneManager.LoadScene(0)`. Only the tiny manager persists (so it can show again after a retry).
- Display strings use full Polish diacritics (new file = UTF-8; the project's TMP font renders Polish).
- Commit: 04e85bb

### NEW: Assets/Scripts/UI/DayProgressHUD.cs (+ .meta)
- Self-bootstrapping, gameplay-scene guarded. Single `Instance`.
- DayNightDisplay already shows "Dzien {N}" inline in its countdown but NOT the target, so this HUD adds
  ONLY the X/target progress: a top-center TMP label "Dzien {DayNumber} / {target}".
- Reads target from `WinConditionManager.Instance.TargetDays` (falls back to 365 if absent). Rewrites the
  string only when the day or target changes (no per-frame churn). Non-interactive (no GraphicRaycaster).
- Display string uses Polish diacritics (new file = UTF-8).
- Commit: e50db9f

## How each piece bootstraps
All four new components use `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.
- GameSpeedController, WinConditionManager, DayProgressHUD: bootstrap ONLY if `DayNightCycle.Instance != null`
  (i.e. the gameplay scene), so none of them appear in MainMenu / ScenarioSelect.
- VictoryScreen: the manager bootstraps in every scene (it must survive scene loads to re-show after a
  retry), but it is harmless in menus - it only builds UI when `WinConditionManager.OnVictory` fires, and
  that event is only raised by WinConditionManager, which itself only exists in the gameplay scene.

## The OnVictory hook
`WinConditionManager` raises `public static event Action OnVictory` exactly once when
`DayNightCycle.DayNumber >= targetDays`. `VictoryScreen` subscribes to it in OnEnable and unsubscribes in
OnDisable (static-event discipline, mirroring how GameOverPanel handles
`RaidEvent.OnCitadelDestroyed`). This decouples the win detector from the win UI; a future Scenario system
can call `WinConditionManager.SetTargetDays(...)` or `TriggerVictory()` without touching the UI.

## Deviations from plan
Added one `.meta` file per new `.cs` script (standard MonoImporter meta with a fresh unique GUID,
verified non-colliding). Without a meta, Unity would auto-generate one on import, but committing them keeps
the worktree deterministic and matches the existing repo convention (every script has a committed .meta).
This is the only addition beyond the literal task list; no forbidden files were touched.

## UNITY STEPS FOR USER
NONE for the new code - everything is self-bootstrapping at runtime (no scene edits, no Inspector wiring).

ONE caveat on the timing change (Task 1): `DayNightCycle.dayDuration` / `nightDuration` are SerializeFields.
This change updates their CODE DEFAULTS to 150 / 30. If a DayNightCycle component already exists in
GameScene.unity, its INSPECTOR VALUES (serialized in the scene) OVERRIDE the code defaults. The agent is
not allowed to edit scenes, so if the in-scene component still shows the old 180 / 90 (or any other values),
the user must manually set Day Duration = 150 and Night Duration = 30 on the DayNightCycle component in
GameScene to get the intended timing. New/un-serialized instances will pick up 150 / 30 automatically.

## Self-Check: PASSED
- Assets/Scripts/Core/DayNightCycle.cs: FOUND (edited, 150/30)
- Assets/Scripts/Core/GameSpeedController.cs (+ .meta): FOUND
- Assets/Scripts/Core/WinConditionManager.cs (+ .meta): FOUND
- Assets/Scripts/UI/VictoryScreen.cs (+ .meta): FOUND
- Assets/Scripts/UI/DayProgressHUD.cs (+ .meta): FOUND
- Commits 584b870, 9d06753, 3dac0fa, 04e85bb, e50db9f: present
- Brace balance verified (19/19, 10/10, 35/35, 13/13); only allowed files touched; tree clean
