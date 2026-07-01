# Phase 13: Balance & Integration Test — Research

**Researched:** 2026-05-30
**Branch:** feature/phase-13-plan
**Status:** Ready for planning
**Requirements:** BAL-01, BAL-02 (+ known-issue cleanup incl. B1)

> Final phase. Depends on ALL prior phases (1-12 + 04.1/04.2). This is mostly a
> **value-tuning + verification** phase, NOT new-feature code. Two code touches are
> nominally in scope: (a) the **B1 placement/footprint fix** — but it appears to be
> **already fixed** in the current worktree (see §2, degrades to verification), and
> (b) iterative balance-value edits. Everything else is scripted human play-test
> scenarios + a perf-check method.

---

## 1. Balance-Knob Inventory (BAL-01)

BAL-01 requires *all* key stats to be `SerializeField`/`public` in the inspector
(or on a ScriptableObject) so they can be tuned without recompiling. The audit below
reflects the **actual code read** in the worktree. **Verdict: the vast majority are
already exposed**; the BAL-01 gaps belong to not-yet-built phases (8, 12).

Legend: ✅ exposed & editable · ⚠️ exposed but needs attention (override / dup / sync) · ❌ missing/hardcoded · ⛔ blocked (owning phase not built)

### 1.1 Units — combat & movement
File: `Assets/Scripts/Units/Unit.cs` (abstract base)

| Knob | Field | Default | Status |
|------|-------|---------|--------|
| Max HP | `public int maxHP` | 10 | ✅ |
| Current HP | `public int currentHP` | 10 | ✅ |
| Damage | `public int damage` | 5 | ✅ |
| Attack interval (s) | `public float attackInterval` | 1 | ✅ |
| Move speed (s/cell) | `protected float secondsPerCell` (SerializeField) | 1.2 | ✅ |

> Note: there is **no `attackRange` field** on `Unit`. Melee is hardcoded to 8-adjacency
> in `CombatTick`/`FindNearestHostileNeighbor`. The ranged `attackRange` knob arrives
> with Phase 9 (RANGE-01) via `EnemyData.attackRange`. BAL-01's "range" knob is therefore
> **Phase 8/9-owned**, not present today.

File: `Assets/Scripts/Units/Warrior.cs`
- ⚠️ **`Awake()` HARDCODES stats, ignoring inspector values:** `maxHP=50; currentHP=50; damage=10; attackInterval=1.0f;` (unconditional assignment, not a floor-clamp). Any inspector edit to a Warrior's HP/damage is overwritten on spawn. For BAL-01 ("ready for iterative balancing without recompile") this means warrior base stats are **NOT inspector-tunable today** — they're code constants. **Fix in scope:** move these to SerializeField defaults and stop overwriting in `Awake` (or guard behind an `applyDefaults` toggle).
- `UnitColor` is a hardcoded `Color.blue` getter (cosmetic, fine).
- ❌ **Warrior levels (TRAIN-03) not in code.** No `level`/`ApplyLevel`. Per Phase 12 plan (`12-01`): level will live on `WorkerSlots` (per-Koszary), with `Warrior.ApplyLevel(int)` mapping L1 50/10, L2 60/12, L3 75/15 via SerializeField multipliers, seeded at deploy. **BAL-01 for warrior levels is blocked on Phase 12.**

File: `Assets/Scripts/Units/Civilian.cs`
- ⚠️ Same pattern: `Awake()` hardcodes `maxHP=10; currentHP=10; damage=3; attackInterval=1.2f;`. Civilian-defender stats (DEF-07: lower than warrior) are these code constants — **not inspector-tunable today**. Same fix as Warrior.

File: `Assets/Scripts/Units/Enemy.cs`
- ⚠️ Same pattern: `Awake()` hardcodes `maxHP=20; currentHP=20; damage=8; attackInterval=1.0f;`. Comment: "Phase 8 replaces this with EnemyData SO + 3 types". So the single placeholder enemy's stats are code constants until Phase 8's `EnemyData` becomes the source of truth.

