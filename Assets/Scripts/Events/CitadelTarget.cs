using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 5 (T4/T5) — a cached snapshot of the Citadel as an ATTACK TARGET, built once per raid in
/// <see cref="RaidEvent.OnStart"/> and shared by every <see cref="EnemyAI"/>. The Citadel is a
/// Building+Health (NOT a Unit), so enemies need a dedicated reference instead of the unit-occupancy
/// dictionary (RESEARCH §0 Fact B). Caching it once avoids 20-30 enemies each scanning the scene per re-path
/// (RESEARCH §7).
///
/// Holds: the Citadel's <see cref="Health"/> (attack target), its footprint rectangle (origin + size), and a
/// precomputed RING of walkable cells immediately around the footprint (the march goals). All read-only after
/// construction.
/// </summary>
public class CitadelTarget
{
    public Health Health { get; }
    public Building Building { get; }

    readonly int originX, originY, sizeX, sizeY;

    /// <summary>Walkable cells immediately surrounding the footprint — enemy march goals (nearest reachable wins).</summary>
    public IReadOnlyList<Vector2Int> RingCells { get; }

    public CitadelTarget(Building building, Health health)
    {
        Building = building;
        Health = health;
        originX = building.gridX;
        originY = building.gridY;
        sizeX = Mathf.Max(1, building.gridSize.x);
        sizeY = Mathf.Max(1, building.gridSize.y);
        RingCells = BuildRing();
    }

    /// <summary>
    /// Phase 9 (09-01, RANGE-01) — Chebyshev distance (in cells) from (x,y) to the NEAREST footprint cell.
    /// Cells inside the footprint return 0. Lets a ranged enemy test "Citadel within attackRange" with the
    /// same Chebyshev model used for defenders/aggro (clamp-to-rect = closest footprint cell). Additive.
    /// </summary>
    public int ChebyshevToFootprint(int x, int y)
    {
        int nx = Mathf.Clamp(x, originX, originX + sizeX - 1);   // nearest footprint cell (clamp into rect)
        int ny = Mathf.Clamp(y, originY, originY + sizeY - 1);
        return Mathf.Max(Mathf.Abs(x - nx), Mathf.Abs(y - ny));
    }

    /// <summary>
    /// Phase 9 (09-01) — the footprint cell nearest to (x,y), as a world-anchor for the shot line endpoint
    /// (LineRenderer aims at the Citadel's closest edge cell, not a corner). Additive read-only helper.
    /// </summary>
    public Vector2Int NearestFootprintCell(int x, int y)
    {
        int nx = Mathf.Clamp(x, originX, originX + sizeX - 1);
        int ny = Mathf.Clamp(y, originY, originY + sizeY - 1);
        return new Vector2Int(nx, ny);
    }

    /// <summary>True if (x,y) is Chebyshev-adjacent to (touching) any footprint cell — i.e. melee range.</summary>
    public bool IsCellAdjacentToFootprint(int x, int y)
    {
        // Inside the footprint itself does NOT count as "adjacent attacker position" — but enemies cannot
        // stand inside the footprint (it is building-occupied), so the practical test is: within the
        // expanded (footprint+1) rectangle AND not strictly inside the footprint.
        bool insideExpanded =
            x >= originX - 1 && x <= originX + sizeX &&
            y >= originY - 1 && y <= originY + sizeY;
        if (!insideExpanded) return false;

        bool insideFootprint =
            x >= originX && x < originX + sizeX &&
            y >= originY && y < originY + sizeY;
        return !insideFootprint;
    }

    /// <summary>Build the one-cell ring around the footprint, keeping only in-bounds, non-building cells.</summary>
    List<Vector2Int> BuildRing()
    {
        var ring = new List<Vector2Int>();
        var grid = GridManager.Instance;

        for (int x = originX - 1; x <= originX + sizeX; x++)
        {
            for (int y = originY - 1; y <= originY + sizeY; y++)
            {
                // skip cells strictly inside the footprint
                bool insideFootprint =
                    x >= originX && x < originX + sizeX &&
                    y >= originY && y < originY + sizeY;
                if (insideFootprint) continue;

                // only the surrounding 1-cell border (not corners-of-corners beyond it — loop already bounds it)
                if (grid != null)
                {
                    if (x < 0 || x >= grid.GetGridWidth() || y < 0 || y >= grid.GetGridHeight()) continue;
                    if (grid.IsCellOccupied(x, y)) continue;   // building-blocked — can't stand here
                }
                ring.Add(new Vector2Int(x, y));
            }
        }
        return ring;
    }
}
