using UnityEngine;

/// <summary>
/// Phase 5 (05-03 T1) — per-Koszary flaga zbiorki (FLAG RALLY). Komponent zywa na TYM SAMYM
/// GameObjekcie co Koszary <see cref="WorkerSlots"/> (role==Warrior). Trzyma DOKLADNIE jedna
/// komorke flagi (<see cref="RallyCell"/>, null = brak flagi = domyslna obrona Cytadeli) + runtime
/// marker (kolorowy kwadrat). Wojownicy wystawieni z tych Koszar (Warrior.SourceKoszary == ten
/// WorkerSlots) czytaja te flage przez <see cref="WarriorAI"/> i maszeruja do niej.
///
/// Powiazanie wojownik->Koszary: 05-02 daje Warrior.SourceKoszary (WorkerSlots back-ref). RallyController
/// siedzi na tym samym GameObjekcie co WorkerSlots, wiec WarriorAI/FlagPlacement dostaja go przez
/// slots.GetComponent&lt;RallyController&gt;(). Wiele Koszar = wiele niezaleznych RallyController/flag/druzyn.
///
/// SetRally(cell): zapamietaj komorke + spawn/przesun marker, potem PUSH flage na wszystkich ZYWYCH
/// wojownikow tych Koszar (deployed teraz). Wojownicy wystawieni POZNIEJ tego raidu PULL'uja flage sami
/// w WarriorAI.Configure (czyta RallyController na starcie). ClearRally(): null + destroy marker + push null.
/// Marker jest tworzony w kodzie (mirror UnitSpawner placeholder) — ZERO scene authoring.
/// </summary>
[RequireComponent(typeof(WorkerSlots))]
public class RallyController : MonoBehaviour
{
    /// <summary>Aktualna komorka flagi. null = brak flagi (domyslna obrona). Co najwyzej jedna na Koszary.</summary>
    public Vector2Int? RallyCell { get; private set; }

    public bool HasRally => RallyCell.HasValue;

    [Tooltip("Tint markera flagi (per-Koszary; opcjonalny — domyślnie żółty).")]
    [SerializeField] private Color flagColor = new Color(1f, 0.92f, 0.2f, 0.9f);

    [Tooltip("Skala markera flagi (placeholder kwadrat).")]
    [SerializeField] private float flagScale = 0.7f;

    private GameObject flagMarker;
    private WorkerSlots slots;

    // Wspoldzielony placeholder sprite (1x1 bialy kwadrat) — generowany raz, jak w UnitSpawner.
    private static Sprite squareSprite;

    void Awake()
    {
        slots = GetComponent<WorkerSlots>();
    }

    void OnDisable()
    {
        // Sprzatanie markera gdy Koszary znikaja (rozbiorka) — nie zostawiaj ducha-flagi.
        DestroyMarker();
        RallyCell = null;
    }

    /// <summary>
    /// Ustaw flage tych Koszar na podana komorke: spawn/przesun marker i PUSH flage na zywych wojownikow
    /// tych Koszar. Zastepuje poprzednia flage (jedna na Koszary).
    /// </summary>
    public void SetRally(Vector2Int cell)
    {
        RallyCell = cell;
        EnsureMarker();
        PositionMarker(cell);
        PushToWarriors(cell);
    }

    /// <summary>Skasuj flage: null + destroy marker + push null (wojownicy wracaja do domyslnej obrony).</summary>
    public void ClearRally()
    {
        RallyCell = null;
        DestroyMarker();
        PushToWarriors(null);
    }

    /// <summary>Push aktualnej flagi (lub null) na WarriorAI wszystkich ZYWYCH wojownikow tych Koszar.</summary>
    private void PushToWarriors(Vector2Int? cell)
    {
        if (slots == null) slots = GetComponent<WorkerSlots>();
        // UnitRegistry.Defenders = zywi Civilian + Warrior; filtrujemy po Warrior i po macierzystych Koszarach.
        foreach (var u in UnitRegistry.Defenders)
        {
            var w = u as Warrior;
            if (w == null || w.SourceKoszary != slots) continue;
            var ai = w.GetComponent<WarriorAI>();
            if (ai != null) ai.RallyCell = cell;
        }
    }

    private void EnsureMarker()
    {
        if (flagMarker != null) return;
        flagMarker = new GameObject($"RallyFlag_{name}");
        var sr = flagMarker.AddComponent<SpriteRenderer>();
        sr.sprite = FlagSprite.Build(flagColor);   // proporzec w kolorze Koszar (maszt brazowy)
        sr.color = Color.white;                      // sprite ma wlasne kolory — nie tintujemy
        sr.sortingOrder = 90;   // pod jednostkami (100), nad budynkami (10)
        flagMarker.transform.localScale = Vector3.one * flagScale;
    }

    private void PositionMarker(Vector2Int cell)
    {
        if (flagMarker == null) return;
        if (GridManager.Instance != null)
            flagMarker.transform.position = GridManager.Instance.GridToWorld(cell.x, cell.y);
    }

    private void DestroyMarker()
    {
        if (flagMarker != null)
        {
            Destroy(flagMarker);
            flagMarker = null;
        }
    }

    private static Sprite GetSquareSprite()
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
