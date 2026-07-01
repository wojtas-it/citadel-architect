using UnityEngine;
using System;

/// <summary>
/// Współdzielony stan ręcznego przypisywania pracowników dla DOWOLNEGO budynku pracy
/// (produkcyjny LUB Koszary) — Phase 4 (D-01/D-04).
///
/// To jest jednolity mechanizm „przypisz ludzi ręcznie": ProductionBuilding skaluje produkcję
/// po <see cref="assignedWorkers"/>, a Koszary rekrutują wojownika przez <see cref="AssignOne"/>
/// z rolą <see cref="WorkerRole.Warrior"/> (rekrutacja = przypisanie, bez spawnu jednostki na grid).
///
/// Komponent dołączany w runtime przez <c>Building.Initialize</c> gdy <c>BuildingData.maxWorkers &gt; 0</c>
/// (analogicznie do komponentu Health). Faktyczna arytmetyka wolnej/zajętej populacji żyje w
/// PopulationManager.UsePopulation/FreePopulation — tutaj tylko wołamy te metody oraz utrzymujemy
/// liczniki ról przez RegisterAssigned/RegisterUnassigned (additive, nie ruszamy Use/Free math).
/// </summary>
public class WorkerSlots : MonoBehaviour
{
    [Header("Worker assignment (Phase 4 — manual)")]
    [Tooltip("Maks. ręcznie przypisanych pracowników (seedowane z BuildingData.maxWorkers).")]
    public int maxWorkers = 0;

    [Tooltip("Aktualnie przypisani pracownicy (0..maxWorkers) — jedyne źródło prawdy.")]
    public int assignedWorkers = 0;

    [Tooltip("Rola przypisanych: Worker (produkcja) lub Warrior (Koszary).")]
    public WorkerRole role = WorkerRole.Worker;

    // === Phase 12 (TRAIN-02/03, D-03): poziom JEST cecha KOSZAR, nie pojedynczego wojownika.
    // Trening (KoszaryTraining) podnosi ten poziom; kazdy wojownik z tych Koszar (rekrutowany,
    // wystawiany, wracajacy z leczenia) wyprowadza staty z aktualnego poziomu (Warrior.RecomputeStats). ===
    [Header("Poziom Koszar (Phase 12 — training)")]
    [Tooltip("Aktualny poziom Koszar (1..maxLevel). Skaluje HP/dmg wojowników tych Koszar.")]
    public int level = 1;

    [Tooltip("Maksymalny poziom Koszar.")]
    public int maxLevel = 3;

    // === Phase 4.2 (D-05): rozdzielenie "slot przypisany" (assignedWorkers, natychmiast)
    // od "slot produkuje" (activeWorkers, po dojsciu fizycznego osadnika). ProductionBuilding
    // czyta ActiveWorkers. assignedWorkers POZOSTAJE jedynym zrodlem prawdy dla populacji/05-02. ===
    [Tooltip("Slotów aktywnie produkujących (0..assignedWorkers) — rośnie po dojściu osadnika (ActivateOne).")]
    [SerializeField] private int activeWorkers = 0;

    [Tooltip("Gdy true: aktywacja natychmiast przy przypisaniu (zachowanie Phase 4 — zero regresji). " +
             "false (04.2-03): produkcja rusza dopiero po dojściu osadnika (ActivateOne), ALE tylko gdy " +
             "SettlerRegistry jest w scenie — bez Registry AssignOne i tak aktywuje od razu (fallback grywalny).")]
    [SerializeField] private bool instantActivate = false;

    /// <summary>Liczba slotow ktore FAKTYCZNIE produkuja (po dojsciu osadnika). Czytane przez ProductionBuilding.</summary>
    public int ActiveWorkers => activeWorkers;

    /// <summary>Budynek do ktorego nalezy ten WorkerSlots (ten sam GameObject). Dla SettlerRegistry (04.2-03).</summary>
    public Building Building => GetComponent<Building>();

    /// <summary>Komorka wejscia (cel ruchu osadnika do pracy). Deleguje do Building.GetEntranceCell().</summary>
    public Vector2Int EntranceCell
    {
        get
        {
            var b = Building;
            return b != null ? b.GetEntranceCell() : new Vector2Int(0, 0);
        }
    }

    /// <summary>Powiadamia panel/HUD o zmianie liczby przypisanych.</summary>
    public event Action OnSlotsChanged;

    // === Phase 12 — poziom Koszar (read-only API + awans) ===

    /// <summary>Aktualny poziom Koszar (1..maxLevel). Czytany przez Warrior.RecomputeStats.</summary>
    public int Level => level;

    /// <summary>Maksymalny poziom Koszar.</summary>
    public int MaxLevel => maxLevel;

    /// <summary>Powiadamia panel/HUD o awansie poziomu Koszar.</summary>
    public event Action OnLevelChanged;

