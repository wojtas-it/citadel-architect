using UnityEngine;

/// <summary>
/// Cywil — szary, nizsze HP/damage niz Wojownik (UNIT-01; staty placeholder — Phase 13).
///
/// Phase 4.2: fizyczny osadnik. Ma Dom (Home, 04.2-05), miejsce pracy (Workplace) i stan (State).
/// Rejestruje sie w SettlerRegistry (OnEnable/OnDisable) — Registry kieruje go dom&lt;-&gt;praca i reconciluje
/// liczbe fizycznych cywili z licznikami PopulationManager. Ruch dziedziczy z Unit (GoTo/ReturnHome).
///
/// Phase 6 (06-01): reakcja na Najazd. CivilianRaidController steruje cala warstwa (kiedy hide/defend);
/// tutaj zyja TYLKO atomowe operacje na pojedynczym cywilu (interfejs ktory 04.2 zostawilo dla Phase 6):
///  - HideFromRaid()/EndHide() — schowaj sie do Domu / wroc do pracy (reuzywa 04.2 ReturnHome + intencje),
///  - MakeDefender()/EndDefend() — stan sie obronca (dolacz CivilianDefenderAI, BEZ flagi rally) / przestan,
///  - niskie staty bojowe DEF-07 (stale, placeholder; balans Phase 13).
/// Phase 6 NIE dotyka arytmetyki populacji — smierc cywila idzie wylacznie sciezka Unit.Die()->OnUnitDied (4.1).
/// </summary>
public class Civilian : Unit
{
    public override Color UnitColor => Color.gray;
    public override string TypeName => "Cywil";

    // === Phase 4.2 stan osadnika ===
    public enum SettlerState { Free, AtHome, GoingToWork, Working, ReturningHome, Homeless, Hiding, Defending }

    /// <summary>Staly dom (04.2-05). null =&gt; bezdomny (Homeless@fallback).</summary>
    public Building Home { get; set; }

    /// <summary>Miejsce pracy (WorkerSlots) gdy przypisany. null =&gt; wolny.</summary>
    public WorkerSlots Workplace { get; set; }

    /// <summary>Logiczny stan osadnika (wizualizacja/ruch; nie rusza licznikow).</summary>
    public SettlerState State { get; set; } = SettlerState.Free;

    /// <summary>Bezdomny — tylko flaga (OPEN-02: brak konsekwencji w 4.2).</summary>
    public bool IsHomeless => Home == null;

    /// <summary>
    /// Phase 4.2 (enter-buildings) — true gdy osadnik "wszedl do budynku" (Dom / praca / Koszary):
    /// jego sprite jest UKRYTY (SetVisible(false)) a ruch zatrzymany. Osadnik POZOSTAJE zarejestrowany
    /// w SettlerRegistry i policzony — NIE robimy SetActive(false)/Destroy (to odpalliloby OnDisable ->
    /// UnregisterSettler -> Reconcile respawn). To czysto wizualne "zniknal do srodka"; LeaveBuilding wraca.
    /// </summary>
    public bool InsideBuilding { get; private set; }

    /// <summary>
    /// "Wejdz do budynku" — schowaj sprite, zatrzymaj ruch, ustaw flage. Idempotentne. Osadnik zostaje na
    /// swojej komorce (occupancy nietkniete) i nadal jest liczony; znika tylko wizualnie ("jest w srodku").
    /// </summary>
    public void EnterBuilding()
    {
        if (InsideBuilding) return;
        InsideBuilding = true;
        StopMovement();
        SetVisible(false);
    }

    /// <summary>
    /// "Wyjdz z budynku" — pokaz sprite i przestaw na komorke wyjscia (gdy wolna). Idempotentne. Po tym
    /// osadnik znow widoczny na gridzie i moze chodzic. Wolane przy odpieciu pracownika / wyrwaniu z Domu
    /// oraz (defensywnie) gdy raid wyciaga schowanego osadnika na obrone.
    /// </summary>
    public void LeaveBuilding(Vector2Int outCell)
    {
        if (!InsideBuilding)
        {
            SetVisible(true);   // defensywnie — gdyby sprite byl ukryty bez flagi
            return;
        }
        InsideBuilding = false;
        SetVisible(true);
        WarpToCell(outCell);
    }

    // === Phase 6 (06-01) — staty cywila-obroncy (DEF-07, placeholder; balans Phase 13 / BAL-01) ===
    // OPEN-1/OPEN-5: cywil ma STALE niskie staty bojowe (nie ma trybu "cywilnego HP" podmienianego przy
    // wyjsciu na obrone) — prosciej i poprawnie (cywil i tak ginie tak samo). Wojownik 50/10 bez zmian.
    [Header("Cywil-obrońca (Phase 6 / DEF-07 — placeholder, balans Phase 13)")]
    [Tooltip("HP cywila (niższe niż wojownik). Tunable w Inspectorze.")]
    [SerializeField] private int civilianHP = 20;

