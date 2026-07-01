# Phase 08 — MANUAL CHECKLIST (HUMAN, Unity Editor)

CODE is done + committed on `feature/phase-08-exec`. These steps require the Unity Editor (create `.asset` files, wire the scene Inspector) — the agent cannot do them. After step 1 compiles, do steps 2-4, then run the play-test matrix (step 5).

> ⚠️ The agent did NOT compile (no Unity/dotnet in its environment). First action: open the project in Unity and confirm a clean compile (no console errors from `EnemyData`, `Enemy`, `EnemyAI`, `UnitSpawner`, `EnemyLabel`, `RaidConfig`, `RaidEvent`, `RaidScheduler`).

---

## 1. Create the 3 EnemyData assets (08-01 T7)
After `EnemyData.cs` compiles (so Unity has generated its script GUID), create a new folder `Assets/Scripts/Units/Data/` (mirrors `Buildings/Data/`) and via **Assets → Create → Citadel → Enemy Data** make 3 assets with EXACTLY these values:

| Asset file | enemyName | label | maxHP | damage | attackInterval | attackRange | isRanged | speed | color | shape |
|------------|-----------|-------|-------|--------|----------------|-------------|----------|-------|-------|-------|
| `Wilk.asset` | Wilk | wilk | 15 | 3 | 1.0 | 1 | ☐ false | 0.4 | RED | Triangle |
| `Lucznik.asset` | Łucznik | łucznik | 20 | 5 | 2.0 | 4 | ☑ **true** | 0.6 | RED | Diamond |
| `Miecznik.asset` | Miecznik | tank | 30 | 7 | 1.5 | 1 | ☐ false | 0.8 | RED | Hexagon |

- All `color` = pure red (255,0,0). Differentiation is **shape + label only** (D-03).
- `spriteOverride` = leave empty (uses the runtime shape sprite).
- Miecznik is **30/7** (user-adjusted), NOT REQUIREMENTS' 35/8. Change one field if the team prefers 35/8 — no code impact.

Acceptance: 3 `.asset` files exist; each shows the values above in the Inspector.

## 2. Populate RaidConfig (08-02 T6)
Select the GameObject holding the `RaidConfig` component (the event/HUD manager object; same one from 05-01). In the Inspector:

- **HP Budget:** `baseHpBudget = 60`, `perDayHpBudget = 20` (already defaults — keep).
- **dmg/min Budget:** `baseDmgPerMin = 600`, `perDayDmgPerMin = 150` (already defaults — keep; these are a SOFT guard-rail — do NOT lower below ~2× the strongest unit's dmg/min or raid #1 zeroes out).
- **fallbackType** = `Wilk.asset` (so a misconfigured mix still spawns wolves, never nothing).
- **mixSchedule** — set Size = 4, fill the 4 brackets (weights are relative, need not sum to 100):

| Element | fromRaidNumber | weights (type → weight) |
|---------|----------------|--------------------------|
| 0 | 1 | Wilk 100 |
| 1 | 3 | Wilk 60, Łucznik 30, Miecznik 10 |
| 2 | 5 | Wilk 40, Łucznik 35, Miecznik 25 |
| 3 | 7 | Wilk 25, Łucznik 40, Miecznik 35 |

Acceptance: raids 1-2 spawn only wolves; raids 3+ show mixed types skewing heavier over time.

## 3. Add the RaidScheduler (08-02 T6)
- Add the **`RaidScheduler`** component to the SAME GameObject as `RaidConfig` (or any persistent scene object; it self-finds `DayNightCycle` + `GameEventSystem`).
- Defaults are fine for testing: `graceDays = 3`, `firstInterval = 3`, `minInterval = 1`, `speedUpEveryNRaids = 2`. (Shorten `DayNightCycle.dayDuration`/`nightDuration` to ~10s to test auto-raid quickly.)
- Confirm the scene has a `DayNightCycle` and a `GameEventSystem` (both exist from earlier phases).

Acceptance: no `RaidScheduler: brak DayNightCycle / GameEventSystem` warning in the console at play.

## 4. (Optional) label renderer confirm (08-01 T6b)
Labels use legacy `TextMesh` (zero-dependency, no TMP prompt). On first play, confirm the words ("wilk"/"łucznik"/"tank") render white above each enemy with no pink-material / missing-font error. If you prefer crisper text, swap `EnemyLabel` to world-space TMP later (out of scope for Phase 8).

---

## 5. PLAY-TEST matrix
Shorten day/night durations first (DayNightCycle) so days pass quickly.

- [ ] **Mixed red shapes + labels:** trigger a raid (manual button works any time). Once weights diversify (raid 3+), the wave shows different SHAPES (triangle/diamond/hexagon), all RED, each with the correct word label floating above and following the unit.
- [ ] **Wolf faster / tank tankier:** a Wilk visibly crosses cells faster than a Miecznik; the Miecznik survives more hits (HP 30 vs 15). Łucznik moves at medium speed.
- [ ] **Stats from data:** at runtime, inspect a spawned enemy — Wilk maxHP 15/dmg 3; Miecznik maxHP 30/dmg 7; its `EnemyAI` shows attackRange 4 / isRanged ✔ for a Łucznik (Phase 8 only STORES these — archers still melee; ranged shot = Phase 9).
- [ ] **Budget grows with days:** later-day raids spawn more / heavier enemies (HP budget = 60 + 20/day). Console logs `budżet HP = X, dmg/min ≤ Y`.
- [ ] **dmg/min guard-rail:** never produces an empty raid on day 1 (HP budget is the binding limit, not dmg/min).
- [ ] **Auto-raid after grace:** starting from day 1 with no manual input, the FIRST auto-raid fires around DayNumber 4 (grace 3), then at shrinking intervals (~days 7, 9, 11, then every day). Console logs `auto-raid #N w Dniu D; następny ~Dzień ...`.
- [ ] **Manual still works:** the "Wywołaj najazd" button starts a raid even during grace; never produces two simultaneous raids with the scheduler.
- [ ] **EVT-06 lock / defer:** start a Susza, then let an auto-raid day arrive — the raid DEFERS to the next day (console: `inne zdarzenie aktywne, auto-raid odłożony ...`), no double-event, no crash. Manual raid during Susza is blocked + logged (`Zdarzenie już aktywne!`).
- [ ] **Phase 5 intact:** warriors still deploy from Koszary at raid start and return at raid end (05-02); Koszary rally flag still clears at raid end (05-03); raid still ends on kill-all and on Citadel destroyed.

---

## Files the agent created/modified (reference)
**Created (code):** `Assets/Scripts/Units/EnemyData.cs`, `Assets/Scripts/Units/EnemyLabel.cs`, `Assets/Scripts/Events/RaidScheduler.cs` (+ their `.meta`).
**Modified (code):** `Assets/Scripts/Units/Unit.cs`, `Enemy.cs`, `EnemyAI.cs`, `UnitSpawner.cs`; `Assets/Scripts/Events/RaidConfig.cs`, `RaidEvent.cs`.
**HUMAN creates:** `Assets/Scripts/Units/Data/Wilk.asset`, `Lucznik.asset`, `Miecznik.asset` (+ `.meta` auto-generated by Unity).
**HUMAN wires (scene Inspector — agent does NOT touch `.unity`):** RaidConfig.mixSchedule + fallbackType, RaidScheduler component.
