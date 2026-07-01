# Phase 5: AI Wroga + Event Najazdu — RESEARCH

**Researched:** 2026-05-29
**Branch:** `feature/phase-05-plan`
**Spec:** `05-CONTEXT.md` (D-01..D-05 locked) · `ROADMAP.md` §Phase 5 · `REQUIREMENTS.md` (ENEMY-01/02/03, COMBAT-05, CIT-02, EVT-03/04/06; changed ENEMY-04→budget, EVT-05→deferred; new RALLY-01)

> This is the largest phase: it turns a passive economy sim into a defense game. The hard parts are NOT the event scaffolding (that mirrors `DroughtEvent` 1:1) — they are (a) layering an AI "where to go" brain on top of the existing **movement-freezing melee combat**, (b) making the **Citadel attackable** even though it is a `Building`+`Health`, not a `Unit`, and (c) the **off-grid↔on-grid warrior reconciliation** plus the **flag rally** RTS-lite control. Read §0 first — those two facts shape everything.

---

## 0. The two facts that shape the whole phase

### Fact A — Existing combat FREEZES movement and is fully autonomous
`Unit.Update()` (Phase 3) already does, every frame, in this order:
1. `CombatTick()` — if a hostile unit sits on an 8-adjacent cell, accumulate dt and deal `damage` every `attackInterval`.
2. `if (HasHostileNeighbor()) return;` — **as long as any hostile is adjacent, movement is frozen** (path/finalTarget preserved, no teleport on resume).
3. Otherwise advance the path-following lerp.

Consequences for Phase 5:
- **"Aggro / engage" is already free.** Any Enemy adjacent to any Warrior/Civilian auto-fights; any Warrior adjacent to any Enemy auto-fights. `IsHostileTo` keys off `(this is Enemy) != (other is Enemy)`. We do **not** re-implement attacking. The AI layer only decides **`MoveTo(targetCell)`** — i.e. "where to walk when not currently pinned in melee".
- The AI must **not** call `MoveTo` every frame (Phase 2/PATH-04 invariant: pathfinding is NOT per-frame). It must throttle re-targeting (a `repathInterval` timer, ~0.4–0.6 s) and skip re-pathing while frozen in melee.
- Because melee already freezes movement, "hunt nearest defender within ~3 cells" (D-01) only needs to issue a `MoveTo(adjacent-to-defender)`; once the enemy steps adjacent, the existing `CombatTick` takes over and the existing freeze keeps it there until the defender dies. After the kill, `HasHostileNeighbor()` returns false and the AI re-evaluates → back to Citadel.

### Fact B — The Citadel is a `Building` + `Health`, NOT a `Unit`
- Enemies attack via `CombatTick → FindNearestHostileNeighbor → GridManager.GetUnitAt(cell)`. That dictionary (`unitOccupancy`) contains **only Units**. The Citadel is in `occupiedCells` (building grid) and carries a `Health` (`IDamageable`) component — it is invisible to the unit-vs-unit melee scan.
- **CIT-02 requires a dedicated code path**: the Enemy AI must (1) path to a cell adjacent to the Citadel footprint, and (2) when adjacent to any Citadel cell, call `citadelHealth.TakeDamage(damage)` on its own `attackInterval`. This is a small additive branch in the Enemy AI tick, parallel to the unit-melee that `Unit` already runs. It does **not** belong in `Unit.CombatTick` (that stays unit-only and untouched).
- There is **no static `Citadel.Instance`**. Today everything finds buildings via `FindObjectsOfType<Building>()` + `buildingData.buildingName == "Cytadela"` (see `BuildingSystem`, `BuildingSelector`, `RemoveBuilding`). **Caching the Citadel reference (Building + Health + footprint cells) once per `RaidEvent.OnStart`** is the cheapest, lowest-risk approach so 20–30 enemies don't each scan the scene per re-path.

---

## 1. RaidEvent — the event scaffolding (EVT-03/04, ENEMY-01, ENEMY-04→budget, EVT-06)

### Mirror `DroughtEvent`, but make it *active*
`DroughtEvent` is passive: it sets nothing on start; `ProductionBuilding` polls `IsActive<DroughtEvent>()`. RaidEvent is the opposite — it **does real work** in its lifecycle hooks because it owns spawned GameObjects:

