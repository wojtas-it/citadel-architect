# Phase 7 — Plan 07-01: UI Raidu + Game Over

**Created:** 2026-05-30
**Branch:** `feature/phase-07-plan`
**Companion:** `07-RESEARCH.md` (all signatures CONFIRMED from source)
**Spec:** `07-CONTEXT.md` (D-01..D-05)
**Requirements:** CIT-03, CIT-04, UI-01, UI-02, UI-03, UI-04, UI-05
**Depends on:** Phase 5 (`RaidEvent.OnCitadelDestroyed`, Citadel `Health`, `RaidConfig.WarningSeconds`, `UnitRegistry`, `GameEventSystem.OnEventStarted/Ended`, `Unit.OnUnitDied`), Phase 6 (defenders in `UnitRegistry.Defenders`)
**Out of scope:** raid/combat logic (P5), civilian behavior (P6), enemy types (P8), Game Over score (P13), panel animations + scrolling log history + a dedicated warning event (v2/Phase 5 follow-up)

---

## Conventions

- **CODE** = C# MonoBehaviour authored under `Assets/Scripts/UI/` (UTF-8). Each new file is a **separate component**; `HUDController.cs` (Win-1250) is never opened/edited.
- **HUMAN** = manual scene authoring in `GameScene.unity` (GameObjects/Canvas/Text/Buttons, attach components, assign SerializeFields, wire Button `onClick`). The agent cannot author the Unity scene.
- Reuse: `UnitHealthBar.Create(...)`, `GameLog`, `SceneLoader`, `DayNightDisplay` (pattern).

### Confirmed hooks (07-RESEARCH section 0) — use these exact names
- Raid start/end: `GameEventSystem.Instance.OnEventStarted` / `OnEventEnded` (`Action<BaseGameEvent>`), filter `ev is RaidEvent`.
- Citadel destroyed (Game Over): `RaidEvent.OnCitadelDestroyed` (static `Action`).
- Defender death: `Unit.OnUnitDied` (static `Action<WorkerRole>`), filter `WorkerRole.Warrior`.
- Warning seconds: `RaidConfig.Instance.WarningSeconds` (no warning event exists — self-countdown).
- Counts: `UnitRegistry.EnemyCount`, `UnitRegistry.Defenders.Count` (static class, no change event → poll).
- HP bar: `UnitHealthBar.Create(IDamageable, Transform, Vector3, SpriteRenderer)` (no hide logic).
- Citadel HP: `Health` (`CurrentHP`, `MaxHP`, `OnHealthChanged`); no death event on `Health`.
- Scene loads: `SceneLoader.LoadGameScene()` ("GameScene"), `SceneLoader.LoadScene("MainMenu")`.
- Log: `GameLog.Instance.AddLog(string)` or `Debug.Log(...)` (mirrored); latest-only display.

---

## T0 — Pre-flight checks (CODE, blocking, ~5 min)

Signatures are already confirmed; T0 is now only the two things that need the live project:
- [ ] **Build Settings:** confirm "GameScene" is registered; confirm whether a **MainMenu** scene exists + is registered (OQ-7). Decide the menu-button target before T5.
- [ ] Confirm the Citadel GameObject has a `Health` component and a `SpriteRenderer` to wire into T1 (RaidEvent finds the Citadel by `buildingName == "Cytadela"`; the same GO carries `Health`).

---

## T1 — Citadel HP bar (world-space) — CIT-03 / D-01

### T1a (CODE) — `CitadelHealthBar.cs` (MANDATORY binder)
`UnitHealthBar` is always-visible once created, so the binder owns visibility.
- `Start`: `var bar = UnitHealthBar.Create(citadelHealth, citadelTransform, offset, citadelRenderer);` then `bar.gameObject.SetActive(false)`.
- Visibility = `raidActive || citadelHealth.CurrentHP < citadelHealth.MaxHP`; apply on raid-state change and on `citadelHealth.OnHealthChanged`.
- `raidActive`: set true on `OnEventStarted` (filter `RaidEvent`), false on `OnEventEnded`.
- `[SerializeField] Health citadelHealth; [SerializeField] Transform citadelTransform; [SerializeField] SpriteRenderer citadelRenderer; [SerializeField] Vector3 offset = new(0,1f,0);`
- Subscribe in `OnEnable`, unsubscribe in `OnDestroy`/`OnDisable`.

### T1b (HUMAN)
- Attach `CitadelHealthBar` to the Citadel GameObject; assign Health / Transform / SpriteRenderer / offset. No prefab/Canvas (bar is built in code).

**Acceptance (CIT-03 / D-01):**
- [ ] Full HP, no raid → bar hidden.
- [ ] During a raid → bar visible even at full HP.
- [ ] HP < max → bar visible (in or out of raid); fill tracks HP live.
- [ ] Bar floats over the Citadel, renders above its sprite.

