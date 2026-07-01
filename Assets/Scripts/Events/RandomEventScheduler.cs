using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P4b — HARMONOGRAM ZDARZEN LOSOWYCH. Self-bootstrap PERSISTENT (wzorzec SurvivalManager). Co losowy
/// odstep (czas gry, SKALOWANY — pauza/x4 wplywaja) probuje odpalic losowe zdarzenie, jesli slot eventu
/// jest wolny (EVT-06: nie wchodzi w droge raidowi/Suszy). Sezon filtruje pule (Snieżyca tylko zima,
/// Urodzaj poza zima). Wilki ("dzikie zwierzeta") = lzejszy RaidEvent przez jednorazowy mnoznik skali
/// RaidConfig.SetNextRaidScale — pelna obrona/cywile/pasek HP, tylko mniej wrogow.
///
/// BOOTSTRAP: PERSISTENT + RuntimeInitializeOnLoadMethod(AfterSceneLoad); reset licznikow na (re)load sceny.
/// Inert w menu (DayNightCycle == null). Pierwsze zdarzenie nie wczesniej niz earliestDay. Plik UTF-8.
/// </summary>
public class RandomEventScheduler : MonoBehaviour
{
    public static RandomEventScheduler Instance { get; private set; }

    [Header("Cadence (PLACEHOLDERY — dostroic iteracyjnie; czas gry skalowany)")]
    [SerializeField] int earliestDay = 3;
    [SerializeField] float minGapSeconds = 90f;
    [SerializeField] float maxGapSeconds = 220f;

    [Header("Dzikie zwierzeta (lekki raid)")]
    [Tooltip("Mnożnik budżetu HP raidu wilków (mniej/słabsi wrogowie niż pełne oblężenie).")]
    [SerializeField] float wolfRaidScale = 0.4f;

    enum Kind { Fire, Blizzard, RatPlague, Plague, Wolves, Harvest, Merchant, Migrants, MildWeather }

    float timer;
    float nextGap;
    bool armed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("RandomEventScheduler");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<RandomEventScheduler>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        armed = false;   // swiezy przebieg -> przelosuj odstep dopiero w gameplayu
    }

    void Update()
    {
        var dnc = DayNightCycle.Instance;
        if (dnc == null) return;                  // menu / nie-gameplay
        var ges = GameEventSystem.Instance;
        if (ges == null) return;

        if (!armed) { armed = true; timer = 0f; nextGap = RandGap(); }

        if (dnc.DayNumber < earliestDay) return;  // spokojny start

        timer += Time.deltaTime;                  // skalowany -> pauza/x4 dzialaja naturalnie
        if (timer < nextGap) return;

        timer = 0f;
        nextGap = RandGap();

        if (ges.isEventActive) return;            // slot zajety (raid/Susza/inne) -> odpusc te probe

        FireRandomEvent(ges);
    }

    float RandGap() => Random.Range(minGapSeconds, maxGapSeconds);

    /// <summary>DEBUG (klawisz P): wymus natychmiastowe losowe zdarzenie, jesli slot eventu wolny.</summary>
    public void DebugFireNow()
    {
        var ges = GameEventSystem.Instance;
        if (ges == null || DayNightCycle.Instance == null) return;
        if (ges.isEventActive) { Debug.Log("DEBUG: slot eventu zajęty - nie odpalam losowego zdarzenia."); return; }
        FireRandomEvent(ges);
    }

    void FireRandomEvent(GameEventSystem ges)
    {
        var pool = BuildPool();
        if (pool.Count == 0) return;
        Kind k = pool[Random.Range(0, pool.Count)];

        switch (k)
        {
            case Kind.Fire:        ges.StartEvent<FireEvent>(); break;
            case Kind.Blizzard:    ges.StartEvent<BlizzardEvent>(); break;
            case Kind.RatPlague:   ges.StartEvent<RatPlagueEvent>(); break;
            case Kind.Plague:      ges.StartEvent<PlagueEvent>(); break;
            case Kind.Harvest:     ges.StartEvent<BountifulHarvestEvent>(); break;
            case Kind.Merchant:    ges.StartEvent<MerchantEvent>(); break;
            case Kind.Migrants:    ges.StartEvent<MigrantsEvent>(); break;
            case Kind.MildWeather: ges.StartEvent<MildWeatherEvent>(); break;
            case Kind.Wolves:
            {
                // Lekki raid: jednorazowo skaluj budzet HP nastepnego raidu w dol, potem normalny RaidEvent.
                if (RaidConfig.Instance != null) RaidConfig.Instance.SetNextRaidScale(wolfRaidScale);
                NotificationBanner.Show("Atak dzikich zwierząt! Broń osady.", NotificationBanner.Bad);
                ges.StartEvent<RaidEvent>();
                break;
            }
        }
    }

    List<Kind> BuildPool()
    {
        bool winter = SeasonManager.Instance != null && SeasonManager.Instance.IsWinter;

        var pool = new List<Kind>
        {
            Kind.Fire, Kind.RatPlague, Kind.Plague, Kind.Wolves,
            Kind.Merchant, Kind.Migrants, Kind.MildWeather
        };
        if (winter) pool.Add(Kind.Blizzard);   // snieżyca tylko zima
        else        pool.Add(Kind.Harvest);    // urodzaj poza zima

        return pool;
    }
}
