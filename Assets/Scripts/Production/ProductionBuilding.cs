using UnityEngine;

public class ProductionBuilding : MonoBehaviour
{
    [Header("Production Settings")]
    [SerializeField] public string producedResource = "";
    [SerializeField] public int productionAmount = 1;
    [SerializeField] public float productionInterval = 5f;

    // Wejscie produkcji (Piekarnia: zboze -> chleb). Pusty inputResource = brak wejscia (zachowanie jak dotychczas).
    // BuildingSystem.PlaceBuilding NIE kopiuje tych pol (kopiuje tylko output), wiec rozwiazujemy je
    // leniwie z Building.buildingData w StartProduction(). Dzieki temu nie trzeba zmieniac BuildingSystem.
    [SerializeField] public string inputResource = "";
    [SerializeField] public int inputAmount = 0;

    private float productionTimer = 0f;
    private bool isProducing = false;

    // Throttle logu "brak surowca" zeby nie spamowac konsoli co frame.
    private float inputWarnTimer = 0f;
    private const float InputWarnInterval = 3f;

    public void StartProduction()
    {
        // Jesli BuildingData ma zdefiniowane wejscie a komponent jeszcze go nie ma (typowy przypadek:
        // ProductionBuilding dodany przez BuildingSystem, ktory kopiuje tylko output), pobierz je z Building.
        // Backward-compatible: budynki bez inputResource (Tartak, Pole Zboza...) zostaja z pustym wejsciem.
        if (string.IsNullOrEmpty(inputResource))
        {
            Building building = GetComponent<Building>();
            if (building != null && building.buildingData != null
                && !string.IsNullOrEmpty(building.buildingData.inputResource))
            {
                inputResource = building.buildingData.inputResource;
                inputAmount = building.buildingData.inputAmount;
            }
        }

        isProducing = true;
        productionTimer = 0f;
        Debug.Log($"{gameObject.name} rozpoczął produkcję {producedResource}");
    }

    void Update()
    {
        if (!isProducing) return;

        // Noc: cała produkcja stoi (WORKFLOW-04 — slice Phase 11; korzysta z DayNightCycle.IsNight z Phase 10)
        if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight)
            return;

        // Phase 6 (DEF-04): cała produkcja stoi przez CAŁY Najazd. Cywile są schowani (hide) albo bronią
        // (defend) — w obu przypadkach NIE pracują, więc symetrycznie do Suszy/nocy pauzujemy wszystkich
        // producentów. Po raidzie IsActive<RaidEvent>()==false + powrót cywili (ActivateOne) wznawia produkcję.
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>())
            return;

        // P4: Zaraza — wszyscy chorują, CAŁA produkcja stoi (produkcja I zbiory), jak raid/noc.
        // Susza (niżej) pauzuje WYŁĄCZNIE zbiory; Zaraza pauzuje wszystko.
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<PlagueEvent>())
            return;

        // Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<DroughtEvent>())
        {
            // Pole Zboża i Zbieracze nie produkują podczas Suszy
            if (producedResource == "zboze" || producedResource == "jagody")
            {
                return; // Nie produkuj
            }
        }

        // Phase 4 (D-01/D-02): ręczne przypisanie zamiast auto-assign.
        // Phase 4.2 (D-05): produkcja zależy od ActiveWorkers (slotów które FAKTYCZNIE produkują —
        // po dojściu fizycznego osadnika). Przy instantActivate / braku SettlerRegistry
        // ActiveWorkers == assignedWorkers, więc zachowanie Phase 4 jest identyczne.
        WorkerSlots slots = GetComponent<WorkerSlots>();
        if (slots == null || slots.ActiveWorkers <= 0)
        {
            productionTimer = 0f;   // brak aktywnych pracowników → zatrzymaj/zeruj timer
            return;
        }

        // D-02: produkcja skaluje się liniowo z liczbą aktywnych pracowników (placeholder; balans w Phase 13).
        // effectiveInterval = productionInterval / (ActiveWorkers * mnoznik morale) → niskie morale = wolniej.
        float moraleMult = PopulationManager.Instance != null ? PopulationManager.Instance.ProductionMultiplier : 1f;
        float effectiveInterval = productionInterval / Mathf.Max(0.01f, slots.ActiveWorkers * moraleMult);

        productionTimer += Time.deltaTime;

        if (productionTimer >= effectiveInterval)
        {
            // Produce() zwraca false gdy budynek ma wejscie (np. Piekarnia) a brakuje surowca.
            // Wtedy NIE zerujemy timera, by sprobowac ponownie zaraz gdy surowiec sie pojawi.
            if (Produce())
                productionTimer = 0f;
        }
    }

    // Zwraca true gdy produkcja sie odbyla (lub gdy nie ma wejscia), false gdy zabraklo surowca wejsciowego.
    bool Produce()
    {
        // Lancuch produkcyjny: jesli budynek wymaga surowca wejsciowego (Piekarnia: zboze),
        // produkuj tylko gdy jest go dosc. Backward-compatible: pusty inputResource = brak wejscia.
        if (!string.IsNullOrEmpty(inputResource) && inputAmount > 0)
        {
            if (!ResourceManager.Instance.RemoveResource(inputResource, inputAmount))
            {
                // Brak surowca — pomin ten cykl. Throttled log, zeby nie spamowac konsoli.
                inputWarnTimer += Time.deltaTime;
                if (inputWarnTimer >= InputWarnInterval)
                {
                    Debug.Log($"{gameObject.name}: brak {inputResource} ({producedResource} wstrzymany)");
                    inputWarnTimer = 0f;
                }
                return false;
            }
        }

        ResourceManager.Instance.AddResource(producedResource, productionAmount);
        Debug.Log($"{gameObject.name} wyprodukował {productionAmount} {producedResource}");
        return true;
    }
}
