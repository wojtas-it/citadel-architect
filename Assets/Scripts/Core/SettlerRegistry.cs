using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Phase 4.2 (D-01) — spina licznikowy model populacji (PopulationManager = source of truth)
/// z fizycznymi osadnikami (Civilian na gridzie = wizualizacja + ruch). Binding JEDNOKIERUNKOWY:
/// zmiana licznika -> reakcja fizyczna. Jedyny feedback fizyka->logika to aktywacja slotu po
/// dojsciu osadnika (WorkerSlots.ActivateOne, wolane z Civilian.OnArrived).
///
/// PopulationManager NIE jest dotykany w arytmetyce (chroni Phase 4 + Phase 5/05-02).
/// WorkerSlots.assignedWorkers NIE jest ruszany (05-02 na nim polega).
///
/// 04.2-03: assign/unassign flow (kieruje cywila dom->praca, aktywacja po dojsciu).
/// 04.2-05: spawn cywila per dom + debounced reconcile (OnPopulationChanged) + Homeless fallback.
/// 04.2-06: night/dawn routine (DayNightCycle.OnPhaseChanged) + staggering (settlersPerFrame).
///
/// Gra dziala BEZ tego obiektu w scenie (WorkerSlots null-safe na Instance==null -> instant activate).
/// </summary>
public class SettlerRegistry : MonoBehaviour
{
    public static SettlerRegistry Instance { get; private set; }

    [Header("Homeless fallback (04.2-05)")]
    [Tooltip("Komórka, do której idzie/przy której stoi bezdomny osadnik (brak Domu). Default (-1,-1) = " +
             "automatycznie komórka przy Cytadeli (a gdy brak Cytadeli — środek mapy). " +
             "Wpisz konkretną komórkę w Inspectorze, by wymusić własny punkt zborny.")]
    [SerializeField] private Vector2Int homelessFallbackCell = new Vector2Int(-1, -1);

    [Header("Homeless morale (04.2-homeless-rehome-morale)")]
    [Tooltip("Kara morale za KAŻDEGO bezdomnego osadnika naliczana o zmierzchu (początek Nocy). " +
             "Daje graczowi powód, by budować Domy przed nocą. Tunable.")]
    [SerializeField] private float homelessMoralePenalty = 2f;

    [Header("Perf (04.2-06 staggering)")]
    [Tooltip("Ile osadników ruszamy z miejsca na klatkę przy zmianie fazy noc/dzień (RISK-05). ~5-8.")]
    [SerializeField] private int settlersPerFrame = 6;

    [Header("Debug")]
    [Tooltip("Włącza logi reconcile/assign/routine.")]
    [SerializeField] private bool verboseLog = false;

    // Lista zywych fizycznych osadnikow (cywili). Rejestruja sie sami w Civilian.OnEnable/OnDisable.
    readonly List<Civilian> settlers = new List<Civilian>();

    public IReadOnlyList<Civilian> Settlers => settlers;
    public int SettlersPerFrame => Mathf.Max(1, settlersPerFrame);

    // Debounce reconcile: OnPopulationChanged moze paskac wielokrotnie w jednej klatce (Use/Free/Register
    // wolaja go kazdy). Ustawiamy flage i robimy reconcile RAZ w nastepnym LateUpdate (RISK-01).
    bool reconcilePending = false;

    // Staggering (04.2-06, RISK-05): kolejka ruchow noc/swit przetwarzana N/klatke w Update,
    // by nie wolac wszystkich GoTo/ReturnHome w jednej klatce (Pathfinder O(n^2) spike).
    readonly Queue<Civilian> movementQueue = new Queue<Civilian>();
    bool queueIsDawn = false;   // intencja partii w kolejce: true=swit(do pracy), false=noc(do domu)

