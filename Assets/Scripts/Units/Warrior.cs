using UnityEngine;

/// <summary>Wojownik — niebieski, HP=50/dmg=10 (UNIT-02: wyższe HP niż cywil; stats placeholder — Phase 13).
///
/// Phase 5 (05-02): wojownik to W CZASIE POKOJU tylko LICZNIK (WorkerSlots.assignedWorkers, role==Warrior
/// na Koszarach). RaidEvent.DeployDefenders MATERIALIZUJE te liczniki w fizyczne Warrior GameObjecty na
/// starcie raidu i DEMATERIALIZUJE ocalalych po raidzie. Licznik Koszar mowi ILU wystawic; deploy/return
/// go NIE rusza (czysty GameObject lifecycle, ZERO matematyki populacji).
///
/// RECONCILIATION INVARIANT (gdy wystawiony wojownik GINIE):
///   1. Unit.Die -> Unit.OnUnitDied(Warrior) -> PopulationManager.RegisterInjured — DOKLADNIE RAZ
///      (usedPopulation--, warriorsCount--, injuredCount++; istniejacy pipeline 4/4.1).
///   2. OnDied() (ten plik) -> sourceKoszary.RemoveOneSilently() — koryguje WIDOCZNY licznik Koszar.
///   3. NIGDY FreePopulation (wlasciciel populacji = injured pipeline).
///   4. NIGDY return GameObjectu (Die() i tak Destroy'uje).
/// Powrot po raidzie (przezyl) idzie PRZEZ OnArrived(ReturningHome)->Destroy — NIE przez Die() —
/// wiec NIE odpala injured ani RemoveOneSilently (licznik Koszar nietkniety).
/// </summary>
public class Warrior : Unit
{
    public override Color UnitColor => Color.blue;
    public override string TypeName => "Wojownik";

    // === Phase 12 (TRAIN-03, D-04): staty wyprowadzane z POZIOMU KOSZAR (SourceKoszary.Level).
    // base * mnoznik[poziom]: lvl1 50/10, lvl2 60/12, lvl3 75/15. Tunable (balans Phase 13). ===
    [Header("Skalowanie poziomem (Phase 12 — base * mnożnik[poziom])")]
    [Tooltip("Bazowe maks. HP (poziom 1).")]
    [SerializeField] private int baseMaxHP = 50;
    [Tooltip("Bazowe obrażenia (poziom 1).")]
    [SerializeField] private int baseDamage = 10;
    [Tooltip("Mnożniki statów wg poziomu: idx 0 = lvl1.")]
    [SerializeField] private float[] levelMultiplier = { 1.0f, 1.2f, 1.5f };

    /// <summary>Aktualny poziom wojownika (= poziom macierzystych Koszar w chwili przeliczenia).</summary>
    public int Level { get; private set; } = 1;

    // D-06: a warrior death reports the Warrior role to PopulationManager (injured warrior).
    protected override WorkerRole DeathRole => WorkerRole.Warrior;

    // 05-02: Koszary z ktorych ten wojownik zostal wystawiony. null => nie z deployu (guard reconciliation).
    private WorkerSlots sourceKoszary;

    // 05-02: komorka powrotu (wejscie do macierzystych Koszar). Ustawiana przy deployu.
    private Vector2Int homeCell;
    private bool hasHomeCell;

    // 05-02: tryb "wracam do Koszar po raidzie" — po dojsciu Warrior sam siebie Destroy'uje (dematerializacja).
    private bool isReturning;

    public WorkerSlots SourceKoszary => sourceKoszary;
    public Vector2Int HomeCell => homeCell;
    /// <summary>Czy wojownik ma ustawiona komorke macierzystych Koszar (garnizon: punkt stania poza walka).</summary>
    public bool HasHomeCell => hasHomeCell;

    protected override void Awake()
    {
        base.Awake();
        maxHP = 50;     // UNIT-02: higher than Civilian's 10
        currentHP = 50;
        damage = 10;            // D-07 placeholder (balance: Phase 13 / BAL-01)
        attackInterval = 1.0f;  // D-07 placeholder
    }

    /// <summary>05-02: ustaw zrodlowe Koszary (back-ref do reconciliation przy smierci). Wolane przy deployu.</summary>
    public void SetSourceKoszary(WorkerSlots koszary)
    {
        sourceKoszary = koszary;
    }

