using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P4a — CELE/ZADANIA DYNAMICZNE. Self-bootstrap PERSISTENT (wzorzec SurvivalManager): cele pojawiaja sie
/// LOSOWO w widelkach dni, kazdy ma deadline (dzien). Spelniony w terminie => NAGRODA (morale + zasoby),
/// niespelniony => KARA morale PROPORCJONALNA do wagi celu. Powiadomienia przez NotificationBanner.
///
/// TICK: deadline + spawn licza sie na switie (OnPhaseChanged -> Phase.Day = nowy dzien). Ukonczenie celu
/// sprawdzane tez na biezaco w Update (co 0.5s) — nagroda przychodzi od razu, nie czeka do switu.
///
/// Czyta stan z Resource/Population/Building, edytuje TYLKO przez publiczne ChangeMorale/AddResource.
/// Reset listy celow na (re)load sceny (nowa gra / retry). Plain-data Objective pod zapis (P6). Plik UTF-8.
/// </summary>
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [Header("Cadence (PLACEHOLDERY — dostroic iteracyjnie)")]
    [SerializeField] int firstObjectiveDay = 5;
    [SerializeField] int minGapDays = 12;
    [SerializeField] int maxGapDays = 22;
    [SerializeField] int maxConcurrent = 3;
    [SerializeField] int deadlineMinDays = 8;
    [SerializeField] int deadlineMaxDays = 16;

    [Header("Nagroda / kara (na jednostke wagi 1..3)")]
    [SerializeField] float rewardMoralePerWeight = 5f;
    [SerializeField] float penaltyMoralePerWeight = 6f;
    [SerializeField] int rewardWoodPerWeight = 15;
    [SerializeField] int rewardStonePerWeight = 10;

    readonly List<Objective> active = new List<Objective>();
    public IReadOnlyList<Objective> Active => active;

    int nextSpawnDay;
    bool initialized;
    bool subscribed;
    float checkTimer;

    static readonly string[] ResourceKeys = { "drewno", "kamien", "zboze", "chleb", "jagody" };
    // Tylko nazwy ASCII pewne co do dokladnego brzmienia buildingName (bez diakrytyk -> brak ryzyka niematchu).
    static readonly string[] BuildingNames = { "Dom", "Tartak", "Zbieracze", "Piekarnia", "Browar", "Koszary" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("ObjectiveManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ObjectiveManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureSubscribed();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Swiezy przebieg gry (nowa gra / retry) -> wyczysc cele i zwiaz sie z nowym DayNightCycle.
        active.Clear();
        initialized = false;
        subscribed = false;
        EnsureSubscribed();
    }

    void Update()
    {
        EnsureSubscribed();
        if (!initialized) return;

        checkTimer += Time.unscaledDeltaTime;
        if (checkTimer < 0.5f) return;
        checkTimer = 0f;

        // Ukonczenie celu — od razu (nie czekaj do switu).
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].IsComplete())
            {
                Complete(active[i]);
                active.RemoveAt(i);
            }
        }
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        if (DayNightCycle.Instance == null) return;   // menu / jeszcze nie gotowe
        DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
        subscribed = true;
        if (!initialized)
        {
            nextSpawnDay = Mathf.Max(1, firstObjectiveDay);
            initialized = true;
        }
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.OnPhaseChanged -= HandlePhaseChanged;
        subscribed = false;
    }

    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        if (phase != DayNightCycle.Phase.Day) return;   // swit = nowy dzien
        int day = DayNightCycle.Instance != null ? DayNightCycle.Instance.DayNumber : 0;

        // 1) Rozlicz aktywne: ukonczone -> nagroda; po terminie -> kara.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var o = active[i];
            if (o.IsComplete()) { Complete(o); active.RemoveAt(i); }
            else if (day > o.deadlineDay) { Fail(o); active.RemoveAt(i); }
        }

        // 2) Spawn nowego celu gdy nadszedl czas i jest miejsce.
        if (day >= nextSpawnDay && active.Count < maxConcurrent)
        {
            SpawnObjective(day);
            nextSpawnDay = day + Random.Range(minGapDays, maxGapDays + 1);
        }
    }

    /// <summary>P6: zrzut aktywnych celow + dzien nastepnego spawnu (do zapisu).</summary>
    public List<Objective> CaptureForSave(out int nextDay)
    {
        nextDay = nextSpawnDay;
        return new List<Objective>(active);
    }

    /// <summary>P6: przywroc cele + dzien nastepnego spawnu z zapisu.</summary>
    public void RestoreFromSave(List<Objective> objs, int nextDay)
    {
        active.Clear();
        if (objs != null) active.AddRange(objs);
        if (nextDay > 0) nextSpawnDay = nextDay;
        initialized = true;
    }

    /// <summary>DEBUG (klawisz O): wymus natychmiastowy nowy cel. Ignoruje odstep; tylko w gameplayu.</summary>
    public void DebugSpawnNow()
    {
        if (DayNightCycle.Instance == null) return;
        SpawnObjective(DayNightCycle.Instance.DayNumber);
    }

    void SpawnObjective(int day)
    {
        var o = new Objective();
        o.weight = Random.Range(1, 4);   // 1..3
        o.deadlineDay = day + Random.Range(deadlineMinDays, deadlineMaxDays + 1);

        switch (Random.Range(0, 4))
        {
            case 0:   // zasob
            {
                o.type = ObjectiveType.Resource;
                o.targetKey = ResourceKeys[Random.Range(0, ResourceKeys.Length)];
                int have = ResourceManager.Instance != null ? ResourceManager.Instance.GetResourceAmount(o.targetKey) : 0;
                o.targetAmount = have + ResourceBase(o.targetKey) * o.weight;
                o.description = $"Zgromadź {o.targetAmount} {ResName(o.targetKey)}";
                break;
            }
            case 1:   // populacja
            {
                var pm = PopulationManager.Instance;
                int cur = pm != null ? pm.currentPopulation + pm.usedPopulation : 0;
                o.type = ObjectiveType.Population;
                o.targetAmount = cur + o.weight;
                o.description = $"Osiągnij {o.targetAmount} osadników";
                break;
            }
            case 2:   // wojownicy
            {
                int cur = PopulationManager.Instance != null ? PopulationManager.Instance.Warriors : 0;
                o.type = ObjectiveType.Warriors;
                o.targetAmount = cur + (o.weight >= 3 ? 2 : 1);
                o.description = $"Miej {o.targetAmount} wojowników";
                break;
            }
            default:  // budynek
            {
                o.type = ObjectiveType.Building;
                o.targetKey = BuildingNames[Random.Range(0, BuildingNames.Length)];
                o.targetAmount = CountBuildings(o.targetKey) + 1;
                o.description = $"Wybuduj: {o.targetKey} (łącznie {o.targetAmount})";
                break;
            }
        }

        active.Add(o);
        NotificationBanner.Show($"Nowy cel: {o.description} — do dnia {o.deadlineDay}", NotificationBanner.Info);
        Debug.Log($"ObjectiveManager: nowy cel '{o.description}', deadline dzień {o.deadlineDay}, waga {o.weight}.");
    }

    void Complete(Objective o)
    {
        var pm = PopulationManager.Instance;
        if (pm != null) pm.ChangeMorale(rewardMoralePerWeight * o.weight);

        var rm = ResourceManager.Instance;
        if (rm != null)
        {
            rm.AddResource("drewno", rewardWoodPerWeight * o.weight);
            rm.AddResource("kamien", rewardStonePerWeight * o.weight);
        }

        NotificationBanner.Show($"Cel ukończony: {o.description}  (+morale, +zasoby)", NotificationBanner.Good);
        Debug.Log($"ObjectiveManager: cel UKOŃCZONY '{o.description}'.");
    }

    void Fail(Objective o)
    {
        float loss = penaltyMoralePerWeight * o.weight;
        if (PopulationManager.Instance != null) PopulationManager.Instance.ChangeMorale(-loss);
        NotificationBanner.Show($"Cel niewykonany: {o.description}  (morale -{loss:F0})", NotificationBanner.Bad);
        Debug.Log($"ObjectiveManager: cel NIEWYKONANY '{o.description}' -> morale -{loss:F0}.");
    }

    // === Helpery ===

    static int ResourceBase(string key)
    {
        switch (key)
        {
            case "drewno": return 40;
            case "kamien": return 30;
            case "zboze":  return 30;
            case "chleb":  return 15;
            case "jagody": return 25;
            default:       return 25;
        }
    }

    static string ResName(string key)
    {
        switch (key)
        {
            case "drewno": return "drewna";
            case "kamien": return "kamienia";
            case "zboze":  return "zboża";
            case "chleb":  return "chleba";
            case "jagody": return "jagód";
            case "piwo":   return "piwa";
            default:       return key;
        }
    }

    /// <summary>Liczba postawionych budynkow o danej nazwie (porownanie bez wielkosci liter). Null-safe.</summary>
    public static int CountBuildings(string name)
    {
        if (string.IsNullOrEmpty(name)) return 0;
        int count = 0;
        Building[] all = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in all)
        {
            if (b == null) continue;
            string bn = (b.buildingData != null && !string.IsNullOrEmpty(b.buildingData.buildingName))
                ? b.buildingData.buildingName : b.buildingName;
            if (!string.IsNullOrEmpty(bn) && string.Equals(bn, name, System.StringComparison.OrdinalIgnoreCase))
                count++;
        }
        return count;
    }
}
