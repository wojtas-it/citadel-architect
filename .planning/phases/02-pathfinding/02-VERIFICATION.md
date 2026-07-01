---
phase: 02-pathfinding
verified: 2026-05-29T00:00:00Z
status: passed
score: 4/4 ROADMAP success criteria verified (PATH-01..04)
re_verification: false
---

# Phase 2: Pathfinding Verification Report

**Phase Goal:** Jednostki potrafią znaleźć ścieżkę między dwoma komórkami grid'a, omijając budynki i inne przeszkody. Wydajność wystarczająca dla >30 jednostek jednocześnie.

**Verified:** 2026-05-29
**Status:** passed
**Re-verification:** No — initial verification
**Method:** Goal-backward code inspection + grep + human play-mode record (no automated tests — project convention per CLAUDE.md, confirmed Phase 1).

## Goal Achievement

### Observable Truths (= ROADMAP success criteria)

| # | Truth | Status | Evidence |
| - | ----- | ------ | -------- |
| 1 | Debug enemy from one edge finds path to a cell on the OPPOSITE edge, traversing around all placed buildings (PATH-01) | ✓ VERIFIED | `Pathfinder.FindPath` 8-way A* avoids buildings via `IsCellOccupied` (Pathfinder.cs L79) + corner-cutting shoulder check (L85-86); `RaidButtonHandler.GetOppositeEdgeCell` retargets edge→opposite-edge (RaidButtonHandler.cs L104, L124). Human PASS recorded (02-MANUAL-CHECKLIST.md Criterion 1). |
| 2 | Player places/removes a building on a moving unit's path → unit re-paths and continues (PATH-02) | ✓ VERIFIED | `GridManager.OnGridChanged` static event + `RaiseGridChanged()` (GridManager.cs L10, L13); BuildingSystem emits 3× after `SetCellsOccupied` (place L129, remove L298, citadel L421); `Unit` subscribes OnEnable/-= OnDisable (Unit.cs L53-54) and `HandleGridChanged` re-paths to `finalTarget` (L116-121, no teleport — lerp from `transform.position` L108). Human PASS (Criterion 2). |
| 3 | No path exists (target surrounded) → unit stops at nearest available tile + logs warning, no hang (PATH-03) | ✓ VERIFIED | `Pathfinder` returns nearest-reachable (`Reconstruct(cameFrom, bestNode)` L102, never null/throw); `Unit.ComputePath` logs Polish warning on empty path (L93) AND on nearest-reachable fallback where path end ≠ target (L98-100, fix b7472e7). Human PASS (Criterion 3, see note on b7472e7). |
| 4 | 30+ units from different edges to different targets simultaneously → FPS stays ≥ 30 (PATH-04) | ✓ VERIFIED | `FindPath` appears ONLY in `Unit.ComputePath` (L85), NEVER in `Update()` (L123-154 contain no FindPath) — no per-frame pathfinding; re-path only on discrete `OnGridChanged`. Human PASS observed on Stats panel (Criterion 4). |

**Score:** 4/4 truths verified

### Required Artifacts

