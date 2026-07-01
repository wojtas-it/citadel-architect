# Phase 3: System Walki + HP Cytadeli - Research

**Researched:** 2026-05-29
**Domain:** Grid-based melee combat (8-adjacency tick scan) on a logical 50×50 grid in Unity 6 (6000.2.7f2), C# MonoBehaviour — NO ECS/DOTS
**Confidence:** HIGH (builds entirely on Phase 1/2 code already in repo; no external APIs needed)

## Summary

Phase 3 layers **autonomous melee combat** onto the existing `Unit.Update()` loop from Phase 1/2. The
combat model is a **time-accumulator tick inside the same `Update()`** that already drives the cell-by-cell
lerp — NOT a Coroutine, NOT a separate manager, NOT per-frame pathfinding. Every `attackInterval` seconds a
unit scans its **8 logical-grid neighbors** via the already-existing `GridManager.GetUnitAt(Vector2Int)`
(O(1) dictionary lookup, designed in Plan 01-01 explicitly "for Phase 3 combat targeting"). If a **hostile**
unit (friend/foe by class type — D-06) sits on an adjacent cell, the unit deals `damage` to the nearest such
target and **suspends its own movement** until no hostile neighbor remains alive (D-03 "stop to fight").

The friend/foe rule is trivial and allocation-free: `Enemy` is hostile to `Civilian`/`Warrior` and vice
versa. We express it as a single `IsHostileTo(Unit other)` returning `(this is Enemy) != (other is Enemy)`.

HP already lives on `Unit` as `[SerializeField] currentHP/maxHP` (Phase 1, success-criterion-1 requires them
visible **on the unit** in the inspector). Phase 3 ADDS `[SerializeField] damage` and `[SerializeField]
attackInterval` right next to them, set per-subclass in `Awake()` (the established Phase 1 stat pattern).
We do NOT move HP into a separate component for units — that would hide it from the inspector and break the
Phase 1 invariant. Instead `Unit` **implements a shared `IDamageable` contract** (D-08) so the attack code,
the HP bar, and future Phase 5 (enemy hits Citadel) / Phase 9 (ranged) all speak one vocabulary.

The Citadel gets its HP via a small `Health` MonoBehaviour (also implementing `IDamageable`) attached to the
Citadel `Building` at runtime, seeded from a new `maxHP` field on `BuildingData` (Citadel asset → 150). This
keeps Citadel HP **readable in the inspector** (CIT-01) and gives Phase 5 a ready `TakeDamage` target — with
zero scene edits (component added in code; `.asset` value is data, not scene authoring).

The HP bar is a **runtime-instantiated, world-space `SpriteRenderer`-based** widget (two quads: dark
background + colored fill) parented under the unit, scaled on the X axis to `currentHP/maxHP`. No Canvas, no
TMP, no per-frame allocation — it only rebuilds its fill scale when HP actually changes (event-driven via
`IDamageable.OnHealthChanged`). The same `HealthBar` prefabricated-in-code widget is reusable over the
Citadel in Phase 7 (CIT-03) by pointing it at the Citadel's `Health` `IDamageable`.

## Why this shape (key architectural decisions)

1. **Combat in the existing `Update()`, accumulator-gated.** Phase 1 chose Update-based movement (survives
   `timeScale=0`, pauses on GameObject disable — relied on by Phase 6 hide / Phase 11 sleep). Combat MUST
   live in the same loop so it inherits those properties. We add `attackTimer += Time.deltaTime;` and act
   when `attackTimer >= attackInterval`. The scan is ~8 dictionary lookups — cheap even at 30 enemies + 15
   defenders (≈45 units × a few lookups per interval, not per frame).