```
RaidEvent : BaseGameEvent
  DisplayName => "Najazd"
  Duration    => large sentinel (e.g. 9999f)   // raid ends by KILL-ALL, not by timer (D-04)
  OnStart()   => 1) cache Citadel ref  2) compute random budget  3) spawn enemies from one random edge
                 4) deploy warriors out of every Koszary
  OnTick(dt)  => poll: live-enemy-count == 0 ? -> Finish().  also: Citadel HP <= 0 ? -> lose hook (D-04)
  OnEnd()     => return surviving warriors to their Koszary; clear flags to default; cleanup registries
```

**Framework seam (BaseGameEvent):** `IsFinished => ElapsedTime >= Duration` is time-only and `ElapsedTime` has a private setter — RaidEvent cannot end itself on kill-all without a seam. **Add a minimal, additive seam to `BaseGameEvent`:** a `protected void Finish()` that sets an internal `finished` bool, and change `IsFinished` to `=> finished || ElapsedTime >= Duration`. DroughtEvent never calls `Finish()` so it keeps exact timer behavior (EVT-02 regression-safe). This is the ONLY framework edit Phase 5 needs.

**Spawn (ENEMY-01):** pick ONE random edge (top/bottom/left/right), spawn N enemies on free edge cells along that one edge (reuse `RaidButtonHandler.GetRandomEdgeCell` logic but constrain to the chosen edge so the wave reads as "coming from the north"). Each enemy gets its AI brain (§2) which immediately targets the Citadel.

**Budget (ENEMY-04 changed → D-03a):** instead of a fixed count, RaidEvent reads SerializeField caps from `RaidConfig` (§5): `hpBudget` (X = Σ enemy HP ≤ X) and optionally `dmgPerMinBudget` (Y). Spawn enemies until adding one more would exceed `hpBudget`. With 1 enemy type (HP=20) that's `floor(X / 20)`, but the **budget shape must exist now** so Phase 8 (types/mix) drops in without re-architecting. X (and Y) scale with `DayNightCycle.Instance.DayNumber` (escalation-over-time, D-03a): e.g. `X = baseHpBudget + perDayHpBudget * (DayNumber - 1)`. **No auto-trigger in Phase 5** (EVT-05 deferred, D-03): budget is consumed only when the manual button fires.

**EVT-06 (D-05):** already enforced — `GameEventSystem.StartEvent<T>()` returns false + logs "Zdarzenie już aktywne!" if any event is active. RaidEvent gets this for free; Drought blocks Raid and vice versa. No new code, but it MUST be an acceptance criterion + test.

**Start log:** `StartEvent<T>` logs `"{DisplayName} rozpoczęta!"` → "Najazd rozpoczęta!" (slightly awkward gender, but matches the existing generic path; full GameLog polish is Phase 7/UI-04). Acceptable.

---

## 2. Enemy AI state machine (ENEMY-02, ENEMY-03, COMBAT-05, CIT-02, D-01)

### Where it lives
Add an **`EnemyAI` MonoBehaviour** added to the enemy GameObject by the spawner, NOT new logic inside `Unit`/`Enemy`. Rationale: `Unit.Update()` is private/non-virtual and shared by all unit types; the AI is enemy-specific "where to go" that sits on top and only issues `MoveTo`. A separate component means we never touch `Unit`'s combat/movement loop. (`Enemy` could host it, but a dedicated `EnemyAI` keeps the Phase 8 EnemyData swap clean.)

### States (D-01)
```
MarchToCitadel  (default): MoveTo(nearest reachable cell adjacent to Citadel footprint)
                           ↓ a defender (Warrior/Civilian) appears within aggroRadius (~3, Chebyshev)
HuntDefender:   MoveTo(cell adjacent to that defender). Existing melee freeze + CombatTick handle
                the fight once adjacent. Defender dies / leaves radius → re-eval.
AttackCitadel:  already adjacent to a Citadel cell → stop issuing MoveTo; tick own attack timer;
                citadelHealth.TakeDamage(damage) every attackInterval. (parallel to Unit melee path)
```

