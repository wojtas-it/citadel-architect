---
phase: 02-pathfinding
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  - Assets/Scripts/Pathfinding/Pathfinder.cs
autonomous: true
requirements: [PATH-01, PATH-03]
requirements_addressed: [PATH-01, PATH-03]

must_haves:
  truths:
    - "A* finds a building-avoiding path between two cells on the 50x50 logical grid"
    - "A diagonal move is forbidden when either shoulder cell is a building (no corner-cutting)"
    - "An unreachable goal returns a path to the nearest reachable cell, never null/throw"
  artifacts:
    - path: "Assets/Scripts/Pathfinding/Pathfinder.cs"
      provides: "Static A* FindPath(Vector2Int start, Vector2Int goal) over logical square grid"
      contains: "public static List<Vector2Int> FindPath"
      min_lines: 90
  key_links:
    - from: "Pathfinder.FindPath"
      to: "GridManager.Instance.IsCellOccupied / GetGridWidth / GetGridHeight"
      via: "walkability + bounds queries (NO GridToWorld — render only)"
      pattern: "IsCellOccupied\\(.*\\)"
---

<objective>
Create the stateless A* pathfinder that all unit movement in Phase 2+ will consume. It searches the
**logical square** 50x50 grid (plain `Vector2Int` cells), 8-directional, with octile heuristic, integer
costs, explicit corner-cutting prevention (D-01), goal-cell exemption (D-07), and a nearest-reachable
fallback (D-06). It is the foundation Plan 02-03 (Unit refactor) depends on.

Purpose: PATH-01 (avoid buildings) + PATH-03 (graceful no-path) live here. PATH-04 (performance) is
satisfied by design — there is NO per-frame work in this file; it is called only on demand.
Output: `Assets/Scripts/Pathfinding/Pathfinder.cs` (new file, new `Pathfinding/` domain folder).

CRITICAL ANTI-OVERCOMPLICATION GUARDRAIL (RESEARCH Pitfall 1): the grid is LOGICALLY SQUARE. The
"isometric" look is render-only (`GridManager.GridToWorld`). This file must contain NO iso math, NO
`GridToWorld`/`WorldToGrid`/`transform.position`, NO fractional coordinates. Neighbors of `(x,y)` are
the 8 cells `(x±1, y±1)`. If you find yourself adding iso projection inside the algorithm — STOP, it's wrong.
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/PROJECT.md
@.planning/ROADMAP.md
@.planning/STATE.md
@.planning/phases/02-pathfinding/02-RESEARCH.md
@.planning/phases/02-pathfinding/02-CONTEXT.md

<interfaces>
<!-- GridManager API the Pathfinder consumes (verified from Assets/Scripts/Grid/GridManager.cs). -->
<!-- Use these directly — no codebase exploration needed. -->

GridManager (singleton, Assets/Scripts/Grid/GridManager.cs):
  public static GridManager Instance { get; }
  public bool IsCellOccupied(int x, int y);   // L95-100: returns TRUE for out-of-bounds AND building cells.
                                               // Single source of truth for walkability. Backed by bool[,] occupiedCells.
  public int  GetGridWidth();                  // L180 — 50 (SerializeField-driven)
  public int  GetGridHeight();                 // L185 — 50
  // GridToWorld exists but is RENDER-ONLY — DO NOT call it from Pathfinder.

UnityEngine.Vector2Int is the cell type (already used as GridManager.unitOccupancy key).
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Create Pathfinder.cs static A* class</name>
  <files>Assets/Scripts/Pathfinding/Pathfinder.cs</files>

  <read_first>
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Code Examples → Pathfinder.cs (new file)" (the verbatim sketch to copy — lines 224-346) + §"Architecture Patterns" Patterns 1,2,3,5 + §"Common Pitfalls" Pitfalls 1,2,5
    - Assets/Scripts/Grid/GridManager.cs (confirm IsCellOccupied / GetGridWidth / GetGridHeight signatures — see <interfaces> above)
    - .planning/phases/02-pathfinding/02-CONTEXT.md §Decisions D-01, D-03, D-06, D-07
  </read_first>

  <action>
