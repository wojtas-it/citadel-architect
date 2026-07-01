using UnityEngine;

/// <summary>
/// Phase 6 (06-01 T3) — "where to go" brain dla CYWILA-OBRONCY (DEF-05/D-01). Cienki odpowiednik
/// <see cref="WarriorAI"/> w trybie DefaultDefend, ale BEZ jakiejkolwiek galezi rally — cywil NIGDY nie
/// dostaje flagi (D-01: "ta sama AI co wojownik, ale bez flagi rally").
///
/// Dlaczego osobny komponent zamiast reuse WarriorAI: WarriorAI ma [RequireComponent(typeof(Warrior))]
/// i robi GetComponent&lt;Warrior&gt;() — nie da sie go dolaczyc do Civilian. Ten plik kopiuje WYLACZNIE
/// galaz DefaultDefend: idz do najblizszego zywego Enemy (UnitRegistry.Enemies, Chebyshev) i walcz.
/// Identyczny throttling jak WarriorAI; zero kodu rally. Ring Cytadeli (fallback "brak wroga" z WarriorAI)
/// jest tu zbedny: raid konczy sie gdy wszyscy wrogowie gina, a aggroRadius pokrywa cala mape (50x50),
/// wiec dopoki trwa raid zawsze jest wrog do scigania. Brak wroga w aggro -&gt; cywil stoi (RaidEvent zaraz
/// zakonczy raid i CivilianRaidController go zawroci).
///
/// Jak WarriorAI/EnemyAI: TYLKO wydaje throttled Unit.MoveTo — nie re-implementuje walki. Po dojsciu obok
/// wroga przejmuje istniejacy Phase 3 Unit.CombatTick + freeze ruchu (RESEARCH §0). Re-targeting throttlowany
/// (repathInterval + losowy stagger) i POMIJANY gdy cywil jest spiety w melee (Unit.IsEngagedInMelee) — nigdy
/// nie spamuje pathfindera w trakcie walki (PATH-04).
///
/// Cykl zycia: dolaczany przez <see cref="Civilian.MakeDefender"/> na czas raidu; zdejmowany przez
/// <see cref="Civilian.EndDefend"/> po raidzie (Destroy) -&gt; cywil wraca na stanowisko (04.2 ruch).
/// </summary>
[RequireComponent(typeof(Civilian))]
public class CivilianDefenderAI : MonoBehaviour
{
    [Header("AI tuning (placeholder; balans Phase 13). Mirror WarriorAI DefaultDefend, BEZ rally.")]
    [Tooltip("Promień agro w komórkach (Chebyshev). Wróg w tym promieniu = cel. Domyślnie duży — cywile szukają aktywnie.")]
    [SerializeField] private float aggroRadius = 50f;

    [Tooltip("Co ile sekund przeliczać cel/ścieżkę. NIE per-frame (PATH-04).")]
    [SerializeField] private float repathInterval = 0.5f;

    private Civilian self;

    private float repathTimer;
    private Vector2Int lastMoveGoal;
    private bool hasMoveGoal;

    // 8-sasiedztwo (Chebyshev) — static, bez alokacji.
    private static readonly Vector2Int[] Neighbors8 =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    private void Awake()
    {
        self = GetComponent<Civilian>();
        // Rozjedz pierwszy re-path losowym staggerem, zeby wielu cywili nie liczylo FindPath w tej samej
        // klatce (RESEARCH §7/§8). MakeDefender dodaje wielu obroncow naraz na starcie obrony.
        repathTimer = Random.Range(0f, repathInterval);
    }

    private void Update()
    {
        if (self == null) return;

        // Spiety w melee -> Phase 3 freeze prowadzi walke; nie re-path (RESEARCH §0).
        if (self.IsEngagedInMelee) return;

        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;
        repathTimer = repathInterval;

        Decide();
    }

    /// <summary>Jeden throttled tick decyzji: idz obok najblizszego wroga i MoveTo (de-dup). BEZ galezi rally.</summary>
    private void Decide()
    {
        Unit enemy = FindNearestEnemyInAggro();
        if (enemy != null)
            IssueMove(CellAdjacentToUnit(enemy));   // DefaultDefend: podejdz obok wroga; Phase 3 melee przejmuje na kontakcie
        // Brak wroga w aggro: stoj (raid zaraz sie skonczy / CivilianRaidController zawroci).
    }

    /// <summary>MoveTo tylko gdy cel sie zmienil — nie re-path do tej samej komorki co tick.</summary>
    private void IssueMove(Vector2Int goal)
    {
        if (hasMoveGoal && goal == lastMoveGoal) return;
        lastMoveGoal = goal;
        hasMoveGoal = true;
        self.MoveTo(goal);
    }

    // === Namierzanie wroga (skan rejestru, NIE FindObjectsOfType — RESEARCH §7) ===

    private Unit FindNearestEnemyInAggro()
    {
        Unit best = null;
        int bestCheb = int.MaxValue;
        int radius = Mathf.CeilToInt(aggroRadius);

        foreach (var e in UnitRegistry.Enemies)
        {
            if (e == null) continue;
            int dx = Mathf.Abs(e.gridX - self.gridX);
            int dy = Mathf.Abs(e.gridY - self.gridY);
            int cheb = Mathf.Max(dx, dy);          // Chebyshev (mirror WarriorAI/EnemyAI)
            if (cheb > radius) continue;
            if (cheb < bestCheb) { bestCheb = cheb; best = e; }
        }
        return best;
    }

    /// <summary>
    /// Najlepsza chodliwa komorka 8-sasiedztwa celu pod melee. Swiadoma osiagalnosci (mirror WarriorAI):
    /// sposrod komorek nie zajetych budynkiem PREFERUJ najblizsza, do ktorej Pathfinder realnie dojdzie
    /// (sciezka konczy sie DOKLADNIE na kandydacie, albo kandydat == nasza komorka). To naprawia bug
    /// niezabijalnego wroga: wilk wcisniety w roznarozie 3x3 Cytadeli ma wolne komorki sasiednie, ktore
    /// A* osiagal tylko 2+ pola za krotko. Gdy ZADNA nie jest osiagalna -- wroc do najblizszej wolnej
    /// (stare zachowanie), zeby ruch nigdy nie regresowal. Final fallback: komorka celu (A* dowiezie
    /// blisko). Wolane tylko na throttled Decide() ticku, wiec ~8 FindPath na repath jest OK (PATH-04).
    /// </summary>
    private Vector2Int CellAdjacentToUnit(Unit target)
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
                continue;   // zablokowane budynkiem -- Pathfinder tez to blokuje
            var cand = new Vector2Int(cx, cy);
            int dx = cx - here.x, dy = cy - here.y;
            int dsq = dx * dx + dy * dy;

            if (dsq < closestFreeDistSq) { closestFreeDistSq = dsq; closestFree = cand; foundFree = true; }

            // Osiagalna = juz na niej stoimy, albo A* zwraca sciezke konczaca sie NA tej komorce.
            // (FindPath przy porazce zwraca najblizsza osiagalna komorke, wiec dopasowanie ostatniej
            // komorki dowodzi ze naprawde tu staniemy -- nie 2+ pola za krotko obok Cytadeli.)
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

        if (foundReachable) return closestReachable;   // PREFERUJ komorke, na ktorej naprawde staniemy
        if (foundFree)      return closestFree;        // fallback: stare zachowanie, bez regresji
        return new Vector2Int(target.gridX, target.gridY);
    }
}
