using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P3 (Survival Axis) — self-bootstrapping season state machine.
///
/// Derives the current season from DayNightCycle.DayNumber plus a configurable START season
/// (set by ScenarioApplier on game start). This is the SINGLE source of truth other systems read:
///   - SurvivalManager (winter bread consumption + passive recovery) reads IsWinter,
///   - SurvivalHUD displays CurrentSeason,
///   - ScenarioApplier seeds the start season via SetStartSeason.
///
/// BOOTSTRAP PATTERN (mandatory — copies WinConditionManager / DayProgressHUD, NOT the buggy
/// bail-on-guard RuntimeInitializeOnLoadMethod): a PERSISTENT (DontDestroyOnLoad) manager is armed
/// ONCE via [RuntimeInitializeOnLoadMethod(AfterSceneLoad)], subscribes to SceneManager.sceneLoaded
/// (re-arm on every scene load), and stays INERT in menus (DayNightCycle.Instance == null) — it only
/// computes a season while a gameplay scene is active. This guarantees it works in BOTH launch flows
/// (direct-Play on GameScene AND via the menu).
///
/// EVENT CHOICE: an INSTANCE event (OnSeasonChanged) is used (not a static one) to match the
/// SeasonManager.Instance access style; consumers null-check Instance before subscribing (or poll
/// CurrentSeason each frame, as SurvivalHUD does — DayProgressHUD-style).
///
/// New file = UTF-8, so display strings may use Polish diacritics (the enum stays ASCII identifiers).
/// </summary>
public class SeasonManager : MonoBehaviour
{
    public static SeasonManager Instance { get; private set; }

    /// <summary>Season order = Spring -> Summer -> Autumn -> Winter (cyclic).</summary>
    public enum Season { Wiosna, Lato, Jesien, Zima }

    [Header("Season model (tunable)")]
    [Tooltip("Liczba dni na jedna pore roku. 4 x 91 = 364 ~ rok. Skroc (np. 2-3) do szybkiego testu zimy.")]
    [SerializeField] private int daysPerSeason = 91;

    /// <summary>Starting season (settable via SetStartSeason from ScenarioApplier). Default Wiosna.</summary>
    private Season startSeason = Season.Wiosna;

    // Cached current season so OnSeasonChanged fires only on an actual transition.
    private Season currentSeason = Season.Wiosna;
    private bool hasComputed = false;

    /// <summary>Fired when the computed season changes. Instance event (subscribe after Instance != null).</summary>
    public event Action<Season> OnSeasonChanged;

    // === Public read API ===
    public Season CurrentSeason => currentSeason;
    public bool IsWinter => currentSeason == Season.Zima;
    public int DaysPerSeason => Mathf.Max(1, daysPerSeason);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // PERSISTENT manager armed once; never bails on a gameplay guard here (it stays inert in menus
        // because Update() returns when DayNightCycle.Instance is null). Same fix as WinConditionManager.
        if (Instance != null) return;

        GameObject go = new GameObject("SeasonManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SeasonManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        // Re-arm on each scene (re)load so a fresh gameplay run recomputes from day 1.
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Fresh gameplay run (new game / retry) -> recompute on the next Update from the new DayNumber.
        hasComputed = false;
    }

    void Update()
    {
        // Inert in menus: stay quiet until a gameplay scene is active (DayNightCycle present).
        DayNightCycle cycle = DayNightCycle.Instance;
        if (cycle == null) return;

        Recompute(cycle.DayNumber);
    }

    /// <summary>Derive the season from the day number + start season; fire the event on a transition.</summary>
    private void Recompute(int dayNumber)
    {
        int days = DaysPerSeason;
        int seasonsElapsed = Mathf.Max(0, dayNumber - 1) / days;
        Season computed = (Season)(((int)startSeason + seasonsElapsed) % 4);

        if (!hasComputed || computed != currentSeason)
        {
            bool wasInitial = !hasComputed;
            currentSeason = computed;
            hasComputed = true;

            // Fire on real transitions; on the very first compute we still publish so HUD shows it immediately.
            OnSeasonChanged?.Invoke(currentSeason);
            if (!wasInitial)
                Debug.Log($"Pora roku zmieniona: {currentSeason} (Dzień {dayNumber}).");
        }
    }

    /// <summary>Set the starting season (SCEN hook — called by ScenarioApplier). Re-arms recompute.</summary>
    public void SetStartSeason(Season s)
    {
        startSeason = s;
        hasComputed = false;   // force a recompute against the current/new DayNumber
        Debug.Log($"SeasonManager: pora startowa ustawiona na {s}.");
    }

    /// <summary>
    /// P3 debug helper: pierwszy DayNumber wpadajacy w Zime (liczac od startSeason). Np. start Wiosna,
    /// daysPerSeason 91 -> 274. Start Zima -> 1. Uzywane przez debug-klawisz "skok do zimy".
    /// </summary>
    public int FirstWinterDay()
    {
        int seasonsToWinter = (((int)Season.Zima - (int)startSeason) % 4 + 4) % 4;
        return seasonsToWinter * DaysPerSeason + 1;
    }
}
