# 05-01 — MANUAL CHECKLIST (human, in Unity Editor)

The agent cannot run Unity. Do these steps in the Editor to verify plan 05-01.
**Nothing below is pre-verified.** Tick each item only after you observe it.

Unity: `6000.2.7f2`. All new scripts are under `Assets/Scripts/**` (UTF-8). On first open, let Unity import/compile and confirm **0 compile errors** in the Console before play.

---

## A. Scene setup (one-time)

- [ ] **A1 — RaidConfig.** Add a `RaidConfig` component to a scene GameObject (e.g. the existing event/HUD manager object, or whatever object already hosts `GameEventSystem` / HUD handlers). Leave defaults, or shorten for testing:
  - For a fast loop set `Warning Seconds = 0` (instant spawn) and a small `Base Hp Budget` (e.g. 40 = 2 enemies on Day 1).
  - (Optional) Without a RaidConfig in the scene the raid still works using hardcoded defaults — confirm the Console shows no NullReference when you trigger a raid with no RaidConfig present.
- [ ] **A2 — RaidButtonHandler.** Ensure a `RaidButtonHandler` component exists in the scene (it was already used in Phase 2). On Play it clones the Susza button and relabels it **"Wywołaj najazd"**. Confirm the new button appears and the Console logs `RaidButtonHandler: utworzono przycisk 'Wywołaj najazd'`.
- [ ] **A3 — DebugSpawnInput.** Ensure a `DebugSpawnInput` component exists in the scene (hot-keys 1/2/3 spawn Civilian/Warrior/Enemy at the mouse cell). Used below to spawn a defender in the enemies' path (warriors don't auto-deploy yet — that's 05-02).

---

## B. Core raid play-test (ROADMAP crit 1, 2, 4)

- [ ] **B1 — Place the Citadel.** Enter Play mode, place the **Cytadela** (3×3). Note its HP in the inspector (Health component, starts 150).
- [ ] **B2 — Trigger the raid.** Click **"Wywołaj najazd"**. Console logs `Najazd rozpoczęta!` and `RaidEvent: Dzień N → budżet HP wrogów = X; warning Ys.`
- [ ] **B3 — Spawn from ONE edge.** After the warning (default ~4s, or instant if you set 0), red enemy squares appear on **one** random map edge (top/bottom/left/right). Console logs `RaidEvent: wyspawnowano K wrogów z krawędzi (...); zużyto .../X budżetu HP.` Enemy count ≈ `floor(budget / 20)`.
- [ ] **B4 — March + pathfind.** Enemies walk toward the Citadel, routing around any buildings you placed (PATH-01).
- [ ] **B5 — Attack the Citadel.** When an enemy reaches a cell adjacent to the 3×3 footprint it stops and attacks: Console logs `Wróg atakuje Cytadelę (-8 HP)` each hit, and the Citadel's **Health.currentHP drops in the inspector** (ROADMAP crit 2 / CIT-02).
- [ ] **B6 — Raid ends on kill-all.** Kill the enemies (debug-spawn Warriors via hot-key 2 next to them, or just watch if you spawned few). When the **last enemy dies**, Console logs `Najazd zakończona!` and the raid ends (ROADMAP crit 4 / D-04).

## C. Enemy hunt-defender behavior (ROADMAP crit 2, COMBAT-05 / ENEMY-02/03 / D-01)

- [ ] **C1 — Defender in the path.** Trigger a raid again. While enemies march, **debug-spawn a Warrior (hot-key 2) within ~3 cells of an approaching enemy**, in its path.
- [ ] **C2 — Hunt + fight.** The nearby enemy should switch from "march to Citadel" to **hunting the Warrior** (it walks adjacent and the Phase 3 melee auto-fights — Console logs `Wróg zaatakował Wojownik (-8 HP)` and `Wojownik zaatakował Wróg (-10 HP)`).
- [ ] **C3 — Resume after the kill.** After one side dies: if the **Warrior dies**, the enemy resumes marching to the Citadel (priority returns to default). If the **enemy dies**, it disappears and the others continue. Confirm an enemy that finished a fight **goes back to attacking the Citadel** (D-01 "wraca do marszu na Cytadelę").
- [ ] **C4 — Priority over Citadel.** Spawn a Warrior next to an enemy that is already **attacking the Citadel** (within ~3 cells). Within ~0.5s the enemy should **stop hitting the Citadel and turn to fight the Warrior** (defender priority, D-01). After the Warrior dies it resumes the Citadel attack.

## D. Escalation with day (D-03a / ENEMY-04 budget)

- [ ] **D1 — Day scaling.** End a raid. Press **N** (DayNightCycle skip) twice to advance to a later `DayNumber` (each dawn = +1 day; watch Console `Świt — Dzień K`). Trigger another raid and confirm the logged budget is **larger** (`budżet HP = base + perDay*(DayNumber-1)`), so more enemies spawn.

## E. EVT-06 single-active-event lock (ROADMAP crit 6 / D-05) — T7

- [ ] **E1 — Raid blocks Susza.** While a raid is active, click **"Wywołaj suszę"**. The Drought must **not** start — Console logs `Zdarzenie już aktywne!`. The raid continues normally.
- [ ] **E2 — Susza blocks raid.** End the raid. Click **"Wywołaj suszę"** to start Drought, then click **"Wywołaj najazd"**. The raid must **not** start — Console logs `Zdarzenie już aktywne!`.

## F. Susza regression (EVT-02 — must NOT be broken) — T1

- [ ] **F1 — Susza still works.** With no raid active, click **"Wywołaj suszę"**. Console logs `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` The event timer counts down and Susza ends after **exactly 120 s** with `Susza zakończona!` (same as before this phase). Production (zboże/jagody) pauses while active.
- [ ] **F2 — Citadel-destroyed detection (CIT-04 hook).** (Optional, destructive) Let enough enemies hit the Citadel until HP reaches 0 (lower the Citadel's `maxHP` in the inspector, or raise the budget, to reach 0 quickly). Confirm Console logs **`Cytadela zniszczona!`** once and the raid ends. (No Game Over SCREEN yet — that's Phase 7.)

## G. Performance sanity (PATH-04 / RESEARCH §7)

- [ ] **G1 — No per-frame pathfinding hitch.** With ~20–30 enemies (raise the budget), confirm the framerate stays smooth (≥30 FPS) and there is **no** flood of pathfinding every frame. Enemy re-pathing should be throttled (~0.5s) and staggered. (Formal BAL-02 is Phase 13.)

---

## Notes / known limitations (by design for 05-01)
- **Warriors do NOT auto-deploy from Koszary yet** — that is 05-02. In 05-01 the only defenders are debug-spawned (hot-keys), used to test the enemy hunt behavior in C1–C4.
- **No flag rally** — that is 05-03.
- **No raid HUD / countdown / Citadel HP bar / Game Over screen** — Phase 7. 05-01 only logs to Console and drops HP in the inspector.
- The generic start log reads `Najazd rozpoczęta!` (slightly awkward gender) — matches the existing generic event path; GameLog polish is Phase 7.
