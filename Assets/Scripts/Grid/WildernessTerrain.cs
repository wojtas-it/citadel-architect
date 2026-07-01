using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// P2a  - Wilderness layer for the 100x100 map. Defines the WILDERNESS border (the outer ring of the
/// map, thickness = borderThickness cells) and classifies each ring cell as FOREST or MOUNTAIN.
///
/// Rules:
///   MOUNTAIN = impassable (marked as occupied in GridManager so Pathfinder routes around it, see
///              Pathfinder.IsCellOccupied) AND non-buildable.
///   FOREST   = passable (enemies can emerge / walk through) but non-buildable.
///   INTERIOR = everything inside the ring stays fully buildable (the Cytadela / colony area).
///
/// Rendering: PLACEHOLDER iso tiles drawn at GridManager.GridToWorld(x,y) using runtime-generated
/// sprites (Texture2D + Sprite.Create, same convention as UnitSpawner / UnitHealthBar / GridDebugDisplay).
/// Forest = green, mountain = grey. Tiles use a LOW sortingOrder so units/buildings draw above them.
///
/// Public API (for the LATER RaidEvent spawn step  - DO NOT need to edit RaidEvent yet):
///   bool IsWilderness(Vector2Int) / IsMountain(...) / IsForest(...)
///   List&lt;Vector2Int&gt; GetSpawnCells()  -> inner-edge wilderness cells (adjacent to buildable interior)
///   static WildernessTerrain Instance     -> singleton for easy access.
/// </summary>
public class WildernessTerrain : MonoBehaviour
{
    public static WildernessTerrain Instance { get; private set; }

    public enum TerrainType { None, Forest, Mountain }

    [Header("Wilderness Border")]
    [Tooltip("Grubość obrzeża dziczy w komórkach (zewnętrzny pierścień mapy).")]
    [SerializeField] private int borderThickness = 8;

    [Tooltip("Udział lasu wśród komórek dziczy (reszta = góry). 0.6 = ~60% las / 40% góry.")]
    [Range(0f, 1f)]
    [SerializeField] private float forestRatio = 0.6f;

    [Header("Determinism")]
    [Tooltip("Jeśli true, użyj randomSeed dla powtarzalnego rozkładu lasów/gór (testy/debug).")]
    [SerializeField] private bool useSeed = false;
    [SerializeField] private int randomSeed = 12345;

    [Header("Rendering")]
    [Tooltip("SortingOrder placeholderów terenu. Nisko, by jednostki/budynki rysowały się nad nim.")]
    [SerializeField] private int tileSortingOrder = -5;
    [SerializeField] private Color forestColor = new Color(0.18f, 0.55f, 0.20f, 1f);   // zielony
    [SerializeField] private Color mountainColor = new Color(0.45f, 0.45f, 0.48f, 1f); // szary

    private GridManager grid;
    private int width;
    private int height;
    private TerrainType[,] terrain;   // [x,y] klasyfikacja kazdej komorki (None = interior)
    private bool generated = false;