    /// <summary>Mozna awansowac: to Koszary (role == Warrior) i nie osiagnieto maksimum.</summary>
    public bool CanLevelUp => role == WorkerRole.Warrior && level < maxLevel;

    /// <summary>
    /// Phase 12 (TRAIN-02): podnies poziom Koszar o 1 (clamp do maxLevel). No-op gdy !CanLevelUp.
    /// Fire OnLevelChanged + OnSlotsChanged (panel sie odswiezy). Przeliczenie statow wojownikow
    /// tych Koszar nalezy do wolajacego (KoszaryTraining.CompleteTraining).
    /// </summary>
    public void LevelUp()
    {
        if (!CanLevelUp) return;
        level = Mathf.Min(level + 1, maxLevel);
        Debug.Log($"Koszary awansowały na poziom {level}");
        OnLevelChanged?.Invoke();
        OnSlotsChanged?.Invoke();
    }

    /// <summary>Można przypisać kolejnego: jest wolny slot ORAZ jest wolna populacja.</summary>
    public bool CanAssign =>
        assignedWorkers < maxWorkers &&
        PopulationManager.Instance != null &&
        PopulationManager.Instance.HasFreePopulation(1);

    /// <summary>Można odpiąć: ktoś jest przypisany.</summary>
    public bool CanUnassign => assignedWorkers > 0;

    /// <summary>Seed z BuildingData (wołane z Building.Initialize).</summary>
    public void Configure(int max, WorkerRole r)
    {
        maxWorkers = max;
        role = r;
    }

