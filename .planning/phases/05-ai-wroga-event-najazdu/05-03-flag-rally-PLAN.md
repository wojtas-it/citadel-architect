# 05-03 — Flag Rally System

**Phase:** 5 — AI Wroga + Event Najazdu
**Plan:** 05-03 (depends on 05-02)
**Spec:** `05-CONTEXT.md` D-02a/b/c/d (RALLY) · `05-RESEARCH.md` §4
**Requirements:** RALLY-01 (new v1 requirement)
**Depends on:** 05-02 (WarriorAI exists + reads a `RallyCell` hook), Phase 4 (Koszary panel `BuildingPanelController`, `BuildingSelector`, `BuildingSystem` ghost/click).

## Goal
Click a Koszary → its panel shows a "Flaga" button → click it → a flag ghost follows the mouse → left-click places the flag on a map cell → that Koszary's deployed warriors march to the flag. En route, any enemy within aggro radius is engaged first (priority), then the warrior resumes to the flag. Cancel by placing a new flag (overwrite) or right-clicking the placed flag → warriors revert to default Citadel defense. Multiple Koszary = multiple independent flags/teams. On raid end, flags clear to default.

## Tasks

### T1 — `RallyController` per Koszary [CODE]
- MonoBehaviour added to each Koszary (alongside `WorkerSlots`; attach when `WorkerSlots.role==Warrior`, mirroring the Health/WorkerSlots attach pattern in `Building.Initialize`, OR added by FlagPlacement on demand). Holds `Vector2Int? RallyCell` + flag-marker GameObject ref. Methods: `SetRally(cell)` (spawn/move marker), `ClearRally()` (destroy marker, null cell).
- **Acceptance:** each Koszary independently stores at most one rally cell; setting/clearing manages its marker.

### T2 — WarriorAI rally branch (D-02b) [CODE]
- WarriorAI reads `homeKoszary.GetComponent<RallyController>().RallyCell`. If set → `MoveTo(flag)`, BUT nearest-enemy-within-`aggroRadius` always preempts (`MoveTo(adjacent-to-enemy)`); after the enemy dies, re-eval resumes `MoveTo(flag)`. If null → DefaultDefend (05-02).
- **Acceptance (ROADMAP/CONTEXT test):** rallied warriors march to the flag; an enemy crossing their path is fought first, then they continue to the flag.

### T3 — "Flaga" button in Koszary panel (D-02a) [CODE + HUMAN]
- `BuildingPanelController`: add `[SerializeField] Button flagButton`; show it only for Koszary (mirror `recruitButton.SetActive(isBarracks)`); onClick → `FlagPlacement.BeginPlacement(currentBuilding)`.
- **Acceptance (RALLY-01):** selecting a Koszary shows a Flaga button; clicking it enters flag-placement mode bound to that Koszary.
- **HUMAN:** author the Flaga button in the Koszary panel and assign it to `flagButton` (see 05-MANUAL-CHECKLIST). Optional: a flag icon sprite.

### T4 — `FlagPlacement` MonoBehaviour (ghost reuse, D-02d) [CODE] + scene attach [HUMAN]
- Mirrors `BuildingSystem`'s ghost loop but single-cell, no cost, **no grid reservation** (flag does not block pathfinding). `BeginPlacement(Building koszary)` → ghost flag follows mouse; left-click → `koszary.RallyController.SetRally(cell)` + exit placement; right-click during placement → cancel (no rally set). Exposes `IsPlacingFlag`.
- Flag visual: runtime cached-sprite quad tinted (UnitSpawner/UnitHealthBar trick) OR human flag sprite.
- **Acceptance:** ghost follows mouse; left-click sets the rally; placement exits cleanly.
- **HUMAN:** attach `FlagPlacement` to a scene object; wire its reference into `BuildingPanelController` and `BuildingSelector`.

### T5 — Click arbitration (D-02c, RESEARCH §4) [CODE]
- `BuildingSelector`: add early-return when `flagPlacement.IsPlacingFlag` (analogous to its existing `buildingSystem.IsPlacing` guard) so placing a flag doesn't also select a building.
- Right-click-to-clear: `FlagPlacement` (or `RallyController`) hit-tests known flag cells on right-click FIRST; if hit → `ClearRally()` + consume the click; else let `BuildingSystem` handle right-click (remove building). Coordinate so the flag clear runs before `BuildingSystem.RemoveBuilding`.
- **Acceptance (D-02c):** new flag overwrites the old; right-click on a placed flag clears it and warriors revert to default defense; right-click elsewhere still removes buildings; left-click placing a flag does not mis-select a building.

### T6 — Flag cleanup on raid end (D-02d) [CODE]
- `RaidEvent.OnEnd` clears all `RallyController` rally cells/markers → next raid starts in default defense unless re-rallied.
- **Acceptance:** after a raid ends, no stale flags remain.

## CODE vs HUMAN
- **CODE:** T1, T2, T4(script), T5, T6, and the wiring in T3.
- **HUMAN:** Flaga button in the Koszary panel + assign to `flagButton` (T3); attach `FlagPlacement` to a scene object + assign refs (T4); optional flag icon/marker sprite (placeholder quad acceptable).

## Risks (this plan)
- **MEDIUM — left/right-click arbitration across BuildingSystem / BuildingSelector / FlagPlacement.** Three components read mouse buttons in `Update`. Mirror the existing `IsPlacing` guard pattern exactly; ensure flag-clear right-click is checked before building removal. Test all combinations (place flag, cancel, clear, select building, remove building, place building) so none steals another's click.
- Flag on an unreachable cell → warriors stop at nearest reachable (A* fallback) — acceptable, matches existing no-path behavior.
- Multiple Koszary flags must stay independent (per-Koszary `RallyController`, warriors keyed by home Koszary from 05-02).
