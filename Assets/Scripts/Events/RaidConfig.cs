using UnityEngine;

/// <summary>
/// Phase 5 (T2) — MonoBehaviour singleton holding all raid tunables as SerializeFields (BAL-01-ready).
/// <see cref="RaidEvent"/> is a plain C# class (not a MonoBehaviour) so it cannot hold SerializeFields;
/// it reads them from <see cref="Instance"/> in OnStart, falling back to the hardcoded defaults below
/// when no RaidConfig exists in the scene (null-safe — absence must NOT crash, per the plan acceptance).
///
/// HUMAN: attach this component to a scene GameObject (e.g. the existing event/HUD manager object).
/// See 05-01-MANUAL-CHECKLIST.md.
///
/// Forward refs: dmgPerMinBudget is reserved for Phase 8 (full auto-trigger + enemy mix); warningSeconds
/// gets a rich countdown HUD in Phase 7 (UI-01) — here it is just an optional spawn delay.
/// </summary>
public class RaidConfig : MonoBehaviour
{
    public static RaidConfig Instance { get; private set; }

    // === Phase 8 (08-02 T1, D-04) — type-mix data model ===

    /// <summary>Jeden typ wroga + jego względna waga w ruletce mixu.</summary>
    [System.Serializable]
    public class TypeWeight
    {
        public EnemyData type;
        public float weight = 1f;
    }

    /// <summary>Zestaw wag obowiązujący od numeru raidu fromRaidNumber wzwyż (do następnego progu).</summary>
    [System.Serializable]
    public class RaidMix
    {
        [Tooltip("Ten zestaw wag obowiązuje od tego numeru raidu (włącznie).")]
        public int fromRaidNumber = 1;
        public TypeWeight[] weights;
    }

    [Header("HP Budget (D-03a — scales with DayNightCycle.DayNumber)")]
    [Tooltip("Bazowy budżet HP wrogów na raid (Dzień 1). Sumaryczne HP wrogów ≤ budżet.")]
    [SerializeField] private int baseHpBudget = 60;

    [Tooltip("Dodatkowy budżet HP za każdy kolejny dzień: budżet = base + perDay*(DayNumber-1).")]
    [SerializeField] private int perDayHpBudget = 20;

    [Tooltip("REZERWA z Phase 5. ZASTĄPIONA przez baseDmgPerMin/perDayDmgPerMin (Phase 8). Pozostaje dla zgodności inspektora.")]
    [SerializeField] private int dmgPerMinBudget = 0;

    [Header("dmg/min Budget (08-02 T2 — MIĘKKI guard-rail; HP budget = główna dźwignia)")]
    [Tooltip("Bazowy limit łącznego dmg/min wrogów (Dzień 1). Trzymaj WYSOKO (>= ~2x najsilniejszego), inaczej wyzeruje raid 1. Domyślnie 600.")]
    [SerializeField] private int baseDmgPerMin = 600;

    [Tooltip("Dodatkowy limit dmg/min za każdy kolejny dzień. Domyślnie 150.")]
    [SerializeField] private int perDayDmgPerMin = 150;

    [Header("Mix typów wrogów (08-02 T1, D-04 — autoruj w inspektorze)")]
    [Tooltip("Harmonogram wag per numer raidu. Wybierany najwyższy próg fromRaidNumber <= raidNumber, potem ruletka ważona.")]
    [SerializeField] private RaidMix[] mixSchedule;

    [Tooltip("Typ awaryjny gdy mixSchedule pusty/błędny — by nigdy nie wyspawnować NICZEGO. Ustaw na Wilk.")]
    [SerializeField] private EnemyData fallbackType;

    [Header("Spawn / Warning")]
    [Tooltip("Krótki warning przed spawnem wrogów (sekundy). 0 = natychmiast. Bogaty countdown HUD = Phase 7.")]
    [SerializeField] private float warningSeconds = 4f;

    [Tooltip("Maks. liczba wrogów na raid (twardy bezpiecznik, niezależnie od budżetu).")]
    [SerializeField] private int maxEnemiesPerRaid = 30;

    [Header("Enemy AI defaults")]
    [Tooltip("Domyślny promień agro wroga w komórkach (Chebyshev). Wróg poluje na obrońcę w tym promieniu.")]
    [SerializeField] private float defaultAggroRadius = 3f;

    [Tooltip("Co ile sekund EnemyAI przelicza cel/ścieżkę (NIE per-frame — PATH-04). ~0.5s.")]
    [SerializeField] private float repathInterval = 0.5f;

    // === Null-safe getters (RaidEvent / EnemyAI read these) ===
    public int BaseHpBudget => baseHpBudget;
    public int PerDayHpBudget => perDayHpBudget;
    public int DmgPerMinBudget => dmgPerMinBudget;   // legacy (Phase 5); see DmgPerMinBudgetForDay
    public float WarningSeconds => Mathf.Max(0f, warningSeconds);
    public int MaxEnemiesPerRaid => Mathf.Max(1, maxEnemiesPerRaid);
    public float DefaultAggroRadius => Mathf.Max(0f, defaultAggroRadius);
    public float RepathInterval => Mathf.Max(0.05f, repathInterval);

    /// <summary>
    /// Typ awaryjny (gdy mixSchedule pusty/bledny). RaidEvent czyta to, by ZAWSZE miec EnemyData do
    /// nadania wizualu + statystyk, zamiast spawnowac bezksztaltny kwadrat (Fix 1). Moze byc null gdy
    /// czlowiek nie ustawil pola -- wtedy RaidEvent uzywa twardego wizualu awaryjnego.
    /// </summary>
    public EnemyData FallbackType => fallbackType;