    [Tooltip("Obrażenia cywila (niższe niż wojownik).")]
    [SerializeField] private int civilianDamage = 3;

    [Tooltip("Sekundy między atakami cywila-obrońcy.")]
    [SerializeField] private float civilianAttackInterval = 1.2f;

    // Komorka, na ktora cywil-obronca wraca po raidzie (stanowisko pracy / pozycja w momencie mobilizacji).
    private Vector2Int? defendOrigin;

    // Runtime AI dolaczane na czas obrony (BEZ flagi rally — Phase 6 D-01). null => nie broni.
    private CivilianDefenderAI defenderAI;

    /// <summary>Phase 6 — true gdy cywil aktualnie broni (ma dolaczone CivilianDefenderAI).</summary>
    public bool IsDefending => defenderAI != null;

    protected override void Awake()
    {
        base.Awake();
        // DEF-07: stale niskie staty bojowe (placeholder). Sterowane SerializeField, balans Phase 13.
        maxHP = civilianHP;
        currentHP = civilianHP;
        damage = civilianDamage;
        attackInterval = civilianAttackInterval;
    }

    // Phase 4.2: dorejestruj sie w SettlerRegistry obok bazowej rejestracji (UnitRegistry/grid). base MUSI byc wolane.
    protected override void OnEnable()
    {
        base.OnEnable();
        SettlerRegistry.Instance?.RegisterSettler(this);
    }

    protected override void OnDisable()
    {
        SettlerRegistry.Instance?.UnregisterSettler(this);
        base.OnDisable();
    }

    // === Phase 4.2 (04.2-03) — reakcja na dojscie wg intencji ===
    protected override void OnArrived(MoveIntent intent)
    {
        switch (intent)
        {
            case MoveIntent.GoingToWork:
            case MoveIntent.Defending:
                // GoingToWork: powrot do pracy (04.2 swit / po raidzie z hide / rekrutacja Koszar).
                // Defending (Phase 6): cywil-obronca wrocil na swoje stanowisko po raidzie -> reaktywuj slot.
                // Produkcja liczy pracownika OD DOJSCIA (D-05): aktywuj slot dopiero teraz.
                if (Workplace != null)
                {
                    Workplace.ActivateOne();
                    State = SettlerState.Working;

                    // enter-buildings: pracownik DOSZEDL do budynku -> wchodzi do srodka (znika wizualnie).
                    // Po raidzie obronca (Defending) wraca na stanowisko widoczny przez chwile — i tak
                    // i tak chowamy go (jest "w pracy"). Slot juz aktywny (ActivateOne wyzej).
                    EnterBuilding();
                }
                else
                {
                    // Wolny obronca/pracownik bez slotu -> wolny przy obecnej komorce (widoczny).
                    State = (Home == null) ? SettlerState.Homeless : SettlerState.Free;
                }
                break;

            case MoveIntent.ReturningHome:
            case MoveIntent.Hiding:
                // ReturningHome (noc/04.2) oraz Hiding (Phase 6 — schowanie do Domu) konczą sie przy Domu.
                // Bez pracy -> Free. Z praca (zapamietana — WORKFLOW-04 / raid) -> AtHome (wroci o swicie /
                // po raidzie). Bezdomny -> Homeless. Hiding zapamietuje stan przez SettlerState ustawiany przez
                // CivilianRaidController; tutaj raportujemy dojscie do Domu.
                if (Home == null)
                {
                    State = SettlerState.Homeless;   // bezdomny stoi przy fallbacku — widoczny (nie ma gdzie wejsc)
                }
                else if (intent == MoveIntent.Hiding)
                {
                    State = SettlerState.Hiding;     // Phase 6 — schowany przed najazdem; pozostaje widoczny przy Domu
                }
                else
                {
                    State = (Workplace == null) ? SettlerState.Free : SettlerState.AtHome;
                    // enter-buildings: osadnik z Domem doszedl do Domu w normalnej rutynie (noc/po przydziale
                    // mieszkania) -> wchodzi do srodka (znika wizualnie, "zakwaterowany"). Tylko ReturningHome
                    // (NIE Hiding — schowany przed raidem ma byc widoczny / gotowy do obrony).
                    EnterBuilding();
                }
                break;

            default:
                break;
        }
    }