### Tick logic (throttled, NOT per-frame pathfinding)
```
every repathInterval (~0.5s) AND not currently in melee-freeze:
  defender = nearest Warrior/Civilian within aggroRadius (Chebyshev) from the defender registry
  if defender != null:        MoveTo(cellAdjacentTo(defender))                 // HuntDefender
  else if adjacent to Citadel: (no MoveTo; attack timer hits citadelHealth)     // AttackCitadel
  else:                       MoveTo(cellAdjacentTo(Citadel footprint))        // MarchToCitadel
```
- **`aggroRadius` (~3) = SerializeField** on EnemyAI (D-01).
- **Nearest-defender scan:** iterate a bounded **defender registry** (a small `static` list/set Warriors+Civilians add to in `OnEnable`, remove in `OnDisable`) with a Chebyshev distance check — NOT `FindObjectsOfType` (allocates + scans whole scene). ≤30 enemies × ≤15 defenders every 0.5 s is trivial.
- **`cellAdjacentTo(target)`:** nearest of the target's 8 neighbor cells that is walkable (Pathfinder blocks only buildings; unit-occupied cells are fine to *target* — A* returns nearest-reachable on a blocked goal). For the multi-cell Citadel footprint, build the ring of cells around the footprint once (cached at raid start) and pick the nearest reachable.
- **Attack Citadel** uses the cached `Health` (`IDamageable.TakeDamage`) — same vocabulary as units; HP drops visibly in inspector (ROADMAP crit 2). The HP bar over the Citadel is Phase 7 (CIT-03).

### Re-path / grid-change interaction
`Unit` already re-paths on `OnGridChanged` to its remembered `finalTarget`; the AI sets `finalTarget` via `MoveTo`. To avoid spamming `MoveTo` mid-fight, **add a read-only `Unit.IsEngagedInMelee` getter** (`=> FindNearestHostileNeighbor() != null` exposed) so EnemyAI/WarriorAI gate their re-targeting. Trivial, additive.

---

## 3. Warrior defense + off-grid↔on-grid reconciliation (COMBAT-06 reuse, D-02)

### The reconciliation problem
A recruited warrior is **not a GameObject** during peace — it's a count: `WorkerSlots.assignedWorkers` (role==Warrior) on the Koszary + `PopulationManager.warriorsCount` (DEF-03, verified Phase 4). Phase 5 must **materialize** these counts into `Warrior` GameObjects at raid start and **dematerialize survivors** back into counts at raid end — without corrupting `PopulationManager` bookkeeping or double-counting deaths.

**The bookkeeping trap:** `Unit.Die()` for a non-Enemy raises `OnUnitDied(DeathRole)` → `PopulationManager.RegisterInjured(Warrior)` which does `usedPopulation--`, `warriorsCount--`, `injuredCount++`. That is the Phase 4/4.1 "warrior died → injured → heals back over days" pipeline; it is CORRECT and must keep firing. Therefore:
- **Deploy (raid start):** for each Koszary, read `slots.assignedWorkers`, spawn that many `Warrior` GameObjects on free cells adjacent to that Koszary. **Do NOT touch `WorkerSlots`/population counters on deploy** — the warrior is still "employed", just temporarily physical. Record each deployed Warrior's **home Koszary** (a field on the Warrior or a dict in the deploy manager) so survivors know where to return and how many to return.
- **Survivor return (raid end):** `MoveTo(home-Koszary-adjacent cell)`; on arrival `Destroy` the GameObject **without** any population change (nothing was decremented on deploy; the count lives in `WorkerSlots`).
- **Death during raid:** dying Warrior fires `OnUnitDied(Warrior)` → PopulationManager decrements `warriorsCount`/`usedPopulation`, bumps `injuredCount` (Phase 4.1 heals back). **But the home Koszary's `slots.assignedWorkers` is now stale** (still counts the dead warrior). → **Reconciliation rule:** when a deployed Warrior dies, also decrement its home Koszary's `assignedWorkers` **without** re-running population math (death already handled it). Add `WorkerSlots.RemoveOneSilently()` — decrement `assignedWorkers` + fire `OnSlotsChanged`, NO `FreePopulation`/`RegisterUnassigned`. This is the single most error-prone integration point → flagged as HIGH RISK.

**Net invariant (put in acceptance criteria):** after a raid, `Σ slots.assignedWorkers (over Koszary) + (injured-from-this-raid)` == warriors-before-raid; `usedPopulation`/`warriorsCount` reflect only living employed warriors; counters never go negative.

### Default behavior (D-02, Claude's discretion)
**Recommendation: "move to nearest enemy; fall back to a Citadel-ring anchor when no enemy reachable".** Matches the aggressive enemy AI, produces visible fighting (ROADMAP crit 3), and reuses EnemyAI's exact "nearest target within radius / else go to anchor" structure (share a helper).

