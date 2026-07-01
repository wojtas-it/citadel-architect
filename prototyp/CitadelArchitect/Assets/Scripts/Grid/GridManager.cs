using UnityEngine;

public class GridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int gridWidth = 50;
    [SerializeField] private int gridHeight = 50;
    [SerializeField] private float cellSize = 1f;

    [Header("Debug")]
    [SerializeField] private bool drawIsometricGrid = true; // Izometryczna siatka (diamenty)

    private bool[,] occupiedCells;

    void Start()
    {
        occupiedCells = new bool[gridWidth, gridHeight];

        if (drawIsometricGrid)
        {
            DrawIsometricGrid();
        }

        // Ustaw boundy kamery
        CameraController camController = Camera.main.GetComponent<CameraController>();
        if (camController != null)
        {
            camController.SetBounds(gridWidth * cellSize, gridHeight * cellSize);
        }
    }

    void DrawIsometricGrid()
    {
        GameObject gridContainer = new GameObject("GridLines");
        gridContainer.transform.parent = transform;

        // Rysuj diamenty izometryczne dla ka�dej kom�rki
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

        return new Vector2Int(-1, -1); // Poza siatk�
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
}