| Artifact | Expected | Status | Details |
| -------- | -------- | ------ | ------- |
| `Assets/Scripts/Pathfinding/Pathfinder.cs` | Static A* `FindPath(start, goal)` over logical square grid | ✓ VERIFIED | 122 lines (≥90). `public static List<Vector2Int> FindPath` present. Octile heuristic (L105-111), integer 10/14 costs, 8-way Dirs, corner-cutting shoulder check, goal exemption (L78-79), nearest-reachable fallback (L102). No PriorityQueue, no iso math (GridToWorld only in comment L7). |
| `Assets/Scripts/Grid/GridManager.cs` | Static `OnGridChanged` event + `RaiseGridChanged()` emitter | ✓ VERIFIED | `using System;` (L2), `public static event Action OnGridChanged` (L10), `public static void RaiseGridChanged() => OnGridChanged?.Invoke();` (L13). Additive — existing API intact. |
| `Assets/Scripts/Units/Unit.cs` | Path-following MoveTo/Update + OnGridChanged re-path subscription | ✓ VERIFIED | 173 lines (≥120). `Pathfinder.FindPath` (L85), path/pathIndex/finalTarget fields (L29-32), OnEnable/OnDisable subscription (L53-54), √2 diagonal (L111), Polish warning UTF-8 correct (L93, L100). Phase 1 invariants preserved (Update lerp, per-tick UpdateSortingOrder, occupancy Register/Unregister). |
| `Assets/Scripts/Buildings/BuildingSystem.cs` | `RaiseGridChanged()` after every `SetCellsOccupied` | ✓ VERIFIED | Exactly 3 calls, each immediately after `SetCellsOccupied` (place L128/129, remove L297/298, citadel L420/421). Pitfall 6 ordering correct. Windows-1250 preserved (ASCII-only additions). |
| `Assets/Scripts/UI/RaidButtonHandler.cs` | Opposite-edge target selection | ✓ VERIFIED | `GetOppositeEdgeCell` definition (L124) + call `GetOppositeEdgeCell(edgeCell, w, h)` (L104) → `e.MoveTo(dest)` (L105). Old interior-dest expression removed (0 matches). |

### Key Link Verification

| From | To | Via | Status | Details |
| ---- | -- | --- | ------ | ------- |
| `Pathfinder.FindPath` | `GridManager.IsCellOccupied` / `GetGridWidth` / `GetGridHeight` | walkability + bounds queries (no GridToWorld) | ✓ WIRED | `IsCellOccupied` at L79 (walkability) + L85-86 (shoulders); `GetGridWidth/Height` L34-35 |
| `GridManager.RaiseGridChanged` | `OnGridChanged` subscribers (Unit) | static `?.Invoke()` | ✓ WIRED | Null-safe invoke (GridManager.cs L13); Unit subscribes (Unit.cs L53) |
| `Unit.MoveTo / ComputePath` | `Pathfinder.FindPath` | path computation at move start | ✓ WIRED | Unit.cs L85 inside ComputePath |
| `Unit.OnEnable / OnDisable` | `GridManager.OnGridChanged` | += / -= HandleGridChanged | ✓ WIRED | Symmetric subscription (Unit.cs L53-54) — no static-event leak (Pitfall 4) |
| `Unit.Update` | (must NOT call FindPath) | PATH-04 invariant | ✓ WIRED (correctly absent) | FindPath only at L85 (ComputePath); Update L123-154 has none |
| `BuildingSystem.Place/Remove/PlaceCitadel` | `GridManager.RaiseGridChanged()` | call AFTER SetCellsOccupied | ✓ WIRED | 3 sites, correct ordering (L128-129, L297-298, L420-421) |
| `RaidButtonHandler.SpawnEnemyWave` | `Unit.MoveTo(opposite-edge cell)` | `GetOppositeEdgeCell(edgeCell, w, h)` | ✓ WIRED | RaidButtonHandler.cs L104-105 |

### Behavioral Spot-Checks

Step 7b SKIPPED for code-execution checks: Unity C# project has no command-line runnable entry points (no Unity Test Runner — project convention). The behavioral surface is Unity Editor Play mode, which was exercised by the human-verify checkpoint (Plan 02-06). Static negative-grep checks substituted as the automatable surface:

| Behavior | Check | Result | Status |
| -------- | ----- | ------ | ------ |
| No forbidden PriorityQueue in Pathfinder | `grep PriorityQueue Pathfinder.cs` | 0 matches | ✓ PASS |
| No iso math in Pathfinder | `grep WorldToGrid\|ScreenToGrid\|transform.position` | 0 matches (GridToWorld only in comment L7) | ✓ PASS |
| FindPath never per-frame (PATH-04) | `grep FindPath Unit.cs` | 1 match, L85 in ComputePath only (not Update) | ✓ PASS |
| Exactly 3 emit sites (PATH-02) | `grep RaiseGridChanged BuildingSystem.cs` | 3 matches, each after SetCellsOccupied | ✓ PASS |
| Old interior-dest removed | `grep Random.Range(5, Mathf.Max(6, w - 5))` | 0 matches | ✓ PASS |
| Polish warning UTF-8 (no mojibake) | `grep "brak ścieżki do" Unit.cs` | 2 matches, correct ś/ż/ó/— glyphs | ✓ PASS |
| Phase-02 commits exist | `git log` for each source file | 79ab39f, e243a7f, 9d0f9ce, 3513bab, 7a3d4d4, b7472e7 all present | ✓ PASS |

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
| ----------- | ----------- | ----------- | ------ | -------- |
| PATH-01 | 02-01, 02-03, 02-04 | A* na siatce 50×50, omija budynki | ✓ SATISFIED | Pathfinder A* + IsCellOccupied + corner-cutting; opposite-edge raid test; human Criterion 1 PASS. REQUIREMENTS.md = Complete. |
| PATH-02 | 02-02, 02-03, 02-04 | Re-path przy postawieniu/usunięciu budynku w trakcie ruchu | ✓ SATISFIED | OnGridChanged event + 3 emit sites + Unit re-path to finalTarget; human Criterion 2 PASS. REQUIREMENTS.md = Complete. |
| PATH-03 | 02-01, 02-03 | Brak ścieżki → zatrzymuje się, loguje warning, nie zawiesza | ✓ SATISFIED | Nearest-reachable Reconstruct (never null/throw) + Polish warning (both empty + partial path); human Criterion 3 PASS. REQUIREMENTS.md = Complete. |
| PATH-04 | 02-03 | 30+ jednostek bez dropu FPS < 30 | ✓ SATISFIED | No FindPath in Update() (on-demand only); human Criterion 4 PASS (FPS ≥ 30 on Stats panel). REQUIREMENTS.md = Complete. |

All 4 declared requirement IDs accounted for. No ORPHANED requirements — REQUIREMENTS.md maps exactly PATH-01..04 to Phase 2, all claimed by plans, all marked Complete in the traceability table.

### Anti-Patterns Found

None. Pathfinder.cs has no TODO/FIXME/placeholder/return null/throw. The `IsCellOccupied`-fed empty `path` list (Unit.cs) is not a stub — it is the deliberate no-path contract that triggers the Polish warning and graceful stop (PATH-03). No hardcoded-empty render data, no stub handlers.

### Human Verification Required

None outstanding. The human-verify checkpoint (Plan 02-06) already executed all 4 criteria in Unity Editor Play mode on 2026-05-29 (Piotr/Filip) — all marked PASS in 02-MANUAL-CHECKLIST.md (Summary table + "Phase 2 ready to commit: YES").

### Playtest Deviation (recorded, legitimate)

One deviation applied during the checkpoint:
- **b7472e7** (`fix(02-03): warn on nearest-reachable fallback when target unreachable — PATH-03`): During Criterion 3, the unit correctly stopped at the wall but the Polish warning originally fired only when fully boxed in (empty path). The fix adds a second warning (Unit.cs L98-100) when the path's end ≠ the actual target ("idę do najbliższej dostępnej komórki"), making PATH-03's required warning visible in the common nearest-reachable case. Spec-compliance fix, no scope creep. Recorded in 02-06-SUMMARY.md.

### Scope Note (no leaked scope)

The enemy "wandering" observed during testing (raid enemies spawn on a random edge and path to a random OPPOSITE-edge cell with no AI) is the **intended Phase 2 test harness** for exercising long cross-map building avoidance (ROADMAP crit 1). Real Cytadela/defender targeting is correctly deferred to Phase 5 (ENEMY-02/03, COMBAT-05) — no combat or AI code leaked into Phase 2. Confirmed against REQUIREMENTS.md traceability (all ENEMY-* / COMBAT-* still Pending → Phase 3/5).

### Gaps Summary

No gaps. All 4 observable truths (= ROADMAP success criteria = PATH-01..04) are backed by substantive, wired source code and confirmed by the human play-mode checkpoint. All artifacts pass Levels 1-3 (exist, substantive, wired). Key links all WIRED, including the critical PATH-04 invariant (FindPath absent from Update). Phase goal achieved.

---

_Verified: 2026-05-29_
_Verifier: Claude (gsd-verifier)_
