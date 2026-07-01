using UnityEngine;

/// <summary>
/// Phase 5 (05-02 T3) — the "where to go" brain for a deployed <see cref="Warrior"/>, the DEFENDER mirror of
/// <see cref="EnemyAI"/>. Added to each warrior by <see cref="RaidEvent.DeployDefenders"/>. Like EnemyAI it
/// ONLY issues throttled <c>Unit.MoveTo</c> — it never re-implements attacking: once adjacent to an enemy the
/// existing Phase 3 <c>Unit.CombatTick</c> + movement-freeze handle the fight (RESEARCH §0 Fact A). Re-targeting
/// is throttled (repathInterval, random stagger) and SKIPPED while pinned in melee (Unit.IsEngagedInMelee) so
/// the pathfinder is never spammed mid-fight (PATH-04).
///
/// DEFAULT DEFENSE (D-02): move to nearest living ENEMY (UnitRegistry.Enemies, Chebyshev); if none reachable,
/// hold a Citadel-ring anchor (the same cached <see cref="CitadelTarget"/> ring EnemyAI marches to — shared,
/// not re-derived). Symmetric with the enemy "nearest target within radius / else go to anchor" structure.
///
/// SEAM for 05-03 (flag rally): <see cref="RallyCell"/> (Vector2Int?, null = default defense). 05-02 CONSULTS
/// it but NEVER sets it — it stays null. 05-03 wires a RallyController that sets it. Rule mirrors RESEARCH §3:
/// an enemy already in melee range is fought regardless of rally (defense beats marching); otherwise rally
/// (if set) wins over chasing/anchor; otherwise default defense.
///
/// RETURN after raid: RaidEvent calls <see cref="Warrior.BeginReturn"/> (the warrior walks home and
/// dematerializes on arrival). This AI simply stops deciding once the warrior is returning.
/// </summary>
[RequireComponent(typeof(Warrior))]
public class WarriorAI : MonoBehaviour
{
    [Header("AI tuning (seeded from RaidConfig by RaidEvent; SerializeField for inspector tweaks — D-01)")]
    [Tooltip("Promień agro w komórkach (Chebyshev). Wróg w tym promieniu = priorytetowy cel.")]
    [SerializeField] float aggroRadius = 50f;   // warriors defend broadly; default large so they actively seek

    [Tooltip("Co ile sekund przeliczać cel/ścieżkę. NIE per-frame (PATH-04).")]
    [SerializeField] float repathInterval = 0.5f;

    [Tooltip("05-03: gdy wojownik MA flagę (rally), wróg w tym promieniu (Chebyshev) jest jednak zwalczany " +
             "po drodze, a po jego śmierci wojownik wraca do marszu do flagi. Mniejszy niż aggroRadius, " +
             "żeby flaga dominowała na dystans (RESEARCH §3/§4).")]
    [SerializeField] float rallyEngageRadius = 6f;

    Warrior self;
    CitadelTarget citadel;        // shared cached anchor (ring) for the no-enemy fallback; may be null

    float repathTimer;
    Vector2Int lastMoveGoal;
    bool hasMoveGoal;

    /// <summary>
    /// 05-03 rally target. null = default defense. When set, the warrior marches here instead of chasing the
    /// nearest enemy — UNLESS an enemy is within rallyEngageRadius (fought first) or already in melee range.
    /// Set by <see cref="RallyController"/> (per-Koszary flag): pushed to living warriors on SetRally/ClearRally,
    /// and pulled in <see cref="Configure"/> for warriors deployed after a flag was already placed this raid.
    /// </summary>
    public Vector2Int? RallyCell { get; set; }

    // 8-neighbour offsets (Chebyshev) — static, allocation-free.
    static readonly Vector2Int[] Neighbors8 =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    // Szyk garnizonu/zbiorki: stabilny offset per wojownik (wg InstanceID), by nie stali na jednym polu.
    // Srodek + 8 sasiadow + drugi pierscien = do 13 roznych pozycji wokol punktu (Koszary/flaga).
    static readonly Vector2Int[] FormationRing =
    {
        new Vector2Int( 0, 0),
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
        new Vector2Int( 2, 0), new Vector2Int(-2, 0), new Vector2Int(0,  2), new Vector2Int(0, -2),
    };

