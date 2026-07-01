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

        // Out-of-bounds goal: nothing sensible to do — return empty (caller stops + warns).
        if (goal.x < 0 || goal.x >= w || goal.y < 0 || goal.y >= h) return path;

        var open     = new List<Vector2Int> { start };           // tiny — linear scan is fine on 50x50
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gScore   = new Dictionary<Vector2Int, int> { [start] = 0 };
        var closed   = new HashSet<Vector2Int>();

        Vector2Int bestNode = start;          // D-06: nearest-reachable tracking
        int bestH = Heuristic(start, goal);

        while (open.Count > 0)
        {
            // pop lowest f = g + h (linear scan; swap for a binary heap if profiling demands)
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
                return Reconstruct(cameFrom, current);   // includes goal, excludes start

            closed.Add(current);

            int curH = Heuristic(current, goal);
            if (curH < bestH) { bestH = curH; bestNode = current; }

            foreach (var d in Dirs)
            {
                var n = current + d;
                if (n.x < 0 || n.x >= w || n.y < 0 || n.y >= h) continue;
                if (closed.Contains(n)) continue;

                bool diagonal = d.x != 0 && d.y != 0;

                // Walkable: buildings block, EXCEPT the goal cell is allowed (D-07).
                bool isGoal = n == goal;
                if (!isGoal && grid.IsCellOccupied(n.x, n.y)) continue;

                // D-01 corner-cutting prevention: both shoulder cells must be free
                // (shoulders use building occupancy -- cannot squeeze past a building toward the goal).
                // EXCEPTION (mirror of the D-07 goal-cell rule above): when the diagonal lands ON the
                // explicitly-requested goal cell, skip the shoulder test so a unit may slip diagonally
                // onto a goal whose only free approach is wedged beside a building (e.g. an enemy's free
                // neighbour next to the 3x3 Citadel). Corner-cutting stays blocked for every NON-goal
                // diagonal, so mid-path units still cannot squeeze through building corners.
                if (diagonal && !isGoal)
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

        // Goal unreachable (D-06): return path to nearest explored cell. If that's the
        // start itself, Reconstruct yields an empty list (caller stops + warns).
        return Reconstruct(cameFrom, bestNode);
    }

    static int Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        // octile: 10*(dx+dy) - 6*min(dx,dy)
        return COST_ORTHO * (dx + dy) - (2 * COST_ORTHO - COST_DIAG) * Mathf.Min(dx, dy);
    }

    static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
    {
        var path = new List<Vector2Int>();
        var cur = end;
        while (cameFrom.ContainsKey(cur)) { path.Add(cur); cur = cameFrom[cur]; }
        path.Reverse();              // start-exclusive, goal-inclusive
        return path;                 // empty if end == start (no cameFrom entry)
    }
}
