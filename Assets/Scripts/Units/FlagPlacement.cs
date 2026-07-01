using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Phase 5 (05-03 T4/T5) — tryb stawiania flagi zbiorki (FLAG RALLY), mirror ghost-loopa
/// <see cref="BuildingSystem"/> ale JEDNOKOMORKOWY, BEZ kosztu i BEZ rezerwacji gridu (flaga nie blokuje
/// pathfindingu). Singleton — panel Koszar (przycisk "Flaga") wola <see cref="BeginPlacement"/> dla
/// wybranych Koszar; ghost flagi chodzi za mysza; lewy klik stawia flage (SetRally na tych Koszarach
/// i wyjscie z trybu); prawy klik w trybie = anuluj (bez flagi).
///
/// CLICK ARBITRATION (D-02c, RESEARCH §4):
///   - Lewy klik: obslugiwany TYLKO gdy <see cref="IsPlacingFlag"/> (stawia flage). Inaczej nic nie robi
///     — BuildingSystem/BuildingSelector dzialaja jak dotad. BuildingSelector wczesnie zwraca gdy
///     IsPlacingFlag (zeby stawianie flagi nie zaznaczalo budynku).
///   - Prawy klik POZA trybem stawiania: najpierw hit-test komorek flag (<see cref="TryClearFlagAt"/>);
///     trafienie -> ClearRally tych Koszar i KONSUMUJEMY klik. BuildingSystem pyta o to samo
///     (IsFlagCell) przed RemoveBuilding, wiec usuwanie budynku nie wystrzeli na komorce flagi
///     niezaleznie od kolejnosci Update.
///
/// Marker flagi i jej stan zyja w per-Koszary <see cref="RallyController"/> (jedna flaga/Koszary).
/// Czyszczenie po raidzie: <see cref="ClearAll"/> wolane przez RaidEvent.OnEnd.
/// </summary>
public class FlagPlacement : MonoBehaviour
{
    public static FlagPlacement Instance { get; private set; }

    [Header("Ghost flagi")]
    [SerializeField] private Color ghostColor = new Color(1f, 0.92f, 0.2f, 0.5f);
    [SerializeField] private float ghostScale = 0.7f;

    [Header("Click-to-clear")]
    [Tooltip("Promień (w komórkach, Chebyshev) tolerancji trafienia w komórkę flagi przy prawym kliku.")]
    [SerializeField] private int clearClickTolerance = 0;

    private RallyController activeKoszary;   // Koszary, dla ktorych stawiamy flage (null = nie stawiamy)
    private GameObject ghost;

    private static Sprite squareSprite;

