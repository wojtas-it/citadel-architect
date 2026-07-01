using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Survival + Morale: SERCE pętli rozgrywki.
///
/// JEDZENIE (codziennie o świcie, CAŁY ROK): każdy osadnik je 1 porcję. Najpierw chleb (1 chleb = 1 porcja,
/// wydajny ale wymaga łańcucha Pole->zboże->Piekarnia), potem jagody (2 jagody = 1 porcja, tanie ale mniej
/// wydajne). Brak jedzenia -> deficyt -> kara morale.
///
/// MORALE (dynamiczne, weryfikowane KILKA RAZY NA DZIEŃ): cel morale = 100 minus kary za bezdomnych, głód,
/// zbyt wielu rannych, plus bonus za piwo (luksus). Morale DRYFUJE do celu. Niskie morale -> produkcja spada
/// (PopulationManager.ProductionMultiplier) i przyrost ludności staje; morale = 0 -> przegrana (GameOverOverlay).
///
/// Self-bootstrap PERSISTENT. Skip jedzenia podczas najazdu (oblężona osada nie je normalnie). Morale tyka
/// zawsze (rany w trakcie raidu od razu biją w morale).
/// </summary>
public class SurvivalManager : MonoBehaviour
{
    public static SurvivalManager Instance { get; private set; }

    [Header("Jedzenie")]
    [Tooltip("Ile porcji jedzenia zjada osadnik dziennie.")]
    [SerializeField] private int foodPerSettlerPerDay = 1;
    [Tooltip("Ile jagód = 1 porcja jedzenia (chleb = 1:1). 2 = jagody dwa razy mniej wydajne.")]
    [SerializeField] private int berriesPerFood = 2;
    [Tooltip("Mnożnik zużycia jedzenia ZIMĄ (1.5 = o 50% więcej). Pora roku ma znaczenie — gromadź zapasy przed zimą.")]
    [SerializeField] private float winterFoodMult = 1.5f;

    [Header("Kary/bonusy morale (cel = 100 - kary + bonusy)")]
    [SerializeField] private float homelessPenaltyEach = 6f;     // za każdego bezdomnego
    [SerializeField] private float homelessPenaltyCap = 40f;
    [SerializeField] private float hungerMaxPenalty = 40f;       // przy pełnym głodzie
    [SerializeField] private float injuredThreshold = 0.25f;     // od tego udziału rannych kara rośnie
    [SerializeField] private float injuredMaxPenalty = 30f;
    [SerializeField] private float beerBonus = 8f;               // luksus gdy jest piwo

    [Header("Tempo")]
    [Tooltip("Co ile sekund (czas gry) przeliczać i dryfować morale. ~kilka razy na dzień.")]
    [SerializeField] private float moraleTickInterval = 18f;
    [Tooltip("O ile punktów morale dryfuje do celu na jeden tick.")]
    [SerializeField] private float moraleDriftPerTick = 5f;

    private bool subscribed;
    private float moraleTimer;
    private float lastDeficitFraction;   // 0 = najedzeni, 1 = pełny głód (z ostatniego dnia)

    /// <summary>Dominujący problem morale (do podpowiedzi skryby): "homeless" / "hunger" / "injured" / null.</summary>
    public string MoraleIssue { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SurvivalManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SurvivalManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; EnsureSubscribed(); }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; Unsubscribe(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { subscribed = false; lastDeficitFraction = 0f; EnsureSubscribed(); }

    void Update()
    {
        EnsureSubscribed();

        // Tick morale tylko w trwającej grze.
        if (PopulationManager.Instance == null) return;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameManager.GameState.PlacingCitadel) return;

        moraleTimer += Time.deltaTime;   // 0 przy pauzie (timeScale 0) -> naturalna pauza
        if (moraleTimer >= moraleTickInterval)
        {
            moraleTimer = 0f;
            MoraleTick();
        }
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        if (DayNightCycle.Instance == null) return;
        DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        if (DayNightCycle.Instance != null) DayNightCycle.Instance.OnPhaseChanged -= HandlePhaseChanged;
        subscribed = false;
    }