**Important reframing of D-01:** D-01 / 13-CONTEXT say "wszystkie staty jako SerializeField (w większości już są)". On `Unit` the *fields* are SerializeField, BUT the three subclasses **overwrite them in `Awake()`**, so for Civilian/Warrior/Enemy the effective values are hardcoded. Making subclass stats genuinely inspector-driven is the **main BAL-01 code task** of Phase 13.

### 1.2 Day/Night cycle
File: `Assets/Scripts/Core/DayNightCycle.cs`

| Knob | Field | Default | Status |
|------|-------|---------|--------|
| Day length (s) | `dayDuration` | 180 | ✅ |
| Night length (s) | `nightDuration` | 90 | ✅ |
| Running | `isRunning` | true | ✅ |
| Night overlay alpha | `nightAlpha` | 0.4 | ✅ |
| Fade duration (s) | `fadeDuration` | 2.5 | ✅ |
| Skip-phase debug key | `skipPhaseKey` | N | ✅ |

- ✅ DAYNIGHT-01 satisfied. ⚠️ `dayDuration`/`nightDuration` are **private SerializeField with NO public getter** — `HealingManager` explicitly notes it "can't read these publicly" and keeps its own copy (see §1.5). A public getter would let other systems avoid duplicating the constant.

### 1.3 Recruit / build / production costs
File: `Assets/Scripts/Buildings/BuildingData.cs` (ScriptableObject) + assets in `Assets/Scripts/Buildings/Data/`

| Knob | Field | Status |
|------|-------|--------|
| Grid footprint | `gridSize` (Vector2Int) | ✅ |
| Wood/stone build cost | `woodCost`, `stoneCost` | ✅ |
| Population provided (Dom) | `populationProvided` | ✅ |
| Max workers | `maxWorkers` | ✅ |
| Is barracks | `isBarracks` | ✅ |
| Recruit extra cost | `recruitWoodCost`, `recruitStoneCost` | ✅ |
| Is healer (hospital) | `isHealer` | ✅ |
| Production resource/amount/interval | `isProducer`,`producedResource`,`productionAmount`,`productionInterval` | ✅ |
| Can be destroyed | `canBeDestroyed` | ✅ |
| Building HP target | `maxHP` | ✅ |

- ✅ All build/recruit/production knobs are SO fields. Existing assets: `Citadel`, `House`, `WheatField`, `Quarry`, `Sawmill`, `Gatherers` (+ untracked `Koszary.asset`, `Hospital.asset` in the shared checkout).
- ✅ **Citadel asset confirmed:** `Assets/Scripts/Buildings/Data/Citadel.asset` → `buildingName: Cytadela`, `gridSize: 3×3`, `maxHP: 150`, `canBeDestroyed: 0`. CIT-01's 150 is a reachable, inspector-editable SO value. (Resolves prior O-7.)
- ❌ **Training (bread) cost knob not present.** Per Phase 12 plan, `trainBreadCost` (default 1) will be a SerializeField on `WorkerSlots`. **Blocked on Phase 12.**
- `ProductionBuilding` mirrors `producedResource`/`productionAmount`/`productionInterval` as its own SerializeFields (seeded from `BuildingData` at place time) ✅.

### 1.4 Raid budget / escalation / spawn
File: `Assets/Scripts/Events/RaidConfig.cs` — **a MonoBehaviour singleton** (NOT a ScriptableObject; correction to the D-01 wording "RaidConfig"). Attached to a scene GameObject; `RaidEvent` reads it null-safely with hardcoded fallbacks.

