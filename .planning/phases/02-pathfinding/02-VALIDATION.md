---
phase: 2
slug: pathfinding
status: ready
nyquist_compliant: true
wave_0_complete: true
created: 2026-05-29
---

# Phase 2 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | **None** — Unity project uses manual Editor Play-mode testing (no Unity Test Runner, confirmed Phase 1) |
| **Config file** | None |
| **Quick run command** | `Manual: Unity Editor → Save Project → Press Play → run the single relevant manual check` |
| **Full suite command** | `Manual: 4-criterion checklist (02-MANUAL-CHECKLIST.md) walked in Unity Editor Play mode` |
| **Estimated runtime** | ~3-5 minutes for full manual checklist |

---

## Sampling Rate

- **After every task commit:** Unity Editor → Save Project → Press Play → smoke-check (no console errors at scene load, compile passes) + the single relevant manual check (e.g. after Pathfinder task → spawn one unit + one building, confirm it routes around)
- **After every plan wave:** Walk the affected subset of `02-MANUAL-CHECKLIST.md`
- **Before `/gsd:verify-work`:** Full 4-criterion checklist must be green
- **Max feedback latency:** ~30 seconds per task (compile + play-mode load), ~5 minutes for full phase checklist

---

## Per-Task Verification Map

> Filled by planner. Each task's `<acceptance_criteria>` must include either a manual play-mode verification step OR a grep-verifiable code condition.

| Task ID | Plan | Wave | Requirement | Test Type | Verification | File Exists | Status |
|---------|------|------|-------------|-----------|--------------|-------------|--------|
| 02-01 / 1.1 | 02-01 (Pathfinder.cs) | 1 | PATH-01, PATH-03 | grep + manual | FindPath + corner-cutting shoulder check + nearest-reachable fallback present; enemy routes around a placed building in play-mode | N/A (creates `Pathfinding/Pathfinder.cs`) | ⬜ pending |
| 02-02 / 2.1 | 02-02 (GridManager event) | 1 | PATH-02 | grep | `public static event Action OnGridChanged` + null-safe `RaiseGridChanged()` emitter present | N/A | ⬜ pending |
| 02-03 / 3.1 | 02-03 (Unit path-following) | 2 | PATH-01, PATH-02, PATH-03, PATH-04 | grep + manual | `FindPath` called only in `ComputePath` (NOT in `Update()`); `OnGridChanged` subscribe/unsubscribe in OnEnable/OnDisable; `finalTarget` re-path; Polish `brak ścieżki do` no-path warning; routes around building in play-mode | N/A | ⬜ pending |
| 02-04 / 4.1 | 02-04 (BuildingSystem emit) | 2 | PATH-02 | grep + manual | 3× `GridManager.RaiseGridChanged()` immediately after `SetCellsOccupied` (place/remove/citadel); mid-move re-path observed when building placed/removed | N/A | ⬜ pending |
| 02-04 / 4.2 | 02-04 (RaidButtonHandler opposite-edge) | 2 | PATH-01 | grep + manual | `GetOppositeEdgeCell` present; raid enemies cross the map edge→opposite-edge and route around buildings | N/A | ⬜ pending |
| 02-05 / 5.1 | 02-05 (02-MANUAL-CHECKLIST.md) | 3 | PATH-01, PATH-02, PATH-03, PATH-04 | artifact | 4-criterion play-mode checklist authored (1:1 with ROADMAP Phase 2 success criteria) | yes (this plan creates it) | ⬜ pending |
| 02-05 / 5.2 | 02-05 (02-VALIDATION.md map) | 3 | PATH-01, PATH-02, PATH-03, PATH-04 | artifact | per-task verification map populated (no TBD); frontmatter flipped | yes (this file) | ⬜ pending |
| 02-06 / 6.1 | 02-06 (human-verify checkpoint) | 4 | PATH-01, PATH-02, PATH-03, PATH-04 | manual | user walks the full `02-MANUAL-CHECKLIST.md` incl. 30+ unit FPS check; flips Result cells | N/A | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `02-MANUAL-CHECKLIST.md` — 4-criterion manual play-mode checklist mapping PATH-01..04 to concrete in-editor steps (authored during planning, mirrors `01-MANUAL-CHECKLIST.md`). This is the verification deliverable.
- [ ] No automated test framework install — **intentional**; project convention is manual testing (confirmed Phase 1). Do NOT introduce Unity Test Runner for this phase.