### WarriorAI state machine
```
DefaultDefend (no flag): target = nearest Enemy on grid (enemy registry); none → MoveTo(Citadel ring) & idle.
RallyToFlag (flag set):  target = flag cell; MoveTo(flag).
                         D-02b: Enemy within aggroRadius → engage it (MoveTo adjacent); after it dies → resume MoveTo(flag).
Returning (raid end):    MoveTo(home Koszary ring) → on arrival Destroy (no pop change).
```
Same throttle + `IsEngagedInMelee` gating as EnemyAI. Melee freeze means once adjacent to an enemy the warrior auto-fights (Phase 3); WarriorAI just stops issuing MoveTo while engaged, then resumes after.

---

## 4. Flag rally system (RALLY-01, D-02a/b/c/d) — the new RTS-lite layer

### Per-Koszary flag = a standing rally order on the Koszary
Each Koszary (`Building` with `WorkerSlots.role==Warrior`) holds **one active rally cell**. Deployed warriors that belong to that Koszary read their home Koszary's rally cell each AI tick. "Team" = "warriors whose home Koszary has this flag". Multiple Koszary = multiple independent flags/teams (D-02a).

**Storage:** add a small `RallyController` MonoBehaviour to each Koszary (alongside `WorkerSlots`), holding `Vector2Int? RallyCell` and a reference to the spawned flag marker. WarriorAI reads `homeKoszary.GetComponent<RallyController>().RallyCell`.

### Flag button in the Koszary panel (D-02a → `BuildingPanelController`)
`BuildingPanelController.Show()` already special-cases Koszary (`role==Warrior`, shows "Rekrutuj"). **Add a "Flaga" button to that same branch** (`[SerializeField] Button flagButton`, human-wired in the panel). On click, enter "placing flag" mode for THIS Koszary — the controller already holds `currentBuilding`, so the flag knows its Koszary. Button visible only for Koszary (mirror the `recruitButton.SetActive(isBarracks)` pattern).

### Flag placement = reuse the ghost mechanism (D-02d)
**Recommendation: a dedicated `FlagPlacement` MonoBehaviour** mirroring `BuildingSystem`'s ghost loop but much simpler (single cell, no cost, **does NOT reserve/block the grid** — a flag sits on a walkable cell). Exposes `BeginPlacement(Building koszary)`; on left-click sets that Koszary's `RallyController.RallyCell` + spawns/moves a flag marker; right-click during placement cancels. This avoids entangling flag logic into the already-busy `BuildingSystem.Update` and avoids the flag being mistaken for a building.

**Mouse arbitration (RISK):** `BuildingSystem.Update` consumes left-click when `currentBuildingData != null`; `BuildingSelector` consumes left-click otherwise to select buildings. Flag placement must take priority over `BuildingSelector` and not collide with building placement. → `FlagPlacement` exposes `IsPlacingFlag`; `BuildingSelector` gets an early-return on `flagPlacement.IsPlacingFlag` analogous to its existing `buildingSystem.IsPlacing` early-return. Mirror that pattern exactly.

**Flag visual:** runtime cached-sprite quad tinted (reuse the `UnitSpawner`/`UnitHealthBar` cached-white-sprite trick) OR a small human-authored flag sprite. Placeholder colored quad is fine for Phase 5 (matches the "kwadraty placeholder" constraint).

### Aggro-en-route + resume (D-02b)
Handled in WarriorAI (§3): rally cell = flag, but nearest-enemy-within-radius always preempts (MoveTo adjacent to enemy); after it dies the warrior resumes `MoveTo(flag)`. "Always priority, then resume" is naturally expressed by re-evaluating each throttle tick.

### Cancel (D-02c)
- New flag for the same Koszary → overwrites `RallyCell` + moves the marker.
- Right-click on an existing placed flag → clears `RallyCell` (warriors revert to DefaultDefend) + destroys the marker. **Right-click arbitration (RISK):** `BuildingSystem.Update` consumes right-click for cancel-placement / remove-building. `FlagPlacement.Update` must hit-test known flag cells on right-click FIRST; if hit → clear + consume; else let `BuildingSystem` handle it. Component update order / the `Input.GetMouseButtonDown(1)` consumption must be coordinated.

### Persistence & out-of-raid (D-02d — Claude's discretion)
**Recommendation:** (1) `RallyCell` persists across the raid lifecycle (a standing order); warriors physically exist only during a raid. (2) Flags do nothing outside a raid (no warriors to command) but may be pre-placed — takes effect at next deploy. (3) `RaidEvent.OnEnd` **clears all flags** to default so the next raid starts from "defend Citadel" unless re-rallied (simplest mental model; revisit in play-test). (4) Warriors **hold** on/near the flag (no patrol — patrol is explicitly OUT).

