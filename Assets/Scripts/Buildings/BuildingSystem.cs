using UnityEngine;

public class BuildingSystem : MonoBehaviour
{

    [Header("Citadel")]
    [SerializeField] private bool citadelPlaced = false;
    private bool isPlacingCitadel = false;

    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GameObject buildingPrefab;

    [Header("Building Data - ScriptableObjects")]
    [SerializeField] private BuildingData[] availableBuildings;
    [SerializeField] private BuildingData citadelData;

    [Header("Current Selection")]
    private BuildingData currentBuildingData;

    // Phase 4 (D-05): read-only accessor so BuildingSelector can defer selection while the
    // player is in placement mode (a building type is chosen from the build menu).
    public bool IsPlacing => currentBuildingData != null;

    /// <summary>Lista dostepnych budynkow (do paska budowania / HUD). Read-only.</summary>
    public BuildingData[] AvailableBuildings => availableBuildings;

    [Header("Ghost Preview")]
    private GameObject ghostBuilding;
    [SerializeField] private Color ghostColorValid = new Color(0, 1, 0, 0.5f); // Zielony gdy wolne
    [SerializeField] private Color ghostColorInvalid = new Color(1, 0, 0, 0.5f); // Czerwony gdy zajęte

    [Header("LEGACY - Stare Sprite'y (NIE USUWAJ - potrzebne do migracji)")]
    [Tooltip("Te pola będą użyte przez Tools/Citadel/Create Building Data from Sprites")]
    [SerializeField] private Sprite citadelSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite wheatFieldSprite;
    [SerializeField] private Sprite sawmillSprite;
    [SerializeField] private Sprite quarrySprite;
    [SerializeField] private Sprite gatherersSprite;

    [Header("Legacy - deprecated")]
    private string currentBuildingType = "Tartak";

    [Header("UI")]
    [SerializeField] private GameObject buildingPanel;

    // ===== Model populacji Domów (Dom) — balance =====
    // Domy NIE dają płaskiego +5 każdy. Łącznie dają max(0, (N-2)) * 5,
    // gdzie N = aktualna liczba postawionych Domów.
    // Czyli: 1. Dom -> +0, 2. Dom -> +0, 3. Dom -> +5, 4. Dom -> +5, ...
    // Cytadela (+10), Koszary i wszystkie inne budynki zostają na starej
    // płaskiej ścieżce populationProvided — tylko "Dom" jest wyjątkiem.
    // appliedHousePopulation śledzi ile populacji aktualnie pochodzi z Domów,
    // by liczyć poprawną deltę przy stawianiu/usuwaniu (w górę i w dół).
    private const string HouseBuildingName = "Dom";
    private const int HousePopulationPerExtraHouse = 5;
    private const int HouseFreeCount = 2; // pierwsze 2 Domy nie dają populacji
    private int appliedHousePopulation = 0;


    void Start()
    {
        // Sprawdź czy trzeba postawić cytadelę
        if (GameManager.Instance.currentState == GameManager.GameState.PlacingCitadel)
        {
            isPlacingCitadel = true;
            currentBuildingData = citadelData;
            Debug.Log("Wybierz lokalizację dla Cytadeli - widoczny ghost preview");
        }
    }

