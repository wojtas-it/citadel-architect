using UnityEngine;
using UnityEngine.SceneManagement;
using CitadelArchitect.Scenarios;

/// <summary>
/// P5 wiring -- applies the selected ScenarioData (ScenarioManager.Current) to gameplay managers when a
/// gameplay scene becomes active.
///
/// PERSISTENT manager (ROOT-CAUSE FIX): RuntimeInitializeOnLoadMethod fires ONCE on the first scene
/// (MainMenu) where DayNightCycle is absent; a bail-guard there meant the scenario was NEVER applied when
/// GameScene was reached via the menu. So we arm a persistent (DontDestroyOnLoad) manager, apply once a
/// gameplay scene is active (DayNightCycle present), and re-arm on each scene (re)load (new game / retry).
///
/// Seeds: WinConditionManager.SetTargetDays (sandbox => int.MaxValue = never win), RaidConfig.ApplyIntensity-
/// Multiplier (difficulty), ResourceManager.SetStartingResources. Reads ScenarioManager.Current (prototyp default).
/// </summary>
public class ScenarioApplier : MonoBehaviour
{
    private static ScenarioApplier instance;
    private bool applied = false;

    /// <summary>P6: true gdy scenariusz zostal juz zaseedowany w TEJ scenie (SaveLoadManager czeka na to,
    /// zanim nadpisze stan zapisem). Reset na kazdym (re)load sceny.</summary>
    public static bool AppliedThisScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ScenarioApplier (runtime)");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScenarioApplier>();
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (instance == this) instance = null; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        applied = false;   // fresh gameplay run (new game / retry) -> re-apply
        AppliedThisScene = false;
    }

    void Update()
    {
        if (applied) return;
        if (DayNightCycle.Instance == null) return;   // wait until a gameplay scene is active
        Apply();
    }

    private void Apply()
    {
        ScenarioData s = ScenarioManager.Current;   // never null (prototyp default)

        WinConditionManager win = WinConditionManager.Instance;
        if (win != null)
            win.SetTargetDays(s.sandbox ? int.MaxValue : Mathf.Max(1, s.targetDays));

        RaidConfig raid = RaidConfig.Instance;
        if (raid != null)
            raid.ApplyIntensityMultiplier(s.raidIntensityMult);

        ResourceManager res = ResourceManager.Instance;
        if (res != null)
            res.SetStartingResources(s.startWood, s.startStone, s.startZboze, s.startChleb);

        // P3: seed the starting season on SeasonManager (parses the ASCII string -> enum, default Wiosna).
        SeasonManager sm = SeasonManager.Instance;
        if (sm != null)
            sm.SetStartSeason(ParseSeason(s.startSeason));

        applied = true;
        AppliedThisScene = true;
        Debug.Log($"ScenarioApplier: scenariusz '{s.id}' zastosowany (dni={(s.sandbox ? -1 : s.targetDays)}, raidMult={s.raidIntensityMult}, zasoby {s.startWood}/{s.startStone}/{s.startZboze}/{s.startChleb}, poraStartowa={s.startSeason}).");
    }

    /// <summary>Map the scenario's ASCII season string to SeasonManager.Season (default Wiosna on unknown/empty).</summary>
    private static SeasonManager.Season ParseSeason(string s)
    {
        if (string.IsNullOrEmpty(s)) return SeasonManager.Season.Wiosna;
        switch (s.Trim().ToLowerInvariant())
        {
            case "lato":   return SeasonManager.Season.Lato;
            case "jesien": return SeasonManager.Season.Jesien;
            case "zima":   return SeasonManager.Season.Zima;
            case "wiosna": return SeasonManager.Season.Wiosna;
            default:       return SeasonManager.Season.Wiosna;
        }
    }
}
