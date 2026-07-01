using UnityEngine;

public class Building : MonoBehaviour
{
    [Header("Building Data")]
    public BuildingData buildingData;

    [Header("Grid Position")]
    public int gridX;
    public int gridY;
    public Vector2Int gridSize = new Vector2Int(1, 1);

    [Header("Population (deprecated - używaj buildingData)")]
    public int populationProvided = 0;

    [Header("Legacy")]
    public string buildingName = "Building";

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Nowa metoda - inicjalizacja z BuildingData
    public void Initialize(int x, int y, BuildingData data)
    {
        gridX = x;
        gridY = y;
        buildingData = data;

        if (data != null)
        {
            buildingName = data.buildingName;
            gridSize = data.gridSize;
            populationProvided = data.populationProvided;

            if (spriteRenderer != null && data.sprite != null)
            {
                spriteRenderer.sprite = data.sprite;
                spriteRenderer.color = Color.white;

                // Sprawdź pivot sprite'a
                Vector2 pivot = data.sprite.pivot;
                Vector2 textureSize = new Vector2(data.sprite.texture.width, data.sprite.texture.height);
                Vector2 pivotNormalized = new Vector2(pivot.x / textureSize.x, pivot.y / textureSize.y);

                Debug.Log($"🎨 Sprite '{data.sprite.name}': pivot = ({pivot.x}, {pivot.y}), rozmiar = ({textureSize.x}, {textureSize.y}), pivot% = ({pivotNormalized.x:F2}, {pivotNormalized.y:F2})");

                if (Mathf.Abs(pivotNormalized.x - 0.5f) > 0.1f || Mathf.Abs(pivotNormalized.y - 0.5f) > 0.1f)
                {
                    Debug.LogWarning($"⚠️ Sprite '{data.sprite.name}' ma pivot NIE W CENTRUM! To powoduje źle centrowanie. Ustaw pivot na Center w Sprite Editor.");
                }

                // Użyj spriteScale z BuildingData
                float baseScale = Mathf.Max(gridSize.x, gridSize.y);
                transform.localScale = Vector3.one * baseScale * data.spriteScale;
            }

            // Phase 3 (D-05 / CIT-01): combat buildings (maxHP > 0, e.g. Cytadela=150) get a Health
            // component seeded to maxHP. Non-combat buildings (maxHP == 0) are unchanged.
            // Phase 3 only READS these values — the Citadel is not attacked until Phase 5 (CIT-02).
            if (data.maxHP > 0)
            {
                Health health = GetComponent<Health>();
                if (health == null) health = gameObject.AddComponent<Health>();
                health.Configure(data.maxHP);
            }

            // Phase 4 (D-01/D-04): work buildings (maxWorkers > 0) get a WorkerSlots component
            // seeded from BuildingData. Role = Warrior for Koszary (isBarracks), else Worker.
            // Mirrors the Health-attach pattern above. No auto-assign — the player assigns manually.
            if (data.maxWorkers > 0)
            {
                WorkerSlots slots = GetComponent<WorkerSlots>();
                if (slots == null) slots = gameObject.AddComponent<WorkerSlots>();
                slots.Configure(data.maxWorkers, data.isBarracks ? WorkerRole.Warrior : WorkerRole.Worker);

                // Phase 12 (TRAIN-01/02): Koszary (isBarracks) dostaja KoszaryTraining (trening w czasie).
                // Mirror konwencji additive-attach Health/WorkerSlots. Budynki produkcyjne go NIE dostaja.
                if (data.isBarracks && GetComponent<KoszaryTraining>() == null)
                    gameObject.AddComponent<KoszaryTraining>();
            }
        }
    }

