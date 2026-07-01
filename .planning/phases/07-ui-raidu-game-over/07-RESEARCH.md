# Phase 7: UI Raidu + Game Over — RESEARCH

**Created:** 2026-05-30
**Branch:** `feature/phase-07-plan`
**Scope:** Planning only. No game code in this milestone of work. Docs under `.planning/phases/07-ui-raidu-game-over/`.
**Primary spec:** `07-CONTEXT.md` (D-01..D-05). Requirements: CIT-03, CIT-04, UI-01..UI-05.
**Depends on:** Phase 5 (`RaidEvent`, Citadel `Health`, `RaidConfig.warningSeconds`, `UnitRegistry`, HP=0 hook) + Phase 6 (defender count in `UnitRegistry`).

---

## 0. Source audit — ALL signatures CONFIRMED from source

Every referenced file was read this session. There are **no remaining assumptions**. The relevant confirmed API surface:

| File | Confirmed surface relevant to Phase 7 |
|------|---------------------------------------|
| `UI/UnitHealthBar.cs` | `public static UnitHealthBar Create(IDamageable dmg, Transform followTransform, Vector3 offset, SpriteRenderer ownerRenderer)`. World-space, two `SpriteRenderer` quads, shared 1x1 sprite. Parents under `followTransform` (auto-destroyed with owner). Binds `IDamageable.OnHealthChanged`. **No hide/visibility logic — always visible once created.** |
| `Combat/Health.cs` | `class Health : MonoBehaviour, IDamageable`. `int CurrentHP`, `int MaxHP`, `event Action OnHealthChanged`, `void TakeDamage(int)`, `void Configure(int max)`. Default `maxHP=150`. **No death event — `TakeDamage` has no death handling** (comment: "Citadel HP=0 -> Game Over is Phase 7"). |
| `Combat/IDamageable.cs` | `int CurrentHP`, `int MaxHP`, `void TakeDamage(int)`, `event Action OnHealthChanged`. |
| `Units/UnitRegistry.cs` | **`static class`** (NOT a singleton instance). `static int EnemyCount`; `static IReadOnlyCollection<Enemy> Enemies`; `static IReadOnlyCollection<Unit> Defenders` (so defender count = `UnitRegistry.Defenders.Count`). `Register/Unregister` called from `Unit.OnEnable/OnDisable`. **No roster-changed event** — counters must poll. |
| `Units/Unit.cs` | `public static event Action<WorkerRole> OnUnitDied;` raised in `Die()` for **non-Enemy** units (Civilian/Warrior), carrying the role. `Warrior` overrides `DeathRole => WorkerRole.Warrior`. `Die()` also `Debug.Log($"{TypeName} zginął")`. |
| `Units/Warrior.cs` | `TypeName => "Wojownik"`; `DeathRole => WorkerRole.Warrior`. |
| `Events/RaidEvent.cs` | `class RaidEvent : BaseGameEvent` (plain C# class, NOT a MonoBehaviour). **`public static event Action OnCitadelDestroyed;`** — raised when Citadel `CurrentHP <= 0` during a raid (THE Game Over hook, CIT-04). Reads `RaidConfig.WarningSeconds` into a **private** `warningRemaining` (no public accessor / no warning event). |
| `Events/RaidConfig.cs` | `class RaidConfig : MonoBehaviour`, `static RaidConfig Instance`. `public float WarningSeconds => Mathf.Max(0f, warningSeconds)` (default 4). |
| `Events/GameEventSystem.cs` | `static GameEventSystem Instance`. `public event Action<BaseGameEvent> OnEventStarted;` and `OnEventEnded;` fire for ANY event; filter with `ev is RaidEvent`. **This is the canonical raid-start / raid-end signal.** |
| `Events/CitadelTarget.cs` | Not a scene component — a plain cached class built inside `RaidEvent`. Exposes `Health` + `Building`. **Cannot be used by Phase 7 UI to find the Citadel** (it's internal to the raid). UI must find the Citadel another way (see 2.1 / 2.5). |
| `UI/GameLog.cs` | `static GameLog Instance`; `public void AddLog(string)`. **Shows only the LATEST message** (`logText.text = message`, no history). Also mirrors `Debug.Log` (`Application.logMessageReceived`, `LogType.Log`). |
| `UI/DayNightDisplay.cs` | Pattern to mirror: `[SerializeField] TextMeshProUGUI ...`; reads a singleton in `Update()`; `Mathf.CeilToInt(...)` for the countdown; uses `$"... {n}s"`. Separate component, HUDController untouched. |
| `Core/SceneLoader.cs` | `class SceneLoader : MonoBehaviour` (instance, NOT singleton). `public void LoadScene(string)`, `public void LoadGameScene()` (hardcoded "GameScene"), `public void QuitGame()`. **No reload-current and no MainMenu helper.** |

### Three findings that change the plan

1. **No warning-phase signal exists (UI-01 BLOCKER).** `RaidEvent.warningRemaining` is private; there is no "warning started" event and no public remaining-time getter. `GameEventSystem.OnEventStarted` fires at the *very beginning* of the raid (which is also the start of the warning window, since `OnStart` runs before the warning counts down) — so it CAN serve as "warning started", BUT the UI cannot read the remaining warning time. **Resolution options in 2.3 / OQ-9.** Recommended: the warning component reads `RaidConfig.Instance.WarningSeconds` itself and runs its own countdown starting from `OnEventStarted` (the raid spawns its wave after the same number of seconds, so the two timers stay aligned without a new event). This needs NO change to Phase 5 code.

2. **The HP=0 hook is `RaidEvent.OnCitadelDestroyed` (static `Action`)** — exact name confirmed. `Health` itself has no death event, so `GameOverPanel` subscribes to `RaidEvent.OnCitadelDestroyed`, NOT to `Health`.

3. **Defender death = `Unit.OnUnitDied` (static `Action<WorkerRole>`)**, filtered to `WorkerRole.Warrior`. There is no per-`Health` death event and no `UnitRegistry` died-event; `Unit.OnUnitDied` is the correct central hook.

---

## 1. The 5 UI pieces and the CODE vs HUMAN split

| # | Piece | Req | Decision | CODE (new file, `Assets/Scripts/UI/`) | HUMAN (scene) |
|---|-------|-----|----------|----------------------------------------|---------------|
| 1 | Citadel HP bar (world-space) | CIT-03 | D-01 | `CitadelHealthBar` — calls `UnitHealthBar.Create(...)` over the Citadel + toggles visibility (raid OR HP<max) | Attach to Citadel GO; assign `Health`/`SpriteRenderer`/offset |
| 2 | Raid counters "Wrogowie: N \| Obrońcy: M" | UI-02 | D-02 | `RaidCounterDisplay` (mirrors `DayNightDisplay`); polls `UnitRegistry` | TMP text in HUD canvas + wire |
| 3 | Pre-raid warning "NADCIĄGA NAJAZD! Xs" | UI-01 | D-03 | `RaidWarningDisplay` — own countdown from `RaidConfig.WarningSeconds`, started on `OnEventStarted` | Big centered TMP + container + wire |
| 4 | GameLog raid entries | UI-04 | D-05 | `RaidLogReporter` — subscribes to `OnEventStarted/Ended`, `Unit.OnUnitDied`, Citadel `Health.OnHealthChanged` | Attach to a manager GO; assign Citadel `Health` |
| 5 | Game Over panel | CIT-04, UI-05 | D-04 | `GameOverPanel` — subscribes `RaidEvent.OnCitadelDestroyed`; 2 buttons via `SceneLoader` | Fullscreen Canvas panel + 2 Buttons + label + wire |

Glue (UI-03): every piece is a **separate component**; `HUDController.cs` (Win-1250) is never opened.

---

## 2. Piece-by-piece

### 2.1 Citadel HP bar — reuse `UnitHealthBar` (D-01 / CIT-03)

`UnitHealthBar.Create(citadelHealth, citadelTransform, offset, citadelRenderer)` builds the bar in code — no prefab/Canvas. Because the bar has **no hide logic**, a `CitadelHealthBar` binder is **mandatory**:
1. `Start`: create the bar, then `bar.gameObject.SetActive(false)`.
2. Visibility = `raidActive || citadelHealth.CurrentHP < citadelHealth.MaxHP`.
3. `raidActive` from `GameEventSystem.Instance.OnEventStarted/OnEventEnded` filtered `ev is RaidEvent`; HP<max via `citadelHealth.OnHealthChanged`.
4. SerializeFields: `Health citadelHealth; Transform citadelTransform; SpriteRenderer citadelRenderer; Vector3 offset = new(0,1f,0);` (attach to the Citadel GO and assign in Inspector — `CitadelTarget` is internal to the raid and cannot be reused to locate the Citadel from UI).
- Note: `UnitHealthBar.BarWidth = 0.8f` (~1 cell) may look small over a multi-cell Citadel — cosmetic only (graphics deferred).

### 2.2 Raid counters `RaidCounterDisplay` (D-02 / UI-02)

- Mirror `DayNightDisplay`: `[SerializeField] TextMeshProUGUI label; [SerializeField] GameObject root;`
- `label.text = $"Wrogowie: {UnitRegistry.EnemyCount} | Obrońcy: {UnitRegistry.Defenders.Count}";`
- Visible only during raid: toggle `root` on `OnEventStarted/Ended` (filter `RaidEvent`).
- **No roster event → poll in `Update()`** while visible (≤45 units; trivial). Build the string only while shown.
- OQ-3: counts all alive enemies in the registry (spawned + alive). `UnitRegistry` registers on `OnEnable`, so enemies count from spawn.

### 2.3 Pre-raid warning `RaidWarningDisplay` (D-03 / UI-01)

**Binding (given there is no warning event):** start the warning on `GameEventSystem.Instance.OnEventStarted` filtered `ev is RaidEvent`, then run a local countdown from `RaidConfig.Instance.WarningSeconds` (fallback 4 if null). The raid spawns its wave after that same number of seconds, so the displayed countdown and the actual spawn stay aligned with NO Phase 5 change.
- `[SerializeField] TextMeshProUGUI label; [SerializeField] GameObject root;`
- On raid start: show `root`, `remaining = RaidConfig.Instance ? WarningSeconds : 4f`.
- Each frame while showing: `remaining -= Time.deltaTime; label.text = $"NADCIĄGA NAJAZD! {Mathf.CeilToInt(remaining)}s";` hide `root` when `remaining <= 0` (= raid spawn moment) OR on `OnEventEnded`.
- Re-arms each raid (hide, don't disable).
- Diacritics safe (UTF-8 file).
- **Caveat (OQ-9):** if `warningSeconds == 0`, no warning shows (raid spawns instantly) — acceptable. If Phase 5's warning timing ever diverges from `WarningSeconds`, the display would drift; the clean long-term fix is a Phase-5 warning event, deferred. For Phase 7 the self-countdown is the agreed approach.

### 2.4 GameLog raid entries `RaidLogReporter` (D-05 / UI-04)

Emit via `Debug.Log(msg)` (GameLog mirrors it) or `GameLog.Instance.AddLog(msg)`. **GameLog shows only the latest line**, so the four entries overwrite each other (each flashes) — accepted (OQ-8).
- `[SerializeField, Range(0,1)] float threatThreshold = 0.5f;` `[SerializeField] Health citadelHealth;`
- Subscriptions:
  - `GameEventSystem.Instance.OnEventStarted` (filter `RaidEvent`) → `"Najazd rozpoczęty!"` + reset `warnedLow=false`.
  - `Unit.OnUnitDied` → if `role == WorkerRole.Warrior` → `"Wojownik zginął"`. (OQ-6: warriors only.)
  - `citadelHealth.OnHealthChanged` → if `(float)CurrentHP/MaxHP < threatThreshold && !warnedLow` → `"Cytadela zagrożona!"`, `warnedLow=true`.
  - `GameEventSystem.Instance.OnEventEnded` (filter `RaidEvent`) → if `citadelHealth.CurrentHP > 0` → `"Najazd odparty!"` (NOT on HP=0 end — that path is Game Over). Use the same once latch / check `CurrentHP>0`.
- Note: `Unit.Die()` already logs `"Wojownik zginął"` via `Debug.Log($"{TypeName} zginął")` → GameLog already shows this for free. The reporter's explicit `"Wojownik zginął"` would be redundant with the per-unit log; OQ-6b: either drop the reporter's defender-death line (rely on the existing `Die()` log) OR keep it for an exact-string match. Recommended: **rely on the existing `Die()` log** to avoid double emission; reporter handles only start / threat / repelled.

### 2.5 Game Over panel `GameOverPanel` (D-04 / CIT-04 + UI-05)

- Subscribe to **`RaidEvent.OnCitadelDestroyed`** (static `Action`) → `Show()`: `panelRoot.SetActive(true)`, `Time.timeScale = 0f` (OQ-5).
- `[SerializeField] GameObject panelRoot; [SerializeField] SceneLoader sceneLoader;` hidden in `Awake`.
- `public void OnClickRestart()` → `Time.timeScale = 1f;` then `sceneLoader.LoadGameScene()` (reloads "GameScene"). Reset timeScale FIRST or the reload starts frozen.
- `public void OnClickMenu()` → `Time.timeScale = 1f;` then `sceneLoader.LoadScene("MainMenu")` — **only if MainMenu exists + is in Build Settings (OQ-7).**
- Static-event subscription: subscribe in `OnEnable`, unsubscribe in `OnDisable` (mirror project discipline; static event → leak risk otherwise).

---

## 3. Shared raid-start / raid-end signal

Confirmed canonical source: **`GameEventSystem.Instance.OnEventStarted` / `OnEventEnded`** (`Action<BaseGameEvent>`), filter `ev is RaidEvent`. Pieces 2.1–2.4 all use it. No new event bus (out of scope). The only missing signal is a dedicated warning event (2.3 works around it).

---

## 4. Unity 6 / TMP / uGUI notes

- `UnitHealthBar` is SpriteRenderer world-space — pass the Citadel `SpriteRenderer` as `ownerRenderer` for correct sorting; no world-space Canvas.
- Counters + warning are TMP (`TextMeshProUGUI`) on the existing HUD Canvas (Screen Space - Overlay) as sibling objects with their own components — HUDController untouched. Warning is "big centered": anchor center, large font, high sort order.
- Game Over: dedicated fullscreen Canvas (high sort order), dim raycast-blocking background to swallow clicks.
- `Time.timeScale` reset is mandatory on BOTH Game Over buttons (uGUI works at timeScale 0).
- "GameScene" must be in Build Settings (it is the gameplay scene). "MainMenu" must be added if used (OQ-7).
- `Mathf.CeilToInt` for the countdown (matches `DayNightDisplay`).
- New .cs files UTF-8 → Polish diacritics safe; HUDController stays Win-1250 and untouched.
- Static events (`RaidEvent.OnCitadelDestroyed`, `Unit.OnUnitDied`): subscribe/unsubscribe symmetrically (OnEnable/OnDisable) to avoid leaks across scene reloads.

---

## 5. Requirement mapping

| Req | Covered by |
|-----|-----------|
| CIT-03 | 2.1 Citadel HP bar via `UnitHealthBar.Create` + mandatory visibility binder |
| CIT-04 | 2.5 Game Over on `RaidEvent.OnCitadelDestroyed` |
| UI-01 | 2.3 warning countdown (self-timed from `RaidConfig.WarningSeconds`) |
| UI-02 | 2.2 raid counters (DayNightDisplay pattern, polls `UnitRegistry`) |
| UI-03 | all — separate components; HUDController untouched |
| UI-04 | 2.4 GameLog entries (latest-only; reuse existing `Die()` log for defender deaths) |
| UI-05 | 2.5 Game Over buttons (restart reload + menu) |

---

## 6. Open questions (with recommended defaults)

- **OQ-1 — "Cytadela zagrożona!" threshold:** default **50%**, `[SerializeField, Range(0,1)] float threatThreshold = 0.5f;` on `RaidLogReporter`.
- **OQ-2 — Game Over form:** default **instant fullscreen, no animation**; dim raycast-blocking background.
- **OQ-3 — Counters count incoming enemies?** default **all alive enemies in `UnitRegistry`** (registered from spawn).
- **OQ-4 — Citadel HP bar visibility:** **binder mandatory** (UnitHealthBar has no hide); `raidActive || HP<max`.
- **OQ-5 — Time freeze on Game Over:** default **freeze (`Time.timeScale=0`)**, reset in both handlers.
- **OQ-6 — "Wojownik zginął" scope:** **warriors only** (filter `Unit.OnUnitDied` to `WorkerRole.Warrior`).
- **OQ-6b — Avoid double defender-death log:** `Unit.Die()` already logs `"<TypeName> zginął"` → GameLog shows it. Default: **reporter does NOT also emit a defender-death line** (rely on the existing log); reporter handles start / threat / repelled. If an exact `"Wojownik zginął"` string is required regardless of type, override in the reporter and accept the brief double-flash.
- **OQ-7 — Does a `MainMenu` scene exist / is it in Build Settings?** **MUST verify in T0.** `SceneLoader` only loads "GameScene"; no MainMenu method exists. If MainMenu is absent, the "Powrót do menu" button is dead — recommended: add a one-line human task to create a minimal MainMenu scene + register it, OR (interim) point the button at "GameScene" and flag for a future menu phase. Do not ship a dead button silently.
- **OQ-8 — GameLog latest-only:** **accepted** (each raid event flashes the latest line; history out of scope).
- **OQ-9 — No warning-phase event in Phase 5:** default **self-countdown** in `RaidWarningDisplay` from `RaidConfig.WarningSeconds`, started on `OnEventStarted`. Clean long-term fix (a `RaidEvent` warning event) is deferred; it would require editing Phase 5 code (out of this phase's scope).
