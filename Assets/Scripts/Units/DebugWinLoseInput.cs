using UnityEngine;

/// <summary>
/// B5 -- debug hot-keys for forcing the end-game states, gameplay-scene only:
///   V -> force VICTORY: WinConditionManager.Instance?.TriggerVictory()  (VictoryScreen subscribes).
///   K -> force LOSE:    drive the Citadel's Health to 0 via TakeDamage(CurrentHP). The existing
///                       GameOverOverlay polls Citadel HP &lt;= 0 and shows the lose screen, so this
///                       reuses the real lose flow. (RaidEvent.OnCitadelDestroyed is static and cannot
///                       be raised from outside -- HP-to-0 is the supported, side-effect-free trigger.)
///
/// SELF-BOOTSTRAPPING (no scene wiring): a persistent manager is created at startup and only ACTS while
/// a gameplay scene is active (DayNightCycle.Instance != null), staying inert in MainMenu / ScenarioSelect.
/// Mirrors the GameSpeedController/DayProgressHUD persistence pattern so it survives the menu -> GameScene
/// load (RuntimeInitializeOnLoadMethod fires only once, on the first/menu scene).
///
/// ASCII-only (this file may live next to Windows-1250 sources); display text is irrelevant here.
/// </summary>
public class DebugWinLoseInput : MonoBehaviour
{
    [SerializeField] private KeyCode forceWinKey = KeyCode.V;
    [SerializeField] private KeyCode forceLoseKey = KeyCode.K;

    private const string CitadelBuildingName = "Cytadela";

    private static DebugWinLoseInput instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("DebugWinLoseInput");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DebugWinLoseInput>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        // Gameplay scene only -- inert in menus (no DayNightCycle there).
        if (DayNightCycle.Instance == null) return;

        if (Input.GetKeyDown(forceWinKey)) ForceWin();
        else if (Input.GetKeyDown(forceLoseKey)) ForceLose();
    }

    private void ForceWin()
    {
        var win = WinConditionManager.Instance;
        if (win == null)
        {
            Debug.LogWarning("DebugWinLoseInput: brak WinConditionManager.Instance -- nie mogę wymusić zwycięstwa.");
            return;
        }
        Debug.Log("DEBUG: wymuszam zwycięstwo (V).");
        win.TriggerVictory();
    }

    private void ForceLose()
    {
        Health citadel = FindCitadelHealth();
        if (citadel == null)
        {
            Debug.LogWarning("DebugWinLoseInput: nie znaleziono Cytadeli (Health) -- nie mogę wymusić przegranej.");
            return;
        }
        Debug.Log("DEBUG: wymuszam przegraną -- sprowadzam HP Cytadeli do 0 (K).");
        // Drive HP to 0; GameOverOverlay's poll (Citadel HP <= 0) then shows the lose screen.
        citadel.TakeDamage(citadel.CurrentHP);
    }

    private static Health FindCitadelHealth()
    {
        Building[] buildings = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (b == null) continue;
            bool isCitadel =
                (b.buildingData != null && b.buildingData.buildingName == CitadelBuildingName) ||
                b.buildingName == CitadelBuildingName;
            if (!isCitadel) continue;
            return b.GetComponent<Health>();
        }
        return null;
    }
}
