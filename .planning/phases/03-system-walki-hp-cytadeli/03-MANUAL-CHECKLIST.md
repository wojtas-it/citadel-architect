# Phase 3 — Manual Verification Checklist

**Phase:** 03-system-walki-hp-cytadeli
**For:** `/gsd:verify-work` and human play-mode test
**Project convention:** No automated tests — Unity Editor Play mode is the only verification surface (per
CLAUDE.md Constraints + confirmed Phase 1/2). This checklist IS the verification surface for COMBAT-01..06 +
CIT-01.

> Phase 3 is CODE-ONLY. No scene file was edited. The HP bar is runtime-instantiated; Citadel HP is code +
> the `Citadel.asset` value (data, not scene). Combat is fully autonomous — there are no player attack orders.

## Prep (one-time, before first test)

1. Open Unity Editor with this project and let it recompile (`Assets/Scripts/Combat/` is a new folder — Unity
   regenerates any missing `.meta` automatically; the ones committed should already be valid).
2. Console must be CLEAN after compile — **no compile errors**. (If a `.meta` GUID clash warning appears,
   delete the committed `.meta` for that script and let Unity regenerate — harmless.)
3. Open `Assets/Scenes/GameScene.unity`.
4. In Hierarchy, pick a GameObject (e.g. `HUDController` or `GameManager`). In Inspector **Add Component** →
   `RaidButtonHandler` (defaults: `enemyCount=4`) and **Add Component** → `DebugSpawnInput` (defaults:
   `1`/`2`/`3` = Civilian/Warrior/Enemy at the mouse cursor). Re-use the existing attach if still present.
5. **Save scene** (`Ctrl+S`).

**How to spawn units (test sandbox — D-04):**
- **Hot-keys 1 / 2 / 3** — hover the mouse over an empty grid cell, press `1` (Cywil / gray), `2` (Wojownik /
  blue), `3` (Wróg / red) to spawn a single unit at that exact cell. **This is the main tool for the combat
  tests** — spawn a defender and an enemy on ADJACENT cells.
- **"Wywołaj raid"** button (top-right HUD) — spawns `enemyCount` enemies on a random edge (they cross the
  map with no AI — Phase 5 adds targeting). Useful for the melee-on-contact and stress observation.

**How to read HP:** select a spawned unit in the Hierarchy during Play → the Inspector shows
`currentHP / maxHP / damage / attackInterval` live. The on-screen `GameLog` (and the Console) show the Polish
attack/death lines. Each unit also has a small **HP bar** floating above it that shrinks as it takes damage.

---

## Criterion 1: Every unit has currentHP / maxHP / damage / attackInterval in the inspector (COMBAT-01, COMBAT-02)

> ROADMAP success criterion 1: *Każda jednostka (cywil/wojownik/wróg) ma w inspectorze widoczne `currentHP`,
> `maxHP`, `damage`, `attackInterval`.*

**Goal:** All four combat stats are visible and per-type on each unit.

**Steps:**
1. Press **Play**. Place the Cytadela so the game enters `Playing`.
2. Hover an empty cell, press `1` → a gray **Cywil** spawns. Select it in the Hierarchy.
3. In the Inspector (Unit component) confirm: `maxHP = 10`, `currentHP = 10`, `damage = 3`, `attackInterval = 1.2`.
4. Press `2` → blue **Wojownik**: confirm `maxHP = 50`, `currentHP = 50`, `damage = 10`, `attackInterval = 1`.
5. Press `3` → red **Wróg**: confirm `maxHP = 20`, `currentHP = 20`, `damage = 8`, `attackInterval = 1`.

**Grep aside:** `Unit.cs` has `[SerializeField] public int damage` + `[SerializeField] public float
attackInterval` next to `maxHP/currentHP`; each subclass `Awake` sets the values above.

**PASS:** All four fields show on every type with the per-type values listed.
**FAIL:** Any field missing from the inspector, or wrong per-type value.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 2: Defender attacks adjacent enemy every attackInterval, HP drops by damage (COMBAT-03, COMBAT-06)

> ROADMAP success criterion 2: *W teście debug: spawn wojownika obok wroga → wojownik atakuje wroga co
> `attackInterval` sekund, HP wroga maleje o `damage`, widoczne w inspectorze lub debug HUD.*

**Goal:** Two hostile units on ADJACENT cells fight autonomously — each `attackInterval` the attacker deals
`damage`, the target's HP bar shrinks, and Polish log lines appear. No player input.

**Steps:**
1. Press Play, place Cytadela.
2. Hover a cell, press `2` (Wojownik). Hover the **immediately adjacent cell** (orthogonal or diagonal) and
   press `3` (Wróg). They are now 8-adjacent.
