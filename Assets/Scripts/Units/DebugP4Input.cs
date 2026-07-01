using UnityEngine;

/// <summary>
/// P4 debug hot-keys (gameplay-scene only):
///   O -> wymus nowy cel dynamiczny  (ObjectiveManager.DebugSpawnNow)
///   P -> wymus losowe zdarzenie     (RandomEventScheduler.DebugFireNow; pomija gdy slot eventu zajety)
///
/// SELF-BOOTSTRAPPING (no scene wiring): persistent manager created at startup, acts only while a gameplay
/// scene is active (DayNightCycle.Instance != null). Mirrors DebugWinLoseInput. ASCII-only file.
/// </summary>
public class DebugP4Input : MonoBehaviour
{
    [SerializeField] private KeyCode spawnObjectiveKey = KeyCode.O;
    [SerializeField] private KeyCode fireEventKey = KeyCode.P;
    [SerializeField] private KeyCode skipToWinterKey = KeyCode.Z;

    private static DebugP4Input instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("DebugP4Input");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DebugP4Input>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void Update()
    {
        if (DayNightCycle.Instance == null) return;   // gameplay only

        if (Input.GetKeyDown(spawnObjectiveKey))
        {
            if (ObjectiveManager.Instance != null)
            {
                Debug.Log("DEBUG: wymuszam nowy cel (O).");
                ObjectiveManager.Instance.DebugSpawnNow();
            }
        }
        else if (Input.GetKeyDown(fireEventKey))
        {
            if (RandomEventScheduler.Instance != null)
            {
                Debug.Log("DEBUG: wymuszam losowe zdarzenie (P).");
                RandomEventScheduler.Instance.DebugFireNow();
            }
        }
        else if (Input.GetKeyDown(skipToWinterKey))
        {
            // Skok do dnia tuz przed zima (test zimy). Potem nacisnij N x2, by wejsc w zime o switcie.
            if (SeasonManager.Instance != null && DayNightCycle.Instance != null)
            {
                int target = Mathf.Max(1, SeasonManager.Instance.FirstWinterDay() - 1);
                DayNightCycle.Instance.SetDayNumber(target);
                Debug.Log($"DEBUG: skok do dnia {target} (dzień przed zimą; N x2 -> zima).");
                NotificationBanner.Show($"DEBUG: Dzień {target} (przed zimą). N x2 → zima.", NotificationBanner.Info);
            }
        }
    }
}