    /// <summary>
    /// Phase 4.2 (04.2-03): komorka "wejscia" do ktorej idzie osadnik (pracownik). Budynki zajmuja
    /// swoje komorki (IsCellOccupied), wiec osadnik nie moze stanac NA budynku — szukamy najblizszej
    /// wolnej (nie zajetej przez budynek; IsCellOccupied tez odsiewa poza-mapowe) komorki wokol footprintu.
    /// Fallback: wlasna komorka (Pathfinder nearest-reachable i tak zatrzyma osadnika obok).
    /// </summary>
    public Vector2Int GetEntranceCell()
    {
        return FindAdjacentWalkable() ?? new Vector2Int(gridX, gridY);
    }

    // === Phase 4.2 (04.2-05) — housing sloty. TYLKO Dom jest mieszkaniem. ===
    private int housingOccupied = 0;

    /// <summary>
    /// Ilu osadnikow ten budynek mosci jako "dom". FIX (2026-05-30): TYLKO budynek o nazwie "Dom"
    /// (pojemnosc 5). Wczesniej = populationProvided dla KAZDEGO budynku → Cytadela (populationProvided=10)
    /// byla traktowana jak dom na 10 osob i wszyscy w niej "mieszkali". Cytadela DAJE populacje, ale NIE
    /// jest mieszkaniem (0 miejsc). Inne budynki produkcyjne tez 0. Pojemnosc Domu z BuildingData.populationProvided
    /// (House.asset=5), ale gated nazwa "Dom".
    /// </summary>
    private const int HousePerBuildingCapacity = 5;
    public int HousingCapacity => (buildingData != null && buildingData.buildingName == "Dom")
        ? (populationProvided > 0 ? populationProvided : HousePerBuildingCapacity)
        : 0;

    /// <summary>Wolne sloty mieszkalne.</summary>
    public int HousingFree => Mathf.Max(0, HousingCapacity - housingOccupied);

    /// <summary>Sprobuj zajac slot mieszkalny dla osadnika. true gdy byl wolny.</summary>
    public bool TryClaimHousing()
    {
        if (HousingFree <= 0) return false;
        housingOccupied++;
        return true;
    }

    /// <summary>Zwolnij slot mieszkalny (osadnik zginal/odszedl).</summary>
    public void ReleaseHousing()
    {
        if (housingOccupied > 0) housingOccupied--;
    }

    /// <summary>
    /// Komorka przy domu, gdzie osadnik staje gdy "jest w domu" (noc/wolny). Reuzywa GetEntranceCell
    /// (najblizsza wolna komorka wokol footprintu). Rzeczywisty spawn rozklada osadnikow po spirali
    /// (SettlerRegistry) — to jest punkt zborny dla ReturnHome.
    /// </summary>
    public Vector2Int GetHomeStandCell()
    {
        return GetEntranceCell();
    }

    /// <summary>Najblizsza wolna komorka wokol footprintu (ring), lub null gdy brak.</summary>
    protected Vector2Int? FindAdjacentWalkable()
    {
        var grid = GridManager.Instance;
        if (grid == null) return null;

        int sizeX = Mathf.Max(1, gridSize.x);
        int sizeY = Mathf.Max(1, gridSize.y);
        // ring tuz wokol prostokatnego footprintu [gridX..gridX+sizeX-1] x [gridY..gridY+sizeY-1]
        for (int x = gridX - 1; x <= gridX + sizeX; x++)
        {
            for (int y = gridY - 1; y <= gridY + sizeY; y++)
            {
                // pomin wnetrze footprintu
                bool insideX = x >= gridX && x <= gridX + sizeX - 1;
                bool insideY = y >= gridY && y <= gridY + sizeY - 1;
                if (insideX && insideY) continue;

                // IsCellOccupied zwraca true takze dla komorek poza mapa (guard granic) — odsiewa oba.
                if (grid.IsCellOccupied(x, y)) continue;
                return new Vector2Int(x, y);
            }
        }
        return null;
    }

    // Stara metoda - backward compatibility
    public void Initialize(int x, int y, Sprite sprite)
    {
        gridX = x;
        gridY = y;

        if (spriteRenderer != null && sprite != null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
        }
    }
}