    /// <summary>Cel docelowej liczby fizycznych cywili = wolni + zajeci (ranni NIE maja ciala — leza w szpitalu).</summary>
    int TargetSettlerCount
    {
        get
        {
            var pm = PopulationManager.Instance;
            if (pm == null) return 0;
            // currentPopulation (wolni) + Workers (przypisani do PRODUKCJI). WOJOWNICY wykluczeni: maja teraz
            // wlasne fizyczne ciala (garnizon Warrior z WorkerSlots), nie cywili — inaczej liczylibysmy ich
            // dwa razy. injured wykluczeni: ich cialo znika przy smierci, wraca po ReturnHealed.
            return Mathf.Max(0, pm.currentPopulation + pm.Workers);
        }
    }

    /// <summary>
    /// Komorka fallback dla bezdomnych. Kolejnosc:
    ///   1. jawna wartosc z Inspectora (gdy ustawiona, x>=0 && y>=0) — override gracza,
    ///   2. komorka przy Cytadeli (bezdomni zbieraja sie POD Cytadela na starcie),
    ///   3. srodek mapy (gdy brak Cytadeli / brak gridu).
    /// </summary>
    public Vector2Int HomelessFallbackCell
    {
        get
        {
            if (homelessFallbackCell.x >= 0 && homelessFallbackCell.y >= 0)
                return homelessFallbackCell;

            Vector2Int? citadel = CitadelAnchorCell();
            if (citadel.HasValue)
                return citadel.Value;

            var grid = GridManager.Instance;
            if (grid != null)
                return new Vector2Int(grid.GetGridWidth() / 2, grid.GetGridHeight() / 2);
            return new Vector2Int(0, 0);
        }
    }

    /// <summary>
    /// Komorka przy Cytadeli (punkt zborny bezdomnych). Szuka budynku o buildingName=="Cytadela"
    /// i zwraca jego komorke "wejscia" (GetEntranceCell — najblizsza wolna wokol footprintu). Gdy brak
    /// Cytadeli -> null (HomelessFallbackCell wtedy cofa sie do srodka mapy). Czysto read-only.
    /// </summary>
    Vector2Int? CitadelAnchorCell()
    {
        Building[] all = FindObjectsByType<Building>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            var b = all[i];
            if (b != null && b.buildingName == "Cytadela")
                return b.GetEntranceCell();
        }
        return null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    bool subscribed = false;
    bool gridSubscribed = false;

    void OnEnable()
    {
        EnsureSubscribed();   // może nie złapać, jeśli managery jeszcze nie mają Awake (Instance==null) — Start dobija
        EnsureGridSubscribed();
    }

    void Start()
    {
        // FIX: OnEnable może polecieć ZANIM PopulationManager/DayNightCycle dostaną Awake (niezdeterminowana
        // kolejność singletonów sceny) → wtedy subskrypcja w OnEnable się nie udaje i cywile nigdy nie spawnują.
        // Start() leci PO wszystkich Awake, więc tu subskrypcja zawsze łapie. Dodatkowo robimy PIERWSZY reconcile,
        // żeby osadnicy istniejący już przy starcie (Cytadela/Domy postawione) dostali fizyczne ciała.
        EnsureSubscribed();
        EnsureGridSubscribed();
        Reconcile();
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        if (PopulationManager.Instance == null) return;   // spróbujemy ponownie w Start()
        PopulationManager.Instance.OnPopulationChanged += HandlePopulationChanged;
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
        subscribed = true;
    }

    /// <summary>
    /// Subskrypcja STATYCZNEGO GridManager.OnGridChanged (fired przy KAZDYM postawieniu/usunieciu budynku).
    /// Trigger auto-zakwaterowania (RehomeHomeless) BEZ dotykania BuildingSystem. Niezalezna od managerow
    /// instancyjnych (event statyczny) — dlatego osobna flaga, nie blokowana przez PopulationManager==null.
    /// </summary>
    void EnsureGridSubscribed()
    {
        if (gridSubscribed) return;
        GridManager.OnGridChanged += HandleGridChanged;
        gridSubscribed = true;
    }