Create `Assets/Scripts/Pathfinding/Pathfinder.cs` (this also creates the new `Pathfinding/` folder — Unity
auto-generates the `.cs.meta` on next editor focus; you only write the `.cs`). Write it as UTF-8 (default
for the Write tool — required for the Polish-free but to stay consistent; this file has no Polish strings).

Implement the A* sketch from RESEARCH §"Code Examples" EXACTLY (it is verified against the real GridManager API):

```csharp
// Assets/Scripts/Pathfinding/Pathfinder.cs
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stateless A* over the LOGICAL square 50x50 grid (Vector2Int cells).
/// Isometric look is render-only (GridManager.GridToWorld) — pathfinding is plain square-grid.
/// 8-directional with corner-cutting prevention (D-01). Avoids ONLY buildings (D-03)
/// via GridManager.IsCellOccupied. Goal cell may be a building (D-07). On unreachable
/// goal, returns path to the nearest-reachable explored cell (D-06).
///
/// Contract: returned List excludes the START cell, includes the GOAL (or nearest reachable).
/// path[0] = first cell to step into. start == goal (or fully blocked at start) => empty list.
/// </summary>
public static class Pathfinder
{
    const int COST_ORTHO = 10;
    const int COST_DIAG  = 14; // ~10*sqrt(2)

    static readonly Vector2Int[] Dirs =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0),
        new Vector2Int( 0, 1), new Vector2Int( 0,-1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1),
        new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
    {
        var path = new List<Vector2Int>();
        if (start == goal) return path;

        var grid = GridManager.Instance;
        int w = grid.GetGridWidth();
        int h = grid.GetGridHeight();

        if (goal.x < 0 || goal.x >= w || goal.y < 0 || goal.y >= h) return path;

        var open     = new List<Vector2Int> { start };           // tiny — linear scan fine on 50x50
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gScore   = new Dictionary<Vector2Int, int> { [start] = 0 };
        var closed   = new HashSet<Vector2Int>();

        Vector2Int bestNode = start;          // D-06: nearest-reachable tracking
        int bestH = Heuristic(start, goal);

        while (open.Count > 0)
        {
            int bi = 0; int bestF = int.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                int g = gScore[open[i]];
                int f = g + Heuristic(open[i], goal);
                if (f < bestF) { bestF = f; bi = i; }
            }
            Vector2Int current = open[bi];
            open.RemoveAt(bi);

            if (current == goal)
                return Reconstruct(cameFrom, current);

            closed.Add(current);

            int curH = Heuristic(current, goal);
            if (curH < bestH) { bestH = curH; bestNode = current; }

            foreach (var d in Dirs)
            {
                var n = current + d;
                if (n.x < 0 || n.x >= w || n.y < 0 || n.y >= h) continue;
                if (closed.Contains(n)) continue;

                bool diagonal = d.x != 0 && d.y != 0;

                bool isGoal = n == goal;
                if (!isGoal && grid.IsCellOccupied(n.x, n.y)) continue;   // D-03 + D-07 goal exemption

                if (diagonal)   // D-01 corner-cutting prevention: BOTH shoulders must be free
                {
                    if (grid.IsCellOccupied(current.x + d.x, current.y) ||
                        grid.IsCellOccupied(current.x, current.y + d.y))
                        continue;
                }

                int tentative = gScore[current] + (diagonal ? COST_DIAG : COST_ORTHO);
                if (!gScore.TryGetValue(n, out int gn) || tentative < gn)
                {
                    cameFrom[n] = current;
                    gScore[n] = tentative;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
        }

        return Reconstruct(cameFrom, bestNode);   // D-06: goal unreachable -> nearest-reachable
    }

    static int Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return COST_ORTHO * (dx + dy) - (2 * COST_ORTHO - COST_DIAG) * Mathf.Min(dx, dy);
    }

    static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
    {
        var path = new List<Vector2Int>();
        var cur = end;
        while (cameFrom.ContainsKey(cur)) { path.Add(cur); cur = cameFrom[cur]; }
        path.Reverse();
        return path;
    }
}
```