3. Select the **Wróg** in the Hierarchy and watch its `currentHP` in the Inspector.
4. Observe: roughly **every 1.0s** the Warrior hits the enemy for **10** (`20 → 10 → 0`), and the enemy hits
   the Warrior for **8**. The HP bars over both shrink. The `GameLog`/Console shows Polish lines:
   `Wojownik zaatakował Wroga (-10 HP)` and `Wróg zaatakował Wojownika (-8 HP)` (UTF-8 — `ł`, `ó` render
   correctly, NOT mojibake).
5. Confirm BOTH directions fight (defender→enemy AND enemy→defender) — combat is mutual and autonomous.

**Grep aside:** `Unit.CombatTick` accumulates `Time.deltaTime`, fires at `>= attackInterval`, calls
`target.TakeDamage(damage)` + `Debug.Log($"{TypeName} zaatakował {target.TypeName} (-{damage} HP)")`.

**PASS:** Enemy HP drops by `damage` once per `attackInterval`; HP bars shrink; Polish attack lines appear;
both units attack each other.
**FAIL:** No attack; HP unchanged; wrong cadence (continuous/no interval); no log; mojibake; only one side
attacks.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 3: HP ≤ 0 → GameObject destroyed (COMBAT-04)

> ROADMAP success criterion 3: *Gdy HP jednostki spadnie do 0, GameObject zostaje zniszczony (Destroy), slot
> populacji wraca dla cywila lub przepada dla wojownika.*
>
> **Phase 3 scope note (D-02):** the **Destroy + death log** part is THIS phase. The **population slot**
> return/loss is **explicitly deferred to Phase 4** (recruitment/Koszary assignment don't exist yet), so there
> is intentionally NO PopulationManager change on death in Phase 3. Verify Destroy + log only.

**Goal:** When a unit's HP reaches 0 it is removed from the scene with a Polish death log, and its grid cell
is freed (no ghost occupancy).

**Steps:**
1. Press Play, place Cytadela.
2. Spawn a **Wojownik** (`2`) next to a **Wróg** (`3`) and let them fight (Criterion 2). The Warrior (50 HP,
   takes 8/hit) outlasts the enemy (20 HP, takes 10/hit) — the **enemy dies first** after ~2 hits.
3. At the moment the enemy's HP hits 0: confirm the **red square + its HP bar disappear** (GameObject
   destroyed) and the `GameLog`/Console shows `Wróg zginął` (UTF-8 — `ó` renders).
4. Confirm the Warrior **keeps fighting nothing now** (it stops attacking once the hostile neighbor is gone)
   and **resumes any movement** it had — it does not freeze.
5. **Occupancy freed check:** spawn a new unit (`1`/`2`/`3`) on the **exact cell** the dead enemy occupied —
   it must spawn successfully (no "komórka zajęta przez jednostkę" overwrite warning lingering from the dead
   unit). The `OnDestroy` occupancy unregister works.
6. **No population side-effect (D-02):** confirm the populacja readout in the HUD does NOT change on this death
   (population integration is Phase 4 — absence here is correct, not a bug).

**Grep aside:** `Unit.Die()` sets `isDead`, logs `zginął`, `Destroy(gameObject)`; NO `PopulationManager` call;
`OnDestroy()` still calls `UnregisterUnit`.

**PASS:** Dead unit's GameObject + HP bar removed; `Wróg zginął` logged; the freed cell accepts a new spawn;
populacja unchanged.
**FAIL:** Any of: unit stays after HP 0; no death log; mojibake; freed cell rejects a new unit (ghost
occupancy); a console exception on death; populacja changes (would mean a stray Phase-4 hook leaked in).

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 4: Attack works ONLY in 8-adjacency — no attack at distance ≥ 2 (COMBAT-03)

> ROADMAP success criterion 4: *Atak działa tylko w 8 sąsiednich komórkach (melee) — jednostki nie atakują z
> dystansu 2+.*

**Goal:** A hostile unit two or more cells away is NEVER attacked; combat only triggers on the 8 immediate
neighbors.

**Steps:**
1. Press Play, place Cytadela.
2. Spawn a **Wojownik** (`2`). Spawn a **Wróg** (`3`) **two cells away** (leave one empty cell between them,
   orthogonally or diagonally) so they are NOT 8-adjacent.
3. Watch for ~5 seconds: confirm **neither unit's HP changes**, **no HP bar shrinks**, and **no attack log
   appears** — they just sit there (no AI movement in Phase 3, so they stay apart).