    /// <summary>True gdy gracz aktualnie ustawia flage (ghost chodzi za mysza). Czytane przez BuildingSelector.</summary>
    public bool IsPlacingFlag => activeKoszary != null;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(this); return; }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyGhost();
    }

    /// <summary>
    /// Wejdz w tryb stawiania flagi dla podanych Koszar. Wola panel ("Flaga" button). Budynek bez
    /// RallyController (nie Koszary) -> no-op. Wchodzac w tryb zamykamy panel zaznaczenia (jak SetBuildingType),
    /// zeby klik stawiania nie zaznaczyl budynku.
    /// </summary>
    public void BeginPlacement(Building koszary)
    {
        if (koszary == null) return;
        var rally = koszary.GetComponent<RallyController>();
        if (rally == null)
        {
            // Koszary moga jeszcze nie miec RallyController (dolaczany leniwie) — dodaj jesli to faktycznie Koszary.
            var slots = koszary.GetComponent<WorkerSlots>();
            if (slots == null || slots.role != WorkerRole.Warrior) return;
            rally = koszary.gameObject.AddComponent<RallyController>();
        }

        activeKoszary = rally;
        BuildingSelector.ClearSelection();   // zamknij panel, zeby klik stawiania nie zaznaczyl budynku
    }

    /// <summary>Anuluj tryb stawiania bez ustawiania flagi.</summary>
    public void CancelPlacement()
    {
        activeKoszary = null;
        DestroyGhost();
    }

    void Update()
    {
        UpdateGhost();

        if (IsPlacingFlag)
        {
            // Lewy klik: postaw flage (ignoruj kliki nad UI).
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                PlaceFlag();
                return;
            }
            // Prawy klik w trybie = anuluj stawianie.
            if (Input.GetMouseButtonDown(1))
            {
                CancelPlacement();
            }
            return;
        }

        // Poza trybem stawiania: prawy klik moze SKASOWAC postawiona flage (priorytet przed usuwaniem budynku).
        if (Input.GetMouseButtonDown(1))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (GridManager.Instance == null) return;
            Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);
            TryClearFlagAt(cell);   // jesli trafilo, RallyController.ClearRally; BuildingSystem i tak pyta IsFlagCell
        }
    }

    void PlaceFlag()
    {
        if (activeKoszary == null) return;
        if (GridManager.Instance == null) { CancelPlacement(); return; }

        Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);
        // GridManager nie ma IsValidCell — sprawdzamy granice przez GetGridWidth/Height.
        if (cell.x < 0 || cell.y < 0 ||
            cell.x >= GridManager.Instance.GetGridWidth() ||
            cell.y >= GridManager.Instance.GetGridHeight())
        {
            // Poza siatka — zignoruj, zostan w trybie stawiania.
            return;
        }

        activeKoszary.SetRally(cell);   // ustawia flage + push na zywych wojownikow tych Koszar
        Debug.Log($"[FlagPlacement] Flaga ustawiona na ({cell.x},{cell.y}) dla {activeKoszary.name}");
        CancelPlacement();
    }

    // ===== GHOST =====

    void UpdateGhost()
    {
        if (!IsPlacingFlag)
        {
            DestroyGhost();
            return;
        }
        if (ghost == null) CreateGhost();
        if (GridManager.Instance == null) return;

        Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);
        ghost.transform.position = GridManager.Instance.GridToWorld(cell.x, cell.y);
    }

    void CreateGhost()
    {
        ghost = new GameObject("GhostFlag");
        var sr = ghost.AddComponent<SpriteRenderer>();
        sr.sprite = FlagSprite.Build(ghostColor);   // proporzec w kolorze ghosta
        sr.color = new Color(1f, 1f, 1f, 0.6f);      // polprzezroczysty podglad
        sr.sortingOrder = 1000;   // na wierzchu
        ghost.transform.localScale = Vector3.one * ghostScale;
    }

    void DestroyGhost()
    {
        if (ghost != null) { Destroy(ghost); ghost = null; }
    }

    // ===== CLICK-TO-CLEAR HIT-TEST (wspoldzielone z BuildingSystem) =====

    /// <summary>
    /// Czy podana komorka to komorka jakiejs aktywnej flagi? BuildingSystem pyta o to przed RemoveBuilding,
    /// zeby prawy klik na flage nie usunal budynku pod nia.
    /// </summary>
    public bool IsFlagCell(Vector2Int cell)
    {
        return FindRallyAt(cell) != null;
    }

    /// <summary>
    /// Jesli komorka to flaga — skasuj ja (ClearRally) i zwroc true (klik skonsumowany). Inaczej false.
    /// </summary>
    public bool TryClearFlagAt(Vector2Int cell)
    {
        var rally = FindRallyAt(cell);
        if (rally == null) return false;
        rally.ClearRally();
        Debug.Log($"[FlagPlacement] Flaga skasowana dla {rally.name} — powrót do domyślnej obrony.");
        return true;
    }

    RallyController FindRallyAt(Vector2Int cell)
    {
        var all = FindObjectsByType<RallyController>(FindObjectsSortMode.None);
        foreach (var r in all)
        {
            if (r == null || !r.HasRally) continue;
            Vector2Int f = r.RallyCell.Value;
            int cheb = Mathf.Max(Mathf.Abs(f.x - cell.x), Mathf.Abs(f.y - cell.y));
            if (cheb <= clearClickTolerance) return r;
        }
        return null;
    }

    /// <summary>05-03 T6: skasuj WSZYSTKIE flagi (wszystkie Koszary) — wolane przez RaidEvent.OnEnd.</summary>
    public void ClearAll()
    {
        var all = FindObjectsByType<RallyController>(FindObjectsSortMode.None);
        foreach (var r in all)
            if (r != null) r.ClearRally();
        CancelPlacement();
    }

    static Sprite GetSquareSprite()
    {
        if (squareSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        return squareSprite;
    }
}