    void OnDisable()
    {
        if (subscribed)
        {
            if (PopulationManager.Instance != null)
                PopulationManager.Instance.OnPopulationChanged -= HandlePopulationChanged;
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.OnPhaseChanged -= HandlePhaseChanged;
            subscribed = false;
        }

        if (gridSubscribed)
        {
            GridManager.OnGridChanged -= HandleGridChanged;   // symetryczne -= (Pitfall 4: brak wycieku)
            gridSubscribed = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        ProcessMovementQueue();
    }

    void LateUpdate()
    {
        if (reconcilePending)
        {
            reconcilePending = false;
            Reconcile();
        }
    }

    // === Rejestr osadnikow (cywil sam sie (de)rejestruje) ===
    public void RegisterSettler(Civilian c)
    {
        if (c != null && !settlers.Contains(c)) settlers.Add(c);
    }

    public void UnregisterSettler(Civilian c)
    {
        if (c == null) return;
        // Zwolnij slot mieszkalny zmarlego/odchodzacego (jego cialo przestaje istniec).
        if (c.Home != null) c.Home.ReleaseHousing();
        settlers.Remove(c);
    }

    // === Night/dawn routine (04.2-06, absorpcja Phase 11 WORKFLOW-01/03/05) ===

    /// <summary>
    /// Zmiana fazy: NOC -> wszyscy cywile (pracujacy/wolni) wracaja do domu (kolejka, staggered).
    /// DZIEN(swit) -> kazdy z Workplace wraca do pracy (kolejka). Workplace/assignedWorkers NIE czyszczone
    /// (WORKFLOW-04 persistencja). Produkcja i tak stoi w nocy (ProductionBuilding.IsNight) + activeWorkers
    /// wynika z dojscia rano (ActivateOne w OnArrived). Tu nie ruszamy licznikow.
    /// </summary>
    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        movementQueue.Clear();   // przerwij niedokonczona partie z poprzedniej fazy

        // Phase 11 (WORKFLOW-05 wyjatek + rekoncyliacja stanow, T2/T4): DOPOKI TRWA RAID, rutyna noc/swit
        // NIE rusza cywili w ogole. Stan raidowy (Hiding/Defending z Phase 6) ma bezwzgledny priorytet nad
        // rutyna dnia (drabina 11-RESEARCH 5.1: hide/defend > night/sleep > work). Bez tego:
        //  - swit-w-raidzie wyciagalby schowanych/broniacych do pracy (T2),
        //  - zmierzch-w-raidzie odsylalby BRONIACYCH do domu (ReturnHome) zdejmujac ich z pola walki.
        // Powrot do wlasciwego stanu (praca w dzien / sen w nocy) nastapi po raidzie przez
        // CivilianRaidController.OnRaidEnd (galaz IsNight). To pojedynczy, spojny punkt rozstrzygania
        // "raid przebija rutyne dnia" dla cywili (R-2: koniec podwojnego sterowania jednostka).
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>())
        {
            if (verboseLog) Debug.Log("SettlerRegistry: zmiana fazy w trakcie RAIDU -> pomijam rutynę (raid przebija noc/świt).");
            return;
        }

