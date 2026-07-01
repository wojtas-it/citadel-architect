using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 5 (T5) — the "where to go" brain layered on top of the existing Phase 3 autonomous melee.
/// Added to each spawned <see cref="Enemy"/> by <see cref="RaidEvent.SpawnWave"/>. It ONLY issues
/// <c>Unit.MoveTo</c> (throttled) and runs a dedicated attack timer against the Citadel's <see cref="Health"/>.
/// It never re-implements unit-vs-unit attacking: once adjacent to a defender, the existing
/// <c>Unit.CombatTick</c> + movement-freeze handle the fight (RESEARCH §0 Fact A).
///
/// State machine (D-01):
///   HuntDefender  — a defender (Civilian/Warrior) within aggroRadius (Chebyshev): MoveTo adjacent to it.
///   AttackCitadel — adjacent to a Citadel footprint cell: stop moving, tick attack timer → citadelHealth.TakeDamage.
///   MarchToCitadel— default: MoveTo nearest reachable cell adjacent to the Citadel footprint ring.
///
/// Re-targeting is throttled (repathInterval, with a random initial stagger — RESEARCH §7) and SKIPPED while
/// the unit is pinned in melee (Unit.IsEngagedInMelee) so we never spam the pathfinder mid-fight (PATH-04).
///
/// The Citadel is a Building+Health, NOT a Unit, so it is invisible to Unit.CombatTick's unit-only scan —
/// hence this dedicated attack branch (RESEARCH §0 Fact B). EnemyAI re-uses the Enemy's own
/// <c>damage</c>/<c>attackInterval</c> so balance stays in one place.
/// </summary>
[RequireComponent(typeof(Enemy))]
public class EnemyAI : MonoBehaviour
{
    [Header("AI tuning (seeded from RaidConfig by the spawner; SerializeField for inspector tweaks — D-01)")]
    [Tooltip("Promień agro w komórkach (Chebyshev). Obrońca w tym promieniu = priorytetowy cel.")]
    [SerializeField] float aggroRadius = 3f;

    [Tooltip("Co ile sekund przeliczać cel/ścieżkę. NIE per-frame (PATH-04).")]
    [SerializeField] float repathInterval = 0.5f;

    [Header("Phase 8 (08-01 T4) — dane z EnemyData; KONSUMOWANE w Phase 9 (ranged shot)")]
    [Tooltip("Zasięg ataku w komórkach (1 = melee). Phase 8 tylko przechowuje; strzał = Phase 9.")]
    [SerializeField] int attackRange = 1;

    [Tooltip("Czy strzela z dystansu. Phase 8 tylko przechowuje; pocisk + linia = Phase 9 (D-08).")]
    [SerializeField] bool isRanged = false;

    /// <summary>Zasieg ataku (komorki) z EnemyData — Phase 9 uzyje do strzelania. Tylko-odczyt.</summary>
    public int AttackRange => attackRange;

    /// <summary>Czy wrog strzela z dystansu (EnemyData) — Phase 9 wlaczy zachowanie. Tylko-odczyt.</summary>
    public bool IsRanged => isRanged;

    [Header("Phase 9 (09-01) — wizual strzalu ranged (RANGE-02; tunable, balans Phase 13)")]
    [Tooltip("Ile sekund linia strzału jest widoczna po strzale (D-02 ~0.3s).")]
    [SerializeField] float shotLineDuration = 0.3f;

    [Tooltip("Material linii strzału. Zalecany (URP-safe); null => runtime fallback Sprites/Default (bez magenty).")]
    [SerializeField] Material shotLineMaterial;

    [Tooltip("Kolor linii strzału (red = wróg).")]
    [SerializeField] Color shotLineColor = new Color(1f, 0.25f, 0.15f, 1f);

    [Tooltip("Opcjonalny ParticleSystem burstu na trafieniu. null => sama linia (skip-friendly, T5).")]
    [SerializeField] ParticleSystem impactPrefab;

    // AttackCitadel pozostaje melee (gałąź adjacency); RangedAttack = nowy tryb Phase 9 dla isRanged.
    enum AiMode { MarchToCitadel, HuntDefender, RangedAttack }

    Enemy self;
    CitadelTarget citadel;        // cached footprint + Health (set by Configure); may be null if no Citadel