    // 04.2-05: idz do komorki przy Domu; bezdomny -> homelessFallbackCell (z SettlerRegistry).
    public override void ReturnHome()
    {
        if (Home != null)
        {
            GoTo(Home.GetHomeStandCell(), rememberOrigin: false, MoveIntent.ReturningHome);
            return;
        }

        // Bezdomny: cel = konfigurowalny fallback (srodek mapy / Cytadela). Brak Registry -> origin (base).
        if (SettlerRegistry.Instance != null)
            GoTo(SettlerRegistry.Instance.HomelessFallbackCell, rememberOrigin: false, MoveIntent.ReturningHome);
        else
            base.ReturnHome();
    }

    // === Phase 6 (06-01) — HIDE: schowaj sie do Domu (DEF-04). Interfejs zostawiony przez 04.2-RESEARCH §4.4 ===

    /// <summary>
    /// Schowaj sie przed najazdem: idz do Domu (=04.2 ruch praca-&gt;dom) z intencja Hiding.
    /// Zwalnia slot pracy (jesli pracowal) — produkcja i tak pauzuje globalnie na czas raidu, ale slot
    /// musi wrocic do "nieaktywny" by ActivateOne po raidzie poprawnie go wlaczyl. State=Hiding ustawiamy
    /// od razu (zanim dojdzie) by CivilianRaidController.DEF-06 mogl natychmiast przerwac hide-&gt;defend.
    /// Reuzywa 04.2 cel "komorka przy Domu" (jak ReturnHome), ale z intencja Hiding (OnArrived -&gt; Hiding,
    /// nie AtHome — semantyka "schowany przed najazdem", nie "poszedl spac").
    /// </summary>
    public void HideFromRaid()
    {
        // Uwaga: slotu NIE deaktywujemy. Produkcja i tak stoi globalnie przez caly raid
        // (ProductionBuilding guard IsActive<RaidEvent>()), a po raidzie slot pozostaje aktywny ->
        // produkcja wznawia od razu. activeWorkers nie ma byc ruszany tutaj (mniej stanu, zero desync).
        State = SettlerState.Hiding;

        // enter-buildings: jesli osadnik byl "w srodku" (pracowal/zakwaterowany), pokaz go z powrotem,
        // by fizycznie poszedl sie schowac. Wyjscie na komorke przy Domu (lub biezacej, gdy bezdomny).
        if (InsideBuilding)
            LeaveBuilding(new Vector2Int(gridX, gridY));

        // Pojedyncze polecenie ruchu (jeden re-path) do tej samej komorki co ReturnHome, intencja Hiding.
        if (Home != null)
            GoTo(Home.GetHomeStandCell(), rememberOrigin: false, MoveIntent.Hiding);
        else if (SettlerRegistry.Instance != null)
            GoTo(SettlerRegistry.Instance.HomelessFallbackCell, rememberOrigin: false, MoveIntent.Hiding);
    }

    /// <summary>
    /// Koniec chowania (raid zakonczony): wroc do pracy (jesli ma Workplace) lub zostan wolny przy Domu.
    /// Reuzywa 04.2 ruch dom-&gt;praca (intencja GoingToWork aktywuje slot po dojsciu).
    ///
    /// Phase 11 (WORKFLOW-05 dual, T3): jesli raid skonczyl sie W NOCY, NIE wracamy do pracy —
    /// cywil zostaje w Domu spac (produkcja i tak stoi w nocy, ProductionBuilding.IsNight). O switcie
    /// SettlerRegistry dawn-routine odeslie go normalnie do pracy. Galaz IsNight rozstrzyga "sen vs praca".
    /// </summary>
    public void EndHide()
    {
        // T3: koniec raidu w nocy -> cywil spi w Domu (jest tam juz po hide); rano dawn-routine -> praca.
        if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight)
        {
            // Workplace zachowany (WORKFLOW-04) -> AtHome (wroci do pracy o switcie); bezdomny -> Homeless;
            // wolny -> Free. Brak ruchu: cywil juz stoi przy Domu po hide.
            State = (Home == null) ? SettlerState.Homeless
                                   : (Workplace == null ? SettlerState.Free : SettlerState.AtHome);
            // enter-buildings: zakwaterowany cywil "spi w Domu" -> znika do srodka (jest juz przy Domu po hide).
            if (Home != null) EnterBuilding();
            return;
        }

