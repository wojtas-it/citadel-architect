# Phase 08 — Enemy Types (EnemyData SO) + Auto-raid + Budget — SUMMARY

**Branch:** `feature/phase-08-exec` (base = master @ `10b0791`, has 4.2 + ALL of Phase 5: 05-01/02/03).
**Status:** CODE complete (08-01 + 08-02). HUMAN steps (3 `.asset` files + scene wiring) + play-test remain — see `08-MANUAL-CHECKLIST.md`.

## What shipped (CODE)

### 08-01 — EnemyData SO + runtime stats + per-type visuals
- **`EnemyData` ScriptableObject** (`Assets/Scripts/Units/EnemyData.cs`, new) — `CreateAssetMenu("Citadel/Enemy Data")` (matches BuildingData's root). Fields: `enemyName`, `label`, `maxHP`, `damage`, `attackInterval`, `attackRange`, `isRanged`, `speed` (sec/cell, lower=faster), `color`, `shape`, `spriteOverride`; computed `DamagePerMinute`. Stores **maxHP only** (runtime HP lives on the Unit). New `enum EnemyShape {Square,Triangle,Diamond,Hexagon,Circle}`.
- **`Unit.SetSecondsPerCell(float)`** + **`Unit.RefreshHealth()`** (`Unit.cs`) — protected helpers so `Enemy.Configure` can set data-driven speed and refresh the HP bar after changing maxHP. No movement/combat logic change.
- **`Enemy.Configure(EnemyData)`** (`Enemy.cs`) — single injection point: sets Unit stats (HP/dmg/atk) + `SetSecondsPerCell` + `GetComponent<EnemyAI>()?.ApplyData` + `RefreshHealth`. `Awake` applies `data` if assigned in inspector, else keeps the hardcoded HP20/dmg8 fallbacks (no NRE). `UnitColor`/`TypeName` read from `data` when present.
- **`EnemyAI`** (`EnemyAI.cs`) — stores `attackRange`/`isRanged` from `ApplyData(EnemyData)` + read-only getters. **March/Hunt state machine + Citadel-attack timer UNCHANGED** (ranged behavior = Phase 9; Phase 8 only stores the data).
- **`UnitSpawner`** (`UnitSpawner.cs`) — `MakeShapeSprite(shape,color)` runtime procedural sprite (point-in-triangle/diamond/hexagon/circle; square = full fill), cached per `(shape,color)`; `ApplyEnemyVisual(Enemy,EnemyData)` swaps the sprite (or `spriteOverride`) + tints + attaches a label.
- **`EnemyLabel`** (`Assets/Scripts/Units/EnemyLabel.cs`, new) — world-space `TextMesh` label following the enemy (mirrors `UnitHealthBar` follow + sort pattern; text set once; dies with the enemy). Zero package dependency (no TMP prompt).

### 08-02 — Raid type-mix + dual budget + auto-trigger
- **`RaidConfig`** (`RaidConfig.cs`) — added `TypeWeight`/`RaidMix` `[Serializable]` classes + `mixSchedule[]` + `fallbackType`; `PickType(raidNumber)` (highest bracket `fromRaidNumber<=n` then cumulative-weight roulette, null-safe → `fallbackType`). Dual-budget curves: `baseDmgPerMin=600`/`perDayDmgPerMin=150` (replaces the reserved `dmgPerMinBudget`), `HpBudgetForDay(d)` + `DmgPerMinBudgetForDay(d)`. Persistent `raidNumber` + `NextRaidNumber()` (++), reset in `Awake` (domain-reload safe; lives on the persistent MonoBehaviour).
- **`RaidEvent`** (`RaidEvent.cs`) — `OnStart` now reads `raidNumber = RaidConfig.NextRaidNumber()` (fallback 1), `hpBudget` via `HpBudgetForDay`, `dmgPerMinCap` via `DmgPerMinBudgetForDay`. `SpawnWave` rewritten: removed the single `ENEMY_HP` const; weighted `PickType` loop bounded by **HP budget (primary) + dmg/min soft guard-rail** (0=off), re-roll up to 4× on a too-expensive type; per spawn `AddComponent<EnemyAI>` → `ai.Configure` (unchanged) → `e.Configure(type)` → `UnitSpawner.ApplyEnemyVisual`. **DeployDefenders/ReturnDefenders (05-02) + FlagPlacement.ClearAll (05-03) + end-conditions left intact.**
- **`RaidScheduler`** (`Assets/Scripts/Events/RaidScheduler.cs`, new) — subscribes `DayNightCycle.OnPhaseChanged`, flip-to-`Day` = new day; grace 3 days, interval 3→2→1 (−1 every 2 auto-raids, floor 1); EVT-06 contention → defer one day; `StartEvent<RaidEvent>()`; late-binds subscription if DayNightCycle initializes after it; symmetric unsubscribe.
- **Manual button (T5)** — `RaidButtonHandler` unchanged; coexists (EVT-06 already blocks during another event).

## How Phase 5 additions were kept intact
`RaidEvent.OnStart` still calls `DeployDefenders()`; `OnEnd` still calls `ReturnDefenders()` then `FlagPlacement.Instance?.ClearAll()` (05-02/05-03 untouched). Only the budget computation + `SpawnWave` loop were rewritten; the deploy/return/flag-cleanup code paths and the kill-all / Citadel-destroyed end conditions are byte-identical to base. Verified by grep (`ENEMY_HP` fully removed; DeployDefenders/ReturnDefenders/FlagPlacement.ClearAll still present).

## Key decisions / deviations
- **Label renderer = `TextMesh`** (zero-dependency default per RESEARCH §7 / plan T6b). Swap to world-space TMP later if crisper text wanted.
- **`EnemyLabel` in its own file** (not nested in UnitSpawner) — a MonoBehaviour added at runtime is fine in any file, but a dedicated file matches the `UnitHealthBar` convention and avoids any Unity class/file friction.
- **dmg/min accounted via `Mathf.CeilToInt(DamagePerMinute)`** (int cap vs float per-type) — conservative; never under-counts.
- **`fallbackType` + anonymous fallback**: if no RaidConfig at all, SpawnWave still spawns generic enemies (HP=20) so a misconfigured scene is never empty; if RaidConfig exists but `mixSchedule` empty, `PickType` returns `fallbackType`.
- **Miecznik stats 30/7** (user-adjusted, per CONTEXT/brief) — NOT REQUIREMENTS' 35/8. Pure `.asset` value; no code impact if the team changes it.
- **`.meta` GUIDs** generated fresh for the 3 new scripts (EnemyData, EnemyLabel, RaidScheduler) in the project's minimal 2-line format. The 3 `.asset` files are HUMAN (GUID-referenced; can't be hand-authored before Unity imports `EnemyData.cs`).