    void Update()
    {
        // Aktualizuj ghost preview
        UpdateGhostBuilding();

        // List powitalny otwarty -> ignoruj klik (stawianie Cytadeli czeka na "Rozpocznij").
        if (MissionBriefing.IsActive) return;

        // Lewy klik stawia TYLKO w trybie stawiania (wybrany typ). Poza nim lewy klik zostaje
        // wolny dla BuildingSelector (zaznaczanie budynku) — bez fałszywego LogError z PlaceBuilding.
        if (Input.GetMouseButtonDown(0) && currentBuildingData != null)
        {
            PlaceBuilding();
        }
        // Prawy przycisk: w trybie stawiania = ANULUJ (uwolnij mysz); poza nim = usuń budynek.
        if (Input.GetMouseButtonDown(1))
        {
            if (currentBuildingData != null)
            {
                // B6: Cytadela to obowiazkowy pierwszy budynek - jej stawiania NIE wolno anulowac prawym klikiem.
                if (currentBuildingData.buildingName == "Cytadela")
                {
                    Debug.Log("Nie można anulować stawiania Cytadeli - to obowiązkowy budynek.");
                }
                else
                {
                    currentBuildingData = null;
                    if (ghostBuilding != null) { Destroy(ghostBuilding); ghostBuilding = null; }
                    Debug.Log("Anulowano stawianie budynku");
                }
            }
            else
            {
                // 05-03 click arbitration: a right-click on a placed rally flag CLEARS the flag and must NOT
                // remove the building under it. FlagPlacement.Update also handles the clear; this guard makes
                // the outcome deterministic regardless of Update order (skip removal when the cell is a flag).
                if (FlagPlacement.Instance != null && gridManager != null)
                {
                    Vector2Int rc = gridManager.ScreenToGrid(Input.mousePosition);
                    if (FlagPlacement.Instance.IsFlagCell(rc))
                        return;   // flag clear wins; building stays
                }
                RemoveBuilding();
            }
        }
    }

    void PlaceBuilding()
    {
        if (currentBuildingData == null)
        {
            Debug.LogError("❌ currentBuildingData jest NULL! Nie wybrano budynku przez SetBuildingType()");
            Debug.LogError($"Legacy currentBuildingType = '{currentBuildingType}'");
            return;
        }

        // SPRAWDŹ CZY TO CYTADELA (może być wybrana z UI)
        if (currentBuildingData.buildingName == "Cytadela" && citadelPlaced)
        {
            Debug.LogWarning("❌ Cytadela już istnieje! Można postawić tylko jedną.");
            currentBuildingData = null; // Wyczyść wybór
            return;
        }

        Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);

        // B1 fix: the hovered cell is the building's VISUAL CENTER (sprite is centered there),
        // so the footprint origin (bottom-left corner) is hovered - gridSize/2. Anchoring the
        // footprint to the same cell the sprite is drawn on makes the occupancy check/reserve
        // coincide with what the player sees — otherwise an even-sized (e.g. 2×2 Koszary)
        // footprint lands offset from the sprite and could overlap the Citadel unnoticed.
        int originX = gridPos.x - currentBuildingData.gridSize.x / 2;
        int originY = gridPos.y - currentBuildingData.gridSize.y / 2;
        Debug.Log($"🏗️ Próba postawienia: {currentBuildingData.buildingName} (rozmiar: {currentBuildingData.gridSize}) na origin ({originX}, {originY})");

        // Sprawdź czy cały obszar (np. 3x3 dla Cytadeli) jest wolny
        if (gridManager.AreCellsOccupied(originX, originY, currentBuildingData.gridSize))
        {
            Debug.LogWarning($"❌ Obszar {currentBuildingData.gridSize} zajęty!");
            return;
        }

        // P2a: nie mozna budowac na dziczy (las/gora na obrzezu mapy).
        if (FootprintOnWilderness(originX, originY, currentBuildingData.gridSize))
        {
            Debug.Log("Nie można budować na dziczy");
            return;
        }

        // Sprawdź koszty
        if (!CanAffordBuilding(currentBuildingData))
        {
            Debug.Log("Za mało zasobów!");
            return;
        }

        // Zabierz zasoby
        PayForBuilding(currentBuildingData);

        // Użyj GridToWorld dla izometrycznej transformacji.
        // Sprite jest centrowany na komórce pod kursorem (origin + gridSize/2 == gridPos).
        Vector3 spawnPos = gridManager.GridToWorld(gridPos.x, gridPos.y);
        Debug.Log($"🎯 Budynek {currentBuildingData.gridSize}: origin ({originX}, {originY}) → center ({gridPos.x}, {gridPos.y}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");

        GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);
        Debug.Log($"🏠 Budynek spawned na ({buildingObj.transform.position.x:F2}, {buildingObj.transform.position.y:F2})");

        Building building = buildingObj.GetComponent<Building>();
        building.Initialize(originX, originY, currentBuildingData);

        // Obsługa populacji.
        // Dom (House) jest wyjątkiem: nie dodaje płaskiego +5, tylko jest liczony
        // wg modelu max(0,(N-2))*5 (pierwsze 2 Domy = +0, każdy kolejny = +5).
        // Nowy Dom jest już w scenie (Instantiate + Initialize powyżej), więc
        // CountHouses() uwzględnia go w N.
        if (IsHouse(currentBuildingData))
        {
            SyncHousePopulation(CountHouses());
        }
        else if (currentBuildingData.populationProvided > 0)
        {
            PopulationManager.Instance.AddMaxPopulation(currentBuildingData.populationProvided);
        }

        // Zajmij wszystkie komórki w obszarze
        gridManager.SetCellsOccupied(originX, originY, currentBuildingData.gridSize, true);
        GridManager.RaiseGridChanged();   // PATH-02: in-motion units re-path around the new building

        Debug.Log($"Postawiono {currentBuildingData.buildingName} na origin ({originX}, {originY}) rozmiar {currentBuildingData.gridSize}");

        // Jeśli budynek produkuje, wystartuj produkcję
        if (currentBuildingData.isProducer)
        {
            ProductionBuilding production = buildingObj.AddComponent<ProductionBuilding>();
            production.producedResource = currentBuildingData.producedResource;
            production.productionAmount = currentBuildingData.productionAmount;
            production.productionInterval = currentBuildingData.productionInterval;
            production.StartProduction();
        }

        // Phase 4.1 (D-03): Szpital dostaje HospitalBuilding (rejestruje sloty pacjentow w HealingManager).
        // Additive branch — mirror isProducer. WorkerSlots (1 slot pracownika) dolaczany przez Building.Initialize.
        if (currentBuildingData.isHealer)
        {
            buildingObj.AddComponent<HospitalBuilding>();
        }

        // Jeśli to Cytadela, oznacz że została postawiona
        if (currentBuildingData.buildingName == "Cytadela")
        {
            citadelPlaced = true;
            GameManager.Instance.CitadelPlaced();

            // Jeśli to pierwsza Cytadela (tryb początkowy), odblokuj panel budynków
            if (isPlacingCitadel)
            {
                isPlacingCitadel = false;
                if (buildingPanel != null)
                    buildingPanel.SetActive(true);
                Debug.Log("🏰 Pierwsza Cytadela postawiona - odblokowano panel budynków");
            }
        }

        // WYCZYŚĆ WYBÓR - użytkownik musi ponownie wybrać budynek z UI
        currentBuildingData = null;
        Debug.Log("✅ Budynek postawiony - wybierz kolejny z UI");
    }

    // DEPRECATED - teraz używamy BuildingData.sprite
    Sprite GetBuildingSprite(string type)
    {
        Debug.LogWarning("GetBuildingSprite jest deprecated - używaj BuildingData");
        return null;
    }

    public void SetBuildingType(string type)
    {
        Debug.Log($"🔍 SetBuildingType wywołane z: '{type}'");
        Debug.Log($"📦 availableBuildings.Length = {availableBuildings?.Length ?? 0}");

        // Usuń stary ghost przy zmianie wyboru
        if (ghostBuilding != null)
        {
            Destroy(ghostBuilding);
            ghostBuilding = null;
        }

        // Znajdź BuildingData o podanej nazwie
        if (availableBuildings != null)
        {
            foreach (BuildingData data in availableBuildings)
            {
                if (data != null && data.buildingName.Equals(type, System.StringComparison.OrdinalIgnoreCase))
                {
                    currentBuildingData = data;
                    // Wejście w tryb stawiania zamyka panel zaznaczenia, żeby nie blokował kliku stawiania.
                    BuildingSelector.ClearSelection();
                    Debug.Log($"✅ Wybrano: {data.buildingName} (rozmiar: {data.gridSize})");
                    return;
                }
            }
        }

        Debug.LogError($"❌ Nie znaleziono BuildingData dla: '{type}'");
        Debug.LogError($"Dostępne budynki: {(availableBuildings != null ? string.Join(", ", System.Array.ConvertAll(availableBuildings, b => b?.buildingName ?? "null")) : "BRAK")}");

        // Fallback - legacy
        currentBuildingType = type;
    }

    bool CanAffordBuilding(BuildingData data)
    {
        if (data == null || ResourceManager.Instance == null) return false;
        bool hasWood = ResourceManager.Instance.GetResourceAmount("drewno") >= data.woodCost;
        bool hasStone = ResourceManager.Instance.GetResourceAmount("kamien") >= data.stoneCost;
        return hasWood && hasStone;
    }

    void PayForBuilding(BuildingData data)
    {
        if (data.woodCost > 0)
            ResourceManager.Instance.RemoveResource("drewno", data.woodCost);
        if (data.stoneCost > 0)
            ResourceManager.Instance.RemoveResource("kamien", data.stoneCost);
    }

    // Stare metody - backward compatibility (deprecated)
    bool CanAffordBuilding(string type)
    {
        switch (type)
        {
            case "Tartak":
                return ResourceManager.Instance.GetResourceAmount("drewno") >= 10;
            case "Pole Zbo�a":
                return ResourceManager.Instance.GetResourceAmount("drewno") >= 5;
            case "Kamienio�om":
                return ResourceManager.Instance.GetResourceAmount("drewno") >= 8;
            case "Zbieracze":
                return ResourceManager.Instance.GetResourceAmount("drewno") >= 6;
            case "Dom":
                return ResourceManager.Instance.GetResourceAmount("drewno") >= 15 &&
                       ResourceManager.Instance.GetResourceAmount("kamien") >= 10;
            default:
                return true;
        }
    }

    void PayForBuilding(string type)
    {
        switch (type)
        {
            case "Tartak":
                ResourceManager.Instance.RemoveResource("drewno", 10);
                break;
            case "Pole Zbo�a":
                ResourceManager.Instance.RemoveResource("drewno", 5);
                break;
            case "Kamienio�om":
                ResourceManager.Instance.RemoveResource("drewno", 8);
                break;
            case "Zbieracze":
                ResourceManager.Instance.RemoveResource("drewno", 6);
                break;
            case "Dom":
                ResourceManager.Instance.RemoveResource("drewno", 15);
                ResourceManager.Instance.RemoveResource("kamien", 10);
                break;
        }
    }

    void RemoveBuilding()
    {
        Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);

        if (!gridManager.IsCellOccupied(gridPos.x, gridPos.y))
        {
            Debug.Log("Brak budynku do usunięcia");
            return;
        }

        // Znajdź budynek, który zajmuje tę komórkę (może być częścią większego budynku)
        Building[] allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (Building building in allBuildings)
        {
            // Sprawdź czy kliknięta komórka jest w obszarze budynku
            bool isInBuildingArea = gridPos.x >= building.gridX && gridPos.x < building.gridX + building.gridSize.x &&
                                     gridPos.y >= building.gridY && gridPos.y < building.gridY + building.gridSize.y;

            if (isInBuildingArea)
            {
                // Sprawdź czy można zniszczyć
                if (building.buildingData != null && !building.buildingData.canBeDestroyed)
                {
                    Debug.Log($"{building.buildingName} nie można zniszczyć!");
                    return;
                }

                // Zwrot 50% zasobów
                if (building.buildingData != null)
                {
                    RefundBuilding(building.buildingData);
                }

                // Zwolnij wszystkie komórki
                gridManager.SetCellsOccupied(building.gridX, building.gridY, building.gridSize, false);
                GridManager.RaiseGridChanged();   // PATH-02: units may take a freshly-opened shorter route

                // Zwróć populację.
                // Dom (House) jest wyjątkiem: przeliczamy populację wg modelu
                // max(0,(N-2))*5 dla liczby Domów PO usunięciu tego budynku.
                // Usuwany Dom wciąż istnieje w scenie tutaj (Destroy jest deferred,
                // FindObjectsOfType nadal go zwraca), więc N po usunięciu = CountHouses()-1.
                if (building.buildingData != null && IsHouse(building.buildingData))
                {
                    SyncHousePopulation(CountHouses() - 1);
                }
                else if (building.populationProvided > 0)
                {
                    PopulationManager.Instance.RemoveMaxPopulation(building.populationProvided);
                }

                // Phase 4 (D-01): zwolnij wszystkich ręcznie przypisanych pracowników/wojowników
                // (zwraca populację do puli wolnej + czyści liczniki ról). Zastępuje stare
                // automatyczne zwalnianie populacji z czasów auto-assign.
                WorkerSlots slots = building.GetComponent<WorkerSlots>();
                if (slots != null)
                {
                    slots.ReleaseAll();
                }

                // Usuń budynek
                Destroy(building.gameObject);

                Debug.Log($"Rozebrano {building.buildingName}");
                return;
            }
        }
    }

    void RefundBuilding(BuildingData data)
    {
        int refundWood = data.woodCost / 2;
        int refundStone = data.stoneCost / 2;

        if (refundWood > 0)
        {
            ResourceManager.Instance.AddResource("drewno", refundWood);
            Debug.Log($"Odzyskano {refundWood} Drewna");
        }

        if (refundStone > 0)
        {
            ResourceManager.Instance.AddResource("kamien", refundStone);
            Debug.Log($"Odzyskano {refundStone} Kamienia");
        }
    }

    // ===== P2a: dzicz niebudowalna =====

    // True jesli jakakolwiek komorka footprintu (origin..origin+size) lezy na dziczy (las lub gora).
    // Dzicz jest niebudowalna; interior (Cytadela/osada) zostaje w pelni budowalny. Null-safe: gdy
    // WildernessTerrain jeszcze nie istnieje (np. brak warstwy), nic nie blokuje.
    private bool FootprintOnWilderness(int startX, int startY, Vector2Int size)
    {
        WildernessTerrain wild = WildernessTerrain.Instance;
        if (wild == null) return false;

        for (int x = startX; x < startX + size.x; x++)
        {
            for (int y = startY; y < startY + size.y; y++)
            {
                if (wild.IsWilderness(new Vector2Int(x, y)))
                    return true;
            }
        }
        return false;
    }

    // ===== Helpery modelu populacji Domów (balance) =====

    // Czy dane budynku to Dom (porównanie nazwy bez rozróżniania wielkości liter).
    private static bool IsHouse(BuildingData data)
    {
        return data != null && !string.IsNullOrEmpty(data.buildingName)
            && string.Equals(data.buildingName, HouseBuildingName, System.StringComparison.OrdinalIgnoreCase);
    }

    // Aktualna liczba Domów w scenie (N).
    private int CountHouses()
    {
        int count = 0;
        Building[] all = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (Building b in all)
        {
            if (b != null && b.buildingData != null && IsHouse(b.buildingData))
                count++;
        }
        return count;
    }

    // Synchronizuje populację pochodzącą z Domów z modelem max(0,(N-2))*5.
    // houseCount = liczba Domów PO operacji (stawianiu/usuwaniu).
    // Nakłada tylko różnicę względem już naliczonej populacji z Domów,
    // dzięki czemu place/remove pozostają spójne (suma = max(0,(N-2))*5).
    private void SyncHousePopulation(int houseCount)
    {
        if (PopulationManager.Instance == null) return;

        if (houseCount < 0) houseCount = 0;
        int desired = Mathf.Max(0, houseCount - HouseFreeCount) * HousePopulationPerExtraHouse;
        int delta = desired - appliedHousePopulation;
        if (delta == 0) return;

        if (delta > 0)
            PopulationManager.Instance.AddMaxPopulation(delta);
        else
            PopulationManager.Instance.RemoveMaxPopulation(-delta);

        appliedHousePopulation = desired;
    }

    void PlaceCitadel()
    {
        if (citadelData == null)
        {
            Debug.LogError("citadelData nie jest przypisane!");
            return;
        }

        // SPRAWDŹ CZY CYTADELA JUŻ ISTNIEJE
        if (citadelPlaced)
        {
            Debug.LogWarning("❌ Cytadela już istnieje! Można postawić tylko jedną.");
            return;
        }

        Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);

        // B1 fix: hovered cell = visual center; footprint origin = gridPos - gridSize/2
        // (same convention as PlaceBuilding/UpdateGhostBuilding so check == reserve == sprite).
        int originX = gridPos.x - citadelData.gridSize.x / 2;
        int originY = gridPos.y - citadelData.gridSize.y / 2;

        // Sprawdź cały obszar Cytadeli (np. 3x3)
        if (gridManager.AreCellsOccupied(originX, originY, citadelData.gridSize))
        {
            Debug.Log($"Obszar {citadelData.gridSize} zajęty!");
            return;
        }

        // P2a: nie mozna budowac na dziczy (las/gora na obrzezu mapy).
        if (FootprintOnWilderness(originX, originY, citadelData.gridSize))
        {
            Debug.Log("Nie można budować na dziczy");
            return;
        }

        // Użyj GridToWorld dla izometrycznej transformacji (sprite centrowany na komórce pod kursorem)
        Vector3 spawnPos = gridManager.GridToWorld(gridPos.x, gridPos.y);
        Debug.Log($"🏰 Cytadela {citadelData.gridSize}: origin ({originX}, {originY}) → center ({gridPos.x}, {gridPos.y}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");

        GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);

        Building building = buildingObj.GetComponent<Building>();
        building.Initialize(originX, originY, citadelData);

        // Zajmij wszystkie komórki
        gridManager.SetCellsOccupied(originX, originY, citadelData.gridSize, true);
        GridManager.RaiseGridChanged();   // PATH-02: completeness (citadel placed before units usually move)

        // Przełącz tryb gry
        isPlacingCitadel = false;
        citadelPlaced = true;
        GameManager.Instance.CitadelPlaced();

        Debug.Log($"Cytadela postawiona! Rozmiar: {citadelData.gridSize}");

        // Odblokuj panel budynków
        if (buildingPanel != null)
            buildingPanel.SetActive(true);
    }

    // ===== GHOST PREVIEW SYSTEM =====

    void UpdateGhostBuilding()
    {
        // Jeśli nie ma wyboru, usuń ghost
        if (currentBuildingData == null)
        {
            if (ghostBuilding != null)
            {
                Destroy(ghostBuilding);
                ghostBuilding = null;
            }
            return;
        }

        // Stwórz ghost jeśli nie ma
        if (ghostBuilding == null)
        {
            CreateGhostBuilding();
        }

        // Przesuń ghost za myszą
        Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);

        // Licz pozycję TAK SAMO jak przy stawianiu: sprite centrowany na komórce pod kursorem,
        // footprint zakotwiczony w origin = gridPos - gridSize/2 (B1 fix — patrz PlaceBuilding).
        int originX = gridPos.x - currentBuildingData.gridSize.x / 2;
        int originY = gridPos.y - currentBuildingData.gridSize.y / 2;
        Vector3 worldPos = gridManager.GridToWorld(gridPos.x, gridPos.y);

        ghostBuilding.transform.position = worldPos;

        // Zmień kolor: zielony (wolne) lub czerwony (zajęte). Sprawdzamy ten sam footprint,
        // nad którym rysowany jest sprite — więc czerwień pojawia się dokładnie tam, gdzie nakłada się na zajęte komórki.
        bool canPlace = !gridManager.AreCellsOccupied(originX, originY, currentBuildingData.gridSize);

        // P2a: dzicz jest niebudowalna - pokaz czerwony ghost nad lasem/gora.
        if (FootprintOnWilderness(originX, originY, currentBuildingData.gridSize))
        {
            canPlace = false;
        }

        // Sprawdź też czy to nie próba drugiej Cytadeli
        if (currentBuildingData.buildingName == "Cytadela" && citadelPlaced)
        {
            canPlace = false;
        }

        // Sprawdź zasoby
        if (!CanAffordBuilding(currentBuildingData))
        {
            canPlace = false;
        }

        SpriteRenderer sr = ghostBuilding.GetComponent<SpriteRenderer>();
        sr.color = canPlace ? ghostColorValid : ghostColorInvalid;
    }

    void CreateGhostBuilding()
    {
        ghostBuilding = Instantiate(buildingPrefab);
        ghostBuilding.name = "GhostBuilding";

        // Usuń komponenty które nie są potrzebne
        Building buildingComponent = ghostBuilding.GetComponent<Building>();
        if (buildingComponent != null)
            Destroy(buildingComponent);

        ProductionBuilding prodComponent = ghostBuilding.GetComponent<ProductionBuilding>();
        if (prodComponent != null)
            Destroy(prodComponent);

        // Ustaw sprite
        SpriteRenderer sr = ghostBuilding.GetComponent<SpriteRenderer>();
        if (sr != null && currentBuildingData.sprite != null)
        {
            sr.sprite = currentBuildingData.sprite;
            sr.color = ghostColorValid;
            sr.sortingOrder = 1000; // Na wierzchu
        }

        // Ustaw scale
        float baseScale = Mathf.Max(currentBuildingData.gridSize.x, currentBuildingData.gridSize.y);
        ghostBuilding.transform.localScale = Vector3.one * baseScale * currentBuildingData.spriteScale;
    }

    // ===== P6 (zapis/wczytywanie) - programowe odtwarzanie budynkow (ASCII-only) =====

    // Znajdz BuildingData po nazwie (availableBuildings + citadelData). Null gdy brak.
    public BuildingData FindBuildingDataByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (citadelData != null && string.Equals(citadelData.buildingName, name, System.StringComparison.OrdinalIgnoreCase))
            return citadelData;
        if (availableBuildings != null)
        {
            foreach (BuildingData d in availableBuildings)
                if (d != null && string.Equals(d.buildingName, name, System.StringComparison.OrdinalIgnoreCase))
                    return d;
        }
        return null;
    }

    // Wyjdz z trybu stawiania (load odtwarza Cytadele zamiast gracza) - skasuj wybor + ghost.
    public void CancelPlacementForLoad()
    {
        currentBuildingData = null;
        if (ghostBuilding != null) { Destroy(ghostBuilding); ghostBuilding = null; }
    }

    // Odtworz budynek programowo w komorce origin (BEZ kosztow). Reuzywa logike populacji Domow / produkcji /
    // Cytadeli z PlaceBuilding. Zwraca Building lub null. Wolane przez SaveLoadManager.ApplyLoad.
    public Building ReconstructBuilding(string buildingName, int originX, int originY)
    {
        BuildingData data = FindBuildingDataByName(buildingName);
        if (data == null)
        {
            Debug.LogWarning("ReconstructBuilding: brak BuildingData dla '" + buildingName + "'");
            return null;
        }
        if (gridManager == null || buildingPrefab == null)
        {
            Debug.LogError("ReconstructBuilding: brak gridManager / buildingPrefab");
            return null;
        }

        // center cell = origin + size/2 (odwrotnosc kotwiczenia w PlaceBuilding -> ten sam world pos)
        int centerX = originX + data.gridSize.x / 2;
        int centerY = originY + data.gridSize.y / 2;
        Vector3 spawnPos = gridManager.GridToWorld(centerX, centerY);

        GameObject obj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);
        Building building = obj.GetComponent<Building>();
        building.Initialize(originX, originY, data);

        // populacja (Dom model / plaska) - jak PlaceBuilding
        if (IsHouse(data))
            SyncHousePopulation(CountHouses());
        else if (data.populationProvided > 0)
            PopulationManager.Instance.AddMaxPopulation(data.populationProvided);

        gridManager.SetCellsOccupied(originX, originY, data.gridSize, true);
        GridManager.RaiseGridChanged();

        if (data.isProducer)
        {
            ProductionBuilding production = obj.AddComponent<ProductionBuilding>();
            production.producedResource = data.producedResource;
            production.productionAmount = data.productionAmount;
            production.productionInterval = data.productionInterval;
            production.StartProduction();
        }

        if (data.isHealer)
            obj.AddComponent<HospitalBuilding>();

        if (data.buildingName == "Cytadela")
        {
            citadelPlaced = true;
            isPlacingCitadel = false;
            if (GameManager.Instance != null) GameManager.Instance.CitadelPlaced();
            if (buildingPanel != null) buildingPanel.SetActive(true);
        }

        return building;
    }
}