| Knob | Field | Default | Status |
|------|-------|---------|--------|
| Base HP budget (Day 1) | `baseHpBudget` | 60 | ✅ |
| HP budget per extra day | `perDayHpBudget` | 20 | ✅ |
| Dmg/min budget (Phase 8 reserve) | `dmgPerMinBudget` | 0 | ✅ (unused) |
| Warning before spawn (s) | `warningSeconds` | 4 | ✅ |
| Max enemies per raid (hard cap) | `maxEnemiesPerRaid` | 30 | ✅ |
| Default enemy aggro radius | `defaultAggroRadius` | 3 | ✅ |
| Enemy re-path interval (s) | `repathInterval` | 0.5 | ✅ |

- ✅ Raid budget/spawn/AI knobs all exposed. Budget scales with day: `hpBudget = base + perDay*(DayNumber-1)` (`RaidEvent.OnStart`). Single enemy HP for budgeting is `const int ENEMY_HP = 20` in `RaidEvent` (Phase 8 swaps to a per-type table).
- ❌ **Auto-raid timing/escalation knobs do NOT exist.** There is no `autoRaidEnabled`, no `firstRaidMin/MaxSeconds`, no `raidInterval`/`intervalDecay`. Per REQUIREMENTS scope-change (2026-05-29): **EVT-05 auto-trigger is deferred** — only the manual "Wywołaj najazd" button exists (`RaidButtonHandler`). Auto-raid + escalation land with Phase 8. **D-03's "pierwszy auto-raid 60-120s" and S5 below are blocked on that work** (the 60-120 s window is a REQUIREMENTS target, not yet coded). This is the single biggest deviation from the 13-CONTEXT assumptions.

### 1.5 Healing
File: `Assets/Scripts/Core/HealingManager.cs`

| Knob | Field | Default | Status |
|------|-------|---------|--------|
| "Heal day" length (s) | `dayLengthSeconds` | 270 | ⚠️ |
| Home heal rate (/day) | `homeRatePerDay` | 0.5 (→2 days) | ✅ |
| Hospital heal rate (/day) | `hospitalRatePerDay` | 1.0 (→1 day, 2×) | ✅ |
| Bonus without worker | `allowBonusWithoutWorker` | false | ✅ |

- ⚠️ **`dayLengthSeconds = 270` is a duplicated/derived constant** = `dayDuration(180)+nightDuration(90)`. The field's own tooltip admits "DayNightCycle nie udostepnia tych pol publicznie, wiec trzymamy lokalna wartosc." If a designer rebalances day/night lengths, healing time silently drifts. **Recommended fix:** add public getters to `DayNightCycle` (`dayDuration`/`nightDuration` or a `FullDayLength`) and have `HealingManager` read them at runtime. Low risk.
- Heal rates are expressed as progress/day (0.5 home, 1.0 hospital) — clean single representation here.

File: `Assets/Scripts/Buildings/HospitalBuilding.cs`

| Knob | Field | Default | Status |
|------|-------|---------|--------|
| Patient slots | `patientSlots` | 2 | ✅ |

- ✅ HOSPITAL-01 bed count exposed. Worker slot (1) comes from `BuildingData.maxWorkers` on the Hospital asset (shared Phase-4 `WorkerSlots`), `HasWorker` reads it. The "2× faster" relationship is encoded once (via `home`/`hospitalRatePerDay`) — no duplicate multiplier here (correcting an earlier assumption). ✅

### 1.6 Enemy types (Phase 8 — not built)
- ❌ **`EnemyData.cs` does not exist** (grep for `EnemyData` matches only a comment in `Enemy.cs`). Phase 8 CONTEXT: `EnemyData` SO with `enemyName, maxHP, damage, speed, attackInterval, attackRange, isRanged, color, spawnWeight` + 3 assets (Wilk 15/3/0.4/range1, Łucznik 20/5/0.6/range4/ranged, Miecznik 35/8/0.8/range1). **All per-enemy-type balance knobs are blocked on Phase 8.**