    // === Phase 8 (08-02 T2, D-06) — dual budget curves (both grow with DayNumber) ===

    public int BaseDmgPerMin => baseDmgPerMin;
    public int PerDayDmgPerMin => perDayDmgPerMin;

    /// <summary>HP budget dla danego dnia: base + perDay*(d-1). (1)=60, (2)=80 z domyślnymi.</summary>
    public int HpBudgetForDay(int day) => baseHpBudget + perDayHpBudget * Mathf.Max(0, day - 1);

    /// <summary>
    /// Miękki guard-rail dmg/min dla danego dnia: base + perDay*(d-1). (1)=600, (2)=750 z domyślnymi.
    /// Trzymaj wysoko, by HP budget pozostał główną dźwignią (RESEARCH §5 trap). 0 = wyłączony.
    /// </summary>
    public int DmgPerMinBudgetForDay(int day) => baseDmgPerMin + perDayDmgPerMin * Mathf.Max(0, day - 1);

    /// <summary>
    /// P5: przeskaluj budzety raidu mnoznikiem trudnosci scenariusza (1.0 = bez zmian). Skaluje cala
    /// krzywa (base + perDay) dla HP i dmg/min. Stosowane RAZ na starcie gry (ScenarioApplier) na swiezo
    /// zaladowanych wartosciach serializowanych, wiec nie kumuluje sie miedzy przeladowaniami sceny.
    /// </summary>
    public void ApplyIntensityMultiplier(float mult)
    {
        if (mult <= 0f || Mathf.Approximately(mult, 1f)) return;
        baseHpBudget    = Mathf.Max(1, Mathf.RoundToInt(baseHpBudget * mult));
        perDayHpBudget  = Mathf.Max(0, Mathf.RoundToInt(perDayHpBudget * mult));
        baseDmgPerMin   = Mathf.Max(1, Mathf.RoundToInt(baseDmgPerMin * mult));
        perDayDmgPerMin = Mathf.Max(0, Mathf.RoundToInt(perDayDmgPerMin * mult));
        Debug.Log($"RaidConfig: budzety przeskalowane x{mult} (HP base={baseHpBudget}, dmg/min base={baseDmgPerMin}).");
    }

    // === Phase 8 (08-02 T2) — persistent raid counter (przeżywa domain-reload bo MonoBehaviour) ===

    private int raidNumber = 0;

    /// <summary>Numer ostatnio rozpoczętego raidu (1-based; 0 przed pierwszym). Tylko-odczyt.</summary>
    public int RaidNumber => raidNumber;

    /// <summary>Inkrementuje + zwraca numer kolejnego raidu (1, 2, 3...). RaidEvent woła to RAZ w OnStart.</summary>
    public int NextRaidNumber() => ++raidNumber;

    /// <summary>P6: przywroc numer raidu z zapisu (mix bracket). Clamp >= 0.</summary>
    public void SetRaidNumber(int n) => raidNumber = Mathf.Max(0, n);

    // === P4 (dzikie zwierzeta) — jednorazowy mnoznik skali NASTEPNEGO raidu ===

    private float pendingRaidScale = 1f;

    /// <summary>
    /// P4: ustaw jednorazowy mnoznik budzetu HP NASTEPNEGO raidu (np. lekki atak dzikich zwierzat = 0.4).
    /// 1 = bez zmian. Konsumowany RAZ przez RaidEvent.OnStart (potem wraca do 1, nie kumuluje sie).
    /// </summary>
    public void SetNextRaidScale(float scale) => pendingRaidScale = Mathf.Clamp(scale, 0.05f, 5f);

    /// <summary>P4: odczytaj + zresetuj jednorazowy mnoznik skali (RaidEvent woła to RAZ w OnStart).</summary>
    public float ConsumeNextRaidScale() { float s = pendingRaidScale; pendingRaidScale = 1f; return s; }

    // === Phase 8 (08-02 T1, D-04) — weighted type selection ===

    /// <summary>
    /// Wybierz typ wroga dla danego numeru raidu: najwyższy RaidMix z fromRaidNumber <= raidNumber,
    /// potem ruletka ważona po jego weights. Null-safe — przy braku/błędzie mixu zwraca fallbackType.
    /// </summary>
    public EnemyData PickType(int raidNumber)
    {
        RaidMix mix = SelectMix(raidNumber);
        if (mix == null || mix.weights == null || mix.weights.Length == 0)
            return fallbackType;

        float total = 0f;
        foreach (var tw in mix.weights)
            if (tw != null && tw.type != null && tw.weight > 0f) total += tw.weight;

        if (total <= 0f) return fallbackType;

        float roll = Random.Range(0f, total);
        float acc = 0f;
        foreach (var tw in mix.weights)
        {
            if (tw == null || tw.type == null || tw.weight <= 0f) continue;
            acc += tw.weight;
            if (roll <= acc) return tw.type;
        }
        return fallbackType;   // float rounding guard
    }

    /// <summary>Najwyższy RaidMix którego fromRaidNumber <= raidNumber (null gdy żaden / brak harmonogramu).</summary>
    RaidMix SelectMix(int raidNumber)
    {
        if (mixSchedule == null || mixSchedule.Length == 0) return null;

        RaidMix best = null;
        foreach (var m in mixSchedule)
        {
            if (m == null) continue;
            if (m.fromRaidNumber <= raidNumber && (best == null || m.fromRaidNumber > best.fromRaidNumber))
                best = m;
        }
        return best;
    }

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(this);   // keep the GameObject; only drop the duplicate component
            return;
        }
        raidNumber = 0;      // reset per play session (domain-reload safety — RESEARCH §8/§9)
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
