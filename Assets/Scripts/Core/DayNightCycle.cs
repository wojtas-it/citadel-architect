using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Day/Night cycle manager (Phase 10). Mirrors the GameClock pattern: a singleton with
/// its OWN time accumulator (NOT synced to GameClock) advanced by Time.deltaTime in
/// Update. Because Time.deltaTime is 0 while Time.timeScale == 0, the cycle pauses
/// naturally when GameManager pauses the game (ESC) — no explicit pause hook needed.
///
/// State machine: Day -> Night -> Day -> ... auto-switching when the per-phase timer
/// reaches the configured duration. Tracks a day counter ("Dzień 1/2/3…") incremented
/// each dawn (Night -> Day flip).
///
/// Phase 10 is PURELY VISUAL (DAYNIGHT-01..04): it drives a fullscreen night overlay
/// alpha (faded in/out) and exposes read-only state for the HUD (DayNightDisplay) and
/// for Phase 11 (production pause / unit sleep will subscribe to OnPhaseChanged / read
/// IsNight later). It does NOT pause production or sleep units here (D-06).
///
/// The night overlay UI object and the HUD elements are authored by a human in the Unity
/// Editor and assigned to the SerializeField references below (the agent cannot edit the
/// scene). See 10-MANUAL-CHECKLIST.md. All scene refs are null-safe.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    public enum Phase { Day, Night }

    [Header("Cycle Settings (configurable / shortenable for testing — DAYNIGHT-01, D-04)")]
    [Tooltip("Długość dnia w sekundach. Skróć (np. 10) do szybkiego testu.")]
    [SerializeField] private float dayDuration = 150f;

    [Tooltip("Długość nocy w sekundach. Skróć (np. 10) do szybkiego testu.")]
    [SerializeField] private float nightDuration = 30f;

    [Tooltip("Cykl działa? Zatrzymuje się też naturalnie przy Time.timeScale = 0 (pauza).")]
    [SerializeField] private bool isRunning = true;

    [Header("Night Overlay (DAYNIGHT-02 — assign ONE in the Editor; both optional)")]
    [Tooltip("Preferowane: CanvasGroup pełnoekranowego ciemnoniebieskiego Image. Kod steruje jego alpha.")]
    [SerializeField] private CanvasGroup nightOverlayGroup;

    [Tooltip("Alternatywa: bezpośrednio Image overlay'a (kod steruje jego color.a).")]
    [SerializeField] private Image nightOverlayImage;

    [Tooltip("Docelowa alpha overlay'a w pełni nocy (~0.4).")]
    [SerializeField] private float nightAlpha = 0.4f;

    [Tooltip("Czas płynnego fade in/out o zmierzchu/świcie (sekundy, ~2-3s).")]
    [SerializeField] private float fadeDuration = 2.5f;

    [Header("Debug (D-04)")]
    [Tooltip("Klawisz natychmiast przeskakujący do następnej pory dnia (dzień<->noc).")]
    [SerializeField] private KeyCode skipPhaseKey = KeyCode.N;

    // === Runtime state ===
    private Phase currentPhase = Phase.Day;
    private float phaseTimer = 0f;
    private int dayNumber = 1;
    private float currentOverlayAlpha = 0f;
    private bool warnedNoOverlay = false;

    /// <summary>Fired on every day<->night flip. Phase 11 subscribers attach here.</summary>
    public event Action<Phase> OnPhaseChanged;

    // === Public read API (HUD + Phase 11 forward) ===
    public bool IsNight => currentPhase == Phase.Night;
    public Phase CurrentPhase => currentPhase;
    public int DayNumber => dayNumber;

    /// <summary>Length (seconds) of the phase currently running.</summary>
    public float CurrentPhaseLength => currentPhase == Phase.Day ? dayDuration : nightDuration;

    /// <summary>Seconds remaining until the next phase switch (clamped >= 0).</summary>
    public float TimeRemainingInPhase => Mathf.Max(0f, CurrentPhaseLength - phaseTimer);

    // === BAL-01: public day-length getters (single source of truth) ===
    /// <summary>Day phase length in seconds (inspector-tunable). Read this instead of duplicating the constant.</summary>
    public float DayDuration => dayDuration;

    /// <summary>Night phase length in seconds (inspector-tunable).</summary>
    public float NightDuration => nightDuration;

    /// <summary>Full day+night cycle length in seconds. HealingManager reads this so a day/night rebalance does not silently drift healing time.</summary>
    public float FullDayLength => dayDuration + nightDuration;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        // Start of game = day. Overlay begins transparent.
        currentOverlayAlpha = 0f;
        ApplyOverlayAlpha(currentOverlayAlpha);
    }

    void Update()
    {
        // Debug skip (D-04). Works regardless of isRunning so testers can force a flip.
        if (Input.GetKeyDown(skipPhaseKey))
        {
            SkipToNextPhase();
        }

        // Own accumulator. Time.deltaTime == 0 while paused (timeScale 0) => natural pause.
        if (isRunning)
        {
            phaseTimer += Time.deltaTime;
            if (phaseTimer >= CurrentPhaseLength)
            {
                // Carry the overshoot so very short test durations stay accurate.
                phaseTimer -= CurrentPhaseLength;
                FlipPhase();
            }
        }

        UpdateOverlayFade();
    }

    /// <summary>
    /// Immediately switch to the other phase (resets the phase timer). Used by the debug
    /// hotkey and available for a future debug button. Increments the day counter on dawn.
    /// </summary>
    public void SkipToNextPhase()
    {
        phaseTimer = 0f;
        FlipPhase();
    }

    /// <summary>
    /// P6 (wczytywanie): przywroc licznik dni z zapisu. Ustawia faze na Dzien + zeruje timer fazy
    /// (gracz wznawia o switcie). NIE emituje OnPhaseChanged, by nie wyzwolic raid/scheduler na wczytaniu.
    /// </summary>
    public void SetDayNumber(int day)
    {
        dayNumber = Mathf.Max(1, day);
        currentPhase = Phase.Day;
        phaseTimer = 0f;
    }

    private void FlipPhase()
    {
        if (currentPhase == Phase.Day)
        {
            currentPhase = Phase.Night;
            Debug.Log($"Zmierzch — zapada noc (Dzień {dayNumber}).");
        }
        else
        {
            currentPhase = Phase.Day;
            dayNumber++; // dawn = a new day
            Debug.Log($"Świt — Dzień {dayNumber}.");
        }

        OnPhaseChanged?.Invoke(currentPhase);
    }

    // === Overlay fade (DAYNIGHT-02) ===

    private void UpdateOverlayFade()
    {
        float target = IsNight ? nightAlpha : 0f;

        if (!Mathf.Approximately(currentOverlayAlpha, target))
        {
            // Per-second rate so fadeDuration is the full 0<->nightAlpha transition time.
            float rate = fadeDuration > 0f ? (nightAlpha / fadeDuration) : float.PositiveInfinity;
            currentOverlayAlpha = Mathf.MoveTowards(currentOverlayAlpha, target, rate * Time.deltaTime);
        }

        ApplyOverlayAlpha(currentOverlayAlpha);
    }

    private void ApplyOverlayAlpha(float alpha)
    {
        if (nightOverlayGroup != null)
        {
            nightOverlayGroup.alpha = alpha;
        }
        else if (nightOverlayImage != null)
        {
            Color c = nightOverlayImage.color;
            c.a = alpha;
            nightOverlayImage.color = c;
        }
        else if (!warnedNoOverlay)
        {
            warnedNoOverlay = true;
            Debug.LogWarning("DayNightCycle: brak przypisanego overlay'a nocy " +
                "(nightOverlayGroup / nightOverlayImage). Cykl działa bez ciemnego tintu — " +
                "przypisz overlay w inspektorze (patrz 10-MANUAL-CHECKLIST.md).");
        }
    }
}
