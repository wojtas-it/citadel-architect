using System.Collections.Generic;
using UnityEngine;
using CitadelArchitect.Scenarios;

/// <summary>
/// Tlo gry: izometryczna mapa-obrazek renderowana POD wszystkim. KAZDY scenariusz ma WLASNY obiekt tla
/// ("Background_Dolina/_Zima/_Oblezenie/_Prototyp") z NIEZALEZNA skala/pozycja - ustawiasz kazdy reka w
/// Scene view, a przy starcie gry wlacza sie tylko ten pasujacy do scenariusza (reszta wylaczona).
///
/// WYSIWYG: obiekty tworzy menu Tools/Citadel Terrain/5, sa widoczne w edytorze i skalowalne uchwytami
/// (R = skala, W = przesun). Przy starcie NIE ruszamy Twojej recznej skali - tylko aktywujemy wlasciwy.
/// Aby edytowac jeden, wylacz (SetActive) pozostale na czas pracy.
///
/// Czysto wizualne - kolizje obrzeza (gory/las) dalej robi WildernessTerrain. Domyslnie chowamy
/// renderowane kafle dziczy ("WildernessTiles") - KOLIZJE zostaja (sa w occupiedCells).
/// </summary>
[DefaultExecutionOrder(200)]
public class TerrainBackground : MonoBehaviour
{
    [Header("Obrazki tla per scenariusz")]
    [SerializeField] private Sprite spriteDolina;
    [SerializeField] private Sprite spriteZima;
    [SerializeField] private Sprite spriteOblezenie;
    [SerializeField] private Sprite spritePrototyp;

    [Header("Auto-dopasowanie (Fit) dla NOWO tworzonych")]
    [Tooltip("Mnożnik pokrycia przy Fit: 1 = bounding-box planszy, <1 = mniejsze, >1 = z naddatkiem.")]
    [SerializeField] private float coverMultiplier = 1.0f;
    [Tooltip("Pionowe przesunięcie przy Fit (jednostki świata).")]
    [SerializeField] private float worldYOffset = 0f;

    [Header("Rendering")]
    [Tooltip("Kolejność rysowania - bardzo nisko, pod siatką/budynkami/jednostkami.")]
    [SerializeField] private int sortingOrder = -1000;

    [Header("Dzicz")]
    [Tooltip("Schowaj renderowane kafle WildernessTerrain (góry/las są na obrazku). KOLIZJE zostają.")]
    [SerializeField] private bool hideWildernessTiles = true;

    private const string Prefix = "Background_";

    private struct Entry { public string id; public string child; public Sprite sprite; }

    private List<Entry> Entries()
    {
        return new List<Entry>
        {
            new Entry { id = ScenarioCatalog.IdDolina,    child = Prefix + "Dolina",    sprite = spriteDolina },
            new Entry { id = ScenarioCatalog.IdZima,      child = Prefix + "Zima",      sprite = spriteZima },
            new Entry { id = ScenarioCatalog.IdOblezenie, child = Prefix + "Oblezenie", sprite = spriteOblezenie },
            new Entry { id = ScenarioCatalog.IdPrototyp,  child = Prefix + "Prototyp",  sprite = spritePrototyp },
        };
    }

    void Start()
    {
        EnsureChildren();
        ActivateForScenario(ScenarioManager.Current?.id);
        if (hideWildernessTiles) HideWildernessTiles();
    }

    /// <summary>Tworzy widoczne obiekty tla dla scenariuszy, ktore maja przypisany obrazek (jak juz sa -
    /// zostawia ich reczna skale/pozycje). Dostepne te z edytora (menu 5).</summary>
    public void EnsureChildren()
    {
        foreach (Entry e in Entries())
        {
            if (e.sprite == null) continue;

            Transform t = transform.Find(e.child);
            bool isNew = t == null;
            GameObject go = isNew ? new GameObject(e.child) : t.gameObject;
            if (isNew) go.transform.SetParent(transform, false);

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = e.sprite;
            sr.sortingOrder = sortingOrder;

            if (isNew) FitToMap(sr);   // tylko nowe dopasowujemy automatycznie
        }
    }

    /// <summary>Wlacza obiekt tla pasujacy do scenariusza, reszte wylacza (fallback: Prototyp -> jakikolwiek).</summary>
    public void ActivateForScenario(string scenarioId)
    {
        List<Entry> entries = Entries();

        // Wybierz docelowy child name dla scenariusza (z fallbackiem).
        string targetChild = null;
        foreach (Entry e in entries)
            if (e.id == scenarioId && transform.Find(e.child) != null) { targetChild = e.child; break; }
        if (targetChild == null)
        {
            Transform p = transform.Find(Prefix + "Prototyp");
            if (p != null) targetChild = p.name;
        }
        if (targetChild == null)
            foreach (Entry e in entries) { if (transform.Find(e.child) != null) { targetChild = e.child; break; } }

        foreach (Entry e in entries)
        {
            Transform t = transform.Find(e.child);
            if (t != null) t.gameObject.SetActive(e.child == targetChild);
        }

        if (targetChild != null)
            Debug.Log($"TerrainBackground: tło dla scenariusza '{scenarioId}' = {targetChild}.");
        else
            Debug.LogWarning("TerrainBackground: brak jakiegokolwiek tła (podepnij obrazki + menu 5).");
    }

    /// <summary>Skaluje i centruje DANY obiekt tla na bounding-box planszy (coverMultiplier/worldYOffset).</summary>
    public void FitToMap(SpriteRenderer sr)
    {
        if (sr == null || sr.sprite == null) return;

        GridManager grid = GridManager.Instance != null
            ? GridManager.Instance
            : Object.FindFirstObjectByType<GridManager>();
        if (grid == null) { Debug.LogWarning("TerrainBackground.FitToMap: brak GridManager."); return; }

        int W = grid.GetGridWidth();
        int H = grid.GetGridHeight();
        Vector3 a = grid.GridToWorld(0, 0);
        Vector3 b = grid.GridToWorld(W - 1, 0);
        Vector3 c = grid.GridToWorld(0, H - 1);
        Vector3 d = grid.GridToWorld(W - 1, H - 1);

        float minX = Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x));
        float maxX = Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x));
        float minY = Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y));
        float maxY = Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));

        float worldW = (maxX - minX) * coverMultiplier;
        float worldH = (maxY - minY) * coverMultiplier;
        Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f + worldYOffset, 0f);

        Vector2 nativeSize = sr.sprite.bounds.size;
        float sx = nativeSize.x > 0f ? worldW / nativeSize.x : 1f;
        float sy = nativeSize.y > 0f ? worldH / nativeSize.y : 1f;

        sr.transform.localScale = new Vector3(sx, sy, 1f);
        sr.transform.position = center;
        sr.sortingOrder = sortingOrder;
    }

    /// <summary>Re-fit WSZYSTKICH obiektow tla (np. po zmianie coverMultiplier). Prawy klik na komponencie.</summary>
    [ContextMenu("Fit All To Map")]
    public void FitAllToMap()
    {
        foreach (Entry e in Entries())
        {
            Transform t = transform.Find(e.child);
            if (t != null) FitToMap(t.GetComponent<SpriteRenderer>());
        }
    }

    private void HideWildernessTiles()
    {
        var wild = WildernessTerrain.Instance;
        Transform tiles = wild != null ? wild.transform.Find("WildernessTiles") : null;
        if (tiles != null)
        {
            tiles.gameObject.SetActive(false);
            Debug.Log("TerrainBackground: schowano kafle dziczy (kolizje zostają).");
        }
    }
}
