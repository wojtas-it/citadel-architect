# Phase 9 — Plan 09-01 SUMMARY: Ranged Enemy Archers (Łucznicy)

**Branch:** `feature/phase-09-exec`
**Base verified:** yes (HEAD `f873765`, on top of 4.2 + Phase 5 + Phase 6 + Phase 8 merged)
**Status:** CODE complete (T1–T7). HUMAN remaining: T8 (prefab/EnemyData/material/spawner wiring), T9 (UAT). No Unity/dotnet compile run — grep-verified only (brace/paren balance, API presence, method wiring).

---

## Commits (ordered, atomic)

1. `89d9722` — `feat(09): RangedAttack helper (generic IDamageable shoot + LineRenderer + impact)` (T3/T4/T5)
2. `76e14a9` — `feat(09): EnemyAI ranged branch (RangedAttack mode + RangedTick + stand-off)` (T2/T6/T7 + CitadelTarget helpers)
3. `docs(09): 09-01 SUMMARY + MANUAL-CHECKLIST + RangedAttack meta` (this file + checklist + .meta)

## Exact file list

| File | Change |
|---|---|
| `Assets/Scripts/Combat/RangedAttack.cs` | **NEW** — plain (non-MonoBehaviour) per-archer helper: static `Cheb` + `InRange` (Chebyshev), instant-hit `Shoot(IDamageable,…)`, lazy+reused `LineRenderer` (~0.3s, sortingOrder 2000), optional impact particle, `Tick()` hide-timer. |
| `Assets/Scripts/Combat/RangedAttack.cs.meta` | **NEW** — standard Unity MonoImporter meta (fresh GUID). |
| `Assets/Scripts/Units/EnemyAI.cs` | **EDIT** — serialized ranged-visual fields; `RangedAttack` added LAST to `AiMode` enum (additive); ranged gate at top of `Update`; `RangedTick`/`SelectRangedTarget`/`IssueRangedMove`/`StandoffCell`/`IsWalkable`/`EnsureRanged` + `RangedActive`/`RangedEnabled`/`RangedRange`/`RangedInterval`. |
| `Assets/Scripts/Events/CitadelTarget.cs` | **EDIT** — additive `ChebyshevToFootprint(x,y)` + `NearestFootprintCell(x,y)` (range test + line-aim anchor). |

`Unit.cs`, `Enemy.cs`, `EnemyData.cs`, `IDamageable.cs`, `Health.cs`, `UnitRegistry.cs`, `Pathfinder.cs`, `GridManager.cs`, `RaidEvent.cs` — **untouched**. No `.unity` scene / STATE / ROADMAP / REQUIREMENTS edits.

Grep verification: EnemyAI braces 57/57, parens 248/248; RangedAttack braces 8/8, parens 62/62; CitadelTarget braces 12/12, parens 50/50.

---

## How melee + march were kept intact

- **`Unit.CombatTick` (melee 8-adjacency): NOT touched** — `Unit.cs` has zero edits. Melee enemies (wilk/miecznik, `isRanged=false`) fight exactly as before.
- **EnemyAI melee/march branches: untouched.** The ranged path is gated at the very top of `Update()`:
  ```
  if (RangedActive()) { RangedTick(); return; }
  ```
  `RangedActive()` is `RangedEnabled && citadel != null`. For melee enemies `RangedEnabled` is false → they fall straight through to the UNCHANGED `IsEngagedInMelee` guard, the throttled `Decide()` (March/Hunt), and the melee Citadel-attack timer branch. None of those existing lines changed.
- `AiMode.RangedAttack` was appended LAST to the enum — existing `MarchToCitadel`/`HuntDefender` ordinals unchanged.

## Chebyshev confirmation

