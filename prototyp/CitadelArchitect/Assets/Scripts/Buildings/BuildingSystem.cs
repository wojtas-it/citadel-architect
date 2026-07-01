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

        if (Input.GetMouseButtonDown(0))
        {
            PlaceBuilding();
        }
        // Prawy przycisk = usuwanie
        if (Input.GetMouseButtonDown(1))
        {
            RemoveBuilding();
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
        Debug.Log($"🏗️ Próba postawienia: {currentBuildingData.buildingName} (rozmiar: {currentBuildingData.gridSize}) na ({gridPos.x}, {gridPos.y})");

        // Sprawdź czy cały obszar (np. 3x3 dla Cytadeli) jest wolny
        if (gridManager.AreCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize))
        {
            Debug.LogWarning($"❌ Obszar {currentBuildingData.gridSize} zajęty!");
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

        // Użyj GridToWorld dla izometrycznej transformacji
        // Dla budynków 1×1: środek komórki
        // Dla budynków >1×1: środek obszaru (offset w grid space)
        int centerX = gridPos.x + currentBuildingData.gridSize.x / 2;
        int centerY = gridPos.y + currentBuildingData.gridSize.y / 2;

        Vector3 spawnPos = gridManager.GridToWorld(centerX, centerY);
        Debug.Log($"🎯 Budynek {currentBuildingData.gridSize}: grid ({gridPos.x}, {gridPos.y}) → center ({centerX}, {centerY}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");

        GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);
        Debug.Log($"🏠 Budynek spawned na ({buildingObj.transform.position.x:F2}, {buildingObj.transform.position.y:F2})");

        Building building = buildingObj.GetComponent<Building>();
        building.Initialize(gridPos.x, gridPos.y, currentBuildingData);

        // Obsługa populacji
        if (currentBuildingData.populationProvided > 0)
        {
            PopulationManager.Instance.AddMaxPopulation(currentBuildingData.populationProvided);
        }

        // Zajmij wszystkie komórki w obszarze
        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize, true);

        Debug.Log($"Postawiono {currentBuildingData.buildingName} na ({gridPos.x}, {gridPos.y}) rozmiar {currentBuildingData.gridSize}");

        // Jeśli budynek produkuje, wystartuj produkcję
        if (currentBuildingData.isProducer)
        {
            ProductionBuilding production = buildingObj.AddComponent<ProductionBuilding>();
            production.producedResource = currentBuildingData.producedResource;
            production.productionAmount = currentBuildingData.productionAmount;
            production.productionInterval = currentBuildingData.productionInterval;
            production.StartProduction();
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
        Building[] allBuildings = FindObjectsOfType<Building>();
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

                // Zwróć populację
                if (building.populationProvided > 0)
                {
                    PopulationManager.Instance.RemoveMaxPopulation(building.populationProvided);
                }
                if (building.populationRequired > 0)
                {
                    PopulationManager.Instance.FreePopulation(building.populationRequired);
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

    // Stara metoda - deprecated
    void RefundBuilding(string type)
    {
        switch (type)
        {
            case "Tartak":
                ResourceManager.Instance.AddResource("drewno", 5); // 50% z 10
                Debug.Log("Odzyskano 5 Drewna");
                break;
            case "Pole Zbo�a":
                ResourceManager.Instance.AddResource("drewno", 2); // 50% z 5 (zaokr�glone w d�)
                Debug.Log("Odzyskano 2 Drewna");
                break;
            case "Dom":
                ResourceManager.Instance.AddResource("drewno", 7); // 50% z 15
                ResourceManager.Instance.AddResource("kamien", 5); // 50% z 10
                Debug.Log("Odzyskano 7 Drewna i 5 Kamienia");
                break;
        }

        // Zwr�� populacj�
        Building[] allBuildings = FindObjectsOfType<Building>();
        foreach (Building b in allBuildings)
        {
            if (b.buildingName == type)
            {
                if (b.populationProvided > 0)
                {
                    PopulationManager.Instance.RemoveMaxPopulation(b.populationProvided);
                }
                if (b.populationRequired > 0)
                {
                    PopulationManager.Instance.FreePopulation(b.populationRequired);
                }
                break;
            }
        }
    }

    // DEPRECATED - teraz używamy BuildingData.workersRequired
    int GetWorkersNeeded(string type)
    {
        Debug.LogWarning("GetWorkersNeeded jest deprecated - używaj BuildingData");
        return 0;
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

        // Sprawdź cały obszar Cytadeli (np. 3x3)
        if (gridManager.AreCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize))
        {
            Debug.Log($"Obszar {citadelData.gridSize} zajęty!");
            return;
        }

        // Użyj GridToWorld dla izometrycznej transformacji
        int centerX = gridPos.x + citadelData.gridSize.x / 2;
        int centerY = gridPos.y + citadelData.gridSize.y / 2;

        Vector3 spawnPos = gridManager.GridToWorld(centerX, centerY);
        Debug.Log($"🏰 Cytadela {citadelData.gridSize}: grid ({gridPos.x}, {gridPos.y}) → center ({centerX}, {centerY}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");

        GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);

        Building building = buildingObj.GetComponent<Building>();
        building.Initialize(gridPos.x, gridPos.y, citadelData);

        // Zajmij wszystkie komórki
        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize, true);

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

        // Licz pozycję TAK SAMO jak przy stawianiu (używając GridToWorld)
        int centerX = gridPos.x + currentBuildingData.gridSize.x / 2;
        int centerY = gridPos.y + currentBuildingData.gridSize.y / 2;
        Vector3 worldPos = gridManager.GridToWorld(centerX, centerY);

        ghostBuilding.transform.position = worldPos;

        // Zmień kolor: zielony (wolne) lub czerwony (zajęte)
        bool canPlace = !gridManager.AreCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize);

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
}