4. Now spawn a second **Wróg** (`3`) on a cell **directly adjacent** to the Warrior. Confirm the Warrior
   **immediately begins attacking that adjacent enemy** (HP drops, log appears) while still **ignoring** the
   distance-2 enemy.
5. (Optional) Confirm all 8 neighbor positions trigger combat: repeat with the enemy placed on a diagonal
   neighbor — diagonal adjacency must also fight (8-adjacency, not just 4).

**Grep aside:** `Unit.FindNearestHostileNeighbor` iterates exactly the 8 offsets in `Neighbors8` via
`GridManager.GetUnitAt`; a distance-2 cell is never in that set.

**PASS:** Distance-2 units never fight; an adjacent unit (ortho OR diagonal) immediately triggers combat.
**FAIL:** Units attack across a gap (distance ≥ 2); diagonal adjacency does NOT trigger combat.

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Criterion 5: Citadel has currentHP = 150 / maxHP = 150, readable (CIT-01)

> ROADMAP success criterion 5: *Cytadela ma `currentHP=150`, `maxHP=150` (jeszcze nie ginie, ale wartości są
> ustawione i czytalne).*
>
> **Phase 3 scope note (D-05):** the Citadel is **NOT attacked** in Phase 3 — no enemy hits it, no debug hit,
> no HP bar over it. Verify the values are present and readable ONLY. (Enemy attack = Phase 5 / CIT-02; Game
> Over = Phase 7 / CIT-04; Citadel HP bar on HUD = Phase 7 / CIT-03.)

**Goal:** The placed Citadel carries 150/150 HP, visible in the inspector, via the runtime `Health` component
seeded from `BuildingData.maxHP`.

**Steps:**
1. Press Play. Place the **Cytadela** (3×3) on the grid.
2. In the Hierarchy select the placed Citadel GameObject.
3. In the Inspector confirm there is a **`Health`** component showing `maxHP = 150` and `currentHP = 150`.
4. (Cross-check) Select `Assets/Scripts/Buildings/Data/Citadel.asset` in the Project view → its
   `BuildingData` inspector shows `maxHP = 150` (and still `canBeDestroyed = false`).
5. Confirm **no other building** (Dom / Pole / Tartak / Kamieniołom / Zbieracze) gets a `Health` component
   (their `maxHP = 0` → skipped). Place e.g. a Dom and verify it has NO Health component.
6. Confirm the Citadel HP does NOT change during play (nothing attacks it in Phase 3).

**Grep aside:** `BuildingData.maxHP` (0 default); `Building.Initialize` adds + `Configure`s a `Health` only
when `data.maxHP > 0`; `Citadel.asset` has `maxHP: 150`.

**PASS:** Citadel shows a Health component with 150/150; Citadel.asset shows maxHP=150; non-combat buildings
have no Health; Citadel HP stays at 150 all phase.
**FAIL:** Any of: no Health on the Citadel; wrong value; a non-combat building also gets Health; Citadel HP
changes during play (would mean an out-of-scope attack hook leaked in).

Result: [ ] PASS / [ ] FAIL  Notes: _______________________

---

## Summary

| Criterion | Requirements | Result |
|-----------|--------------|--------|
| 1. Four combat stats visible per unit | COMBAT-01, COMBAT-02 | [ ] PASS / [ ] FAIL |
| 2. Defender attacks adjacent enemy every attackInterval | COMBAT-03, COMBAT-06 | [ ] PASS / [ ] FAIL |
| 3. HP ≤ 0 → Destroy + death log (no population hook — Phase 4) | COMBAT-04 | [ ] PASS / [ ] FAIL |
| 4. Melee only — no attack at distance ≥ 2 | COMBAT-03 | [ ] PASS / [ ] FAIL |
| 5. Citadel 150/150 readable (not attacked) | CIT-01 | [ ] PASS / [ ] FAIL |

**Phase 3 ready to commit:** [ ] YES (all 5 PASS)

### Notes for the human tester
- Combat is **fully autonomous** (D-03) — you only spawn units; they fight on their own when adjacent.
- HP bars are runtime-created over each unit; they shrink on hit and die with the unit.
- Polish log lines (`zaatakował`, `zginął`) appear in the on-screen `GameLog` (last line) and the Console.
- If Unity reports a duplicate-GUID warning for a committed `.meta`, delete that `.meta` and let Unity
  regenerate — the GUIDs were authored by hand and are best-effort.

---

*Authored by Phase 3 execution (Plans 03-01 + 03-02). Human play-mode walk-through is the verification gate —
leave the Result cells for the human; do NOT mark verified.*
