# Diff zmienionych plikow — Defense Loop (baseline 12c2f4a -> HEAD)

Pelny diff DOKLADNIE 9 plikow .cs ktore ISTNIALY przed milestonem i zostaly zmienione (git status M).
47 NOWYCH plikow (cale nowe systemy) NIE sa tu — patrz CHANGELOG.md (lista + opis).

```diff
diff --git a/Assets/Scripts/Buildings/Building.cs b/Assets/Scripts/Buildings/Building.cs
index 00ef244..6ed5b10 100644
--- a/Assets/Scripts/Buildings/Building.cs
+++ b/Assets/Scripts/Buildings/Building.cs
@@ -11,7 +11,6 @@ public class Building : MonoBehaviour
     public Vector2Int gridSize = new Vector2Int(1, 1);
 
     [Header("Population (deprecated - używaj buildingData)")]
-    public int populationRequired = 0;
     public int populationProvided = 0;
 
     [Header("Legacy")]
@@ -38,7 +37,6 @@ public class Building : MonoBehaviour
             buildingName = data.buildingName;
             gridSize = data.gridSize;
             populationProvided = data.populationProvided;
-            populationRequired = data.workersRequired;
 
             if (spriteRenderer != null && data.sprite != null)
             {
@@ -61,7 +59,111 @@ public class Building : MonoBehaviour
                 float baseScale = Mathf.Max(gridSize.x, gridSize.y);
                 transform.localScale = Vector3.one * baseScale * data.spriteScale;
             }
+
+            // Phase 3 (D-05 / CIT-01): combat buildings (maxHP > 0, e.g. Cytadela=150) get a Health
+            // component seeded to maxHP. Non-combat buildings (maxHP == 0) are unchanged.
+            // Phase 3 only READS these values — the Citadel is not attacked until Phase 5 (CIT-02).
+            if (data.maxHP > 0)
+            {
+                Health health = GetComponent<Health>();
+                if (health == null) health = gameObject.AddComponent<Health>();
+                health.Configure(data.maxHP);
+            }
+
+            // Phase 4 (D-01/D-04): work buildings (maxWorkers > 0) get a WorkerSlots component
+            // seeded from BuildingData. Role = Warrior for Koszary (isBarracks), else Worker.
+            // Mirrors the Health-attach pattern above. No auto-assign — the player assigns manually.
+            if (data.maxWorkers > 0)
+            {
+                WorkerSlots slots = GetComponent<WorkerSlots>();
+                if (slots == null) slots = gameObject.AddComponent<WorkerSlots>();
+                slots.Configure(data.maxWorkers, data.isBarracks ? WorkerRole.Warrior : WorkerRole.Worker);
+
+                // Phase 12 (TRAIN-01/02): Koszary (isBarracks) dostaja KoszaryTraining (trening w czasie).
+                // Mirror konwencji additive-attach Health/WorkerSlots. Budynki produkcyjne go NIE dostaja.
+                if (data.isBarracks && GetComponent<KoszaryTraining>() == null)
+                    gameObject.AddComponent<KoszaryTraining>();
+            }
+        }
+    }
+
+    /// <summary>
+    /// Phase 4.2 (04.2-03): komorka "wejscia" do ktorej idzie osadnik (pracownik). Budynki zajmuja
+    /// swoje komorki (IsCellOccupied), wiec osadnik nie moze stanac NA budynku — szukamy najblizszej
+    /// wolnej (nie zajetej przez budynek; IsCellOccupied tez odsiewa poza-mapowe) komorki wokol footprintu.
+    /// Fallback: wlasna komorka (Pathfinder nearest-reachable i tak zatrzyma osadnika obok).
+    /// </summary>
+    public Vector2Int GetEntranceCell()
+    {
+        return FindAdjacentWalkable() ?? new Vector2Int(gridX, gridY);
+    }
+
+    // === Phase 4.2 (04.2-05) — housing sloty. TYLKO Dom jest mieszkaniem. ===
+    private int housingOccupied = 0;
+
+    /// <summary>
+    /// Ilu osadnikow ten budynek mosci jako "dom". FIX (2026-05-30): TYLKO budynek o nazwie "Dom"
+    /// (pojemnosc 5). Wczesniej = populationProvided dla KAZDEGO budynku → Cytadela (populationProvided=10)
+    /// byla traktowana jak dom na 10 osob i wszyscy w niej "mieszkali". Cytadela DAJE populacje, ale NIE
+    /// jest mieszkaniem (0 miejsc). Inne budynki produkcyjne tez 0. Pojemnosc Domu z BuildingData.populationProvided
+    /// (House.asset=5), ale gated nazwa "Dom".
+    /// </summary>
+    private const int HousePerBuildingCapacity = 5;
+    public int HousingCapacity => (buildingData != null && buildingData.buildingName == "Dom")
+        ? (populationProvided > 0 ? populationProvided : HousePerBuildingCapacity)
+        : 0;
+
+    /// <summary>Wolne sloty mieszkalne.</summary>
+    public int HousingFree => Mathf.Max(0, HousingCapacity - housingOccupied);
+
+    /// <summary>Sprobuj zajac slot mieszkalny dla osadnika. true gdy byl wolny.</summary>
+    public bool TryClaimHousing()
+    {
+        if (HousingFree <= 0) return false;
+        housingOccupied++;
+        return true;
+    }
+
+    /// <summary>Zwolnij slot mieszkalny (osadnik zginal/odszedl).</summary>
+    public void ReleaseHousing()
+    {
+        if (housingOccupied > 0) housingOccupied--;
+    }
+
+    /// <summary>
+    /// Komorka przy domu, gdzie osadnik staje gdy "jest w domu" (noc/wolny). Reuzywa GetEntranceCell
+    /// (najblizsza wolna komorka wokol footprintu). Rzeczywisty spawn rozklada osadnikow po spirali
+    /// (SettlerRegistry) — to jest punkt zborny dla ReturnHome.
+    /// </summary>
+    public Vector2Int GetHomeStandCell()
+    {
+        return GetEntranceCell();
+    }
+
+    /// <summary>Najblizsza wolna komorka wokol footprintu (ring), lub null gdy brak.</summary>
+    protected Vector2Int? FindAdjacentWalkable()
+    {
+        var grid = GridManager.Instance;
+        if (grid == null) return null;
+
+        int sizeX = Mathf.Max(1, gridSize.x);
+        int sizeY = Mathf.Max(1, gridSize.y);
+        // ring tuz wokol prostokatnego footprintu [gridX..gridX+sizeX-1] x [gridY..gridY+sizeY-1]
+        for (int x = gridX - 1; x <= gridX + sizeX; x++)
+        {
+            for (int y = gridY - 1; y <= gridY + sizeY; y++)
+            {
+                // pomin wnetrze footprintu
+                bool insideX = x >= gridX && x <= gridX + sizeX - 1;
+                bool insideY = y >= gridY && y <= gridY + sizeY - 1;
+                if (insideX && insideY) continue;
+
+                // IsCellOccupied zwraca true takze dla komorek poza mapa (guard granic) — odsiewa oba.
+                if (grid.IsCellOccupied(x, y)) continue;
+                return new Vector2Int(x, y);
+            }
         }
+        return null;
     }
 
     // Stara metoda - backward compatibility
diff --git a/Assets/Scripts/Buildings/BuildingData.cs b/Assets/Scripts/Buildings/BuildingData.cs
index 91d0ff7..6908a36 100644
--- a/Assets/Scripts/Buildings/BuildingData.cs
+++ b/Assets/Scripts/Buildings/BuildingData.cs
@@ -20,7 +20,24 @@ public class BuildingData : ScriptableObject
 
     [Header("Population")]
     public int populationProvided = 0;  // Dom: +5
-    public int workersRequired = 0;     // Tartak: 2 pracowników
+
+    [Header("Workers (Phase 4 — manual assignment)")]
+    [Tooltip("Maks. ręcznie przypisanych pracowników (0..N). 0 = budynek nie zatrudnia.")]
+    public int maxWorkers = 0;
+
+    [Header("Barracks / Koszary (Phase 4)")]
+    [Tooltip("Czy ten budynek to Koszary (przypisany osadnik = wojownik, nie spawnowany na grid).")]
+    public bool isBarracks = false;
+
+    [Tooltip("Dodatkowy koszt drewna na rekrutację wojownika (poza 1 populacją). 0 = za darmo.")]
+    public int recruitWoodCost = 0;
+
+    [Tooltip("Dodatkowy koszt kamienia na rekrutację wojownika (poza 1 populacją). 0 = za darmo.")]
+    public int recruitStoneCost = 0;
+
+    [Header("Healing / Szpital (Phase 4.1 - D-03)")]
+    [Tooltip("Szpital: leczy rannych 2x szybciej. Seeduje HospitalBuilding (2 sloty pacjentow + 1 pracownik).")]
+    public bool isHealer = false;
 
     [Header("Production (jeśli applicable)")]
     public bool isProducer = false;
@@ -30,4 +47,8 @@ public class BuildingData : ScriptableObject
 
     [Header("Special")]
     public bool canBeDestroyed = true;  // Cytadela: false
+
+    [Header("Combat / HP")]
+    [Tooltip("Maks. HP budynku jako cel ataku. 0 = budynek nie jest celem walki. Cytadela: 150 (CIT-01).")]
+    public int maxHP = 0;
 }
diff --git a/Assets/Scripts/Buildings/BuildingSystem.cs b/Assets/Scripts/Buildings/BuildingSystem.cs
index 1e9ffca..26848eb 100644
--- a/Assets/Scripts/Buildings/BuildingSystem.cs
+++ b/Assets/Scripts/Buildings/BuildingSystem.cs
@@ -18,6 +18,10 @@ public class BuildingSystem : MonoBehaviour
     [Header("Current Selection")]
     private BuildingData currentBuildingData;
 
+    // Phase 4 (D-05): read-only accessor so BuildingSelector can defer selection while the
+    // player is in placement mode (a building type is chosen from the build menu).
+    public bool IsPlacing => currentBuildingData != null;
+
     [Header("Ghost Preview")]
     private GameObject ghostBuilding;
     [SerializeField] private Color ghostColorValid = new Color(0, 1, 0, 0.5f); // Zielony gdy wolne
@@ -38,6 +42,19 @@ public class BuildingSystem : MonoBehaviour
     [Header("UI")]
     [SerializeField] private GameObject buildingPanel;
 
+    // ===== Model populacji Domów (Dom) — balance =====
+    // Domy NIE dają płaskiego +5 każdy. Łącznie dają max(0, (N-2)) * 5,
+    // gdzie N = aktualna liczba postawionych Domów.
+    // Czyli: 1. Dom -> +0, 2. Dom -> +0, 3. Dom -> +5, 4. Dom -> +5, ...
+    // Cytadela (+10), Koszary i wszystkie inne budynki zostają na starej
+    // płaskiej ścieżce populationProvided — tylko "Dom" jest wyjątkiem.
+    // appliedHousePopulation śledzi ile populacji aktualnie pochodzi z Domów,
+    // by liczyć poprawną deltę przy stawianiu/usuwaniu (w górę i w dół).
+    private const string HouseBuildingName = "Dom";
+    private const int HousePopulationPerExtraHouse = 5;
+    private const int HouseFreeCount = 2; // pierwsze 2 Domy nie dają populacji
+    private int appliedHousePopulation = 0;
+
 
     void Start()
     {
@@ -55,14 +72,34 @@ public class BuildingSystem : MonoBehaviour
         // Aktualizuj ghost preview
         UpdateGhostBuilding();
 
-        if (Input.GetMouseButtonDown(0))
+        // Lewy klik stawia TYLKO w trybie stawiania (wybrany typ). Poza nim lewy klik zostaje
+        // wolny dla BuildingSelector (zaznaczanie budynku) — bez fałszywego LogError z PlaceBuilding.
+        if (Input.GetMouseButtonDown(0) && currentBuildingData != null)
         {
             PlaceBuilding();
         }
-        // Prawy przycisk = usuwanie
+        // Prawy przycisk: w trybie stawiania = ANULUJ (uwolnij mysz); poza nim = usuń budynek.
         if (Input.GetMouseButtonDown(1))
         {
-            RemoveBuilding();
+            if (currentBuildingData != null)
+            {
+                currentBuildingData = null;
+                if (ghostBuilding != null) { Destroy(ghostBuilding); ghostBuilding = null; }
+                Debug.Log("Anulowano stawianie budynku");
+            }
+            else
+            {
+                // 05-03 click arbitration: a right-click on a placed rally flag CLEARS the flag and must NOT
+                // remove the building under it. FlagPlacement.Update also handles the clear; this guard makes
+                // the outcome deterministic regardless of Update order (skip removal when the cell is a flag).
+                if (FlagPlacement.Instance != null && gridManager != null)
+                {
+                    Vector2Int rc = gridManager.ScreenToGrid(Input.mousePosition);
+                    if (FlagPlacement.Instance.IsFlagCell(rc))
+                        return;   // flag clear wins; building stays
+                }
+                RemoveBuilding();
+            }
         }
     }
 
@@ -84,10 +121,18 @@ public class BuildingSystem : MonoBehaviour
         }
 
         Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);
-        Debug.Log($"🏗️ Próba postawienia: {currentBuildingData.buildingName} (rozmiar: {currentBuildingData.gridSize}) na ({gridPos.x}, {gridPos.y})");
+
+        // B1 fix: the hovered cell is the building's VISUAL CENTER (sprite is centered there),
+        // so the footprint origin (bottom-left corner) is hovered - gridSize/2. Anchoring the
+        // footprint to the same cell the sprite is drawn on makes the occupancy check/reserve
+        // coincide with what the player sees — otherwise an even-sized (e.g. 2×2 Koszary)
+        // footprint lands offset from the sprite and could overlap the Citadel unnoticed.
+        int originX = gridPos.x - currentBuildingData.gridSize.x / 2;
+        int originY = gridPos.y - currentBuildingData.gridSize.y / 2;
+        Debug.Log($"🏗️ Próba postawienia: {currentBuildingData.buildingName} (rozmiar: {currentBuildingData.gridSize}) na origin ({originX}, {originY})");
 
         // Sprawdź czy cały obszar (np. 3x3 dla Cytadeli) jest wolny
-        if (gridManager.AreCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize))
+        if (gridManager.AreCellsOccupied(originX, originY, currentBuildingData.gridSize))
         {
             Debug.LogWarning($"❌ Obszar {currentBuildingData.gridSize} zajęty!");
             return;
@@ -103,31 +148,36 @@ public class BuildingSystem : MonoBehaviour
         // Zabierz zasoby
         PayForBuilding(currentBuildingData);
 
-        // Użyj GridToWorld dla izometrycznej transformacji
-        // Dla budynków 1×1: środek komórki
-        // Dla budynków >1×1: środek obszaru (offset w grid space)
-        int centerX = gridPos.x + currentBuildingData.gridSize.x / 2;
-        int centerY = gridPos.y + currentBuildingData.gridSize.y / 2;
-
-        Vector3 spawnPos = gridManager.GridToWorld(centerX, centerY);
-        Debug.Log($"🎯 Budynek {currentBuildingData.gridSize}: grid ({gridPos.x}, {gridPos.y}) → center ({centerX}, {centerY}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");
+        // Użyj GridToWorld dla izometrycznej transformacji.
+        // Sprite jest centrowany na komórce pod kursorem (origin + gridSize/2 == gridPos).
+        Vector3 spawnPos = gridManager.GridToWorld(gridPos.x, gridPos.y);
+        Debug.Log($"🎯 Budynek {currentBuildingData.gridSize}: origin ({originX}, {originY}) → center ({gridPos.x}, {gridPos.y}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");
 
         GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);
         Debug.Log($"🏠 Budynek spawned na ({buildingObj.transform.position.x:F2}, {buildingObj.transform.position.y:F2})");
 
         Building building = buildingObj.GetComponent<Building>();
-        building.Initialize(gridPos.x, gridPos.y, currentBuildingData);
-
-        // Obsługa populacji
-        if (currentBuildingData.populationProvided > 0)
+        building.Initialize(originX, originY, currentBuildingData);
+
+        // Obsługa populacji.
+        // Dom (House) jest wyjątkiem: nie dodaje płaskiego +5, tylko jest liczony
+        // wg modelu max(0,(N-2))*5 (pierwsze 2 Domy = +0, każdy kolejny = +5).
+        // Nowy Dom jest już w scenie (Instantiate + Initialize powyżej), więc
+        // CountHouses() uwzględnia go w N.
+        if (IsHouse(currentBuildingData))
+        {
+            SyncHousePopulation(CountHouses());
+        }
+        else if (currentBuildingData.populationProvided > 0)
         {
             PopulationManager.Instance.AddMaxPopulation(currentBuildingData.populationProvided);
         }
 
         // Zajmij wszystkie komórki w obszarze
-        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize, true);
+        gridManager.SetCellsOccupied(originX, originY, currentBuildingData.gridSize, true);
+        GridManager.RaiseGridChanged();   // PATH-02: in-motion units re-path around the new building
 
-        Debug.Log($"Postawiono {currentBuildingData.buildingName} na ({gridPos.x}, {gridPos.y}) rozmiar {currentBuildingData.gridSize}");
+        Debug.Log($"Postawiono {currentBuildingData.buildingName} na origin ({originX}, {originY}) rozmiar {currentBuildingData.gridSize}");
 
         // Jeśli budynek produkuje, wystartuj produkcję
         if (currentBuildingData.isProducer)
@@ -139,6 +189,13 @@ public class BuildingSystem : MonoBehaviour
             production.StartProduction();
         }
 
+        // Phase 4.1 (D-03): Szpital dostaje HospitalBuilding (rejestruje sloty pacjentow w HealingManager).
+        // Additive branch — mirror isProducer. WorkerSlots (1 slot pracownika) dolaczany przez Building.Initialize.
+        if (currentBuildingData.isHealer)
+        {
+            buildingObj.AddComponent<HospitalBuilding>();
+        }
+
         // Jeśli to Cytadela, oznacz że została postawiona
         if (currentBuildingData.buildingName == "Cytadela")
         {
@@ -187,6 +244,8 @@ public class BuildingSystem : MonoBehaviour
                 if (data != null && data.buildingName.Equals(type, System.StringComparison.OrdinalIgnoreCase))
                 {
                     currentBuildingData = data;
+                    // Wejście w tryb stawiania zamyka panel zaznaczenia, żeby nie blokował kliku stawiania.
+                    BuildingSelector.ClearSelection();
                     Debug.Log($"✅ Wybrano: {data.buildingName} (rozmiar: {data.gridSize})");
                     return;
                 }
@@ -202,6 +261,7 @@ public class BuildingSystem : MonoBehaviour
 
     bool CanAffordBuilding(BuildingData data)
     {
+        if (data == null || ResourceManager.Instance == null) return false;
         bool hasWood = ResourceManager.Instance.GetResourceAmount("drewno") >= data.woodCost;
         bool hasStone = ResourceManager.Instance.GetResourceAmount("kamien") >= data.stoneCost;
         return hasWood && hasStone;
@@ -294,15 +354,29 @@ public class BuildingSystem : MonoBehaviour
 
                 // Zwolnij wszystkie komórki
                 gridManager.SetCellsOccupied(building.gridX, building.gridY, building.gridSize, false);
-
-                // Zwróć populację
-                if (building.populationProvided > 0)
+                GridManager.RaiseGridChanged();   // PATH-02: units may take a freshly-opened shorter route
+
+                // Zwróć populację.
+                // Dom (House) jest wyjątkiem: przeliczamy populację wg modelu
+                // max(0,(N-2))*5 dla liczby Domów PO usunięciu tego budynku.
+                // Usuwany Dom wciąż istnieje w scenie tutaj (Destroy jest deferred,
+                // FindObjectsOfType nadal go zwraca), więc N po usunięciu = CountHouses()-1.
+                if (building.buildingData != null && IsHouse(building.buildingData))
+                {
+                    SyncHousePopulation(CountHouses() - 1);
+                }
+                else if (building.populationProvided > 0)
                 {
                     PopulationManager.Instance.RemoveMaxPopulation(building.populationProvided);
                 }
-                if (building.populationRequired > 0)
+
+                // Phase 4 (D-01): zwolnij wszystkich ręcznie przypisanych pracowników/wojowników
+                // (zwraca populację do puli wolnej + czyści liczniki ról). Zastępuje stare
+                // automatyczne zwalnianie populacji z czasów auto-assign.
+                WorkerSlots slots = building.GetComponent<WorkerSlots>();
+                if (slots != null)
                 {
-                    PopulationManager.Instance.FreePopulation(building.populationRequired);
+                    slots.ReleaseAll();
                 }
 
                 // Usuń budynek
@@ -332,50 +406,47 @@ public class BuildingSystem : MonoBehaviour
         }
     }
 
-    // Stara metoda - deprecated
-    void RefundBuilding(string type)
+    // ===== Helpery modelu populacji Domów (balance) =====
+
+    // Czy dane budynku to Dom (porównanie nazwy bez rozróżniania wielkości liter).
+    private static bool IsHouse(BuildingData data)
     {
-        switch (type)
-        {
-            case "Tartak":
-                ResourceManager.Instance.AddResource("drewno", 5); // 50% z 10
-                Debug.Log("Odzyskano 5 Drewna");
-                break;
-            case "Pole Zbo�a":
-                ResourceManager.Instance.AddResource("drewno", 2); // 50% z 5 (zaokr�glone w d�)
-                Debug.Log("Odzyskano 2 Drewna");
-                break;
-            case "Dom":
-                ResourceManager.Instance.AddResource("drewno", 7); // 50% z 15
-                ResourceManager.Instance.AddResource("kamien", 5); // 50% z 10
-                Debug.Log("Odzyskano 7 Drewna i 5 Kamienia");
-                break;
-        }
+        return data != null && !string.IsNullOrEmpty(data.buildingName)
+            && string.Equals(data.buildingName, HouseBuildingName, System.StringComparison.OrdinalIgnoreCase);
+    }
 
-        // Zwr�� populacj�
-        Building[] allBuildings = FindObjectsOfType<Building>();
-        foreach (Building b in allBuildings)
+    // Aktualna liczba Domów w scenie (N).
+    private int CountHouses()
+    {
+        int count = 0;
+        Building[] all = FindObjectsOfType<Building>();
+        foreach (Building b in all)
         {
-            if (b.buildingName == type)
-            {
-                if (b.populationProvided > 0)
-                {
-                    PopulationManager.Instance.RemoveMaxPopulation(b.populationProvided);
-                }
-                if (b.populationRequired > 0)
-                {
-                    PopulationManager.Instance.FreePopulation(b.populationRequired);
-                }
-                break;
-            }
+            if (b != null && b.buildingData != null && IsHouse(b.buildingData))
+                count++;
         }
+        return count;
     }
 
-    // DEPRECATED - teraz używamy BuildingData.workersRequired
-    int GetWorkersNeeded(string type)
+    // Synchronizuje populację pochodzącą z Domów z modelem max(0,(N-2))*5.
+    // houseCount = liczba Domów PO operacji (stawianiu/usuwaniu).
+    // Nakłada tylko różnicę względem już naliczonej populacji z Domów,
+    // dzięki czemu place/remove pozostają spójne (suma = max(0,(N-2))*5).
+    private void SyncHousePopulation(int houseCount)
     {
-        Debug.LogWarning("GetWorkersNeeded jest deprecated - używaj BuildingData");
-        return 0;
+        if (PopulationManager.Instance == null) return;
+
+        if (houseCount < 0) houseCount = 0;
+        int desired = Mathf.Max(0, houseCount - HouseFreeCount) * HousePopulationPerExtraHouse;
+        int delta = desired - appliedHousePopulation;
+        if (delta == 0) return;
+
+        if (delta > 0)
+            PopulationManager.Instance.AddMaxPopulation(delta);
+        else
+            PopulationManager.Instance.RemoveMaxPopulation(-delta);
+
+        appliedHousePopulation = desired;
     }
 
     void PlaceCitadel()
@@ -395,27 +466,30 @@ public class BuildingSystem : MonoBehaviour
 
         Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);
 
+        // B1 fix: hovered cell = visual center; footprint origin = gridPos - gridSize/2
+        // (same convention as PlaceBuilding/UpdateGhostBuilding so check == reserve == sprite).
+        int originX = gridPos.x - citadelData.gridSize.x / 2;
+        int originY = gridPos.y - citadelData.gridSize.y / 2;
+
         // Sprawdź cały obszar Cytadeli (np. 3x3)
-        if (gridManager.AreCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize))
+        if (gridManager.AreCellsOccupied(originX, originY, citadelData.gridSize))
         {
             Debug.Log($"Obszar {citadelData.gridSize} zajęty!");
             return;
         }
 
-        // Użyj GridToWorld dla izometrycznej transformacji
-        int centerX = gridPos.x + citadelData.gridSize.x / 2;
-        int centerY = gridPos.y + citadelData.gridSize.y / 2;
-
-        Vector3 spawnPos = gridManager.GridToWorld(centerX, centerY);
-        Debug.Log($"🏰 Cytadela {citadelData.gridSize}: grid ({gridPos.x}, {gridPos.y}) → center ({centerX}, {centerY}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");
+        // Użyj GridToWorld dla izometrycznej transformacji (sprite centrowany na komórce pod kursorem)
+        Vector3 spawnPos = gridManager.GridToWorld(gridPos.x, gridPos.y);
+        Debug.Log($"🏰 Cytadela {citadelData.gridSize}: origin ({originX}, {originY}) → center ({gridPos.x}, {gridPos.y}) → world ({spawnPos.x:F2}, {spawnPos.y:F2})");
 
         GameObject buildingObj = Instantiate(buildingPrefab, spawnPos, Quaternion.identity);
 
         Building building = buildingObj.GetComponent<Building>();
-        building.Initialize(gridPos.x, gridPos.y, citadelData);
+        building.Initialize(originX, originY, citadelData);
 
         // Zajmij wszystkie komórki
-        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize, true);
+        gridManager.SetCellsOccupied(originX, originY, citadelData.gridSize, true);
+        GridManager.RaiseGridChanged();   // PATH-02: completeness (citadel placed before units usually move)
 
         // Przełącz tryb gry
         isPlacingCitadel = false;
@@ -453,15 +527,17 @@ public class BuildingSystem : MonoBehaviour
         // Przesuń ghost za myszą
         Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);
 
-        // Licz pozycję TAK SAMO jak przy stawianiu (używając GridToWorld)
-        int centerX = gridPos.x + currentBuildingData.gridSize.x / 2;
-        int centerY = gridPos.y + currentBuildingData.gridSize.y / 2;
-        Vector3 worldPos = gridManager.GridToWorld(centerX, centerY);
+        // Licz pozycję TAK SAMO jak przy stawianiu: sprite centrowany na komórce pod kursorem,
+        // footprint zakotwiczony w origin = gridPos - gridSize/2 (B1 fix — patrz PlaceBuilding).
+        int originX = gridPos.x - currentBuildingData.gridSize.x / 2;
+        int originY = gridPos.y - currentBuildingData.gridSize.y / 2;
+        Vector3 worldPos = gridManager.GridToWorld(gridPos.x, gridPos.y);
 
         ghostBuilding.transform.position = worldPos;
 
-        // Zmień kolor: zielony (wolne) lub czerwony (zajęte)
-        bool canPlace = !gridManager.AreCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize);
+        // Zmień kolor: zielony (wolne) lub czerwony (zajęte). Sprawdzamy ten sam footprint,
+        // nad którym rysowany jest sprite — więc czerwień pojawia się dokładnie tam, gdzie nakłada się na zajęte komórki.
+        bool canPlace = !gridManager.AreCellsOccupied(originX, originY, currentBuildingData.gridSize);
 
         // Sprawdź też czy to nie próba drugiej Cytadeli
         if (currentBuildingData.buildingName == "Cytadela" && citadelPlaced)
diff --git a/Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs b/Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs
index bb250dd..6d50d87 100644
--- a/Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs
+++ b/Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs
@@ -93,42 +93,42 @@ public class BuildingDataCreator : EditorWindow
         if (citadelSprite != null)
         {
             created += CreateAsset("Citadel", "Cytadela", citadelSprite,
-                new Vector2Int(3, 3), 0.8f, 0, 0, 10, 0, false);
+                new Vector2Int(3, 3), 0.8f, 0, 0, 10, false);
         }
 
         // Dom - 1x1, mały
         if (houseSprite != null)
         {
             created += CreateAsset("House", "Dom", houseSprite,
-                new Vector2Int(1, 1), 0.9f, 15, 10, 5, 0, true);
+                new Vector2Int(1, 1), 0.9f, 15, 10, 5, true);
         }
 
         // Pole Zboża - 2x1, prostokątne
         if (wheatFieldSprite != null)
         {
             created += CreateAsset("WheatField", "Pole Zboża", wheatFieldSprite,
-                new Vector2Int(2, 1), 0.9f, 5, 0, 0, 1, true, true, "zboze", 1, 5f);
+                new Vector2Int(2, 1), 0.9f, 5, 0, 0, true, true, "zboze", 1, 5f);
         }
 
         // Tartak - 2x2, średni
         if (sawmillSprite != null)
         {
             created += CreateAsset("Sawmill", "Tartak", sawmillSprite,
-                new Vector2Int(2, 2), 0.9f, 10, 0, 0, 2, true, true, "drewno", 1, 6f);
+                new Vector2Int(2, 2), 0.9f, 10, 0, 0, true, true, "drewno", 1, 6f);
         }
 
         // Kamieniołom - 2x2, średni
         if (quarrySprite != null)
         {
             created += CreateAsset("Quarry", "Kamieniołom", quarrySprite,
-                new Vector2Int(2, 2), 0.9f, 8, 0, 0, 3, true, true, "kamien", 1, 7f);
+                new Vector2Int(2, 2), 0.9f, 8, 0, 0, true, true, "kamien", 1, 7f);
         }
 
         // Zbieracze - 1x1, mały
         if (gatherersSprite != null)
         {
             created += CreateAsset("Gatherers", "Zbieracze", gatherersSprite,
-                new Vector2Int(1, 1), 0.9f, 6, 0, 0, 1, true, true, "jagody", 1, 4f);
+                new Vector2Int(1, 1), 0.9f, 6, 0, 0, true, true, "jagody", 1, 4f);
         }
 
         AssetDatabase.SaveAssets();
@@ -141,7 +141,7 @@ public class BuildingDataCreator : EditorWindow
     }
 
     int CreateAsset(string fileName, string buildingName, Sprite sprite, Vector2Int gridSize, float spriteScale,
-        int woodCost, int stoneCost, int populationProvided, int workersRequired, bool canBeDestroyed,
+        int woodCost, int stoneCost, int populationProvided, bool canBeDestroyed,
         bool isProducer = false, string producedResource = "", int productionAmount = 0, float productionInterval = 0f)
     {
         BuildingData data = ScriptableObject.CreateInstance<BuildingData>();
@@ -152,7 +152,6 @@ public class BuildingDataCreator : EditorWindow
         data.woodCost = woodCost;
         data.stoneCost = stoneCost;
         data.populationProvided = populationProvided;
-        data.workersRequired = workersRequired;
         data.canBeDestroyed = canBeDestroyed;
         data.isProducer = isProducer;
         data.producedResource = producedResource;
diff --git a/Assets/Scripts/Core/PopulationManager.cs b/Assets/Scripts/Core/PopulationManager.cs
index 86571b3..a81520d 100644
--- a/Assets/Scripts/Core/PopulationManager.cs
+++ b/Assets/Scripts/Core/PopulationManager.cs
@@ -7,8 +7,8 @@ public class PopulationManager : MonoBehaviour
 
     [Header("Population")]
     public int currentPopulation = 0;  // Wolna populacja
-    public int maxPopulation = 0;      // Maksymalna z budynk�w
-    public int usedPopulation = 0;     // Zaj�ta w budynkach produkcyjnych
+    public int maxPopulation = 0;      // Maksymalna z budynków
+    public int usedPopulation = 0;     // Zajęta w budynkach produkcyjnych
 
     [Header("Morale")]
     public float morale = 100f;        // 0-100%
@@ -16,6 +16,18 @@ public class PopulationManager : MonoBehaviour
     public event Action OnPopulationChanged;
     public event Action OnMoraleChanged;
 
+    // Phase 4 (D-03/D-06): liczniki ról + licznik rannych (additive).
+    // To tylko bookkeeping do wyświetlania — arytmetyka wolnej/zajętej puli zostaje
+    // w UsePopulation/FreePopulation (nietknięta).
+    private int warriorsCount = 0;
+    private int workersCount = 0;
+    private int injuredCount = 0;
+
+    public int Warriors => warriorsCount;            // przypisani jako wojownicy (Koszary)
+    public int Workers => workersCount;              // przypisani do budynków produkcyjnych
+    public int Unassigned => currentPopulation;      // wolni osadnicy
+    public int Injured => injuredCount;              // ranni, czekają na leczenie (Phase 4.1)
+
     void Awake()
     {
         if (Instance == null)
@@ -24,6 +36,17 @@ public class PopulationManager : MonoBehaviour
             Destroy(gameObject);
     }
 
+    void OnEnable()
+    {
+        // Phase 4 (D-06): śmierć jednostki nie-Enemy zasila licznik rannych. Symetryczne +=/-= (brak wycieku).
+        Unit.OnUnitDied += RegisterInjured;
+    }
+
+    void OnDisable()
+    {
+        Unit.OnUnitDied -= RegisterInjured;
+    }
+
     // === POPULACJA ===
 
     public void AddMaxPopulation(int amount)
@@ -68,6 +91,52 @@ public class PopulationManager : MonoBehaviour
         return currentPopulation >= amount;
     }
 
+    // === ROLE / RANNI (Phase 4 — additive, bez zmiany matematyki Use/Free) ===
+
+    public void RegisterAssigned(WorkerRole role)
+    {
+        if (role == WorkerRole.Warrior) warriorsCount++;
+        else workersCount++;
+        OnPopulationChanged?.Invoke();
+    }
+
+    public void RegisterUnassigned(WorkerRole role)
+    {
+        if (role == WorkerRole.Warrior)
+            warriorsCount = Mathf.Max(0, warriorsCount - 1);
+        else
+            workersCount = Mathf.Max(0, workersCount - 1);
+        OnPopulationChanged?.Invoke();
+    }
+
+    // D-06: zginęła jednostka nie-Enemy. Slot przepada (usedPopulation--), licznik roli spada,
+    // licznik rannych rośnie. currentPopulation NIE jest ruszane — ranni NIE wracają do puli wolnej
+    // w Phase 4 (Phase 4.1 robi leczenie/powrót).
+    public void RegisterInjured(WorkerRole role)
+    {
+        usedPopulation = Mathf.Max(0, usedPopulation - 1);
+        if (role == WorkerRole.Warrior)
+            warriorsCount = Mathf.Max(0, warriorsCount - 1);
+        else
+            workersCount = Mathf.Max(0, workersCount - 1);
+        injuredCount++;
+        OnPopulationChanged?.Invoke();
+        Debug.Log($"Osadnik ranny (ranni: {injuredCount})");
+    }
+
+    // Phase 4.1 (D-01): ranny wyleczony przez HealingManager wraca do WOLNEJ puli (nieprzypisany,
+    // mozna go znow przypisac gdziekolwiek). Odwrotnosc czesci RegisterInjured: licznik rannych spada,
+    // currentPopulation rosnie o 1. maxPopulation/usedPopulation NIE sa ruszane (slot juz przepadl przy
+    // RegisterInjured). Wolane DOKLADNIE raz na pacjenta przy progress01 >= 1 (brak podwojnego liczenia).
+    public void ReturnHealed()
+    {
+        if (injuredCount <= 0) return;   // guard: nigdy nie schodzimy ponizej 0 rannych
+        injuredCount--;
+        currentPopulation++;
+        OnPopulationChanged?.Invoke();
+        Debug.Log($"Osadnik wyleczony — wraca do puli (ranni: {injuredCount}, wolni: {currentPopulation})");
+    }
+
     // === MORALE ===
 
     public void ChangeMorale(float amount)
diff --git a/Assets/Scripts/Events/GameEventSystem.cs b/Assets/Scripts/Events/GameEventSystem.cs
index 019e1b9..e1cd64c 100644
--- a/Assets/Scripts/Events/GameEventSystem.cs
+++ b/Assets/Scripts/Events/GameEventSystem.cs
@@ -1,14 +1,26 @@
-using UnityEngine;
 using System;
+using System.Collections.Generic;
+using UnityEngine;
 
+/// <summary>
+/// Strategy event system. Concrete events (DroughtEvent, future RaidEvent) live in activeEvents Dictionary.
+/// EVT-06 (single active event) enforced in StartEvent. Legacy fields kept as computed properties
+/// so ProductionBuilding / EventTimerDisplay / GameScene.unity button binding keep working unchanged.
+/// </summary>
 public class GameEventSystem : MonoBehaviour
 {
     public static GameEventSystem Instance { get; private set; }
 
-    [Header("Current Event")]
-    public bool isEventActive = false;
-    public string currentEventName = "";
-    public float eventTimeRemaining = 0f;
+    // === NEW Strategy storage ===
+    private readonly Dictionary<Type, BaseGameEvent> activeEvents = new Dictionary<Type, BaseGameEvent>();
+
+    [Header("Current Event (legacy — kept for compat; computed at runtime)")]
+    // NOTE: these are READ-ONLY computed properties. Inspector serialized values from the old scene file
+    // (isEventActive: 0, currentEventName: "", eventTimeRemaining: 0) become orphaned no-op values —
+    // safe per RESEARCH.md §"Runtime State Inventory".
+    public bool isEventActive => activeEvents.Count > 0;
+    public string currentEventName => GetActiveDisplayName();
+    public float eventTimeRemaining => GetActiveTimeRemaining();
 
     public event Action OnEventStarted;
     public event Action OnEventEnded;
@@ -24,49 +36,91 @@ public class GameEventSystem : MonoBehaviour
 
     void Update()
     {
-        if (isEventActive)
+        // EVT-06: at most one event active — but iterate safely in case future changes allow more.
+        BaseGameEvent toEnd = null;
+        foreach (var ev in activeEvents.Values)
         {
-            eventTimeRemaining -= Time.deltaTime;
+            ev.Tick(Time.deltaTime);
             OnEventTick?.Invoke();
-
-            if (eventTimeRemaining <= 0f)
-            {
-                EndEvent();
-            }
+            if (ev.IsFinished) { toEnd = ev; break; }
         }
+        if (toEnd != null)
+            EndEventInternal(toEnd.GetType());
     }
 
-    public void StartDrought()
+    // === NEW generic API ===
+
+    /// <summary>
+    /// Start an event of type T. Returns false if another event is already active (EVT-06).
+    /// Emits the SAME log content as the original hardcoded StartDrought() to preserve UX:
+    /// "SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty." for DroughtEvent.
+    /// For other future events, emits "$"{DisplayName} rozpoczęta!"".
+    /// </summary>
+    public bool StartEvent<T>() where T : BaseGameEvent, new()
     {
-        if (isEventActive)
+        if (activeEvents.Count > 0)
         {
-            Debug.LogWarning("Zdarzenie ju� aktywne!");
-            return;
+            Debug.LogWarning("Zdarzenie już aktywne!");
+            return false;
         }
 
-        isEventActive = true;
-        currentEventName = "Susza";
-        eventTimeRemaining = 120f; // 2 minuty = 120 sekund
+        T newEvent = new T();
+        activeEvents[typeof(T)] = newEvent;
+        newEvent.Start();
+
+        // Preserve EXACT legacy Susza log content; for any other event use generic format.
+        if (newEvent is DroughtEvent)
+            Debug.Log("SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.");
+        else
+            Debug.Log($"{newEvent.DisplayName} rozpoczęta!");
 
-        Debug.Log("SUSZA rozpocz�ta! Pole Zbo�a i Zbieracze nie produkuj� przez 2 minuty.");
         OnEventStarted?.Invoke();
+        return true;
     }
 
-    void EndEvent()
+    public void EndEvent<T>() where T : BaseGameEvent => EndEventInternal(typeof(T));
+
+    void EndEventInternal(Type t)
     {
-        Debug.Log($"{currentEventName} zako�czona!");
+        if (activeEvents.TryGetValue(t, out var ev))
+        {
+            ev.End();
+            Debug.Log($"{ev.DisplayName} zakończona!");
+            activeEvents.Remove(t);
+            OnEventEnded?.Invoke();
+        }
+    }
 
-        isEventActive = false;
-        currentEventName = "";
-        eventTimeRemaining = 0f;
+    public bool IsActive<T>() where T : BaseGameEvent => activeEvents.ContainsKey(typeof(T));
 
-        OnEventEnded?.Invoke();
-    }
+    public T GetActive<T>() where T : BaseGameEvent
+        => activeEvents.TryGetValue(typeof(T), out var ev) ? (T)ev : null;
+
+    // === LEGACY compatibility wrappers ===
+
+    /// <summary>Kept for GameScene.unity:4133-4134 UnityEvent button binding — DO NOT rename.</summary>
+    public void StartDrought() => StartEvent<DroughtEvent>();
 
+    /// <summary>Used by EventTimerDisplay.cs:44 — formats remaining time as "mm:ss".</summary>
     public string GetEventTimerText()
     {
-        int minutes = Mathf.FloorToInt(eventTimeRemaining / 60f);
-        int seconds = Mathf.FloorToInt(eventTimeRemaining % 60f);
+        float remaining = GetActiveTimeRemaining();
+        int minutes = Mathf.FloorToInt(remaining / 60f);
+        int seconds = Mathf.FloorToInt(remaining % 60f);
         return $"{minutes:00}:{seconds:00}";
     }
-}
\ No newline at end of file
+
+    // === Internal helpers ===
+
+    string GetActiveDisplayName()
+    {
+        foreach (var ev in activeEvents.Values) return ev.DisplayName;
+        return "";
+    }
+
+    float GetActiveTimeRemaining()
+    {
+        foreach (var ev in activeEvents.Values) return ev.TimeRemaining;
+        return 0f;
+    }
+}
diff --git a/Assets/Scripts/Grid/GridManager.cs b/Assets/Scripts/Grid/GridManager.cs
index 616e04a..f038e33 100644
--- a/Assets/Scripts/Grid/GridManager.cs
+++ b/Assets/Scripts/Grid/GridManager.cs
@@ -1,7 +1,17 @@
 using UnityEngine;
+using System;
+using System.Collections.Generic;
 
 public class GridManager : MonoBehaviour
 {
+    public static GridManager Instance { get; private set; }
+
+    /// <summary>Raised after the walkable grid changes (building placed/removed). Units re-path (D-05/PATH-02).</summary>
+    public static event Action OnGridChanged;
+
+    /// <summary>Call AFTER occupancy is updated (SetCellsOccupied) so subscribers see fresh state (Pitfall 6).</summary>
+    public static void RaiseGridChanged() => OnGridChanged?.Invoke();
+
     [Header("Grid Settings")]
     [SerializeField] private int gridWidth = 50;
     [SerializeField] private int gridHeight = 50;
@@ -11,6 +21,15 @@ public class GridManager : MonoBehaviour
     [SerializeField] private bool drawIsometricGrid = true; // Izometryczna siatka (diamenty)
 
     private bool[,] occupiedCells;
+    private Dictionary<Vector2Int, Unit> unitOccupancy = new Dictionary<Vector2Int, Unit>();
+
+    void Awake()
+    {
+        if (Instance == null)
+            Instance = this;
+        else
+            Destroy(gameObject);
+    }
 
     void Start()
     {
@@ -174,4 +193,28 @@ public class GridManager : MonoBehaviour
     {
         return gridHeight;
     }
-}
\ No newline at end of file
+
+    // === Unit occupancy tracking (UNIT-05) — separate from building occupiedCells ===
+
+    public void RegisterUnit(Unit u, Vector2Int cell)
+    {
+        if (unitOccupancy.ContainsKey(cell))
+            Debug.LogWarning($"Komórka ({cell.x},{cell.y}) już zajęta przez jednostkę — nadpisuję");
+        unitOccupancy[cell] = u;
+    }
+
+    public void UnregisterUnit(Vector2Int cell)
+    {
+        unitOccupancy.Remove(cell);
+    }
+
+    public bool IsCellOccupiedByUnit(Vector2Int cell)
+    {
+        return unitOccupancy.ContainsKey(cell);
+    }
+
+    public Unit GetUnitAt(Vector2Int cell)
+    {
+        return unitOccupancy.TryGetValue(cell, out var u) ? u : null;
+    }
+}
diff --git a/Assets/Scripts/Production/ProductionBuilding.cs b/Assets/Scripts/Production/ProductionBuilding.cs
index 622e736..cc78444 100644
--- a/Assets/Scripts/Production/ProductionBuilding.cs
+++ b/Assets/Scripts/Production/ProductionBuilding.cs
@@ -9,62 +9,56 @@ public class ProductionBuilding : MonoBehaviour
 
     private float productionTimer = 0f;
     private bool isProducing = false;
-    private bool hasAssignedWorkers = false;
 
     public void StartProduction()
     {
         isProducing = true;
         productionTimer = 0f;
-        Debug.Log($"{gameObject.name} rozpocz�� produkcj� {producedResource}");
-    }
-
-    public void AssignWorkers()
-    {
-        hasAssignedWorkers = true;
+        Debug.Log($"{gameObject.name} rozpoczął produkcję {producedResource}");
     }
 
     void Update()
     {
         if (!isProducing) return;
 
-        // Sprawd� czy jest Susza i budynek jest podatny
-        if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
+        // Noc: cała produkcja stoi (WORKFLOW-04 — slice Phase 11; korzysta z DayNightCycle.IsNight z Phase 10)
+        if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight)
+            return;
+
+        // Phase 6 (DEF-04): cała produkcja stoi przez CAŁY Najazd. Cywile są schowani (hide) albo bronią
+        // (defend) — w obu przypadkach NIE pracują, więc symetrycznie do Suszy/nocy pauzujemy wszystkich
+        // producentów. Po raidzie IsActive<RaidEvent>()==false + powrót cywili (ActivateOne) wznawia produkcję.
+        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>())
+            return;
+
+        // Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)
+        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<DroughtEvent>())
         {
-            if (GameEventSystem.Instance.currentEventName == "Susza")
+            // Pole Zboża i Zbieracze nie produkują podczas Suszy
+            if (producedResource == "zboze" || producedResource == "jagody")
             {
-                // Pole Zbo�a i Zbieracze nie produkuj� podczas Suszy
-                if (producedResource == "zboze" || producedResource == "jagody")
-                {
-                    return; // Nie produkuj
-                }
+                return; // Nie produkuj
             }
         }
 
-        // Sprawd� czy budynek ma przypisanych pracownik�w
-        Building building = GetComponent<Building>();
-        if (building != null && building.populationRequired > 0)
+        // Phase 4 (D-01/D-02): ręczne przypisanie zamiast auto-assign.
+        // Phase 4.2 (D-05): produkcja zależy od ActiveWorkers (slotów które FAKTYCZNIE produkują —
+        // po dojściu fizycznego osadnika). Przy instantActivate / braku SettlerRegistry
+        // ActiveWorkers == assignedWorkers, więc zachowanie Phase 4 jest identyczne.
+        WorkerSlots slots = GetComponent<WorkerSlots>();
+        if (slots == null || slots.ActiveWorkers <= 0)
         {
-            if (!hasAssignedWorkers)
-            {
-                // Spr�buj przypisa� pracownik�w je�li s� dost�pni
-                if (PopulationManager.Instance.HasFreePopulation(building.populationRequired))
-                {
-                    if (PopulationManager.Instance.UsePopulation(building.populationRequired))
-                    {
-                        hasAssignedWorkers = true;
-                        Debug.Log($"{gameObject.name} otrzyma� {building.populationRequired} pracownik�w!");
-                    }
-                }
-                else
-                {
-                    return; // Brak pracownik�w, czekaj
-                }
-            }
+            productionTimer = 0f;   // brak aktywnych pracowników → zatrzymaj/zeruj timer
+            return;
         }
 
+        // D-02: produkcja skaluje się liniowo z liczbą aktywnych pracowników (placeholder; balans w Phase 13).
+        // effectiveInterval = productionInterval / ActiveWorkers → więcej pracowników = szybciej.
+        float effectiveInterval = productionInterval / Mathf.Max(1, slots.ActiveWorkers);
+
         productionTimer += Time.deltaTime;
 
-        if (productionTimer >= productionInterval)
+        if (productionTimer >= effectiveInterval)
         {
             Produce();
             productionTimer = 0f;
@@ -74,6 +68,6 @@ public class ProductionBuilding : MonoBehaviour
     void Produce()
     {
         ResourceManager.Instance.AddResource(producedResource, productionAmount);
-        Debug.Log($"{gameObject.name} wyprodukowa� {productionAmount} {producedResource}");
+        Debug.Log($"{gameObject.name} wyprodukował {productionAmount} {producedResource}");
     }
-}
\ No newline at end of file
+}
diff --git a/Assets/Scripts/UI/EventTimerDisplay.cs b/Assets/Scripts/UI/EventTimerDisplay.cs
index e6103f4..ed74e22 100644
--- a/Assets/Scripts/UI/EventTimerDisplay.cs
+++ b/Assets/Scripts/UI/EventTimerDisplay.cs
@@ -1,57 +1,46 @@
 using UnityEngine;
 using TMPro;
 
+/// <summary>
+/// HUD timer aktywnego zdarzenia. FIX (2026-05-30): wcześniej hardkodował "SUSZA {s}s (brak produkcji!)"
+/// dla KAŻDEGO eventu → przy Najeździe pokazywał błędnie "SUSZA" + countdown 9999s (raid nie ma timera,
+/// kończy się gdy wrogowie martwi). Teraz rozróżnia typ zdarzenia po DisplayName:
+///   • Susza  → "Susza {s}s (brak produkcji!)" (ma realny timer 120s + pauzuje produkcję),
+///   • Najazd → "NAJAZD!" (bez countdownu — kończy się po pokonaniu wrogów, nie po czasie),
+///   • inne   → "{Nazwa}".
+/// </summary>
 public class EventTimerDisplay : MonoBehaviour
 {
     [SerializeField] private TextMeshProUGUI timerText;
-    [SerializeField] private GameObject timerPanel;
 
-    void Start()
+    void Update()
     {
-        if (GameEventSystem.Instance != null)
+        if (GameEventSystem.Instance == null || timerText == null) return;
+
+        if (!GameEventSystem.Instance.isEventActive)
         {
-            GameEventSystem.Instance.OnEventStarted += ShowTimer;
-            GameEventSystem.Instance.OnEventEnded += HideTimer;
+            timerText.gameObject.SetActive(false);
+            return;
         }
 
-        HideTimer();
-    }
+        string name = GameEventSystem.Instance.currentEventName; // "Susza" / "Najazd" / ...
 
-    void Update()
-    {
-        if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
+        if (name == "Najazd")
         {
-            UpdateTimerText();
+            // Raid nie ma sensownego countdownu (Duration 9999, kończy się przy kill-all).
+            timerText.text = "NAJAZD!";
         }
-    }
-
-    void ShowTimer()
-    {
-        if (timerPanel != null)
-            timerPanel.SetActive(true);
-    }
-
-    void HideTimer()
-    {
-        if (timerPanel != null)
-            timerPanel.SetActive(false);
-    }
-
-    void UpdateTimerText()
-    {
-        if (timerText != null)
+        else if (name == "Susza")
         {
-            string timeStr = GameEventSystem.Instance.GetEventTimerText();
-            timerText.text = $"SUSZA {timeStr} (brak produkcji!)";
+            int sekundy = Mathf.CeilToInt(GameEventSystem.Instance.eventTimeRemaining);
+            timerText.text = $"Susza {sekundy}s (brak produkcji!)";
         }
-    }
-
-    void OnDestroy()
-    {
-        if (GameEventSystem.Instance != null)
+        else
         {
-            GameEventSystem.Instance.OnEventStarted -= ShowTimer;
-            GameEventSystem.Instance.OnEventEnded -= HideTimer;
+            int sekundy = Mathf.CeilToInt(GameEventSystem.Instance.eventTimeRemaining);
+            timerText.text = sekundy > 0 ? $"{name} {sekundy}s" : name;
         }
+
+        timerText.gameObject.SetActive(true);
     }
-}
\ No newline at end of file
+}

```
