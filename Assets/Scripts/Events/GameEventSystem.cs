using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Strategy event system. Concrete events (DroughtEvent, future RaidEvent) live in activeEvents Dictionary.
/// EVT-06 (single active event) enforced in StartEvent. Legacy fields kept as computed properties
/// so ProductionBuilding / EventTimerDisplay / GameScene.unity button binding keep working unchanged.
/// </summary>
public class GameEventSystem : MonoBehaviour
{
    public static GameEventSystem Instance { get; private set; }

    // === NEW Strategy storage ===
    private readonly Dictionary<Type, BaseGameEvent> activeEvents = new Dictionary<Type, BaseGameEvent>();

    [Header("Current Event (legacy — kept for compat; computed at runtime)")]
    // NOTE: these are READ-ONLY computed properties. Inspector serialized values from the old scene file
    // (isEventActive: 0, currentEventName: "", eventTimeRemaining: 0) become orphaned no-op values —
    // safe per RESEARCH.md §"Runtime State Inventory".
    public bool isEventActive => activeEvents.Count > 0;
    public string currentEventName => GetActiveDisplayName();
    public float eventTimeRemaining => GetActiveTimeRemaining();

    public event Action OnEventStarted;
    public event Action OnEventEnded;
    public event Action OnEventTick;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Update()
    {
        // EVT-06: at most one event active — but iterate safely in case future changes allow more.
        BaseGameEvent toEnd = null;
        foreach (var ev in activeEvents.Values)
        {
            ev.Tick(Time.deltaTime);
            OnEventTick?.Invoke();
            if (ev.IsFinished) { toEnd = ev; break; }
        }
        if (toEnd != null)
            EndEventInternal(toEnd.GetType());
    }

    // === NEW generic API ===

    /// <summary>
    /// Start an event of type T. Returns false if another event is already active (EVT-06).
    /// Emits the SAME log content as the original hardcoded StartDrought() to preserve UX:
    /// "SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty." for DroughtEvent.
    /// For other future events, emits "$"{DisplayName} rozpoczęta!"".
    /// </summary>
    public bool StartEvent<T>() where T : BaseGameEvent, new()
    {
        if (activeEvents.Count > 0)
        {
            Debug.LogWarning("Zdarzenie już aktywne!");
            return false;
        }

        T newEvent = new T();
        activeEvents[typeof(T)] = newEvent;
        newEvent.Start();

        // Preserve EXACT legacy Susza log content; for any other event use generic format.
        if (newEvent is DroughtEvent)
            Debug.Log("SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.");
        else
            Debug.Log($"{newEvent.DisplayName} rozpoczęta!");

        OnEventStarted?.Invoke();
        return true;
    }

    public void EndEvent<T>() where T : BaseGameEvent => EndEventInternal(typeof(T));

    void EndEventInternal(Type t)
    {
        if (activeEvents.TryGetValue(t, out var ev))
        {
            ev.End();
            Debug.Log($"{ev.DisplayName} zakończona!");
            activeEvents.Remove(t);
            OnEventEnded?.Invoke();
        }
    }

    public bool IsActive<T>() where T : BaseGameEvent => activeEvents.ContainsKey(typeof(T));

    public T GetActive<T>() where T : BaseGameEvent
        => activeEvents.TryGetValue(typeof(T), out var ev) ? (T)ev : null;

    // === LEGACY compatibility wrappers ===

    /// <summary>Kept for GameScene.unity:4133-4134 UnityEvent button binding — DO NOT rename.</summary>
    public void StartDrought() => StartEvent<DroughtEvent>();

    /// <summary>Used by EventTimerDisplay.cs:44 — formats remaining time as "mm:ss".</summary>
    public string GetEventTimerText()
    {
        float remaining = GetActiveTimeRemaining();
        int minutes = Mathf.FloorToInt(remaining / 60f);
        int seconds = Mathf.FloorToInt(remaining % 60f);
        return $"{minutes:00}:{seconds:00}";
    }

    // === Internal helpers ===

    string GetActiveDisplayName()
    {
        foreach (var ev in activeEvents.Values) return ev.DisplayName;
        return "";
    }

    float GetActiveTimeRemaining()
    {
        foreach (var ev in activeEvents.Values) return ev.TimeRemaining;
        return 0f;
    }
}