    // === Jedzenie: raz na dzień (świt) ===
    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        if (phase != DayNightCycle.Phase.Day) return;
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>()) return;   // oblężenie
        ConsumeFood();
    }

    void ConsumeFood()
    {
        var pm = PopulationManager.Instance;
        var rm = ResourceManager.Instance;
        if (pm == null || rm == null) return;

        int settlers = Mathf.Max(0, pm.currentPopulation + pm.usedPopulation);
        bool winter = SeasonManager.Instance != null && SeasonManager.Instance.IsWinter;
        float perDay = Mathf.Max(0, foodPerSettlerPerDay) * (winter ? Mathf.Max(1f, winterFoodMult) : 1f);
        int need = Mathf.CeilToInt(settlers * perDay);
        if (need <= 0) { lastDeficitFraction = 0f; return; }

        // 1) chleb (1:1)
        int bread = rm.GetResourceAmount("chleb");
        int eatenBread = Mathf.Min(need, bread);
        if (eatenBread > 0) rm.RemoveResource("chleb", eatenBread);
        int remaining = need - eatenBread;

        // 2) jagody (berriesPerFood : 1)
        if (remaining > 0 && berriesPerFood > 0)
        {
            int berries = rm.GetResourceAmount("jagody");
            int portions = Mathf.Min(remaining, berries / berriesPerFood);
            int eatenBerries = portions * berriesPerFood;
            if (eatenBerries > 0) rm.RemoveResource("jagody", eatenBerries);
            remaining -= portions;
        }

        lastDeficitFraction = (float)remaining / need;   // 0..1
        if (lastDeficitFraction > 0f)
            Debug.Log($"Jedzenie: deficyt {lastDeficitFraction:P0} ({remaining}/{need} porcji bez pokrycia).");
    }

    // === Morale: dryf do celu (kilka razy na dzień) ===
    void MoraleTick()
    {
        var pm = PopulationManager.Instance;
        if (pm == null) return;

        float target = ComputeTargetMorale(pm);
        float next = Mathf.MoveTowards(pm.morale, target, moraleDriftPerTick);
        pm.SetMorale(next);
    }

    float ComputeTargetMorale(PopulationManager pm)
    {
        // Bezdomni
        int homeless = HomelessCount();
        float homelessPen = Mathf.Min(homelessPenaltyCap, homeless * homelessPenaltyEach);

        // Głód (z ostatniego dnia)
        float hungerPen = Mathf.Clamp01(lastDeficitFraction) * hungerMaxPenalty;

        // Ranni: udział powyżej progu
        int living = pm.currentPopulation + pm.usedPopulation;
        int injured = pm.Injured;
        int total = living + injured;
        float injuredRatio = total > 0 ? (float)injured / total : 0f;
        float over = Mathf.Max(0f, injuredRatio - injuredThreshold) / Mathf.Max(0.01f, 1f - injuredThreshold);
        float injuredPen = over * injuredMaxPenalty;

        // Piwo = luksus
        var rm = ResourceManager.Instance;
        float beer = (rm != null && rm.GetResourceAmount("piwo") > 0) ? beerBonus : 0f;

        // Zapamiętaj dominujący problem (dla skryby).
        if (homelessPen >= hungerPen && homelessPen >= injuredPen && homelessPen > 1f) MoraleIssue = "homeless";
        else if (hungerPen >= injuredPen && hungerPen > 1f) MoraleIssue = "hunger";
        else if (injuredPen > 1f) MoraleIssue = "injured";
        else MoraleIssue = null;

        return Mathf.Clamp(100f - homelessPen - hungerPen - injuredPen + beer, 0f, 100f);
    }

    static int HomelessCount()
    {
        var reg = SettlerRegistry.Instance;
        if (reg == null) return 0;
        int homeless = 0;
        var list = reg.Settlers;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null && list[i].Home == null) homeless++;
        return homeless;
    }
}