### 1.7 Supporting economy knobs
- `ResourceManager.cs`: starting resources `drewno=50, kamien=30, zboze=20, maka=0, chleb=0, jagody=0` — all public ✅ (starting economy; relevant to early-game balance feel). (Note: differs from a hypothetical 100/100/50 — actual defaults are 50/30/20.)
- `PopulationManager.cs`: counts/roles only, no balance knobs (correct).
- `GridManager.cs`: `gridWidth=50, gridHeight=50, cellSize=1` (private SerializeField) ✅ — map size; relevant to 30+ unit pathfinding perf.
- `EnemyAI.cs`: `aggroRadius=3`, `repathInterval=0.5` SerializeField (seeded from RaidConfig) ✅.

### 1.8 BAL-01 summary
| Category | Status |
|----------|--------|
| Unit base FIELDS (Unit.cs) | ✅ SerializeField |
| **Civilian / Warrior / Enemy effective stats** | ⚠️ **overwritten in `Awake()` → NOT inspector-tunable** (main BAL-01 fix) |
| Warrior level scaling (L1-3) | ❌ Phase 12 |
| Day/night durations | ✅ (⚠️ no public getter → duplicated in HealingManager) |
| Build / recruit costs (SO + assets) | ✅ |
| Citadel HP=150 | ✅ Citadel.asset |
| Training (bread) cost | ❌ Phase 12 (`WorkerSlots.trainBreadCost`) |
| Raid budget / spawn / AI | ✅ |
| **Auto-raid timing/escalation (60-120s)** | ❌ Phase 8 (EVT-05 deferred — not coded) |
| Per-enemy-type stats (EnemyData) | ❌ Phase 8 |
| Healing rates / hospital | ✅ (⚠️ `dayLengthSeconds` dup constant) |

**Net BAL-01 work for Phase 13:**
1. **Make Civilian/Warrior/Enemy stats inspector-driven** (stop overwriting SerializeField in `Awake`). This is the real BAL-01 code task and the biggest knob-fidelity issue.
2. **Add public day-length getter** to `DayNightCycle`; have `HealingManager` read it (kill the duplicated 270 constant).
3. **Audit/confirm** all ✅ knobs are reachable on their scene objects / assets.
4. **Track gaps** owned by Phase 8 (EnemyData, auto-raid/escalation) and Phase 12 (warrior levels, bread cost) — ensure each is SerializeField when that phase lands.

---

## 2. B1 — 2×2 Building Overlaps Citadel (root cause + status)

### 2.1 STATUS: appears ALREADY FIXED in this worktree
`BuildingSystem.cs` already contains a "B1 fix" with a **consistent center-anchored
convention** across all three operations:
- `PlaceBuilding` (lines 103-110): `originX = gridPos.x - gridSize.x/2`, sprite drawn at `GridToWorld(gridPos)` (the hovered cell = visual center).
- `PlaceCitadel` (lines 388-391): same `gridPos - gridSize/2` origin.
- `UpdateGhostBuilding` (lines 449-459): same origin; validity check (`AreCellsOccupied`) uses the SAME origin/size the preview is drawn over.

So the check, the reserve, and the preview now all agree. **B1 therefore degrades to a
verification task** (EC-1), not a code task — UNLESS the human play-test still observes
overlap, in which case fall through to §2.3.

### 2.2 Root cause recap (anchor mismatch — for the record / regression guard)
The original B1 bug was a **footprint-anchor inconsistency**: the validity check &
reservation were **corner-anchored** (`baseCell + (x,y)`, x,y∈[0,size)) while the
preview sprite (centered pivot) rendered **centered** on the moused cell. For **odd
sizes** (1×1, 3×3) the corner-vs-center offset is symmetric/small and went unnoticed;
for **even sizes (2×2 Koszary)** the visual center sits on a cell *boundary*, so the
four cells the player saw under the preview were offset by one cell from the four cells
actually checked/reserved → the preview could read "valid" over Citadel cells while the
check inspected a different (free) quad → illegal overlap. The fix unified everything on
**center-anchored** (`origin = hovered - size/2`).

