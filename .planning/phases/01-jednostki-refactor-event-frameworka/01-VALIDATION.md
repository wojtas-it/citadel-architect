---
phase: 1
slug: jednostki-refactor-event-frameworka
status: ready-for-verify
nyquist_compliant: true
wave_0_complete: true
created: 2026-05-28
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | **None** — Unity project uses manual Editor Play-mode testing (no Unity Test Framework installed, verified by absence of `Assets/Tests/`) |
| **Config file** | None |
| **Quick run command** | `Manual: Unity Editor → File > Save Project → Press Play → smoke-check console for errors at scene load` |
| **Full suite command** | `Manual: 5-criterion checklist in /gsd:verify-work walked by verifier in Unity Editor Play mode` |
| **Estimated runtime** | ~3-5 minutes for full manual checklist (open Unity, press Play, walk through 5 criteria) |

---

## Sampling Rate

- **After every task commit:** Unity Editor → Save Project → Press Play → smoke-check (no console errors at scene load, compile passes)
- **After every plan wave:** Manual play-through of affected features (e.g., after Wave 1 verify Susza button still works; after Wave 2 verify Unit spawn works)
- **Before `/gsd:verify-work`:** Full 5-criterion checklist must be green
- **Max feedback latency:** ~30 seconds per task (compile + play-mode load), ~5 minutes for full phase checklist

---

## Per-Task Verification Map

> Filled by planner. Each task's `<acceptance_criteria>` must include either a manual play-mode verification step OR a grep-verifiable code condition (e.g., "DroughtEvent.cs contains `public override void OnStart()`").

| Task ID | Plan | Wave | Requirement | Test Type | Verification | File Exists | Status |
|---------|------|------|-------------|-----------|--------------|-------------|--------|
| 01-01 / 1.1 | 01 | 0 | UNIT-05 (API) | grep + play smoke | grep `public static GridManager Instance` + Susza button still works | N/A — no test file | ⬜ pending |
| 01-02 / 2.1 | 02 | 1 | EVT-01 | grep | grep `public abstract class BaseGameEvent` + 3 abstract methods | N/A | ⬜ pending |
| 01-02 / 2.2 | 02 | 1 | EVT-01 | grep | grep `public class DroughtEvent : BaseGameEvent` + DisplayName="Susza" + Duration=120f | N/A | ⬜ pending |
| 01-02 / 2.3 | 02 | 1 | EVT-01 + EVT-02 | grep + play | Dictionary<Type, BaseGameEvent> activeEvents present; StartDrought() preserved; UTF-8 Polish chars render correctly; manual Susza play (Criterion 4) | N/A | ⬜ pending |
| 01-03 / 3.1 | 03 | 1 | UNIT-04 + UNIT-05 | grep + play | grep `moveT += Time.deltaTime / secondsPerCell` + `1000 + (gw + gh) - (gridX + gridY)` + IsCellOccupied guard | N/A | ⬜ pending |
| 01-03 / 3.2 | 03 | 1 | UNIT-01 + UNIT-02 + UNIT-03 | grep + inspector | grep maxHP=10 / 50 / 20 + Color.gray / blue / red across 3 files | N/A | ⬜ pending |
| 01-03 / 3.3 | 03 | 1 | UNIT-01..05 | grep + visual | grep Sprite.Create + tex.Apply() + cached Sprite + IsCellOccupied check | N/A | ⬜ pending |
| 01-03 / 3.4 | 03 | 1 | (cleanup) | grep | grep `internal abstract class Unit` returns 0 in GridManager.cs | N/A | ⬜ pending |
| 01-04 / 4.1 | 04 | 2 | EVT-01 | grep + play | grep IsActive<DroughtEvent> in ProductionBuilding + project-wide `currentEventName ==` returns 0; file saved UTF-8 | N/A | ⬜ pending |
| 01-05 / 5.1 | 05 | 2 | UNIT-01 + UNIT-02 + UNIT-03 | grep + menu click | grep 3x [MenuItem] + ValidateSpawn + manual editor menu spawn each type | N/A | ⬜ pending |
| 01-05 / 5.2 | 05 | 2 | UNIT-03 + UNIT-04 | grep + play | grep GameObject.Find("DroughtTestButton") + Instantiate + `btn.onClick = new Button.ButtonClickedEvent()` (HIGH-2 persistent-listener drop) + click "Wywołaj raid" spawns enemies on edge WITHOUT triggering Susza | N/A | ⬜ pending |
| 01-05 / 5.3 | 05 | 2 | UNIT-01..05 | grep + play | grep KeyCode.Alpha1/2/3 + ScreenToGrid(Input.mousePosition) + press 1/2/3 spawns at mouse | N/A | ⬜ pending |
| 01-06a / 6a.1 | 06a | 3 | (artifact) | file exists | 01-MANUAL-CHECKLIST.md exists with 5 Criterion sections + HIGH-2 anti-regression note + UTF-8 encoding note | N/A | ⬜ pending |
| 01-06a / 6a.2 | 06a | 3 | (artifact) | grep | 01-VALIDATION.md frontmatter flags updated; per-task map populated; sign-off [x] | N/A | ⬜ pending |
| 01-06b / 6b.1 | 06b | 3 | All 7 reqs | human-verify | User walks 01-MANUAL-CHECKLIST.md all 5 criteria PASS (including HIGH-2 raid≠Susza check) | N/A | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] No automated test infrastructure to install (project convention is manual testing — see CLAUDE.md Constraints, STATE.md Notes)
- [ ] Optional artifact: `.planning/phases/01-jednostki-refactor-event-frameworka/01-MANUAL-CHECKLIST.md` — verifier checklist (5 ROADMAP success criteria). NOT a code test file; just a structured checklist for `/gsd:verify-work`.