    /// <summary>Stabilna pozycja w szyku wokol <paramref name="baseCell"/> dla TEGO wojownika (deterministyczna
    /// po InstanceID — nie oscyluje miedzy klatkami; IssueMove i tak de-dupuje).</summary>
    Vector2Int Formation(Vector2Int baseCell)
    {
        int idx = Mathf.Abs(self.GetInstanceID()) % FormationRing.Length;
        return baseCell + FormationRing[idx];
    }

    void Awake()
    {
        self = GetComponent<Warrior>();
    }

    /// <summary>
    /// Called by RaidEvent right after deploy: inject the shared cached Citadel anchor + tuned knobs, and
    /// stagger the first re-path so many warriors don't FindPath on the same frame (RESEARCH §7).
    /// </summary>
    public void Configure(CitadelTarget citadelAnchor, float aggro, float repath)
    {
        citadel = citadelAnchor;
        aggroRadius = Mathf.Max(0f, aggro);
        repathInterval = Mathf.Max(0.05f, repath);
        repathTimer = Random.Range(0f, repathInterval);   // stagger

        // 05-03 PULL: if this warrior's Koszary already has a flag (e.g. flag set, warrior deployed/replaced
        // later this raid), adopt it now so it marches with the rest of its team. Push path (RallyController.
        // SetRally) covers warriors already alive when the flag is placed; this covers the reverse order.
        if (self != null && self.SourceKoszary != null)
        {
            var rally = self.SourceKoszary.GetComponent<RallyController>();
            if (rally != null && rally.HasRally)
                RallyCell = rally.RallyCell;
        }
    }

    void Update()
    {
        if (self == null) return;

        // While pinned in melee the Phase 3 freeze keeps us fighting — don't re-path (RESEARCH §0 Fact A).
        if (self.IsEngagedInMelee) return;

        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;
        repathTimer = repathInterval;

        Decide();
    }

    /// <summary>One throttled decision tick: pick a target cell and MoveTo it (de-duped).</summary>
    void Decide()
    {
        Unit enemy = FindNearestEnemyInAggro();

        // SEAM 05-03 (D-02b): a rally order overrides chasing/anchor — BUT an enemy that crosses our path
        // (within rallyEngageRadius) is fought FIRST; after it dies, FindNearestEnemyInAggro returns null
        // there and we resume the march to the flag. An enemy already adjacent is handled by the Phase 3
        // melee freeze before we even get here. Flag dominates at distance (engage radius << aggro radius).
        if (RallyCell.HasValue)
        {
            if (enemy != null && IsWithinEngage(enemy))
            {
                IssueMove(CellAdjacentToUnit(enemy));   // detour to kill the en-route enemy
                return;
            }
            IssueMove(Formation(RallyCell.Value));      // march to flag (w szyku, nie w jeden punkt)
            return;
        }

        if (enemy != null)
        {
            // DefaultDefend: walk adjacent to the enemy; Phase 3 melee takes over on contact.
            IssueMove(CellAdjacentToUnit(enemy));
            return;
        }

        // Brak wroga: GARNIZON — stoj/spij przy macierzystych Koszarach (homeCell), w DZIEN i w NOCY.
        // Koszary = kwatera zolnierza; NIE zajmuje slotow mieszkalnych w Domach cywili (przyrost cywili
        // przez PopulationGrowth dziala dalej). Flaga wyzej ma priorytet. Fallback (brak Koszar): pierscien Cytadeli.
        if (self.HasHomeCell)
        {
            IssueMove(Formation(self.HomeCell));   // garnizon w lekkim szyku wokol Koszar (nie jeden na drugim)
            return;
        }
        Vector2Int? anchor = NearestRingCell();
        if (anchor.HasValue)
            IssueMove(anchor.Value);
    }

