# 05-03 — Flag Rally System — SUMMARY

**Phase:** 5 — AI Wroga + Event Najazdu · **Plan:** 05-03 (FLAG RALLY) · **Branch:** `feature/phase-05-03-exec`
**Base:** master with 4.2 + 05-01 + 05-02 merged (verified before editing).
**Requirements:** RALLY-01. **Spec:** 05-CONTEXT D-02a/b/c/d, 05-RESEARCH §4.

## What this delivers

Click a Koszary -> panel "Flaga" button -> flag ghost follows mouse -> left-click places the flag ->
that Koszary's deployed warriors march to the flag. An enemy crossing their path (within
`rallyEngageRadius`) is fought first, then they resume to the flag. Overwrite by placing a new flag;
clear by right-clicking the placed flag -> warriors revert to default Citadel defense. Multiple Koszary =
multiple independent flags/teams. On raid end all flags clear.

## Tasks (all CODE done; HUMAN = scene/panel wiring only)

| Task | What | Status |
|------|------|--------|
| T1 | `RallyController` (per-Koszary flag cell + marker) | CODE done |
| T2 | `WarriorAI` rally branch + en-route aggro | CODE done |
| T3 | "Flaga" button in Koszary panel | CODE done (button onClick wired); **HUMAN** authors the Button + assigns `flagButton` |
| T4 | `FlagPlacement` ghost-mode singleton | CODE done; **HUMAN** attaches component to a scene object |
| T5 | Click arbitration | CODE done |
| T6 | Flag cleanup on raid end | CODE done |

## Files created

- `Assets/Scripts/Units/RallyController.cs` (+ `.cs.meta`) — per-Koszary flag state (one RallyCell), runtime
  marker (code-gen tinted quad), `SetRally`/`ClearRally` push the flag (or null) to that Koszary's living
  warriors via `Warrior.SourceKoszary` match. `[RequireComponent(typeof(WorkerSlots))]`. Cleans marker on disable.
- `Assets/Scripts/Units/FlagPlacement.cs` (+ `.cs.meta`) — singleton ghost-mode (single-cell, no cost, no grid
  reservation). `BeginPlacement(koszary)`, `IsPlacingFlag`, left-click place / right-click cancel-or-clear,
  `IsFlagCell`/`TryClearFlagAt`/`ClearAll`. Lazy-adds `RallyController` to a Koszary on first use.

## Files modified

- `Assets/Scripts/Units/WarriorAI.cs` — `Decide()` rally branch: if `RallyCell` set, fight an enemy within
  `rallyEngageRadius` (new SerializeField, default 6) first then resume to flag; else march to flag.
  `Configure()` pulls an existing Koszary flag (covers warrior deployed after flag placed). Doc updated.
- `Assets/Scripts/UI/BuildingPanelController.cs` — `[SerializeField] flagButton`, shown only for Koszary,
  wired to `OnFlagClicked` -> `FlagPlacement.Instance.BeginPlacement(currentBuilding)`.
- `Assets/Scripts/UI/BuildingSelector.cs` — early-return while `FlagPlacement.IsPlacingFlag` (left-click).
- `Assets/Scripts/Buildings/BuildingSystem.cs` — right-click on a flag cell (`FlagPlacement.IsFlagCell`) skips
  `RemoveBuilding` (flag-clear wins). ASCII-only edit; Win-1250 encoding preserved (verified byte-level).
- `Assets/Scripts/Events/RaidEvent.cs` — `OnEnd()` calls `FlagPlacement.Instance.ClearAll()`.

## Commits (ordered)

1. `feat(05-03): RallyController (per-Koszary flag) + FlagPlacement ghost mode` — T1 + T4
2. `feat(05-03): WarriorAI rally branch + en-route aggro (D-02b)` — T2
3. `feat(05-03): Flaga button in Koszary panel (D-02a / T3)` — T3
4. `feat(05-03): click arbitration + raid-end flag cleanup (D-02c/d, T5/T6)` — T5 + T6

## Key decisions / deviations

- **Warrior↔Koszary link is `Warrior.SourceKoszary` (a `WorkerSlots`), not a `homeKoszary` Building.** Plan T2
  named `homeKoszary` but the real merged 05-02 uses `SourceKoszary`. `RallyController` lives on the same
  GameObject as `WorkerSlots`, so resolution is `warrior.SourceKoszary.GetComponent<RallyController>()`.
- **Push + pull both implemented.** `SetRally` pushes to already-living warriors; `WarriorAI.Configure` pulls
  an existing flag for warriors deployed after the flag was placed (raid deploy is all-at-once, so push is the
  common path; pull is the safety net per plan "deployed now AND later this raid").
- **En-route aggro** uses a new `rallyEngageRadius` (6, < `aggroRadius` 50) so the flag dominates at distance
  but a nearby enemy is still killed first, then the march resumes (FindNearestEnemyInAggro returns null once
  it dies). Minimal WarriorAI tweak as the plan permitted; an enemy reached in melee is still handled by the
  existing Phase 3 freeze.
- **Click arbitration is deterministic regardless of Update order.** Left-click: BuildingSelector + BuildingSystem
  both yield to `IsPlacingFlag` (BuildingSystem only places when its own type is selected, so flag mode never
  triggers placement). Right-click priority = flag-clear: BOTH `FlagPlacement.Update` AND a guard in
  `BuildingSystem.Update` (`IsFlagCell` check before `RemoveBuilding`) ensure clearing a flag never removes the
  building under it, whichever Update runs first.

## Verification (grep-only; NOT marked verified — no Unity/dotnet here)

- All referenced symbols confirmed to exist: `Warrior.SourceKoszary`, `WarriorAI.RallyCell`,
  `UnitRegistry.Warriors`, `GridManager.GridToWorld/ScreenToGrid/IsValidCell`, `BuildingSelector.ClearSelection`,
  `WorkerSlots.role`, `WorkerRole.Warrior`, `BuildingSystem.gridManager`.
- Brace balance OK on all 7 touched files.
- BuildingSystem.cs Win-1250 single-byte chars (e.g. `usuń` = `0xF1`) + CRLF intact after edit; no UTF-8 BOM.
- New .meta files: UTF-8 BOM + `fileFormat: 2\r\n` + unique `guid` (mirrors sibling .meta format).

See `05-03-MANUAL-CHECKLIST.md` for the human scene/panel wiring + full play-test matrix.