---

## T2 — Raid counters `RaidCounterDisplay.cs` — UI-02 / D-02

### T2a (CODE)
- Mirror `DayNightDisplay`: `[SerializeField] TextMeshProUGUI label; [SerializeField] GameObject root;`
- Toggle `root` on `OnEventStarted/Ended` (filter `RaidEvent`).
- While visible, in `Update()`: `label.text = $"Wrogowie: {UnitRegistry.EnemyCount} | Obrońcy: {UnitRegistry.Defenders.Count}";` (real diacritics, UTF-8). Poll because `UnitRegistry` has no change event.

### T2b (HUMAN)
- Add a TMP text to the HUD canvas (sibling, NOT inside HUDController's objects). Attach `RaidCounterDisplay`; assign `label` + `root`.

**Acceptance (UI-02 / D-02):**
- [ ] Hidden outside raids; appears at raid start.
- [ ] Shows `Wrogowie: N | Obrońcy: M`; both numbers update live as units die.
- [ ] `HUDController.cs` not modified (UI-03).

---

## T3 — Pre-raid warning `RaidWarningDisplay.cs` — UI-01 / D-03

(No warning event in Phase 5 — self-countdown; see 07-RESEARCH 2.3 / OQ-9.)

### T3a (CODE)
- `[SerializeField] TextMeshProUGUI label; [SerializeField] GameObject root;`
- On `OnEventStarted` (filter `RaidEvent`): show `root`; `remaining = RaidConfig.Instance != null ? RaidConfig.Instance.WarningSeconds : 4f;` (if `remaining <= 0`, keep hidden — instant raid).
- Each frame while showing: `remaining -= Time.deltaTime; label.text = $"NADCIĄGA NAJAZD! {Mathf.CeilToInt(remaining)}s";` hide `root` when `remaining <= 0` OR on `OnEventEnded`.
- Re-arm each raid (hide, don't disable).

### T3b (HUMAN)
- Big **centered** TMP (anchor center, large font, high sort order) wrapped in a `root` container on the HUD canvas. Attach `RaidWarningDisplay`; assign `label` + `root`.

**Acceptance (UI-01 / D-03):**
- [ ] At raid start the centered text shows `NADCIĄGA NAJAZD! Xs`, X = `RaidConfig.WarningSeconds`.
- [ ] Countdown decrements to `1s`.
- [ ] Disappears at raid spawn (remaining→0) / raid end.
- [ ] Shows again on the next raid.

---

## T4 — GameLog raid entries `RaidLogReporter.cs` — UI-04 / D-05

### T4a (CODE)
- `[SerializeField, Range(0,1)] float threatThreshold = 0.5f;` (OQ-1) `[SerializeField] Health citadelHealth;`
- Subscriptions (symmetric OnEnable/OnDisable):
  - `OnEventStarted` (filter `RaidEvent`) → emit `"Najazd rozpoczęty!"` + `warnedLow = false`.
  - `citadelHealth.OnHealthChanged` → if `(float)CurrentHP/MaxHP < threatThreshold && !warnedLow` → emit `"Cytadela zagrożona!"`, `warnedLow = true`.
  - `OnEventEnded` (filter `RaidEvent`) → if `citadelHealth.CurrentHP > 0` → emit `"Najazd odparty!"` (NOT on HP=0 end).
- Defender death: **do NOT re-emit** — `Unit.Die()` already logs `"<TypeName> zginął"` (e.g. "Wojownik zginął") which GameLog shows (OQ-6b). If an exact-string requirement forces it, subscribe to `Unit.OnUnitDied`, filter `WorkerRole.Warrior`, emit `"Wojownik zginął"` and accept a brief double-flash.
- Emit via `Debug.Log(msg)` (GameLog mirrors) or `GameLog.Instance.AddLog(msg)`. GameLog is latest-only (OQ-8).

### T4b (HUMAN)
- Attach `RaidLogReporter` to a manager/HUD GameObject; assign `citadelHealth`. No new visual authoring.

**Acceptance (UI-04 / D-05):**
- [ ] `"Najazd rozpoczęty!"` once at raid start.
- [ ] A defender (warrior) death produces "Wojownik zginął" in the log (via existing `Die()` log, or the reporter if enabled).
- [ ] `"Cytadela zagrożona!"` once when HP first < threshold; resets next raid.
- [ ] `"Najazd odparty!"` at raid end only when the Citadel survives.

---

## T5 — Game Over panel `GameOverPanel.cs` — CIT-04 / UI-05 / D-04

### T5a (CODE)
- `[SerializeField] GameObject panelRoot; [SerializeField] SceneLoader sceneLoader;`
- `Awake`: `panelRoot.SetActive(false)`.
- Subscribe to `RaidEvent.OnCitadelDestroyed` (static `Action`) in `OnEnable`; unsubscribe in `OnDisable`. Handler `Show()`: `panelRoot.SetActive(true)`, `Time.timeScale = 0f` (OQ-5).
- `public void OnClickRestart()` → `Time.timeScale = 1f;` then `sceneLoader.LoadGameScene()`.
- `public void OnClickMenu()` → `Time.timeScale = 1f;` then `sceneLoader.LoadScene("MainMenu")` (or OQ-7 fallback).

### T5b (HUMAN)
- Fullscreen Game Over Canvas/panel above everything: dim raycast-blocking background, label ("Cytadela upadła" / "Koniec gry"), two Buttons "Restart scenariusza" + "Powrót do menu".
- Attach `GameOverPanel`; assign `panelRoot` + `sceneLoader`. Wire Button `onClick` → `OnClickRestart` / `OnClickMenu`.
- Confirm "GameScene" + (if used) "MainMenu" in Build Settings (T0/OQ-7).

**Acceptance (CIT-04 / UI-05 / D-04):**
- [ ] Citadel HP=0 during a raid → panel appears, game freezes.
- [ ] "Restart scenariusza" reloads GameScene and play resumes (timeScale reset).
- [ ] "Powrót do menu" loads MainMenu (or agreed OQ-7 fallback).
- [ ] Panel blocks clicks to gameplay behind it.

---

## T6 — Integration test (HUMAN, matches 07-CONTEXT test)

- [ ] Raid start → centered `NADCIĄGA NAJAZD! Xs` counts down, disappears at spawn (T3).
- [ ] During raid → Citadel HP bar visible + decreasing (T1); `Wrogowie/Obrońcy` live (T2).
- [ ] GameLog flashes start / defender death / "Cytadela zagrożona!" at <50% / "Najazd odparty!" if survived (T4).
- [ ] Citadel HP→0 → Game Over panel; both buttons work (T5).
- [ ] `HUDController.cs` unchanged in git diff (UI-03).

---

## CODE vs HUMAN summary

| Task | CODE (new file, `Assets/Scripts/UI/`) | HUMAN (scene / settings) |
|------|----------------------------------------|--------------------------|
| T0 | — | Build Settings + Citadel components check |
| T1 | `CitadelHealthBar.cs` (mandatory binder) | attach to Citadel + assign refs |
| T2 | `RaidCounterDisplay.cs` | TMP counter + wire |
| T3 | `RaidWarningDisplay.cs` | big centered TMP + container + wire |
| T4 | `RaidLogReporter.cs` | attach to manager GO + assign Health |
| T5 | `GameOverPanel.cs` | fullscreen Canvas panel + 2 Buttons + label + wire onClick + assign SceneLoader |
| T6 | — | full playtest |

New CODE files: **5** small MonoBehaviours, all separate components, none touching `HUDController.cs`.

---

## Dependencies & ordering

- **T0 first** (resolves OQ-7 / scene refs).
- T1–T5 independent of each other after T0 (parallelizable); they share only the read-only `GameEventSystem.OnEventStarted/Ended` signal.
- T6 last.
- **External deps already present (Phase 5/6, all confirmed):** `GameEventSystem.OnEventStarted/Ended`, `RaidEvent.OnCitadelDestroyed`, `RaidConfig.WarningSeconds`, `UnitRegistry.EnemyCount`/`Defenders`, `Unit.OnUnitDied`, Citadel `Health` + `OnHealthChanged`.
- **Hard external risks:**
  - MainMenu scene may not exist (OQ-7) — resolve in T0; do not ship a dead button.
  - No Phase-5 warning event (OQ-9) — handled via self-countdown; drift only if Phase 5 warning timing diverges from `WarningSeconds` (not the case today).

---

## Open questions (defaults chosen — see 07-RESEARCH section 6)

- OQ-1 threat threshold = **50%** (SerializeField).
- OQ-2 Game Over = **instant fullscreen, no animation**.
- OQ-3 counters = **all alive enemies in UnitRegistry**.
- OQ-4 HP bar visibility = **binder mandatory: raidActive || HP<max**.
- OQ-5 Game Over = **freeze timeScale, reset on both buttons**.
- OQ-6 "Wojownik zginął" = **warriors only**; OQ-6b **rely on existing `Die()` log** to avoid double emission.
- OQ-7 MainMenu scene = **verify/decide in T0** (no SceneLoader helper exists).
- OQ-8 GameLog latest-only = **accepted**.
- OQ-9 no warning event = **self-countdown from `RaidConfig.WarningSeconds`**.