    // Cached placeholder sprite (1x1 white, tinted per-tile via SpriteRenderer.color)  - one texture for all tiles.
    private static Sprite cachedTileSprite;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else if (Instance != this)
            Destroy(this);
    }

    /// <summary>
    /// Build the wilderness ring over the given grid: classify ring cells (forest/mountain), mark mountains
    /// as occupied (so Pathfinder routes around them), and render placeholder iso tiles. Idempotent-safe:
    /// re-calling regenerates (clears prior render container). Called by GridManager.Start after the grid is built.
    /// </summary>
    public void Generate(GridManager gridManager)
    {
        if (gridManager == null)
        {
            Debug.LogError("WildernessTerrain.Generate: gridManager == null - pomijam generację dziczy.");
            return;
        }

        grid = gridManager;
        width = grid.GetGridWidth();
        height = grid.GetGridHeight();

        if (Instance == null) Instance = this;

        int bt = Mathf.Clamp(borderThickness, 0, Mathf.Min(width, height) / 2);
        if (bt <= 0)
        {
            Debug.LogWarning("WildernessTerrain: borderThickness <= 0 (lub za duży względem mapy) - brak dziczy.");
            terrain = new TerrainType[width, height];
            generated = true;
            return;
        }

        terrain = new TerrainType[width, height];

        // Deterministyczny rozklad (opcjonalnie) - zachowaj/przywroc stan generatora, by nie zaburzac
        // innego losowania w grze (raid edge, jitter itd.).
        Random.State prevState = default;
        bool saved = false;
        if (useSeed)
        {
            prevState = Random.state;
            Random.InitState(randomSeed);
            saved = true;
        }

        int forests = 0;
        int mountains = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!IsInBorderRing(x, y, bt)) continue;   // interior - zostaje None (buildable)

                bool isForest = Random.value < forestRatio;
                if (isForest)
                {
                    terrain[x, y] = TerrainType.Forest;
                    forests++;
                }
                else
                {
                    terrain[x, y] = TerrainType.Mountain;
                    mountains++;
                    // Gora = nieprzejezdna: oznacz komorke jako zajeta, by Pathfinder (IsCellOccupied)
                    // routowal wokol niej. Lasy zostaja przejezdne.
                    grid.SetCellOccupied(x, y, true);
                }
            }
        }

        if (saved)
            Random.state = prevState;

        RenderTiles();

        generated = true;
        Debug.Log($"WildernessTerrain: wygenerowano dzicz (border={bt}) - lasy={forests}, góry={mountains}.");
    }

    /// <summary>True if (x,y) is within the outer ring of thickness <paramref name="bt"/>.</summary>
    private bool IsInBorderRing(int x, int y, int bt)
    {
        return x < bt || x >= width - bt || y < bt || y >= height - bt;
    }

    // === Rendering placeholderow ===

    private void RenderTiles()
    {
        // Usun poprzedni kontener (re-generate safe)
        Transform old = transform.Find("WildernessTiles");
        if (old != null) Destroy(old.gameObject);

        GameObject container = new GameObject("WildernessTiles");
        container.transform.SetParent(transform, false);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TerrainType t = terrain[x, y];
                if (t == TerrainType.None) continue;
                CreateTile(x, y, t, container.transform);
            }
        }
    }

    private void CreateTile(int x, int y, TerrainType type, Transform parent)
    {
        GameObject tile = new GameObject(type == TerrainType.Mountain ? "Mountain" : "Forest");
        tile.transform.SetParent(parent, false);
        tile.transform.position = grid.GridToWorld(x, y);

        SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
        sr.sprite = GetTileSprite();
        sr.color = (type == TerrainType.Mountain) ? mountainColor : forestColor;
        sr.sortingOrder = tileSortingOrder;   // nisko - jednostki/budynki nad terenem

        // Skala placeholdera ~ rozmiar jednej komorki (iso diament: szerokosc=cellSize, wysokosc=cellSize*0.5).
        float cell = grid.GetCellSize();
        tile.transform.localScale = new Vector3(cell, cell * 0.5f, 1f);
    }

    /// <summary>Shared cached white 1x1 sprite (mirrors UnitHealthBar.GetBarSprite) - one texture for all tiles.</summary>
    private static Sprite GetTileSprite()
    {
        if (cachedTileSprite != null) return cachedTileSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();   // wymagane, inaczej sprite renderuje sie przezroczysty (UnitSpawner Pitfall 6)

        // 1 pixel-per-unit, by localScale mapowal sie wprost na jednostki swiata.
        cachedTileSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return cachedTileSprite;
    }

    // === Public API (uzywane przez pozniejszy krok RaidEvent spawn) ===

    private bool InBounds(Vector2Int c)
        => terrain != null && c.x >= 0 && c.x < width && c.y >= 0 && c.y < height;

    /// <summary>True jesli komorka nalezy do dziczy (las LUB gora). False dla interioru i poza mapa.</summary>
    public bool IsWilderness(Vector2Int cell)
        => InBounds(cell) && terrain[cell.x, cell.y] != TerrainType.None;

    /// <summary>True jesli komorka to gora (nieprzejezdna, niebudowalna).</summary>
    public bool IsMountain(Vector2Int cell)
        => InBounds(cell) && terrain[cell.x, cell.y] == TerrainType.Mountain;

    /// <summary>True jesli komorka to las (przejezdna, niebudowalna).</summary>
    public bool IsForest(Vector2Int cell)
        => InBounds(cell) && terrain[cell.x, cell.y] == TerrainType.Forest;

    /// <summary>Convenience overload (x,y).</summary>
    public bool IsWilderness(int x, int y) => IsWilderness(new Vector2Int(x, y));

    /// <summary>
    /// Inner-edge wilderness cells: the row of dzicz komorek przylegajacych do buildable interioru
    /// (czyli komorki dziczy ktore maja przynajmniej jednego 4-sasiada bedacego interiorem).
    /// To z nich pozniejszy RaidEvent bedzie spawnowal wrogow ("wynurzaja sie z dziczy"). Gory sa
    /// pomijane (nieprzejezdne) - zwracane sa tylko lasy na wewnetrznej krawedzi.
    /// </summary>
    public List<Vector2Int> GetSpawnCells()
    {
        var cells = new List<Vector2Int>();
        if (terrain == null) return cells;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (terrain[x, y] != TerrainType.Forest) continue;   // tylko przejezdne lasy
                if (HasInteriorNeighbor(x, y))
                    cells.Add(new Vector2Int(x, y));
            }
        }
        return cells;
    }

    /// <summary>True jesli ktorys z 4 ortogonalnych sasiadow (x,y) jest interiorem (None) w granicach mapy.</summary>
    private bool HasInteriorNeighbor(int x, int y)
    {
        return IsInteriorCell(x + 1, y) || IsInteriorCell(x - 1, y)
            || IsInteriorCell(x, y + 1) || IsInteriorCell(x, y - 1);
    }

    private bool IsInteriorCell(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return false;
        return terrain[x, y] == TerrainType.None;
    }

    /// <summary>Read-only: czy warstwa dziczy zostala juz wygenerowana.</summary>
    public bool IsGenerated => generated;
}