        Vector2Int? work = WorkStandCell();
        if (Workplace != null && work.HasValue)
        {
            State = SettlerState.GoingToWork;
            GoTo(work.Value, rememberOrigin: false, MoveIntent.GoingToWork);
        }
        else
        {
            // Wolny cywil — zostaje przy Domu (juz tam jest po hide). Tylko zaktualizuj stan.
            State = (Home == null) ? SettlerState.Homeless : SettlerState.Free;
        }
    }

    /// <summary>
    /// Phase 6 — komorka stania przy stanowisku pracy. WorkerSlots zyje na tym samym GameObjekcie co
    /// Building (budynek produkcyjny), wiec bierzemy stand-cell z Building (04.2 geometria). Brak Building
    /// =&gt; null (cywil potraktowany jak wolny). Centralizuje "dokad wrocic do pracy" dla EndHide/EndDefend.
    /// </summary>
    private Vector2Int? WorkStandCell()
    {
        if (Workplace == null) return null;
        var b = Workplace.GetComponent<Building>();
        return b != null ? (Vector2Int?)b.GetHomeStandCell() : null;
    }

    // === Phase 6 (06-01) — DEFEND: stan sie obronca (DEF-05/DEF-07, D-01 ta sama AI BEZ flagi rally) ===

    /// <summary>
    /// Mobilizuj tego cywila do obrony: zapamietaj stanowisko powrotu, zwolnij slot pracy i dolacz
    /// CivilianDefenderAI (mirror WarriorAI DefaultDefend — najblizszy wrog / Citadel ring, BEZ rally).
    /// Cywil ma juz niskie staty bojowe (Awake) — nie podmieniamy HP. Idempotentne (drugi call no-op).
    /// </summary>
    public void MakeDefender()
    {
        if (defenderAI != null) return;   // juz broni

        // enter-buildings: obronca MUSI byc widoczny i fizycznie na polu walki. Jesli byl "w srodku"
        // (pracowal/zakwaterowany) pokaz go z powrotem na biezacej komorce zanim dolaczymy AI.
        if (InsideBuilding)
            LeaveBuilding(new Vector2Int(gridX, gridY));

        // Origin powrotu: stanowisko pracy jesli ma, inaczej biezaca komorka (wroci tam / do Domu po raidzie).
        defendOrigin = new Vector2Int(gridX, gridY);

        // Slotu NIE deaktywujemy (produkcja stoi globalnie na czas raidu; po raidzie slot wciaz aktywny).
        State = SettlerState.Defending;

        // D-01: ta sama logika obrony co wojownik (najblizszy wrog / anchor), ale BEZ flagi rally
        // (CivilianDefenderAI nie czyta zadnego RallyController). WarriorAI wymaga komponentu Warrior
        // ([RequireComponent(typeof(Warrior))]) wiec nie da sie go dolaczyc do cywila -> osobny cienki AI.
        // CivilianDefenderAI sam lokalizuje Cytadele (anchor ringu) leniwie — nie potrzebuje przekazanej referencji.
        defenderAI = gameObject.AddComponent<CivilianDefenderAI>();
    }

    /// <summary>
    /// Koniec obrony (raid zakonczony): zdejmij AI i wroc na stanowisko pracy (defendOrigin) lub do Domu.
    /// Po dojsciu na stanowisko (intencja Defending->OnArrived) slot jest reaktywowany. Bezpieczne gdy
    /// nie bronil (no-op AI). Smierc cywila idzie sciezka 4.1 — ten cywil juz nie zyje, wiec EndDefend
    /// na nim sie nie wykona (CivilianRaidController null-checkuje liste).
    /// </summary>
    public void EndDefend()
    {
        if (defenderAI != null)
        {
            Destroy(defenderAI);
            defenderAI = null;
        }

        // Phase 11 (WORKFLOW-05 dual, T3): obronca jest FIZYCZNIE na polu walki. Jesli raid skonczyl sie
        // W NOCY -> idzie do DOMU spac (nie na stanowisko; produkcja stoi w nocy). O switcie dawn-routine
        // odeslie go do pracy normalnie. W dzien -> wraca na stanowisko (Phase 6 default). Galaz IsNight.
        bool isNight = DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight;

        if (!isNight && Workplace != null && defendOrigin.HasValue)
        {
            State = SettlerState.GoingToWork;
            // Wroc na zapamietane stanowisko; intencja Defending -> OnArrived reaktywuje slot.
            GoTo(defendOrigin.Value, rememberOrigin: false, MoveIntent.Defending);
        }
        else
        {
            // Noc (sen) LUB wolny obronca (bez pracy) -> wroc do Domu. ReturnHome (intencja ReturningHome)
            // -> OnArrived: z praca = AtHome (wroci o switcie), bez = Free, bezdomny = Homeless.
            ReturnHome();
            State = (Home == null) ? SettlerState.Homeless
                                   : (Workplace == null ? SettlerState.Free : SettlerState.AtHome);
        }

        defendOrigin = null;
    }
}