**Residual risk to verify (secondary root cause):** overlap detection only works if the
Citadel's footprint cells are actually marked in `GridManager.occupiedCells`. The Citadel
is placed at runtime via `PlaceBuilding`/`PlaceCitadel`, both of which DO call
`SetCellsOccupied(origin, gridSize, true)`. So a runtime-placed Citadel registers its 3×3
cells correctly. **If** a Citadel were ever pre-placed in the scene (not via these paths),
its cells would NOT be registered and nothing could detect overlap — confirm during EC-1
that the Citadel reserves its cells (try removing a tile under it, or attempt a 2×2 over it).

### 2.3 Fix approach IF EC-1 still fails (fallback only)
1. Re-confirm `PlaceBuilding`, `PlaceCitadel`, `UpdateGhostBuilding` use the identical
   `origin = gridPos - gridSize/2` + same `AreCellsOccupied(origin,size)` check (they do today).
2. If a scene-placed Citadel doesn't register cells, add a `Start()` on `Building`/
   `CitadelTarget` that calls `GridManager.SetCellsOccupied(gridX, gridY, gridSize, true)`.
3. Consider a single shared `FootprintCells(origin,size)` helper to prevent future drift
   (defensive; not required since the three sites already match).

**Code scope (only if needed):** `BuildingSystem.cs` and/or Citadel cell registration.
No new systems.

---

## 3. Integration Test Scenarios (BAL-02 / D-02)

Human play-test scripts (SDK cannot drive the Unity editor). Each: setup → trigger →
expected → pass/fail. All require FPS ≥ 30 and zero Console exceptions.

> **Hard dependency:** each scenario needs its upstream phase **built and in the scene**.
> Today only Phases 1-3, 10 are fully built; 4/4.1 are "code done, scene/UI pending";
> 5/6/7/8/9/11/12 are plan-only. The scripts are authored now so execution is a pure
> checklist once upstream lands. See §5.

### S1 — Raid by day, 3 warriors L1, mixed enemies (BAL-02 #1)
- **Setup:** Day phase. Koszary with 3 recruited warriors (L1). Citadel HP=150. Enemy mix (e.g. 3 wolves + 1 archer) once Phase 8 exists.
- **Trigger:** Click "Wywołaj najazd".
- **Expected:** Warning (~4 s) → enemies spawn on a random edge → march to Citadel ring / hunt defenders in aggro radius → warriors deploy from Koszary → raid ends on kill-all OR Citadel falls (both reachable).
- **Pass:** FPS ≥ 30; no exceptions; raid terminates cleanly (no stuck units; `UnitRegistry.EnemyCount` reaches 0). **[BLOCKED:P5 deploy(05-02), P6, P8 mix]**

### S2 — Raid at night (warriors wake, civilians home) (BAL-02 #2)
- **Setup:** Night phase (units sleeping/invisible; production paused). ≥1 warrior in Koszary.
- **Trigger:** "Wywołaj najazd" at night.
- **Expected:** Warriors wake/deploy (WORKFLOW-05 exception); civilians stay hidden; production stays paused.
- **Pass:** Warriors engage; civilians do NOT spawn; FPS stable; no sleep/awake desync. **[BLOCKED:P5,P6,P11]**

### S3 — Raid with no warriors (civilians defend) (BAL-02 #3)
- **Setup:** Zero warriors. Civilians assigned to production.
- **Trigger:** "Wywołaj najazd".
- **Expected:** Civilians spawn as defenders with lower HP/damage than a warrior (DEF-06/07).
- **Pass:** Civilian-defenders appear/fight; visibly weaker than a warrior; FPS ≥ 30. **[BLOCKED:P5,P6]**

### S4 — Raid with L3 warriors (visible difference) (BAL-02 #4)
- **Setup:** 3 warriors trained to L3 (75 HP/15 dmg). Same enemy comp as S1.
- **Trigger:** "Wywołaj najazd".
- **Expected:** Raid resolves noticeably faster / fewer warrior deaths vs S1 — proves training pays off.
- **Pass:** Measurable delta vs S1; FPS ≥ 30. **[BLOCKED:P5,P12]**

