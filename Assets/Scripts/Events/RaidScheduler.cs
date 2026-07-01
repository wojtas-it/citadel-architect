using UnityEngine;

/// <summary>
/// Phase 8 (08-02 T4, D-05 / EVT-05) — auto-trigger for raids. Subscribes to
/// <see cref="DayNightCycle.OnPhaseChanged"/> and treats a flip TO <c>Phase.Day</c> as a new day
/// (there is no OnNewDay event; DayNumber increments on dawn). On each new day it decides whether to
/// start a raid:
///   1. grace: no auto-raid while DayNumber &lt;= graceDays.
///   2. not yet due: DayNumber &lt; nextRaidDay -> wait.
///   3. EVT-06 contention: another event active (e.g. Susza) -> defer one day (never stack/drop).
///   4. else start via GameEventSystem.StartEvent&lt;RaidEvent&gt;(); on success escalate the cadence
///      (interval shrinks by 1 every speedUpEveryNRaids auto-raids, floor minInterval).
///
/// The MANUAL raid button (RaidButtonHandler) keeps working independently — this scheduler only READS
/// state and adds no extra lock. A manual raid during grace is allowed (player-initiated).
///
/// HUMAN: attach this component to the scene GameObject that holds RaidConfig / the event manager, set
/// the grace/interval fields, and ensure a DayNightCycle + GameEventSystem exist. See 08-MANUAL-CHECKLIST.md.
/// Save/load of nextRaidDay/counters is out of scope (no save system yet).
/// </summary>
public class RaidScheduler : MonoBehaviour
{
    [Header("Auto-raid cadence (D-05 / EVT-05)")]
    [Tooltip("Brak auto-raidu dopóki DayNumber <= graceDays. Pierwszy raid w dniu graceDays+1.")]
    [SerializeField] int graceDays = 3;

    [Tooltip("Początkowy odstęp (dni) między auto-raidami.")]
    [SerializeField] int firstInterval = 3;

    [Tooltip("Minimalny odstęp (podłoga) między auto-raidami.")]
    [SerializeField] int minInterval = 1;

    [Tooltip("Co tyle auto-raidów odstęp maleje o 1 (3->2->1).")]
    [SerializeField] int speedUpEveryNRaids = 2;

    // === Runtime state (not persisted) ===
    int nextRaidDay;
    int autoRaidCount;
    int currentInterval;
    bool subscribed;
    bool warnedNoDeps;

    void OnEnable()
    {
        currentInterval = Mathf.Max(1, firstInterval);
        nextRaidDay = graceDays + 1;
        autoRaidCount = 0;

        if (DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
            subscribed = true;
        }
        else
        {
            // DayNightCycle may initialize after us; retry the subscription in Update until it exists.
            subscribed = false;
        }
    }

    void OnDisable()
    {
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.OnPhaseChanged -= HandlePhaseChanged;
        subscribed = false;
    }

    void Update()
    {
        // Late-bind the subscription if DayNightCycle came online after our OnEnable.
        if (!subscribed && DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
            subscribed = true;
        }
    }

    // === P6 (zapis/wczytywanie) — odczyt + przywrocenie kadencji auto-raidu ===
    public int NextRaidDay => nextRaidDay;
    public int AutoRaidCount => autoRaidCount;
    public int CurrentInterval => currentInterval;

    /// <summary>P6: przywroc kadencje z zapisu (po OnEnable, ktore zresetowalo wartosci startowe).</summary>
    public void RestoreState(int nextDay, int autoCount, int interval)
    {
        nextRaidDay = Mathf.Max(1, nextDay);
        autoRaidCount = Mathf.Max(0, autoCount);
        currentInterval = Mathf.Max(minInterval, interval);
    }

    /// <summary>Flip-to-Day == new day (DayNumber already incremented on dawn). Night flips are ignored.</summary>
    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        if (phase != DayNightCycle.Phase.Day) return;
        TryScheduleRaid();
    }

    void TryScheduleRaid()
    {
        var dnc = DayNightCycle.Instance;
        var ges = GameEventSystem.Instance;
        if (dnc == null || ges == null)
        {
            if (!warnedNoDeps)
            {
                warnedNoDeps = true;
                Debug.LogWarning("RaidScheduler: brak DayNightCycle / GameEventSystem — auto-raid wyłączony.");
            }
            return;
        }

        int day = dnc.DayNumber;

        // 1) grace period.
        if (day <= graceDays) return;

        // 2) not yet due.
        if (day < nextRaidDay) return;

        // 3) EVT-06: another event (or a raid) already active -> defer one day (never stack/drop).
        if (ges.isEventActive || ges.IsActive<RaidEvent>())
        {
            nextRaidDay = day + 1;
            Debug.Log($"RaidScheduler: Dzień {day} — inne zdarzenie aktywne, auto-raid odłożony na Dzień {nextRaidDay} (EVT-06).");
            return;
        }

        // 4) fire it.
        bool started = ges.StartEvent<RaidEvent>();
        if (started)
        {
            autoRaidCount++;
            if (speedUpEveryNRaids > 0 && autoRaidCount % speedUpEveryNRaids == 0)
                currentInterval = Mathf.Max(minInterval, currentInterval - 1);
            nextRaidDay = day + Mathf.Max(minInterval, currentInterval);
            Debug.Log($"RaidScheduler: auto-raid #{autoRaidCount} w Dniu {day}; następny ~Dzień {nextRaidDay} (odstęp {currentInterval}).");
        }
        else
        {
            // Race: something started between the check and now -> defer.
            nextRaidDay = day + 1;
        }
    }
}