    float repathTimer;            // counts down to next re-target
    float citadelAttackTimer;     // accumulates while adjacent to the Citadel; fires every attackInterval
    Vector2Int lastMoveGoal;      // last cell we issued MoveTo toward (de-dupe identical re-paths)
    bool hasMoveGoal;
    AiMode mode = AiMode.MarchToCitadel;   // intent from the last throttled Decide() — gates the Citadel attack

    // === Phase 9 (09-01) ranged state — only used when self.isRanged (RangedTick path) ===
    RangedAttack ranged;          // lazy-built shoot helper (LineRenderer + instant hit); per-archer
    ParticleSystem impactInstance;// reused burst instance (built once if impactPrefab assigned)
    Unit rangedTargetUnit;        // current defender target (null => aim Citadel); re-selected on throttle
    float shotTimer;              // accumulates dt while in range; fires every effective attackInterval

    // 8-neighbour offsets (Chebyshev) — static, allocation-free.
    static readonly Vector2Int[] Neighbors8 =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    void Awake()
    {
        self = GetComponent<Enemy>();
    }

    /// <summary>
    /// Called by RaidEvent right after spawn: inject the cached Citadel target + tuned knobs, and stagger
    /// the first re-path so 20-30 enemies don't all FindPath on the same frame (RESEARCH §7).
    /// </summary>
    public void Configure(CitadelTarget citadelTarget, float aggro, float repath)
    {
        citadel = citadelTarget;
        aggroRadius = Mathf.Max(0f, aggro);
        repathInterval = Mathf.Max(0.05f, repath);
        repathTimer = Random.Range(0f, repathInterval);   // stagger
    }

    /// <summary>
    /// Phase 8 (08-01 T4, D-07) — wstrzyknij dane typu (zasieg + isRanged) z EnemyData. Wolane przez
    /// Enemy.Configure (ktore wola RaidEvent po AddComponent). Phase 8 TYLKO przechowuje — nie zmienia
    /// maszyny stanow MarchToCitadel/HuntDefender ani timera ataku na Cytadele (pozostaje melee).
    /// Phase 9 skonsumuje attackRange/isRanged do faktycznego strzelania (RANGE-01/02, D-08).
    /// </summary>
    public void ApplyData(EnemyData d)
    {
        if (d == null) return;
        attackRange = Mathf.Max(1, d.attackRange);
        isRanged = d.isRanged;
    }

    void Update()
    {
        if (self == null) return;

        // Phase 9 (09-01): ranged archers run a SEPARATE flow (select target -> stand-off -> shoot). They do
        // NOT use the melee-freeze branch nor the melee Citadel-attack branch below. Melee enemies (wilk/
        // miecznik, isRanged=false) fall through to the UNCHANGED Phase 5 brain + Phase 3 Unit.CombatTick.
        if (RangedActive())
        {
            RangedTick();
            return;
        }

        // RESEARCH §0 Fact A: while pinned in melee the Phase 3 freeze keeps us fighting — don't re-path.
        if (self.IsEngagedInMelee)
        {
            citadelAttackTimer = 0f;   // not attacking the Citadel while fighting a unit
            return;
        }

        // Throttled re-targeting decides the MODE (NOT per-frame — PATH-04). D-01: hunting a nearby defender
        // has PRIORITY over the Citadel, so the defender check happens here, before the attack branch below.
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            Decide();
        }

