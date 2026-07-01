# Fix: Unhittable Enemy Wedged Against the 3x3 Citadel

## The bug (recap)

During a raid, a wolf wedged against the 3x3 Citadel footprint became UNKILLABLE.
It attacks via FOOTPRINT-adjacency (it stands on a Citadel "ring" cell), but a
defender only deals damage by physically occupying one of the enemy's 8 neighbour
cells. Next to the 3x3 Citadel, the wolf's only FREE neighbour cells were reachable
only by a diagonal whose "shoulder" is the Citadel. Two compounding causes:

1. The Pathfinder's corner-cutting prevention refused that diagonal, so A* dumped
   the defender 2+ cells short (nearest-reachable, D-06), never adjacent.
2. The defenders' target-cell picker (`CellAdjacentToUnit`) chose the closest free
   neighbour WITHOUT checking the pathfinder could actually reach it -- so even if
   one neighbour were reachable, the picker could hand A* an unreachable one.

Result: no defender ever stood adjacent -> the wolf took no damage -> the raid
never ended.

## Files changed (only the three permitted)

- `Assets/Scripts/Pathfinding/Pathfinder.cs`
- `Assets/Scripts/Units/WarriorAI.cs`
- `Assets/Scripts/Units/CivilianDefenderAI.cs`

No other file touched. ASCII-only additions. No encoding change (no BOM, CRLF
preserved). Braces balanced in all three files (Pathfinder { 15 } 15, WarriorAI
{ 24 } 24, CivilianDefenderAI { 14 } 14). No duplicate declarations.

---

## FIX B (primary) -- Pathfinder.cs: allow the diagonal step INTO the goal cell

The corner-cutting (shoulder) test was applied to EVERY diagonal expansion. The
file already computes `bool isGoal = n == goal;` for the D-07 "goal cell may be a
building" exception. I reused that same flag to skip the shoulder test only when
the diagonal lands ON the goal.

Before (around lines 81-88):

```
// D-01 corner-cutting prevention: both shoulder cells must be free
// (shoulders use building occupancy - cannot squeeze past a building toward the goal)
if (diagonal)
{
    if (grid.IsCellOccupied(current.x + d.x, current.y) ||
        grid.IsCellOccupied(current.x, current.y + d.y))
        continue;
}
```

After:

```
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
```

The only change is the condition `if (diagonal)` -> `if (diagonal && !isGoal)`.

Why this fixes the bug: the defender's goal IS the wolf's free neighbour cell next
to the Citadel. That cell is reachable from the approach tile only by a diagonal
whose shoulder is the 3x3 Citadel. With the shoulder test skipped for the final
goal step, A* now produces a path that ENDS exactly on that neighbour, so the
defender physically lands adjacent to the wolf and Phase 3 melee deals damage.

Why it is safe for general movement (verified by reading):
- The skip applies ONLY when `n == goal`, i.e. the explicitly-requested final
  cell. Every intermediate diagonal still runs the full shoulder check, so units
  cannot cut through building corners mid-path -- the D-01 guarantee is preserved
  for the whole path except its single last step.
- The goal-cell itself was already a documented special case (D-07 lets the goal
  be a building). Letting the goal also be reached by a diagonal is the natural
  extension of "the goal is special; everything before it obeys the rules."
- Worst realistic effect: a unit may land on a cell diagonally past a single
  building corner when that cell was the explicit destination. That is exactly the
  desired melee-approach behaviour, not corner-clipping through a wall en route.

---

## FIX A -- reachability-aware target-cell selection (WarriorAI.cs AND CivilianDefenderAI.cs)

`CellAdjacentToUnit(Unit target)` previously returned the closest building-free
neighbour of the target with NO reachability check. Now it scans the same 8
neighbours and, among those not building-occupied, PREFERS the closest one the
Pathfinder can actually reach. A candidate is "reachable" if it is already our
current cell, OR `Pathfinder.FindPath(here, candidate)` returns a non-empty path
whose LAST cell == candidate (the last-cell match is required because FindPath
returns the nearest-reachable cell on failure -- D-06 -- so a non-empty path alone
does not prove we can stand on the candidate). If NO neighbour is reachable, it
falls back to the closest free neighbour (the exact old behaviour) and finally to
the target's own cell, so behaviour never regresses.