        if (phase == DayNightCycle.Phase.Night)
        {
            queueIsDawn = false;
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c == null) continue;
                if (c.State == Civilian.SettlerState.Hiding) continue;   // Phase 6 hide ma priorytet (raid-niezalezny guard)
                movementQueue.Enqueue(c);
            }
            if (verboseLog) Debug.Log($"SettlerRegistry: NOC -> {movementQueue.Count} cywili wraca do domu (staggered).");

            ApplyHomelessNightMoralePenalty();
        }
        else // Day (swit)
        {
            queueIsDawn = true;
            for (int i = 0; i < settlers.Count; i++)
            {
                var c = settlers[i];
                if (c == null) continue;
                if (c.Workplace != null) movementQueue.Enqueue(c);
            }
            if (verboseLog) Debug.Log($"SettlerRegistry: ŚWIT -> {movementQueue.Count} cywili wraca do pracy (staggered).");
        }
    }

    /// <summary>
    /// Kara morale o zmierzchu za bezdomnych (04.2-homeless-rehome-morale). Za KAZDEGO osadnika bez Domu
    /// (Home==null) odejmij homelessMoralePenalty. Daje graczowi powod, by stawiac Domy przed noca.
    /// Wolane tylko z galezi Night HandlePhaseChanged — a ta NIE wykonuje sie w trakcie raidu (raid guard
    /// wczesniej w metodzie returnuje), wiec kara nie nalicza sie podczas najazdu. Null-safe na PM/penalty.
    /// </summary>
    void ApplyHomelessNightMoralePenalty()
    {
        if (homelessMoralePenalty <= 0f) return;

        var pm = PopulationManager.Instance;
        if (pm == null) return;

        int homeless = 0;
        for (int i = 0; i < settlers.Count; i++)
        {
            var c = settlers[i];
            if (c != null && c.Home == null) homeless++;
        }
        if (homeless <= 0) return;

        float delta = -homelessMoralePenalty * homeless;
        pm.ChangeMorale(delta);
        Debug.Log($"Noc: {homeless} bezdomnych — morale {delta:F0}.");
    }

    /// <summary>
    /// Czy aktualnie trwa Najazd. Te sama semantyke ma guard w HandlePhaseChanged (rutyna noc/swit nie rusza
    /// cywili w trakcie raidu). Wyodrebnione, by domknac wyscig: raid moze stac sie aktywny PO enqueue partii
    /// nocnej, ale PRZED jej wydrenowaniem w ProcessMovementQueue - wtedy re-check tu pomija odeslanie do snu.
    /// </summary>
    bool RaidActive() => GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();

    /// <summary>Przetwarzaj kolejke ruchow do SettlersPerFrame/klatke (RISK-05 staggering).</summary>
    void ProcessMovementQueue()
    {
        if (movementQueue.Count == 0) return;

        int budget = SettlersPerFrame;
        while (budget-- > 0 && movementQueue.Count > 0)
        {
            var c = movementQueue.Dequeue();
            if (c == null) continue;

            if (queueIsDawn)
            {
                if (c.Workplace != null)
                {
                    // enter-buildings: o switcie pracownik wraca do pracy. Jesli byl schowany w Domu (noc),
                    // pokaz go zanim ruszy. Gdy juz stoi przy wejsciu pracy, GoTo odpali OnArrived od razu
                    // (ActivateOne + EnterBuilding) — znika z powrotem do srodka.
                    if (c.InsideBuilding)
                        c.LeaveBuilding(new Vector2Int(c.gridX, c.gridY));

                    c.State = Civilian.SettlerState.GoingToWork;
                    c.GoTo(c.Workplace.EntranceCell, rememberOrigin: true, MoveIntent.GoingToWork);
                }
            }
            else
            {
                // Wyscig (re-check): raid mogl stac sie aktywny PO enqueue partii nocnej, ale PRZED dotarciem
                // tego wpisu do drenazu. HandlePhaseChanged guard nie zadziala na juz-zakolejkowanych - wiec tu,
                // tuz przed wydaniem rozkazu snu, ponownie sprawdzamy RaidActive() i POMIJAMY odeslanie do Domu
                // (nie sciagamy broniacych/cywili z pola walki w srodku raidu). Wpis i tak zostal zdjety z kolejki
                // (Dequeue wyzej) - brak ryzyka petli; jego stan rozstrzygnie po raidzie CivilianRaidController.OnRaidEnd.
                if (RaidActive())
                {
                    if (verboseLog) Debug.Log("SettlerRegistry: RAID stał się aktywny w trakcie drenażu kolejki nocnej -> pomijam odesłanie do snu.");
                    continue;
                }

                // enter-buildings: o zmierzchu kazdy wraca do Domu. Schowanego pracownika (w budynku pracy)
                // najpierw pokaz przy biezacej komorce, by fizycznie poszedl do Domu (gdzie znow wejdzie do srodka).
                if (c.InsideBuilding)
                    c.LeaveBuilding(new Vector2Int(c.gridX, c.gridY));

                c.State = Civilian.SettlerState.ReturningHome;
                c.ReturnHome();
            }
        }
    }

    // === Reconcile licznik -> liczba cial (debounced, 04.2-05) ===

    void HandlePopulationChanged()
    {
        reconcilePending = true;   // zbierz wiele eventow w jednej klatce w 1 reconcile
    }

    // === Auto-zakwaterowanie (04.2-homeless-rehome-morale) ===

    /// <summary>
    /// Zmiana gridu (postawiono/usunieto budynek). Gdy pojawi sie wolny slot mieszkalny (nowy Dom),
    /// bezdomni od razu go zajmuja i ida do tego Domu — gracz nie musi nic wiecej robic. Tani no-op gdy
    /// nie ma bezdomnych albo wolnych slotow.
    /// </summary>
    void HandleGridChanged()
    {
        RehomeHomeless();
    }

    /// <summary>
    /// Dla kazdego bezdomnego (Home==null) sprobuj zajac wolny slot mieszkalny i wyslij go do Domu.
    /// Pomija osadnikow ktorych nie wolno "wyrwac": w raidzie (Hiding/Defending), oraz aktualnie pracujacych
    /// / idacych do pracy (GoingToWork/Working) — choc pracujacy nie jest bezdomny (ma cialo, ale nie ma
    /// Domu? Bezdomny pracownik moze istniec: spawn bez Domu potem przypisany do pracy). Nie ruszamy
    /// pojemnosci (5/Dom) ani arytmetyki populacji ((N-2)*5 = osobny agent w BuildingSystem) — tylko
    /// claim slotu + ruch. Idempotentne (drugi przebieg bez wolnych slotow = no-op).
    /// </summary>
    void RehomeHomeless()
    {
        int rehomed = 0;
        for (int i = 0; i < settlers.Count; i++)
        {
            var c = settlers[i];
            if (c == null) continue;
            if (c.Home != null) continue;   // ma juz Dom — nie bezdomny

            // Raid: stan Hiding/Defending ma bezwzgledny priorytet (nie wyciagamy z pola walki / kryjowki).
            if (c.State == Civilian.SettlerState.Hiding || c.State == Civilian.SettlerState.Defending) continue;

            Building home = FindHomeWithFreeHousing();
            if (home == null) break;   // brak wolnych slotow w ogole -> konczymy ten przebieg

            if (!home.TryClaimHousing()) continue;   // wyscig: ktos zajal w miedzyczasie -> sprobuj nastepnego cywila

            c.Home = home;
            // Wyslij do nowego Domu. ReturnHome (intencja ReturningHome) celuje w komorke przy Domu;
            // OnArrived ustawi AtHome (z praca) lub Free (bez pracy). Pracujacych NIE wyrywamy z pracy —
            // dostaja Dom (slot), ale wracaja do niego dopiero o zmierzchu (rutyna nocy), nie teraz.
            if (c.State == Civilian.SettlerState.GoingToWork || c.State == Civilian.SettlerState.Working)
            {
                // ma teraz Dom; fizycznie zostaje przy pracy, wroci tam wieczorem (HandlePhaseChanged Night).
            }
            else
            {
                c.State = Civilian.SettlerState.ReturningHome;
                c.ReturnHome();
            }
            rehomed++;
        }

        if (rehomed > 0 && verboseLog)
            Debug.Log($"SettlerRegistry: auto-zakwaterowano {rehomed} bezdomnych (nowe wolne sloty mieszkalne).");
    }

    /// <summary>
    /// Dopasuj liczbe fizycznych cywili do TargetSettlerCount: spawnuj brakujacych (z przydzielonym domem
    /// lub Homeless), despawnuj nadmiarowych (np. po RemoveMaxPopulation). RISK-01: jednokierunkowo, raz/klatke.
    /// </summary>
    void Reconcile()
    {
        int target = TargetSettlerCount;

        int guard = 0;
        while (settlers.Count < target && guard++ < 256)
        {
            if (SpawnOneSettler() == null) break;   // brak komorki -> sproboje przy nastepnym evencie
        }

        guard = 0;
        while (settlers.Count > target && guard++ < 256)
        {
            Civilian victim = PickDespawnVictim();
            if (victim == null) break;
            settlers.Remove(victim);
            if (victim.Home != null) victim.Home.ReleaseHousing();
            Destroy(victim.gameObject);
        }

        // FIX (wczytywanie): po loadzie cywile spawnuja sie bez przypisanej pracy, mimo ze sloty maja
        // assignedWorkers (OnWorkerAssigned nie znalazl wtedy wolnego cywila). Domknij luke — wyslij wolnych
        // cywili do nieobsadzonych slotow PRODUKCJI, by wrocili na stanowiska zamiast stac na polu.
        FillWorkplaces();

        if (verboseLog) Debug.Log($"SettlerRegistry.Reconcile: cywili={settlers.Count} / cel={target}");
    }

    /// <summary>
    /// Dla kazdego produkcyjnego WorkerSlots z assignedWorkers > liczba cywili faktycznie tam przypisanych,
    /// wyslij wolnego cywila (GoingToWork). Idempotentne: gdy kazdy slot ma juz pracownika -> no-op. Glownie
    /// dla WCZYTANIA zapisu (osadnicy spawnuja sie PO przypisaniu slotow). Garnizon (Warrior) pomijany —
    /// wojownicy maja wlasne ciala. Tani guard: nic nie rob gdy brak wolnych cywili.
    /// </summary>
    void FillWorkplaces()
    {
        if (FindFreeSettler() == null) return;   // brak wolnych cywili do rozdysponowania

        var allSlots = FindObjectsByType<WorkerSlots>(FindObjectsSortMode.None);
        for (int s = 0; s < allSlots.Length; s++)
        {
            var ws = allSlots[s];
            if (ws == null || ws.role == WorkerRole.Warrior || ws.assignedWorkers <= 0) continue;

            int present = CountCiviliansAt(ws);
            for (int k = present; k < ws.assignedWorkers; k++)
            {
                var c = FindFreeSettler();
                if (c == null) return;   // skonczyli sie wolni cywile

                if (c.InsideBuilding) c.LeaveBuilding(new Vector2Int(c.gridX, c.gridY));
                c.Workplace = ws;
                c.State = Civilian.SettlerState.GoingToWork;
                c.GoTo(ws.EntranceCell, rememberOrigin: true, MoveIntent.GoingToWork);
            }
        }
    }

    int CountCiviliansAt(WorkerSlots ws)
    {
        int n = 0;
        for (int i = 0; i < settlers.Count; i++)
            if (settlers[i] != null && settlers[i].Workplace == ws) n++;
        return n;
    }

    /// <summary>Spawnuj 1 cywila: znajdz Dom z wolnym slotem (claim) -> komorka po spirali; brak -> Homeless@fallback.</summary>
    Civilian SpawnOneSettler()
    {
        Building home = FindHomeWithFreeHousing();
        Vector2Int anchor = home != null ? new Vector2Int(home.gridX, home.gridY) : HomelessFallbackCell;

        Vector2Int? cell = FindFreeSpawnCellSpiral(anchor);
        if (!cell.HasValue)
        {
            Debug.LogWarning("SettlerRegistry: brak wolnej komórki na spawn cywila (spirala wyczerpana).");
            return null;
        }

        Civilian c = UnitSpawner.Spawn<Civilian>(cell.Value.x, cell.Value.y);
        if (c == null) return null;   // spawner sam ostrzega (komorka zajeta budynkiem)

        // Cywil rejestruje sie sam w OnEnable (RegisterSettler). Teraz przypisz dom / homeless.
        if (home != null && home.TryClaimHousing())
        {
            c.Home = home;
            c.State = Civilian.SettlerState.AtHome;
        }
        else
        {
            c.Home = null;
            c.State = Civilian.SettlerState.Homeless;
        }

        if (verboseLog) Debug.Log($"SettlerRegistry: spawn cywila @ ({cell.Value.x},{cell.Value.y}) dom={(home != null ? home.name : "BRAK/Homeless")}");
        return c;
    }

    Civilian PickDespawnVictim()
    {
        // Preferuj bezdomnych, potem wolnych, na koncu kogokolwiek (unikaj pracujacych jesli sie da).
        Civilian fallback = null;
        for (int i = settlers.Count - 1; i >= 0; i--)
        {
            var c = settlers[i];
            if (c == null) { settlers.RemoveAt(i); continue; }
            if (c.State == Civilian.SettlerState.Homeless) return c;
            if (c.Workplace == null && fallback == null) fallback = c;
        }
        return fallback ?? (settlers.Count > 0 ? settlers[settlers.Count - 1] : null);
    }

    Building FindHomeWithFreeHousing()
    {
        Building[] all = FindObjectsByType<Building>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].HousingFree > 0)
                return all[i];
        }
        return null;
    }

    /// <summary>Najblizsza wolna komorka wokol anchora po rozszerzajacej sie ramce (spirala) — RISK-10.</summary>
    Vector2Int? FindFreeSpawnCellSpiral(Vector2Int anchor)
    {
        var grid = GridManager.Instance;
        if (grid == null) return null;

        const int maxRadius = 12;
        for (int r = 0; r <= maxRadius; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;   // tylko obwod ramki
                    int x = anchor.x + dx;
                    int y = anchor.y + dy;
                    var cell = new Vector2Int(x, y);
                    if (grid.IsCellOccupied(x, y)) continue;          // budynek / poza mapa
                    if (grid.IsCellOccupiedByUnit(cell)) continue;    // inna jednostka (RISK-10: nie nadpisuj)
                    return cell;
                }
            }
        }
        return null;
    }

    // === Assign/unassign flow (wolane przez WorkerSlots, 04.2-03) ===

    /// <summary>
    /// Pracownik/wojownik przypisany do budynku: wybierz wolnego FIZYCZNEGO cywila i wyslij go do budynku.
    /// Aktywacja slotu (ActivateOne) + wejscie do srodka (EnterBuilding) nastapi w Civilian.OnArrived(GoingToWork).
    ///
    /// enter-buildings (fix): obslugujemy TERAZ obie role:
    ///  - Worker  -> cywil idzie do budynku produkcyjnego, wchodzi do srodka, slot zaczyna produkowac,
    ///  - Warrior -> cywil idzie do Koszar i ZNIKA do srodka ("stal sie wojownikiem"). Licznik wojownikow to
    ///    Koszary.assignedWorkers (NIETKNIETY tutaj — AssignOne juz go zbumpowal; RaidEvent deploy nadal go
    ///    czyta). Fizyczny cywil zostaje zarejestrowany i policzony jako schowany (TargetSettlerCount =
    ///    currentPopulation + usedPopulation; ten cywil reprezentuje slot usedPopulation zajety przez AssignOne).
    /// </summary>
    public void OnWorkerAssigned(WorkerSlots ws)
    {
        if (ws == null) return;
        // Garnizon (nowy model): WOJOWNICY maja wlasne fizyczne ciala (Warrior, spawn w WorkerSlots),
        // wiec NIE wysylamy tu cywila do Koszar. Tylko produkcja (Worker) dostaje fizycznego cywila.
        if (ws.role == WorkerRole.Warrior) return;

        Civilian c = FindFreeSettler();
        if (c == null)
        {
            // Desync spawnu: licznik pozwolil, ale brak wolnego fizycznego cywila (reconcile leci w LateUpdate).
            // Slot NIE aktywuje sie — produkcja czeka na ActivateOne po dojsciu. Dla Koszar to bez znaczenia
            // (assignedWorkers juz zbumpowany przez AssignOne; brak cywila = po prostu brak wizualizacji ruchu).
            if (verboseLog) Debug.Log($"SettlerRegistry: brak wolnego cywila dla {ws.name} teraz (spawn/reconcile w toku?) — slot czeka.");
            return;
        }

        // enter-buildings: wybrany cywil moze byc schowany w Domu (AtHome, ukryty po zakwaterowaniu).
        // Wypusc go (pokaz sprite na biezacej komorce) zanim ruszy — inaczej "szedlby" niewidzialny.
        if (c.InsideBuilding)
            c.LeaveBuilding(new Vector2Int(c.gridX, c.gridY));

        c.Workplace = ws;
        c.State = Civilian.SettlerState.GoingToWork;
        c.GoTo(ws.EntranceCell, rememberOrigin: true, MoveIntent.GoingToWork);

        if (verboseLog) Debug.Log($"SettlerRegistry: {c.name} -> {(ws.role == WorkerRole.Warrior ? "Koszary" : "praca")} {ws.name} ({ws.EntranceCell})");
    }

    /// <summary>
    /// Pracownik odpiety: znajdz cywila przypisanego do tego budynku, WYPUSC go ze srodka (LeaveBuilding —
    /// znow widoczny przy wejsciu) i odeslij do domu. Slot deaktywuje sie natychmiast po stronie WorkerSlots
    /// (UnassignOne clampuje activeWorkers) — produkcja staje od razu. Obejmuje obie role (Worker/Warrior).
    /// NIE rusza assignedWorkers (to robi WorkerSlots).
    /// </summary>
    public void OnWorkerUnassigned(WorkerSlots ws)
    {
        if (ws == null) return;
        // Garnizon: wojownicy nie maja cywilnego ciala tutaj (despawn robi WorkerSlots). Tylko produkcja.
        if (ws.role == WorkerRole.Warrior) return;

        Civilian c = FindSettlerWorkingAt(ws);
        if (c == null)
        {
            if (verboseLog) Debug.Log($"SettlerRegistry: brak cywila przypisanego do {ws.name} (juz w drodze do domu?)");
            return;
        }

        c.Workplace = null;

        // enter-buildings: cywil byl "w srodku" (ukryty) — pokaz go z powrotem przy wejsciu, potem ide do domu.
        if (c.InsideBuilding)
            c.LeaveBuilding(ws.EntranceCell);

        c.State = Civilian.SettlerState.ReturningHome;
        c.ReturnHome();

        if (verboseLog) Debug.Log($"SettlerRegistry: {c.name} <- {ws.name}, wraca do domu");
    }

    // === Helpers wyboru cywila ===
    Civilian FindFreeSettler()
    {
        for (int i = 0; i < settlers.Count; i++)
        {
            var c = settlers[i];
            if (c == null) continue;
            if (c.Workplace != null) continue;
            if (c.State == Civilian.SettlerState.Free ||
                c.State == Civilian.SettlerState.AtHome ||
                c.State == Civilian.SettlerState.Homeless)
                return c;
        }
        return null;
    }

    Civilian FindSettlerWorkingAt(WorkerSlots ws)
    {
        for (int i = 0; i < settlers.Count; i++)
        {
            var c = settlers[i];
            if (c != null && c.Workplace == ws) return c;
        }
        return null;
    }
}