    /// <summary>
    /// Przypisz jednego osadnika: konsumuje 1 wolną populację, zwiększa licznik przypisanych
    /// oraz licznik roli. Zwraca false + log gdy nie można.
    /// </summary>
    public bool AssignOne()
    {
        if (!CanAssign)
        {
            Debug.Log("Brak wolnej populacji lub brak slotów");
            return false;
        }

        if (!PopulationManager.Instance.UsePopulation(1))
        {
            // Wyścig: ktoś inny zabrał populację między CanAssign a tutaj.
            Debug.Log("Brak wolnej populacji lub brak slotów");
            return false;
        }

        assignedWorkers++;
        PopulationManager.Instance.RegisterAssigned(role);

        // Phase 4.2: aktywuj produkcje NATYCHMIAST gdy instantActivate (zachowanie Phase 4),
        // LUB gdy brak SettlerRegistry w scenie (fallback — gra grywalna bez warstwy fizycznej).
        // Inaczej activeWorkers zostaje za assignedWorkers i czeka na ActivateOne() po dojsciu osadnika.
        if (instantActivate || SettlerRegistry.Instance == null)
            activeWorkers = assignedWorkers;

        // Powiadom warstwe fizyczna (no-op gdy brak Registry).
        SettlerRegistry.Instance?.OnWorkerAssigned(this);

        // Garnizon (nowy model): Koszary wystawiaja FIZYCZNEGO wojownika stojacego przy nich (skorka wojownika),
        // sterowalnego flaga, atakujacego sam podczas raidu. Niezalezne od SettlerRegistry (WorkerSlots zawsze dziala).
        if (role == WorkerRole.Warrior)
            SpawnGarrisonWarrior();

        OnSlotsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Odepnij jednego osadnika: zwraca 1 do wolnej populacji oraz zmniejsza licznik roli.
    /// </summary>
    public bool UnassignOne()
    {
        if (!CanUnassign) return false;

        assignedWorkers--;
        PopulationManager.Instance.FreePopulation(1);
        PopulationManager.Instance.RegisterUnassigned(role);

        // Phase 4.2: produkcja staje OD RAZU przy odpieciu (clamp activeWorkers do nowego assignedWorkers).
        if (activeWorkers > assignedWorkers)
            activeWorkers = assignedWorkers;

        // Powiadom warstwe fizyczna: osadnik wraca do domu (no-op gdy brak Registry).
        SettlerRegistry.Instance?.OnWorkerUnassigned(this);

        // Garnizon: zdejmij jednego wojownika tych Koszar (czysty Destroy, BEZ matematyki populacji —
        // FreePopulation/RegisterUnassigned juz wyzej).
        if (role == WorkerRole.Warrior)
            DespawnGarrisonWarrior();

        OnSlotsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Phase 4.2 (D-05): aktywuj jeden slot produkcyjny PO DOJSCIU fizycznego osadnika do budynku.
    /// Wolane przez Civilian.OnArrived(GoingToWork) przez SettlerRegistry. Nigdy nie przekracza
    /// assignedWorkers (rezerwacja logiczna). NIE rusza populacji ani assignedWorkers.
    /// </summary>
    public void ActivateOne()
    {
        if (activeWorkers < assignedWorkers)
        {
            activeWorkers++;
            OnSlotsChanged?.Invoke();
        }
    }

    /// <summary>
    /// Phase 5 (05-02 T1, T4) — RECONCILIATION: zmniejsz WIDOCZNY licznik wojownikow o 1 BEZ zadnej
    /// matematyki populacji. Wolane WYLACZNIE gdy wystawiony (deployed) wojownik GINIE podczas raidu.
    ///
    /// Dlaczego bez FreePopulation/RegisterUnassigned: smierc juz przeszla przez istniejacy pipeline
    /// (Unit.Die -> Unit.OnUnitDied -> PopulationManager.RegisterInjured), ktory zdjal usedPopulation--,
    /// warriorsCount--, injuredCount++. Tu zostaje TYLKO skorygowanie licznika Koszar (assignedWorkers),
    /// ktory inaczej liczylby martwego wojownika.
    ///
    /// INVARIANT (smierc deployed warriora): RegisterInjured (raz) + RemoveOneSilently (raz);
    /// NIGDY FreePopulation, NIGDY podwojne liczenie. clamp >= 0.
    /// </summary>
    public void RemoveOneSilently()
    {
        if (assignedWorkers <= 0) return;
        assignedWorkers--;
        OnSlotsChanged?.Invoke();
    }

    /// <summary>
    /// Zwolnij wszystkich naraz (rozbiórka budynku): zwraca całą zajętą populację do puli wolnej
    /// oraz czyści liczniki ról. Po tym assignedWorkers == 0.
    /// </summary>
    public void ReleaseAll()
    {
        if (assignedWorkers <= 0) return;

        int count = assignedWorkers;
        PopulationManager.Instance.FreePopulation(count);
        for (int i = 0; i < count; i++)
            PopulationManager.Instance.RegisterUnassigned(role);

        assignedWorkers = 0;
        activeWorkers = 0;

        // Garnizon: rozbiorka Koszar -> zdejmij wszystkich wojownikow tych Koszar.
        if (role == WorkerRole.Warrior)
        {
            Warrior[] allW = UnityEngine.Object.FindObjectsByType<Warrior>(FindObjectsSortMode.None);
            for (int i = 0; i < allW.Length; i++)
                if (allW[i] != null && allW[i].SourceKoszary == this) allW[i].Dematerialize();
        }

        OnSlotsChanged?.Invoke();
    }

    // === Garnizon (Phase: widoczni wojownicy przy Koszarach poza najazdem) ===
    // Zrekrutowany wojownik = FIZYCZNY Warrior (skorka wojownika) stojacy przy Koszarach. Sterowalny flaga
    // (RallyController), atakuje sam podczas raidu (WarriorAI). NIE znika po raidzie (RaidEvent deploy/return
    // sa teraz no-op). Spawn/despawn tutaj, bo WorkerSlots dziala zawsze (niezaleznie od SettlerRegistry).

    /// <summary>Wystaw jednego wojownika garnizonu przy Koszarach (skorka wojownika, WarriorAI, staty wg poziomu).</summary>
    private void SpawnGarrisonWarrior()
    {
        if (role != WorkerRole.Warrior) return;

        Building koszary = Building;
        Vector2Int home = koszary != null ? koszary.GetEntranceCell() : new Vector2Int(0, 0);
        Vector2Int cell = FindFreeCellNear(home);

        Warrior w = UnitSpawner.Spawn<Warrior>(cell.x, cell.y);
        if (w == null) return;   // komorka zajeta/poza mapa — spawner ostrzega

        w.SetSourceKoszary(this);   // back-ref (reconciliation przy smierci + flaga)
        w.SetHomeCell(home);        // garnizon: punkt stania = wejscie Koszar
        w.RecomputeStats();         // HP/dmg wg poziomu tych Koszar

        WarriorAI ai = w.GetComponent<WarriorAI>();
        if (ai == null) ai = w.gameObject.AddComponent<WarriorAI>();
        // null citadel: poza walka wojownik stoi przy Koszarach (homeCell) lub na fladze; duzy agro dla raidu.
        ai.Configure(null, 50f, 0.5f);
    }

    /// <summary>Zdejmij jednego wojownika tych Koszar (czysty Destroy, bez matematyki populacji).</summary>
    private void DespawnGarrisonWarrior()
    {
        Warrior[] all = UnityEngine.Object.FindObjectsByType<Warrior>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].SourceKoszary == this)
            {
                all[i].Dematerialize();
                return;
            }
        }
    }

    /// <summary>Najblizsza wolna komorka wokol anchora (spirala) — wolna od budynkow i innych jednostek.</summary>
    private Vector2Int FindFreeCellNear(Vector2Int anchor)
    {
        var grid = GridManager.Instance;
        if (grid == null) return anchor;

        for (int r = 0; r <= 8; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                    int x = anchor.x + dx, y = anchor.y + dy;
                    if (grid.IsCellOccupied(x, y)) continue;
                    if (grid.IsCellOccupiedByUnit(new Vector2Int(x, y))) continue;
                    return new Vector2Int(x, y);
                }
        return anchor;
    }
}