        // AttackCitadel branch — only while marching (no defender claimed priority this decision) AND adjacent.
        // Runs every frame once adjacent (parallel to Unit's unit-melee), firing on the enemy's attackInterval.
        // The Citadel is Building+Health, not a Unit, so CombatTick can't see it (RESEARCH §0 Fact B).
        if (mode == AiMode.MarchToCitadel
            && citadel != null && citadel.Health != null && citadel.Health.CurrentHP > 0
            && IsAdjacentToCitadel())
        {
            citadelAttackTimer += Time.deltaTime;
            if (citadelAttackTimer >= self.attackInterval)
            {
                citadelAttackTimer = 0f;
                citadel.Health.TakeDamage(self.damage);
                Vector2Int aim = citadel.NearestFootprintCell(self.gridX, self.gridY);
                self.TriggerAttackAnim(GridManager.Instance.GridToWorld(aim.x, aim.y));
                Debug.Log($"{self.TypeName} atakuje Cytadelę (-{self.damage} HP)");
            }
        }
        else
        {
            citadelAttackTimer = 0f;
        }
    }

    /// <summary>
    /// One throttled decision tick — set the mode + issue the MoveTo. D-01: a defender within aggroRadius
    /// always wins (hunt it); after it dies/leaves the next tick finds none and we resume marching.
    /// </summary>
    void Decide()
    {
        Unit defender = FindNearestDefenderInAggro();
        if (defender != null)
        {
            // HuntDefender — walk adjacent to it; the Phase 3 melee takes over on contact.
            mode = AiMode.HuntDefender;
            IssueMove(CellAdjacentToUnit(defender));
            return;
        }

        // MarchToCitadel — head to the nearest reachable cell of the cached footprint ring.
        mode = AiMode.MarchToCitadel;
        if (citadel != null)
        {
            Vector2Int? ringCell = NearestRingCell();
            if (ringCell.HasValue)
                IssueMove(ringCell.Value);
        }
    }

    /// <summary>Issue MoveTo only if the goal changed — avoids re-pathing to the same cell every throttle tick.</summary>
    void IssueMove(Vector2Int goal)
    {
        if (hasMoveGoal && goal == lastMoveGoal) return;
        lastMoveGoal = goal;
        hasMoveGoal = true;
        self.MoveTo(goal);
    }

    // === Defender targeting (registry scan, NOT FindObjectsOfType — RESEARCH §7) ===

    Unit FindNearestDefenderInAggro()
    {
        Unit best = null;
        int bestCheb = int.MaxValue;
        int radius = Mathf.CeilToInt(aggroRadius);

        foreach (var d in UnitRegistry.Defenders)
        {
            if (d == null) continue;
            int dx = Mathf.Abs(d.gridX - self.gridX);
            int dy = Mathf.Abs(d.gridY - self.gridY);
            int cheb = Mathf.Max(dx, dy);          // Chebyshev distance (D-01)
            if (cheb > radius) continue;
            if (cheb < bestCheb) { bestCheb = cheb; best = d; }
        }
        return best;
    }

    // === Phase 9 (09-01) — ranged combat (RANGE-01/02/03, D-04) ===

    /// <summary>
    /// True when this enemy should use the ranged flow. Authoritative source = EnemyData.isRanged (set on the
    /// Enemy at spawn); falls back to the serialized <c>isRanged</c> flag (set via ApplyData / inspector) so the
    /// behavior works even if the spawner wires data before AddComponent&lt;EnemyAI&gt; (current RaidEvent order).
    /// </summary>
    bool RangedActive() => RangedEnabled && citadel != null;

    bool RangedEnabled => (self != null && self.Data != null) ? self.Data.isRanged : isRanged;

    /// <summary>Effective ranged range in cells (Chebyshev). EnemyData wins; min 1 so a misconfigured archer still acts.</summary>
    int RangedRange => Mathf.Max(1, (self != null && self.Data != null) ? self.Data.attackRange : attackRange);

    /// <summary>Effective seconds between shots — Enemy's own attackInterval (EnemyData-seeded), min 0.1s.</summary>
    float RangedInterval => Mathf.Max(0.1f, self.attackInterval);

    /// <summary>
    /// Ranged behavior tick (replaces the melee/march Update path for archers). Throttled re-target + stand-off
    /// move (Pathfinder via Unit.MoveTo); when the target is within RangedRange (Chebyshev) STOP and shoot every
    /// RangedInterval — instant hit via IDamageable. Mirrors the existing Citadel-attack timer pattern.
    /// </summary>
    void RangedTick()
    {
        EnsureRanged();
        ranged.Tick();   // hide the shot line after its lifetime (timer-in-Update; cheap)

        // Throttled decision: pick target (nearest defender else Citadel) + issue a stand-off MoveTo. NOT per-frame.
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            mode = AiMode.RangedAttack;
            rangedTargetUnit = SelectRangedTarget();
            IssueRangedMove();
        }

        int sx = self.gridX, sy = self.gridY;
        int range = RangedRange;

        // Target 1: a living defender. Re-validate every frame (it may have died/Destroyed mid-cooldown).
        if (rangedTargetUnit != null && rangedTargetUnit.CurrentHP > 0)
        {
            if (RangedAttack.Cheb(sx, sy, rangedTargetUnit.gridX, rangedTargetUnit.gridY) <= range)
            {
                shotTimer += Time.deltaTime;
                if (shotTimer >= RangedInterval)
                {
                    shotTimer = 0f;
                    Vector3 from = GridManager.Instance.GridToWorld(sx, sy);
                    Vector3 to = GridManager.Instance.GridToWorld(rangedTargetUnit.gridX, rangedTargetUnit.gridY);
                    ranged.Shoot(rangedTargetUnit, self.damage, from, to);
                    self.TriggerAttackAnim(to);
                    Debug.Log($"{self.TypeName} strzela do {rangedTargetUnit.TypeName} (-{self.damage} HP)");
                }
            }
            else
            {
                shotTimer = 0f;   // out of range — walk closer first (MoveTo already issued), reset cadence
            }
            return;
        }

        // Target died/none → drop the stale handle so the next throttle re-selects (or marches to Citadel).
        rangedTargetUnit = null;

        // Target 2: the Citadel (fallback). Shoot when its nearest footprint cell is within range.
        if (citadel.Health != null && citadel.Health.CurrentHP > 0
            && citadel.ChebyshevToFootprint(sx, sy) <= range)
        {
            shotTimer += Time.deltaTime;
            if (shotTimer >= RangedInterval)
            {
                shotTimer = 0f;
                Vector2Int aim = citadel.NearestFootprintCell(sx, sy);
                Vector3 from = GridManager.Instance.GridToWorld(sx, sy);
                Vector3 to = GridManager.Instance.GridToWorld(aim.x, aim.y);
                ranged.Shoot(citadel.Health, self.damage, from, to);
                self.TriggerAttackAnim(to);
                Debug.Log($"{self.TypeName} strzela do Cytadeli (-{self.damage} HP)");
            }
        }
        else
        {
            shotTimer = 0f;   // marching to the Citadel ring — not yet in shooting range
        }
    }

    /// <summary>Lazy-build the per-archer RangedAttack helper (+ optional reused impact instance) on first use.</summary>
    void EnsureRanged()
    {
        if (ranged != null) return;
        if (impactPrefab != null && impactInstance == null)
        {
            impactInstance = Instantiate(impactPrefab, transform);
            impactInstance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        ranged = new RangedAttack(transform, shotLineDuration, shotLineMaterial, shotLineColor, impactInstance);
    }

    /// <summary>
    /// RANGE-03 target selection: nearest LIVING defender within max(aggroRadius, RangedRange) (Chebyshev,
    /// via UnitRegistry.Defenders — no FindObjects); none → null (caller falls back to the Citadel).
    /// </summary>
    Unit SelectRangedTarget()
    {
        Unit best = null;
        int bestCheb = int.MaxValue;
        int radius = Mathf.Max(Mathf.CeilToInt(aggroRadius), RangedRange);

        foreach (var d in UnitRegistry.Defenders)
        {
            if (d == null || d.CurrentHP <= 0) continue;
            int cheb = RangedAttack.Cheb(self.gridX, self.gridY, d.gridX, d.gridY);
            if (cheb > radius) continue;
            if (cheb < bestCheb) { bestCheb = cheb; best = d; }
        }
        return best;
    }

    /// <summary>
    /// D-04 / OQ-5: move to a stand-off cell within RangedRange of the target (defender or Citadel) and STOP.
    /// Hysteresis (margin 1) — only re-issue a move while Chebyshev distance &gt; range, so the archer doesn't
    /// jitter on the range boundary. Reuses Unit.MoveTo (Pathfinder A*, nearest-reachable when blocked).
    /// </summary>
    void IssueRangedMove()
    {
        int sx = self.gridX, sy = self.gridY;
        int range = RangedRange;

        if (rangedTargetUnit != null && rangedTargetUnit.CurrentHP > 0)
        {
            if (RangedAttack.Cheb(sx, sy, rangedTargetUnit.gridX, rangedTargetUnit.gridY) <= range)
                return;   // already in range — stand and shoot (don't issue a new path)
            IssueMove(StandoffCell(rangedTargetUnit.gridX, rangedTargetUnit.gridY, range));
            return;
        }

        // No defender — stand off from the Citadel footprint.
        if (citadel.Health != null && citadel.Health.CurrentHP > 0)
        {
            if (citadel.ChebyshevToFootprint(sx, sy) <= range) return;   // in range — hold position
            Vector2Int anchor = citadel.NearestFootprintCell(sx, sy);
            IssueMove(StandoffCell(anchor.x, anchor.y, range));
        }
    }

    /// <summary>
    /// Pick a walkable stand-off cell ~range cells from (tx,ty), along the direction target→self (stay on our
    /// side), as close to range as possible. Falls back to a Chebyshev ring scan, then to our own cell (A*
    /// gets us closest). Never returns a building-occupied cell unless none is free (then own cell — graceful).
    /// </summary>
    Vector2Int StandoffCell(int tx, int ty, int range)
    {
        var here = new Vector2Int(self.gridX, self.gridY);

        // Preferred: straight back from the target toward us, clamped to 'range' cells (Chebyshev step).
        int dx = self.gridX - tx;
        int dy = self.gridY - ty;
        int step = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
        if (step > 0)
        {
            int ux = Mathf.Clamp(dx, -1, 1);
            int uy = Mathf.Clamp(dy, -1, 1);
            var cand = new Vector2Int(tx + ux * range, ty + uy * range);
            if (IsWalkable(cand)) return cand;
        }

        // Fallback: scan the Chebyshev ring at exactly 'range' for the walkable cell nearest to us.
        Vector2Int best = here;
        int bestDistSq = int.MaxValue;
        bool found = false;
        for (int ox = -range; ox <= range; ox++)
        {
            for (int oy = -range; oy <= range; oy++)
            {
                if (Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)) != range) continue;   // ring only
                var c = new Vector2Int(tx + ox, ty + oy);
                if (!IsWalkable(c)) continue;
                int ddx = c.x - here.x, ddy = c.y - here.y;
                int dsq = ddx * ddx + ddy * ddy;
                if (dsq < bestDistSq) { bestDistSq = dsq; best = c; found = true; }
            }
        }
        return found ? best : here;
    }

    bool IsWalkable(Vector2Int c)
    {
        var grid = GridManager.Instance;
        if (grid == null) return false;
        if (c.x < 0 || c.x >= grid.GetGridWidth() || c.y < 0 || c.y >= grid.GetGridHeight()) return false;
        return !grid.IsCellOccupied(c.x, c.y);
    }

    // === Citadel geometry helpers ===

    bool IsAdjacentToCitadel()
    {
        if (citadel == null) return false;
        // Adjacent = our cell is one of the footprint's ring cells, i.e. within the expanded footprint
        // but not inside it. Cheapest: are we Chebyshev-adjacent to ANY footprint cell?
        return citadel.IsCellAdjacentToFootprint(self.gridX, self.gridY);
    }

    /// <summary>Nearest reachable footprint-ring cell to our current position (A* nearest-reachable handles blocks).</summary>
    Vector2Int? NearestRingCell()
    {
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

    /// <summary>Nearest walkable 8-neighbour of the target unit's cell (fallback: the unit's own cell — A* gets us close).</summary>
    Vector2Int CellAdjacentToUnit(Unit target)
    {
        var here = new Vector2Int(self.gridX, self.gridY);
        Vector2Int best = new Vector2Int(target.gridX, target.gridY);
        int bestDistSq = int.MaxValue;
        bool found = false;

        for (int i = 0; i < Neighbors8.Length; i++)
        {
            int cx = target.gridX + Neighbors8[i].x;
            int cy = target.gridY + Neighbors8[i].y;
            if (GridManager.Instance != null && GridManager.Instance.IsCellOccupied(cx, cy))
                continue;   // building-blocked — Pathfinder also blocks these
            int dx = cx - here.x, dy = cy - here.y;
            int dsq = dx * dx + dy * dy;
            if (dsq < bestDistSq) { bestDistSq = dsq; best = new Vector2Int(cx, cy); found = true; }
        }
        // If every neighbour is building-blocked, target the unit's cell; A* returns nearest-reachable.
        return found ? best : new Vector2Int(target.gridX, target.gridY);
    }
}
