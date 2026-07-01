# Phase 7 — Plan 07-01 SUMMARY: UI Raidu + Game Over

**Branch:** `feature/phase-07-exec`
**Base:** master (4.2 + Phase 5 + 6 + 8 + 9 + 10 + 12 merged) — verified before editing.
**Scope:** Additive UI components for the raid loop (CIT-03, CIT-04, UI-01..UI-05). No scene/.unity edits, no `HUDController.cs` edits, no Phase 5/other-phase code edits.

---

## What was built (CODE — all DONE)

5 new SEPARATE MonoBehaviours under `Assets/Scripts/UI/` (UTF-8, Polish diacritics safe). None opens `HUDController.cs` (Windows-1250). Each is null-safe; the human wires scene refs.

| File | Req / Task | Role |
|------|-----------|------|
| `Assets/Scripts/UI/CitadelHealthBar.cs` | CIT-03 / T1 | Visibility binder over the Citadel: `UnitHealthBar.Create(citadelHealth, transform, offset, renderer)` once, then shows the bar when `raidActive || HP<max`, hides otherwise. |
| `Assets/Scripts/UI/RaidCounterDisplay.cs` | UI-02 / T2 | TMP "Wrogowie: N \| Obrońcy: M" (polls `UnitRegistry.EnemyCount` / `Defenders.Count`); root toggled on/off with the raid. |
| `Assets/Scripts/UI/RaidWarningDisplay.cs` | UI-01 / T3 | Big centered "NADCIĄGA NAJAZD! Xs" self-countdown from `RaidConfig.WarningSeconds` (fallback 4s); hides at remaining→0 (spawn) or raid end; re-arms each raid. |
| `Assets/Scripts/UI/RaidLogReporter.cs` | UI-04 / T4 | GameLog "Najazd rozpoczęty!", "Cytadela zagrożona!" (<50%, tunable), "Najazd odparty!" (survive only). Does NOT re-log warrior death (relies on `Unit.Die()`'s "Wojownik zginął"); optional toggle to re-emit. |
| `Assets/Scripts/UI/GameOverPanel.cs` | CIT-04 / UI-05 / T5 | Subscribes `RaidEvent.OnCitadelDestroyed` → fullscreen panel + `Time.timeScale=0`. `OnClickRestart()` reloads GameScene; `OnClickMenu()` graceful (see OQ-7). |

Each `.cs` ships with a matching `.cs.meta` (fresh GUID) so Unity imports them cleanly.

---

## Key decisions / deviations

- **EVENT FILTERING (critical correction vs the plan body):** `GameEventSystem.OnEventStarted` / `OnEventEnded` are **parameterless `Action`** (verified in source — they fire for ANY event). The plan's prose said to "filter `ev is RaidEvent`", which is impossible with a parameterless event. All components instead filter by re-querying **`GameEventSystem.Instance.IsActive<RaidEvent>()`** on each start/end callback (and `GetActive<RaidEvent>()` is available if needed). This matches the executor brief's explicit caveat.
- **MainMenu (OQ-7) — EXISTS:** `Assets/Scenes/MainMenu.unity` is present and **enabled in Build Settings** (verified in `ProjectSettings/EditorBuildSettings.asset`; build list = MainMenu, ScenarioSelect, GameScene). So `GameOverPanel.menuSceneName` **defaults to "MainMenu"** and "Powrót do menu" loads the real menu. The button is still **graceful**: it verifies the scene is loadable via `SceneUtility.GetBuildIndexByScenePath` / `Application.CanStreamedLevelBeLoaded` before loading and (default `menuFallbackReloadsGame=true`) reloads GameScene with a clear log if the scene is ever missing/renamed — never dead, never a missing-scene crash. NOTE: `SceneLoader.LoadGameScene()` hardcodes "GameScene", so Restart reloads the gameplay scene directly (not GameScene via name lookup).
- **Warrior death log (OQ-6 / OQ-6b):** rely on the existing `Unit.Die()` → `Debug.Log("Wojownik zginął")` (mirrored by GameLog). `RaidLogReporter` does NOT re-emit by default (no double-flash). Optional `alsoLogWarriorDeath` SerializeField re-enables an explicit emit if an exact-string requirement ever forces it.
- **Threat threshold (OQ-1):** `RaidLogReporter.threatThreshold = 0.5f` SerializeField, `[Range(0,1)]`.
- **HP bar visibility (OQ-4):** binder mandatory (UnitHealthBar has no hide); `raidActive || HP<max`, applied on raid start/end AND `Health.OnHealthChanged`.
- **Game Over freeze (OQ-5):** `Time.timeScale=0` on show; reset to 1 in BOTH buttons BEFORE loading (else the reload starts frozen).
- **GameLog latest-only (OQ-8):** accepted — each entry flashes the latest line.
- **No warning event (OQ-9):** self-countdown from `RaidConfig.WarningSeconds`, started on the raid-start signal (no Phase 5 change).
- Static-event discipline: `RaidEvent.OnCitadelDestroyed` and (optional) `Unit.OnUnitDied` subscribed in `OnEnable`, unsubscribed in `OnDisable`.

---

## Confirmations

- **Base verified before editing** (read from source in the worktree): `UnitHealthBar.Create(IDamageable, Transform, Vector3, SpriteRenderer)`; `Health.CurrentHP/MaxHP/OnHealthChanged`; `UnitRegistry.EnemyCount` + `Defenders` (static); `RaidEvent.OnCitadelDestroyed` (static `Action`, exact name); `RaidConfig.Instance.WarningSeconds`; `GameEventSystem.OnEventStarted/OnEventEnded` (parameterless) + `IsActive<T>()/GetActive<T>()`; `GameLog.Instance.AddLog`; `SceneLoader.LoadScene/LoadGameScene`; `Unit.OnUnitDied` (static `Action<WorkerRole>`); `WorkerRole.Warrior`.
- **`HUDController.cs` untouched** — all 5 pieces are separate components (UI-03).

---

## CODE done vs HUMAN (scene authoring) — this phase is UI-heavy, so HUMAN is large

**CODE (DONE):** all 5 components + meta files.

**HUMAN (scene authoring in `GameScene.unity`):** see `07-MANUAL-CHECKLIST.md`. Summary:
- T1: attach `CitadelHealthBar` to the Citadel GO; assign Health / Transform / SpriteRenderer / offset.
- T2: add a TMP counter (sibling of HUD, not inside HUDController objects) in a `root`; attach `RaidCounterDisplay`; assign label + root.
- T3: add a big centered TMP in a `root` (high sort order); attach `RaidWarningDisplay`; assign label + root.
- T4: attach `RaidLogReporter` to a manager/HUD GO; assign `citadelHealth`.
- T5: build a fullscreen Game Over Canvas (dim raycast-blocking bg + label + 2 Buttons); attach `GameOverPanel`; assign `panelRoot` + `sceneLoader`; wire Button onClick → `OnClickRestart` / `OnClickMenu`. `menuSceneName` already defaults to "MainMenu".
- Build Settings: "GameScene" + "MainMenu" + "ScenarioSelect" are already registered (verified) — no change needed.

---

## Play-test (HUMAN, T6)

- Raid start → centered "NADCIĄGA NAJAZD! Xs" counts down, disappears at spawn.
- During raid → Citadel HP bar visible + draining; "Wrogowie/Obrońcy" live.
- GameLog flashes: start / warrior death ("Wojownik zginął" from Die()) / "Cytadela zagrożona!" at <50% / "Najazd odparty!" if survived.
- Citadel HP→0 → Game Over panel; game freezes; "Restart scenariusza" reloads + resumes; "Powrót do menu" loads menu or graceful fallback.
- `git diff` shows `HUDController.cs` unchanged (UI-03).
