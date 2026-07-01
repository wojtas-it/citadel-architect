using UnityEngine;
using System;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    /// <summary>Raised after the walkable grid changes (building placed/removed). Units re-path (D-05/PATH-02).</summary>
    public static event Action OnGridChanged;

    /// <summary>Call AFTER occupancy is updated (SetCellsOccupied) so subscribers see fresh state (Pitfall 6).</summary>
    public static void RaiseGridChanged() => OnGridChanged?.Invoke();

    [Header("Grid Settings")]
    // P2a: domyslna mapa 100x100 (z wildernessem na obrzezu). UWAGA: w scenie GridManager ma te pola
    // zserializowane (Inspector nadpisuje kod) - patrz UNITY STEPS w P2a-wilderness-SUMMARY: ustaw Width=Height=100.
    [SerializeField] private int gridWidth = 100;
    [SerializeField] private int gridHeight = 100;
    [SerializeField] private float cellSize = 1f;

    [Header("Wilderness (P2a)")]
    // Auto-bootstrap warstwy dziczy (lasy/gory na obrzezu) po zbudowaniu siatki. Patrz WildernessTerrain.
    [SerializeField] private bool generateWilderness = true;

    [Header("Debug")]
    [SerializeField] private bool drawIsometricGrid = true; // Izometryczna siatka (diamenty)
    [Tooltip("Klawisz włączający/wyłączający podświetlenie siatki w trakcie gry.")]
    [SerializeField] private KeyCode toggleGridKey = KeyCode.G;

    private bool[,] occupiedCells;
    private Dictionary<Vector2Int, Unit> unitOccupancy = new Dictionary<Vector2Int, Unit>();
    private GameObject gridLinesContainer;   // kontener linii siatki - przelaczany klawiszem toggleGridKey

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        occupiedCells = new bool[gridWidth, gridHeight];

        if (drawIsometricGrid)
        {
            DrawIsometricGrid();
        }

        // Ustaw boundy kamery z PRAWDZIWEGO zasiegu izometrycznego planszy (diament wychodzi w ujemne X).
        // Rogi: (0,0)->(0,0); (W-1,0)->(+(W-1)*cs*0.5, ...); (0,H-1)->(-(H-1)*cs*0.5, ...); maxY w (W-1,H-1).
        CameraController camController = Camera.main.GetComponent<CameraController>();
        if (camController != null)
        {
            float halfX = cellSize * 0.5f;
            float minXb = -(gridHeight - 1) * halfX;            // lewy rog diamentu
            float maxXb = (gridWidth - 1) * halfX;              // prawy rog diamentu
            float minYb = 0f;                                   // dolny rog (0,0)
            float maxYb = (gridWidth - 1 + gridHeight - 1) * cellSize * 0.25f; // gorny rog
            camController.SetBounds(minXb, maxXb, minYb, maxYb);
        }

        // P2a: zbuduj warstwe dziczy (lasy/gory na obrzezu) PO utworzeniu occupiedCells, by gory
        // mogly oznaczyc komorki jako zajete (Pathfinder routuje wokol nich przez IsCellOccupied).
        if (generateWilderness)
        {
            WildernessTerrain wild = GetComponent<WildernessTerrain>();
            if (wild == null)
                wild = gameObject.AddComponent<WildernessTerrain>();
            wild.Generate(this);
        }
    }

    void Update()
    {
        // Toggle podswietlenia siatki w trakcie rozgrywki (klawisz G domyslnie).
        if (Input.GetKeyDown(toggleGridKey) && gridLinesContainer != null)
            gridLinesContainer.SetActive(!gridLinesContainer.activeSelf);
    }

    void DrawIsometricGrid()
    {
        GameObject gridContainer = new GameObject("GridLines");
        gridContainer.transform.parent = transform;
        gridLinesContainer = gridContainer;   // zapamietaj do przelaczania klawiszem

        // Rysuj diamenty izometryczne dla kazdej komorki
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                DrawDiamond(x, y, gridContainer.transform);
            }
        }
    }

    void DrawDiamond(int gridX, int gridY, Transform parent)
    {
        // Środek komórki (izometryczny)
        Vector3 center = GridToWorld(gridX, gridY);

        // 4 rogi diamentu w izometrii 2:1
        // Szerokość = cellSize, Wysokość = cellSize * 0.5
        Vector3 top = center + new Vector3(0, cellSize * 0.25f, 0);
        Vector3 right = center + new Vector3(cellSize * 0.5f, 0, 0);
        Vector3 bottom = center + new Vector3(0, -cellSize * 0.25f, 0);
        Vector3 left = center + new Vector3(-cellSize * 0.5f, 0, 0);

        // Rysuj 4 krawędzie diamentu
        CreateLine(top, right, parent);
        CreateLine(right, bottom, parent);
        CreateLine(bottom, left, parent);
        CreateLine(left, top, parent);
    }

    void CreateLine(Vector3 start, Vector3 end, Transform parent)
    {
        GameObject lineObj = new GameObject("GridLine");
        lineObj.transform.parent = parent;

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = Color.white;
        lr.endColor = Color.white;
        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.sortingOrder = -1;
    }

    public bool IsCellOccupied(int x, int y)
    {
        if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
            return true;
        return occupiedCells[x, y];
    }

    public void SetCellOccupied(int x, int y, bool occupied)
    {
        if (x >= 0 && x < gridWidth && y >= 0 && y < gridHeight)
            occupiedCells[x, y] = occupied;
    }

    // Sprawdź czy cały obszar (x, y) do (x+size.x, y+size.y) jest wolny
    public bool AreCellsOccupied(int startX, int startY, Vector2Int size)
    {
        for (int x = startX; x < startX + size.x; x++)
        {
            for (int y = startY; y < startY + size.y; y++)
            {
                if (IsCellOccupied(x, y))
                    return true; // Przynajmniej jedna komórka zajęta
            }
        }
        return false; // Wszystkie wolne
    }

    // Zajmij/zwolnij cały obszar
    public void SetCellsOccupied(int startX, int startY, Vector2Int size, bool occupied)
    {
        for (int x = startX; x < startX + size.x; x++)
        {
            for (int y = startY; y < startY + size.y; y++)
            {
                SetCellOccupied(x, y, occupied);
            }
        }
    }

    // === IZOMETRYCZNA KONWERSJA (2:1 jak Age of Empires) ===

    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        // Odwrotna transformacja izometryczna
        // worldX = (gridX - gridY) * cellSize * 0.5
        // worldY = (gridX + gridY) * cellSize * 0.25

        float tileWidth = cellSize;
        float tileHeight = cellSize * 0.5f; // Proporcja 2:1

        int x = Mathf.RoundToInt((worldPos.x / tileWidth) + (worldPos.y / tileHeight));
        int y = Mathf.RoundToInt((worldPos.y / tileHeight) - (worldPos.x / tileWidth));

        return new Vector2Int(x, y);
    }

    public Vector3 GridToWorld(int x, int y)
    {
        // Izometryczna transformacja (2:1 North-East)
        // Środek komórki
        float worldX = (x - y) * cellSize * 0.5f;
        float worldY = (x + y) * cellSize * 0.25f;

        return new Vector3(worldX, worldY, 0);
    }

    public Vector2Int ScreenToGrid(Vector3 screenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        Plane groundPlane = new Plane(Vector3.forward, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPoint = ray.GetPoint(distance);
            return WorldToGrid(worldPoint);
        }

        return new Vector2Int(-1, -1); // Poza siatka
    }

    public float GetCellSize()
    {
        return cellSize;
    }

    public int GetGridWidth()
    {
        return gridWidth;
    }

    public int GetGridHeight()
    {
        return gridHeight;
    }

    // === Unit occupancy tracking (UNIT-05) — separate from building occupiedCells ===

    public void RegisterUnit(Unit u, Vector2Int cell)
    {
        if (unitOccupancy.ContainsKey(cell))
            Debug.LogWarning($"Komórka ({cell.x},{cell.y}) już zajęta przez jednostkę — nadpisuję");
        unitOccupancy[cell] = u;
    }

    public void UnregisterUnit(Vector2Int cell)
    {
        unitOccupancy.Remove(cell);
    }

    public bool IsCellOccupiedByUnit(Vector2Int cell)
    {
        return unitOccupancy.ContainsKey(cell);
    }

    public Unit GetUnitAt(Vector2Int cell)
    {
        return unitOccupancy.TryGetValue(cell, out var u) ? u : null;
    }
}