2. **Movement suspension via an `isFighting`-style gate (D-03a).** When a hostile neighbor is present we set
   a guard so the lerp does not advance. Implementation choice (Claude's discretion per D-03a): a
   `HasHostileNeighbor()` check at the top of the movement branch that **skips lerp advancement** while true.
   This is cleaner than tearing down `path`/`hasTarget` (which would lose the re-path target and force a
   fresh `FindPath` when the fight ends — wasteful and risks PATH-04). The unit keeps its `path`/`finalTarget`
   intact; when the last hostile neighbor dies, lerp resumes from the current `transform.position` (no
   teleport — same Pitfall-3 guarantee as Phase 2).

3. **Target selection = nearest hostile neighbor (D-03a discretion).** Among the (≤8) hostile neighbors we
   pick the one with smallest Chebyshev/Euclidean distance; for 8-adjacency all neighbors are distance 1
   (orthogonal) or √2 (diagonal), so "nearest" prefers orthogonal then diagonal, deterministic and cheap.
   No "weakest"/"first" — nearest is the most intuitive for melee and matches the ROADMAP wording
   "najbliższego wroga w zasięgu" (COMBAT-06).

4. **Melee ONLY (8-adjacency).** The scan iterates exactly the 8 offsets `(-1..1, -1..1)` minus `(0,0)`.
   A unit two cells away is never in the scan set, so there is no distance-≥2 attack (success criterion 4).
   Ranged (distance check) is explicitly Phase 9.

5. **Death = `Destroy(gameObject)` + Polish `GameLog`, NO PopulationManager (D-02).** On `currentHP <= 0`
   we log a death line and `Destroy(gameObject)`. The existing `Unit.OnDestroy()` already unregisters grid
   occupancy — we keep it untouched. We deliberately add **no** PopulationManager hook (Phase 4 owns that,
   when recruitment/Koszary assignment exists). Guard against double-death (`isDead` flag) so a unit can't be
   destroyed twice if hit in the same interval by two attackers.

6. **Shared `IDamageable` contract (D-08).** Minimal interface:
   `int CurrentHP { get; }`, `int MaxHP { get; }`, `void TakeDamage(int amount)`,
   `event Action OnHealthChanged`. `Unit` implements it directly (HP fields stay on the unit). A standalone
   `Health` MonoBehaviour implements it for the Citadel (and any future non-Unit damageable). The HP bar
   binds to `IDamageable` so it works over either. Phase 5's "enemy attacks Citadel" becomes
   `citadelHealth.TakeDamage(damage)`; Phase 9 ranged reuses the same call. The attacker resolves the target's
   `IDamageable` (a `Unit` is one) and calls `TakeDamage` — uniform path.

7. **Citadel HP location (D-05 / CIT-01).** Add `[Header("Combat / HP")] public int maxHP = 0;` to
   `BuildingData` (0 = "no HP / not a combat target", Citadel = 150). Add a `Health` component to a building
   in `Building.Initialize` **only when `data.maxHP > 0`**, so non-combat buildings stay unchanged. This
   makes Citadel `currentHP=150/maxHP=150` visible on the runtime `Health` component in the inspector and
   future-proofs CIT-02 (Phase 5) without touching the scene. Phase 3 does NOT attack the Citadel — values
   are read-only this phase.

## Combat tick model (pseudocode)

```
Update():
  CombatTick(Time.deltaTime)   // NEW — runs before movement
  MovementStep()               // Phase 2 lerp, GATED by HasHostileNeighbor()

CombatTick(dt):
  if isDead: return
  attackTimer += dt
  Unit target = FindNearestHostileNeighbor()   // 8-cell scan via GetUnitAt
  if target == null:
      // no fight — let timer keep accumulating (capped) so first hit on contact is prompt
      return
  if attackTimer >= attackInterval:
      attackTimer = 0
      DealDamage(target)        // target.TakeDamage(damage) + GameLog "X zaatakował Y (-N HP)"

MovementStep():
  if HasHostileNeighbor(): return    // D-03 stop-to-fight (lerp frozen, path kept)
  ...existing Phase 2 lerp / arrival / occupancy swap / UpdateSortingOrder...
```

`HasHostileNeighbor()` and `FindNearestHostileNeighbor()` share one 8-cell scan helper to avoid duplicate
lookups; both are allocation-free (no LINQ, no `new List` per call — iterate the 8 fixed offsets).

## Unity 6 API notes (relevant, verified against existing repo usage)

- **`Destroy(gameObject)`** defers destruction to end of frame; `OnDestroy()` fires then. Our `isDead` guard
  + early-return in `Update()`/`CombatTick()` prevents acting on a unit already queued for destruction.
- **Static event subscription** must stay symmetric (Phase 2 Pitfall 4: `OnEnable += / OnDisable -=`). We add
  NO new static events on `Unit`; `IDamageable.OnHealthChanged` is a **per-instance** `event Action`, so the
  HP bar subscribes in its own `OnEnable` and unsubscribes in `OnDisable`/`OnDestroy` — no global leak.
- **World-space `SpriteRenderer` sorting:** the unit body uses `sortingOrder = 1000 + (gw+gh) - (x+y)`
  (Phase 1). The HP bar must render ABOVE the body → set its fill/background `sortingOrder` to the unit's
  order **+1 / +2** each tick (cheap int set, same pattern as `UpdateSortingOrder`). Reuse the
  `UnitSpawner` white sprite (already a cached 32×32 white `Sprite`) tinted via `SpriteRenderer.color` — no
  new texture asset, no per-frame allocation.
- **`Texture2D`/`Sprite.Create`** pattern already proven in `UnitSpawner.GetUnitSprite()` — the HP bar
  reuses a small cached white sprite rather than creating its own, to stay zero-asset.
- **`GameLog.AddLog` / `Debug.Log`:** `GameLog` mirrors `Application.logMessageReceived` for `LogType.Log`,
  so a plain `Debug.Log("Wojownik zaatakował Wroga (-10 HP)")` already surfaces in the on-screen log. We use
  `Debug.Log` for combat/death lines (consistent with Phase 2's Polish warnings via `Debug.LogWarning`).
  Polish strings are UTF-8 (the Edit/Write tool emits UTF-8 by default — confirmed Phase 1/2 outputs).

## Friend/foe (D-06)

```csharp
protected bool IsHostileTo(Unit other)
    => other != null && (this is Enemy) != (other is Enemy);
```

`Enemy` XOR `Enemy` → `Civilian`/`Warrior` (non-Enemy) are mutually friendly and both hostile to `Enemy`.
No `Faction` enum needed in v1 (D-06 explicitly makes it optional). Phase 8 (EnemyData) and any future
neutral factions can introduce an explicit enum later without breaking this contract.

## HP bar approach (D-01) — reusable widget

- **`UnitHealthBar` MonoBehaviour** created at runtime by `Unit` (or `Health`) — builds two child
  `SpriteRenderer`s (background dark-gray, fill green) from the shared cached white sprite.
- Binds to an `IDamageable` (`Unit` or Citadel `Health`); subscribes to `OnHealthChanged`; on change sets
  `fill.transform.localScale.x = currentHP/maxHP` and left-anchors the fill so it shrinks rightward.
- Positioned a fixed world offset above the unit; follows in `LateUpdate` (cheap) and keeps sorting order
  just above the owner. Hidden at full HP optionally (kept visible for testability in Phase 3 — easier to
  watch; Phase 7 can hide-at-full for the Citadel).
- **Reusable for Citadel (Phase 7 / CIT-03):** same component, `Bind(citadelHealth, offset)`. No unit-specific
  assumptions in the bar beyond the `IDamageable` interface + a world transform to follow.
- Allocation discipline: children + sprite created ONCE in `Awake`/`Bind`; per-change work is a scale set +
  color tint, no `new` in the hot path.

## Where Citadel HP lives (D-05 / CIT-01 / D-08)

| Option | Decision |
|--------|----------|
| Field on `Building` | Rejected as sole home — not reusable, no `IDamageable`, no change event for bar. |
| New `Health` component implementing `IDamageable` | **CHOSEN** — uniform with units, ready for Phase 5 `TakeDamage`, drives the bar in Phase 7. |
| `maxHP` on `BuildingData` (SO) | **ADDED** — seeds `Health.maxHP` so Citadel=150 is data-driven + inspector-visible (BAL-01 friendly). 0 = not a combat target. |

`Building.Initialize(...)` adds a `Health` component when `data.maxHP > 0`. Citadel.asset gets `maxHP: 150`.
No enemy attacks it in Phase 3 (CIT-02/04 are Phase 5/7) — Phase 3 only sets + exposes the values.

## File plan (flat `Assets/Scripts/<Domain>/` convention)

| File | New/Edit | Purpose |
|------|----------|---------|
| `Assets/Scripts/Combat/IDamageable.cs` | NEW | Shared damage contract (HP readback + TakeDamage + OnHealthChanged). |
| `Assets/Scripts/Combat/Health.cs` | NEW | `IDamageable` MonoBehaviour for non-Unit damageables (Citadel). |
| `Assets/Scripts/UI/UnitHealthBar.cs` | NEW | Reusable runtime world-space HP bar bound to an `IDamageable`. |
| `Assets/Scripts/Units/Unit.cs` | EDIT | Add `damage`/`attackInterval`; implement `IDamageable`; combat tick + movement gate + death; spawn HP bar. |
| `Assets/Scripts/Units/Civilian.cs` | EDIT | Set `damage`/`attackInterval` in `Awake`. |
| `Assets/Scripts/Units/Warrior.cs` | EDIT | Set `damage`/`attackInterval` in `Awake`. |
| `Assets/Scripts/Units/Enemy.cs` | EDIT | Set `damage`/`attackInterval` in `Awake`. |
| `Assets/Scripts/Buildings/BuildingData.cs` | EDIT | Add `maxHP` field (0 = non-combat). |
| `Assets/Scripts/Buildings/Building.cs` | EDIT | Add `Health` component when `data.maxHP > 0`. |
| `Assets/Scripts/Buildings/Data/Citadel.asset` | EDIT | `maxHP: 150`. |
| `.meta` files | NEW (best-effort) | 2-line `fileFormatVersion: 2` + fresh GUID for new scripts + `Combat` folder. |

## Suggested placeholder stats (D-07 — all tunable, balance is Phase 13)

| Type | maxHP | damage | attackInterval |
|------|-------|--------|----------------|
| Warrior | 50 | 10 | 1.0s |
| Civilian | 10 | 3 | 1.2s |
| Enemy | 20 | 8 | 1.0s |

(HP values match Phase 1's existing per-subclass `Awake` values — we only ADD damage/interval.)

## Phase 1/2 invariants that MUST survive (do NOT regress)

1. Update-based lerp (NOT Coroutine) — combat tick goes in the SAME `Update()`.
2. `OnGridChanged += HandleGridChanged` in `OnEnable` / `-=` in `OnDisable` (Pitfall 4 — keep symmetric).
3. Per-tick `UpdateSortingOrder()` during the lerp.
4. `unitOccupancy` swap on arrival: `UnregisterUnit(old)` → update `gridX/gridY` → `RegisterUnit(new)`.
5. NO `Pathfinder.FindPath` inside `Update()` (PATH-04) — combat adds zero pathfinding.
6. No teleport on re-target — lerp resumes from `transform.position` (also when a fight ends).
7. `OnDestroy()` still unregisters occupancy (death must not orphan a grid cell).

## Anti-patterns to avoid

- Coroutine-based attack loops (breaks `timeScale=0` survival + disable-pause; contradicts Phase 1 decision).
- A central `CombatManager` iterating all units each frame (unnecessary; per-unit Update + O(1) lookups suffice
  for ~45 units; central manager is over-engineering for this scale).
- LINQ / per-call `new List<>` in the 8-cell scan (allocation in a per-interval hot path — use fixed offsets).
- Moving `currentHP/maxHP` off `Unit` into `Health` (would hide them from the inspector → breaks success
  criterion 1 + COMBAT-01). Units keep their own HP fields; `Health` is only for non-Unit damageables.
- Tearing down `path`/`hasTarget` to stop for a fight (loses re-path target, forces redundant FindPath).
- Attacking the Citadel or adding a debug-hit on it (explicitly Phase 5/7 — out of Phase 3 scope, D-05).
- Wiring PopulationManager on death (Phase 4 — D-02 forbids even an empty hook now).

---
*Phase: 03-system-walki-hp-cytadeli*
*Research completed: 2026-05-29*