Hard constraints (DO NOT deviate):
- Use the **linear-scan open list** shown above. DO NOT use `System.Collections.Generic.PriorityQueue` —
  it may not compile under this Unity scripting runtime (RESEARCH Open Question 1, LOW confidence). A
  linear scan over <100 open nodes on 2500 cells is fast enough. (A hand-rolled binary heap is an
  acceptable alternative ONLY if you want it, but the linear scan is the recommended, guaranteed-to-compile choice.)
- NO `GridToWorld`, `WorldToGrid`, `transform`, or float coordinates anywhere in this file (Pitfall 1).
- Integer 10/14 costs only — no float costs / float `==` comparisons (avoids open-set drift).
- The corner-cutting shoulder check uses building occupancy (`IsCellOccupied`), NOT the goal exemption —
  you cannot squeeze diagonally past a building even toward the goal (Pitfall 2).
- Path contract: start-EXCLUSIVE, goal-INCLUSIVE; `start == goal` -> empty list; goal OOB -> empty list
  (caller stops + warns). Document this in the XML summary (already in the sketch).
- This file has NO Polish strings — the no-path warning log lives in `Unit.ComputePath` (Plan 02-03), not here.
  </action>

  <verify>
    <automated>MISSING — no test framework in project (manual play-mode only, per RESEARCH §Validation Architecture). Grep-verifiable substitute: Grep `public static List&lt;Vector2Int&gt; FindPath` in Assets/Scripts/Pathfinding/Pathfinder.cs returns 1 match; Grep `IsCellOccupied\(current\.x \+ d\.x, current\.y\)` returns 1 match (corner-cutting shoulder check present); Grep `PriorityQueue` returns 0 matches; Grep `GridToWorld|WorldToGrid|transform\.position` in this file returns 0 matches (no iso math). Compile gate: open Unity Editor, confirm Console shows no compile errors after the file is added.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `Assets/Scripts/Pathfinding/Pathfinder.cs` exists and contains `public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)`.
    - Grep-verifiable: file contains the corner-cutting shoulder check `IsCellOccupied(current.x + d.x, current.y)` AND `IsCellOccupied(current.x, current.y + d.y)` (D-01).
    - Grep-verifiable: file contains the goal-exemption neighbor check (`bool isGoal = n == goal;` then `if (!isGoal && grid.IsCellOccupied(...))`) (D-07).
    - Grep-verifiable: file contains the nearest-reachable return `Reconstruct(cameFrom, bestNode)` as the final statement of FindPath (D-06) — NOT `return null` and NO `throw`.
    - Grep-verifiable: `PriorityQueue` appears ZERO times; `GridToWorld`/`WorldToGrid`/`transform.position` appear ZERO times in this file.
    - Manual (compile smoke test): open Unity Editor → wait for recompile → Console has no errors. (FindPath is not yet called by anything; Plan 02-03 wires it in.)
  </acceptance_criteria>

  <done>
`Pathfinder.cs` exists in the new `Pathfinding/` folder, compiles cleanly, implements 8-way A* with octile
heuristic + integer costs + corner-cutting prevention + goal exemption + nearest-reachable fallback, contains
no iso math and no PriorityQueue, and returns a start-exclusive/goal-inclusive `List<Vector2Int>`.
  </done>
</task>

</tasks>

<verification>
- `Pathfinder.cs` compiles in Unity (Console clean).
- Algorithm operates purely on `Vector2Int` cells via `GridManager.IsCellOccupied` + bounds (no iso math).
- Corner-cutting (D-01), goal exemption (D-07), nearest-reachable (D-06) all present and grep-confirmed.
- No `PriorityQueue` dependency.
</verification>

<success_criteria>
PATH-01 (algorithm avoids building cells) and PATH-03 (no-path returns nearest-reachable, never throws) are
satisfied at the algorithm level. PATH-04 is satisfied by construction (no per-frame work in this file).
Plan 02-03 will consume `Pathfinder.FindPath` to make the behavior observable in play-mode.
</success_criteria>

<output>
After completion, create `.planning/phases/02-pathfinding/02-01-SUMMARY.md` documenting the path contract
(start-exclusive/goal-inclusive), the open-list choice (linear scan, no PriorityQueue), and any deviation.
</output>
