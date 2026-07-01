using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P1 (Czas + Zwyciestwo) - self-bootstrapping win-condition watcher.
///
/// Mirrors the lose-event pattern (RaidEvent.OnCitadelDestroyed is the static Action the Game Over
/// screen subscribes to). Here the VICTORY counterpart is the static Action <see cref="OnVictory"/>,
/// which VictoryScreen subscribes to.
///
/// Guarded to the gameplay scene only: it bootstraps ONLY when DayNightCycle.Instance exists, so it
/// never runs in MainMenu / ScenarioSelect.
///
/// Win check: each frame compares DayNightCycle.Instance.DayNumber against <see cref="targetDays"/>
/// (default 365; a future Scenario system can override via SetTargetDays). When the player survives to
/// the target day the event fires EXACTLY ONCE (guarded against double-fire by <c>fired</c>, which is
/// also reset on each play-mode load to survive domain-reload-disabled).
/// </summary>
public class WinConditionManager : MonoBehaviour
{
    public static WinConditionManager Instance { get; private set; }

    /// <summary>Fired exactly once when the win condition is met. VictoryScreen subscribes (OnEnable/OnDisable).
    /// Mirrors RaidEvent.OnCitadelDestroyed (the lose side).</summary>
    public static event Action OnVictory;

    [Header("Win condition (SCEN-ready - a Scenario system can override)")]
    [Tooltip("Liczba dni do przetrwania, by wygrać. Domyślnie 365.")]
    [SerializeField] private int targetDays = 365;

    /// <summary>The day count required to win (read-only; VictoryScreen / HUD can display it).</summary>
    public int TargetDays => targetDays;

    private bool fired = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // ROOT-CAUSE FIX (same bug as GameSpeedController/DayProgressHUD): the old guard returned when
        // DayNightCycle.Instance was null. RuntimeInitializeOnLoadMethod fires ONCE on the FIRST scene
        // (MainMenu, build index 0) where DayNightCycle is absent, so the manager never existed in the
        // gameplay scene reached via the menu -> victory could NEVER fire (and VictoryScreen / the V
        // debug key had nothing to call). Now a persistent manager arms itself once and only acts while
        // a gameplay scene is active (DayNightCycle present), staying inert in menus.
        if (Instance != null) return;

        GameObject go = new GameObject("WinConditionManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<WinConditionManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        fired = false; // reset per play session (domain-reload safety)
    }

    void OnEnable()
    {
        // Re-arm the one-shot on each scene (re)load so victory can fire again after a retry.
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
        // Fresh gameplay run -> re-arm so a new victory can fire.
        fired = false;
    }

    void Update()
    {
        if (fired) return;

        // Only count while in a gameplay scene; stays inert in menus (DayNightCycle absent there).
        DayNightCycle cycle = DayNightCycle.Instance;
        if (cycle == null) return;

        if (cycle.DayNumber >= targetDays)
            TriggerVictory();
    }

    /// <summary>Fire the victory event once. Public so a future Scenario/test harness can force a win.</summary>
    public void TriggerVictory()
    {
        if (fired) return;
        fired = true;
        Debug.Log($"Zwycięstwo! Przetrwano {targetDays} dni.");
        OnVictory?.Invoke();
    }

    /// <summary>Override the target day count (SCEN forward-hook). Re-arms the one-shot guard.</summary>
    public void SetTargetDays(int days)
    {
        targetDays = Mathf.Max(1, days);
        fired = false;
    }
}