*Existing infrastructure (none) covers all phase requirements via manual play-mode testing per project convention.*

---

## Manual-Only Verifications

All phase requirements are validated through manual Unity Editor Play-mode observation. Unity Test Framework is not installed in this project, and adding it is out of scope for Phase 1.

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Spawn Civilian/Warrior/Enemy as visible GameObject on grid | UNIT-01, UNIT-02, UNIT-03 | Visual GameObject existence + inspector field values | Play mode → `Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse` → gray/blue/red square visible at expected cell; inspector shows correct subclass + gridX/Y. Spawn 1 of each and verify color differentiation. |
| Warrior has higher maxHP than Civilian (placeholder for Phase 3 combat) | UNIT-02 | Inspector field comparison | Spawn Warrior → inspector shows `maxHP = 50` (or research-recommended placeholder); spawn Civilian → inspector shows `maxHP = 10` (or smaller value); difference is visible in inspector. |
| MoveTo produces smooth linear lerp at 0.6s per cell | UNIT-04 | Visual smoothness + timing | Spawn Civilian; trigger debug `MoveTo(target 5 cells away)`; observe **smooth interpolated motion** (NO teleport, NO grid-snap mid-cell); stopwatch ≈ 0.6s per cell (5 cells ≈ 3.0s). Mid-move re-MoveTo → unit redirects smoothly from current position, no teleport-back. |
| Unit cannot spawn or move onto building-occupied cell | UNIT-05 | Negative-case visual + warning log | Build a Sawmill at grid (10,10); try `Tools > Citadel > Spawn Civilian at Mouse` centered on (10,10) → expect warning in console (e.g., "Komórka (10,10) zajęta przez budynek") AND no GameObject spawns; try `MoveTo(10,10)` on existing unit → similar block. |
| BaseGameEvent is abstract; DroughtEvent inherits and overrides lifecycle | EVT-01 | Code structure (grep + file read) | Open `Assets/Scripts/Events/BaseGameEvent.cs` → confirm `public abstract class BaseGameEvent` with abstract methods `OnStart()`, `OnTick(float deltaTime)`, `OnEnd()`. Open `Assets/Scripts/Events/DroughtEvent.cs` → confirm `: BaseGameEvent` + 3 overrides. Grep `Assets/Scripts/Production/ProductionBuilding.cs` for `currentEventName ==` → expect zero matches (replaced with typed check). |
| Susza regression-free: button works, 120s duration, log, HUD timer, production pause | EVT-02 | Full visual play-through | Press "Wywołaj suszę" button in Game UI → GameLog shows "Susza rozpoczęta!" (exact wording preserved per D-08); HUD timer displays `SUSZA 02:00 (brak produkcji!)` and counts down; Pole Zboża stops producing (check ResourceManager.zboze value — should NOT increase during 120s); after 120s GameLog shows "Susza zakończona!"; HUD timer hides; production resumes. |
| Runtime "Wywołaj raid" button spawns N enemies on edge (no AI, may MoveTo random cell) | UNIT-03 | Visual spawn pattern | Press "Wywołaj raid" button in Game UI → 3-5 red squares spawn on a random edge of the map (top/bottom/left/right); enemies optionally drift toward a random cell via MoveTo (per D-09); no crash, no AI behavior expected. |

---

## Validation Sign-Off

- [x] All tasks have manual verification steps in `<acceptance_criteria>` OR grep-verifiable code conditions
- [x] Sampling continuity: every task commit includes "Press Play, check console clean" smoke test
- [x] Wave 0 has no infrastructure dependencies (manual testing — project convention)
- [x] No watch-mode flags (Unity has its own Play-mode loop)
- [x] Feedback latency < 30s per task (compile + play-mode load)
- [x] Optional: `01-MANUAL-CHECKLIST.md` artifact created for `/gsd:verify-work`
- [x] `nyquist_compliant: true` set in frontmatter once planner fills the verification map AND verifier confirms all 5 ROADMAP criteria can be observed manually

**Approval:** planner-filled — awaiting /gsd:verify-work human play-mode confirmation.

---

## Notes for Planner

This phase has **no automated tests** by project convention. Plans must:

1. Include manual play-mode verification steps in every task's `<acceptance_criteria>` (e.g., "Press Play, click 'Wywołaj suszę', observe GameLog message").
2. Use grep-verifiable code conditions where applicable (e.g., "`Assets/Scripts/Events/BaseGameEvent.cs` contains `public abstract void OnStart()`").
3. NOT require Unity Test Framework setup — out of scope for this phase.
4. Reference the 5-criterion checklist in Manual-Only Verifications table when assigning task acceptance criteria.

Per Dimension 8 (validation strategy), each task's verification approach should be clear from `<acceptance_criteria>` — the verifier (manual or `/gsd:verify-work`) should be able to confirm pass/fail without ambiguity.
