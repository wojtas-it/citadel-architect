using UnityEngine;
using UnityEngine.UI;

public class GridDebugDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;

    [Header("Debug UI")]
    [SerializeField] private Text debugText;
    [SerializeField] private bool showGridLines = false; // Wyłączone - używamy izometrycznej siatki z GridManager
    [SerializeField] private Color gridColor = new Color(0, 1, 0, 0.3f); // Zielony, przezroczysty
    [SerializeField] private bool showCellMarker = false; // Pokaż marker środka komórki (wyłączone, mamy ghost preview)

    private GameObject gridLinesContainer;
    private GameObject cellMarker;

    void Start()
    {
        if (gridManager == null)
            gridManager = FindFirstObjectByType<GridManager>();

        // Stwórz UI text jeśli nie ma
        if (debugText == null)
        {
            CreateDebugUI();
        }

        // Zielona siatka wyłączona - używamy izometrycznej białej siatki z GridManager
        // if (showGridLines)
        // {
        //     DrawDebugGrid();
        // }

        if (showCellMarker)
        {
            CreateCellMarker();
        }
    }

    void Update()
    {
        // Pokaż pozycję myszy na siatce
        if (debugText != null && gridManager != null)
        {
            Vector2Int gridPos = gridManager.ScreenToGrid(Input.mousePosition);
            Vector3 worldPos = gridManager.GridToWorld(gridPos.x, gridPos.y);

            // Raycast do ściany pozycji
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Plane groundPlane = new Plane(Vector3.forward, Vector3.zero);
            Vector3 actualWorldPos = Vector3.zero;
            if (groundPlane.Raycast(ray, out float distance))
            {
                actualWorldPos = ray.GetPoint(distance);
            }

            bool isOccupied = gridManager.IsCellOccupied(gridPos.x, gridPos.y);
            string occupiedText = isOccupied ? "<color=red>ZAJĘTA</color>" : "<color=green>WOLNA</color>";

            debugText.text = $"Grid: ({gridPos.x}, {gridPos.y})\n" +
                           $"Centrum komórki: ({worldPos.x:F2}, {worldPos.y:F2})\n" +
                           $"Mysz (world): ({actualWorldPos.x:F2}, {actualWorldPos.y:F2})\n" +
                           $"Status: {occupiedText}";

            // Przesuń marker na środek komórki
            if (cellMarker != null)
            {
                cellMarker.transform.position = new Vector3(worldPos.x, worldPos.y, -1f);

                // Zmień kolor markera w zależności od statusu
                SpriteRenderer sr = cellMarker.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = isOccupied ? new Color(1, 0, 0, 0.5f) : new Color(0, 1, 0, 0.5f);
                }
            }
        }
    }

    void CreateDebugUI()
    {
        // Stwórz Canvas jeśli nie ma
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("DebugCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // Stwórz Text w prawym dolnym rogu
        GameObject textObj = new GameObject("GridDebugText");
        textObj.transform.SetParent(canvas.transform, false);

        debugText = textObj.AddComponent<Text>();
        debugText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        debugText.fontSize = 16;
        debugText.color = Color.white;
        debugText.alignment = TextAnchor.LowerRight;
        debugText.supportRichText = true;

        // Pozycja w prawym dolnym rogu
        RectTransform rectTransform = textObj.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(1, 0);
        rectTransform.anchorMax = new Vector2(1, 0);
        rectTransform.pivot = new Vector2(1, 0);
        rectTransform.anchoredPosition = new Vector2(-10, 10);
        rectTransform.sizeDelta = new Vector2(250, 100);

        // Dodaj cień dla czytelności
        Shadow shadow = textObj.AddComponent<Shadow>();
        shadow.effectColor = Color.black;
        shadow.effectDistance = new Vector2(1, -1);
    }

    void DrawDebugGrid()
    {
        gridLinesContainer = new GameObject("DebugGridLines");
        gridLinesContainer.transform.parent = transform;

        // Czytaj rozmiary z GridManager
        int width = gridManager.GetGridWidth();
        int height = gridManager.GetGridHeight();
        float cellSize = gridManager.GetCellSize();

        // Rysuj co 5. linię pogrubioną, co 1. cienką
        for (int x = 0; x <= width; x++)
        {
            bool isMajor = (x % 5 == 0);
            DrawVerticalLine(x, height, cellSize, isMajor);
        }

        for (int y = 0; y <= height; y++)
        {
            bool isMajor = (y % 5 == 0);
            DrawHorizontalLine(y, width, cellSize, isMajor);
        }
    }

    void DrawVerticalLine(int x, int height, float cellSize, bool isMajor)
    {
        // Rysuj linie na GRANICACH komórek, nie przez środki
        Vector3 start = new Vector3(x * cellSize, 0, 0);
        Vector3 end = new Vector3(x * cellSize, height * cellSize, 0);

        GameObject lineObj = new GameObject($"VLine_{x}");
        lineObj.transform.parent = gridLinesContainer.transform;

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = isMajor ? gridColor : new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * 0.5f);
        lr.endColor = lr.startColor;
        lr.startWidth = isMajor ? 0.08f : 0.03f;
        lr.endWidth = lr.startWidth;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.sortingOrder = -10;
    }

    void DrawHorizontalLine(int y, int width, float cellSize, bool isMajor)
    {
        // Rysuj linie na GRANICACH komórek, nie przez środki
        Vector3 start = new Vector3(0, y * cellSize, 0);
        Vector3 end = new Vector3(width * cellSize, y * cellSize, 0);

        GameObject lineObj = new GameObject($"HLine_{y}");
        lineObj.transform.parent = gridLinesContainer.transform;

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = isMajor ? gridColor : new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * 0.5f);
        lr.endColor = lr.startColor;
        lr.startWidth = isMajor ? 0.08f : 0.03f;
        lr.endWidth = lr.startWidth;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.sortingOrder = -10;
    }

    void CreateCellMarker()
    {
        cellMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cellMarker.name = "CellMarker";
        Destroy(cellMarker.GetComponent<Collider>()); // Usuń collider

        // Ustaw wielkość markera (mały, widoczny)
        float cellSize = gridManager.GetCellSize();
        cellMarker.transform.localScale = Vector3.one * (cellSize * 0.2f);

        // Zielony, przezroczysty
        SpriteRenderer sr = cellMarker.AddComponent<SpriteRenderer>();

        // Stwórz sprite kółka
        Texture2D tex = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = (x - 16) / 16f;
                float dy = (y - 16) / 16f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * 32 + x] = dist < 1f ? new Color(0, 1, 0, 0.5f) : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
        sr.sortingOrder = 100; // Na wierzchu

        // Usuń MeshRenderer jeśli jest
        MeshRenderer mr = cellMarker.GetComponent<MeshRenderer>();
        if (mr != null) Destroy(mr);
    }

    // Toggle w grze klawiszem G
    void OnGUI()
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.G)
        {
            showGridLines = !showGridLines;
            if (gridLinesContainer != null)
            {
                gridLinesContainer.SetActive(showGridLines);
            }
        }
    }
}