Identical change applied to both files, matching each file's existing names:
- WarriorAI: field `self`, `Neighbors8`, internal method `Vector2Int CellAdjacentToUnit`.
- CivilianDefenderAI: field `self`, `Neighbors8`, `private Vector2Int CellAdjacentToUnit`.
- Both call `GridManager.Instance.IsCellOccupied(cx, cy)` and `Pathfinder.FindPath(Vector2Int, Vector2Int)`.

Before (logic, WarriorAI shown; Civilian identical except language of comments):

```
Vector2Int best = new Vector2Int(target.gridX, target.gridY);
int bestDistSq = int.MaxValue;
bool found = false;
for (int i = 0; i < Neighbors8.Length; i++)
{
    int cx = target.gridX + Neighbors8[i].x;
    int cy = target.gridY + Neighbors8[i].y;
    if (GridManager.Instance != null && GridManager.Instance.IsCellOccupied(cx, cy))
        continue;
    int dx = cx - here.x, dy = cy - here.y;
    int dsq = dx * dx + dy * dy;
    if (dsq < bestDistSq) { bestDistSq = dsq; best = new Vector2Int(cx, cy); found = true; }
}
return found ? best : new Vector2Int(target.gridX, target.gridY);
```

After (logic):

```
Vector2Int closestFree = new Vector2Int(target.gridX, target.gridY);
int closestFreeDistSq = int.MaxValue;
bool foundFree = false;

Vector2Int closestReachable = new Vector2Int(target.gridX, target.gridY);
int closestReachableDistSq = int.MaxValue;
bool foundReachable = false;

for (int i = 0; i < Neighbors8.Length; i++)
{
    int cx = target.gridX + Neighbors8[i].x;
    int cy = target.gridY + Neighbors8[i].y;
    if (GridManager.Instance != null && GridManager.Instance.IsCellOccupied(cx, cy))
        continue;
    var cand = new Vector2Int(cx, cy);
    int dx = cx - here.x, dy = cy - here.y;
    int dsq = dx * dx + dy * dy;

    if (dsq < closestFreeDistSq) { closestFreeDistSq = dsq; closestFree = cand; foundFree = true; }

    bool reachable = cand == here;
    if (!reachable)
    {
        var p = Pathfinder.FindPath(here, cand);
        reachable = p != null && p.Count > 0 && p[p.Count - 1] == cand;
    }
    if (reachable && dsq < closestReachableDistSq)
    {
        closestReachableDistSq = dsq; closestReachable = cand; foundReachable = true;
    }
}

if (foundReachable) return closestReachable;   // PREFER a cell we can actually stand on
if (foundFree)      return closestFree;        // fallback: old behaviour, never regress
return new Vector2Int(target.gridX, target.gridY);
```

Why this fixes the bug: with FIX B making the diagonal-into-goal reachable, the
picker now confirms which of the wolf's free neighbours A* truly reaches and hands
that exact cell to `MoveTo`. The defender therefore commits to a goal it can stand
on, instead of one A* silently truncates 2+ cells away.

Cost: this is only called on the throttled `Decide()` tick (repathInterval default
0.5s, with random stagger) and is skipped entirely while pinned in melee
(`IsEngagedInMelee`). Worst case ~8 `FindPath` calls per defender per repath,
which the brief and the existing PATH-04 throttling design explicitly accept for
the small unit counts (5-15 defenders, 50x50 grid).

Behaviour-never-regresses guarantee: if zero neighbours are reachable (e.g. the
target is fully walled off), `foundReachable` stays false and the method returns
`closestFree` -- byte-for-byte the old result -- then the target's own cell as the
final fallback, exactly as before.

---

## Risk to general movement

- Pathfinder: corner-cutting prevention is unchanged for all non-goal steps;
  only the explicitly-requested goal cell may now be entered diagonally past a
  single building shoulder. No unit can clip through building corners mid-path.
- AI pickers: when nothing is reachable, output is identical to before. When
  something is reachable, the unit simply goes to a confirmed-reachable adjacent
  cell instead of a possibly-unreachable one -- strictly better targeting.
- Extra `FindPath` calls are bounded (<= 8 per defender per throttled repath,
  skipped during melee), consistent with the project's performance constraints.

## Encoding / integrity checks performed

- All ADDED diff lines scanned: 0 non-ASCII bytes.
- No BOM introduced; CRLF line endings preserved in all three files.
- Brace counts balanced (Pathfinder 15/15, WarriorAI 24/24, CivilianDefenderAI 14/14).
- Only the three permitted files modified; no merge performed.
- Old locals (`best`, `bestDistSq`, `found`) fully removed -- no duplicate or dangling declarations.