    /// <summary>05-03: czy wrog jest w promieniu "zwalcz po drodze" (Chebyshev) dla wojownika z flaga?</summary>
    bool IsWithinEngage(Unit enemy)
    {
        if (enemy == null) return false;
        int dx = Mathf.Abs(enemy.gridX - self.gridX);
        int dy = Mathf.Abs(enemy.gridY - self.gridY);
        return Mathf.Max(dx, dy) <= Mathf.CeilToInt(rallyEngageRadius);
    }

    /// <summary>Issue MoveTo only if the goal changed — avoids re-pathing to the same cell every throttle tick.</summary>
    void IssueMove(Vector2Int goal)
    {
        if (hasMoveGoal && goal == lastMoveGoal) return;
        lastMoveGoal = goal;
        hasMoveGoal = true;
        self.MoveTo(goal);
    }

    // === Enemy targeting (registry scan, NOT FindObjectsOfType — RESEARCH §7) ===

    Unit FindNearestEnemyInAggro()
    {
        Unit best = null;
        int bestCheb = int.MaxValue;
        int radius = Mathf.CeilToInt(aggroRadius);

        foreach (var e in UnitRegistry.Enemies)
        {
            if (e == null) continue;
            int dx = Mathf.Abs(e.gridX - self.gridX);
            int dy = Mathf.Abs(e.gridY - self.gridY);
            int cheb = Mathf.Max(dx, dy);          // Chebyshev distance (mirror EnemyAI)
            if (cheb > radius) continue;
            if (cheb < bestCheb) { bestCheb = cheb; best = e; }
        }
        return best;
    }

    /// <summary>
    /// Best walkable 8-neighbour of the target's cell to stand on for melee. Reachability-aware:
    /// among the building-unoccupied neighbours, prefer the CLOSEST one the Pathfinder can actually
    /// reach (a real path whose last cell == candidate, or the candidate is already our cell). This
    /// avoids the unkillable-enemy bug where a wolf wedged against the 3x3 Citadel has free neighbours
    /// that A* would only dump us 2+ cells short of. If NONE is reachable, fall back to the closest
    /// free neighbour (the old behaviour) so movement never regresses. Final fallback: the target's
    /// own cell (A* gets us close). Only called on the throttled Decide() tick, so up to ~8 FindPath
    /// calls per repath is acceptable (RESEARCH sec.7 / PATH-04).
    /// </summary>
    Vector2Int CellAdjacentToUnit(Unit target)
    {
        var here = new Vector2Int(self.gridX, self.gridY);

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
                continue;   // building-blocked -- Pathfinder also blocks these
            var cand = new Vector2Int(cx, cy);
            // Spread (anty-zlewanie): nie celuj w pole trzymane przez INNA jednostke — wojownicy OTACZAJA
            // wroga z roznych stron zamiast wchodzic na to samo pole. Wlasne pole (here) dozwolone.
            if (cand != here && GridManager.Instance != null && GridManager.Instance.IsCellOccupiedByUnit(cand))
                continue;
            int dx = cx - here.x, dy = cy - here.y;
            int dsq = dx * dx + dy * dy;

            if (dsq < closestFreeDistSq) { closestFreeDistSq = dsq; closestFree = cand; foundFree = true; }

            // Reachable = already standing on it, or A* returns a path actually ENDING on this cell.
            // (FindPath returns the nearest-reachable cell on failure, so the last-cell match is what
            // proves we can truly stand here -- not 2+ cells short next to the Citadel.)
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
    }

    /// <summary>Nearest reachable Citadel-ring cell to our current position (no-enemy fallback anchor).</summary>
    Vector2Int? NearestRingCell()
    {
        if (citadel == null) return null;
        var ring = citadel.RingCells;
        if (ring == null || ring.Count == 0) return null;

        Vector2Int? best = null;
        int bestDistSq = int.MaxValue;
        var here = new Vector2Int(self.gridX, self.gridY);
        foreach (var c in ring)
        {
            int dx = c.x - here.x, dy = c.y - here.y;
            int dsq = dx * dx + dy * dy;
            if (dsq < bestDistSq) { bestDistSq = dsq; best = c; }
        }
        return best;
    }
}