### S5 — Auto-raid grace timing (D-03 / EC-2)
- **Setup:** Fresh game, Citadel placed, auto-raid enabled.
- **Trigger:** Wait.
- **Expected:** First auto-raid ∈ [60,120] s; subsequent raids escalate (interval shrinks, budget grows).
- **Pass:** First-raid timestamp in window; no early/duplicate. **[BLOCKED:P8 — auto-raid/EVT-05 not coded; today only manual button]**

### S6 — Susza-lock (EVT-06) (BAL-02 #5 / edge)
- **Setup:** Trigger Susza first (active, 120 s).
- **Trigger:** "Wywołaj najazd" while Susza active (and vice versa).
- **Expected:** Second event blocked; `GameEventSystem.StartEvent` logs "Zdarzenie już aktywne!"; only one `activeEvents` entry.
- **Pass:** Block + log; no raid; no exception. **TESTABLE NOW** (`GameEventSystem` guard + `RaidButtonHandler` exist; needs the raid button wired in scene per Phase 5).

### Edge cases / known issues (D-03)
- **EC-1 (B1):** 2×2 Koszary cannot overlap the 3×3 Citadel from any of 4 approach directions; preview red over any Citadel cell; placement refused. **TESTABLE NOW** (B1 fix already in code — this is the verification of §2).
- **EC-2:** First auto-raid ∈ [60,120] s (= S5). **[BLOCKED:P8]**
- **EC-3:** 30+ enemies pathfinding simultaneously, FPS ≥ 30 (PATH-04 at peak budget `maxEnemiesPerRaid=30`). **Perf risk:** `Unit.FindNearestHostileNeighbor` is allocation-free (fixed 8 offsets, O(1)/unit) — good. `EnemyAI` uses `UnitRegistry.Defenders` (cached), re-path throttled at 0.5 s with random stagger — good. The remaining O(n) scan is per-enemy defender search over `UnitRegistry.Defenders` each throttle tick (acceptable at these counts). `RaidEvent.FindCitadel` runs once per raid (cached in `CitadelTarget`). **[BLOCKED:P5,P8]**
- **EC-4:** Population ↔ physical-settler reconciliation (04.2) — no desync after recruit / death→injured / heal-return / raid deploy-return. Verify `PopulationManager` counts (Warriors/Workers/Unassigned/Injured + used/current/max) stay consistent with physical units before and after a full raid. **[BLOCKED:P5 deploy/return(05-02), 04.2 built]**

---

## 4. Performance Check Method (FPS ≥ 30)