## CODE done vs HUMAN
- **CODE (done):** all `.cs` for 08-01 + 08-02 + their `.meta`.
- **HUMAN (Editor):** create the 3 `EnemyData` `.asset` files (Wilk/Łucznik/Miecznik), populate `RaidConfig.mixSchedule` + `fallbackType` + budget fields, add a `RaidScheduler` component to the scene. Then play-test. Full steps + exact values in `08-MANUAL-CHECKLIST.md`.

## Ordered commits (branch `feature/phase-08-exec`)
1. `fdeebae` feat(08): EnemyData ScriptableObject + EnemyShape enum (08-01 T1)
2. `5dcb79f` feat(08): Unit.SetSecondsPerCell + RefreshHealth dla data-driven (08-01 T2)
3. `42b8809` feat(08): Enemy/EnemyAI czytaja EnemyData + UnitSpawner ksztalty/etykiety (08-01 T3-T6)
4. `f05aae7` feat(08): RaidConfig mix-schedule + PickType + dual-budget + raid counter (08-02 T1/T2)
5. `de965ab` feat(08): RaidEvent weighted dual-budget spawn + raidNumber (08-02 T3)
6. `4d286c1` feat(08): RaidScheduler auto-trigger z eskalacja + EVT-06 defer (08-02 T4)
7. `d547799` docs(08): SUMMARY + MANUAL-CHECKLIST

(Commit 3 includes EnemyAI.cs T4 fields/ApplyData. Hashes shift if the branch is later rebased.)

## Verification note
No Unity/dotnet compile run in this environment (grep-verified only). The plans' acceptance items are NOT marked verified — see the play-test matrix in `08-MANUAL-CHECKLIST.md`.

## Files
**Created:** `Assets/Scripts/Units/EnemyData.cs` (+`.meta`), `Assets/Scripts/Units/EnemyLabel.cs` (+`.meta`), `Assets/Scripts/Events/RaidScheduler.cs` (+`.meta`).
**Modified:** `Assets/Scripts/Units/Unit.cs`, `Assets/Scripts/Units/Enemy.cs`, `Assets/Scripts/Units/EnemyAI.cs`, `Assets/Scripts/Units/UnitSpawner.cs`, `Assets/Scripts/Events/RaidConfig.cs`, `Assets/Scripts/Events/RaidEvent.cs`.
**HUMAN to create (Editor):** `Assets/Scripts/Units/Data/Wilk.asset`, `.../Lucznik.asset`, `.../Miecznik.asset` (+ their `.meta`).
