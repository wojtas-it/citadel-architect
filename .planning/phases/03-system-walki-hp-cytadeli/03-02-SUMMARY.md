# Plan 03-02 — Summary: Melee Combat + Death + HP Bar

**Completed:** 2026-05-29
**Requirements:** COMBAT-01, COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-06

## What was built

- **`Assets/Scripts/UI/UnitHealthBar.cs`** (NEW) — reusable, runtime-instantiated, world-space HP bar (D-01).
  Static factory `Create(IDamageable, Transform follow, Vector3 offset, SpriteRenderer owner)` builds two
  child `SpriteRenderer` quads (dark BG + colored fill) from a **shared static cached white sprite** (mirrors
  `UnitSpawner.GetUnitSprite`). Binds to any `IDamageable`, subscribes `OnHealthChanged`, and on change sets
  the fill `localScale.x = currentHP/maxHP` (left-anchored so it depletes rightward) + a green→red tint —
  **no per-frame allocation**. `LateUpdate` only repositions/re-sorts (above the owner body). Symmetric
  unsubscribe in `OnDestroy`. Parented under the owner so it dies with the unit (no orphan). XML doc notes
  reuse over the Citadel in Phase 7 (CIT-03).
- **`Assets/Scripts/Units/Unit.cs`** (EDIT) — now `Unit : MonoBehaviour, IDamageable`:
  - Added `[SerializeField] public int damage` + `[SerializeField] public float attackInterval` next to the
    existing `maxHP`/`currentHP` (all four inspector-visible — COMBAT-01/02).
  - `IDamageable` impl: `CurrentHP`/`MaxHP` getters, `OnHealthChanged` event, `TakeDamage(amount)` clamps at
    0, raises the event, and calls `Die()` at 0.
  - `CombatTick()` runs FIRST in the existing `Update()`: scans the 8 neighbors via `GridManager.GetUnitAt`,
    and every `attackInterval` deals `damage` to the **nearest hostile** neighbor + a Polish per-attack log.
  - Movement gate: `if (HasHostileNeighbor()) return;` right after `CombatTick()` — freezes the lerp while a
    hostile neighbor lives (D-03 stop-to-fight) and resumes from `transform.position` when none remain.
  - Friend/foe (D-06): `IsHostileTo(other) => (this is Enemy) != (other is Enemy)` (+ null/dead guards).
  - `Die()` (COMBAT-04 / D-02): `isDead` guard → Polish death log → `Destroy(gameObject)`. **No
    PopulationManager hook** (Phase 4). The existing `OnDestroy` still unregisters occupancy.
  - HP bar spawned in `Initialize` (both spawn paths — hot-keys + raid button — go through `UnitSpawner`).
- **`Civilian.cs` / `Warrior.cs` / `Enemy.cs`** (EDIT) — set placeholder `damage`/`attackInterval` in `Awake`
  (Warrior 10/1.0s, Civilian 3/1.2s, Enemy 8/1.0s); existing HP lines preserved.

## Key decisions / discretion exercised

- **Combat tick = time accumulator in the EXISTING `Update()`** (not Coroutine, not a central manager). Keeps
  the Phase 1 properties (survives `timeScale=0`, pauses on disable) and adds zero pathfinding (PATH-04 safe).
- **Movement gate = freeze, NOT teardown (D-03a).** While a hostile neighbor lives the unit returns early in
  `Update()` before the lerp advances, but keeps its `path`/`finalTarget` intact — so when the fight ends it
  resumes the SAME route from its current world position (no teleport, no redundant `FindPath`). Chosen over
  tearing down the path (which would lose the re-path target and force a fresh pathfind — wasteful).
- **Target = nearest hostile neighbor (D-03a).** Among ≤8 hostile neighbors, pick smallest distance² (1 ortho,
  2 diag) → prefers orthogonal then diagonal; deterministic, allocation-free.
- **`attackTimer` resets to 0 when no hostile neighbor** — so a unit that wanders into contact lands its first
  hit after one full `attackInterval` (no "stored-up" instant hit). Simplest correct behavior; tunable feel
  is Phase 13.
- **HP stays on `Unit`** (not moved into `Health`) so it remains inspector-visible (COMBAT-01); `Unit`
  implements `IDamageable` directly. `Health` is only for the Citadel (Plan 03-01).
- **Two scans per frame** (one in `CombatTick`, one in the gate) = ≤16 O(1) dict lookups/unit — trivial for
  ~45 units; left un-cached for clarity (within PATH-04 budget).
- **HP bar reuse** — binds to `IDamageable`, so Phase 7 points it at the Citadel's `Health` with no changes.

## Preserved Phase 1/2 invariants (verified)

1. Update-based lerp (no Coroutine). 2. `OnGridChanged += / -=` symmetric (lines 81-82). 3. Per-tick
`UpdateSortingOrder()` in the lerp. 4. `unitOccupancy` swap on arrival unchanged. 5. NO `FindPath` in
`Update()`/`CombatTick()` (only in `ComputePath`). 6. No teleport on resume. 7. `OnDestroy` still unregisters.

## .meta handling

`UnitHealthBar.cs.meta` created best-effort (2-line CRLF, guid `a3677eae...`). Unit/Civilian/Warrior/Enemy
metas are pre-existing.

## Deviations

- **Bar parented under the owner** (small addition beyond the plan's wording) so it is destroyed with the unit
  — prevents an orphaned bar GameObject after `Destroy`. World-space positioning still done in `LateUpdate`,
  unaffected by parenting (unit transform has no scale/rotation). Functionally within the plan's intent.

## Not done (out of Phase 3 scope, per spec)

- No PopulationManager wiring on death (Phase 4). No enemy-attacks-Citadel / Citadel debug hit (Phase 5/7).
  No ranged. No EnemyData SO. These are explicitly deferred in 03-CONTEXT.