Human-verified (SDK can't drive the editor).
1. **Stats overlay (primary):** Game view → **Stats** → FPS. Watch during peak raid (≈30 enemies + 5-15 defenders). Pass = ≥ 30. Prefer a standalone **Build** for a true number (Editor overstates overhead).
2. **Profiler (if it dips):** Window → Analysis → Profiler, CPU track. Likely hotspots given the actual code:
   - Per-enemy defender scan over `UnitRegistry.Defenders` each 0.5 s throttle tick (cheap at these counts; watch if defender count grows).
   - Pathfinding storms: `OnGridChanged` only fires on build/destroy (not during a raid), and `EnemyAI` de-dupes identical MoveTo goals — so re-path is bounded. Confirm no enemy re-paths every frame.
   - `RaidEvent`/lookup uses `FindObjectsByType` ONCE per raid (cached) — fine.
3. **Acceptance:** record FPS for S1, S2, S3 (+S4 once P12) and EC-3. Any dip < 30 → perf follow-up (don't silently pass).

Optional in-build FPS counter = **new code**; defer unless the tester wants it (O-5).

---

## 5. Dependencies & Build-State Reality Check

**Phase 13 depends on ALL prior phases.** Actual code state (from this audit):

| System | Code state | Affects |
|--------|-----------|---------|
| Units / movement / pathfinding (1-2) | ✅ built | all scenarios |
| Combat / Citadel HP (3) + Citadel.asset(150) | ✅ built | S1-S6 |
| Koszary / recruit / workers / heal hooks (4/4.1) | "code done", scene/UI + test pending | S1,S3,S4,EC-4 |
| Physical settlers / reconciliation (04.2) | plan only | EC-4 |
| **Raid event / enemy AI (5-01)** | **RaidEvent + EnemyAI + RaidConfig + CitadelTarget CODE EXISTS**; warrior deploy/return (05-02) + flag rally (05-03) are **stubs/plans** | S1-S6, EC-3 |
| Civilian hide/defend (6) | not started | S1,S2,S3 |
| Raid UI / game over (7) | not started | S1 outcome visibility |
| **Enemy types / EnemyData + auto-raid (8)** | **not started** | mixed-enemy scenarios, S5/EC-2 |
| Ranged combat (9) | not started | archer behavior |
| Day/night (10) | ✅ built | S2, S5 |
| Daily routine (11) | not started | S2 sleep/wake |
| **Training / levels (12)** | **not started** | S4, bread cost |

**Conclusion:** Phase 13 is correctly LAST. Deliverables (knob audit, B1 verification,
scenario scripts, perf method) can be authored now; the **BAL-01 stat-override fix and
day-length getter can be done now**; but **scenario execution + final value tuning are
blocked until Phases 5(02), 6, 7, 8, 9, 11, 12 are built**. Notably, **S5/EC-2 (auto-raid
60-120 s) are blocked on Phase 8** because EVT-05 (auto-trigger + escalation) was
deliberately deferred and is not coded today.

---

## 6. Open Questions (with recommended defaults)

- **O-1 — Is B1 already fixed?** **YES, in code** (§2.1). **Default:** Phase 13 only
  *verifies* B1 (EC-1); fall through to §2.3 only if the play-test still shows overlap.
- **O-2 — Footprint anchor convention?** **Already center-anchored** (`hovered - size/2`)
  and consistent across check/reserve/preview. **Default:** keep as-is; optionally add a
  shared `FootprintCells` helper to prevent regression.
- **O-3 — Civilian/Warrior/Enemy `Awake()` stat overwrite?** **Default: remove it** —
  make the subclass stats SerializeField defaults so the inspector is authoritative
  (this is the real BAL-01 fix). Keep `currentHP = maxHP` initialization but don't
  hardcode `maxHP`/`damage`.
- **O-4 — Single source of truth for day length?** **Default:** add public getter(s) to
  `DayNightCycle`; `HealingManager` reads `dayDuration` (+ `nightDuration`) instead of its
  local `dayLengthSeconds = 270`. Low priority but cheap.
- **O-5 — Add a runtime FPS counter?** **Default: no** — use Stats/Build; add code only if asked.
- **O-6 — Final balance numbers?** **Default:** start from current defaults
  (Citadel 150; Warrior 50/10; Civilian 10/3; Enemy 20/8; budgets 60+20/day; day/night
  180/90; recruit/build costs per assets) and tune iteratively against scenario outcomes
  — do NOT pre-decide (CLAUDE.md "Game balance: iteracyjnie").
- **O-7 — Citadel HP/asset location?** **RESOLVED:** `Citadel.asset` has `maxHP:150`,
  `gridSize 3×3`, `canBeDestroyed:0`. Inspector-editable. No action.
- **O-8 — Auto-raid (S5/EC-2) — fold into Phase 8 or add knobs in Phase 13?** Auto-raid
  is Phase 8 scope (EVT-05 deferred there). **Default:** Phase 13 does NOT implement
  auto-raid; S5/EC-2 are run after Phase 8. If Phase 8 slips, S5/EC-2 are marked N/A and
  the 60-120 s requirement is verified there.

---

*Research complete: 2026-05-30 · Phase 13 (final) · planning only, no game code touched.*