---

## 5. Trigger — repurpose `RaidButtonHandler` (EVT-04, D-03)

`RaidButtonHandler` today clones the Drought button and spawns enemies to the OPPOSITE edge with no AI (Phase 2 test harness). **Repurpose:** its onClick becomes `=> GameEventSystem.Instance.StartEvent<RaidEvent>()`. The button-clone + relabel-to-"Wywołaj najazd" scaffolding is reusable as-is; delete/retire the old `SpawnEnemyWave` opposite-edge logic.

`RaidEvent` is a plain C# class (not a MonoBehaviour) so it can't hold SerializeFields. **Add a `RaidConfig` MonoBehaviour singleton** (`RaidConfig.Instance`) holding the tunable knobs — `baseHpBudget`, `perDayHpBudget`, `dmgPerMinBudget`, `warningSeconds`, edge/spawn params, `aggroRadius` defaults — which RaidEvent reads in OnStart (null-safe fallback to hardcoded defaults). Satisfies BAL-01 (everything SerializeField) and is Phase 8/13-ready. `RaidButtonHandler` can carry these fields itself if a separate config object is overkill — either is fine; `RaidConfig` is cleaner.

**Warning/countdown** (ROADMAP crit 1 "po krótkim warningu np. 10s"): the rich countdown HUD is Phase 7 (UI-01). For Phase 5, an optional `warningSeconds` delay in RaidEvent.OnStart (start a timer; enemies spawn after the delay) makes the criterion testable now; `0` = instant. Keep it minimal.

---

## 6. Raid lifecycle / end detection (D-04, ENEMY-05, CIT-04 hook)

- **Live-enemy tracking:** an **enemy registry** (static add/remove in `Enemy.OnEnable/OnDisable`) + a live count — symmetric with the defender registry, avoids null-checking Destroyed objects in a list.
- **End (D-04):** live enemy count hits 0 → `RaidEvent.Finish()` → `OnEnd` returns survivors → `GameEventSystem` removes the event + logs "Najazd zakończony!" (Phase 7 adds "Najazd odparty!"). EVT-06 lock releases automatically.
- **Single-wave vs waves (ENEMY-05):** Phase 5 = single spawn at OnStart. Waves are "do ustalenia balans w Phase 13". Keep spawning in a `SpawnWave()` method so Phase 13 can add timing without restructuring.
- **Lose detection (CIT-04 hook, D-04):** Game Over SCREEN is Phase 7. Phase 5 only **detects** Citadel HP==0: `RaidEvent.OnTick` (or a tiny `CitadelWatcher`) checks `citadelHealth.CurrentHP <= 0` → log "Cytadela zniszczona!" + raise a hookable `static event Action OnCitadelDestroyed` (Phase 7 subscribes) and optionally end the raid. Do NOT build the Game Over UI here.
- **"Ostatni wojownik padł → cywile bronią" (D-04):** Phase 6, NOT here. Phase 5 only keeps the death pipeline intact so Phase 6 can detect "0 living warriors".

---

## 7. Performance (PATH-04, ~30 enemies + ~15 defenders)

- Phase 2 A* is O(cells) with a linear open-list scan on 50×50 — fine for occasional re-paths, NOT per-frame. Each AI re-paths only every `repathInterval` (~0.5 s), and only on target/grid change → ~45 agents × ~2 paths/s ≈ 90 FindPath/s worst case. Acceptable; watch it.
- **Stagger re-paths:** give each AI a random initial offset on its `repathInterval` timer so all 45 agents don't FindPath on the same frame. Cheap, high-value.
- AI nearest-target scans iterate the bounded registries (≤15 defenders / ≤30 enemies), never `FindObjectsOfType` in a tick.
- Cache Citadel ref + footprint ring once per raid.
- `Unit.CombatTick` is already allocation-free (fixed offsets, dict lookups).
- Quick FPS≥30 sanity check belongs in the Phase 5 manual checklist (formal BAL-02 is Phase 13).

---

## 8. Unity 6 specifics / gotchas