*Existing infrastructure (none) covers all phase requirements via manual play-mode testing per project convention.*

---

## Manual-Only Verifications

All phase requirements are validated through manual Unity Editor Play-mode observation. No Unity Test Runner in this project (out of scope, project convention).

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| A* paths around buildings on 50×50; no corner-cutting | PATH-01 | Visual path routing | Place a building between a unit and its target → spawn/move unit → it visibly routes AROUND the building, never through it. Corner test: place two buildings touching at a corner → unit does NOT slip diagonally through the gap. Grep: `Pathfinder.cs` exists, calls `IsCellOccupied` in neighbor-gen, has the corner-cutting shoulder check. |
| Re-path on grid change mid-move | PATH-02 | Dynamic behavior over time | Start a unit on a long path → while moving, place a building directly on its remaining path → unit re-routes smoothly (NO teleport) and continues. Remove a blocking building → unit may take a shorter route. Grep: `GridManager` has `public static event Action OnGridChanged`; `BuildingSystem` calls it after `SetCellsOccupied` in place AND remove; `Unit` subscribes in OnEnable / unsubscribes in OnDisable and stores a `finalTarget`. |
| No-path → nearest-reachable + warning, no hang | PATH-03 | Negative-case visual + log | Fully surround a target cell with buildings → move a unit toward it → unit walks to the NEAREST reachable cell, stops, Polish warning in Console (`brak ścieżki do (x,y) — zatrzymano...`). No freeze, no exception. Edge: surround the unit itself → it stops in place + warns. Grep: `FindPath` returns nearest-reachable path (not null/throw); `Unit` logs the warning on empty path. |
| 30+ units pathfinding @ FPS ≥ 30 | PATH-04 | Performance under load | Game view → Stats overlay (FPS). Raid-spawn 30+ enemies crossing the map (opposite-edge targets). Place/remove a building to force a 30-unit simultaneous re-path. FPS stays ≥ 30; re-path = at most a one-frame blip. Grep: no `FindPath` call inside any `Update()` (only in MoveTo/ComputePath/HandleGridChanged). |

---

## Validation Sign-Off

- [x] All tasks have manual verification steps in `<acceptance_criteria>` OR grep-verifiable code conditions
- [ ] Sampling continuity: every task commit includes "Press Play, check console clean" smoke test
- [x] Wave 0 produces `02-MANUAL-CHECKLIST.md` (no framework install — project convention)
- [ ] No watch-mode flags (Unity has its own Play-mode loop)
- [ ] Feedback latency < 30s per task
- [x] `nyquist_compliant: true` set in frontmatter once planner fills the verification map AND verifier confirms all 4 PATH criteria can be observed manually

**Approval:** planner-filled — awaiting /gsd:verify-work human play-mode confirmation (Plan 02-06).

---

## Notes for Planner

This phase has **no automated tests** by project convention (confirmed Phase 1). Plans must:

1. Include manual play-mode verification steps in every task's `<acceptance_criteria>` (e.g., "Press Play, place building on unit's path, observe re-route").
2. Use grep-verifiable code conditions where applicable (e.g., "`Pathfinder.cs` contains the corner-cutting shoulder check", "`GridManager` contains `public static event Action OnGridChanged`").
3. NOT introduce Unity Test Runner — out of scope.
4. Produce `02-MANUAL-CHECKLIST.md` as a Wave 0 / final deliverable (mirrors Phase 1's `01-MANUAL-CHECKLIST.md` + human-verify checkpoint pattern from Plan 01-06a/06b).