    /// <summary>05-02: ustaw komorke powrotu (wejscie do macierzystych Koszar). Wolane przy deployu.</summary>
    public void SetHomeCell(Vector2Int cell)
    {
        homeCell = cell;
        hasHomeCell = true;
    }

    /// <summary>
    /// Phase 12: przelicz staty z poziomu macierzystych Koszar (SourceKoszary.Level, domyslnie 1).
    /// To jest seam ktory RaidEvent woła po deployu — teraz faktycznie skaluje wystawionego wojownika
    /// do aktualnego poziomu Koszar (D-03: spojne dla rekrutowanych i wracajacych z leczenia).
    /// </summary>
    public void RecomputeStats()
    {
        int level = sourceKoszary != null ? sourceKoszary.Level : 1;
        RecomputeStats(level);
    }

    /// <summary>
    /// Phase 12 (TRAIN-03, D-04): ustaw HP/dmg = base * mnoznik[poziom] (clamp poziomu do 1..len).
    /// currentHP podbijane do nowego maxHP; odswieza pasek HP (RefreshHealth -> OnHealthChanged).
    /// Wolane tez przez KoszaryTraining po awansie dla zywych wojownikow tych Koszar.
    /// </summary>
    public void RecomputeStats(int level)
    {
        int len = (levelMultiplier != null && levelMultiplier.Length > 0) ? levelMultiplier.Length : 1;
        int idx = Mathf.Clamp(level - 1, 0, len - 1);
        float m = (levelMultiplier != null && levelMultiplier.Length > 0) ? levelMultiplier[idx] : 1.0f;

        Level = idx + 1;
        maxHP = Mathf.RoundToInt(baseMaxHP * m);
        damage = Mathf.RoundToInt(baseDamage * m);
        currentHP = maxHP;
        RefreshHealth();   // odswiez pasek HP (maxHP/currentHP sie zmienily)
    }

    /// <summary>
    /// 05-02: rozpocznij powrot do Koszar po koncu raidu. Idzie do home cell z intencja ReturningHome;
    /// po dojsciu OnArrived dematerializuje (Destroy). Brak home cell -> Destroy od razu (czysty lifecycle).
    /// </summary>
    public void BeginReturn()
    {
        isReturning = true;
        if (!hasHomeCell)
        {
            Dematerialize();
            return;
        }
        GoTo(homeCell, rememberOrigin: false, MoveIntent.ReturningHome);
    }

    /// <summary>
    /// 05-02: zejscie z planszy ocalalego wojownika BEZ przejscia przez Die() — czysty GameObject lifecycle.
    /// ZERO matematyki populacji, licznik Koszar nietkniety. OnDisable (Unit) sam wyrejestruje z UnitRegistry
    /// i gridu, wiec nie zostaje duch-obronca.
    /// </summary>
    public void Dematerialize()
    {
        Destroy(gameObject);
    }

    // === Phase 5 (05-02 T4) — reconciliation przy smierci wystawionego wojownika ===
    protected override void OnDied()
    {
        // RegisterInjured juz padlo (Unit.Die -> OnUnitDied). Tu TYLKO korekta licznika Koszar.
        // Guard: tylko wystawiony wojownik (sourceKoszary != null). BEZ FreePopulation.
        if (sourceKoszary != null)
            sourceKoszary.RemoveOneSilently();
    }

    // === Phase 5 (05-02 T5) — dom wojownika = Koszary; powrot po raidzie konczy sie dematerializacja ===
    protected override void OnArrived(MoveIntent intent)
    {
        base.OnArrived(intent);
        if (isReturning && intent == MoveIntent.ReturningHome)
            Dematerialize();   // doszedl do Koszar -> znika (counts juz w WorkerSlots)
    }

    public override void ReturnHome()
    {
        // 05-02: "dom" wojownika to macierzyste Koszary. Gdy znamy home cell, idz tam (ReturningHome);
        // inaczej deleguj do bazy (ReturnToOrigin) — spojny kontrakt dla wszystkich Unit.
        if (hasHomeCell)
        {
            isReturning = true;
            GoTo(homeCell, rememberOrigin: false, MoveIntent.ReturningHome);
            return;
        }
        base.ReturnHome();
    }
}