All ranged distances use **Chebyshev** (`Mathf.Max(|dx|,|dy|)` on `gridX/gridY`), consistent with `aggroRadius` and melee 8-adjacency (per RESEARCH §2, OQ-1 — NOT manhattan, NOT world `Vector2.Distance`, NOT physics raycast):
- `RangedAttack.Cheb(...)` — central helper, used for in-range tests + target selection.
- Citadel range test = `CitadelTarget.ChebyshevToFootprint` (clamp-to-rect → nearest footprint cell, Chebyshev).
- Stand-off + 1-cell hysteresis all expressed in Chebyshev cells.

## Key decisions / deviations

- **Data source (T2):** authoritative = `Enemy.Data` (EnemyData.isRanged/attackRange) read live via `RangedEnabled`/`RangedRange`; serialized `isRanged`/`attackRange` on EnemyAI used as fallback. Reading `self.Data` each tick is robust to spawn ordering. The current `RaidEvent.SpawnWave` does `AddComponent<EnemyAI>` + `ai.Configure(citadel,…)` BEFORE `e.Configure(type)` — so `EnemyAI.ApplyData` IS called and `citadel` is set (so `RangedActive` works). No spawner edit needed.
- **Ranged interval/damage:** reuse `Enemy.attackInterval` / `Enemy.damage` (EnemyData-seeded) — balance stays in one place (Phase 13), mirrors the existing Citadel-attack branch.
- **Target selection (RANGE-03):** nearest LIVING defender (`CurrentHP>0`) via `UnitRegistry.Defenders` within `max(aggroRadius, RangedRange)`; none → Citadel (`citadel.Health`). Re-validated every frame (null/dead → re-select or march).
- **Move-to-in-range (D-04, OQ-5):** `StandoffCell` walks back along target→self by `range` cells (walkable check), ring-scan fallback, then own cell; `MoveTo` via existing Pathfinder (nearest-reachable when blocked). Hysteresis margin 1: re-issue a move only while `Cheb > range`, so archers don't jitter on the boundary.
- **Visual (RANGE-02):** LineRenderer built lazily on first shot and reused (zero alloc/shot), `sortingOrder=2000`, serialized material + `Sprites/Default` runtime fallback (URP-safe). Hidden via timer-in-Update (`Tick()`), no coroutine.
- **Impact particle (T5):** optional, `Instantiate` once and reused (`Play()` per hit); null → line only, no errors.
- **Enemy-only (D-05):** `RangedAttack.Shoot` takes `IDamageable` (faction-agnostic, ready for v2 player ranged), but only `EnemyAI` invokes it in v1.
- **Deviation vs plan:** chose plain class over MonoBehaviour component (OQ-9). Added two small additive helpers to `CitadelTarget` (range-to-footprint + nearest-cell) rather than re-deriving footprint geometry in EnemyAI.

## CODE-done vs HUMAN

- **CODE done:** T1 (pre-flight verify), T2 (data source), T3 (helper), T4 (LineRenderer), T5 (optional particle), T6 (EnemyAI ranged tick + target select), T7 (stand-off + hysteresis).
- **HUMAN (T8):** assign an archer EnemyData (`isRanged=true`, `attackRange≈4`, `attackInterval≈2`, sensible `damage`); (recommended) assign `shotLineMaterial` on the archer EnemyAI/prefab; (optional) `impactPrefab`; ensure RaidConfig's type mix can roll the archer type.
- **HUMAN (T9):** play-test (below).

## Play-test list (T9)

1. Spawn Łucznik (isRanged EnemyData) → approaches to ~range 4, **stops**, shoots every ~2s with a visible red line ~0.3s; defender `currentHP` drops.
2. Remove the defender → archer targets the Citadel and shoots when in range; Citadel HP drops (log `… strzela do Cytadeli`).
3. Add a melee enemy (miecznik, isRanged=false) → it still charges into 8-adjacency melee (contrast visible).
4. 20+ archers at once → no FPS drop / no GC spike per shot.
5. Console: no NRE/errors; line is not magenta (URP material OK); line renders above units.