- **`FindObjectsOfType` is obsolete in Unity 6** → new Phase 5 code should use `FindObjectsByType<T>(FindObjectsSortMode.None)` for one-shot scene scans (e.g. caching the Citadel at raid start). Existing code still uses the old API (warns, compiles); don't add new warnings. Confirm exact Unity version in `ProjectSettings/ProjectVersion.txt` before coding.
- **Static registries + domain reload:** with "Reload Domain" disabled, `static` collections/events persist between play sessions → stale entries. Clear static registries in a `[RuntimeInitializeOnLoadMethod]` or manager Awake. Keep the codebase's symmetric `+=/-=` discipline (`GridManager.OnGridChanged`, `Unit.OnUnitDied`).
- **RaidEvent is plain C#, not MonoBehaviour:** it runs on the main thread inside `GameEventSystem.Update`, so scene scans are legal — keep heavy scans in OnStart, not OnTick.
- **`secondsPerCell` default 1.2 s** for all unit types; speed differentiation is Phase 8 (EnemyData). Fine for Phase 5.

---

## 9. How this composes WITHOUT breaking existing systems

| Existing system | Phase 5 interaction | Breakage risk |
|---|---|---|
| `Unit.CombatTick` / melee freeze (Phase 3) | Reused untouched; AI only issues `MoveTo`. Add read-only `IsEngagedInMelee` getter (additive). | Low |
| `Pathfinder` (Phase 2) | Reused untouched; AI calls `MoveTo`→`FindPath`, throttled. | Low |
| `GameEventSystem` Strategy (Phase 1) | RaidEvent slots in like DroughtEvent. ONE seam: `BaseGameEvent.Finish()` for kill-all end. | Medium — keep Drought timer (EVT-02 regression test) |
| `Health` on Citadel (Phase 3) | Enemy AI calls `TakeDamage`. No change to `Health`. | Low |
| `WorkerSlots` / `PopulationManager` (Phase 4) | Deploy reads `assignedWorkers`; death pipeline (`OnUnitDied`) stays; add `RemoveOneSilently()` to reconcile dead deployed warriors. | **HIGH — bookkeeping double-count if reconciliation wrong** |
| `BuildingPanelController` (Phase 4) | Add "Flaga" button to the Koszary branch (additive). | Low |
| `BuildingSystem` ghost + click arbitration (Phase 4) | New `FlagPlacement` mirrors the ghost/click pattern; `BuildingSelector` gets `IsPlacingFlag` early-return analogous to `IsPlacing`. | **MEDIUM — left/right-click arbitration across 3 components** |
| `RaidButtonHandler` (Phase 2 test) | Repurpose onClick → `StartEvent<RaidEvent>()`; move budget knobs to `RaidConfig`. | Low — always a placeholder |
| `DayNightCycle.DayNumber` (Phase 10) | Read for escalation budget. Read-only. | Low |
| Phase 4.1 healing (injured→heal) | Warrior deaths during raid feed it correctly IFF reconciliation is right. | Tied to the HIGH risk above |

---

## 10. Recommended build order (dependency / risk)

1. **05-01 — RaidEvent + Enemy AI + Citadel attack + lifecycle/escalation/EVT-06** (visible spine: button → enemies march from one edge → hit Citadel → HP drops → all dead → raid ends; EVT-06 blocks during Drought). Covers ENEMY-01/02/03, COMBAT-05, CIT-02, EVT-03/04/06, ENEMY-04 budget, ENEMY-05 (single wave), D-04 end + lose hook. Includes the `BaseGameEvent.Finish()` seam, `RaidConfig`, Citadel-ref cache, enemy/defender registries, `Unit.IsEngagedInMelee`. Highest value; validates everything downstream.
2. **05-02 — Warrior deploy/return + reconciliation + WarriorAI default defense** (warriors materialize from Koszary at raid start, fight, survivors return, deaths reconcile counters). Covers D-02, COMBAT-06 reuse. Hosts the HIGH-risk population bookkeeping. Depends on 05-01 (RaidEvent lifecycle + registries + shared AI helpers).
3. **05-03 — Flag rally** (RallyController per Koszary, panel "Flaga" button, FlagPlacement ghost+arbitration, aggro-en-route resume, cancel, flag-cleanup-on-end). Covers RALLY-01, D-02a/b/c/d. Riskiest UX (MEDIUM click arbitration) but isolated. Depends on 05-02 (WarriorAI reads rally target).

End-detection + escalation + lose hook fold into 05-01 (tightly coupled to RaidEvent); flag-cleanup-on-end folds into 05-03. No separate 4th plan needed.
